using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Authorize]
[Route("v1/categories")]
public sealed class CategoriesController : ControllerBase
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
        var categories = await _categoryService.GetAllAsync(accountId);
        return Ok(categories);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCategoryRequest request)
    {
        var accountId = GetAccountId();

        try
        {
            var category = await _categoryService.CreateAsync(accountId, request);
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
        var deleted = await _categoryService.DeleteAsync(accountId, id);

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

    private Guid GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.Parse(userId!);
    }
}
