using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.FamilyMembers;

public sealed class UpdateFamilyMemberRequest
{
    [MaxLength(100)]
    public string? Name { get; init; }

    [MaxLength(100)]
    public string? DisplayName { get; init; }
}
