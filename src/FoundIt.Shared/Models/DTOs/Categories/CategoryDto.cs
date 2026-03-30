namespace FoundIt.Shared.Models.DTOs.Categories;

public sealed class CategoryDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int ItemCount { get; init; }
    public DateTime CreatedAt { get; init; }
}
