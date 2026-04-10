namespace FoundIt.Shared.Models.DTOs.Assistant;

public sealed class GuidanceContextDto
{
    public string Stage { get; set; } = string.Empty;
    public int TotalItems { get; set; }
    public int FamilyCount { get; set; }
    public bool HasTrialTag { get; set; }
    public int? TrialDaysRemaining { get; set; }
    public bool HasEverOrderedPrints { get; set; }
    public Guid? FirstTrialItemId { get; set; }
    public Guid? FirstPermanentItemId { get; set; }
    public string? FirstItemName { get; set; }
}
