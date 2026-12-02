using FoundIt.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Mcp;

/// <summary>
/// Validates the MCP API key from the Authorization header on MCP endpoints.
/// Populates <see cref="McpAccountContext"/> with the configured account ID
/// so that MCP tools scope all queries to that account.
/// </summary>
/// <remarks>
/// <c>Mcp:AccountId</c> can be set to a specific GUID, or to an email address
/// (e.g. <c>parent@test.com</c>) which will be resolved to the account ID on
/// first request. This avoids needing to know the GUID at config time.
/// </remarks>
public class McpApiKeyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _expectedApiKey;
    private readonly string _accountIdOrEmail;
    private readonly ILogger<McpApiKeyMiddleware> _logger;

    private Guid? _resolvedAccountId;

    public McpApiKeyMiddleware(
        RequestDelegate next,
        IConfiguration configuration,
        ILogger<McpApiKeyMiddleware> logger)
    {
        _next = next;
        _logger = logger;

        _expectedApiKey = configuration["Mcp:ApiKey"]
            ?? throw new InvalidOperationException("Mcp:ApiKey is not configured.");

        _accountIdOrEmail = configuration["Mcp:AccountId"]
            ?? throw new InvalidOperationException("Mcp:AccountId is not configured.");

        // Pre-resolve if it is already a valid GUID
        if (Guid.TryParse(_accountIdOrEmail, out var guid) && guid != Guid.Empty)
            _resolvedAccountId = guid;
    }

    public async Task InvokeAsync(HttpContext context, McpAccountContext accountContext)
    {
        var authHeader = context.Request.Headers.Authorization.ToString();

        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("MCP request rejected: missing or invalid Authorization header");
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Missing or invalid Authorization header. Use: Bearer {api-key}");
            return;
        }

        var providedKey = authHeader["Bearer ".Length..].Trim();

        if (!string.Equals(providedKey, _expectedApiKey, StringComparison.Ordinal))
        {
            _logger.LogWarning("MCP request rejected: invalid API key");
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Invalid API key.");
            return;
        }

        // Lazily resolve email -> account ID on first authenticated request
        if (_resolvedAccountId is null)
        {
            var db = context.RequestServices.GetRequiredService<AppDbContext>();
            var user = await db.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Email == _accountIdOrEmail);

            if (user is null)
            {
                _logger.LogError("MCP AccountId '{Value}' could not be resolved to an account", _accountIdOrEmail);
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await context.Response.WriteAsync($"Mcp:AccountId '{_accountIdOrEmail}' does not match any account.");
                return;
            }

            _resolvedAccountId = user.Id;
            _logger.LogInformation("MCP resolved account '{Email}' to {AccountId}", _accountIdOrEmail, _resolvedAccountId);
        }

        accountContext.AccountId = _resolvedAccountId.Value;
        await _next(context);
    }
}
