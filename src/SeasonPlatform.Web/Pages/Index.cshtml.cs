using Microsoft.AspNetCore.Mvc.RazorPages;
using SeasonPlatform.Contracts.Leaderboards;
using SeasonPlatform.Contracts.Seasons;
using SeasonPlatform.Web.Services;

namespace SeasonPlatform.Web.Pages;

public sealed class IndexModel : PageModel
{
    private readonly SeasonsApiClient _seasonsApiClient;
    private readonly LeaderboardApiClient _leaderboardApiClient;

    public IndexModel(SeasonsApiClient seasonsApiClient, LeaderboardApiClient leaderboardApiClient)
    {
        _seasonsApiClient = seasonsApiClient;
        _leaderboardApiClient = leaderboardApiClient;
    }

    public CurrentSeasonResponse Season { get; private set; } = new()
    {
        SeasonId = "season-001",
        Name = "Season 1",
        Status = "planned",
        StartsAtUtc = new DateTimeOffset(2026, 4, 8, 0, 0, 0, TimeSpan.Zero),
        EndsAtUtc = new DateTimeOffset(2026, 6, 3, 0, 0, 0, TimeSpan.Zero),
        DurationDays = 56,
        Summary = "De publieke season platform home draait lokaal tegen de echte API.",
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

    public PublicLeaderboardResponse Leaderboard { get; private set; } = new()
    {
        Title = "Current Ladder",
        SourceStatus = "Nog niet geladen.",
        HasData = false,
        TotalEntries = 0,
        TopScore = null,
        RefreshedAtUtc = DateTimeOffset.UtcNow,
        Entries = []
    };

    public string SeasonWindow => $"{Season.StartsAtUtc:dd MMM yyyy} to {Season.EndsAtUtc:dd MMM yyyy}";

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Season = await _seasonsApiClient.GetCurrentAsync(cancellationToken);
        Leaderboard = await _leaderboardApiClient.GetCurrentAsync(cancellationToken);
    }
}
