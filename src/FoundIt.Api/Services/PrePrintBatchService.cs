using System.IO.Compression;
using System.Text.Json;
using ClosedXML.Excel;
using FoundIt.Api.Data;
using FoundIt.Shared.Models;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Services;

public sealed class PrePrintBatchService : IPrePrintBatchService
{
    private readonly AppDbContext _db;
    private readonly ITagService _tagService;
    private readonly IFileStorageService _fileStorage;
    private readonly ILogger<PrePrintBatchService> _logger;

    public PrePrintBatchService(AppDbContext db, ITagService tagService, IFileStorageService fileStorage, ILogger<PrePrintBatchService> logger)
    {
        _db = db;
        _tagService = tagService;
        _fileStorage = fileStorage;
        _logger = logger;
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
                QrUrl: $"{finderBaseUrl.TrimEnd('/')}/t/{t.OpaqueId}",
                ShortCode: t.OpaqueId[..6].ToUpperInvariant(),
                BatchName: batch.Name))
            .ToList();

        batch.ManifestExportedAt = DateTime.UtcNow;
        batch.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        return rows;
    }

    public async Task GeneratePrintMediaAsync(
        Guid batchId,
        string finderBaseUrl,
        string webRootPath,
        CancellationToken cancellationToken = default)
    {
        var batch = await _db.PrePrintBatches
            .Include(b => b.TagVariant)
            .FirstOrDefaultAsync(b => b.Id == batchId, cancellationToken)
            ?? throw new InvalidOperationException("Batch not found.");

        try
        {
            batch.PrintMediaStatus = "Generating";
            batch.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);

            var tags = await _db.Tags
                .AsNoTracking()
                .Where(t => t.PrePrintBatchId == batchId)
                .OrderBy(t => t.CreatedAt)
                .Select(t => new { t.OpaqueId, Status = t.Status.ToString(), t.ClaimedAt })
                .ToListAsync(cancellationToken);

            var batchRef = batch.Id.ToString()[..8].ToUpperInvariant();
            var finderBase = finderBaseUrl.TrimEnd('/');

            using var zipStream = new MemoryStream();
            using (var zip = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                // 1. Excel inventory with proper Excel Table formatting
                using var wb = new XLWorkbook();
                var ws = wb.Worksheets.Add("Inventory");
                ws.Cell(1, 1).Value = "Index";
                ws.Cell(1, 2).Value = "OpaqueId";
                ws.Cell(1, 3).Value = "QR URL";
                ws.Cell(1, 4).Value = "Short Code";
                ws.Cell(1, 5).Value = "Status";
                ws.Cell(1, 6).Value = "Claimed At";
                ws.Cell(1, 7).Value = "Batch Name";
                ws.Cell(1, 8).Value = "Variant Name";

                for (var i = 0; i < tags.Count; i++)
                {
                    var t = tags[i];
                    ws.Cell(i + 2, 1).Value = i + 1;
                    ws.Cell(i + 2, 2).Value = t.OpaqueId;
                    ws.Cell(i + 2, 3).Value = $"{finderBase}/t/{t.OpaqueId}";
                    ws.Cell(i + 2, 4).Value = t.OpaqueId.Length >= 6 ? t.OpaqueId[..6].ToUpperInvariant() : t.OpaqueId.ToUpperInvariant();
                    ws.Cell(i + 2, 5).Value = t.Status;
                    ws.Cell(i + 2, 6).Value = t.ClaimedAt?.ToString("yyyy-MM-dd HH:mm") ?? "";
                    ws.Cell(i + 2, 7).Value = batch.Name;
                    ws.Cell(i + 2, 8).Value = batch.TagVariant?.Name ?? "";
                }

                // Format as an Excel Table (banded rows, filter headers, auto-width)
                var dataRange = ws.Range(1, 1, tags.Count + 1, 8);
                var table = dataRange.CreateTable("BatchInventory");
                table.Theme = XLTableTheme.TableStyleMedium2;
                ws.Columns().AdjustToContents();

                var xlEntry = zip.CreateEntry($"Re-Store Pre-Print Batch {batchRef}.xlsx");
                using (var xlStream = xlEntry.Open())
                {
                    wb.SaveAs(xlStream);
                }

                // 2. Per-tag SVG + PDF — one pair per minted tag, filename includes OpaqueId
                if (batch.TagVariant is not null && !string.IsNullOrEmpty(batch.TagVariant.ConfigJson))
                {
                    var cfg = JsonSerializer.Deserialize<TagVariantConfig>(batch.TagVariant.ConfigJson)!;
                    var sizeMm = 40f;

                    foreach (var t in tags)
                    {
                        var qrPayload = $"{finderBase}/t/{t.OpaqueId}";
                        // Pre-print tags are unclaimed — suppress the name zone
                        // and blank the sample name so the render shows the QR
                        // design without a placeholder owner name.
                        var overrides = new TagVariantOverrides
                        {
                            QrPayload = qrPayload,
                            ShowName = false,
                            ShowSurname = false,
                            FirstName = "",
                            Surname = "",
                        };

                        try
                        {
                            var svg = TagVariantPdfExporter.RenderToSvg(cfg, webRootPath, sizeMm, overrides);
                            var svgEntry = zip.CreateEntry($"tags/{t.OpaqueId}.svg");
                            using (var svgWriter = new StreamWriter(svgEntry.Open()))
                            {
                                await svgWriter.WriteAsync(svg);
                            }
                        }
                        catch (Exception ex) { _logger.LogWarning(ex, "SVG render failed for tag {OpaqueId}", t.OpaqueId); }

                        try
                        {
                            var pdfBytes = TagVariantPdfExporter.RenderToPdf(cfg, webRootPath, sizeMm, overrides);
                            var pdfEntry = zip.CreateEntry($"tags/{t.OpaqueId}.pdf");
                            using (var pdfStream = pdfEntry.Open())
                            {
                                await pdfStream.WriteAsync(pdfBytes, cancellationToken);
                            }
                        }
                        catch (Exception ex) { _logger.LogWarning(ex, "PDF render failed for tag {OpaqueId}", t.OpaqueId); }
                    }
                }
            }

            zipStream.Position = 0;
            var fileName = $"print-media/{batchId}/Re-Store-Pre-Print-Batch-{batchRef}.zip";
            var storedPath = await _fileStorage.SaveAsync(zipStream, fileName, "application/zip", cancellationToken);

            batch.PrintMediaStatus = "Ready";
            batch.PrintMediaUrl = storedPath;
            batch.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (Exception)
        {
            batch.PrintMediaStatus = "Failed";
            batch.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(CancellationToken.None);
            throw;
        }
    }
}
