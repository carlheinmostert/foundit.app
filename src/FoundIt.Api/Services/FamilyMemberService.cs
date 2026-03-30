using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.FamilyMembers;
using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Services;

public sealed class FamilyMemberService : IFamilyMemberService
{
    private readonly AppDbContext _db;

    public FamilyMemberService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<FamilyMemberDto>> GetAllAsync(Guid accountId)
    {
        return await _db.FamilyMembers
            .AsNoTracking()
            .Where(fm => fm.AccountId == accountId)
            .Select(fm => new FamilyMemberDto
            {
                Id = fm.Id,
                Name = fm.Name,
                DisplayName = fm.DisplayName ?? string.Empty,
                ItemCount = fm.Items.Count,
                CreatedAt = fm.CreatedAt,
                UpdatedAt = fm.UpdatedAt,
            })
            .OrderBy(fm => fm.Name)
            .ToListAsync();
    }

    public async Task<FamilyMemberDto?> GetByIdAsync(Guid accountId, Guid memberId)
    {
        return await _db.FamilyMembers
            .AsNoTracking()
            .Where(fm => fm.AccountId == accountId && fm.Id == memberId)
            .Select(fm => new FamilyMemberDto
            {
                Id = fm.Id,
                Name = fm.Name,
                DisplayName = fm.DisplayName ?? string.Empty,
                ItemCount = fm.Items.Count,
                CreatedAt = fm.CreatedAt,
                UpdatedAt = fm.UpdatedAt,
            })
            .FirstOrDefaultAsync();
    }

    public async Task<FamilyMemberDto> CreateAsync(Guid accountId, CreateFamilyMemberRequest request)
    {
        var now = DateTime.UtcNow;

        var member = new FamilyMember
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Name = request.Name,
            DisplayName = request.DisplayName,
            CreatedAt = now,
            UpdatedAt = now,
        };

        _db.FamilyMembers.Add(member);
        await _db.SaveChangesAsync();

        return new FamilyMemberDto
        {
            Id = member.Id,
            Name = member.Name,
            DisplayName = member.DisplayName ?? string.Empty,
            ItemCount = 0,
            CreatedAt = member.CreatedAt,
            UpdatedAt = member.UpdatedAt,
        };
    }

    public async Task<FamilyMemberDto?> UpdateAsync(Guid accountId, Guid memberId, UpdateFamilyMemberRequest request)
    {
        var member = await _db.FamilyMembers
            .FirstOrDefaultAsync(fm => fm.AccountId == accountId && fm.Id == memberId);

        if (member is null)
        {
            return null;
        }

        if (request.Name is not null)
        {
            member.Name = request.Name;
        }

        if (request.DisplayName is not null)
        {
            member.DisplayName = request.DisplayName;
        }

        member.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        var itemCount = await _db.Items.CountAsync(i => i.FamilyMemberId == memberId);

        return new FamilyMemberDto
        {
            Id = member.Id,
            Name = member.Name,
            DisplayName = member.DisplayName ?? string.Empty,
            ItemCount = itemCount,
            CreatedAt = member.CreatedAt,
            UpdatedAt = member.UpdatedAt,
        };
    }

    public async Task<bool> DeleteAsync(Guid accountId, Guid memberId)
    {
        var member = await _db.FamilyMembers
            .FirstOrDefaultAsync(fm => fm.AccountId == accountId && fm.Id == memberId);

        if (member is null)
        {
            return false;
        }

        _db.FamilyMembers.Remove(member);
        await _db.SaveChangesAsync();

        return true;
    }

    public async Task<bool> ReassignItemsAsync(Guid accountId, Guid fromMemberId, Guid toMemberId)
    {
        var fromExists = await _db.FamilyMembers
            .AnyAsync(fm => fm.AccountId == accountId && fm.Id == fromMemberId);

        if (!fromExists)
        {
            return false;
        }

        var toExists = await _db.FamilyMembers
            .AnyAsync(fm => fm.AccountId == accountId && fm.Id == toMemberId);

        if (!toExists)
        {
            return false;
        }

        await _db.Items
            .Where(i => i.AccountId == accountId && i.FamilyMemberId == fromMemberId)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.FamilyMemberId, toMemberId)
                                      .SetProperty(i => i.UpdatedAt, DateTime.UtcNow));

        return true;
    }
}
