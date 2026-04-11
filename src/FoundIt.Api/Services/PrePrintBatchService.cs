using FoundIt.Api.Data;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Services;

public sealed class PrePrintBatchService : IPrePrintBatchService
{
    private readonly AppDbContext _db;
    private readonly ITagService _tagService;

    public PrePrintBatchService(AppDbContext db, ITagService tagService)
    {
        _db = db;
        _tagService = tagService;
    }

    public async Task<PrePrintBatch> CreateBatchAsync(
        string name,
        int quantity,
        string? notes,
        string? retailSku,
        Guid? tagVariantId,
        Guid createdByAccountId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Batch name is required.", nameof(name));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");

        var now = DateTime.UtcNow;
        var batch = new PrePrintBatch
        {
            Id = Guid.NewGuid(),
            Name = name.Trim(),
            Notes = notes,
            RetailSku = retailSku,
            Quantity = quantity,
            TagVariantId = tagVariantId,
            CreatedByAccountId = createdByAccountId,
            Status = PrePrintBatchStatus.Draft,
            // Print recipe defaults — admin will tune via the editor wizard.
            Shape = "Square",
            Orientation = "Portrait",
            PaperWidthMm = 210m,
            PaperHeightMm = 297m,
            Cols = 4,
            Rows = 6,
            CellWidthMm = 40m,
            CellHeightMm = 40m,
            TopMarginMm = 8m,
            LeftMarginMm = 8m,
            HorizontalGapMm = 0m,
            VerticalGapMm = 0m,
            CreatedAt = now,
            UpdatedAt = now,
        };

        _db.PrePrintBatches.Add(batch);
        await _db.SaveChangesAsync(cancellationToken);
        return batch;
    }

    public async Task<int> MintAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        var batch = await _db.PrePrintBatches.FirstOrDefaultAsync(b => b.Id == batchId, cancellationToken)
            ?? throw new InvalidOperationException("Pre-print batch not found.");

        return await _tagService.MintPrePrintBatchAsync(batch.Id, batch.Quantity, cancellationToken);
    }

    public async Task<List<PrePrintBatch>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await _db.PrePrintBatches
            .AsNoTracking()
            .Include(b => b.TagVariant)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<PrePrintBatch?> GetAsync(Guid batchId, CancellationToken cancellationToken = default)
    {
        return await _db.PrePrintBatches
            .AsNoTracking()
            .Include(b => b.TagVariant)
            .FirstOrDefaultAsync(b => b.Id == batchId, cancellationToken);
    }

    public async Task<IReadOnlyList<PrePrintManifestRow>> ExportManifestAsync(
        Guid batchId,
        string finderBaseUrl,
        CancellationToken cancellationToken = default)
    {
        var batch = await _db.PrePrintBatches
            .FirstOrDefaultAsync(b => b.Id == batchId, cancellationToken)
            ?? throw new InvalidOperationException("Pre-print batch not found.");

        var tags = await _db.Tags
            .AsNoTracking()
            .Where(t => t.PrePrintBatchId == batchId)
            .OrderBy(t => t.CreatedAt)
            .Select(t => new { t.OpaqueId })
            .ToListAsync(cancellationToken);

        var rows = tags
            .Select((t, i) => new PrePrintManifestRow(
                Index: i + 1,
                OpaqueId: t.OpaqueId,
                QrUrl: $"{finderBaseUrl.TrimEnd('/')}/item/{t.OpaqueId}",
                ShortCode: t.OpaqueId[..6].ToUpperInvariant(),
                BatchName: batch.Name))
            .ToList();

        batch.ManifestExportedAt = DateTime.UtcNow;
        batch.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        return rows;
    }
}
