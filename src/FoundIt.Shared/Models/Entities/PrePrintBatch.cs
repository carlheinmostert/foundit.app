using FoundIt.Shared.Models.Enums;

namespace FoundIt.Shared.Models.Entities;

public class PrePrintBatch
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int Quantity { get; set; }
    public string? RetailSku { get; set; }
    public Guid? TagVariantId { get; set; }
    public Guid CreatedByAccountId { get; set; }
    public PrePrintBatchStatus Status { get; set; }
    public DateTime? MintedAt { get; set; }
    public DateTime? ManifestExportedAt { get; set; }
    public int ClaimedCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Print media bundle (ZIP with Excel + PDF + SVG)
    public string? PrintMediaStatus { get; set; }
    public string? PrintMediaUrl { get; set; }

    public TagVariant? TagVariant { get; set; }
    public List<Tag> Tags { get; set; } = [];
}
