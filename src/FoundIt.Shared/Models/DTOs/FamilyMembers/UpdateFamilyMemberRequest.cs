using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.FamilyMembers;

public sealed class UpdateFamilyMemberRequest
{
    [MaxLength(100)]
    public string? Name { get; init; }

    [MaxLength(100)]
    public string? Surname { get; init; }

    [MaxLength(50)]
    public string? Relationship { get; init; }

    [MaxLength(32)]
    public string? IconKey { get; init; }
}
