using System.Net.Http.Json;
using FoundIt.Shared.Models.DTOs.Auth;

namespace FoundIt.Web.Services;

public class AuthService : IAuthService
{
    private readonly HttpClient _http;
    private string? _token;

    public AuthService(HttpClient http)
    {
        _http = http;
    }

    public bool IsAuthenticated => !string.IsNullOrEmpty(_token);
    public AccountDto? CurrentAccount { get; private set; }
    public event Action? OnAuthStateChanged;

    public string? GetToken() => _token;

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
            CurrentAccount = authResponse.Account;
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
            CurrentAccount = authResponse.Account;
            OnAuthStateChanged?.Invoke();

            return new AuthResult(true, _token, null, authResponse.Account);
        }
        catch (Exception ex)
        {
            return new AuthResult(false, null, ex.Message, null);
        }
    }

    public Task LogoutAsync()
    {
        _token = null;
        CurrentAccount = null;
        OnAuthStateChanged?.Invoke();
        return Task.CompletedTask;
    }
}
