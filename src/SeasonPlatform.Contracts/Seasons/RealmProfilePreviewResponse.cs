namespace SeasonPlatform.Contracts.Seasons;

public sealed class RealmProfilePreviewResponse
{
    public required string PlayerName { get; init; }
    public required string RealmType { get; init; }
    public required string? SeasonId { get; init; }
    public required string DisplayName { get; init; }
    public required string? PlayerDbGuidHex { get; init; }
}
