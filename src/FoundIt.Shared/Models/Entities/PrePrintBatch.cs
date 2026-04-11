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

    // Print recipe — same shape as the self-print SheetLayout record. Defines
    // how the batch's quantity of tags lays out on physical media so we can
    // generate a print-ready PDF for the print shop.
    public string Shape { get; set; } = "Square";
    public string Orientation { get; set; } = "Portrait";
    public decimal PaperWidthMm { get; set; } = 210m;
    public decimal PaperHeightMm { get; set; } = 297m;
    public int Cols { get; set; } = 4;
    public int Rows { get; set; } = 6;
    public decimal CellWidthMm { get; set; } = 40m;
    public decimal CellHeightMm { get; set; } = 40m;
    public decimal TopMarginMm { get; set; } = 8m;
    public decimal LeftMarginMm { get; set; } = 8m;
    public decimal HorizontalGapMm { get; set; }
    public decimal VerticalGapMm { get; set; }

    public TagVariant? TagVariant { get; set; }
    public List<Tag> Tags { get; set; } = [];
}
