using FoundIt.Shared.Models.DTOs.Categories;

namespace FoundIt.Api.Services;

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllAsync(Guid accountId);
    Task<CategoryDto> CreateAsync(Guid accountId, CreateCategoryRequest request);
    Task<bool> DeleteAsync(Guid accountId, Guid categoryId);
}
