using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

/// <summary>
/// Base class for all authenticated API controllers. Provides <see cref="AccountId"/>
/// derived from the JWT claim. Callers must be protected by [Authorize] — the property
/// throws if no valid claim is present.
/// </summary>
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid AccountId
    {
        get
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

            return Guid.Parse(userId!);
        }
    }
}
