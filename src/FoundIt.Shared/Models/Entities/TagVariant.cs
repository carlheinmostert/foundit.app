namespace FoundIt.Shared.Models.Entities;

public class TagVariant
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ConfigJson { get; set; } = "{}";
    public bool IsActive { get; set; } = true;
    // Set by an admin when a variant is known to scale cleanly to home-printer
    // sheets. The self-print page filters its variant picker on this flag plus
    // the cell shape / aspect ratio of the user's chosen sheet.
    public bool IsSelfPrintEligible { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
