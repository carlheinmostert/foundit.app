using System.ComponentModel.DataAnnotations;

namespace FoundIt.Shared.Models.DTOs.Categories;

public sealed class CreateCategoryRequest
{
    [Required]
    [MaxLength(50)]
    public string Name { get; init; } = string.Empty;
}
