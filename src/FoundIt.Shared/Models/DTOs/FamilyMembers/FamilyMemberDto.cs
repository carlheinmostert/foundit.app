namespace FoundIt.Shared.Models.DTOs.FamilyMembers;

public sealed class FamilyMemberDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Surname { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string? Relationship { get; init; }
    public string? IconKey { get; init; }
    public int ItemCount { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }
}
