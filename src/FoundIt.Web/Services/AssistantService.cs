using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using FoundIt.Shared.Models.DTOs.Assistant;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace FoundIt.Web.Services;

public sealed class AssistantService : IAssistantService
{
    private const string HistoryKey = "assistant_history";
    private const string ConsentKey = "assistant_consent";
    private const string DismissedKey = "assistant_dismissed_moments";

    private static readonly Regex CalloutRegex = new(@"\[callout:([a-z0-9\-]+)\|([^\]]+)\]", RegexOptions.Compiled);

    private static readonly HashSet<string> KnownTargets =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "add-item-btn",
            "item-card-first",
            "trial-item-card",
            "draft-item-card",
            "upgrade-btn",
            "add-family-btn",
            "cart-checkout-btn"
        };

    private readonly HttpClient _http;
    private readonly IAuthService _auth;
    private readonly ProtectedSessionStorage _session;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<AssistantService> _logger;

    private readonly List<ChatMessageDto> _messages = [];
    private readonly HashSet<string> _dismissedMoments = new(StringComparer.OrdinalIgnoreCase);
    private ContextConsent _consent = ContextConsent.Unknown;
    private bool _initialized;

    public IReadOnlyList<ChatMessageDto> Messages => _messages;
    public bool IsStreaming { get; private set; }

    public event Action<CalloutRequest>? OnCalloutRequested;
    public event Action? OnMessagesChanged;

    public AssistantService(HttpClient http, IAuthService auth, ProtectedSessionStorage session, IWebHostEnvironment env, ILogger<AssistantService> logger)
    {
        _http = http;
        _auth = auth;
        _session = session;
        _env = env;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        _initialized = true;

        // Dev mode: wipe assistant state on every fresh circuit so each
        // page reload starts a clean conversation, dismissed callouts re-fire,
        // and the consent banner reappears. Makes iterating painless.
        if (_env.IsDevelopment())
        {
            try
            {
                await _session.DeleteAsync(HistoryKey);
                await _session.DeleteAsync(ConsentKey);
                await _session.DeleteAsync(DismissedKey);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to wipe assistant state in dev mode");
            }
            _messages.Clear();
            _dismissedMoments.Clear();
            _consent = ContextConsent.Unknown;
            return;
        }

        try
        {
            var historyResult = await _session.GetAsync<List<ChatMessageDto>>(HistoryKey);
            if (historyResult.Success && historyResult.Value is not null)
            {
                _messages.Clear();
                _messages.AddRange(historyResult.Value);
            }

            var consentResult = await _session.GetAsync<string>(ConsentKey);
            if (consentResult.Success && Enum.TryParse<ContextConsent>(consentResult.Value, out var c))
                _consent = c;

            var dismissedResult = await _session.GetAsync<List<string>>(DismissedKey);
            if (dismissedResult.Success && dismissedResult.Value is not null)
            {
                _dismissedMoments.Clear();
                foreach (var id in dismissedResult.Value) _dismissedMoments.Add(id);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to restore assistant state");
        }
    }

    public Task<ContextConsent> GetConsentAsync() => Task.FromResult(_consent);

    public async Task SetConsentAsync(ContextConsent consent)
    {
        _consent = consent;
        try
        {
            await _session.SetAsync(ConsentKey, consent.ToString());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to persist consent");
        }
    }

    public async Task SendMessageAsync(string text, GuidanceContextDto? context, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        if (IsStreaming) return;

        _messages.Add(new ChatMessageDto { Role = "user", Content = text });
        var assistantMessage = new ChatMessageDto { Role = "assistant", Content = string.Empty };
        _messages.Add(assistantMessage);
        IsStreaming = true;
        OnMessagesChanged?.Invoke();

        var shareContext = _consent == ContextConsent.Granted;
        var payload = new ChatRequestDto
        {
            Messages = _messages
                .Where(m => m.Role == "user" || (m.Role == "assistant" && !string.IsNullOrEmpty(m.Content)))
                .ToList(),
            ShareContext = shareContext,
            Context = shareContext ? context : null
        };

        try
        {
            var token = _auth.GetToken();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/guidance/chat")
            {
                Content = JsonContent.Create(payload)
            };
            if (!string.IsNullOrEmpty(token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

            using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);

            while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(cancellationToken);
                if (string.IsNullOrEmpty(line)) continue;
                if (!line.StartsWith("data: ")) continue;

                var data = line["data: ".Length..];
                if (data == "[DONE]") break;

                var chunk = data.Replace("\\n", "\n");
                assistantMessage.Content += chunk;
                OnMessagesChanged?.Invoke();
            }

            ParseAndEmitCallouts(assistantMessage.Content);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to stream assistant response");
            assistantMessage.Content = "(Sorry, I couldn't reach the assistant just now. Please try again.)";
        }
        finally
        {
            IsStreaming = false;
            OnMessagesChanged?.Invoke();
            await PersistHistoryAsync();
        }
    }

    public async Task EvaluateProactiveAsync(GuidanceSnapshot snapshot)
    {
        await InitializeAsync();

        // Build all applicable moments in priority order. Each moment fires
        // independently, gated by its own dismissal id, so multiple can queue
        // up on the same page load and the user dismisses through them.
        foreach (var moment in BuildMoments(snapshot))
        {
            if (_dismissedMoments.Contains(moment.Id)) continue;
            OnCalloutRequested?.Invoke(moment);
        }
    }

    public async Task DismissMomentAsync(string momentId)
    {
        if (string.IsNullOrEmpty(momentId)) return;
        if (!_dismissedMoments.Add(momentId)) return;

        try
        {
            await _session.SetAsync(DismissedKey, _dismissedMoments.ToList());
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to persist dismissed moments");
        }
    }

    public void EmitCallout(CalloutRequest request)
    {
        if (!KnownTargets.Contains(request.TargetId))
        {
            _logger.LogWarning("Unknown callout target: {Target}", request.TargetId);
            return;
        }
        OnCalloutRequested?.Invoke(request);
    }

    public async Task ClearAsync()
    {
        _messages.Clear();
        _dismissedMoments.Clear();
        _consent = ContextConsent.Unknown;
        try
        {
            await _session.DeleteAsync(HistoryKey);
            await _session.DeleteAsync(ConsentKey);
            await _session.DeleteAsync(DismissedKey);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to clear assistant state");
        }
        OnMessagesChanged?.Invoke();
    }

    private async Task PersistHistoryAsync()
    {
        try
        {
            var trimmed = _messages.TakeLast(30).ToList();
            await _session.SetAsync(HistoryKey, trimmed);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to persist conversation history");
        }
    }

    private void ParseAndEmitCallouts(string content)
    {
        foreach (Match match in CalloutRegex.Matches(content))
        {
            var target = match.Groups[1].Value;
            var text = match.Groups[2].Value.Trim();
            if (KnownTargets.Contains(target))
            {
                OnCalloutRequested?.Invoke(new CalloutRequest(
                    Id: $"chat-{Guid.NewGuid():N}",
                    TargetId: target,
                    Title: "From the assistant",
                    Text: text));
            }
            else
            {
                _logger.LogWarning("Bot emitted unknown callout target: {Target}", target);
            }
        }
    }

    private static IEnumerable<CalloutRequest> BuildMoments(GuidanceSnapshot s)
    {
        // Priority 1: Brand new — no items at all
        if (s.TotalItems == 0)
        {
            yield return new CalloutRequest(
                Id: "moment-brand-new",
                TargetId: "add-item-btn",
                Title: "Welcome to Foundly!",
                Text: "Tap here to protect your first item. You get a free QR tag for 90 days.");
            yield break;
        }

        // Priority 2: Trial in grace period (urgent)
        if (s.IsTrialInGracePeriod)
        {
            yield return new CalloutRequest(
                Id: "moment-trial-grace",
                TargetId: "trial-item-card",
                Title: "Trial expired",
                Text: "There's still a grace period, but scans will stop soon. Upgrade to stay protected.",
                Variant: CalloutVariant.Urgent,
                ActionLabel: "Upgrade now",
                ActionHref: "/credits");
        }

        // Priority 3: Trial expiring within 14 days
        if (s.HasTrialTag && s.TrialDaysRemaining is not null and > 0 and <= 14)
        {
            yield return new CalloutRequest(
                Id: "moment-trial-expiry",
                TargetId: "trial-item-card",
                Title: $"{s.TrialDaysRemaining} days left on trial",
                Text: "Upgrade to keep protection forever — your scan history carries over.",
                ActionLabel: "See options",
                ActionHref: "/credits");
        }

        // Priority 4: Draft item needs a tag credit
        if (s.HasDraftItems && s.FirstDraftItemId.HasValue)
        {
            yield return new CalloutRequest(
                Id: "moment-draft-needs-credit",
                TargetId: "draft-item-card",
                Title: "Activate this item",
                Text: "This item is waiting for a QR tag. Allocate a credit (or buy one) to make it scannable.",
                ActionLabel: "Buy credits",
                ActionHref: "/credits");
        }

        // Priority 5: Trial item with no scans yet — offer to print
        if (s.HasTrialTag && s.TrialScanCount == 0 && s.FirstTrialItemId.HasValue)
        {
            yield return new CalloutRequest(
                Id: "moment-trial-print",
                TargetId: "trial-item-card",
                Title: "Your item is protected!",
                Text: "Want me to print your QR? It's a quick way to test it out — for a more durable version, you can always order printed tags later.",
                ActionLabel: "Print now",
                ActionHref: $"/items/{s.FirstTrialItemId}/print");
        }

        // Priority 6: Tag was upgraded — nudge toward ordering professional prints
        if (s.HasUpgradedAnyTag && !s.HasEverOrderedPrints && s.FirstPermanentItemId.HasValue)
        {
            yield return new CalloutRequest(
                Id: "moment-tag-upgraded",
                TargetId: "item-card-first",
                Title: "Tag upgraded!",
                Text: "All scan history preserved. Ready to order a professional printed tag?",
                ActionLabel: "Order prints",
                ActionHref: $"/items/{s.FirstPermanentItemId}/preview");
        }
    }
}
