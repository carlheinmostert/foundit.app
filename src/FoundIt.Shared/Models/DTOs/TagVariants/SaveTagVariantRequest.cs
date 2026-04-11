namespace FoundIt.Shared.Models.DTOs.TagVariants;

public sealed class SaveTagVariantRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TagVariantConfig Config { get; set; } = new();
    public bool IsActive { get; set; } = true;
    public bool IsSelfPrintEligible { get; set; }
    public int SortOrder { get; set; }
}
