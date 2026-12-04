using FoundIt.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Authorize]
[Route("v1/items/{itemId:guid}/scan-events")]
public sealed class ItemScanEventsController : ApiControllerBase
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
        if (accountId is null) return Unauthorized();

        var events = await _scanEventService.GetByItemAsync(accountId.Value, itemId);
        return Ok(events);
    }

    [HttpPost("mark-read")]
    public async Task<IActionResult> MarkAsRead(Guid itemId)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        await _scanEventService.MarkAsReadAsync(accountId.Value, itemId);
        return NoContent();
    }
}

[ApiController]
[Authorize]
[Route("v1/tags/{tagId:guid}/scan-events")]
public sealed class TagScanEventsController : ApiControllerBase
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
        if (accountId is null) return Unauthorized();

        var events = await _scanEventService.GetByTagAsync(accountId.Value, tagId);
        return Ok(events);
    }
}
