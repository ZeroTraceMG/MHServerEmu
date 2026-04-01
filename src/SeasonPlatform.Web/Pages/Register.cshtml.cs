using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using SeasonPlatform.Contracts.Registration;
using SeasonPlatform.Web.Services;

namespace SeasonPlatform.Web.Pages;

public sealed class RegisterModel : PageModel
{
    private readonly RegistrationApiClient _registrationApiClient;

    public RegisterModel(RegistrationApiClient registrationApiClient)
    {
        _registrationApiClient = registrationApiClient;
    }

    [BindProperty]
    public CreateRegistrationRequest Input { get; set; } = new();

    [BindProperty]
    [Required]
    [StringLength(64, MinimumLength = 3)]
    public string ConfirmPassword { get; set; } = string.Empty;

    public bool Submitted { get; private set; }

    public string? SuccessMessage { get; private set; }

    public string? ErrorMessage { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (Input.Password != ConfirmPassword)
        {
            ModelState.AddModelError(nameof(ConfirmPassword), "Wachtwoorden komen niet overeen.");
        }

        if (Input.AcceptRules == false)
        {
            ModelState.AddModelError("Input.AcceptRules", "Je moet de season regels accepteren.");
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        RegistrationApiClient.RegistrationApiResult result = await _registrationApiClient.CreateAsync(Input, cancellationToken);

        if (!result.Success)
        {
            ErrorMessage = result.ErrorMessage;
            return Page();
        }

        Submitted = true;
        SuccessMessage = result.Registration?.Message;
        ModelState.Clear();
        Input = new CreateRegistrationRequest();
        ConfirmPassword = string.Empty;

        return Page();
    }
}
