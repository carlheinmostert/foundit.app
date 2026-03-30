using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.Items;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Authorize]
[Route("v1/items")]
public sealed class ItemsController : ControllerBase
{
    private readonly IItemService _itemService;

    public ItemsController(IItemService itemService)
    {
        _itemService = itemService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ItemListRequest filter)
    {
        var accountId = GetAccountId();
        var items = await _itemService.GetAllAsync(accountId, filter);
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var accountId = GetAccountId();
        var item = await _itemService.GetByIdAsync(accountId, id);

        if (item is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Item not found",
                Detail = $"No item with ID '{id}' was found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return Ok(item);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateItemRequest request)
    {
        var accountId = GetAccountId();
        var item = await _itemService.CreateAsync(accountId, request);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPost("bulk")]
    public async Task<IActionResult> BulkCreate([FromBody] BulkCreateItemRequest request)
    {
        var accountId = GetAccountId();
        var items = await _itemService.BulkCreateAsync(accountId, request);
        return StatusCode(StatusCodes.Status201Created, items);
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateItemRequest request)
    {
        var accountId = GetAccountId();

        try
        {
            var item = await _itemService.UpdateAsync(accountId, id, request);

            if (item is null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Item not found",
                    Detail = $"No item with ID '{id}' was found.",
                    Status = StatusCodes.Status404NotFound,
                });
            }

            return Ok(item);
        }
        catch (ItemLockedException)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Item is locked",
                Detail = $"Item '{id}' is locked and cannot be modified. Unlock it first.",
                Status = StatusCodes.Status409Conflict,
            });
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var accountId = GetAccountId();
        var deleted = await _itemService.DeleteAsync(accountId, id);

        if (!deleted)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Item not found",
                Detail = "The item could not be found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return NoContent();
    }

    [HttpPost("{id:guid}/pin")]
    public async Task<IActionResult> Pin(Guid id)
    {
        var accountId = GetAccountId();
        var pinned = await _itemService.PinAsync(accountId, id);

        if (!pinned)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Item not found",
                Detail = $"No item with ID '{id}' was found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return NoContent();
    }

    [HttpDelete("{id:guid}/pin")]
    public async Task<IActionResult> Unpin(Guid id)
    {
        var accountId = GetAccountId();
        var unpinned = await _itemService.UnpinAsync(accountId, id);

        if (!unpinned)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Item not found",
                Detail = $"No item with ID '{id}' was found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return NoContent();
    }

    [HttpPost("{id:guid}/lost")]
    public async Task<IActionResult> MarkAsLost(Guid id, [FromBody] MarkAsLostRequest? request)
    {
        var accountId = GetAccountId();
        var item = await _itemService.MarkAsLostAsync(accountId, id, request?.RewardAmount, request?.RewardCurrency);

        if (item is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Item not found",
                Detail = $"No item with ID '{id}' was found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return Ok(item);
    }

    [HttpPost("{id:guid}/found")]
    public async Task<IActionResult> MarkAsFound(Guid id)
    {
        var accountId = GetAccountId();
        var item = await _itemService.MarkAsFoundAsync(accountId, id);

        if (item is null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Item not found",
                Detail = $"No item with ID '{id}' was found.",
                Status = StatusCodes.Status404NotFound,
            });
        }

        return Ok(item);
    }

    [HttpPatch("{id:guid}/reward")]
    public async Task<IActionResult> UpdateReward(Guid id, [FromBody] UpdateRewardRequest request)
    {
        var accountId = GetAccountId();

        try
        {
            var item = await _itemService.UpdateRewardAsync(accountId, id, request.Amount, request.Currency);

            if (item is null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Item not found",
                    Detail = $"No item with ID '{id}' was found.",
                    Status = StatusCodes.Status404NotFound,
                });
            }

            return Ok(item);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid operation",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest,
            });
        }
    }

    [HttpPatch("{id:guid}/reassign")]
    public async Task<IActionResult> Reassign(Guid id, [FromBody] ReassignRequest request)
    {
        var accountId = GetAccountId();

        try
        {
            var item = await _itemService.ReassignAsync(accountId, id, request.FamilyMemberId);

            if (item is null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Item not found",
                    Detail = $"No item with ID '{id}' was found.",
                    Status = StatusCodes.Status404NotFound,
                });
            }

            return Ok(item);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid operation",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest,
            });
        }
    }

    private Guid GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.Parse(userId!);
    }
}

// Inline request models for action-specific endpoints.

public sealed class MarkAsLostRequest
{
    public decimal? RewardAmount { get; init; }
    public string? RewardCurrency { get; init; }
}

public sealed class UpdateRewardRequest
{
    public decimal Amount { get; init; }
    public string Currency { get; init; } = string.Empty;
}

public sealed class ReassignRequest
{
    public Guid? FamilyMemberId { get; init; }
}
