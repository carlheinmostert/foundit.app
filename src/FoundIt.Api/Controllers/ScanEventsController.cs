using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FoundIt.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Authorize]
[Route("v1/items/{itemId:guid}/scan-events")]
public sealed class ItemScanEventsController : ControllerBase
{
    private readonly IScanEventService _scanEventService;

    public ItemScanEventsController(IScanEventService scanEventService)
    {
        _scanEventService = scanEventService;
    }

    [HttpGet]
    public async Task<IActionResult> GetByItem(Guid itemId)
    {
        var accountId = GetAccountId();
        var events = await _scanEventService.GetByItemAsync(accountId, itemId);
        return Ok(events);
    }

    [HttpPost("mark-read")]
    public async Task<IActionResult> MarkAsRead(Guid itemId)
    {
        var accountId = GetAccountId();
        await _scanEventService.MarkAsReadAsync(accountId, itemId);
        return NoContent();
    }

    private Guid GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.Parse(userId!);
    }
}

[ApiController]
[Authorize]
[Route("v1/tags/{tagId:guid}/scan-events")]
public sealed class TagScanEventsController : ControllerBase
{
    private readonly IScanEventService _scanEventService;

    public TagScanEventsController(IScanEventService scanEventService)
    {
        _scanEventService = scanEventService;
    }

    [HttpGet]
    public async Task<IActionResult> GetByTag(Guid tagId)
    {
        var accountId = GetAccountId();
        var events = await _scanEventService.GetByTagAsync(accountId, tagId);
        return Ok(events);
    }

    private Guid GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return Guid.Parse(userId!);
    }
}
