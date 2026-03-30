using FoundIt.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("v1/system-categories")]
public sealed class SystemCategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public SystemCategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var categories = await _categoryService.GetSystemCategoriesAsync();
        return Ok(categories);
    }
}
