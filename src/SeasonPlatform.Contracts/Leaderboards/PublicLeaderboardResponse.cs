namespace SeasonPlatform.Contracts.Leaderboards;

public sealed class PublicLeaderboardResponse
{
    public required string Title { get; init; }
    public required string SourceStatus { get; init; }
    public required bool HasData { get; init; }
    public required int TotalEntries { get; init; }
    public required long? TopScore { get; init; }
    public required DateTimeOffset RefreshedAtUtc { get; init; }
    public required IReadOnlyList<PublicLeaderboardEntryResponse> Entries { get; init; }
}
