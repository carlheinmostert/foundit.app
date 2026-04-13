namespace FoundIt.Shared.Models.DTOs.Items;

public sealed class UpdateItemRequest
{
    public string? Description { get; init; }

    public Guid? FamilyMemberId { get; init; }

    public Guid? CategoryId { get; init; }

    [Obsolete("Use CategoryId instead. Kept for backward compatibility.")]
    public List<Guid>? CategoryIds { get; init; }

    public bool? ShowNameOnTag { get; init; }
    public bool? ShowSurnameOnTag { get; init; }
    public bool? ShowNameOnFinder { get; init; }
    public bool? ShowCtaOnTag { get; init; }
    public string? CustomCtaText { get; init; }
}
