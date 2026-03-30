using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Auth;

public sealed class LinkProviderRequest
{
    [Required]
    public string Provider { get; init; } = string.Empty;

    [Required]
    public string AccessToken { get; init; } = string.Empty;
}
