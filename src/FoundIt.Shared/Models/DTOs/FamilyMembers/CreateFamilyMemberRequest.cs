using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.FamilyMembers;

public sealed class CreateFamilyMemberRequest
{
    [Required]
    [MaxLength(100)]
    public string Name { get; init; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string DisplayName { get; init; } = string.Empty;
}
