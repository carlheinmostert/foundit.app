using System.Security.Cryptography;
using System.Text;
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

    public async Task<int> ExpireStaleReservationsAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-5);

        var staleSessions = await _db.PrintSessions
            .Where(s => s.State == PrintSessionState.Reserved && s.ReservedAt < cutoff)
            .ToListAsync(cancellationToken);

        if (staleSessions.Count == 0)
            return 0;

        foreach (var session in staleSessions)
        {
            session.State = PrintSessionState.Expired;
            session.ConfirmedAt = DateTime.UtcNow;

            await _db.Users
                .Where(a => a.Id == session.AccountId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.PrintCreditsRemaining, a => a.PrintCreditsRemaining + session.StickerCount)
                    .SetProperty(a => a.UpdatedAt, DateTime.UtcNow), cancellationToken);
        }

        await _db.SaveChangesAsync(cancellationToken);
        return staleSessions.Count;
    }

    private static string GenerateWatermarkToken(Guid accountId, Guid itemId, DateTime timestamp)
    {
        var input = $"{accountId}:{itemId}:{timestamp:O}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash)[..12];
    }
}
