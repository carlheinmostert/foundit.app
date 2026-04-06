using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Items;

public sealed class UpdateItemRequest
{
    [MaxLength(255)]
    public string? Name { get; init; }

    public string? Description { get; init; }

    public Guid? FamilyMemberId { get; init; }

    public Guid? CategoryId { get; init; }

    [Obsolete("Use CategoryId instead. Kept for backward compatibility.")]
    public List<Guid>? CategoryIds { get; init; }

    public bool? ShowNameOnTag { get; init; }
    public bool? ShowSurnameOnTag { get; init; }
    public bool? ShowNameOnFinder { get; init; }
    public string? CustomCtaText { get; init; }
}
