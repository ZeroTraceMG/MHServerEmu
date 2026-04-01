using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SeasonPlatform.Api.Configuration;
using SeasonPlatform.Contracts.Api;

namespace SeasonPlatform.Api.Controllers;

[ApiController]
[Route("api/platform")]
public sealed class PlatformController : ControllerBase
{
    private readonly PublicApiOptions _options;

    public PlatformController(IOptions<PublicApiOptions> options)
    {
        _options = options.Value;
    }

    [HttpGet]
    [ProducesResponseType<ApiInfoResponse>(StatusCodes.Status200OK)]
    public ActionResult<ApiInfoResponse> GetInfo()
    {
        ApiInfoResponse response = new()
        {
            ApplicationName = "SeasonPlatform.Api",
            EnvironmentName = _options.EnvironmentName,
            Version = typeof(PlatformController).Assembly.GetName().Version?.ToString() ?? "1.0.0",
            PublicBaseUrl = _options.PublicBaseUrl,
            Features = new[]
            {
                "registration",
                "public-leaderboards",
                "season-metadata",
                "realtime-updates"
            }
        };

        return Ok(response);
    }
}
