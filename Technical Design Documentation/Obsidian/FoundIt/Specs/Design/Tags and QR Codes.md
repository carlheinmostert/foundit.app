# Tags and QR Codes — Design

## Technical Approach

Tags are the bridge entity between physical QR codes and digital [[Items]]. A tag is a database record that connects one physical sticker (identified by a short, unique opaque ID) to one item in the system. Tag creation is transactional: it generates the opaque ID, creates the QR image, transitions the item from Draft to Active, and decrements the account's free credits — all atomically.

QR code generation uses the QRCoder library, producing PNG images with H-level error correction. The high error correction level is necessary because the centre of the QR code is overlaid with the FoundIt checkmark logo, and H-level tolerates up to 30% obscuration. The branded QR image is composed using SixLabors.ImageSharp for canvas drawing, font rendering, and PNG export. Print-ready PDF generation uses QuestPDF. See [[Print Templates]] for the template system that drives PDF output.

Tag identifiers use NanoID — a 21-character string drawn from a URL-safe alphabet (A-Za-z0-9_-), providing 124 bits of entropy. This is the publicly-visible identifier embedded in the QR URL and displayed on the [[Finder Page]].

Scan events are created by the Finder application (not the API). When a finder visits the item page, a Scan-type event is logged. When a finder submits the report form, a Report-type event is created with location, contact info, and optional photo. Both event types also create a [[Notifications|Notification]] for the tag owner.

## Data Model

![[Diagrams/tags-context.svg]]

### Tag Entity

| Field | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| AccountId | Guid | FK to [[Authentication\|Account]] |
| ItemId | Guid? | FK to [[Items\|Item]], UNIQUE (enforces 1:1), ON DELETE SET NULL |
| OpaqueId | string(21) | UNIQUE INDEX, NanoID |
| Status | TagStatus enum | Required, stored as string |
| QrCodeUrl | string(512)? | Path to stored QR image file |
| ActivatedAt | DateTime? | Set at creation |
| TransferredAt | DateTime? | Set on transfer initiation |
| CreatedAt | DateTime | Default CURRENT_TIMESTAMP |
| UpdatedAt | DateTime | |

### ScanEvent Entity

| Field | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| TagId | Guid | FK to Tag, indexed, ON DELETE CASCADE |
| Type | ScanEventType enum | Required, stored as string |
| IpAddress | string(45)? | Finder's IP |
| GeoLatitude | decimal(9,6)? | |
| GeoLongitude | decimal(9,6)? | |
| GeoCity | string(100)? | |
| GeoCountry | string(100)? | |
| LocationText | string? | Finder-provided description |
| FinderName | string(100)? | |
| FinderContact | string(255)? | |
| FinderPhotoUrl | string(500)? | |
| Message | string? | |
| IsRead | bool | Default false |
| CreatedAt | DateTime | Default CURRENT_TIMESTAMP |

### Enums

**TagStatus**: `Active`, `Deactivated`

**ScanEventType**: `Scan`, `Report`

![[Diagrams/tag-states.svg]]

### Relationships

- Tag belongs to one [[Authentication|Account]] (many tags per account)
- Tag belongs to one [[Items|Item]] (1:1, enforced by UNIQUE on ItemId; nullable — SET NULL on item delete)
- Tag has many ScanEvents (cascade delete)
- ScanEvent belongs to one Tag

## API Contracts

### Tags Controller (`v1/tags`)

All endpoints require authentication. Ownership is enforced via the JWT account claim.

**POST /v1/tags** — Create a tag and activate an item. Body: `{ itemId: Guid }`. Transaction: validates item is Draft, confirms no existing tag for item, checks account has credits, generates NanoID, generates QR image, creates tag, sets item to Active, decrements credits. Returns 201 with TagDto. Error responses: 409 if item already has a tag, 400 if no credits or item not in Draft.

**GET /v1/tags** — List all tags for the authenticated account. Returns `TagDto[]`, ordered by CreatedAt descending.

**GET /v1/tags/{id}** — Get a single tag by ID. Returns TagDto or 404.

**GET /v1/tags/{id}/qr** — Returns branded QR code as PNG binary (inline). Uses BrandedQrService to generate dynamically with current item/family member data.

**GET /v1/tags/{id}/qr/download** — Returns branded QR code as PNG with Content-Disposition attachment header.

**POST /v1/tags/{id}/transfer** — Initiate transfer to another account. Body: `{ email: string }`. Validates target account exists and is not self. Sets AccountId to target, sets TransferredAt. Returns updated TagDto or 400/404.

**GET /v1/tags/{id}/print/{templateId}** — Returns print-ready PDF for the tag using the specified [[Print Templates|print template]].

**GET /v1/tags/{id}/print/all** — Returns ZIP archive containing PDFs for all active print templates.

### Scan Events Controllers

**GET /v1/items/{itemId}/scan-events** — List scan events for an item (resolves via item's tag). Returns `ScanEventDto[]`, ordered by CreatedAt descending.

**POST /v1/items/{itemId}/scan-events/mark-read** — Mark all unread scan events for the item as read. Returns 204.

**GET /v1/tags/{tagId}/scan-events** — List scan events by tag ID directly. Returns `ScanEventDto[]`.

### DTOs

**TagDto**: Id, OpaqueId, ItemId, ItemName, AccountId, Status (string), QrCodeUrl (resolved via IFileStorageService), TransferredAt, CreatedAt.

**CreateTagRequest**: ItemId (required).

**InitiateTransferRequest**: Email (required, validated as email address).

**QrCodeResult**: ImageData (byte[]), ContentType, FileName. Internal DTO for QR generation results.

**ScanEventDto**: Id, Type (string), IpAddress, GeoCity, GeoCountry, GeoLatitude, GeoLongitude, LocationText, FinderName, FinderContact, FinderPhotoUrl, Message, IsRead, CreatedAt.

### Scan Event Creation (Finder Application)

Scan events are not created via the API. They are created directly by the Finder Razor Pages application:

- **Item page (GET /item/{opaqueId})** — Creates a `Scan`-type ScanEvent with the finder's IP address. Also creates a Notification of type Scan for the tag owner.
- **Report page (POST /item/{opaqueId}/report)** — Creates a `Report`-type ScanEvent with LocationText (required), FinderName, FinderContact, FinderPhoto, and geolocation. Also creates a Notification of type Report. Redirects to Thanks page.

Both pages use rate limiting (`finder-page` and `finder-submit` policies).

## Component Structure

**TagsController** — REST controller exposing all tag endpoints. Validates ownership via the authenticated account JWT claim.

**TagService** — Orchestrates the tag creation transaction: NanoID generation via `NanoidDotNet`, QR image generation via QRCoder, credit decrement, and item status transition. Also handles transfer initiation and bulk deactivation when an account is deleted (`DeactivateAccountTagsAsync`).

**BrandedQrService** — Generates branded QR code images using QRCoder for the QR matrix, then SixLabors.ImageSharp to compose the full branded canvas: QR matrix, white circle with lime checkmark logo overlay, "foundit.app" brand text (Fraunces 700, white), "LOST . FOUND . RETURNED" tagline (DM Sans, grey), optional family member name (DM Sans, white) separated by a grey divider. Canvas is 600px wide with dynamic height.

**PrintAssetService** — Generates print-ready PDFs using QuestPDF. Reads [[Print Templates|template configuration]] for dimensions (mm), bleed, and content flags, then composes the branded QR image into the PDF layout. Supports individual template PDF and bulk ZIP generation.

**ScanEventService** — Read-only service for the dashboard API. Provides: list by item, list by tag, mark as read, unread count. All queries enforce account ownership.

**ItemScanEventsController** and **TagScanEventsController** — Two separate controllers for accessing scan events by item ID or tag ID respectively.

**Finder Pages (Item.cshtml, Report.cshtml, Thanks.cshtml)** — Razor Pages in the Finder application that handle the public-facing scan and report flow. The Item page creates Scan events; the Report page creates Report events with finder-submitted data.

## Key Decisions and Reasoning

**NanoID over UUID for public identifiers.** NanoIDs are 21 characters versus UUID's 36, producing shorter and cleaner QR code URLs. At 124 bits of entropy, collision resistance is equivalent to UUID for practical purposes. The URL-safe alphabet means no percent-encoding is needed in URLs.

**1:1 Tag-Item relationship.** Each tag maps to exactly one item, enforced by a unique constraint on the ItemId column. This simplifies the mental model for parents — one sticker equals one item. If an item needs a new sticker, a new tag is created (consuming a credit) and the old tag is deactivated.

**Credits as the gating mechanism.** Item creation is free and unlimited. Tag creation (which activates an item for scanning) costs a credit. This lets users set up items at their own pace before committing credits. See [[Authentication|Account]] for credit allocation.

**QR stored on disk and also generated dynamically.** The initial QR (plain, no branding) is generated at tag creation and stored via IFileStorageService. The branded QR (with logo, text, family name) is generated on-demand by `GetQrCodeAsync` using BrandedQrService, because it needs to reflect current item data (e.g., the family member's display name may change).

**Transaction for tag creation.** Credit decrement, item status change, and tag creation are wrapped in a database transaction. All three must succeed or all roll back.

**Scan events created in the Finder app, not the API.** The Finder application directly writes to the database rather than calling the API. This avoids authentication complexity (finders are anonymous) and reduces latency for the public-facing page.

**SET NULL on Item delete for Tags.** When an item is deleted, the tag's ItemId is set to null rather than cascading the delete. The tag record persists — it can be re-associated or simply exists as a deactivated record.

**CASCADE delete on ScanEvents when Tag is deleted.** Scan events have no independent value without their parent tag.

## Known Tech Debt

- Transfer is half-implemented: the initiate endpoint reassigns AccountId immediately but there is no accept/reject flow. The TransferredAt timestamp is set but there is no pending state or confirmation from the target account.
- Brand parameters for QR generation (colours, fonts, logo geometry) are hardcoded in BrandedQrService. These should be read from the Brand Config Tool configuration to keep visual output in sync with brand changes.
- No purchased credit system exists yet. Accounts receive 5 free credits on registration and there is no mechanism to acquire more. See [[Credit System and Cart]] for planned commerce.
- QR image format is PNG only. SVG would be better for print scalability but QRCoder's PNG output was simpler to implement initially.
- The opaque ID is not validated against a character whitelist on the Finder page URL — any string is attempted as a database lookup, which is safe but wasteful for garbage input.
- Finder photo upload uses local disk storage (`uploads/finder-photos/`) with a TODO to migrate to IFileStorageService/S3.
- GeoCity and GeoCountry fields exist on ScanEvent but are never populated — only raw latitude/longitude are captured from the browser. Reverse geocoding is not implemented.
- The `Message` field on ScanEvent is defined in the entity but is never populated by either the Item page or the Report page.

> [!question] Claude: Intent unclear — ScanEvent.Message field
> The `Message` property exists on the ScanEvent entity but is never set by any code path (neither the Finder Item page nor the Report page). It is unclear whether this was intended for a future "leave a message" feature on the Finder page, or if it is simply unused.

> [!question] Claude: Intent unclear — Transfer changes AccountId immediately
> The `InitiateTransferAsync` method immediately reassigns `tag.AccountId` to the target account. The method name suggests an "initiate" step of a two-step flow, and the `TransferredAt` timestamp implies the transfer happened. But there is no accept/reject mechanism — the transfer is instant and irreversible. It is unclear whether the intent is a one-step transfer (misnamed) or a two-step flow where the accept side is not yet built.
