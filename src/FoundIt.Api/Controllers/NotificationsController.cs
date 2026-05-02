using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Authorize]
[Route("v1/notifications")]
public sealed class NotificationsController : BaseAuthController
{
    private readonly INotificationService _notificationService;

    public NotificationsController(INotificationService notificationService)
    {
        _notificationService = notificationService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int limit = 50)
    {
        var accountId = GetAccountId();
        var notifications = await _notificationService.GetAllAsync(accountId, limit);
        return Ok(notifications);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        var accountId = GetAccountId();
        var count = await _notificationService.GetUnreadCountAsync(accountId);
        return Ok(new UnreadCountDto { Count = count });
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        var accountId = GetAccountId();
        await _notificationService.MarkAsReadAsync(accountId, id);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var accountId = GetAccountId();
        await _notificationService.MarkAllAsReadAsync(accountId);
        return NoContent();
    }
}
