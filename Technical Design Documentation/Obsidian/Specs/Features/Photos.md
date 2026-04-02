# Photos

## What It Does

Allows account holders to upload photos of their items. Photos help finders identify items and provide visual context on the [[Dashboard]] and [[Finder Page]].

## Who Uses It and When

- **Account holders** upload photos when creating or editing [[Items]]
- **Account holders** reorder photos to set a primary (first) photo
- **Account holders** delete photos they no longer want
- **Finders** see item photos on the [[Finder Page]] (lazy-loaded)
- **Dashboard** shows the primary photo on item cards and in the detail modal

## Business Rules and Logic

- Maximum 5 photos per item
- Maximum 10 MB per upload
- Accepted formats: JPEG, PNG, WebP, HEIC (HEIC converted server-side)
- Photos are processed server-side: compressed, thumbnails generated (full size + 300px thumbnail)
- Photos have a sort order that determines display sequence; the first photo is the "hero" image
- Photos are stored on local disk (not cloud storage for MVP)
- Photo URLs are relative paths served via a static files endpoint

## Inputs, Outputs, and Validation

- **Upload**: multipart form file -- returns photo ID, URL, thumbnail URL, sort order
- **Delete**: photo ID -- 204
- **Reorder**: ordered list of photo IDs -- updates sort order for all photos

## Edge Cases and Error States

- Uploading beyond the 5-photo limit is rejected
- Invalid file types are rejected during upload validation
- Large files (over 10 MB) are rejected
- If a photo file is missing from disk but the DB record exists, the URL returns 404

## Dependencies

- [[Items]] -- photos belong to items
- [[Dashboard]] -- displays photos on cards and in detail modal
- [[Finder Page]] -- displays photos to finders (lazy-loaded for performance)

## Gaps and Conflicts

- ⚠️ DESIGN.md specifies ImageSharp for image processing (WebP output, 1200px full + 300px thumbnail). The code uses ImageSharp but the dashboard has a feature flag `EnableUserPhotos` that can disable photo display -- suggesting photos may not be fully stable.
- ⚠️ DESIGN.md specifies S3-compatible storage with CDN. Code uses local file storage with an IFileStorageService abstraction ready for migration. No cloud storage is configured.
- ⚠️ Photo upload tests are listed as a known gap in TestStrategy.md (multipart form data tests not written).
- ⚠️ The dashboard converts images to JPEG client-side before upload -- this is not documented in the design docs.
