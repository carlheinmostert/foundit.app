using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Tags;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;
using QRCoder;

namespace FoundIt.Api.Services;

public sealed class TagService : ITagService
{
    private readonly AppDbContext _db;
    private readonly IFileStorageService _fileStorage;
    private readonly string _finderBaseUrl;

    public TagService(AppDbContext db, IFileStorageService fileStorage, IConfiguration config)
    {
        _db = db;
        _fileStorage = fileStorage;
        _finderBaseUrl = config["FinderBaseUrl"] ?? "https://foundthat.app";
    }

    public async Task<TagDto> CreateAsync(Guid accountId, CreateTagRequest request)
    {
        var item = await _db.Items
            .FirstOrDefaultAsync(i => i.Id == request.ItemId && i.AccountId == accountId);

        if (item is null)
            throw new InvalidOperationException("Item not found or does not belong to this account.");

        if (item.Status != ItemStatus.Draft)
            throw new InvalidOperationException("Item must be in Draft status to create a tag.");

        var existingTag = await _db.Tags.AnyAsync(t => t.ItemId == request.ItemId);
        if (existingTag)
            throw new InvalidOperationException("CONFLICT:Item already has a tag assigned.");

        var account = await _db.Users.FindAsync(accountId)
            ?? throw new InvalidOperationException("Account not found.");

        if (account.FreeCreditsRemaining <= 0)
            throw new InvalidOperationException("NOCREDITS:No free credits remaining. Paid credits coming soon.");

        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            var opaqueId = await NanoidDotNet.Nanoid.GenerateAsync(size: 21);
            var now = DateTime.UtcNow;

            var tag = new Tag
            {
                Id = Guid.NewGuid(),
                AccountId = accountId,
                ItemId = item.Id,
                OpaqueId = opaqueId,
                Status = TagStatus.Active,
                ActivatedAt = now,
                CreatedAt = now,
                UpdatedAt = now,
            };

            _db.Tags.Add(tag);

            item.Status = ItemStatus.Active;
            item.UpdatedAt = now;

            account.FreeCreditsRemaining--;
            account.UpdatedAt = now;

            await _db.SaveChangesAsync();

            var qrCodeUrl = await GenerateAndSaveQrCodeAsync(opaqueId, tag.Id);
            tag.QrCodeUrl = qrCodeUrl;

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return new TagDto
            {
                Id = tag.Id,
                OpaqueId = tag.OpaqueId,
                ItemId = item.Id,
                ItemName = item.Name,
                AccountId = tag.AccountId,
                Status = tag.Status.ToString(),
                QrCodeUrl = _fileStorage.GetUrl(tag.QrCodeUrl),
                IsTrialTag = tag.IsTrialTag,
                ExpiresAt = tag.ExpiresAt,
                TransferredAt = tag.TransferredAt,
                CreatedAt = tag.CreatedAt,
            };
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<TagDto?> GetByIdAsync(Guid accountId, Guid tagId)
    {
        return await _db.Tags
            .AsNoTracking()
            .Where(t => t.Id == tagId && t.AccountId == accountId)
            .Select(t => new TagDto
            {
                Id = t.Id,
                OpaqueId = t.OpaqueId,
                ItemId = t.ItemId!.Value,
                ItemName = t.Item != null ? t.Item.Name : string.Empty,
                AccountId = t.AccountId,
                Status = t.Status.ToString(),
                QrCodeUrl = t.QrCodeUrl != null ? _fileStorage.GetUrl(t.QrCodeUrl) : null,
                IsTrialTag = t.IsTrialTag,
                ExpiresAt = t.ExpiresAt,
                TransferredAt = t.TransferredAt,
                CreatedAt = t.CreatedAt,
            })
            .FirstOrDefaultAsync();
    }

    public async Task<List<TagDto>> GetByAccountAsync(Guid accountId)
    {
        return await _db.Tags
            .AsNoTracking()
            .Where(t => t.AccountId == accountId)
            .Select(t => new TagDto
            {
                Id = t.Id,
                OpaqueId = t.OpaqueId,
                ItemId = t.ItemId!.Value,
                ItemName = t.Item != null ? t.Item.Name : string.Empty,
                AccountId = t.AccountId,
                Status = t.Status.ToString(),
                QrCodeUrl = t.QrCodeUrl != null ? _fileStorage.GetUrl(t.QrCodeUrl) : null,
                IsTrialTag = t.IsTrialTag,
                ExpiresAt = t.ExpiresAt,
                TransferredAt = t.TransferredAt,
                CreatedAt = t.CreatedAt,
            })
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }

    public async Task<QrCodeResult?> GetQrCodeAsync(Guid accountId, Guid tagId)
    {
        var tag = await _db.Tags
            .Include(t => t.Item).ThenInclude(i => i!.FamilyMember)
            .FirstOrDefaultAsync(t => t.Id == tagId && t.AccountId == accountId);

        if (tag is null)
            return null;

        var url = $"{_finderBaseUrl}/item/{tag.OpaqueId}";
        var showName = tag.Item?.ShowNameOnTag == true;
        var familyName = showName ? (tag.Item?.FamilyMember?.DisplayName ?? tag.Item?.FamilyMember?.Name) : null;

        var brandedQr = new BrandedQrService();
        var qrCodeBytes = brandedQr.Generate(url, familyName, showName);

        return new QrCodeResult
        {
            ImageData = qrCodeBytes,
            ContentType = "image/png",
            FileName = $"foundit-tag-{tag.OpaqueId}.png",
        };
    }

    public async Task<TagDto?> InitiateTransferAsync(Guid accountId, Guid tagId, InitiateTransferRequest request)
    {
        var tag = await _db.Tags
            .Include(t => t.Item)
            .FirstOrDefaultAsync(t => t.Id == tagId && t.AccountId == accountId);

        if (tag is null)
            return null;

        var targetAccount = await _db.Users
            .FirstOrDefaultAsync(a => a.NormalizedEmail == request.Email.ToUpperInvariant());

        if (targetAccount is null)
            throw new InvalidOperationException("No account found with the specified email address.");

        if (targetAccount.Id == accountId)
            throw new InvalidOperationException("Cannot transfer a tag to yourself.");

        var now = DateTime.UtcNow;
        tag.AccountId = targetAccount.Id;
        tag.TransferredAt = now;
        tag.UpdatedAt = now;

        await _db.SaveChangesAsync();

        return new TagDto
        {
            Id = tag.Id,
            OpaqueId = tag.OpaqueId,
            ItemId = tag.ItemId!.Value,
            ItemName = tag.Item?.Name ?? string.Empty,
            AccountId = tag.AccountId,
            Status = tag.Status.ToString(),
            QrCodeUrl = tag.QrCodeUrl is not null ? _fileStorage.GetUrl(tag.QrCodeUrl) : null,
            IsTrialTag = tag.IsTrialTag,
            ExpiresAt = tag.ExpiresAt,
            TransferredAt = tag.TransferredAt,
            CreatedAt = tag.CreatedAt,
        };
    }

    public async Task<TagDto> CreateTrialTagAsync(Guid accountId, Guid itemId)
    {
        var item = await _db.Items
            .FirstOrDefaultAsync(i => i.Id == itemId && i.AccountId == accountId)
            ?? throw new InvalidOperationException("Item not found or does not belong to this account.");

        var account = await _db.Users.FindAsync(accountId)
            ?? throw new InvalidOperationException("Account not found.");

        if (account.HasUsedTrialTag)
            throw new InvalidOperationException("Trial tag already used for this account.");

        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            var opaqueId = await NanoidDotNet.Nanoid.GenerateAsync(size: 21);
            var now = DateTime.UtcNow;

            var tag = new Tag
            {
                Id = Guid.NewGuid(),
                AccountId = accountId,
                ItemId = item.Id,
                OpaqueId = opaqueId,
                Status = TagStatus.Active,
                IsTrialTag = true,
                ExpiresAt = now.AddDays(90),
                GracePeriodEndsAt = now.AddDays(97),
                TrialScanLimit = 50,
                TrialReportLimit = 10,
                ActivatedAt = now,
                CreatedAt = now,
                UpdatedAt = now,
            };

            _db.Tags.Add(tag);

            item.Status = ItemStatus.Active;
            item.UpdatedAt = now;

            account.HasUsedTrialTag = true;
            account.UpdatedAt = now;

            await _db.SaveChangesAsync();

            var qrCodeUrl = await GenerateAndSaveQrCodeAsync(opaqueId, tag.Id);
            tag.QrCodeUrl = qrCodeUrl;

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return new TagDto
            {
                Id = tag.Id,
                OpaqueId = tag.OpaqueId,
                ItemId = item.Id,
                ItemName = item.Name,
                AccountId = tag.AccountId,
                Status = tag.Status.ToString(),
                QrCodeUrl = _fileStorage.GetUrl(tag.QrCodeUrl),
                IsTrialTag = tag.IsTrialTag,
                ExpiresAt = tag.ExpiresAt,
                TransferredAt = tag.TransferredAt,
                CreatedAt = tag.CreatedAt,
            };
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<TagDto?> UpgradeTagAsync(Guid accountId, Guid tagId)
    {
        var tag = await _db.Tags
            .Include(t => t.Item)
            .FirstOrDefaultAsync(t => t.Id == tagId && t.AccountId == accountId);

        if (tag is null)
            return null;

        if (!tag.IsTrialTag)
            throw new InvalidOperationException("Tag is already a permanent tag.");

        var now = DateTime.UtcNow;
        tag.IsTrialTag = false;
        tag.ExpiresAt = null;
        tag.GracePeriodEndsAt = null;
        tag.TrialScanLimit = null;
        tag.TrialReportLimit = null;
        tag.UpdatedAt = now;

        await _db.SaveChangesAsync();

        return new TagDto
        {
            Id = tag.Id,
            OpaqueId = tag.OpaqueId,
            ItemId = tag.ItemId!.Value,
            ItemName = tag.Item?.Name ?? string.Empty,
            AccountId = tag.AccountId,
            Status = tag.Status.ToString(),
            QrCodeUrl = tag.QrCodeUrl is not null ? _fileStorage.GetUrl(tag.QrCodeUrl) : null,
            IsTrialTag = tag.IsTrialTag,
            ExpiresAt = tag.ExpiresAt,
            TransferredAt = tag.TransferredAt,
            CreatedAt = tag.CreatedAt,
        };
    }

    public async Task<bool> DeactivateAccountTagsAsync(Guid accountId)
    {
        var count = await _db.Tags
            .Where(t => t.AccountId == accountId && t.Status == TagStatus.Active)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.Status, TagStatus.Deactivated)
                .SetProperty(t => t.UpdatedAt, DateTime.UtcNow));

        return count > 0;
    }

    private async Task<string> GenerateAndSaveQrCodeAsync(string opaqueId, Guid tagId)
    {
        var url = $"{_finderBaseUrl}/item/{opaqueId}";

        var qrGenerator = new QRCodeGenerator();
        var qrCodeData = qrGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.H);
        var qrCode = new PngByteQRCode(qrCodeData);
        byte[] qrCodeBytes = qrCode.GetGraphic(10, new byte[] { 127, 255, 79 }, new byte[] { 0, 0, 0 });

        using var stream = new MemoryStream(qrCodeBytes);
        var fileName = $"qr-codes/{tagId}.png";

        return await _fileStorage.SaveAsync(stream, fileName, "image/png");
    }
}
