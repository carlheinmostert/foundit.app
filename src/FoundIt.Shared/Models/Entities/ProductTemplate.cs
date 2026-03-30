namespace FoundIt.Shared.Models.Entities;

public class ProductTemplate
{
    public Guid Id { get; set; }
    public Guid PrintProductId { get; set; }
    public Guid PrintTemplateId { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "ZAR";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; }

    public PrintProduct PrintProduct { get; set; } = null!;
    public PrintTemplate PrintTemplate { get; set; } = null!;
}
