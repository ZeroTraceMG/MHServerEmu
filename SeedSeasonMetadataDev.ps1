$ErrorActionPreference = "Stop"

$root = "C:\app\marvel\MHServerEmu"
$runtimePath = Join-Path $root "src\MHServerEmu\bin\x64\Release\net8.0"
$accountDbPath = Join-Path $runtimePath "Data\Account.db"
$sqliteDll = Join-Path $root "dep\System.Data.SQLite\System.Data.SQLite.dll"
$sqliteInteropPath = Join-Path $root "src\MHServerEmu.DatabaseAccess\Interop\win-x64"

if (-not (Test-Path $accountDbPath)) {
    throw "Account.db niet gevonden op $accountDbPath"
}

Add-Type -Path $sqliteDll
$env:PATH = "$sqliteInteropPath;$env:PATH"

$connection = New-Object System.Data.SQLite.SQLiteConnection("Data Source=$accountDbPath;Version=3;")
$connection.Open()

try {
    $columnCheck = $connection.CreateCommand()
    $columnCheck.CommandText = "PRAGMA table_info(Player);"
    $reader = $columnCheck.ExecuteReader()
    $hasRealmProfileId = $false
    while ($reader.Read()) {
        if ($reader["name"] -eq "RealmProfileId") {
            $hasRealmProfileId = $true
            break
        }
    }
    $reader.Close()

    if (-not $hasRealmProfileId) {
        $alterPlayer = $connection.CreateCommand()
        $alterPlayer.CommandText = "ALTER TABLE Player ADD COLUMN RealmProfileId INTEGER;"
        [void]$alterPlayer.ExecuteNonQuery()
    }

    $command = $connection.CreateCommand()
    $command.CommandText = @"
CREATE TABLE IF NOT EXISTS SeasonDefinition (
    SeasonId TEXT NOT NULL UNIQUE,
    Name TEXT NOT NULL,
    Status TEXT NOT NULL,
    Summary TEXT,
    StartsAtUtc INTEGER NOT NULL,
    EndsAtUtc INTEGER NOT NULL,
    CreatedAtUtc INTEGER NOT NULL,
    UpdatedAtUtc INTEGER NOT NULL,
    PRIMARY KEY(SeasonId)
);

CREATE TABLE IF NOT EXISTS RealmProfile (
    RealmProfileId INTEGER NOT NULL UNIQUE,
    AccountId INTEGER NOT NULL,
    RealmType INTEGER NOT NULL,
    SeasonId TEXT,
    DisplayName TEXT,
    PlayerDbGuid INTEGER,
    CreatedAtUtc INTEGER NOT NULL,
    LastPlayedAtUtc INTEGER NOT NULL,
    MigrationState INTEGER NOT NULL,
    PRIMARY KEY(RealmProfileId)
);

CREATE INDEX IF NOT EXISTS IX_Player_RealmProfileId ON Player (RealmProfileId);
CREATE INDEX IF NOT EXISTS IX_RealmProfile_AccountId ON RealmProfile (AccountId);
"@
    [void]$command.ExecuteNonQuery()

    $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $start = [DateTimeOffset]::UtcNow.AddDays(-1).ToUnixTimeSeconds()
    $end = [DateTimeOffset]::UtcNow.AddDays(55).ToUnixTimeSeconds()

    $upsertSeason = $connection.CreateCommand()
    $upsertSeason.CommandText = @"
INSERT INTO SeasonDefinition (SeasonId, Name, Status, Summary, StartsAtUtc, EndsAtUtc, CreatedAtUtc, UpdatedAtUtc)
VALUES (@SeasonId, @Name, @Status, @Summary, @StartsAtUtc, @EndsAtUtc, @CreatedAtUtc, @UpdatedAtUtc)
ON CONFLICT(SeasonId) DO UPDATE SET
    Name = excluded.Name,
    Status = excluded.Status,
    Summary = excluded.Summary,
    StartsAtUtc = excluded.StartsAtUtc,
    EndsAtUtc = excluded.EndsAtUtc,
    UpdatedAtUtc = excluded.UpdatedAtUtc;
"@
    $upsertSeason.Parameters.AddWithValue("@SeasonId", "season-001") | Out-Null
    $upsertSeason.Parameters.AddWithValue("@Name", "Season 1 Realm Split Test") | Out-Null
    $upsertSeason.Parameters.AddWithValue("@Status", "active") | Out-Null
    $upsertSeason.Parameters.AddWithValue("@Summary", "Dev season metadata loaded from Account.db to validate seasonal and eternal separation groundwork.") | Out-Null
    $upsertSeason.Parameters.AddWithValue("@StartsAtUtc", $start) | Out-Null
    $upsertSeason.Parameters.AddWithValue("@EndsAtUtc", $end) | Out-Null
    $upsertSeason.Parameters.AddWithValue("@CreatedAtUtc", $now) | Out-Null
    $upsertSeason.Parameters.AddWithValue("@UpdatedAtUtc", $now) | Out-Null
    [void]$upsertSeason.ExecuteNonQuery()

    $insertRealmProfiles = $connection.CreateCommand()
    $insertRealmProfiles.CommandText = @"
INSERT OR IGNORE INTO RealmProfile (AccountId, RealmType, SeasonId, DisplayName, PlayerDbGuid, CreatedAtUtc, LastPlayedAtUtc, MigrationState)
SELECT Id, 0, NULL, 'Eternal', Id, @Now, 0, 0
FROM Account;
"@
    $insertRealmProfiles.Parameters.AddWithValue("@Now", $now) | Out-Null
    [void]$insertRealmProfiles.ExecuteNonQuery()

    $dedupeEternal = $connection.CreateCommand()
    $dedupeEternal.CommandText = @"
DELETE FROM RealmProfile
WHERE RealmProfileId NOT IN (
    SELECT MIN(RealmProfileId)
    FROM RealmProfile
    WHERE RealmType = 0 AND SeasonId IS NULL
    GROUP BY AccountId
)
AND RealmType = 0
AND SeasonId IS NULL;
"@
    [void]$dedupeEternal.ExecuteNonQuery()

    $seasonalAccountsCommand = $connection.CreateCommand()
    $seasonalAccountsCommand.CommandText = @"
SELECT Id
FROM Account
ORDER BY Id
LIMIT 3;
"@
    $seasonalAccounts = New-Object System.Collections.Generic.List[long]
    $seasonalReader = $seasonalAccountsCommand.ExecuteReader()
    while ($seasonalReader.Read()) {
        $seasonalAccounts.Add([long]$seasonalReader["Id"])
    }
    $seasonalReader.Close()

    $counter = 0

    foreach ($accountId in $seasonalAccounts) {
        $existingSeasonal = $connection.CreateCommand()
        $existingSeasonal.CommandText = "SELECT RealmProfileId, PlayerDbGuid FROM RealmProfile WHERE AccountId = @AccountId AND RealmType = 1 AND SeasonId = 'season-001' LIMIT 1;"
        $existingSeasonal.Parameters.AddWithValue("@AccountId", $accountId) | Out-Null
        $existingReader = $existingSeasonal.ExecuteReader()
        $realmProfileId = $null
        $existingPlayerDbGuid = $null
        if ($existingReader.Read()) {
            $realmProfileId = [int64]$existingReader["RealmProfileId"]
            if ($existingReader["PlayerDbGuid"] -ne [DBNull]::Value) {
                $existingPlayerDbGuid = [int64]$existingReader["PlayerDbGuid"]
            }
        }
        $existingReader.Close()

        if ($null -eq $realmProfileId) {
            $counter++
            $playerDbGuidUnsigned = ([uint64]2 -shl 60) -bor (([uint64][DateTimeOffset]::UtcNow.ToUnixTimeSeconds() -band 0xFFFFFFFF) -shl 16) -bor ([uint64]$counter -band 0xFFFF)
            $playerDbGuid = [int64]$playerDbGuidUnsigned

            $insertSeasonalProfiles = $connection.CreateCommand()
            $insertSeasonalProfiles.CommandText = @"
INSERT INTO RealmProfile (AccountId, RealmType, SeasonId, DisplayName, PlayerDbGuid, CreatedAtUtc, LastPlayedAtUtc, MigrationState)
VALUES (@AccountId, 1, 'season-001', 'Season 1 Realm Split Test', @PlayerDbGuid, @Now, 0, 0);
"@
            $insertSeasonalProfiles.Parameters.AddWithValue("@AccountId", $accountId) | Out-Null
            $insertSeasonalProfiles.Parameters.AddWithValue("@PlayerDbGuid", $playerDbGuid) | Out-Null
            $insertSeasonalProfiles.Parameters.AddWithValue("@Now", $now) | Out-Null
            [void]$insertSeasonalProfiles.ExecuteNonQuery()

            $insertSeasonalPlayer = $connection.CreateCommand()
            $insertSeasonalPlayer.CommandText = @"
INSERT OR IGNORE INTO Player (DbGuid, RealmProfileId, ArchiveData, StartTarget, AOIVolume, GazillioniteBalance, LastLogoutTime)
SELECT @PlayerDbGuid, RealmProfileId, X'', 15338215617681369199, 3200, -1, 0
FROM RealmProfile
WHERE AccountId = @AccountId AND RealmType = 1 AND SeasonId = 'season-001';
"@
            $insertSeasonalPlayer.Parameters.AddWithValue("@PlayerDbGuid", $playerDbGuid) | Out-Null
            $insertSeasonalPlayer.Parameters.AddWithValue("@AccountId", $accountId) | Out-Null
            [void]$insertSeasonalPlayer.ExecuteNonQuery()
        }
        elseif ($null -eq $existingPlayerDbGuid -or $existingPlayerDbGuid -eq 0) {
            $counter++
            $playerDbGuidUnsigned = ([uint64]2 -shl 60) -bor (([uint64][DateTimeOffset]::UtcNow.ToUnixTimeSeconds() -band 0xFFFFFFFF) -shl 16) -bor ([uint64]$counter -band 0xFFFF)
            $playerDbGuid = [int64]$playerDbGuidUnsigned

            $updateSeasonalProfile = $connection.CreateCommand()
            $updateSeasonalProfile.CommandText = @"
UPDATE RealmProfile
SET PlayerDbGuid = @PlayerDbGuid
WHERE RealmProfileId = @RealmProfileId;
"@
            $updateSeasonalProfile.Parameters.AddWithValue("@PlayerDbGuid", $playerDbGuid) | Out-Null
            $updateSeasonalProfile.Parameters.AddWithValue("@RealmProfileId", $realmProfileId) | Out-Null
            [void]$updateSeasonalProfile.ExecuteNonQuery()

            $insertSeasonalPlayer = $connection.CreateCommand()
            $insertSeasonalPlayer.CommandText = @"
INSERT OR IGNORE INTO Player (DbGuid, RealmProfileId, ArchiveData, StartTarget, AOIVolume, GazillioniteBalance, LastLogoutTime)
VALUES (@PlayerDbGuid, @RealmProfileId, X'', 15338215617681369199, 3200, -1, 0);
"@
            $insertSeasonalPlayer.Parameters.AddWithValue("@PlayerDbGuid", $playerDbGuid) | Out-Null
            $insertSeasonalPlayer.Parameters.AddWithValue("@RealmProfileId", $realmProfileId) | Out-Null
            [void]$insertSeasonalPlayer.ExecuteNonQuery()
        }
        else {
            $ensureSeasonalPlayer = $connection.CreateCommand()
            $ensureSeasonalPlayer.CommandText = @"
INSERT OR IGNORE INTO Player (DbGuid, RealmProfileId, ArchiveData, StartTarget, AOIVolume, GazillioniteBalance, LastLogoutTime)
VALUES (@PlayerDbGuid, @RealmProfileId, X'', 15338215617681369199, 3200, -1, 0);
"@
            $ensureSeasonalPlayer.Parameters.AddWithValue("@PlayerDbGuid", $existingPlayerDbGuid) | Out-Null
            $ensureSeasonalPlayer.Parameters.AddWithValue("@RealmProfileId", $realmProfileId) | Out-Null
            [void]$ensureSeasonalPlayer.ExecuteNonQuery()
        }
    }

    $dedupeSeasonal = $connection.CreateCommand()
    $dedupeSeasonal.CommandText = @"
DELETE FROM RealmProfile
WHERE RealmProfileId NOT IN (
    SELECT MIN(RealmProfileId)
    FROM RealmProfile
    WHERE RealmType = 1 AND SeasonId = 'season-001'
    GROUP BY AccountId, SeasonId
)
AND RealmType = 1
AND SeasonId = 'season-001';
"@
    [void]$dedupeSeasonal.ExecuteNonQuery()

    $syncSeasonalPlayers = $connection.CreateCommand()
    $syncSeasonalPlayers.CommandText = @"
UPDATE Player
SET RealmProfileId = (
    SELECT rp.RealmProfileId
    FROM RealmProfile rp
    WHERE rp.PlayerDbGuid = Player.DbGuid
      AND rp.RealmType = 1
      AND rp.SeasonId = 'season-001'
    LIMIT 1
)
WHERE DbGuid IN (
    SELECT PlayerDbGuid
    FROM RealmProfile
    WHERE RealmType = 1
      AND SeasonId = 'season-001'
      AND PlayerDbGuid IS NOT NULL
);
"@
    [void]$syncSeasonalPlayers.ExecuteNonQuery()

    $countSeasons = $connection.CreateCommand()
    $countSeasons.CommandText = "SELECT COUNT(1) FROM SeasonDefinition;"
    $seasonCount = [int]$countSeasons.ExecuteScalar()

    $countRealms = $connection.CreateCommand()
    $countRealms.CommandText = "SELECT COUNT(1) FROM RealmProfile;"
    $realmCount = [int]$countRealms.ExecuteScalar()

    Write-Host "Season metadata seed klaar."
    Write-Host "Account DB: $accountDbPath"
    Write-Host "SeasonDefinition rows: $seasonCount"
    Write-Host "RealmProfile rows: $realmCount"
}
finally {
    $connection.Close()
}
