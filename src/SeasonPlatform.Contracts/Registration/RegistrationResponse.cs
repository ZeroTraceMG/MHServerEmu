namespace SeasonPlatform.Contracts.Registration;

public sealed class RegistrationResponse
{
    public required string RegistrationId { get; init; }
    public required string Email { get; init; }
    public required string PlayerName { get; init; }
    public required string Region { get; init; }
    public required string Status { get; init; }
    public required string Message { get; init; }
    public required DateTimeOffset CreatedAtUtc { get; init; }
}
