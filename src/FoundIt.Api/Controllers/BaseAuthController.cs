using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

public abstract class BaseAuthController : ControllerBase
{
    protected Guid GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!Guid.TryParse(userId, out var id))
            throw new InvalidOperationException("Authenticated request is missing a valid account ID claim.");

        return id;
    }
}
