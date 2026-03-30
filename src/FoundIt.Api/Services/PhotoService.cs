using FoundIt.Api.Data;
using FoundIt.Shared.Models.DTOs.Items;
using FoundIt.Shared.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace FoundIt.Api.Services;

public sealed class PhotoService : IPhotoService
{
    private const int MaxPhotosPerItem = 5;

    private readonly AppDbContext _db;
    private readonly IFileStorageService _fileStorage;
    private readonly IImageProcessingService _imageProcessing;

    public PhotoService(
        AppDbContext db,
        IFileStorageService fileStorage,
        IImageProcessingService imageProcessing)
    {
        _db = db;
        _fileStorage = fileStorage;
        _imageProcessing = imageProcessing;
    }

    public async Task<ItemPhotoDto> UploadAsync(
        Guid accountId,
        Guid itemId,
        Stream fileStream,
        string fileName,
        string contentType,
        CancellationToken ct = default)
    {
        var item = await _db.Items
            .Include(i => i.Photos)
            .FirstOrDefaultAsync(i => i.Id == itemId && i.AccountId == accountId, ct)
            ?? throw new KeyNotFoundException($"Item '{itemId}' not found.");

        if (item.Photos.Count >= MaxPhotosPerItem)
        {
            throw new InvalidOperationException($"Item already has the maximum of {MaxPhotosPerItem} photos.");
        }

        var (fullImage, thumbnail) = await _imageProcessing.ProcessAsync(fileStream, ct);

        await using (fullImage)
        await using (thumbnail)
        {
            var baseName = Path.GetFileNameWithoutExtension(fileName);
            var fullPath = await _fileStorage.SaveAsync(fullImage, $"{baseName}.webp", "image/webp", ct);
            var thumbPath = await _fileStorage.SaveAsync(thumbnail, $"{baseName}_thumb.webp", "image/webp", ct);

            var nextOrder = item.Photos.Count > 0
                ? item.Photos.Max(p => p.SortOrder) + 1
                : 0;

            var photo = new ItemPhoto
            {
                Id = Guid.NewGuid(),
                ItemId = itemId,
                Url = fullPath,
                ThumbnailUrl = thumbPath,
                SortOrder = nextOrder,
                CreatedAt = DateTime.UtcNow,
            };

            _db.ItemPhotos.Add(photo);
            await _db.SaveChangesAsync(ct);

            return MapToDto(photo);
        }
    }

    public async Task<bool> DeleteAsync(Guid accountId, Guid itemId, Guid photoId, CancellationToken ct = default)
    {
        var photo = await _db.ItemPhotos
            .Include(p => p.Item)
            .FirstOrDefaultAsync(p => p.Id == photoId && p.ItemId == itemId && p.Item.AccountId == accountId, ct);

        if (photo is null)
        {
            return false;
        }

        await _fileStorage.DeleteAsync(photo.Url, ct);
        if (photo.ThumbnailUrl is not null)
        {
            await _fileStorage.DeleteAsync(photo.ThumbnailUrl, ct);
        }

        _db.ItemPhotos.Remove(photo);
        await _db.SaveChangesAsync(ct);

        // Reorder remaining photos
        var remaining = await _db.ItemPhotos
            .Where(p => p.ItemId == itemId)
            .OrderBy(p => p.SortOrder)
            .ToListAsync(ct);

        for (var i = 0; i < remaining.Count; i++)
        {
            remaining[i].SortOrder = i;
        }

        await _db.SaveChangesAsync(ct);

        return true;
    }

    public async Task<bool> ReorderAsync(Guid accountId, Guid itemId, List<Guid> photoIds, CancellationToken ct = default)
    {
        var itemOwned = await _db.Items
            .AnyAsync(i => i.Id == itemId && i.AccountId == accountId, ct);

        if (!itemOwned)
        {
            return false;
        }

        var photos = await _db.ItemPhotos
            .Where(p => p.ItemId == itemId)
            .ToListAsync(ct);

        if (photos.Count != photoIds.Count || !photos.All(p => photoIds.Contains(p.Id)))
        {
            return false;
        }

        for (var i = 0; i < photoIds.Count; i++)
        {
            var photo = photos.First(p => p.Id == photoIds[i]);
            photo.SortOrder = i;
        }

        await _db.SaveChangesAsync(ct);

        return true;
    }

    private ItemPhotoDto MapToDto(ItemPhoto photo)
    {
        return new ItemPhotoDto
        {
            Id = photo.Id,
            Url = _fileStorage.GetUrl(photo.Url),
            ThumbnailUrl = _fileStorage.GetUrl(photo.ThumbnailUrl ?? photo.Url),
            SortOrder = photo.SortOrder,
        };
    }
}
