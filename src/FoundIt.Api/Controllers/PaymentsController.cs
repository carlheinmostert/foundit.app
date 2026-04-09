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

        // Read raw body to preserve field order for signature verification
        Request.EnableBuffering();
        using var reader = new StreamReader(Request.Body);
        var rawBody = await reader.ReadToEndAsync();

        logger.LogInformation("ITN received from {Ip}, body length {Len}", remoteIp, rawBody.Length);

        await payFastService.ProcessItnAsync(rawBody, remoteIp);

        // PayFast expects 200 OK regardless of processing result
        return Ok();
    }

    /// <summary>Cancel a pending payment and restore orders to cart.</summary>
    [HttpPost("{paymentId:guid}/cancel")]
    [AllowAnonymous]
    public async Task<IActionResult> Cancel(Guid paymentId)
    {
        var cancelled = await payFastService.CancelPaymentAsync(paymentId);
        return cancelled ? Ok() : NotFound();
    }

    private Guid? GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return userId is not null ? Guid.Parse(userId) : null;
    }
}
