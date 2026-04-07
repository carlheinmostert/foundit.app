using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Route("v1/payments")]
public sealed class PaymentsController(IPayFastService payFastService, ILogger<PaymentsController> logger) : ControllerBase
{
    /// <summary>Initiate checkout for all cart orders. Returns PayFast redirect URL and form fields.</summary>
    [HttpPost("checkout")]
    [Authorize]
    public async Task<IActionResult> Checkout()
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        try
        {
            var result = await payFastService.InitiateCheckoutAsync(accountId.Value);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>PayFast ITN (Instant Transaction Notification) webhook. Called by PayFast servers — NOT authenticated.</summary>
    [HttpPost("notify")]
    [AllowAnonymous]
    public async Task<IActionResult> Notify()
    {
        var remoteIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "";
        var form = await Request.ReadFormAsync();

        logger.LogInformation("ITN received from {Ip} for payment {PaymentId}",
            remoteIp, form["m_payment_id"]);

        await payFastService.ProcessItnAsync(form, remoteIp);

        // PayFast expects 200 OK regardless of processing result
        return Ok();
    }

    private Guid? GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return userId is not null ? Guid.Parse(userId) : null;
    }
}
