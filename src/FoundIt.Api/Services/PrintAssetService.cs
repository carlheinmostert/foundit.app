using FoundIt.Api.Data;
using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.IO.Compression;

namespace FoundIt.Api.Services;

/// <summary>
/// Generates print-ready PDF assets for QR tags using PrintTemplate dimensions.
/// </summary>
public sealed class PrintAssetService
{
    private readonly AppDbContext _db;
    private readonly BrandedQrService _brandedQr = new();
    private readonly string _finderBaseUrl;

    public PrintAssetService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _finderBaseUrl = config["FinderBaseUrl"] ?? "https://foundthat.app";
    }

    public async Task<byte[]?> GeneratePdfAsync(Guid accountId, Guid tagId, Guid templateId)
    {
        var (tag, template) = await LoadTagAndTemplateAsync(accountId, tagId, templateId);
        if (tag is null || template is null) return null;

        var qrImage = GenerateBrandedQr(tag);
        return BuildPdf(qrImage, template);
    }

    public async Task<byte[]?> GenerateAllPdfsZipAsync(Guid accountId, Guid tagId)
    {
        var tag = await _db.Tags
            .Include(t => t.Item).ThenInclude(i => i!.FamilyMember)
            .FirstOrDefaultAsync(t => t.Id == tagId && t.AccountId == accountId);

        if (tag is null) return null;

        var templates = await _db.PrintTemplates
            .Where(t => t.IsActive)
            .OrderBy(t => t.SortOrder)
            .ToListAsync();

        if (templates.Count == 0) return null;

        var qrImage = GenerateBrandedQr(tag);

        using var zipStream = new MemoryStream();
        using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var template in templates)
            {
                var pdf = BuildPdf(qrImage, template);
                var entry = archive.CreateEntry($"FoundIt-{template.Name.Replace(" ", "-")}-{template.WidthMm}x{template.HeightMm}mm.pdf");
                await using var entryStream = entry.Open();
                await entryStream.WriteAsync(pdf);
            }
        }

        zipStream.Position = 0;
        return zipStream.ToArray();
    }

    private byte[] GenerateBrandedQr(Tag tag)
    {
        var url = $"{_finderBaseUrl}/item/{tag.OpaqueId}";
        var showName = tag.Item?.ShowNameOnTag == true;
        var familyName = showName ? (tag.Item?.FamilyMember?.DisplayName ?? tag.Item?.FamilyMember?.Name) : null;
        return _brandedQr.Generate(url, familyName, showName);
    }

    private static byte[] BuildPdf(byte[] qrImagePng, PrintTemplate template)
    {
        // Convert mm to points (1mm = 2.835pt)
        var widthPt = template.WidthMm * 2.835f;
        var heightPt = template.HeightMm * 2.835f;
        var bleedPt = template.BleedMm * 2.835f;

        var totalWidth = widthPt + bleedPt * 2;
        var totalHeight = heightPt + bleedPt * 2;

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(totalWidth, totalHeight, Unit.Point);
                page.Margin(0);

                page.Content().Padding(bleedPt, Unit.Point).Column(col =>
                {
                    col.Item().AlignCenter().AlignMiddle().Image(qrImagePng).FitArea();
                });
            });
        });

        using var ms = new MemoryStream();
        document.GeneratePdf(ms);
        return ms.ToArray();
    }

    private async Task<(Tag? tag, PrintTemplate? template)> LoadTagAndTemplateAsync(
        Guid accountId, Guid tagId, Guid templateId)
    {
        var tag = await _db.Tags
            .Include(t => t.Item).ThenInclude(i => i!.FamilyMember)
            .FirstOrDefaultAsync(t => t.Id == tagId && t.AccountId == accountId);

        var template = await _db.PrintTemplates
            .FirstOrDefaultAsync(t => t.Id == templateId && t.IsActive);

        return (tag, template);
    }
}
