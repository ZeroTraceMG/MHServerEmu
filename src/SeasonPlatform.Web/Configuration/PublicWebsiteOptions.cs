namespace SeasonPlatform.Web.Configuration;

public sealed class PublicWebsiteOptions
{
    public const string SectionName = "PublicWebsite";

    public string ApiBaseUrl { get; set; } = "http://127.0.0.1:5000";
}
