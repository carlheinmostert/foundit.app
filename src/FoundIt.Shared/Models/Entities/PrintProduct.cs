namespace FoundIt.Shared.Models.Entities;

public class PrintProduct
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public List<ProductCategory> ProductCategories { get; set; } = [];
    public List<ProductTemplate> ProductTemplates { get; set; } = [];
}
