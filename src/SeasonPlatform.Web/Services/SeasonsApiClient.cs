using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using SeasonPlatform.Contracts.Seasons;
using SeasonPlatform.Web.Configuration;

namespace SeasonPlatform.Web.Services;

public sealed class SeasonsApiClient
{
    private readonly HttpClient _httpClient;

    public SeasonsApiClient(HttpClient httpClient, IOptions<PublicWebsiteOptions> options)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(options.Value.ApiBaseUrl);
    }

    public async Task<CurrentSeasonResponse> GetCurrentAsync(CancellationToken cancellationToken)
    {
        CurrentSeasonResponse? response = await _httpClient.GetFromJsonAsync<CurrentSeasonResponse>("/api/seasons/current", cancellationToken);

        return response ?? new CurrentSeasonResponse
        {
            SeasonId = "season-001",
            Name = "Season 1",
            Status = "planned",
            StartsAtUtc = DateTimeOffset.UtcNow.Date.AddDays(7),
            EndsAtUtc = DateTimeOffset.UtcNow.Date.AddDays(63),
            DurationDays = 56,
            Summary = "Seizoensinformatie is tijdelijk niet beschikbaar.",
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
