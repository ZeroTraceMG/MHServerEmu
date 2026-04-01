namespace SeasonPlatform.Contracts.Seasons;

public sealed class CurrentSeasonResponse
{
    public required string SeasonId { get; init; }
    public required string Name { get; init; }
    public required string Status { get; init; }
    public required DateTimeOffset StartsAtUtc { get; init; }
    public required DateTimeOffset EndsAtUtc { get; init; }
    public required int DurationDays { get; init; }
    public required string Summary { get; init; }
    public required RealmOverviewResponse RealmOverview { get; init; }
    public required IReadOnlyList<RealmProfilePreviewResponse> RealmPreview { get; init; }
}
