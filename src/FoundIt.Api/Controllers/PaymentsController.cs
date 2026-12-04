using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FoundIt.Api.Controllers;

[ApiController]
[Route("v1/payments")]
public sealed class PaymentsController(IPayFastService payFastService, ILogger<PaymentsController> logger) : ApiControllerBase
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

        // Read raw body to preserve field order for signature validation
        using var reader = new StreamReader(Request.Body);
        var rawBody = await reader.ReadToEndAsync();

        logger.LogInformation("ITN received from {Ip}, body length {Length}", remoteIp, rawBody.Length);

        try
        {
            await payFastService.ProcessItnAsync(rawBody, remoteIp);
        }
        catch (Exception ex)
        {
            // PayFast retries on non-200 — always return 200 and log the failure
            logger.LogError(ex, "ITN processing failed for body length {Length}", rawBody.Length);
        }

        return Ok();
    }

    /// <summary>Cancel a pending payment and restore order to cart.</summary>
    [HttpPost("{paymentId:guid}/cancel")]
    [AllowAnonymous]
    public async Task<IActionResult> Cancel(Guid paymentId)
    {
        var result = await payFastService.CancelPaymentAsync(paymentId);
        return result ? Ok() : NotFound();
    }

}
