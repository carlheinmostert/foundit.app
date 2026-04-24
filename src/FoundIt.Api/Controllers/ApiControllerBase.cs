using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

/// <summary>
/// Shared base for authenticated API controllers. Provides a safe
/// <see cref="GetAccountId"/> helper that avoids duplicating JWT claim
/// parsing across every controller.
/// </summary>
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Returns the authenticated account ID, or <c>null</c> if the claim is
    /// missing or cannot be parsed. Controllers that require authentication
    /// should return <see cref="ControllerBase.Unauthorized()"/> when this is null.
    /// </summary>
    protected Guid? GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (userId is null) return null;
        return Guid.TryParse(userId, out var id) ? id : null;
    }
}
