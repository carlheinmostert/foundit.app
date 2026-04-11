using System.Security.Cryptography;
using FoundIt.Api.Data;
using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Services;

public sealed class RefreshTokenService(AppDbContext db) : IRefreshTokenService
{
    public async Task<string> CreateAsync(Guid accountId, int expirationDays)
    {
        var tokenBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(tokenBytes);
        var tokenString = Convert.ToBase64String(tokenBytes);

        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Token = tokenString,
            ExpiresAt = DateTime.UtcNow.AddDays(expirationDays),
            CreatedAt = DateTime.UtcNow,
        };

        db.RefreshTokens.Add(refreshToken);
        await db.SaveChangesAsync();

        return tokenString;
    }

    public async Task<RefreshToken?> GetByTokenAsync(string token)
    {
        return await db.RefreshTokens
            .Include(rt => rt.Account)
            .FirstOrDefaultAsync(rt => rt.Token == token);
    }

    public async Task RevokeAsync(string token, string? replacedByToken = null)
    {
        var refreshToken = await db.RefreshTokens.FirstOrDefaultAsync(rt => rt.Token == token);
        if (refreshToken is null) return;

        refreshToken.RevokedAt = DateTime.UtcNow;
        refreshToken.ReplacedByToken = replacedByToken;
        await db.SaveChangesAsync();
    }

    public async Task RevokeAllForAccountAsync(Guid accountId)
    {
        var activeTokens = await db.RefreshTokens
            .Where(rt => rt.AccountId == accountId && rt.RevokedAt == null)
            .ToListAsync();

        foreach (var token in activeTokens)
        {
            token.RevokedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
    }
}
