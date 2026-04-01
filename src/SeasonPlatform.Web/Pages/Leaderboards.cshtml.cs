using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using SeasonPlatform.Contracts.Leaderboards;
using SeasonPlatform.Web.Configuration;
using SeasonPlatform.Web.Services;

namespace SeasonPlatform.Web.Pages;

public sealed class LeaderboardsModel : PageModel
{
    private readonly LeaderboardApiClient _leaderboardApiClient;
    private readonly PublicWebsiteOptions _websiteOptions;

    public LeaderboardsModel(LeaderboardApiClient leaderboardApiClient, IOptions<PublicWebsiteOptions> websiteOptions)
    {
        _leaderboardApiClient = leaderboardApiClient;
        _websiteOptions = websiteOptions.Value;
    }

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

    public string ApiBaseUrl => _websiteOptions.ApiBaseUrl.TrimEnd('/');

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Leaderboard = await _leaderboardApiClient.GetCurrentAsync(cancellationToken);
    }
}
