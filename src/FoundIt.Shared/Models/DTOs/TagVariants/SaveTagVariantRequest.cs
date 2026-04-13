namespace FoundIt.Shared.Models.DTOs.TagVariants;

public sealed class SaveTagVariantRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TagVariantConfig Config { get; set; } = new();
    public bool IsActive { get; set; } = true;

    // Applicability
    public bool IsSelfPrintEligible { get; set; }
    public bool IsPrePrintEligible { get; set; }
    public bool IsOrderPrintEligible { get; set; }
    public bool IsIronOnEligible { get; set; }
    public bool IsClothingLabelEligible { get; set; }

    public int SortOrder { get; set; }
}
