using Microsoft.AspNetCore.Mvc;
using SeasonPlatform.Api.Services;
using SeasonPlatform.Contracts.Seasons;

namespace SeasonPlatform.Api.Controllers;

[ApiController]
[Route("api/seasons")]
public sealed class SeasonsController : ControllerBase
{
    private readonly SeasonReadService _seasonReadService;

    public SeasonsController(SeasonReadService seasonReadService)
    {
        _seasonReadService = seasonReadService;
    }

    [HttpGet("current")]
    [ProducesResponseType<CurrentSeasonResponse>(StatusCodes.Status200OK)]
    public ActionResult<CurrentSeasonResponse> GetCurrentSeason()
    {
        return Ok(_seasonReadService.GetCurrentSeason());
    }
}
