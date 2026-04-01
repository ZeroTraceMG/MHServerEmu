using Microsoft.AspNetCore.Mvc;
using SeasonPlatform.Api.Services;
using SeasonPlatform.Contracts.Leaderboards;

namespace SeasonPlatform.Api.Controllers;

[ApiController]
[Route("api/leaderboards")]
public sealed class LeaderboardsController : ControllerBase
{
    private readonly LeaderboardReadService _leaderboardReadService;

    public LeaderboardsController(LeaderboardReadService leaderboardReadService)
    {
        _leaderboardReadService = leaderboardReadService;
    }

    [HttpGet("current")]
    [ProducesResponseType<PublicLeaderboardResponse>(StatusCodes.Status200OK)]
    public ActionResult<PublicLeaderboardResponse> GetCurrent()
    {
        return Ok(_leaderboardReadService.GetCurrentLeaderboard());
    }
}
