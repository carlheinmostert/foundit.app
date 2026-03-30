using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Tags;

public sealed class InitiateTransferRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;
}
