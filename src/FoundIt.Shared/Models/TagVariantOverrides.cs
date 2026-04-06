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

    /// <summary>Item.CustomCtaText → overrides variant's default CTA. Null = use variant default.</summary>
    public string? CtaText { get; set; }
}
