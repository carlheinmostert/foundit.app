namespace FoundIt.Shared.Models;

/// <summary>
/// Item-specific values that override a TagVariant's default config for preview/print.
/// </summary>
public class TagVariantOverrides
{
    /// <summary>Family member first name → replaces config's FirstName.</summary>
    public string? FirstName { get; set; }

    /// <summary>Family member surname → replaces config's Surname.</summary>
    public string? Surname { get; set; }

    /// <summary>Item.ShowNameOnTag → controls whether name zone is visible.</summary>
    public bool ShowName { get; set; } = true;

    /// <summary>Item.ShowSurnameOnTag → controls whether surname appears.</summary>
    public bool ShowSurname { get; set; }

    /// <summary>Item.ShowCtaOnTag → controls whether CTA zone is visible.</summary>
    public bool ShowCta { get; set; } = true;

    /// <summary>Item.CustomCtaText → overrides variant's default CTA. Null = use variant default.</summary>
    public string? CtaText { get; set; }

    /// <summary>Real QR payload (usually the finder URL with the item's OpaqueId).
    /// When null, the exporter falls back to a sample URL — fine for the admin
    /// preview, but self-print and real fulfilment MUST pass the real payload so
    /// the printed QR points at the actual tag.</summary>
    public string? QrPayload { get; set; }
}
