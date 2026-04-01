namespace SeasonPlatform.Contracts.Seasons;

public sealed class RealmOverviewResponse
{
    public required int TotalRealmProfiles { get; init; }
    public required int EternalRealmProfiles { get; init; }
    public required int SeasonalRealmProfiles { get; init; }
    public required int CurrentSeasonParticipants { get; init; }
    public required string CurrentSeasonId { get; init; }
}
