using System.Text;
using System.Text.Json;
using FoundIt.Api.Data;
using FoundIt.Api.Options;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FoundIt.Api.Services;

public sealed class WhatsAppService : IWhatsAppService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AppDbContext _db;
    private readonly WhatsAppOptions _options;
    private readonly ILogger<WhatsAppService> _logger;

    public WhatsAppService(
        IHttpClientFactory httpClientFactory,
        AppDbContext db,
        IOptions<WhatsAppOptions> options,
        ILogger<WhatsAppService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _db = db;
        _options = options.Value;
        _logger = logger;
    }

    [AutomaticRetry(Attempts = 5)]
    public async Task<string?> SendScanAlertAsync(Guid notificationId)
    {
        var (notification, account) = await LoadNotificationWithAccountAsync(notificationId);
        if (notification is null || account is null) return null;
        if (!ShouldSend(account)) return null;

        var itemName = ExtractFromData(notification.Data, "itemName") ?? "your item";
        var location = ExtractFromData(notification.Data, "location") ?? "an unknown location";

        return await SendTemplateAsync(notification, account.WhatsAppNumber!, "scan_alert", new[]
        {
            account.DisplayName,
            itemName,
            location
        });
    }

    [AutomaticRetry(Attempts = 5)]
    public async Task<string?> SendReportAlertAsync(Guid notificationId)
    {
        var (notification, account) = await LoadNotificationWithAccountAsync(notificationId);
        if (notification is null || account is null) return null;
        if (!ShouldSend(account)) return null;

        var finderName = ExtractFromData(notification.Data, "finderName") ?? "Someone";
        var itemName = ExtractFromData(notification.Data, "itemName") ?? "your item";
        var location = ExtractFromData(notification.Data, "location") ?? "a nearby location";
        var link = ExtractFromData(notification.Data, "link") ?? "https://foundthat.app";

        return await SendTemplateAsync(notification, account.WhatsAppNumber!, "found_report_alert", new[]
        {
            finderName,
            itemName,
            location,
            link
        });
    }

    [AutomaticRetry(Attempts = 5)]
    public async Task<string?> SendLostModeConfirmationAsync(Guid notificationId)
    {
        var (notification, account) = await LoadNotificationWithAccountAsync(notificationId);
        if (notification is null || account is null) return null;
        if (!ShouldSend(account)) return null;

        var itemName = ExtractFromData(notification.Data, "itemName") ?? "your item";

        return await SendTemplateAsync(notification, account.WhatsAppNumber!, "lost_mode_confirmation", new[]
        {
            itemName
        });
    }

    private async Task<(Shared.Models.Entities.Notification? notification, Shared.Models.Entities.Account? account)>
        LoadNotificationWithAccountAsync(Guid notificationId)
    {
        var notification = await _db.Notifications
            .Include(n => n.Account)
            .FirstOrDefaultAsync(n => n.Id == notificationId);

        if (notification is null)
        {
            _logger.LogWarning("Notification {Id} not found — skipping WhatsApp send", notificationId);
            return (null, null);
        }

        return (notification, notification.Account);
    }

    private static bool ShouldSend(Shared.Models.Entities.Account account)
        // TODO: Re-enable WhatsAppVerified check after business verification and auth template approval
        => account.WhatsAppOptIn && !string.IsNullOrWhiteSpace(account.WhatsAppNumber);

    private async Task<string?> SendTemplateAsync(
        Shared.Models.Entities.Notification notification,
        string recipientNumber,
        string templateName,
        string[] parameters)
    {
        var template = parameters.Length > 0
            ? new
            {
                name = templateName,
                language = new { code = "en" },
                components = new[]
                {
                    new
                    {
                        type = "body",
                        parameters = parameters.Select(p => new { type = "text", text = p }).ToArray()
                    }
                }
            }
            : (object)new
            {
                name = templateName,
                language = new { code = "en" }
            };

        var payload = new
        {
            messaging_product = "whatsapp",
            to = recipientNumber,
            type = "template",
            template
        };

        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });

        var client = _httpClientFactory.CreateClient("WhatsApp");
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogInformation("Sending WhatsApp {Template} to {Number} for notification {Id}",
            templateName, recipientNumber, notification.Id);

        var response = await client.PostAsync("messages", content);
        var responseBody = await response.Content.ReadAsStringAsync();

        if (response.IsSuccessStatusCode)
        {
            var result = JsonDocument.Parse(responseBody);
            var messageId = result.RootElement
                .GetProperty("messages")[0]
                .GetProperty("id")
                .GetString();

            notification.WhatsAppMessageId = messageId;
            notification.WhatsAppStatus = "sent";
            notification.WhatsAppStatusAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            _logger.LogInformation("WhatsApp message sent: {MessageId} for notification {Id}",
                messageId, notification.Id);

            return messageId;
        }

        // Store error and throw so Hangfire retries
        notification.WhatsAppStatus = "failed";
        notification.WhatsAppError = responseBody;
        notification.WhatsAppStatusAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogError("WhatsApp API error {Status}: {Body} for notification {Id}",
            response.StatusCode, responseBody, notification.Id);

        throw new InvalidOperationException(
            $"WhatsApp API returned {response.StatusCode}: {responseBody}");
    }

    public async Task SendVerificationCodeAsync(Guid accountId)
    {
        var account = await _db.Users.FindAsync(accountId);
        if (account is null || string.IsNullOrWhiteSpace(account.WhatsAppNumber))
        {
            _logger.LogWarning("Cannot send verification: account {Id} not found or no number", accountId);
            return;
        }

        var code = Random.Shared.Next(100000, 999999).ToString();
        account.WhatsAppVerifyCode = code;
        account.WhatsAppVerifyCodeExpiresAt = DateTime.UtcNow.AddMinutes(10);
        account.WhatsAppVerified = false;
        account.WhatsAppVerifiedAt = null;
        await _db.SaveChangesAsync();

        // Send the code via Meta's managed authentication template (copy-code flow)
        var payload = new
        {
            messaging_product = "whatsapp",
            to = account.WhatsAppNumber,
            type = "template",
            template = new
            {
                name = "verification_code",
                language = new { code = "en" },
                components = new object[]
                {
                    new
                    {
                        type = "body",
                        parameters = new[] { new { type = "text", text = code } }
                    },
                    new
                    {
                        type = "button",
                        sub_type = "url",
                        index = "0",
                        parameters = new[] { new { type = "text", text = code } }
                    }
                }
            }
        };

        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });

        var client = _httpClientFactory.CreateClient("WhatsApp");
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogInformation("Sending WhatsApp verification code to {Number}", account.WhatsAppNumber);

        var response = await client.PostAsync("messages", content);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync();
            _logger.LogError("WhatsApp verification send failed {Status}: {Body}",
                response.StatusCode, errorBody);
            throw new InvalidOperationException($"Failed to send verification code: {response.StatusCode}");
        }
    }

    public async Task<bool> VerifyCodeAsync(Guid accountId, string code)
    {
        var account = await _db.Users.FindAsync(accountId);
        if (account is null) return false;

        if (string.IsNullOrEmpty(account.WhatsAppVerifyCode)
            || account.WhatsAppVerifyCodeExpiresAt < DateTime.UtcNow)
        {
            return false;
        }

        if (account.WhatsAppVerifyCode != code)
        {
            return false;
        }

        account.WhatsAppVerified = true;
        account.WhatsAppVerifiedAt = DateTime.UtcNow;
        account.WhatsAppVerifyCode = null;
        account.WhatsAppVerifyCodeExpiresAt = null;
        await _db.SaveChangesAsync();

        _logger.LogInformation("WhatsApp number verified for account {Id}", accountId);
        return true;
    }

    private static string? ExtractFromData(JsonDocument? data, string key)
    {
        if (data is null) return null;
        return data.RootElement.TryGetProperty(key, out var value) ? value.GetString() : null;
    }
}
