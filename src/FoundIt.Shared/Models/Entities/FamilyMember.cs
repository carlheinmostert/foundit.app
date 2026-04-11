namespace FoundIt.Shared.Models.Entities;

public class FamilyMember
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Surname { get; set; }
    public string? DisplayName { get; set; }
    public string? Relationship { get; set; }
    /// <summary>Key into FamilyMemberIcons for the avatar shown on filter
    /// chips and item cards. Null falls back to the generic person glyph.</summary>
    public string? IconKey { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Account Account { get; set; } = null!;
    public List<Item> Items { get; set; } = [];
}
