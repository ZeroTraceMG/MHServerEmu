namespace MHServerEmu.DatabaseAccess.Models
{
    public class DBSeasonDefinition
    {
        public string SeasonId { get; set; }
        public string Name { get; set; }
        public string Status { get; set; }
        public string Summary { get; set; }
        public long StartsAtUtc { get; set; }
        public long EndsAtUtc { get; set; }
        public long CreatedAtUtc { get; set; }
        public long UpdatedAtUtc { get; set; }

        public DBSeasonDefinition() { }

        public DBSeasonDefinition(string seasonId, string name, long startsAtUtc, long endsAtUtc, string status = "planned", string summary = "")
        {
            SeasonId = seasonId;
            Name = name;
            Status = status;
            Summary = summary;
            StartsAtUtc = startsAtUtc;
            EndsAtUtc = endsAtUtc;
            CreatedAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            UpdatedAtUtc = CreatedAtUtc;
        }

        public override string ToString()
        {
            return $"{SeasonId} ({Name}, {Status})";
        }
    }
}
