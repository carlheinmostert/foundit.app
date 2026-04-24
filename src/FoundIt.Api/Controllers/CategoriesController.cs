using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Authorize]
[Route("v1/categories")]
public sealed class CategoriesController : ApiControllerBase
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var categories = await _categoryService.GetAllAsync(accountId.Value);
        return Ok(categories);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        try
        {
            var category = await _categoryService.CreateAsync(accountId.Value, request);
            return StatusCode(StatusCodes.Status201Created, category);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Duplicate category",
                Detail = ex.Message,
                Status = StatusCodes.Status409Conflict,
            });
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var deleted = await _categoryService.DeleteAsync(accountId.Value, id);

        if (!deleted)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Category not found",
                Detail = $"No category with ID '{id}' was found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return NoContent();
    }
}
