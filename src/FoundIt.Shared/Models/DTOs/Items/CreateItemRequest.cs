namespace FoundIt.Shared.Models.DTOs.Items;

public sealed class CreateItemRequest
{
    public string? Description { get; init; }

    public Guid? FamilyMemberId { get; init; }

    public Guid? CategoryId { get; init; }

    [Obsolete("Use CategoryId instead. Kept for backward compatibility.")]
    public List<Guid>? CategoryIds { get; init; }

    public bool ShowNameOnTag { get; set; } = true;
    public bool ShowSurnameOnTag { get; set; }
    public bool ShowNameOnFinder { get; set; } = true;
    public bool ShowCtaOnTag { get; set; } = true;
    public string? CustomCtaText { get; set; }
}
