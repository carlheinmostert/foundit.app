using System.ComponentModel.DataAnnotations;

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
    public Guid? PrintTemplateId { get; set; }
    public string? PrintTemplateName { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? MintedAt { get; set; }
    public DateTime? ManifestExportedAt { get; set; }
    public int ClaimedCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public sealed class SavePrePrintBatchRequest
{
    [Required, MaxLength(128)]
    public string Name { get; set; } = string.Empty;
    public string? Notes { get; set; }
    [Range(1, 10000)]
    public int Quantity { get; set; } = 10;
    public string? RetailSku { get; set; }
    public Guid? TagVariantId { get; set; }
    public Guid? PrintTemplateId { get; set; }
}
