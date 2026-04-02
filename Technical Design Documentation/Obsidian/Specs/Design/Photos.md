# Photos — Design

## Technical Approach

Photos are uploaded as multipart form data, processed server-side with ImageSharp (thumbnail generation), and stored on local disk via an abstracted file storage service. The dashboard converts images to JPEG client-side before upload to normalise formats.

## Data Model

- **ItemPhoto**: Id (Guid), ItemId (Guid FK), Url (string, relative path), ThumbnailUrl (string nullable, relative path), SortOrder (int), CreatedAt.

## API Contracts

- **POST /v1/items/{itemId}/photos** — multipart file upload (max 10MB). Returns 201 with ItemPhotoDto (id, url, thumbnailUrl, sortOrder).
- **DELETE /v1/items/{itemId}/photos/{photoId}** — deletes file and DB record. Returns 204.
- **PATCH /v1/items/{itemId}/photos/reorder** — ReorderPhotosRequest (ordered list of photo IDs). Returns 204.

## Component Structure

- **PhotosController**: handles upload, delete, reorder with ownership validation. Ownership is verified through the parent [[Items|Item]].
- **PhotoService**: orchestrates validation, image processing, storage, and DB operations.
- **ImageProcessingService**: generates thumbnails using ImageSharp.
- **LocalFileStorageService**: saves/reads files from the /uploads directory.
- **IFileStorageService** interface: abstraction allowing future migration to S3/R2.
- **FileStorageExtensions**: maps /uploads as static files in the HTTP pipeline so photos are served directly.

## Key Decisions and Reasoning

- **Local disk storage for MVP**: avoids cloud storage complexity and cost during development. The IFileStorageService abstraction makes migration to S3-compatible storage a one-class swap.
- **Server-side thumbnail generation**: reduces bandwidth for [[Items|item]] cards on the dashboard and [[Finder Page]]. Full-size images only loaded when viewing detail.
- **Client-side JPEG conversion** (dashboard): normalises HEIC and other formats before upload, reducing server processing. The [[Finder Page]] report form does not do this conversion.
- **Max 5 photos per item**: keeps item cards manageable and limits storage per item. The hero photo is determined by sort order (first = hero).
- **Relative URLs**: photos are served via a mapped static files path. This allows the base URL to change between environments without updating stored paths.

## Known Tech Debt

- Local file storage means photos are lost if the server disk is lost — no backup strategy yet.
- No image format validation beyond file extension — a malicious file with a .jpg extension could contain non-image data.
- The feature flag EnableUserPhotos exists to gate the photo UI — suggesting the feature may not be fully stable.
- The original DESIGN.md specifies WebP output format; actual implementation details may vary.
- No CDN or caching headers configured for photo serving.
