namespace SeasonPlatform.Api.Configuration;

public sealed class PublicApiOptions
{
    public const string SectionName = "PublicApi";

    public string PublicBaseUrl { get; set; } = "https://localhost";

    public string EnvironmentName { get; set; } = "Development";

    public string EmulatorAccountApiBaseUrl { get; set; } = "http://localhost:8080";

    public string EmulatorRuntimePath { get; set; } = @"C:\app\marvel\MHServerEmu\src\MHServerEmu\bin\x64\Release\net8.0";
}
