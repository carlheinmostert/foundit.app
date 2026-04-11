using System.Net.Http.Json;
using FoundIt.Shared.Models.DTOs.Auth;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;

namespace FoundIt.Web.Services;

public class AuthService : IAuthService
{
    private readonly HttpClient _http;
    private readonly ProtectedSessionStorage _sessionStorage;
    private readonly IConfiguration _config;
    private string? _token;
    private string? _refreshToken;

    public AuthService(HttpClient http, ProtectedSessionStorage sessionStorage, IConfiguration config)
    {
        _http = http;
        _sessionStorage = sessionStorage;
        _config = config;
    }

    public bool IsAuthenticated => !string.IsNullOrEmpty(_token);
    public AccountDto? CurrentAccount { get; private set; }
    public event Action? OnAuthStateChanged;

    public string? GetToken() => _token;

    /// <summary>
    /// Restores token from session storage on circuit reconnect / page refresh.
    /// Called by ApiAuthStateProvider.
    /// </summary>
    public async Task RestoreSessionAsync()
    {
        try
        {
            var tokenResult = await _sessionStorage.GetAsync<string>("auth_token");
            var refreshResult = await _sessionStorage.GetAsync<string>("auth_refresh_token");
            var accountResult = await _sessionStorage.GetAsync<AccountDto>("auth_account");

            if (tokenResult.Success && !string.IsNullOrEmpty(tokenResult.Value))
            {
                _token = tokenResult.Value;
                _refreshToken = refreshResult.Success ? refreshResult.Value : null;
                CurrentAccount = accountResult.Success ? accountResult.Value : null;

                // Verify the token is still valid by calling /me
                if (CurrentAccount is null)
                {
                    _http.DefaultRequestHeaders.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _token);
                    var response = await _http.GetAsync("/v1/auth/me");
                    if (response.IsSuccessStatusCode)
                    {
                        CurrentAccount = await response.Content.ReadFromJsonAsync<AccountDto>();
                    }
                    else if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                    {
                        // Token expired — try refresh
                        if (!await TryRefreshTokenAsync())
                        {
                            _token = null;
                            _refreshToken = null;
                            await ClearSessionAsync();
                        }
                    }
                    else
                    {
                        _token = null;
                        _refreshToken = null;
                        await ClearSessionAsync();
                    }
                }

                OnAuthStateChanged?.Invoke();
            }
        }
        catch
        {
            // ProtectedSessionStorage is not available during Blazor Server prerender;
            // this is expected and safe to ignore.
        }

        // Dev auto-login: if no session restored and auto-login is configured, login automatically
        if (!IsAuthenticated)
        {
            var autoLoginEnabled = _config.GetValue<bool>("DevAutoLogin:Enabled");
            var autoLoginEmail = _config["DevAutoLogin:Email"];
            var autoLoginPassword = _config["DevAutoLogin:Password"];

            if (autoLoginEnabled && !string.IsNullOrEmpty(autoLoginEmail) && !string.IsNullOrEmpty(autoLoginPassword))
            {
                try
                {
                    await LoginAsync(autoLoginEmail, autoLoginPassword);
                }
                catch { /* auto-login failed, user will see login page */ }
            }
        }
    }

    public async Task<AuthResult> LoginAsync(string email, string password)
    {
        try
        {
            var request = new LoginRequest { Email = email, Password = password };
            var response = await _http.PostAsJsonAsync("/v1/auth/login", request);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                return new AuthResult(false, null, error, null);
            }

            var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>();
            if (authResponse is null)
                return new AuthResult(false, null, "Invalid response from server.", null);

            _token = authResponse.AccessToken;
            _refreshToken = authResponse.RefreshToken;
            CurrentAccount = authResponse.Account;

            await SaveSessionAsync();
            OnAuthStateChanged?.Invoke();

            return new AuthResult(true, _token, null, authResponse.Account);
        }
        catch (Exception ex)
        {
            return new AuthResult(false, null, ex.Message, null);
        }
    }

    public async Task<AuthResult> RegisterAsync(string email, string password, string displayName)
    {
        try
        {
            var request = new RegisterRequest
            {
                Email = email,
                Password = password,
                DisplayName = displayName,
                AcceptTerms = true,
                AcceptPrivacy = true
            };
            var response = await _http.PostAsJsonAsync("/v1/auth/register", request);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                return new AuthResult(false, null, error, null);
            }

            var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>();
            if (authResponse is null)
                return new AuthResult(false, null, "Invalid response from server.", null);

            _token = authResponse.AccessToken;
            _refreshToken = authResponse.RefreshToken;
            CurrentAccount = authResponse.Account;

            await SaveSessionAsync();
            OnAuthStateChanged?.Invoke();

            return new AuthResult(true, _token, null, authResponse.Account);
        }
        catch (Exception ex)
        {
            return new AuthResult(false, null, ex.Message, null);
        }
    }

    public async Task LogoutAsync()
    {
        // Revoke the refresh token on the server
        if (!string.IsNullOrEmpty(_refreshToken))
        {
            try
            {
                _http.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _token);
                await _http.PostAsJsonAsync("/v1/auth/logout", new RefreshTokenRequest { RefreshToken = _refreshToken });
            }
            catch { /* best effort */ }
        }

        _token = null;
        _refreshToken = null;
        CurrentAccount = null;
        await ClearSessionAsync();
        OnAuthStateChanged?.Invoke();
    }

    public async Task<bool> TryRefreshTokenAsync()
    {
        if (string.IsNullOrEmpty(_refreshToken))
            return false;

        try
        {
            var request = new RefreshTokenRequest { RefreshToken = _refreshToken };
            var response = await _http.PostAsJsonAsync("/v1/auth/refresh", request);

            if (!response.IsSuccessStatusCode)
                return false;

            var authResponse = await response.Content.ReadFromJsonAsync<AuthResponse>();
            if (authResponse is null)
                return false;

            _token = authResponse.AccessToken;
            _refreshToken = authResponse.RefreshToken;
            CurrentAccount = authResponse.Account;

            _http.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _token);

            await SaveSessionAsync();
            OnAuthStateChanged?.Invoke();

            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task RefreshAccountAsync()
    {
        try
        {
            var response = await _http.GetAsync("/v1/auth/me");
            if (response.IsSuccessStatusCode)
            {
                CurrentAccount = await response.Content.ReadFromJsonAsync<AccountDto>();
                await SaveSessionAsync();
                OnAuthStateChanged?.Invoke();
            }
        }
        catch { /* best effort */ }
    }

    private async Task SaveSessionAsync()
    {
        try
        {
            await _sessionStorage.SetAsync("auth_token", _token!);
            if (_refreshToken is not null)
                await _sessionStorage.SetAsync("auth_refresh_token", _refreshToken);
            if (CurrentAccount is not null)
                await _sessionStorage.SetAsync("auth_account", CurrentAccount);
        }
        catch
        {
            // ProtectedSessionStorage throws during Blazor Server prerender; safe to ignore.
        }
    }

    private async Task ClearSessionAsync()
    {
        try
        {
            await _sessionStorage.DeleteAsync("auth_token");
            await _sessionStorage.DeleteAsync("auth_refresh_token");
            await _sessionStorage.DeleteAsync("auth_account");
        }
        catch
        {
            // ProtectedSessionStorage throws during Blazor Server prerender; safe to ignore.
        }
    }
}
