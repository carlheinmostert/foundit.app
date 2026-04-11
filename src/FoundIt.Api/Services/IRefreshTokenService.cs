using FoundIt.Shared.Models.Entities;

namespace FoundIt.Api.Services;

public interface IRefreshTokenService
{
    Task<string> CreateAsync(Guid accountId, int expirationDays);
    Task<RefreshToken?> GetByTokenAsync(string token);
    Task RevokeAsync(string token, string? replacedByToken = null);
    Task RevokeAllForAccountAsync(Guid accountId);
}
