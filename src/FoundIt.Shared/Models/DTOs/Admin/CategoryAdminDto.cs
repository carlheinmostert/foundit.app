using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Admin;

public sealed class CategoryAdminDto
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public Guid? AccountId { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public sealed class SaveCategoryRequest
{
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    public Guid? ParentId { get; set; }
}

public sealed class ProductCategoryDto
{
    public Guid CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public Guid PrintProductId { get; set; }
    public string PrintProductName { get; set; } = string.Empty;
}

public sealed class SaveProductCategoryRequest
{
    [Required]
    public Guid CategoryId { get; set; }
    [Required]
    public Guid PrintProductId { get; set; }
}
