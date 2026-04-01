using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SeasonPlatform.Api.Configuration;
using SeasonPlatform.Contracts.Registration;

namespace SeasonPlatform.Api.Services;

public sealed class EmulatorAccountClient
{
    private static readonly JsonSerializerOptions EmulatorJsonOptions = new()
    {
        PropertyNamingPolicy = null
    };

    private readonly HttpClient _httpClient;

    public EmulatorAccountClient(HttpClient httpClient, IOptions<PublicApiOptions> options)
    {
        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(options.Value.EmulatorAccountApiBaseUrl);
    }

    public async Task<EmulatorAccountCreateResult> CreateAccountAsync(CreateRegistrationRequest request, CancellationToken cancellationToken)
    {
        EmulatorAccountCreateRequest payload = new()
        {
            Email = request.Email,
            PlayerName = request.PlayerName,
            Password = request.Password
        };

        try
        {
            using StringContent content = new(JsonSerializer.Serialize(payload, EmulatorJsonOptions), Encoding.UTF8, "application/json");
            using HttpResponseMessage response = await _httpClient.PostAsync("/AccountManagement/Create", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            EmulatorAccountCreateResponse? result = await response.Content.ReadFromJsonAsync<EmulatorAccountCreateResponse>(cancellationToken: cancellationToken);
            int resultCode = result?.Result ?? 1;

            if (resultCode == 0)
            {
                return new(true, null);
            }

            return new(false, MapError(resultCode, request.Email, request.PlayerName));
        }
        catch (HttpRequestException)
        {
            return new(false, "De emulator accountservice is niet bereikbaar. Start eerst de gameserver.");
        }
    }

    private static string MapError(int resultCode, string email, string playerName)
    {
        return resultCode switch
        {
            3 => $"'{email}' is geen geldig e-mailadres.",
            4 => $"E-mailadres {email} bestaat al.",
            6 => "Spelernaam mag alleen alfanumerieke tekens bevatten en maximaal 16 tekens lang zijn.",
            7 => $"Spelernaam {playerName} bestaat al.",
            8 => "Wachtwoord moet tussen 3 en 64 tekens lang zijn.",
            _ => $"Account aanmaken mislukt. Result code: {resultCode}"
        };
    }

    public sealed record EmulatorAccountCreateResult(bool Success, string? ErrorMessage);

    private sealed class EmulatorAccountCreateRequest
    {
        public string Email { get; set; } = string.Empty;
        public string PlayerName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    private sealed class EmulatorAccountCreateResponse
    {
        public int Result { get; set; }
    }
}
