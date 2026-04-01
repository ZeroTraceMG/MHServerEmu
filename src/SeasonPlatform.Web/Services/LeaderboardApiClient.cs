using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using SeasonPlatform.Contracts.Leaderboards;
using SeasonPlatform.Web.Configuration;

namespace SeasonPlatform.Web.Services;

public sealed class LeaderboardApiClient
{
    private readonly HttpClient _httpClient;

    public LeaderboardApiClient(HttpClient httpClient, IOptions<PublicWebsiteOptions> options)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(options.Value.ApiBaseUrl);
    }

    public async Task<PublicLeaderboardResponse> GetCurrentAsync(CancellationToken cancellationToken)
    {
        PublicLeaderboardResponse? response = await _httpClient.GetFromJsonAsync<PublicLeaderboardResponse>("/api/leaderboards/current", cancellationToken);

        return response ?? new PublicLeaderboardResponse
        {
            Title = "Current Ladder",
            SourceStatus = "Geen data beschikbaar.",
            HasData = false,
            TotalEntries = 0,
            TopScore = null,
            RefreshedAtUtc = DateTimeOffset.UtcNow,
            Entries = []
        };
    }
}
