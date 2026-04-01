using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using SeasonPlatform.Contracts.Registration;
using SeasonPlatform.Web.Configuration;

namespace SeasonPlatform.Web.Services;

public sealed class RegistrationApiClient
{
    private readonly HttpClient _httpClient;

    public RegistrationApiClient(HttpClient httpClient, IOptions<PublicWebsiteOptions> options)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(options.Value.ApiBaseUrl);
    }

    public async Task<RegistrationApiResult> CreateAsync(CreateRegistrationRequest request, CancellationToken cancellationToken)
    {
        using HttpResponseMessage response = await _httpClient.PostAsJsonAsync("/api/registrations", request, cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            RegistrationResponse? payload = await response.Content.ReadFromJsonAsync<RegistrationResponse>(cancellationToken: cancellationToken);
            return new RegistrationApiResult(true, payload, null);
        }

        ProblemDetailsPayload? problem = await response.Content.ReadFromJsonAsync<ProblemDetailsPayload>(cancellationToken: cancellationToken);
        return new RegistrationApiResult(false, null, problem?.Detail ?? "Registratie naar de API is mislukt.");
    }

    public sealed record RegistrationApiResult(bool Success, RegistrationResponse? Registration, string? ErrorMessage);

    private sealed class ProblemDetailsPayload
    {
        public string? Detail { get; set; }
    }
}
