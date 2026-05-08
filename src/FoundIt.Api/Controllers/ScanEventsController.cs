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
        var events = await _scanEventService.GetByItemAsync(AccountId, itemId);
        return Ok(events);
    }

    [HttpPost("mark-read")]
    public async Task<IActionResult> MarkAsRead(Guid itemId)
    {
        await _scanEventService.MarkAsReadAsync(AccountId, itemId);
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
        var events = await _scanEventService.GetByTagAsync(AccountId, tagId);
        return Ok(events);
    }
}
