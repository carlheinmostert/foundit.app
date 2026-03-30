using FoundIt.Shared.Models.DTOs.ScanEvents;

namespace FoundIt.Api.Services;

public interface IScanEventService
{
    Task<List<ScanEventDto>> GetByItemAsync(Guid accountId, Guid itemId);
    Task<List<ScanEventDto>> GetByTagAsync(Guid accountId, Guid tagId);
    Task MarkAsReadAsync(Guid accountId, Guid itemId);
    Task<int> GetUnreadCountByItemAsync(Guid accountId, Guid itemId);
}
