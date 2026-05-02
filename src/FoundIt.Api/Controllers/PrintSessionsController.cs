using FoundIt.Api.Data;
using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.PrintSessions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers;

[ApiController]
[Authorize]
[Route("v1/print-sessions")]
public sealed class PrintSessionsController : BaseAuthController
{
    private readonly AppDbContext _db;
    private readonly IPrintCreditService _credits;

    public PrintSessionsController(AppDbContext db, IPrintCreditService credits)
    {
        _db = db;
        _credits = credits;
    }

    [HttpPost]
    public async Task<IActionResult> Reserve([FromBody] CreatePrintSessionRequest request, CancellationToken ct)
    {
        var accountId = GetAccountId();

        if (request.StickerCount <= 0)
            return BadRequest(new { message = "stickerCount must be positive." });

        // Both the item AND its tag must belong to the caller.
        var itemOwned = await _db.Items
            .AsNoTracking()
            .AnyAsync(i => i.Id == request.ItemId && i.AccountId == accountId, ct);

        if (!itemOwned)
            return NotFound(new { message = "Item not found." });

        var tag = await _db.Tags
            .AsNoTracking()
            .Where(t => t.ItemId == request.ItemId && t.AccountId == accountId)
            .Select(t => new { t.Id, t.ItemId })
            .FirstOrDefaultAsync(ct);

        if (tag is null || tag.ItemId is null)
            return NotFound(new { message = "Item or associated tag not found." });

        var session = await _credits.TryReserveAsync(
            accountId,
            tag.Id,
            tag.ItemId.Value,
            request.StickerCount,
            ct);

        if (session is null)
            return StatusCode(402, new { message = "Not enough print credits." });

        var balance = await _credits.GetBalanceAsync(accountId, ct);

        return Ok(new PrintSessionDto
        {
            Id = session.Id,
            ItemId = session.ItemId,
            TagId = session.TagId,
            StickerCount = session.StickerCount,
            State = session.State.ToString(),
            WatermarkToken = session.WatermarkToken,
            BalanceAfter = balance,
            ReservedAt = session.ReservedAt,
        });
    }

    [HttpPost("{sessionId:guid}/confirm")]
    public async Task<IActionResult> Confirm(Guid sessionId, CancellationToken ct)
    {
        var accountId = GetAccountId();
        var ok = await _credits.ConfirmAsync(sessionId, accountId, ct);
        if (!ok) return NotFound(new { message = "Reserved print session not found." });

        var balance = await _credits.GetBalanceAsync(accountId, ct);
        return Ok(new { balance });
    }

    [HttpPost("{sessionId:guid}/refund")]
    public async Task<IActionResult> Refund(Guid sessionId, CancellationToken ct)
    {
        var accountId = GetAccountId();
        var ok = await _credits.RefundAsync(sessionId, accountId, ct);
        if (!ok) return NotFound(new { message = "Reserved print session not found." });

        var balance = await _credits.GetBalanceAsync(accountId, ct);
        return Ok(new { balance });
    }
}
