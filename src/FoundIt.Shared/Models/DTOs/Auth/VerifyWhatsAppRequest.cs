using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Auth;

public sealed class VerifyWhatsAppRequest
{
    [Required]
    [StringLength(6, MinimumLength = 6)]
    public string Code { get; init; } = string.Empty;
}
