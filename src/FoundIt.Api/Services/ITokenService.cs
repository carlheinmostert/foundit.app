using System.Security.Claims;
using FoundIt.Shared.Models.Entities;

namespace FoundIt.Api.Services;

public interface ITokenService
{
    string GenerateAccessToken(Account account, IList<string> roles);
    string GenerateRefreshToken();
    ClaimsPrincipal? ValidateExpiredToken(string token);
}
