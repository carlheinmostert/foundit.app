namespace FoundIt.Shared.Models.Entities;

public class ProductCategory
{
    public Guid CategoryId { get; set; }
    public Guid PrintProductId { get; set; }

    public Category Category { get; set; } = null!;
    public PrintProduct PrintProduct { get; set; } = null!;
}
