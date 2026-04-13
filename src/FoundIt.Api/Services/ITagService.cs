using FoundIt.Shared.Models.DTOs.Tags;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;

namespace FoundIt.Api.Services;

public interface ITagService
{
    Task<TagDto> CreateAsync(Guid accountId, CreateTagRequest request);
    Task<TagDto?> GetByIdAsync(Guid accountId, Guid tagId);
    Task<List<TagDto>> GetByAccountAsync(Guid accountId);
    Task<QrCodeResult?> GetQrCodeAsync(Guid accountId, Guid tagId);
    Task<TagDto> CreateTrialTagAsync(Guid accountId, Guid itemId);
    Task<TagDto?> UpgradeTagAsync(Guid accountId, Guid tagId);
    Task<TagDto?> InitiateTransferAsync(Guid accountId, Guid tagId, InitiateTransferRequest request);
    Task<bool> DeactivateAccountTagsAsync(Guid accountId);

    // Pre-print batch support
    Task<int> MintPrePrintBatchAsync(Guid batchId, int quantity, CancellationToken cancellationToken = default);
    Task<Tag?> ClaimPrePrintTagAsync(string opaqueId, Guid accountId, Guid itemId, CancellationToken cancellationToken = default);
}
