using FoundIt.Shared.Models.Enums;

namespace FoundIt.Shared.Models.Entities;

public class Tag
{
    public Guid Id { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? ItemId { get; set; }
    public string OpaqueId { get; set; } = string.Empty;
    public TagStatus Status { get; set; }
    public Guid? PrePrintBatchId { get; set; }
    public string? QrCodeUrl { get; set; }
    public int PrintCount { get; set; }
    public DateTime? ActivatedAt { get; set; }
    public DateTime? ClaimedAt { get; set; }
    public bool IsTrialTag { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public DateTime? GracePeriodEndsAt { get; set; }
    public int? TrialScanLimit { get; set; }
    public int? TrialReportLimit { get; set; }
    public DateTime? TransferredAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public Account? Account { get; set; }
    public Item? Item { get; set; }
    public PrePrintBatch? PrePrintBatch { get; set; }
    public List<ScanEvent> ScanEvents { get; set; } = [];
}
