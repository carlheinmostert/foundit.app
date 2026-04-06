using System.Text.Json.Serialization;

namespace FoundIt.Shared.Models;

public class TagVariantConfig
{
    [JsonPropertyName("variant")]
    public string Variant { get; set; } = "square-standard";

    [JsonPropertyName("version")]
    public int Version { get; set; } = 2;

    [JsonPropertyName("layout")]
    public string Layout { get; set; } = "vertical";

    [JsonPropertyName("aspectRatio")]
    public double AspectRatio { get; set; } = 1.0;

    [JsonPropertyName("cornerRadiusPct")]
    public double CornerRadiusPct { get; set; } = 5;

    [JsonPropertyName("zones")]
    public ZoneToggles Zones { get; set; } = new();

    [JsonPropertyName("ctaPosition")]
    public string CtaPosition { get; set; } = "afterBanner";

    [JsonPropertyName("logo")]
    public LogoConfig Logo { get; set; } = new();

    [JsonPropertyName("qrArea")]
    public QrAreaConfig QrArea { get; set; } = new();

    [JsonPropertyName("name")]
    public NameConfig Name { get; set; } = new();

    [JsonPropertyName("cta")]
    public CtaConfig Cta { get; set; } = new();
}

public class ZoneToggles
{
    [JsonPropertyName("logo")]
    public bool Logo { get; set; } = true;

    [JsonPropertyName("cta")]
    public bool Cta { get; set; } = true;

    [JsonPropertyName("qr")]
    public bool Qr { get; set; } = true;

    [JsonPropertyName("name")]
    public bool Name { get; set; } = true;
}

public class LogoConfig
{
    [JsonPropertyName("variant")]
    public string Variant { get; set; } = "motif";

    [JsonPropertyName("heightPct")]
    public double HeightPct { get; set; } = 15;

    [JsonPropertyName("backgroundColour")]
    public string BackgroundColour { get; set; } = "navy";

    [JsonPropertyName("paddingTopPct")]
    public double PaddingTopPct { get; set; } = 5;

    [JsonPropertyName("paddingBottomPct")]
    public double PaddingBottomPct { get; set; } = 5;

    [JsonPropertyName("paddingLeftPct")]
    public double PaddingLeftPct { get; set; } = 5;

    [JsonPropertyName("paddingRightPct")]
    public double PaddingRightPct { get; set; } = 5;
}

public class QrAreaConfig
{
    [JsonPropertyName("backgroundColour")]
    public string BackgroundColour { get; set; } = "navy";

    [JsonPropertyName("qrColour")]
    public string QrColour { get; set; } = "lime";

    [JsonPropertyName("qrBackgroundColour")]
    public string QrBackgroundColour { get; set; } = "white";

    [JsonPropertyName("qrSizePct")]
    public double QrSizePct { get; set; } = 85;

    [JsonPropertyName("qrPaddingPct")]
    public double QrPaddingPct { get; set; } = 3;

    [JsonPropertyName("qrPaddingTopPct")]
    public double QrPaddingTopPct { get; set; } = 3;

    [JsonPropertyName("qrPaddingBottomPct")]
    public double QrPaddingBottomPct { get; set; } = 3;

    [JsonPropertyName("qrPaddingLeftPct")]
    public double QrPaddingLeftPct { get; set; } = 3;

    [JsonPropertyName("qrPaddingRightPct")]
    public double QrPaddingRightPct { get; set; } = 3;

    [JsonPropertyName("showCentreLogo")]
    public bool ShowCentreLogo { get; set; } = true;

    [JsonPropertyName("centreLogoVariant")]
    public string CentreLogoVariant { get; set; } = "motif";

    [JsonPropertyName("centreLogoBackgroundColour")]
    public string CentreLogoBackgroundColour { get; set; } = "white";

    [JsonPropertyName("centreLogoSizePct")]
    public double CentreLogoSizePct { get; set; } = 18;

    [JsonPropertyName("centreLogoBorderRadiusPct")]
    public double CentreLogoBorderRadiusPct { get; set; } = 15;

    [JsonPropertyName("qrXPct")]
    public double QrXPct { get; set; } = 50;

    [JsonPropertyName("qrYPct")]
    public double QrYPct { get; set; } = 50;
}

public class NameConfig
{
    [JsonPropertyName("font")]
    public string Font { get; set; } = "DM Sans, sans-serif";

    [JsonPropertyName("heightPct")]
    public double HeightPct { get; set; } = 12;

    [JsonPropertyName("sizePct")]
    public double SizePct { get; set; } = 8;

    [JsonPropertyName("bold")]
    public bool Bold { get; set; } = true;

    [JsonPropertyName("colour")]
    public string Colour { get; set; } = "white";

    [JsonPropertyName("backgroundColour")]
    public string BackgroundColour { get; set; } = "navy";

    [JsonPropertyName("firstName")]
    public string FirstName { get; set; } = "Emma";

    [JsonPropertyName("surname")]
    public string Surname { get; set; } = "Johnson";

    [JsonPropertyName("showSurname")]
    public bool ShowSurname { get; set; }

    [JsonPropertyName("surnameBelow")]
    public bool SurnameBelow { get; set; }

    [JsonPropertyName("nameXPct")]
    public double NameXPct { get; set; } = 50;

    [JsonPropertyName("nameYPct")]
    public double NameYPct { get; set; } = 50;
}

public class CtaConfig
{
    [JsonPropertyName("heightPct")]
    public double HeightPct { get; set; } = 8;

    [JsonPropertyName("text")]
    public string Text { get; set; } = "SCAN ME";

    [JsonPropertyName("font")]
    public string Font { get; set; } = "DM Sans, sans-serif";

    [JsonPropertyName("bold")]
    public bool Bold { get; set; } = true;

    [JsonPropertyName("sizePct")]
    public double SizePct { get; set; } = 5;

    [JsonPropertyName("colour")]
    public string Colour { get; set; } = "white";

    [JsonPropertyName("backgroundColour")]
    public string BackgroundColour { get; set; } = "lime";

    [JsonPropertyName("ctaXPct")]
    public double CtaXPct { get; set; } = 50;

    [JsonPropertyName("ctaYPct")]
    public double CtaYPct { get; set; } = 50;
}
