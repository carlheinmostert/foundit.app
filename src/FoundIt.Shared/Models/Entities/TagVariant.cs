namespace FoundIt.Shared.Models.Entities;

public class TagVariant
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ConfigJson { get; set; } = "{}";
    public bool IsActive { get; set; } = true;

    // ── Applicability ──
    // Admin-set flags that control which production channels a variant is eligible for.

    /// <summary>Scales cleanly to home-printer BOPP sheets. Self-print page filters on this.</summary>
    public bool IsSelfPrintEligible { get; set; }

    /// <summary>Can be used in admin-minted pre-print batches (in-house fulfilment printer).</summary>
    public bool IsPrePrintEligible { get; set; }

    /// <summary>Can appear in the Order Prints product catalogue for customers to buy.</summary>
    public bool IsOrderPrintEligible { get; set; }

    /// <summary>Works on iron-on transfer paper applied to fabric (requires high-contrast QR variant).</summary>
    public bool IsIronOnEligible { get; set; }

    /// <summary>Works at the tiny size needed for woven/adhesive clothing care-tag labels (30×15mm or smaller).</summary>
    public bool IsClothingLabelEligible { get; set; }

    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
