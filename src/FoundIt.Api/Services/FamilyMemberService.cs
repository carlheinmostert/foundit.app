using FoundIt.Shared.Models.DTOs.FamilyMembers;
using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Services;

public sealed class FamilyMemberService(Data.AppDbContext db) : IFamilyMemberService
{
    private readonly Data.AppDbContext _db = db;

    public async Task<List<FamilyMemberDto>> GetAllAsync(Guid accountId)
    {
        return await _db.FamilyMembers
            .AsNoTracking()
            .Where(fm => fm.AccountId == accountId)
            .Select(fm => new FamilyMemberDto
            {
                Id = fm.Id,
                Name = fm.Name,
                Surname = fm.Surname,
                DisplayName = fm.Surname != null ? fm.Name + " " + fm.Surname : fm.Name,
                Relationship = fm.Relationship,
                IconKey = fm.IconKey,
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
                Surname = fm.Surname,
                DisplayName = fm.Surname != null ? fm.Name + " " + fm.Surname : fm.Name,
                Relationship = fm.Relationship,
                IconKey = fm.IconKey,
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
            Surname = request.Surname,
            DisplayName = request.Surname is not null ? $"{request.Name} {request.Surname}" : request.Name,
            Relationship = request.Relationship,
            IconKey = request.IconKey,
            CreatedAt = now,
            UpdatedAt = now,
        };

        _db.FamilyMembers.Add(member);
        await _db.SaveChangesAsync();

        return MapToDto(member, 0);
    }

    public async Task<FamilyMemberDto?> UpdateAsync(Guid accountId, Guid memberId, UpdateFamilyMemberRequest request)
    {
        var member = await _db.FamilyMembers
            .FirstOrDefaultAsync(fm => fm.AccountId == accountId && fm.Id == memberId);

        if (member is null) return null;

        if (request.Name is not null)
            member.Name = request.Name;

        if (request.Surname is not null)
            member.Surname = request.Surname;

        if (request.Relationship is not null)
            member.Relationship = request.Relationship;

        if (request.IconKey is not null)
            member.IconKey = request.IconKey;

        // Auto-update DisplayName
        member.DisplayName = member.Surname is not null ? $"{member.Name} {member.Surname}" : member.Name;
        member.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        var itemCount = await _db.Items.CountAsync(i => i.FamilyMemberId == memberId);
        return MapToDto(member, itemCount);
    }

    public async Task<bool> DeleteAsync(Guid accountId, Guid memberId)
    {
        var member = await _db.FamilyMembers
            .FirstOrDefaultAsync(fm => fm.AccountId == accountId && fm.Id == memberId);

        if (member is null) return false;

        _db.FamilyMembers.Remove(member);
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ReassignItemsAsync(Guid accountId, Guid fromMemberId, Guid toMemberId)
    {
        var items = await _db.Items
            .Where(i => i.AccountId == accountId && i.FamilyMemberId == fromMemberId)
            .ToListAsync();

        foreach (var item in items)
            item.FamilyMemberId = toMemberId;

        await _db.SaveChangesAsync();
        return true;
    }

    private static FamilyMemberDto MapToDto(FamilyMember fm, int itemCount) => new()
    {
        Id = fm.Id,
        Name = fm.Name,
        Surname = fm.Surname,
        DisplayName = fm.Surname is not null ? $"{fm.Name} {fm.Surname}" : fm.Name,
        Relationship = fm.Relationship,
        IconKey = fm.IconKey,
        ItemCount = itemCount,
        CreatedAt = fm.CreatedAt,
        UpdatedAt = fm.UpdatedAt,
    };
}
