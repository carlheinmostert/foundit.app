using FoundIt.Api.Data;
using FoundIt.Shared.Helpers;
using FoundIt.Shared.Models.DTOs.Tags;
using FoundIt.Shared.Models.Entities;
using FoundIt.Shared.Models.Enums;
using Microsoft.EntityFrameworkCore;
using QRCoder;

namespace FoundIt.Api.Services;

public sealed class TagService : ITagService
{
    // 53-char unambiguous alphabet – excludes 0/O, 1/l/I to avoid visual confusion on printed labels
    private const string OpaqueIdAlphabet = "2345679ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz";
    private const int OpaqueIdLength = 7;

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
            .Include(i => i.FamilyMember)
            .Include(i => i.Categories).ThenInclude(c => c.Parent)
            .FirstOrDefaultAsync(i => i.Id == request.ItemId && i.AccountId == accountId);

        if (item is null)
            throw new InvalidOperationException("Item not found or does not belong to this account.");

        if (item.Status != ItemStatus.Draft)
            throw new InvalidOperationException("Item must be in Draft status to create a tag.");

        var existingTag = await _db.Tags.AnyAsync(t => t.ItemId == request.ItemId);
        if (existingTag)
            throw new InvalidOperationException("CONFLICT:Item already has a tag assigned.");

        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            var opaqueId = await NanoidDotNet.Nanoid.GenerateAsync(alphabet: OpaqueIdAlphabet, size: OpaqueIdLength);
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

            await _db.SaveChangesAsync();

            var qrCodeUrl = await GenerateAndSaveQrCodeAsync(opaqueId, tag.Id);
            tag.QrCodeUrl = qrCodeUrl;

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            var leafCat = item.Categories.FirstOrDefault();
            return new TagDto
            {
                Id = tag.Id,
                OpaqueId = tag.OpaqueId,
                ItemId = item.Id,
                ItemDescription = ItemDescriptionResolver.Resolve(
                    item.Description,
                    item.FamilyMember?.Name,
                    leafCat?.Parent?.Name,
                    leafCat?.Name),
                AccountId = tag.AccountId!.Value,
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
        var tag = await _db.Tags
            .AsNoTracking()
            .Include(t => t.Item).ThenInclude(i => i!.FamilyMember)
            .Include(t => t.Item).ThenInclude(i => i!.Categories).ThenInclude(c => c.Parent)
            .FirstOrDefaultAsync(t => t.Id == tagId && t.AccountId == accountId);

        return tag is null ? null : ToDto(tag);
    }

    public async Task<List<TagDto>> GetByAccountAsync(Guid accountId)
    {
        var tags = await _db.Tags
            .AsNoTracking()
            .Include(t => t.Item).ThenInclude(i => i!.FamilyMember)
            .Include(t => t.Item).ThenInclude(i => i!.Categories).ThenInclude(c => c.Parent)
            .Where(t => t.AccountId == accountId)
            .OrderByDescending(t => t.CreatedAt)
            .AsSplitQuery()
            .ToListAsync();

        return tags.Select(ToDto).ToList();
    }

    private TagDto ToDto(Tag t)
    {
        var leafCat = t.Item?.Categories.FirstOrDefault();
        return new TagDto
        {
            Id = t.Id,
            OpaqueId = t.OpaqueId,
            ItemId = t.ItemId!.Value,
            ItemDescription = ItemDescriptionResolver.Resolve(
                t.Item?.Description,
                t.Item?.FamilyMember?.Name,
                leafCat?.Parent?.Name,
                leafCat?.Name),
            AccountId = t.AccountId!.Value,
            Status = t.Status.ToString(),
            QrCodeUrl = t.QrCodeUrl != null ? _fileStorage.GetUrl(t.QrCodeUrl) : null,
            TransferredAt = t.TransferredAt,
            CreatedAt = t.CreatedAt,
        };
    }

    public async Task<QrCodeResult?> GetQrCodeAsync(Guid accountId, Guid tagId)
    {
        var tag = await _db.Tags
            .Include(t => t.Item).ThenInclude(i => i!.FamilyMember)
            .FirstOrDefaultAsync(t => t.Id == tagId && t.AccountId == accountId);

        if (tag is null)
            return null;

        var url = $"{_finderBaseUrl}/t/{tag.OpaqueId}";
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
            .Include(t => t.Item).ThenInclude(i => i!.FamilyMember)
            .Include(t => t.Item).ThenInclude(i => i!.Categories).ThenInclude(c => c.Parent)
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

        return ToDto(tag);
    }

    public async Task<TagDto> CreateTrialTagAsync(Guid accountId, Guid itemId)
    {
        var item = await _db.Items
            .Include(i => i.FamilyMember)
            .Include(i => i.Categories).ThenInclude(c => c.Parent)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.AccountId == accountId)
            ?? throw new InvalidOperationException("Item not found or does not belong to this account.");

        var account = await _db.Users.FindAsync(accountId)
            ?? throw new InvalidOperationException("Account not found.");

        if (account.HasUsedTrialTag)
            throw new InvalidOperationException("Trial tag already used for this account.");

        await using var transaction = await _db.Database.BeginTransactionAsync();

        try
        {
            var opaqueId = await NanoidDotNet.Nanoid.GenerateAsync(alphabet: OpaqueIdAlphabet, size: OpaqueIdLength);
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

            return ToDto(tag);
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
            .Include(t => t.Item).ThenInclude(i => i!.FamilyMember)
            .Include(t => t.Item).ThenInclude(i => i!.Categories).ThenInclude(c => c.Parent)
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

        return ToDto(tag);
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

    public async Task<int> MintPrePrintBatchAsync(Guid batchId, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");

        var batch = await _db.PrePrintBatches.FirstOrDefaultAsync(b => b.Id == batchId, cancellationToken)
            ?? throw new InvalidOperationException("Pre-print batch not found.");

        if (batch.Status != PrePrintBatchStatus.Draft)
            throw new InvalidOperationException("CONFLICT:Batch has already been minted or is not in Draft state.");

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var now = DateTime.UtcNow;
            var tags = new List<Tag>(quantity);

            // Generate opaque IDs up front with collision check against existing Tags.
            // 7-char IDs from a 53-char alphabet give ~1.17 billion combinations.
            var opaqueIds = new HashSet<string>();
            while (opaqueIds.Count < quantity)
            {
                opaqueIds.Add(await NanoidDotNet.Nanoid.GenerateAsync(alphabet: OpaqueIdAlphabet, size: OpaqueIdLength));
            }

            var existing = await _db.Tags
                .Where(t => opaqueIds.Contains(t.OpaqueId))
                .Select(t => t.OpaqueId)
                .ToListAsync(cancellationToken);

            foreach (var collided in existing)
            {
                opaqueIds.Remove(collided);
                while (opaqueIds.Count < quantity)
                {
                    opaqueIds.Add(await NanoidDotNet.Nanoid.GenerateAsync(alphabet: OpaqueIdAlphabet, size: OpaqueIdLength));
                }
            }

            foreach (var opaqueId in opaqueIds)
            {
                tags.Add(new Tag
                {
                    Id = Guid.NewGuid(),
                    AccountId = null,
                    ItemId = null,
                    OpaqueId = opaqueId,
                    Status = TagStatus.Unclaimed,
                    PrePrintBatchId = batch.Id,
                    CreatedAt = now,
                    UpdatedAt = now,
                });
            }

            _db.Tags.AddRange(tags);

            batch.Quantity = quantity;
            batch.Status = PrePrintBatchStatus.Minted;
            batch.MintedAt = now;
            batch.UpdatedAt = now;

            await _db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return tags.Count;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<Tag?> ClaimPrePrintTagAsync(string opaqueId, Guid accountId, Guid itemId, CancellationToken cancellationToken = default)
    {
        var item = await _db.Items
            .FirstOrDefaultAsync(i => i.Id == itemId && i.AccountId == accountId, cancellationToken);

        if (item is null)
            throw new InvalidOperationException("Item not found or does not belong to this account.");

        await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            var now = DateTime.UtcNow;

            // Atomic claim: only transitions if still Unclaimed. Prevents double-claim races.
            // Pre-print provenance lives on PrePrintBatchId; an Unclaimed tag without a
            // batch link should not exist, but the predicate stays narrow for safety.
            var affected = await _db.Tags
                .Where(t => t.OpaqueId == opaqueId
                    && t.PrePrintBatchId != null
                    && t.Status == TagStatus.Unclaimed)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.AccountId, accountId)
                    .SetProperty(t => t.ItemId, itemId)
                    .SetProperty(t => t.Status, TagStatus.Active)
                    .SetProperty(t => t.ActivatedAt, now)
                    .SetProperty(t => t.ClaimedAt, now)
                    .SetProperty(t => t.UpdatedAt, now), cancellationToken);

            if (affected == 0)
                return null;

            var tag = await _db.Tags
                .Include(t => t.PrePrintBatch)
                .FirstAsync(t => t.OpaqueId == opaqueId, cancellationToken);

            if (tag.PrePrintBatchId is not null)
            {
                await _db.PrePrintBatches
                    .Where(b => b.Id == tag.PrePrintBatchId)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(b => b.ClaimedCount, b => b.ClaimedCount + 1)
                        .SetProperty(b => b.UpdatedAt, now), cancellationToken);
            }

            // Upgrade the item from Draft → Active if needed
            if (item.Status == ItemStatus.Draft)
            {
                item.Status = ItemStatus.Active;
                item.UpdatedAt = now;
                await _db.SaveChangesAsync(cancellationToken);
            }

            // Generate and persist the QR image for the newly claimed tag
            tag.QrCodeUrl = await GenerateAndSaveQrCodeAsync(opaqueId, tag.Id);
            await _db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return tag;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private async Task<string> GenerateAndSaveQrCodeAsync(string opaqueId, Guid tagId)
    {
        var url = $"{_finderBaseUrl}/t/{opaqueId}";

        var qrGenerator = new QRCodeGenerator();
        var qrCodeData = qrGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.H);
        var qrCode = new PngByteQRCode(qrCodeData);
        byte[] qrCodeBytes = qrCode.GetGraphic(10, new byte[] { 127, 255, 79 }, new byte[] { 0, 0, 0 });

        using var stream = new MemoryStream(qrCodeBytes);
        var fileName = $"qr-codes/{tagId}.png";

        return await _fileStorage.SaveAsync(stream, fileName, "image/png");
    }
}
