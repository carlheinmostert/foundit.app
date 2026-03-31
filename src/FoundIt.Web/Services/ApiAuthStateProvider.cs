using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace FoundIt.Web.Services;

public class ApiAuthStateProvider : AuthenticationStateProvider, IDisposable
{
    private readonly IAuthService _authService;
    private readonly ILogger<ApiAuthStateProvider> _logger;

    public ApiAuthStateProvider(IAuthService authService, ILogger<ApiAuthStateProvider> logger)
    {
        _authService = authService;
        _logger = logger;
        _authService.OnAuthStateChanged += HandleAuthStateChanged;
    }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = _authService.GetToken();

        // If no token, try auto-login (dev mode) before returning anonymous
        if (string.IsNullOrEmpty(token))
        {
            try
            {
                await _authService.RestoreSessionAsync();
                token = _authService.GetToken();
            }
            catch
            {
                // RestoreSession may fail during prerender — that's OK
            }
        }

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
    /// Call this after the circuit is established (e.g. from OnAfterRenderAsync)
    /// to restore the session from browser storage.
    /// </summary>
    public async Task TryRestoreSessionAsync()
    {
        if (_authService.IsAuthenticated) return;

        await _authService.RestoreSessionAsync();

        if (_authService.IsAuthenticated)
        {
            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }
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
