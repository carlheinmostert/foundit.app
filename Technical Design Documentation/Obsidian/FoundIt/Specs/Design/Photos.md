# Photos -- Design

[TOC](#photos----design)

## Technical Approach

[back to top](#photos----design)

Photos are uploaded as multipart form data to a dedicated sub-resource endpoint under [[Items]]. Server-side processing converts all accepted formats (JPEG, PNG, GIF, WebP) to WebP via SixLabors.ImageSharp, producing a full-size image (max 1200px, quality 80) and a thumbnail (max 300px, quality 70). Both files are stored on local disk through an `IFileStorageService` abstraction. The dashboard performs client-side JPEG conversion (via Blazor `InputFile` + `RequestImageFileAsync`) before upload to normalise exotic formats like HEIC and AVIF at the browser level, reducing server load.

The Photos API is nested under the Items route (`v1/items/{itemId}/photos`) and ownership is enforced by verifying the parent item belongs to the authenticated account. All photo operations are scoped to the owning account -- there is no public photo API. The [[Finder Page]] accesses photos indirectly by loading them through the tag's item navigation property.

Photo display across the dashboard is gated behind the `EnableUserPhotos` feature flag, which is currently set to `false` in both `appsettings.json` and `appsettings.Development.json`. The upload pipeline and API are fully functional regardless of this flag.

## Data Model

[back to top](#photos----design)

![[Diagrams/photos-context.svg]]

### ItemPhoto Entity

| Field | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| ItemId | Guid | FK to [[Items\|Item]], cascade delete, indexed |
| Url | string | Required, max 500, relative path (date-partitioned: `YYYY/MM/DD/{guid}_{name}.webp`) |
| ThumbnailUrl | string? | Max 500, relative path; falls back to Url when null |
| SortOrder | int | Zero-based display ordering; first photo (0) is the hero image |
| CreatedAt | DateTime | Default `CURRENT_TIMESTAMP` |

### EF Core Configuration (ItemPhotoConfiguration)

- Table name: `item_photos`
- Url: required, max length 500
- ThumbnailUrl: max length 500, nullable
- CreatedAt: default value SQL `CURRENT_TIMESTAMP`
- Relationship: belongs to Item via `ItemId` FK with cascade delete

### ItemPhotoDto

| Field | Type | Notes |
|---|---|---|
| Id | Guid | |
| Url | string | Prefixed with `/uploads/` by `PhotoService.MapToDto` |
| ThumbnailUrl | string | Prefixed with `/uploads/`; falls back to Url if source is null |
| SortOrder | int | |

All DTO properties use `init` setters (`ItemPhotoDto` is effectively immutable after construction).

### Relationships

- ItemPhoto belongs to one [[Items|Item]] (many photos per item, cascade delete)
- Item belongs to one [[Authentication|Account]] (ownership enforced at service layer, not FK on photo)

## API Contracts

[back to top](#photos----design)

### PhotosController (`v1/items/{itemId}/photos`)

All endpoints require authentication. Ownership is enforced by loading the parent item and checking `Item.AccountId` against the JWT `sub`/`NameIdentifier` claim.

**POST /v1/items/{itemId}/photos** -- Multipart form file upload. Request size limit: 10 MB (`[RequestSizeLimit(10 * 1024 * 1024)]`). Validates: file is non-empty, item exists and belongs to account, photo count is under limit (5), image format is supported (JPEG, PNG, GIF, WebP). Processes the image (resize + WebP conversion + thumbnail generation), saves both files to disk, creates the `ItemPhoto` record with the next sequential `SortOrder`. Returns 201 with `ItemPhotoDto`. Error responses: 401 (unauthenticated), 404 (item not found via `KeyNotFoundException`), 400 (photo limit via `InvalidOperationException`), 400 (invalid image format via `ArgumentException`).

**DELETE /v1/items/{itemId}/photos/{photoId}** -- Deletes the photo file and thumbnail from disk, removes the DB record, then reorders remaining photos to close any gap in `SortOrder` (zero-based sequential). Returns 204 on success, 404 if the photo does not exist or does not belong to the item/account.

**PATCH /v1/items/{itemId}/photos/reorder** -- Body: `ReorderPhotosRequest { PhotoIds: List<Guid> }`. Validates that the item is owned by the account, that the provided IDs exactly match the item's current photo set (count and membership), and assigns new `SortOrder` values based on list position. Returns 204 on success, 400 if validation fails.

### Request/Response Types

**ReorderPhotosRequest**: `PhotoIds` (required, `List<Guid>` -- ordered list of all photo IDs for the item).

**ItemPhotoDto**: Id, Url (prefixed), ThumbnailUrl (prefixed, fallback), SortOrder.

## Component Structure

[back to top](#photos----design)

### API Layer

**PhotosController** -- REST controller at `v1/items/{itemId}/photos`. Handles three operations: upload, delete, reorder. Extracts `AccountId` from JWT claims via a private `GetAccountId()` helper (same pattern as [[Items|ItemsController]]). Uses `ProblemDetails` for all error responses with descriptive titles (Empty file, Item not found, Photo limit reached, Invalid image, Photo not found, Reorder failed).

**IPhotoService / PhotoService** -- Business logic layer. Scoped lifetime (registered in `FileStorageExtensions`). Orchestrates the upload pipeline: ownership check, limit enforcement, image processing delegation, file storage, DB record creation, and DTO mapping. The `MaxPhotosPerItem` constant is set to 5. On delete, performs a two-phase operation: removes the file from disk first, then the DB record, then reorders remaining photos. The `MapToDto` method uses `IFileStorageService.GetUrl()` to prefix relative paths.

**IImageProcessingService / ImageProcessingService** -- Transient lifetime. Uses SixLabors.ImageSharp to load, validate, resize, and encode images. Returns a tuple of `(Stream fullImage, Stream thumbnail)` -- both are `MemoryStream` instances that the caller must dispose. Format validation checks the decoded metadata format name against an allow-list (`JPEG`, `PNG`, `GIF`, `WebP`). Resize uses `ResizeMode.Max` to maintain aspect ratio within the dimension bounds.

**IFileStorageService / LocalFileStorageService** -- Singleton lifetime. Saves files to a date-partitioned directory structure (`YYYY/MM/DD/{guid}_{sanitizedName}`) under the configured base path. The base path defaults to `uploads` relative to the API content root; configurable via `FileStorage:BasePath`. File names are sanitized (invalid chars replaced, truncated to 100 chars) and prefixed with a new GUID to prevent collisions. `GetUrl()` combines the configured `FileStorage:BaseUrl` (default `/uploads`) with the relative path.

**FileStorageExtensions** -- Registers all photo-related services (`IFileStorageService`, `IImageProcessingService`, `IPhotoService`) and configures the static file middleware to serve the uploads directory. Adds `.webp` to the content type mappings.

### Dashboard Layer

**AddItemPanel.razor** -- Photo upload during item creation. Client-side flow: user selects files via `<InputFile>`, each file is converted to JPEG at full resolution via `RequestImageFileAsync` (handles HEIC, AVIF, etc.), stored as a `PhotoPreview` record (filename, content type, data URL for preview, raw bytes). On save, photos are uploaded via raw `HttpClient` POST to `/v1/items/{itemId}/photos` with Bearer token from `ITokenProvider`. Maximum 5 photos enforced client-side (remaining = 5 - current count).

**ItemModal.razor** -- Photo management for existing items. Displays the first photo as a hero image (with category icon fallback). Shows all photos in an inline grid with delete buttons. Supports adding new photos (same `InputFile` + JPEG conversion flow). New photos are uploaded immediately after selection (not batched). Delete calls `DELETE /v1/items/{itemId}/photos/{photoId}` then refreshes the item. Photo display gated behind `_enableUserPhotos` (reads `FeatureFlagsOptions.Value.EnableUserPhotos`).

**ItemCard.razor** -- Shows the primary photo (first by sort order) on the card grid. Falls back to a category icon when no photos exist. Photo display gated behind `EnableUserPhotos` feature flag.

**ItemDetailPanel.razor** -- Older detail panel with photo management (superseded by ItemModal for primary flow). Also gated behind `EnableUserPhotos`.

### Finder Layer

**Item.cshtml / Item.cshtml.cs** -- The [[Finder Page]] loads photos via `tag.Item.Photos` navigation property (eager-loaded with `ThenInclude`). Displays photos in the item detail view. Photo URLs are resolved at query time and rendered as `<img>` tags. No feature flag gating on the finder side.

**Report.cshtml / Report.cshtml.cs** -- The finder report form includes a separate photo upload for the finder's evidence photo. This is NOT related to item photos -- it uses a standalone `SaveFinderPhotoAsync` that saves to `uploads/finder-photos/` without image processing or thumbnails. Max 10 MB, allowed extensions: `.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`.

## Key Decisions and Reasoning

[back to top](#photos----design)

**Local disk storage for MVP.** Avoids cloud storage complexity and cost during development. The `IFileStorageService` abstraction makes migration to S3-compatible or R2 storage a single implementation swap. The file path structure (date-partitioned with GUID prefix) is already compatible with cloud object store key patterns.

**Server-side WebP conversion for all uploads.** Normalises storage format regardless of input, reducing disk usage and ensuring consistent serving. WebP offers better compression than JPEG at equivalent quality. Quality levels (80 full, 70 thumbnail) balance file size with visual fidelity.

**Client-side JPEG conversion before upload.** The dashboard uses Blazor's `RequestImageFileAsync` to convert exotic formats (HEIC, AVIF) at the browser level. This serves two purposes: it reduces the format variety the server must handle, and it handles formats that ImageSharp may not natively decode (HEIC). The conversion targets JPEG at full resolution before the server re-encodes to WebP.

> [!question] Claude: Double encoding path
> Images are converted client-side from source format to JPEG, then server-side from JPEG to WebP. This double encoding introduces a small quality loss. An alternative would be to pass through WebP-compatible formats directly and only convert unsupported formats client-side.

**Max 5 photos per item.** Keeps item cards manageable, limits storage per item, and constrains the upload surface. The limit is enforced both server-side (`PhotoService.MaxPhotosPerItem = 5`) and client-side (AddItemPanel and ItemModal both check remaining capacity).

**Sort order determines hero image.** The first photo (SortOrder 0) is used as the hero image on ItemModal and ItemCard. The reorder endpoint allows users to change the hero without re-uploading. On delete, remaining photos are re-sequenced to maintain contiguous zero-based ordering.

**Relative URLs with configurable prefix.** Photos are stored with relative paths in the database. `LocalFileStorageService.GetUrl()` prefixes with the configured `FileStorage:BaseUrl`. This allows the base URL to change between environments (local dev vs production) without data migration.

**Separate finder photo upload.** The finder report photo is intentionally separate from item photos -- it bypasses `PhotoService` and `ImageProcessingService` entirely. Finder photos are raw uploads with extension validation only, stored in a dedicated `finder-photos` subdirectory. This separation keeps the finder page independent of the authenticated photo pipeline.

**Feature flag gating.** `EnableUserPhotos` controls photo display on the dashboard (ItemCard, ItemModal, AddItemPanel, ItemDetailPanel). The flag does not affect the API or finder page. This allows the upload infrastructure to be tested independently of the UI rollout.

## Known Tech Debt

[back to top](#photos----design)

> [!review] Claude: No backup strategy for local file storage
> Photos are stored on the API server's local disk with no replication or backup. Disk failure means permanent photo loss. The `IFileStorageService` abstraction is ready for cloud migration, but no timeline or implementation exists.

> [!review] Claude: Photo URL prefix is hardcoded in multiple places
> `PhotoService.MapToDto` prefixes with `/uploads/` via `IFileStorageService.GetUrl()`. `ItemCard.razor` contains a hardcoded `http://localhost:5100` fallback for URLs that do not start with `http`. `ItemService.MapToDto` (in the [[Items]] spec) also prepends `/uploads/` directly. These scattered URL construction patterns will break in production.

> [!review] Claude: EnableUserPhotos is false in all environments
> The feature flag `EnableUserPhotos` is set to `false` in both `appsettings.json` and `appsettings.Development.json`. The entire photo UI on the dashboard is disabled. The API endpoints and image processing pipeline are fully functional but the feature is not user-facing.

> [!review] Claude: No image format validation on upload content
> `ImageProcessingService` validates the decoded format metadata (checks the format name after loading). However, the controller does not validate `ContentType` or file extension before passing the stream to processing. A file with a `.txt` extension and `text/plain` content type would be passed to ImageSharp, which would fail with a decode exception rather than a clean validation error.

> [!review] Claude: Finder photo upload has no image processing
> The finder report photo (`Report.cshtml.cs.SaveFinderPhotoAsync`) saves the raw uploaded file without resizing, format conversion, or thumbnail generation. Large photos from mobile devices (5-10 MB HEIC) are stored as-is with only an extension check. This is inconsistent with the item photo pipeline and could consume significant disk space.

> [!review] Claude: Delete operation is not atomic
> `PhotoService.DeleteAsync` deletes the file from disk, then removes the DB record, then reorders. If the process crashes between file deletion and DB removal, the DB will reference a missing file. The reverse order (DB first, file second) would leave orphan files but maintain data integrity.

> [!review] Claude: No CDN or caching headers for photo serving
> Static file middleware serves photos directly from disk with default headers. No `Cache-Control`, `ETag`, or `Expires` headers are configured. No CDN is in front of the uploads path. This means every photo request hits the origin server.

> [!review] Claude: SortOrder gap after delete depends on second SaveChanges
> `DeleteAsync` calls `SaveChangesAsync` twice -- once for the delete and once for the reorder. If the second save fails, sort orders will have gaps (e.g., 0, 2 instead of 0, 1). This is cosmetically incorrect but not functionally broken since ordering by SortOrder still works with gaps.
