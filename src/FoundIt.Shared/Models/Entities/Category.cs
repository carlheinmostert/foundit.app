namespace FoundIt.Shared.Models.Entities;

public class Category
{
    public Guid Id { get; set; }
    public Guid? AccountId { get; set; }
    public Guid? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public Account? Account { get; set; }
    public Category? Parent { get; set; }
    public List<Category> Children { get; set; } = [];
    public List<Item> Items { get; set; } = [];
    public List<ProductCategory> ProductCategories { get; set; } = [];
}
