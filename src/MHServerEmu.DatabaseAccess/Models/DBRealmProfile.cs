namespace MHServerEmu.DatabaseAccess.Models
{
    public enum RealmType
    {
        Eternal = 0,
        Seasonal = 1,
    }

    public enum RealmMigrationState
    {
        Active = 0,
        PendingMerge = 1,
        Merged = 2,
        Archived = 3,
    }

    public class DBRealmProfile
    {
        public long RealmProfileId { get; set; }
        public long AccountId { get; set; }
        public RealmType RealmType { get; set; }
        public string SeasonId { get; set; }
        public string DisplayName { get; set; }
        public long? PlayerDbGuid { get; set; }
        public long CreatedAtUtc { get; set; }
        public long LastPlayedAtUtc { get; set; }
        public RealmMigrationState MigrationState { get; set; }

        public DBRealmProfile() { }

        public DBRealmProfile(long accountId, RealmType realmType, string seasonId = null, string displayName = null, long? playerDbGuid = null)
        {
            AccountId = accountId;
            RealmType = realmType;
            SeasonId = seasonId;
            DisplayName = displayName ?? realmType.ToString();
            PlayerDbGuid = playerDbGuid;
            CreatedAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            LastPlayedAtUtc = 0;
            MigrationState = RealmMigrationState.Active;
        }

        public override string ToString()
        {
            string seasonLabel = string.IsNullOrWhiteSpace(SeasonId) ? "eternal" : SeasonId;
            return $"RealmProfile(account=0x{AccountId:X}, realm={RealmType}, season={seasonLabel}, playerDbGuid=0x{PlayerDbGuid ?? 0:X})";
        }
    }
}
