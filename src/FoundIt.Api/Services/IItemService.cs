using FoundIt.Shared.Models.DTOs.Items;

namespace FoundIt.Api.Services;

public interface IItemService
{
    Task<List<ItemDto>> GetAllAsync(Guid accountId, ItemListRequest filter);
    Task<ItemDto?> GetByIdAsync(Guid accountId, Guid itemId);
    Task<ItemDto> CreateAsync(Guid accountId, CreateItemRequest request, bool skipAutoTag = false);
    Task<List<ItemDto>> BulkCreateAsync(Guid accountId, BulkCreateItemRequest request);
    Task<ItemDto?> UpdateAsync(Guid accountId, Guid itemId, UpdateItemRequest request);
    Task<bool> DeleteAsync(Guid accountId, Guid itemId);
    Task<bool> PinAsync(Guid accountId, Guid itemId);
    Task<bool> UnpinAsync(Guid accountId, Guid itemId);
    Task<ItemDto?> MarkAsLostAsync(Guid accountId, Guid itemId, string? lostMessage, decimal? rewardAmount, string? rewardCurrency);
    Task<ItemDto?> MarkAsFoundAsync(Guid accountId, Guid itemId);
    Task<ItemDto?> UpdateRewardAsync(Guid accountId, Guid itemId, decimal amount, string currency);
    Task<ItemDto?> ReassignAsync(Guid accountId, Guid itemId, Guid? familyMemberId);
}
