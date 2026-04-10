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
    private const string LastStageKey = "assistant_last_stage";

    private static readonly Regex CalloutRegex = new(@"\[callout:([a-z0-9\-]+)\|([^\]]+)\]", RegexOptions.Compiled);

    private static readonly HashSet<string> KnownTargets =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "add-item-btn",
            "item-card-first",
            "qr-print-btn",
            "upgrade-btn",
            "add-family-btn",
            "cart-checkout-btn"
        };

    private readonly HttpClient _http;
    private readonly IAuthService _auth;
    private readonly ProtectedSessionStorage _session;
    private readonly ILogger<AssistantService> _logger;

    private readonly List<ChatMessageDto> _messages = [];
    private ContextConsent _consent = ContextConsent.Unknown;
    private string? _lastStage;
    private bool _initialized;

    public IReadOnlyList<ChatMessageDto> Messages => _messages;
    public bool IsStreaming { get; private set; }

    public event Action<CalloutRequest>? OnCalloutRequested;
    public event Action? OnMessagesChanged;

    public AssistantService(HttpClient http, IAuthService auth, ProtectedSessionStorage session, ILogger<AssistantService> logger)
    {
        _http = http;
        _auth = auth;
        _session = session;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        if (_initialized) return;
        _initialized = true;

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

            var stageResult = await _session.GetAsync<string>(LastStageKey);
            if (stageResult.Success)
                _lastStage = stageResult.Value;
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

                // Restore newline escape from controller
                var chunk = data.Replace("\\n", "\n");
                assistantMessage.Content += chunk;
                OnMessagesChanged?.Invoke();
            }

            // After streaming completes, parse any callout markers from the full response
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

    public async Task CheckStageTransitionAsync(GuidanceSnapshot snapshot)
    {
        await InitializeAsync();

        var stage = StageName(snapshot);
        if (stage == _lastStage) return;

        _lastStage = stage;
        try
        {
            await _session.SetAsync(LastStageKey, stage);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to persist last stage");
        }

        var callout = BuildProactiveCallout(stage, snapshot);
        if (callout is not null)
            OnCalloutRequested?.Invoke(callout);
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
        _consent = ContextConsent.Unknown;
        _lastStage = null;
        try
        {
            await _session.DeleteAsync(HistoryKey);
            await _session.DeleteAsync(ConsentKey);
            await _session.DeleteAsync(LastStageKey);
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
            // Trim history to last 30 entries to keep session storage small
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
                OnCalloutRequested?.Invoke(new CalloutRequest(target, "From the assistant", text));
            }
            else
            {
                _logger.LogWarning("Bot emitted unknown callout target: {Target}", target);
            }
        }
    }

    private static string StageName(GuidanceSnapshot snapshot)
    {
        if (snapshot.TotalItems == 0) return "BrandNew";
        if (snapshot.IsTrialInGracePeriod) return "GracePeriod";
        if (snapshot.HasTrialTag && snapshot.TrialDaysRemaining is not null and <= 14) return "ExpiryWarning";
        if (snapshot.HasTrialTag && snapshot.TrialDaysRemaining is > 14 && snapshot.TotalItems == 1) return "FirstItem";
        if (snapshot.HasTrialTag) return "Protected";
        if (snapshot.HasUpgradedAnyTag && !snapshot.HasEverOrderedPrints) return "Upgraded";
        return "PowerUser";
    }

    private static CalloutRequest? BuildProactiveCallout(string stage, GuidanceSnapshot snapshot)
    {
        var firstTrialId = snapshot.FirstTrialItemId;
        var firstPermanentId = snapshot.FirstPermanentItemId;

        return stage switch
        {
            "BrandNew" => new CalloutRequest(
                "add-item-btn",
                "Welcome to Foundly!",
                "Tap here to protect your first item. You get a free QR tag for 90 days."),

            "FirstItem" when firstTrialId.HasValue => new CalloutRequest(
                "item-card-first",
                "Your item is protected!",
                "Want to print the QR code now? It only takes a moment.",
                ActionLabel: "Print now",
                ActionHref: $"/items/{firstTrialId}/print"),

            "ExpiryWarning" => new CalloutRequest(
                "item-card-first",
                $"{snapshot.TrialDaysRemaining ?? 0} days left on trial",
                "Upgrade to keep protection forever — your scan history carries over.",
                ActionLabel: "See options",
                ActionHref: "/credits"),

            "GracePeriod" => new CalloutRequest(
                "item-card-first",
                "Trial expired",
                "There's still a grace period, but scans will stop soon. Upgrade to stay protected.",
                CalloutVariant.Urgent,
                ActionLabel: "Upgrade now",
                ActionHref: "/credits"),

            "Upgraded" when firstPermanentId.HasValue => new CalloutRequest(
                "item-card-first",
                "Tag upgraded!",
                "All scan history preserved. Ready to order a professional printed tag?",
                ActionLabel: "Order prints",
                ActionHref: $"/items/{firstPermanentId}/preview"),

            _ => null
        };
    }
}
