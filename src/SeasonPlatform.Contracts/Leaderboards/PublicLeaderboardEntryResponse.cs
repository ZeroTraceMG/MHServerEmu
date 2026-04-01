namespace SeasonPlatform.Contracts.Leaderboards;

public sealed class PublicLeaderboardEntryResponse
{
    public required int Rank { get; init; }
    public required string PlayerName { get; init; }
    public required long Score { get; init; }
    public required long HighScore { get; init; }
}
