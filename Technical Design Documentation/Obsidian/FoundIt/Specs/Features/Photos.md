# Photos

[TOC](#photos)

## What It Does

[back to top](#photos)

Allows account holders to upload, delete, and reorder photos of their [[Items|items]]. Photos provide visual identification on the [[Dashboard]] and the [[Finder Page]], helping finders recognise and return lost belongings. Each photo is processed into a full-size WebP image and a smaller thumbnail for efficient display.

## Who Uses It and When

[back to top](#photos)

- **Account holders** upload photos when creating items (via [[Dashboard|AddItemPanel]]) or editing existing items (via [[Dashboard|ItemModal]])
- **Account holders** reorder photos to choose which one appears as the hero image (first in sort order)
- **Account holders** delete photos they no longer want from the item modal
- **Finders** see item photos on the [[Finder Page]] when they scan a QR tag -- photos load with the item detail
- The [[Dashboard]] shows the primary (hero) photo on [[Dashboard|item cards]] and the full photo in the item modal

## Business Rules and Logic

[back to top](#photos)

- Maximum **5 photos per item** -- enforced both server-side and client-side
- Maximum **10 MB per upload** -- enforced at the controller level via `[RequestSizeLimit]`
- Accepted input formats: **JPEG, PNG, GIF, WebP** (validated server-side after decoding)
- The dashboard converts all images to **JPEG client-side** before upload (handles HEIC, AVIF, and other exotic formats at the browser level)
- All uploads are converted to **WebP** server-side:
    - Full-size: max 1200px on longest edge, quality 80
    - Thumbnail: max 300px on longest edge, quality 70
- Photos have a **SortOrder** (zero-based) that determines display sequence -- the first photo (SortOrder 0) is the **hero image** shown on item cards and at the top of the item modal
- When a photo is deleted, remaining photos are **re-sequenced** to maintain contiguous zero-based ordering
- Reorder requires providing **all photo IDs** for the item in the desired order -- partial reorders are rejected
- Photos are **cascade-deleted** when their parent item is deleted
- Photo files are stored on **local disk** under a date-partitioned path (`YYYY/MM/DD/{guid}_{name}.webp`)
- Photo display on the dashboard is gated behind the `EnableUserPhotos` **feature flag** (currently `false`)

## Inputs, Outputs, and Validation

[back to top](#photos)

### Upload

- **Input**: multipart form file (single file per request)
- **Validation**: non-empty file, item exists and belongs to account, under 5-photo limit, supported image format
- **Output**: `ItemPhotoDto` (Id, Url, ThumbnailUrl, SortOrder) -- 201 Created
- **Errors**: 400 (empty file, photo limit, invalid format), 404 (item not found), 401 (unauthenticated)

### Delete

- **Input**: item ID + photo ID (URL path parameters)
- **Validation**: photo exists, belongs to item, item belongs to account
- **Output**: 204 No Content
- **Errors**: 404 (photo not found)

### Reorder

- **Input**: `ReorderPhotosRequest` with ordered `PhotoIds` list
- **Validation**: item belongs to account, provided IDs exactly match the item's current photo set
- **Output**: 204 No Content
- **Errors**: 400 (ID mismatch or item not owned)

## Edge Cases and Error States

[back to top](#photos)

- Uploading when the item already has 5 photos returns 400 with "Photo limit reached"
- Uploading an unsupported format (e.g., BMP, TIFF, SVG) returns 400 with "Invalid image" after ImageSharp fails to match the format against the allow-list
- Uploading a zero-byte file returns 400 with "Empty file" before any processing occurs
- If a photo file is missing from disk but the DB record exists, the `/uploads/` static file path returns 404 -- the DB record is not automatically cleaned up
- Reorder with a subset of photo IDs (missing one or more) is rejected -- all IDs must be provided
- Reorder with IDs belonging to a different item is rejected
- Deleting the hero photo (SortOrder 0) promotes the next photo to hero via the re-sequencing logic
- The dashboard's `http://localhost:5100` photo URL fallback will produce broken images in any non-local environment

## Dependencies

[back to top](#photos)

- [[Items]] -- photos belong to items; photo CRUD requires a valid item owned by the authenticated account
- [[Authentication]] -- all photo endpoints require authentication; account ID extracted from JWT
- [[Dashboard]] -- displays photos on item cards (hero), item modal (full gallery + management), and add item panel (upload during creation)
- [[Finder Page]] -- displays item photos to finders; loads photos via tag -> item navigation; also has a separate finder-evidence photo upload (unrelated pipeline)

## Gaps and Conflicts

[back to top](#photos)

> [!question] Claude: Feature flag blocks all dashboard photo UI
> `EnableUserPhotos` is `false` in all environments. Users cannot see or interact with photos on the dashboard despite the backend being fully functional. Is there a timeline or criteria for enabling this flag?

> [!question] Claude: Finder photos bypass the image processing pipeline
> The finder report form (`Report.cshtml`) allows finders to upload a photo of the found item, but this upload goes through `SaveFinderPhotoAsync` which saves the raw file without resizing, WebP conversion, or thumbnail generation. Should finder photos use the same processing pipeline for consistency and storage efficiency?

> [!question] Claude: No photo tests documented
> Photo upload involves multipart form data, image processing, and file I/O -- none of which have documented test coverage. `TestStrategy.md` lists multipart form data tests as a known gap. Integration tests for the upload-process-store pipeline would catch format validation, size limit, and storage path issues.

> [!question] Claude: Client-side conversion creates double-encoding quality loss
> The dashboard converts images to JPEG before upload, and the server converts JPEG to WebP. This double lossy encoding introduces unnecessary quality degradation. Formats already supported by ImageSharp (JPEG, PNG, WebP) could skip the client-side conversion step.

> [!question] Claude: Inconsistent photo URL construction across components
> `PhotoService.MapToDto` uses `IFileStorageService.GetUrl()` (configurable). `ItemService.MapToDto` hardcodes `/uploads/` prefix. `ItemCard.razor` has a `http://localhost:5100` fallback. These three different URL construction approaches will diverge in production.
