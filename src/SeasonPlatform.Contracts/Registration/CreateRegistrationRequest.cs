using System.ComponentModel.DataAnnotations;

namespace SeasonPlatform.Contracts.Registration;

public sealed class CreateRegistrationRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^[a-zA-Z0-9]{3,16}$")]
    public string PlayerName { get; set; } = string.Empty;

    [Required]
    [StringLength(64, MinimumLength = 3)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Region { get; set; } = "EU";

    [StringLength(240)]
    public string Goal { get; set; } = string.Empty;

    public bool AcceptRules { get; set; }
}
