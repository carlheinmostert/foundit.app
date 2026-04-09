using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("v1/credit-bundles")]
public sealed class CreditBundlesController(AppDbContext db) : ControllerBase
{
    /// <summary>Get all active credit bundles for the store.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var bundles = await db.CreditBundles
            .Where(b => b.IsActive)
            .OrderBy(b => b.SortOrder).ThenBy(b => b.Credits)
            .Select(b => new CreditBundleDto
            {
                Id = b.Id,
                Name = b.Name,
                Credits = b.Credits,
                Price = b.Price,
                Currency = b.Currency,
                IsActive = b.IsActive,
                SortOrder = b.SortOrder,
            })
            .AsNoTracking()
            .ToListAsync();

        return Ok(bundles);
    }
}
