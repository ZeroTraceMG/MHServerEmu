using Dapper;
using System.Data.SQLite;
using MHServerEmu.Core.Config;
using MHServerEmu.Core.Helpers;
using MHServerEmu.Core.Logging;
using MHServerEmu.Core.System.Time;
using MHServerEmu.DatabaseAccess.Models;

namespace MHServerEmu.DatabaseAccess.SQLite
{
    /// <summary>
    /// Provides functionality for storing <see cref="DBAccount"/> instances in a SQLite database using the <see cref="IDBManager"/> interface.
    /// </summary>
    public class SQLiteDBManager : IDBManager
    {
        private const int CurrentSchemaVersion = 7;         // Increment this when making changes to the database schema
        private const int MinimumSchemaVersion = 6;         // Used to ignore legacy 0.x database files.
        private const int NumTestAccounts = 5;              // Number of test accounts to create for new database files
        private const int NumPlayerDataWriteAttempts = 3;   // Number of write attempts to do when saving player data

        private static readonly Logger Logger = LogManager.CreateLogger();

        private readonly object _writeLock = new();

        private string _dbFilePath;
        private string _connectionString;

        private int _maxBackupNumber;
        private CooldownTimer _backupTimer;
        private volatile bool _backupInProgress;

        public static SQLiteDBManager Instance { get; } = new();

        private SQLiteDBManager() { }

        public bool Initialize()
        {
            var config = ConfigManager.Instance.GetConfig<SQLiteDBManagerConfig>();

            _dbFilePath = Path.Combine(FileHelper.DataDirectory, config.FileName);
            _connectionString = $"Data Source={_dbFilePath};Synchronous=NORMAL;foreign_keys=OFF;";

            // TODO: Foreign key constraints are explicitly disabled for now because our Item table references
            // multiple parent tables (Player / Avatar / TeamUp) at the same time. Need to find an elegant way to fix that.

            if (File.Exists(_dbFilePath) == false)
            {
                // Create a new database file if it does not exist
                if (InitializeDatabaseFile() == false)
                    return false;
            }
            else
            {
                // Migrate existing database if needed
                if (MigrateDatabaseFileToCurrentSchema() == false)
                    return false;
            }

            _maxBackupNumber = config.MaxBackupNumber;
            _backupTimer = new(TimeSpan.FromMinutes(config.BackupIntervalMinutes));
            
            Logger.Info($"Using database file {FileHelper.GetRelativePath(_dbFilePath)}");
            return true;
        }

        public bool TryQueryAccountByEmail(string email, out DBAccount account)
        {
            using SQLiteConnection connection = GetConnection();

            // This is just the base account entry, associated player data is loaded separately
            account = connection.QueryFirstOrDefault<DBAccount>("SELECT * FROM Account WHERE Email = @Email COLLATE NOCASE", new { Email = email });

            return account != null;
        }

        public bool TryGetPlayerDbIdByName(string playerName, out ulong playerDbId, out string playerNameOut)
        {
            using SQLiteConnection connection = GetConnection();

            // This check is case insensitive (COLLATE NOCASE)
            var account = connection.QueryFirstOrDefault<DBAccount>(
                "SELECT Id, PlayerName FROM Account WHERE PlayerName = @PlayerName COLLATE NOCASE",
                new { PlayerName = playerName });

            if (account == null)
            {
                playerDbId = 0;
                playerNameOut = null;
                return false;
            }

            playerDbId = (ulong)account.Id;
            playerNameOut = account.PlayerName;
            return true;
        }

        public bool TryGetPlayerName(ulong playerDbId, out string playerName)
        {
            using SQLiteConnection connection = GetConnection();
            
            playerName = connection.QueryFirstOrDefault<string>("SELECT PlayerName FROM Account WHERE Id = @Id", new { Id = (long)playerDbId });

            return string.IsNullOrWhiteSpace(playerName) == false;
        }

        public bool GetPlayerNames(Dictionary<ulong, string> playerNames)
        {
            using SQLiteConnection connection = GetConnection();
            
            var accounts = connection.Query<DBAccount>("SELECT Id, PlayerName FROM Account");

            foreach (DBAccount account in accounts)
                playerNames[(ulong)account.Id] = account.PlayerName;

            return playerNames.Count > 0;
        }

        public bool TryGetLastLogoutTime(ulong playerDbId, out long lastLogoutTime)
        {
            using SQLiteConnection connection = GetConnection();

            lastLogoutTime = connection.QueryFirstOrDefault<long>("SELECT LastLogoutTime FROM Player WHERE DbGuid = @DbGuid", new { DbGuid = (long)playerDbId });

            return lastLogoutTime > 0;
        }

        public bool InsertAccount(DBAccount account)
        {
            lock (_writeLock)
            {
                using SQLiteConnection connection = GetConnection();

                try
                {
                    connection.Execute(@"INSERT INTO Account (Id, Email, PlayerName, PasswordHash, Salt, UserLevel, Flags)
                        VALUES (@Id, @Email, @PlayerName, @PasswordHash, @Salt, @UserLevel, @Flags)", account);
                    InsertDefaultEternalRealmProfile(connection, account);
                    return true;
                }
                catch (Exception e)
                {
                    Logger.ErrorException(e, nameof(InsertAccount));
                    return false;
                }
            }
        }

        public bool UpdateAccount(DBAccount account)
        {
            lock (_writeLock)
            {
                using SQLiteConnection connection = GetConnection();

                try
                {
                    connection.Execute(@"UPDATE Account SET Email=@Email, PlayerName=@PlayerName, PasswordHash=@PasswordHash, Salt=@Salt,
                        UserLevel=@UserLevel, Flags=@Flags WHERE Id=@Id", account);
                    return true;
                }
                catch (Exception e)
                {
                    Logger.ErrorException(e, nameof(UpdateAccount));
                    return false;
                }
            }
        }

        public bool LoadPlayerData(DBAccount account)
        {
            // Clear existing data
            account.Player = null;
            account.ClearEntities();

            // Load fresh data
            using SQLiteConnection connection = GetConnection();

            DBRealmProfile realmProfile = ResolveActiveRealmProfile(connection, account);
            long playerDbGuid = realmProfile.PlayerDbGuid ?? account.Id;

            account.Player = connection.QueryFirstOrDefault<DBPlayer>("SELECT * FROM Player WHERE DbGuid = @DbGuid", new { DbGuid = playerDbGuid });
            if (account.Player == null)
            {
                account.Player = new(playerDbGuid)
                {
                    RealmProfileId = realmProfile.RealmProfileId
                };
                if (realmProfile.PlayerDbGuid != playerDbGuid || realmProfile.PlayerDbGuid == null)
                {
                    realmProfile.PlayerDbGuid = playerDbGuid;
                    UpdateRealmProfile(connection, realmProfile);
                }
                Logger.Info($"Initialized player data for account 0x{account.Id:X}");
            }
            else
            {
                account.Player.RealmProfileId = realmProfile.RealmProfileId;
            }

            // Load inventory entities
            SQLiteEntityTable avatarTable = SQLiteEntityTable.GetTable(DBEntityCategory.Avatar);
            SQLiteEntityTable teamUpTable = SQLiteEntityTable.GetTable(DBEntityCategory.TeamUp);
            SQLiteEntityTable itemTable = SQLiteEntityTable.GetTable(DBEntityCategory.Item);
            SQLiteEntityTable controlledEntityTable = SQLiteEntityTable.GetTable(DBEntityCategory.ControlledEntity);

            avatarTable.LoadEntities(connection, playerDbGuid, account.Avatars);
            teamUpTable.LoadEntities(connection, playerDbGuid, account.TeamUps);
            itemTable.LoadEntities(connection, playerDbGuid, account.Items);

            foreach (DBEntity avatar in account.Avatars)
            {
                itemTable.LoadEntities(connection, avatar.DbGuid, account.Items);
                controlledEntityTable.LoadEntities(connection, avatar.DbGuid, account.ControlledEntities);
            }

            foreach (DBEntity teamUp in account.TeamUps)
            {
                itemTable.LoadEntities(connection, teamUp.DbGuid, account.Items);
            }

            return true;
        }

        public bool SavePlayerData(DBAccount account)
        {
            for (int i = 0; i < NumPlayerDataWriteAttempts; i++)
            {
                if (DoSavePlayerData(account))
                    return true;

                // Maybe we should add a delay here
            }

            return Logger.WarnReturn(false, $"SavePlayerData(): Failed to write player data for account [{account}]");
        }

        public bool GetRealmProfiles(long accountId, List<DBRealmProfile> realmProfiles)
        {
            try
            {
                using SQLiteConnection connection = GetConnection();
                realmProfiles.AddRange(connection.Query<DBRealmProfile>(
                    "SELECT * FROM RealmProfile WHERE AccountId = @AccountId ORDER BY RealmType, SeasonId",
                    new { AccountId = accountId }));
                return realmProfiles.Count > 0;
            }
            catch (Exception e)
            {
                Logger.ErrorException(e, nameof(GetRealmProfiles));
                return false;
            }
        }

        public bool TryGetRealmProfile(long accountId, RealmType realmType, string seasonId, out DBRealmProfile realmProfile)
        {
            try
            {
                using SQLiteConnection connection = GetConnection();
                realmProfile = connection.QueryFirstOrDefault<DBRealmProfile>(
                    @"SELECT * FROM RealmProfile
                      WHERE AccountId = @AccountId
                        AND RealmType = @RealmType
                        AND ((@SeasonId IS NULL AND SeasonId IS NULL) OR SeasonId = @SeasonId)
                      LIMIT 1",
                    new
                    {
                        AccountId = accountId,
                        RealmType = (int)realmType,
                        SeasonId = seasonId
                    });
                return realmProfile != null;
            }
            catch (Exception e)
            {
                realmProfile = null;
                Logger.ErrorException(e, nameof(TryGetRealmProfile));
                return false;
            }
        }

        public bool InsertRealmProfile(DBRealmProfile realmProfile)
        {
            try
            {
                using SQLiteConnection connection = GetConnection();
                connection.Execute(@"
INSERT INTO RealmProfile (AccountId, RealmType, SeasonId, DisplayName, PlayerDbGuid, CreatedAtUtc, LastPlayedAtUtc, MigrationState)
VALUES (@AccountId, @RealmType, @SeasonId, @DisplayName, @PlayerDbGuid, @CreatedAtUtc, @LastPlayedAtUtc, @MigrationState)", realmProfile);
                return true;
            }
            catch (Exception e)
            {
                Logger.ErrorException(e, nameof(InsertRealmProfile));
                return false;
            }
        }

        public bool UpdateRealmProfile(DBRealmProfile realmProfile)
        {
            try
            {
                using SQLiteConnection connection = GetConnection();
                connection.Execute(@"
UPDATE RealmProfile
SET AccountId=@AccountId, RealmType=@RealmType, SeasonId=@SeasonId, DisplayName=@DisplayName,
    PlayerDbGuid=@PlayerDbGuid, CreatedAtUtc=@CreatedAtUtc, LastPlayedAtUtc=@LastPlayedAtUtc, MigrationState=@MigrationState
WHERE RealmProfileId=@RealmProfileId", realmProfile);
                return true;
            }
            catch (Exception e)
            {
                Logger.ErrorException(e, nameof(UpdateRealmProfile));
                return false;
            }
        }

        public bool GetSeasonDefinitions(List<DBSeasonDefinition> seasonDefinitions)
        {
            try
            {
                using SQLiteConnection connection = GetConnection();
                seasonDefinitions.AddRange(connection.Query<DBSeasonDefinition>(
                    "SELECT * FROM SeasonDefinition ORDER BY StartsAtUtc DESC, SeasonId DESC"));
                return seasonDefinitions.Count > 0;
            }
            catch (Exception e)
            {
                Logger.ErrorException(e, nameof(GetSeasonDefinitions));
                return false;
            }
        }

        public bool SaveSeasonDefinition(DBSeasonDefinition seasonDefinition)
        {
            try
            {
                seasonDefinition.UpdatedAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (seasonDefinition.CreatedAtUtc == 0)
                    seasonDefinition.CreatedAtUtc = seasonDefinition.UpdatedAtUtc;

                using SQLiteConnection connection = GetConnection();
                connection.Execute(@"
INSERT INTO SeasonDefinition (SeasonId, Name, Status, Summary, StartsAtUtc, EndsAtUtc, CreatedAtUtc, UpdatedAtUtc)
VALUES (@SeasonId, @Name, @Status, @Summary, @StartsAtUtc, @EndsAtUtc, @CreatedAtUtc, @UpdatedAtUtc)
ON CONFLICT(SeasonId) DO UPDATE SET
    Name=excluded.Name,
    Status=excluded.Status,
    Summary=excluded.Summary,
    StartsAtUtc=excluded.StartsAtUtc,
    EndsAtUtc=excluded.EndsAtUtc,
    UpdatedAtUtc=excluded.UpdatedAtUtc", seasonDefinition);
                return true;
            }
            catch (Exception e)
            {
                Logger.ErrorException(e, nameof(SaveSeasonDefinition));
                return false;
            }
        }

        public bool LoadGuilds(List<DBGuild> outGuilds)
        {
            try
            {
                using SQLiteConnection connection = GetConnection();

                IEnumerable<DBGuild> guildQueryResult = connection.Query<DBGuild>("SELECT * FROM Guild");
                IEnumerable<DBGuildMember> memberQueryResult = connection.Query<DBGuildMember>("SELECT * FROM GuildMember");

                outGuilds.AddRange(guildQueryResult);

                // This is going to be called only on server startup, so it's fine not to pool this.
                Dictionary<long, DBGuild> guildLookup = new(outGuilds.Count);
                foreach (DBGuild guild in outGuilds)
                    guildLookup.Add(guild.Id, guild);

                foreach (DBGuildMember member in memberQueryResult)
                {
                    if (guildLookup.TryGetValue(member.GuildId, out DBGuild guild) == false)
                    {
                        Logger.Warn($"LoadGuilds(): Found orphan member [{member}]");
                        continue;
                    }

                    guild.Members.Add(member);
                }

                return true;
            }
            catch (Exception e)
            {
                outGuilds.Clear();
                Logger.ErrorException(e, nameof(LoadGuilds));
                return false;
            }
        }

        public bool SaveGuild(DBGuild guild)
        {
            try
            {
                using SQLiteConnection connection = GetConnection();

                int inserted = connection.Execute("INSERT OR IGNORE INTO Guild (Id, Name, Motd, CreatorDbGuid, CreationTime) VALUES (@Id, @Name, @Motd, @CreatorDbGuid, @CreationTime)", guild);

                // Only name and MOTD should be mutable after creation.
                if (inserted == 0)
                    connection.Execute("UPDATE Guild SET Name=@Name, Motd=@Motd WHERE Id=@Id", guild);

                Logger.Trace($"SaveGuild(): {guild}");
                return true;
            }
            catch (Exception e)
            {
                Logger.ErrorException(e, nameof(SaveGuild));
                return false;
            }
        }

        public bool DeleteGuild(DBGuild guild)
        {
            using SQLiteConnection connection = GetConnection();
            using SQLiteTransaction transaction = connection.BeginTransaction();

            try
            {
                // TODO: Enable foreign key constraints in the connection string and just delete the row from the parent table when we fix the Item table.
                connection.Execute("DELETE FROM GuildMember WHERE GuildId = @Id", guild, transaction);
                connection.Execute("DELETE FROM Guild WHERE Id = @Id", guild, transaction);

                transaction.Commit();

                Logger.Trace($"DeleteGuild(): {guild}");
                return true;
            }
            catch (Exception e)
            {
                transaction.Rollback();
                Logger.ErrorException(e, nameof(DeleteGuild));
                return false;
            }
        }

        public bool SaveGuildMember(DBGuildMember guildMember)
        {
            try
            {
                using SQLiteConnection connection = GetConnection();

                int inserted = connection.Execute("INSERT OR IGNORE INTO GuildMember (PlayerDbGuid, GuildId, Membership) VALUES (@PlayerDbGuid, @GuildId, @Membership)", guildMember);

                // Only membership should be mutable after creation.
                if (inserted == 0)
                    connection.Execute("UPDATE GuildMember SET Membership=@Membership WHERE PlayerDbGuid=@PlayerDbGuid", guildMember);

                Logger.Trace($"SaveGuildMember(): {guildMember}");
                return true;
            }
            catch (Exception e)
            {
                Logger.ErrorException(e, nameof(SaveGuildMember));
                return false;
            }
        }

        public bool DeleteGuildMember(DBGuildMember guildMember)
        {
            try
            {
                using SQLiteConnection connection = GetConnection();

                connection.Execute("DELETE FROM GuildMember WHERE PlayerDbGuid = @PlayerDbGuid", guildMember);

                Logger.Trace($"DeleteGuildMember(): {guildMember}");
                return true;
            }
            catch (Exception e)
            {
                Logger.ErrorException(e, nameof(DeleteGuildMember));
                return false;
            }
        }

        /// <summary>
        /// Creates and opens a new <see cref="SQLiteConnection"/>.
        /// </summary>
        private SQLiteConnection GetConnection()
        {
            SQLiteConnection connection = new(_connectionString);
            connection.Open();
            return connection;
        }

        /// <summary>
        /// Initializes a new empty database file using the current schema.
        /// </summary>
        private bool InitializeDatabaseFile()
        {
            string initializationScript = SQLiteScripts.GetInitializationScript();
            if (initializationScript == string.Empty)
                return Logger.ErrorReturn(false, "InitializeDatabaseFile(): Failed to get database initialization script");

            SQLiteConnection.CreateFile(_dbFilePath);
            using SQLiteConnection connection = GetConnection();
            connection.Execute(initializationScript);

            Logger.Info($"Initialized a new database file at {Path.GetRelativePath(FileHelper.ServerRoot, _dbFilePath)} using schema version {CurrentSchemaVersion}");

            CreateTestAccounts(NumTestAccounts);

            return true;
        }

        /// <summary>
        /// Creates the specified number of test accounts.
        /// </summary>
        private void CreateTestAccounts(int numAccounts)
        {
            for (int i = 0; i < numAccounts; i++)
            {
                string email = $"test{i + 1}@test.com";
                string playerName = $"Player{i + 1}";
                string password = "123";

                DBAccount account = new(email, playerName, password);
                InsertAccount(account);
                Logger.Info($"Created test account {account}");
            }
        }

        /// <summary>
        /// Migrates an existing database file to the current schema if needed.
        /// </summary>
        private bool MigrateDatabaseFileToCurrentSchema()
        {
            using SQLiteConnection connection = GetConnection();

            int schemaVersion = GetSchemaVersion(connection);
            if (schemaVersion > CurrentSchemaVersion)
                return Logger.ErrorReturn(false, $"Initialize(): Existing database file uses unsupported schema version {schemaVersion} (current = {CurrentSchemaVersion})");

            if (schemaVersion < MinimumSchemaVersion)
            {
                Logger.Warn($"Found existing database file with legacy schema version {schemaVersion}, which is not supported by this version of MHServerEmu");
                
                // Need to dispose the connection before moving the database file so that the file is not in use.
                connection.Dispose();
                File.Move(_dbFilePath, $"{_dbFilePath}.old");
                
                InitializeDatabaseFile();
                return true;
            }

            Logger.Info($"Found existing database file with schema version {schemaVersion} (current = {CurrentSchemaVersion})");

            if (schemaVersion == CurrentSchemaVersion)
                return true;

            // Create a backup to fall back to if something goes wrong
            string backupDbPath = $"{_dbFilePath}.v{schemaVersion}";
            File.Copy(_dbFilePath, backupDbPath);

            bool success = true;

            while (schemaVersion < CurrentSchemaVersion)
            {
                Logger.Info($"Migrating version {schemaVersion} => {schemaVersion + 1}...");

                string migrationScript = SQLiteScripts.GetMigrationScript(schemaVersion);
                if (migrationScript == string.Empty)
                {
                    Logger.Error($"MigrateDatabaseFileToCurrentSchema(): Failed to get database migration script for version {schemaVersion}");
                    success = false;
                    break;
                }

                connection.Execute(migrationScript);
                SetSchemaVersion(connection, ++schemaVersion);
            }

            success &= GetSchemaVersion(connection) == CurrentSchemaVersion;

            if (success == false)
            {
                // Restore backup
                File.Delete(_dbFilePath);
                File.Move(backupDbPath, _dbFilePath);
                return Logger.ErrorReturn(false, "MigrateDatabaseFileToCurrentSchema(): Migration failed, backup restored");
            }
            else
            {
                // Clean up backup
                File.Delete(backupDbPath);
            }

            Logger.Info($"Successfully migrated to schema version {CurrentSchemaVersion}");
            return true;
        }

        private bool DoSavePlayerData(DBAccount account)
        {
            // Lock to prevent corruption if we are doing a backup (TODO: Make this better)
            lock (_writeLock)
            {
                using SQLiteConnection connection = GetConnection();

                // Use a transaction to make sure all data is saved
                using SQLiteTransaction transaction = connection.BeginTransaction();

                try
                {
            // Update player entity
                    if (account.Player != null)
                    {
                        DBRealmProfile realmProfile = ResolveActiveRealmProfile(connection, account);
                        long playerDbGuid = account.Player.DbGuid != 0 ? account.Player.DbGuid : account.Id;

                        if (realmProfile.PlayerDbGuid != playerDbGuid)
                        {
                            realmProfile.PlayerDbGuid = playerDbGuid;
                            UpdateRealmProfile(connection, realmProfile);
                        }

                        account.Player.DbGuid = playerDbGuid;
                        account.Player.RealmProfileId = realmProfile.RealmProfileId;

                        connection.Execute(@"INSERT OR IGNORE INTO Player (DbGuid, RealmProfileId) VALUES (@DbGuid, @RealmProfileId)", account.Player, transaction);
                        connection.Execute(@"UPDATE Player SET RealmProfileId=@RealmProfileId, ArchiveData=@ArchiveData, StartTarget=@StartTarget, AOIVolume=@AOIVolume,
                                            GazillioniteBalance=@GazillioniteBalance, LastLogoutTime=@LastLogoutTime WHERE DbGuid = @DbGuid",
                                            account.Player, transaction);
                    }
                    else
                    {
                        Logger.Warn($"DoSavePlayerData(): Attempted to save null player entity data for account {account}");
                    }

                    // Update inventory entities
                    SQLiteEntityTable avatarTable = SQLiteEntityTable.GetTable(DBEntityCategory.Avatar);
                    SQLiteEntityTable teamUpTable = SQLiteEntityTable.GetTable(DBEntityCategory.TeamUp);
                    SQLiteEntityTable itemTable = SQLiteEntityTable.GetTable(DBEntityCategory.Item);
                    SQLiteEntityTable controlledEntityTable = SQLiteEntityTable.GetTable(DBEntityCategory.ControlledEntity);

                    long playerContainerDbGuid = account.Player?.DbGuid ?? account.Id;

                    avatarTable.UpdateEntities(connection, transaction, playerContainerDbGuid, account.Avatars);
                    teamUpTable.UpdateEntities(connection, transaction, playerContainerDbGuid, account.TeamUps);
                    itemTable.UpdateEntities(connection, transaction, playerContainerDbGuid, account.Items);

                    foreach (DBEntity avatar in account.Avatars)
                    {
                        itemTable.UpdateEntities(connection, transaction, avatar.DbGuid, account.Items);
                        controlledEntityTable.UpdateEntities(connection, transaction, avatar.DbGuid, account.ControlledEntities);
                    }

                    foreach (DBEntity teamUp in account.TeamUps)
                    {
                        itemTable.UpdateEntities(connection, transaction, teamUp.DbGuid, account.Items);
                    }

                    transaction.Commit();
                }
                catch (Exception e)
                {
                    Logger.Warn($"DoSavePlayerData(): SQLite error for account [{account}]: {e.Message}");
                    transaction.Rollback();
                    return false;
                }

                Logger.Info($"Successfully written player data for account [{account}]");

                if (_backupInProgress == false && _backupTimer.Check())
                {
                    _backupInProgress = true;
                    Task.Run(CreateBackup);
                }

                return true;
            }
        }

        private static void InsertDefaultEternalRealmProfile(SQLiteConnection connection, DBAccount account)
        {
            if (TryGetRealmProfile(connection, account.Id, RealmType.Eternal, null, out _))
                return;

            connection.Execute(@"
INSERT OR IGNORE INTO RealmProfile (AccountId, RealmType, SeasonId, DisplayName, PlayerDbGuid, CreatedAtUtc, LastPlayedAtUtc, MigrationState)
VALUES (@AccountId, @RealmType, @SeasonId, @DisplayName, @PlayerDbGuid, @CreatedAtUtc, @LastPlayedAtUtc, @MigrationState)",
                new DBRealmProfile(account.Id, RealmType.Eternal, null, "Eternal", account.Id));
        }

        private static DBRealmProfile GetOrCreateEternalRealmProfile(SQLiteConnection connection, DBAccount account)
        {
            if (TryGetRealmProfile(connection, account.Id, RealmType.Eternal, null, out DBRealmProfile realmProfile))
                return realmProfile;

            InsertDefaultEternalRealmProfile(connection, account);
            TryGetRealmProfile(connection, account.Id, RealmType.Eternal, null, out realmProfile);
            return realmProfile;
        }

        private static DBRealmProfile ResolveActiveRealmProfile(SQLiteConnection connection, DBAccount account)
        {
            if (account.ActiveRealmProfileId.HasValue)
            {
                DBRealmProfile activeRealmProfile = connection.QueryFirstOrDefault<DBRealmProfile>(
                    "SELECT * FROM RealmProfile WHERE RealmProfileId = @RealmProfileId LIMIT 1",
                    new { RealmProfileId = account.ActiveRealmProfileId.Value });

                if (activeRealmProfile != null)
                {
                    account.ActiveRealmType = activeRealmProfile.RealmType;
                    account.ActiveSeasonId = activeRealmProfile.SeasonId;
                    return activeRealmProfile;
                }
            }

            if (account.ActiveRealmType == RealmType.Seasonal && string.IsNullOrWhiteSpace(account.ActiveSeasonId) == false)
            {
                if (TryGetRealmProfile(connection, account.Id, RealmType.Seasonal, account.ActiveSeasonId, out DBRealmProfile seasonalRealmProfile))
                {
                    account.ActiveRealmProfileId = seasonalRealmProfile.RealmProfileId;
                    return seasonalRealmProfile;
                }
            }

            DBRealmProfile eternalRealmProfile = GetOrCreateEternalRealmProfile(connection, account);
            account.ActiveRealmProfileId = eternalRealmProfile?.RealmProfileId;
            account.ActiveRealmType = RealmType.Eternal;
            account.ActiveSeasonId = null;
            return eternalRealmProfile;
        }

        private static bool TryGetRealmProfile(SQLiteConnection connection, long accountId, RealmType realmType, string seasonId, out DBRealmProfile realmProfile)
        {
            realmProfile = connection.QueryFirstOrDefault<DBRealmProfile>(
                @"SELECT * FROM RealmProfile
                  WHERE AccountId = @AccountId
                    AND RealmType = @RealmType
                    AND ((@SeasonId IS NULL AND SeasonId IS NULL) OR SeasonId = @SeasonId)
                  ORDER BY RealmProfileId
                  LIMIT 1",
                new
                {
                    AccountId = accountId,
                    RealmType = (int)realmType,
                    SeasonId = seasonId
                });

            return realmProfile != null;
        }

        private static void UpdateRealmProfile(SQLiteConnection connection, DBRealmProfile realmProfile)
        {
            connection.Execute(@"
UPDATE RealmProfile
SET AccountId=@AccountId, RealmType=@RealmType, SeasonId=@SeasonId, DisplayName=@DisplayName,
    PlayerDbGuid=@PlayerDbGuid, CreatedAtUtc=@CreatedAtUtc, LastPlayedAtUtc=@LastPlayedAtUtc, MigrationState=@MigrationState
WHERE RealmProfileId=@RealmProfileId", realmProfile);
        }

        /// <summary>
        /// Creates a backup of the database file using the SQLite backup API.
        /// </summary>
        private void CreateBackup()
        {
            try
            {
                Logger.Info("Starting database backup...");
                TimeSpan startTime = Clock.UnixTime;

                if (FileHelper.PrepareFileBackup(_dbFilePath, _maxBackupNumber, out string backupFilePath) == false)
                    return;

                using SQLiteConnection sourceConnection = GetConnection();
                using SQLiteConnection backupConnection = new($"Data Source={backupFilePath}");
                backupConnection.Open();
                sourceConnection.BackupDatabase(backupConnection, "main", "main", -1, null, -1);

                TimeSpan elapsed = Clock.UnixTime - startTime;
                Logger.Info($"Created database backup in {elapsed.TotalMilliseconds} ms");
            }
            catch (Exception e)
            {
                Logger.Warn($"CreateBackup(): SQLite error creating database backup: {e.Message}");
            }
            finally
            {
                _backupInProgress = false;
            }
        }

        /// <summary>
        /// Returns the user_version value of the current database file.
        /// </summary>
        private static int GetSchemaVersion(SQLiteConnection connection)
        {
            var queryResult = connection.Query<int>("PRAGMA user_version");
            if (queryResult.Any())
                return queryResult.First();

            return Logger.WarnReturn(-1, "GetSchemaVersion(): Failed to query user_version from the DB");
        }

        /// <summary>
        /// Sets the user_version value of the current database file.
        /// </summary>
        private static void SetSchemaVersion(SQLiteConnection connection, int version)
        {
            connection.Execute($"PRAGMA user_version = {version}");
        }
    }
}
