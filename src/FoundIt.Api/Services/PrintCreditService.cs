using FoundIt.Api.Data;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Services;

public sealed class PrintCreditService : IPrintCreditService
{
    private readonly AppDbContext _db;

    public PrintCreditService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<int> GetBalanceAsync(Guid accountId, CancellationToken cancellationToken = default)
    {
        return await _db.Users
            .Where(a => a.Id == accountId)
            .Select(a => a.PrintCreditsRemaining)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PrintSession?> TryReserveAsync(
        Guid accountId,
        Guid tagId,
        Guid itemId,
        int stickerCount,
        CancellationToken cancellationToken = default)
    {
        if (stickerCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(stickerCount), "Sticker count must be positive.");

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Atomic decrement predicated on sufficient balance.
            var affected = await _db.Users
                .Where(a => a.Id == accountId && a.PrintCreditsRemaining >= stickerCount)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.PrintCreditsRemaining, a => a.PrintCreditsRemaining - stickerCount)
                    .SetProperty(a => a.UpdatedAt, DateTime.UtcNow), cancellationToken);

            if (affected == 0)
            {
                await transaction.RollbackAsync(cancellationToken);
                return null;
            }

            var now = DateTime.UtcNow;
            var session = new PrintSession
            {
                Id = Guid.NewGuid(),
                AccountId = accountId,
                TagId = tagId,
                ItemId = itemId,
                StickerCount = stickerCount,
                State = PrintSessionState.Reserved,
                WatermarkToken = GenerateWatermarkToken(accountId, itemId, now),
                ReservedAt = now,
            };

            _db.PrintSessions.Add(session);
            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return session;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<bool> ConfirmAsync(Guid sessionId, Guid accountId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var session = await _db.PrintSessions
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.AccountId == accountId, cancellationToken);

        if (session is null || session.State != PrintSessionState.Reserved)
            return false;

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            session.State = PrintSessionState.Consumed;
            session.ConfirmedAt = now;

            await _db.Tags
                .Where(t => t.Id == session.TagId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.PrintCount, t => t.PrintCount + session.StickerCount)
                    .SetProperty(t => t.UpdatedAt, now), cancellationToken);

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<bool> RefundAsync(Guid sessionId, Guid accountId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var session = await _db.PrintSessions
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.AccountId == accountId, cancellationToken);

        if (session is null || session.State != PrintSessionState.Reserved)
            return false;

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            session.State = PrintSessionState.Refunded;
            session.ConfirmedAt = now;

            await _db.Users
                .Where(a => a.Id == accountId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.PrintCreditsRemaining, a => a.PrintCreditsRemaining + session.StickerCount)
                    .SetProperty(a => a.UpdatedAt, now), cancellationToken);

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task GrantAsync(Guid accountId, int credits, CancellationToken cancellationToken = default)
    {
        if (credits <= 0)
            return;

        await _db.Users
            .Where(a => a.Id == accountId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(a => a.PrintCreditsRemaining, a => a.PrintCreditsRemaining + credits)
                .SetProperty(a => a.UpdatedAt, DateTime.UtcNow), cancellationToken);
    }

    // Watermark token generation is intentionally mothballed. The original
    // intent was a tamper-proof per-print mark rendered into the printable
    // sheet so leaked physical copies could be traced back to a PrintSession.
    // The visible render was removed during Phase 4 testing because users
    // found it distracting, and the unkeyed SHA-256 it used was not actually
    // tamper-proof anyway. The PrintSession row itself (account/item/time)
    // is enough audit data for everything we need today. Restoring proper
    // HMAC-keyed watermarking is tracked in a GitHub TODO.
    private static string GenerateWatermarkToken(Guid accountId, Guid itemId, DateTime timestamp)
        => string.Empty;
}
