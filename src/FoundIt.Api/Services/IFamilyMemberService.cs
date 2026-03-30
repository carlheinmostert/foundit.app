using FoundIt.Shared.Models.DTOs.FamilyMembers;

namespace FoundIt.Api.Services;

public interface IFamilyMemberService
{
    Task<List<FamilyMemberDto>> GetAllAsync(Guid accountId);
    Task<FamilyMemberDto?> GetByIdAsync(Guid accountId, Guid memberId);
    Task<FamilyMemberDto> CreateAsync(Guid accountId, CreateFamilyMemberRequest request);
    Task<FamilyMemberDto?> UpdateAsync(Guid accountId, Guid memberId, UpdateFamilyMemberRequest request);
    Task<bool> DeleteAsync(Guid accountId, Guid memberId);
    Task<bool> ReassignItemsAsync(Guid accountId, Guid fromMemberId, Guid toMemberId);
}
