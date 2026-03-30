using FoundIt.Shared.Models.DTOs.Items;

namespace FoundIt.Api.Services;

public interface IPhotoService
{
    Task<ItemPhotoDto> UploadAsync(Guid accountId, Guid itemId, Stream fileStream, string fileName, string contentType, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid accountId, Guid itemId, Guid photoId, CancellationToken ct = default);
    Task<bool> ReorderAsync(Guid accountId, Guid itemId, List<Guid> photoIds, CancellationToken ct = default);
}
