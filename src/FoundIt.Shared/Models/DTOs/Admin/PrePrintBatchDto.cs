namespace FoundIt.Shared.Models.DTOs.Admin;

public sealed class PrePrintBatchDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int Quantity { get; set; }
    public string? RetailSku { get; set; }
    public Guid? TagVariantId { get; set; }
    public string? TagVariantName { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? MintedAt { get; set; }
    public DateTime? ManifestExportedAt { get; set; }
    public int ClaimedCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public string? PrintMediaStatus { get; set; }
    public string? PrintMediaUrl { get; set; }
}

public sealed class SavePrePrintBatchRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public int Quantity { get; set; } = 10;
    public string? RetailSku { get; set; }
    public Guid? TagVariantId { get; set; }
}
