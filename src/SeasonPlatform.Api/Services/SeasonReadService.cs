using Microsoft.Extensions.Options;
using SeasonPlatform.Api.Configuration;
using SeasonPlatform.Contracts.Seasons;
using System.Data.SQLite;

namespace SeasonPlatform.Api.Services;

public sealed class SeasonReadService
{
    private readonly PublicApiOptions _options;

    public SeasonReadService(IOptions<PublicApiOptions> options)
    {
        _options = options.Value;
    }

    public CurrentSeasonResponse GetCurrentSeason()
    {
        string accountDbPath = Path.Combine(_options.EmulatorRuntimePath, "Data", "Account.db");
        if (File.Exists(accountDbPath) == false)
            return GetFallbackSeason();

        using SQLiteConnection connection = new($"Data Source={accountDbPath};Version=3;");
        connection.Open();

        if (TableExists(connection, "SeasonDefinition") == false)
            return GetFallbackSeason();

        using SQLiteCommand command = connection.CreateCommand();
        command.CommandText = @"
SELECT SeasonId, Name, Status, Summary, StartsAtUtc, EndsAtUtc
FROM SeasonDefinition
ORDER BY
    CASE Status
        WHEN 'active' THEN 0
        WHEN 'planned' THEN 1
        ELSE 2
    END,
    StartsAtUtc ASC
LIMIT 1;";

        using SQLiteDataReader reader = command.ExecuteReader();
        if (reader.Read() == false)
            return GetFallbackSeason();

        string seasonId = Convert.ToString(reader["SeasonId"]) ?? "season-001";
        string name = Convert.ToString(reader["Name"]) ?? "Season 1";
        string status = Convert.ToString(reader["Status"]) ?? "planned";
        string summary = Convert.ToString(reader["Summary"]) ?? "Seizoensmetadata geladen uit de runtime database.";
        long startsAtUtc = Convert.ToInt64(reader["StartsAtUtc"]);
        long endsAtUtc = Convert.ToInt64(reader["EndsAtUtc"]);
        RealmOverviewResponse realmOverview = GetRealmOverview(connection, seasonId);
        IReadOnlyList<RealmProfilePreviewResponse> realmPreview = GetRealmPreview(connection, seasonId);

        return new CurrentSeasonResponse
        {
            SeasonId = seasonId,
            Name = name,
            Status = status,
            StartsAtUtc = DateTimeOffset.FromUnixTimeSeconds(startsAtUtc),
            EndsAtUtc = DateTimeOffset.FromUnixTimeSeconds(endsAtUtc),
            DurationDays = (int)Math.Max(1, (endsAtUtc - startsAtUtc) / 86400),
            Summary = summary,
            RealmOverview = realmOverview,
            RealmPreview = realmPreview
        };
    }

    private static RealmOverviewResponse GetRealmOverview(SQLiteConnection connection, string currentSeasonId)
    {
        if (TableExists(connection, "RealmProfile") == false)
        {
            return new RealmOverviewResponse
            {
                TotalRealmProfiles = 0,
                EternalRealmProfiles = 0,
                SeasonalRealmProfiles = 0,
                CurrentSeasonParticipants = 0,
                CurrentSeasonId = currentSeasonId
            };
        }

        using SQLiteCommand command = connection.CreateCommand();
        command.CommandText = @"
SELECT
    COUNT(1) AS TotalRealmProfiles,
    SUM(CASE WHEN RealmType = 0 THEN 1 ELSE 0 END) AS EternalRealmProfiles,
    SUM(CASE WHEN RealmType = 1 THEN 1 ELSE 0 END) AS SeasonalRealmProfiles,
    SUM(CASE WHEN RealmType = 1 AND SeasonId = @seasonId THEN 1 ELSE 0 END) AS CurrentSeasonParticipants
FROM RealmProfile;";
        command.Parameters.AddWithValue("@seasonId", currentSeasonId);

        using SQLiteDataReader reader = command.ExecuteReader();
        if (reader.Read() == false)
        {
            return new RealmOverviewResponse
            {
                TotalRealmProfiles = 0,
                EternalRealmProfiles = 0,
                SeasonalRealmProfiles = 0,
                CurrentSeasonParticipants = 0,
                CurrentSeasonId = currentSeasonId
            };
        }

        return new RealmOverviewResponse
        {
            TotalRealmProfiles = Convert.ToInt32(reader["TotalRealmProfiles"]),
            EternalRealmProfiles = Convert.ToInt32(reader["EternalRealmProfiles"]),
            SeasonalRealmProfiles = Convert.ToInt32(reader["SeasonalRealmProfiles"]),
            CurrentSeasonParticipants = Convert.ToInt32(reader["CurrentSeasonParticipants"]),
            CurrentSeasonId = currentSeasonId
        };
    }

    private static IReadOnlyList<RealmProfilePreviewResponse> GetRealmPreview(SQLiteConnection connection, string currentSeasonId)
    {
        if (TableExists(connection, "RealmProfile") == false)
            return [];

        List<RealmProfilePreviewResponse> preview = [];

        using SQLiteCommand command = connection.CreateCommand();
        command.CommandText = @"
SELECT a.PlayerName, rp.RealmType, rp.SeasonId, rp.DisplayName, rp.PlayerDbGuid
FROM RealmProfile rp
INNER JOIN Account a ON a.Id = rp.AccountId
WHERE rp.SeasonId = @seasonId OR rp.SeasonId IS NULL
ORDER BY
    CASE WHEN rp.SeasonId = @seasonId THEN 0 ELSE 1 END,
    rp.RealmType DESC,
    a.PlayerName ASC
LIMIT 6;";
        command.Parameters.AddWithValue("@seasonId", currentSeasonId);

        using SQLiteDataReader reader = command.ExecuteReader();
        while (reader.Read())
        {
            preview.Add(new RealmProfilePreviewResponse
            {
                PlayerName = Convert.ToString(reader["PlayerName"]) ?? "Unknown",
                RealmType = Convert.ToInt32(reader["RealmType"]) == 1 ? "Seasonal" : "Eternal",
                SeasonId = reader["SeasonId"] is DBNull ? null : Convert.ToString(reader["SeasonId"]),
                DisplayName = Convert.ToString(reader["DisplayName"]) ?? "Realm",
                PlayerDbGuidHex = reader["PlayerDbGuid"] is DBNull ? null : $"0x{Convert.ToInt64(reader["PlayerDbGuid"]):X}"
            });
        }

        return preview;
    }

    private static bool TableExists(SQLiteConnection connection, string tableName)
    {
        using SQLiteCommand command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(1) FROM sqlite_master WHERE type='table' AND name = @tableName;";
        command.Parameters.AddWithValue("@tableName", tableName);
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    private static CurrentSeasonResponse GetFallbackSeason()
    {
        DateTimeOffset startsAtUtc = DateTimeOffset.UtcNow.Date.AddDays(7);
        DateTimeOffset endsAtUtc = startsAtUtc.AddDays(56);

        return new CurrentSeasonResponse
        {
            SeasonId = "season-001",
            Name = "Season 1",
            Status = "planned",
            StartsAtUtc = startsAtUtc,
            EndsAtUtc = endsAtUtc,
            DurationDays = 56,
            Summary = "Initial placeholder season used to wire website, API, ladder sync, and reward flow.",
            RealmOverview = new RealmOverviewResponse
            {
                TotalRealmProfiles = 0,
                EternalRealmProfiles = 0,
                SeasonalRealmProfiles = 0,
                CurrentSeasonParticipants = 0,
                CurrentSeasonId = "season-001"
            },
            RealmPreview = []
        };
    }
}
