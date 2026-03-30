using FoundIt.Shared.Models.Enums;

namespace FoundIt.Shared.Models.Entities;

[Obsolete("Replaced by CreditBundle + PrintProduct + ProductTemplate")]
public class PriceCatalogue
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public PriceCatalogueType Type { get; set; }
    public string? PrintFormat { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
