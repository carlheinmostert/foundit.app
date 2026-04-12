using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FoundIt.Api.Data;
using FoundIt.Api.Services;
using FoundIt.Shared.Models.DTOs.Admin;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Controllers.Admin;

[ApiController]
[Authorize]
[Route("v1/admin/pre-print-batches")]
public sealed class AdminPrePrintBatchesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IPrePrintBatchService _service;
    private readonly IConfiguration _config;
    private readonly IBackgroundJobClient _backgroundJobs;
    private readonly IWebHostEnvironment _env;

    public AdminPrePrintBatchesController(
        AppDbContext db,
        IPrePrintBatchService service,
        IConfiguration config,
        IBackgroundJobClient backgroundJobs,
        IWebHostEnvironment env)
    {
        _db = db;
        _service = service;
        _config = config;
        _backgroundJobs = backgroundJobs;
        _env = env;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var items = await _db.PrePrintBatches
            .Include(b => b.TagVariant)
            .OrderByDescending(b => b.CreatedAt)
            .AsNoTracking()
            .Select(b => ToDto(b))
            .ToListAsync();
        return Ok(items);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var b = await _db.PrePrintBatches
            .Include(b => b.TagVariant)
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == id);
        if (b is null) return NotFound();
        return Ok(ToDto(b));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] SavePrePrintBatchRequest req)
    {
        var accountId = GetAccountId();
        if (accountId is null) return Unauthorized();

        var batch = await _service.CreateBatchAsync(
            req.Name,
            req.Quantity,
            req.Notes,
            req.RetailSku,
            req.TagVariantId,
            accountId.Value);

        var fresh = await _db.PrePrintBatches
            .Include(b => b.TagVariant)
            .AsNoTracking()
            .FirstAsync(b => b.Id == batch.Id);
        return CreatedAtAction(nameof(Get), new { id = batch.Id }, ToDto(fresh));
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] SavePrePrintBatchRequest req)
    {
        var batch = await _db.PrePrintBatches.FindAsync(id);
        if (batch is null) return NotFound();
        if (batch.Status != PrePrintBatchStatus.Draft)
            return Conflict(new { message = "Only draft batches can be edited. Mint or archive this batch first." });

        batch.Name = req.Name;
        batch.Notes = req.Notes;
        batch.Quantity = req.Quantity;
        batch.RetailSku = req.RetailSku;
        batch.TagVariantId = req.TagVariantId;
        batch.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var fresh = await _db.PrePrintBatches
            .Include(b => b.TagVariant)
            .AsNoTracking()
            .FirstAsync(b => b.Id == id);
        return Ok(ToDto(fresh));
    }

    [HttpPost("{id:guid}/mint")]
    public async Task<IActionResult> Mint(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var minted = await _service.MintAsync(id, cancellationToken);
            var fresh = await _db.PrePrintBatches
                .Include(b => b.TagVariant)
                .AsNoTracking()
                .FirstAsync(b => b.Id == id, cancellationToken);
            return Ok(new { mintedCount = minted, batch = ToDto(fresh) });
        }
        catch (InvalidOperationException ex) when (ex.Message.StartsWith("CONFLICT:"))
        {
            return Conflict(new { message = ex.Message.Replace("CONFLICT:", string.Empty) });
        }
    }

    [HttpGet("{id:guid}/manifest.csv")]
    public async Task<IActionResult> Manifest(Guid id, CancellationToken cancellationToken)
    {
        var finderBaseUrl = _config["FinderBaseUrl"] ?? "https://foundthat.app";
        var rows = await _service.ExportManifestAsync(id, finderBaseUrl, cancellationToken);

        var sb = new StringBuilder();
        sb.AppendLine("index,opaqueId,qrUrl,shortCode,batchName");
        foreach (var r in rows)
        {
            sb.Append(r.Index).Append(',')
              .Append(EscapeCsv(r.OpaqueId)).Append(',')
              .Append(EscapeCsv(r.QrUrl)).Append(',')
              .Append(EscapeCsv(r.ShortCode)).Append(',')
              .Append(EscapeCsv(r.BatchName)).AppendLine();
        }

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        var fileName = $"pre-print-manifest-{id}.csv";
        return File(bytes, "text/csv", fileName);
    }

    [HttpGet("{id:guid}/tags")]
    public async Task<IActionResult> Tags(Guid id, CancellationToken cancellationToken)
    {
        var tags = await _db.Tags
            .Where(t => t.PrePrintBatchId == id)
            .OrderBy(t => t.CreatedAt)
            .Select(t => new
            {
                t.Id,
                t.OpaqueId,
                Status = t.Status.ToString(),
                t.AccountId,
                t.ItemId,
                t.ClaimedAt,
                t.CreatedAt
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        return Ok(tags);
    }

    [HttpPost("{id:guid}/print-media")]
    public async Task<IActionResult> TriggerPrintMedia(Guid id)
    {
        var batch = await _db.PrePrintBatches.FindAsync(id);
        if (batch is null) return NotFound();
        if (batch.Status == PrePrintBatchStatus.Draft)
            return Conflict(new { message = "Mint the batch before generating print media." });

        var finderBaseUrl = _config["FinderBaseUrl"] ?? "https://foundthat.app";
        // Brand assets live in Resources/ (not wwwroot) to avoid static-asset
        // conflicts with the Finder project which also has a wwwroot/brand/.
        var webRootPath = Path.Combine(_env.ContentRootPath, "Resources");

        _backgroundJobs.Enqueue<IPrePrintBatchService>(
            svc => svc.GeneratePrintMediaAsync(id, finderBaseUrl, webRootPath, CancellationToken.None));

        batch.PrintMediaStatus = "Generating";
        batch.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return Accepted(new { status = "Generating" });
    }

    [HttpGet("{id:guid}/print-media")]
    public async Task<IActionResult> DownloadPrintMedia(Guid id)
    {
        var batch = await _db.PrePrintBatches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id);
        if (batch is null) return NotFound();
        if (batch.PrintMediaUrl is null || batch.PrintMediaStatus != "Ready")
            return NotFound(new { message = "Print media not ready yet." });

        var filePath = Path.Combine(Directory.GetCurrentDirectory(), "uploads", batch.PrintMediaUrl);
        if (!System.IO.File.Exists(filePath))
            return NotFound(new { message = "Print media file not found on disk." });

        var fileName = $"{batch.Name.Replace(" ", "-")}-print-media.zip";
        var stream = System.IO.File.OpenRead(filePath);
        return File(stream, "application/zip", fileName);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var batch = await _db.PrePrintBatches.FindAsync(id);
        if (batch is null) return NotFound();
        if (batch.Status != PrePrintBatchStatus.Draft)
            return Conflict(new { message = "Only draft batches can be deleted." });

        _db.PrePrintBatches.Remove(batch);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static PrePrintBatchDto ToDto(PrePrintBatch b) => new()
    {
        Id = b.Id,
        Name = b.Name,
        Notes = b.Notes,
        Quantity = b.Quantity,
        RetailSku = b.RetailSku,
        TagVariantId = b.TagVariantId,
        TagVariantName = b.TagVariant?.Name,
        Status = b.Status.ToString(),
        MintedAt = b.MintedAt,
        ManifestExportedAt = b.ManifestExportedAt,
        ClaimedCount = b.ClaimedCount,
        CreatedAt = b.CreatedAt,
        UpdatedAt = b.UpdatedAt,
        PrintMediaStatus = b.PrintMediaStatus,
        PrintMediaUrl = b.PrintMediaUrl is not null ? $"/v1/admin/pre-print-batches/{b.Id}/print-media" : null,
    };

    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        return value;
    }

    private Guid? GetAccountId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return raw is not null && Guid.TryParse(raw, out var id) ? id : null;
    }
}
