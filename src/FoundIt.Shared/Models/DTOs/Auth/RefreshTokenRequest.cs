using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Auth;

public sealed class RefreshTokenRequest
{
    [Required]
    public string RefreshToken { get; init; } = string.Empty;
}
