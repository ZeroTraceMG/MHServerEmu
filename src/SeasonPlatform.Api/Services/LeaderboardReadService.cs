using Microsoft.Extensions.Options;
using SeasonPlatform.Api.Configuration;
using SeasonPlatform.Contracts.Leaderboards;
using System.Data.SQLite;

namespace SeasonPlatform.Api.Services;

public sealed class LeaderboardReadService
{
    private readonly PublicApiOptions _options;

    public LeaderboardReadService(IOptions<PublicApiOptions> options)
    {
        _options = options.Value;
    }

    public PublicLeaderboardResponse GetCurrentLeaderboard(int limit = 50)
    {
        string runtimePath = _options.EmulatorRuntimePath;
        string accountDbPath = Path.Combine(runtimePath, "Data", "Account.db");
        string leaderboardsDbPath = Path.Combine(runtimePath, "Data", "Leaderboards", "Leaderboards.db");

        if (File.Exists(leaderboardsDbPath) == false)
        {
            return new PublicLeaderboardResponse
            {
                Title = "Current Ladder",
                SourceStatus = "Nog geen leaderboarddatabase gevonden. Speel eerst content die leaderboard-scores opslaat.",
                HasData = false,
                TotalEntries = 0,
                TopScore = null,
                RefreshedAtUtc = DateTimeOffset.UtcNow,
                Entries = []
            };
        }

        using SQLiteConnection leaderboardsConnection = new($"Data Source={leaderboardsDbPath};Version=3;");
        leaderboardsConnection.Open();

        long? instanceId = null;
        string? prototypeName = null;

        using (SQLiteCommand command = leaderboardsConnection.CreateCommand())
        {
            command.CommandText = @"
SELECT l.PrototypeName, l.ActiveInstanceId
FROM Leaderboards l
WHERE l.ActiveInstanceId IS NOT NULL AND l.ActiveInstanceId > 0
ORDER BY l.StartTime DESC, l.LeaderboardId DESC
LIMIT 1;";

            using SQLiteDataReader reader = command.ExecuteReader();
            if (reader.Read())
            {
                prototypeName = reader["PrototypeName"] as string;
                instanceId = reader["ActiveInstanceId"] as long? ?? Convert.ToInt64(reader["ActiveInstanceId"]);
            }
        }

        if (instanceId is null)
        {
            return new PublicLeaderboardResponse
            {
                Title = "Current Ladder",
                SourceStatus = "Leaderboarddatabase bestaat, maar er is nog geen actieve instance met scores.",
                HasData = false,
                TotalEntries = 0,
                TopScore = null,
                RefreshedAtUtc = DateTimeOffset.UtcNow,
                Entries = []
            };
        }

        Dictionary<long, string> namesById = [];
        if (File.Exists(accountDbPath))
        {
            using SQLiteConnection accountConnection = new($"Data Source={accountDbPath};Version=3;");
            accountConnection.Open();

            using SQLiteCommand accountCommand = accountConnection.CreateCommand();
            accountCommand.CommandText = "SELECT Id, PlayerName FROM Account;";

            using SQLiteDataReader accountReader = accountCommand.ExecuteReader();
            while (accountReader.Read())
            {
                long id = Convert.ToInt64(accountReader["Id"]);
                string playerName = Convert.ToString(accountReader["PlayerName"]) ?? $"Player-{id}";
                namesById[id] = playerName;
            }
        }

        List<PublicLeaderboardEntryResponse> entries = [];

        using (SQLiteCommand entriesCommand = leaderboardsConnection.CreateCommand())
        {
            entriesCommand.CommandText = @"
SELECT ParticipantId, Score, HighScore
FROM Entries
WHERE InstanceId = @instanceId
ORDER BY Score DESC, HighScore DESC
LIMIT @limit;";

            entriesCommand.Parameters.AddWithValue("@instanceId", instanceId.Value);
            entriesCommand.Parameters.AddWithValue("@limit", limit);

            using SQLiteDataReader entriesReader = entriesCommand.ExecuteReader();
            int rank = 1;
            while (entriesReader.Read())
            {
                long participantId = Convert.ToInt64(entriesReader["ParticipantId"]);
                long score = Convert.ToInt64(entriesReader["Score"]);
                long highScore = Convert.ToInt64(entriesReader["HighScore"]);

                entries.Add(new PublicLeaderboardEntryResponse
                {
                    Rank = rank++,
                    PlayerName = namesById.TryGetValue(participantId, out string? playerName) ? playerName : $"Player-{participantId}",
                    Score = score,
                    HighScore = highScore
                });
            }
        }

        return new PublicLeaderboardResponse
        {
            Title = string.IsNullOrWhiteSpace(prototypeName) ? "Current Ladder" : prototypeName,
            SourceStatus = entries.Count > 0
                ? "Live gelezen uit de emulator leaderboarddatabase."
                : "Actieve leaderboard gevonden, maar er staan nog geen entries in.",
            HasData = entries.Count > 0,
            TotalEntries = entries.Count,
            TopScore = entries.Count > 0 ? entries[0].Score : null,
            RefreshedAtUtc = DateTimeOffset.UtcNow,
            Entries = entries
        };
    }
}
