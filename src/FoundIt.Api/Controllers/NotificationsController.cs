using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Authorize]
[Route("v1/notifications")]
public sealed class NotificationsController : ControllerBase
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
        if (accountId is null) return Unauthorized();

        var notifications = await _notificationService.GetAllAsync(accountId.Value, limit);
        return Ok(notifications);
    }

    [HttpGet("unread-count")]
    public async Task<IActionResult> GetUnreadCount()
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var count = await _notificationService.GetUnreadCountAsync(accountId.Value);
        return Ok(new UnreadCountDto { Count = count });
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        await _notificationService.MarkAsReadAsync(accountId.Value, id);
        return NoContent();
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        await _notificationService.MarkAllAsReadAsync(accountId.Value);
        return NoContent();
    }

    private Guid? GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (userId is null) return null;

        return Guid.Parse(userId);
    }
}
