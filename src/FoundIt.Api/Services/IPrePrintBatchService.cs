using FoundIt.Shared.Models.Entities;

namespace FoundIt.Api.Services;

public interface IPrePrintBatchService
{
    Task<PrePrintBatch> CreateBatchAsync(
        string name,
        int quantity,
        string? notes,
        string? retailSku,
        Guid? tagVariantId,
        Guid createdByAccountId,
        CancellationToken cancellationToken = default);

    Task<int> MintAsync(Guid batchId, CancellationToken cancellationToken = default);

    Task<List<PrePrintBatch>> ListAsync(CancellationToken cancellationToken = default);

    Task<PrePrintBatch?> GetAsync(Guid batchId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PrePrintManifestRow>> ExportManifestAsync(
        Guid batchId,
        string finderBaseUrl,
        CancellationToken cancellationToken = default);

    Task GeneratePrintMediaAsync(
        Guid batchId,
        string finderBaseUrl,
        string webRootPath,
        CancellationToken cancellationToken = default);
}

public sealed record PrePrintManifestRow(int Index, string OpaqueId, string QrUrl, string ShortCode, string BatchName);
