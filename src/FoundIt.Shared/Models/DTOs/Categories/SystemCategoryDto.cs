namespace FoundIt.Shared.Models.DTOs.Categories;

public sealed class SystemCategoryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid? ParentId { get; set; }
    public string? IconUrl { get; set; }
    public int SortOrder { get; set; }
    public List<SystemCategoryDto> Children { get; set; } = [];
}
