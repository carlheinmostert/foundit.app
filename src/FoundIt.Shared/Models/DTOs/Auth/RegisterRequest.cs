using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Auth;

public sealed class RegisterRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;

    [Required]
    [MinLength(8)]
    public string Password { get; init; } = string.Empty;

    [Required]
    public string DisplayName { get; init; } = string.Empty;

    [Required]
    public bool AcceptTerms { get; init; }

    [Required]
    public bool AcceptPrivacy { get; init; }
}
