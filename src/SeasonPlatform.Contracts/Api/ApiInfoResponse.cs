namespace SeasonPlatform.Contracts.Api;

public sealed class ApiInfoResponse
{
    public required string ApplicationName { get; init; }
    public required string EnvironmentName { get; init; }
    public required string Version { get; init; }
    public required string PublicBaseUrl { get; init; }
    public required IReadOnlyList<string> Features { get; init; }
}
