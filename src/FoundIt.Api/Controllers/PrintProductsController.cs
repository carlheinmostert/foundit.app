using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Orders;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route("v1/print-products")]
public sealed class PrintProductsController(AppDbContext db) : ControllerBase
{
    /// <summary>Get available print products for a specific template, with pricing.</summary>
    [HttpGet("by-template/{templateId:guid}")]
    public async Task<IActionResult> GetByTemplate(Guid templateId)
    {
        var options = await db.ProductTemplates
            .Where(pt => pt.PrintTemplateId == templateId && pt.IsActive)
            .Join(db.PrintProducts.Where(pp => pp.IsActive),
                pt => pt.PrintProductId,
                pp => pp.Id,
                (pt, pp) => new PrintProductOptionDto
                {
                    ProductTemplateId = pt.Id,
                    PrintProductId = pp.Id,
                    Name = pp.Name,
                    Description = pp.Description,
                    ImageUrl = pp.ImageUrl,
                    Price = pt.Price,
                    Currency = pt.Currency,
                })
            .OrderBy(o => o.Price)
            .AsNoTracking()
            .ToListAsync();

        return Ok(options);
    }
}
