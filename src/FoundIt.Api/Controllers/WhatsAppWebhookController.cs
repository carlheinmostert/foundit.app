using FoundIt.Api.Data;
using FoundIt.Api.Options;
using FoundIt.Shared.Models.DTOs.WhatsApp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FoundIt.Api.Controllers;

[ApiController]
[Route("v1/webhooks/whatsapp")]
[AllowAnonymous]
[DisableRateLimiting]
public class WhatsAppWebhookController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly WhatsAppOptions _options;
    private readonly ILogger<WhatsAppWebhookController> _logger;

    public WhatsAppWebhookController(
        AppDbContext db,
        IOptions<WhatsAppOptions> options,
        ILogger<WhatsAppWebhookController> logger)
    {
        _db = db;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// Meta webhook verification (challenge-response).
    /// </summary>
    [HttpGet]
    public IActionResult Verify(
        [FromQuery(Name = "hub.mode")] string? mode,
        [FromQuery(Name = "hub.verify_token")] string? verifyToken,
        [FromQuery(Name = "hub.challenge")] string? challenge)
    {
        if (mode == "subscribe" && verifyToken == _options.WebhookVerifyToken)
        {
            _logger.LogInformation("WhatsApp webhook verified");
            return Ok(challenge);
        }

        _logger.LogWarning("WhatsApp webhook verification failed — token mismatch");
        return Forbid();
    }

    /// <summary>
    /// Receives delivery status updates from WhatsApp Cloud API.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> ReceiveStatus([FromBody] WhatsAppWebhookPayload payload)
    {
        if (payload.Entry is null) return Ok();

        foreach (var entry in payload.Entry)
        {
            if (entry.Changes is null) continue;

            foreach (var change in entry.Changes)
            {
                if (change.Value?.Statuses is null) continue;

                foreach (var status in change.Value.Statuses)
                {
                    await ProcessStatusUpdateAsync(status);
                }
            }
        }

        return Ok();
    }

    private async Task ProcessStatusUpdateAsync(WebhookStatus status)
    {
        var notification = await _db.Notifications
            .FirstOrDefaultAsync(n => n.WhatsAppMessageId == status.Id);

        if (notification is null)
        {
            _logger.LogDebug("WhatsApp status for unknown message {MessageId} — ignoring", status.Id);
            return;
        }

        notification.WhatsAppStatus = status.Status;
        notification.WhatsAppStatusAt = DateTimeOffset.FromUnixTimeSeconds(long.Parse(status.Timestamp)).UtcDateTime;

        if (status.Status == "failed" && status.Errors is { Count: > 0 })
        {
            notification.WhatsAppError = System.Text.Json.JsonSerializer.Serialize(status.Errors);
        }

        await _db.SaveChangesAsync();

        _logger.LogInformation("WhatsApp status update: {MessageId} → {Status}",
            status.Id, status.Status);
    }
}
