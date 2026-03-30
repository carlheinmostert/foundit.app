namespace FoundIt.Shared.Models.Entities;

public class Category
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public Account Account { get; set; } = null!;
    public List<Item> Items { get; set; } = [];
}
