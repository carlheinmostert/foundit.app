using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Categories;
using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Services;

public sealed class CategoryService : ICategoryService
{
    private readonly AppDbContext _db;

    public CategoryService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<CategoryDto>> GetAllAsync(Guid accountId)
    {
        return await _db.Categories
            .AsNoTracking()
            .Where(c => c.AccountId == null || c.AccountId == accountId)
            .Select(c => new CategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                ItemCount = c.Items.Count,
                CreatedAt = c.CreatedAt,
            })
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<List<SystemCategoryDto>> GetSystemCategoriesAsync()
    {
        var allSystemCategories = await _db.Categories
            .AsNoTracking()
            .Where(c => c.AccountId == null)
            .OrderBy(c => c.Name)
            .ToListAsync();

        var lookup = allSystemCategories.ToLookup(c => c.ParentId);

        var l1Categories = allSystemCategories
            .Where(c => c.ParentId == null)
            .OrderBy(c => c.Name)
            .Select((c, index) => new SystemCategoryDto
            {
                Id = c.Id,
                Name = c.Name,
                ParentId = null,
                SortOrder = index,
                Children = lookup[c.Id]
                    .OrderBy(child => child.Name)
                    .Select((child, childIndex) => new SystemCategoryDto
                    {
                        Id = child.Id,
                        Name = child.Name,
                        ParentId = child.ParentId,
                        SortOrder = childIndex,
                    })
                    .ToList(),
            })
            .ToList();

        return l1Categories;
    }

    public async Task<CategoryDto> CreateAsync(Guid accountId, CreateCategoryRequest request)
    {
        var exists = await _db.Categories
            .AnyAsync(c => c.AccountId == accountId && c.Name == request.Name);

        if (exists)
        {
            throw new InvalidOperationException($"A category named '{request.Name}' already exists.");
        }

        var category = new Category
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Name = request.Name,
            CreatedAt = DateTime.UtcNow,
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        return new CategoryDto
        {
            Id = category.Id,
            Name = category.Name,
            ItemCount = 0,
            CreatedAt = category.CreatedAt,
        };
    }

    public async Task<bool> DeleteAsync(Guid accountId, Guid categoryId)
    {
        var category = await _db.Categories
            .FirstOrDefaultAsync(c => c.AccountId == accountId && c.Id == categoryId);

        if (category is null)
        {
            return false;
        }

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();

        return true;
    }
}
