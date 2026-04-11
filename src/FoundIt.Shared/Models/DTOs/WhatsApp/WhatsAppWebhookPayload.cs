using System.Text.Json.Serialization;

namespace FoundIt.Shared.Models.DTOs.WhatsApp;

public record WhatsAppWebhookPayload(
    [property: JsonPropertyName("entry")] List<WebhookEntry>? Entry);

public record WebhookEntry(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("changes")] List<WebhookChange>? Changes);

public record WebhookChange(
    [property: JsonPropertyName("value")] WebhookValue? Value,
    [property: JsonPropertyName("field")] string? Field);

public record WebhookValue(
    [property: JsonPropertyName("statuses")] List<WebhookStatus>? Statuses);

public record WebhookStatus(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("timestamp")] string Timestamp,
    [property: JsonPropertyName("recipient_id")] string? RecipientId,
    [property: JsonPropertyName("errors")] List<WebhookError>? Errors);

public record WebhookError(
    [property: JsonPropertyName("code")] int Code,
    [property: JsonPropertyName("title")] string? Title);
