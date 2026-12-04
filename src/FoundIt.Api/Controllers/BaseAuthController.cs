using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

/// <summary>
/// Base controller that provides authenticated account ID extraction from JWT claims.
/// All controllers requiring user identity should inherit from this class.
/// Routes calling <see cref="GetAccountId"/> must be protected by [Authorize].
/// </summary>
public abstract class BaseAuthController : ControllerBase
{
    /// <summary>
    /// Extracts the authenticated account's Guid from the current user's JWT claims.
    /// Throws <see cref="InvalidOperationException"/> if the identity claim is absent,
    /// which indicates a misconfigured auth pipeline (should never occur under normal operation).
    /// </summary>
    protected Guid GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("User identity claim is missing from the JWT.");
        return Guid.Parse(userId);
    }
}
