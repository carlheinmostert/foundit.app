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
    public string Status { get; set; } = string.Empty;
    public DateTime? MintedAt { get; set; }
    public DateTime? ManifestExportedAt { get; set; }
    public int ClaimedCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    // Print recipe — same shape as the self-print SheetLayout.
    public string Shape { get; set; } = "Square";
    public string Orientation { get; set; } = "Portrait";
    public decimal PaperWidthMm { get; set; }
    public decimal PaperHeightMm { get; set; }
    public int Cols { get; set; }
    public int Rows { get; set; }
    public decimal CellWidthMm { get; set; }
    public decimal CellHeightMm { get; set; }
    public decimal TopMarginMm { get; set; }
    public decimal LeftMarginMm { get; set; }
    public decimal HorizontalGapMm { get; set; }
    public decimal VerticalGapMm { get; set; }

    public int CopiesPerSheet => Math.Max(1, Cols * Rows);
    public int SheetsPerRun => Math.Max(1, Quantity);
    public int TotalStickers => SheetsPerRun * CopiesPerSheet;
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
}
