using FoundIt.Shared.Models.DTOs.Assistant;

namespace FoundIt.Web.Services;

public sealed record CalloutRequest(
    string Id,
    string TargetId,
    string Title,
    string Text,
    CalloutVariant Variant = CalloutVariant.Normal,
    string? ActionLabel = null,
    string? ActionHref = null);

public enum CalloutVariant { Normal, Urgent }

public enum ContextConsent { Unknown, Granted, Denied }

public interface IAssistantService
{
    /// <summary>Live conversation history (in-memory + persisted to session storage).</summary>
    IReadOnlyList<ChatMessageDto> Messages { get; }

    /// <summary>True if a streamed response is currently being received.</summary>
    bool IsStreaming { get; }

    /// <summary>Raised whenever a callout should be displayed (proactive or from a bot reply).</summary>
    event Action<CalloutRequest>? OnCalloutRequested;

    /// <summary>Raised whenever the message list changes so the UI can re-render.</summary>
    event Action? OnMessagesChanged;

    /// <summary>Restore conversation + consent + dismissed-moments from session storage. Idempotent.</summary>
    Task InitializeAsync();

    /// <summary>Current consent state for sharing user context with the assistant.</summary>
    Task<ContextConsent> GetConsentAsync();

    Task SetConsentAsync(ContextConsent consent);

    /// <summary>Send a user message and stream the assistant reply into Messages.</summary>
    Task SendMessageAsync(string text, GuidanceContextDto? context, CancellationToken cancellationToken = default);

    /// <summary>Evaluates all proactive guidance moments against the snapshot and fires every applicable, undismissed callout. Multiple may queue.</summary>
    Task EvaluateProactiveAsync(GuidanceSnapshot snapshot);

    /// <summary>Mark a moment as dismissed so it won't fire again this session.</summary>
    Task DismissMomentAsync(string momentId);

    /// <summary>Manually emit a callout (used by code paths that want to anchor a tooltip without going through the bot).</summary>
    void EmitCallout(CalloutRequest request);

    /// <summary>Clear conversation history (e.g. logout).</summary>
    Task ClearAsync();
}
