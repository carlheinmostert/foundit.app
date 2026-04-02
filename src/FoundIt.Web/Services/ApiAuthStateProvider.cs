using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace FoundIt.Web.Services;

public class ApiAuthStateProvider : AuthenticationStateProvider, IDisposable
{
    private readonly IAuthService _authService;
    private readonly ILogger<ApiAuthStateProvider> _logger;
    private Task<bool>? _sessionRestoreTask;

    public ApiAuthStateProvider(IAuthService authService, ILogger<ApiAuthStateProvider> logger)
    {
        _authService = authService;
        _logger = logger;
        _authService.OnAuthStateChanged += HandleAuthStateChanged;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        // On the very first call, kick off session restore and wait for it.
        // This ensures AuthorizeRouteView never sees "anonymous" before the
        // session/dev-auto-login has had a chance to run.
        // ProtectedSessionStorage is available because prerender is disabled.
        await EnsureSessionRestoredAsync();

        var token = _authService.GetToken();

        if (string.IsNullOrEmpty(token))
        {
            var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
            return new AuthenticationState(anonymous);
        }

        var claims = ParseClaimsFromJwt(token);
        var identity = new ClaimsIdentity(claims, "jwt");
        var user = new ClaimsPrincipal(identity);

        return new AuthenticationState(user);
    }

    /// <summary>
    /// Ensures RestoreSessionAsync runs exactly once and all callers await the same task.
    /// Safe to call multiple times — only the first call does work.
    /// </summary>
    private Task<bool> EnsureSessionRestoredAsync()
    {
        return _sessionRestoreTask ??= RestoreSessionCoreAsync();
    }

    private async Task<bool> RestoreSessionCoreAsync()
    {
        if (_authService.IsAuthenticated) return true;

        try
        {
            await _authService.RestoreSessionAsync();
            return _authService.IsAuthenticated;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Session restore failed");
            return false;
        }
    }

    /// <summary>
    /// Call from OnAfterRenderAsync to trigger a re-evaluation of auth state
    /// after the circuit is fully established. Safe to call multiple times.
    /// </summary>
    public async Task TryRestoreSessionAsync()
    {
        await EnsureSessionRestoredAsync();
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    private void HandleAuthStateChanged()
    {
        var authState = GetAuthenticationStateAsync();
        NotifyAuthenticationStateChanged(authState);
    }

    private IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
    {
        try
        {
            var handler = new JwtSecurityTokenHandler();
            var token = handler.ReadJwtToken(jwt);
            return token.Claims;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse claims from JWT token");
            return [];
        }
    }

    public void Dispose()
    {
        _authService.OnAuthStateChanged -= HandleAuthStateChanged;
    }
}
