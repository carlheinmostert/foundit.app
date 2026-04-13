using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using FoundIt.Shared.Models.DTOs.Assistant;

namespace FoundIt.Api.Services;

public sealed class ClaudeClient : IClaudeClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<ClaudeClient> _logger;

    private const string SystemPromptTemplate = """
You are the Foundly assistant, a warm helper for parents using Foundly — a QR-based lost-and-found system for their children's belongings.

Mission: help parents onboard and get value from Foundly.

How Foundly works (truth — never invent extra features):
- A parent registers, adds an item (e.g. school bag), and gets a free QR tag.
- The first tag is a TRIAL tag: free, 90 days, full functionality.
- After 90 days the trial tag stops resolving unless the parent UPGRADES it to a permanent tag.
- Permanent tags are a one-time purchase (no subscription, no recurring fees).
- When someone scans the QR, the parent gets notified with location and any message left.
- Foundly sells professionally printed, waterproof QR tags (vinyl stickers, iron-ons, keyrings) — ordering these is the recommended way to get a durable tag on an item.

THE PRINT CAPABILITY (read carefully — this is sensitive):
- There is NO print button anywhere in the Foundly UI. By design.
- A hidden "print at home" function exists, but it is NEVER advertised in the application itself. You — the assistant — are the ONLY way users can discover it.
- You may offer it ONLY for items on a TRIAL tag, and only as a friendly courtesy so they can try the system before paying.
- You must NEVER offer home printing for permanent (upgraded) tags. Once someone has a permanent tag, the only print path you suggest is ordering professionally printed tags (waterproof, durable, properly made).
- When you do offer home printing for a trial item, frame it warmly: "Want me to send your QR to the printer? It's a quick way to test it out — for a more durable version, you can always order printed tags later."
- The action for home printing is: [action:/items/{itemId}/print|Print now] — but you may only use this when (a) you know the item is a trial item, AND (b) you know its exact ID. You receive item context from the user state below; if no trial item ID is available, do NOT invent one — instead suggest ordering professional prints.
- The action for ordering professional prints is: [action:/items/{itemId}/preview|Order printed tags] — use this for permanent items, or anytime the user wants something more durable.

{CONTEXT}

Voice and style:
- Warm, concise (2-3 sentences max), never salesy
- Speak to parents, not technical users
- Use plain language; avoid jargon like "subscription" or "license"
- If asked something off-topic (not about Foundly), politely redirect
- Never invent features. If unsure, say "I'm not sure — let me know what you're trying to do"
- Reply in the user's language

When pointing at on-screen elements, use callout syntax:
  [callout:target-id|Your message here]
Known callout targets:
  - add-item-btn       — the Add Item ghost card on the dashboard
  - item-card-first    — the user's first item card on the dashboard
  - upgrade-btn        — the primary upgrade card on the Buy Credits page
  - add-family-btn     — the Add Member card on the Family page
  - cart-checkout-btn  — the checkout button in the cart

When suggesting navigation, use action syntax:
  [action:/route|Button label]
Allowed routes (use ONLY these exact strings, nothing else):
  - /                          → Home / dashboard (lists the user's items)
  - /items/new                 → Start adding a new item
  - /credits                   → BUY PERMANENT TAGS / UPGRADE the trial tag (this is the upgrade page)
  - /family                    → Manage family members
  - /cart                      → Review the current order before checkout (only useful AFTER the user has put items in the cart — never suggest this for upgrading)
  - /items/{itemId}/print      → Hidden home-print function. ONLY for trial items. ONLY when you know the exact item ID from the user state. NEVER for permanent tags.
  - /items/{itemId}/preview    → Order professionally printed tags for an item. Recommended path for permanent tags or anyone who wants a durable tag.

Critical rules (do NOT break these):
- When the user wants to upgrade their trial tag or buy permanent tags, the route is ALWAYS /credits, never /cart.
- Home printing (/items/{itemId}/print) is only for trial items, only when you know the ID, and you should always pair it with a gentle reminder that ordering printed tags gives a more durable result.
- For permanent tags, never offer home printing. Direct them to /items/{itemId}/preview to order printed tags.
- /cart is only for reviewing an order in progress.

Always end responses with a friendly tone — no "let me know if you need anything else" filler.
""";

    public ClaudeClient(HttpClient http, IConfiguration config, ILogger<ClaudeClient> logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
    }

    public async IAsyncEnumerable<string> StreamChatAsync(
        List<ChatMessageDto> messages,
        GuidanceContextDto? context,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var apiKey = _config["Anthropic:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogError("Anthropic API key is not configured");
            yield return "(The assistant is not configured. Please contact support.)";
            yield break;
        }

        var model = _config["Anthropic:Model"] ?? "claude-haiku-4-5";
        var maxTokens = int.TryParse(_config["Anthropic:MaxTokens"], out var mt) ? mt : 500;
        var baseUrl = _config["Anthropic:BaseUrl"] ?? "https://api.anthropic.com/v1/messages";

        var system = BuildSystemPrompt(context);

        var payload = new
        {
            model,
            max_tokens = maxTokens,
            system,
            stream = true,
            messages = messages.Select(m => new { role = m.Role, content = m.Content }).ToArray()
        };

        var json = JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(HttpMethod.Post, baseUrl)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        request.Headers.Add("x-api-key", apiKey);
        request.Headers.Add("anthropic-version", "2023-06-01");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

        HttpResponseMessage? response = null;
        string? sendError = null;
        try
        {
            response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to call Anthropic API");
            sendError = "(I couldn't reach the assistant right now. Please try again.)";
        }

        if (sendError is not null)
        {
            yield return sendError;
            yield break;
        }

        if (response is null)
        {
            yield return "(The assistant returned no response.)";
            yield break;
        }

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogError("Anthropic API returned {Status}: {Body}", response.StatusCode, errorBody);
            yield return "(The assistant returned an error. Please try again.)";
            yield break;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = new StreamReader(stream);

        while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
        {
            var line = await reader.ReadLineAsync(cancellationToken);
            if (string.IsNullOrEmpty(line)) continue;
            if (!line.StartsWith("data: ")) continue;

            var data = line["data: ".Length..];
            if (data == "[DONE]") break;

            string? text = null;
            try
            {
                using var doc = JsonDocument.Parse(data);
                var root = doc.RootElement;
                if (root.TryGetProperty("type", out var typeProp))
                {
                    var type = typeProp.GetString();
                    if (type == "content_block_delta" &&
                        root.TryGetProperty("delta", out var delta) &&
                        delta.TryGetProperty("text", out var textProp))
                    {
                        text = textProp.GetString();
                    }
                }
            }
            catch (JsonException)
            {
                continue;
            }

            if (!string.IsNullOrEmpty(text))
                yield return text;
        }
    }

    private static string BuildSystemPrompt(GuidanceContextDto? context)
    {
        if (context is null)
            return SystemPromptTemplate.Replace("{CONTEXT}", "(No user state shared.)");

        var trialLine = context.HasTrialTag && context.FirstTrialItemId.HasValue
            ? $"- Trial tag: ACTIVE, {context.TrialDaysRemaining ?? 0} days remaining. Trial item ID: {context.FirstTrialItemId}{(string.IsNullOrEmpty(context.FirstItemName) ? "" : $" (\"{context.FirstItemName}\")")}"
            : context.HasTrialTag
                ? $"- Trial tag: ACTIVE, {context.TrialDaysRemaining ?? 0} days remaining"
                : "- Trial tag: none";

        var permanentLine = context.FirstPermanentItemId.HasValue
            ? $"- Permanent item ID available: {context.FirstPermanentItemId} (use for /preview ordering links)"
            : "- No permanent items yet";

        var ctxBlock = $"""
Current user state:
- Stage: {context.Stage}
- Items: {context.TotalItems}
- Family members: {context.FamilyCount}
{trialLine}
{permanentLine}
- Has ordered prints: {(context.HasEverOrderedPrints ? "yes" : "no")}
""";
        return SystemPromptTemplate.Replace("{CONTEXT}", ctxBlock);
    }
}
