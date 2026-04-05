using FoundIt.Shared.Models.DTOs.Auth;

namespace FoundIt.Web.Services;

public record AuthResult(bool Success, string? Token, string? Error, AccountDto? Account);

public interface IAuthService
{
    Task RestoreSessionAsync();
    Task<AuthResult> LoginAsync(string email, string password);
    Task<AuthResult> RegisterAsync(string email, string password, string displayName);
    Task LogoutAsync();
    Task RefreshAccountAsync();
    string? GetToken();
    bool IsAuthenticated { get; }
    AccountDto? CurrentAccount { get; }
    event Action? OnAuthStateChanged;
}
