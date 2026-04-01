using Microsoft.AspNetCore.Mvc;
using SeasonPlatform.Contracts.Registration;
using SeasonPlatform.Api.Services;

namespace SeasonPlatform.Api.Controllers;

[ApiController]
[Route("api/registrations")]
public sealed class RegistrationsController : ControllerBase
{
    private readonly EmulatorAccountClient _emulatorAccountClient;

    public RegistrationsController(EmulatorAccountClient emulatorAccountClient)
    {
        _emulatorAccountClient = emulatorAccountClient;
    }

    [HttpPost]
    [ProducesResponseType<RegistrationResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RegistrationResponse>> Create(CreateRegistrationRequest request, CancellationToken cancellationToken)
    {
        EmulatorAccountClient.EmulatorAccountCreateResult accountResult = await _emulatorAccountClient.CreateAccountAsync(request, cancellationToken);

        if (!accountResult.Success)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Registratie geweigerd",
                Detail = accountResult.ErrorMessage,
                Status = StatusCodes.Status409Conflict
            });
        }

        RegistrationResponse registration = new()
        {
            RegistrationId = $"reg-{Guid.NewGuid():N}",
            Email = request.Email.Trim(),
            PlayerName = request.PlayerName.Trim(),
            Region = request.Region.Trim(),
            Status = "created",
            Message = "Account direct aangemaakt in de emulator.",
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        return CreatedAtAction(nameof(Create), new { id = registration.RegistrationId }, registration);
    }
}
