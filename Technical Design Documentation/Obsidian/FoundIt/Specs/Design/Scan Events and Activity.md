# Scan Events and Activity -- Design

[Back to Design Specs](.)

---

## Table of Contents

- [Technical Approach](#technical-approach)
- [Data Model](#data-model)
- [API Contracts](#api-contracts)
- [Scan Event Creation](#scan-event-creation)
- [Component Structure](#component-structure)
- [Key Decisions and Reasoning](#key-decisions-and-reasoning)
- [Known Tech Debt](#known-tech-debt)

---

## Technical Approach

[Back to top](#table-of-contents)

Scan events are append-only log entries linked to [[Tags and QR Codes|tags]]. They serve a dual purpose: a security audit trail (who scanned what, when, from where) and a user-facing activity feed displayed in the [[Dashboard]] item modal.

Every time someone loads the [[Finder Page]], a `Scan`-type event is recorded directly by the Finder app's Razor Page code-behind. If that person navigates to the report page and submits the "I Found This" form, a `Report`-type event is created with the finder's contact details, location text, optional GPS coordinates, and optional photo. Both event types also generate a [[Notifications|Notification]] for the item owner.

Two API controllers provide read access to the same underlying data through different access patterns -- one scoped by item ID, one scoped by tag ID. Both enforce ownership validation via the JWT `sub`/`NameIdentifier` claim. The Finder app writes scan events directly via `AppDbContext` (no API call) since it shares the same database.

---

## Data Model

[Back to top](#table-of-contents)

![[Diagrams/scan-events-context.svg]]

### ScanEvent Entity

| Field | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| TagId | Guid | FK to [[Tags and QR Codes\|Tag]], indexed, cascade delete |
| Type | ScanEventType enum | Required, stored as string |
| IpAddress | string? | Max 45 chars (IPv6 length) |
| GeoLatitude | decimal(9,6)? | GPS latitude from finder device |
| GeoLongitude | decimal(9,6)? | GPS longitude from finder device |
| GeoCity | string(100)? | Intended for IP geolocation -- not yet populated |
| GeoCountry | string(100)? | Intended for IP geolocation -- not yet populated |
| LocationText | string? | Free-text location from finder (Report only) |
| FinderName | string(100)? | Finder's self-reported name (Report only) |
| FinderContact | string(255)? | Finder's phone or email (Report only) |
| FinderPhotoUrl | string(500)? | Relative path to uploaded photo (Report only) |
| Message | string? | Free-text message from finder (Report only) |
| IsRead | bool | Default false |
| CreatedAt | DateTime | Default `CURRENT_TIMESTAMP` |

### Enums

**ScanEventType**: `Scan`, `Report`

### Relationships

- ScanEvent belongs to one [[Tags and QR Codes|Tag]] (many events per tag, cascade delete)
- Through the tag, a ScanEvent is indirectly associated with one [[Items|Item]] and one [[Authentication|Account]]
- Tag has a `List<ScanEvent> ScanEvents` navigation property for eager loading in queries (used by `ItemService.MapToDto` to compute `ScanCount` and `UnreadScanCount`)

---

## API Contracts

[Back to top](#table-of-contents)

### ItemScanEventsController (`v1/items/{itemId}/scan-events`)

All endpoints require authentication. Ownership is enforced by joining through Item to verify AccountId matches the JWT claim.

**GET /v1/items/{itemId}/scan-events** -- Returns `ScanEventDto[]` for the item's associated tag, ordered by CreatedAt descending. The service first resolves the item's tag ID via a single query that also validates ownership. Returns an empty list if the item has no tag or does not exist (no 404).

**POST /v1/items/{itemId}/scan-events/mark-read** -- Batch marks ALL unread scan events for the item's tag as read. Uses `ExecuteUpdateAsync` for a single SQL UPDATE (no entity loading). Returns 204 No Content. Silently no-ops if item has no tag or does not exist.

### TagScanEventsController (`v1/tags/{tagId}/scan-events`)

**GET /v1/tags/{tagId}/scan-events** -- Returns `ScanEventDto[]` for the tag directly, ordered by CreatedAt descending. Validates tag ownership via AccountId. Returns an empty list if the tag does not exist or is not owned by the authenticated user (no 404).

### DTOs

**ScanEventDto**: Id, Type (string), IpAddress, GeoCity, GeoCountry, GeoLatitude, GeoLongitude, LocationText, FinderName, FinderContact, FinderPhotoUrl, Message, IsRead, CreatedAt. All properties use `init` accessors.

### Derived Fields on ItemDto

The [[Items|ItemService]] `MapToDto` method computes two aggregate fields from scan events:

- **ScanCount** -- `i.Tag?.ScanEvents.Count ?? 0` -- total events of all types for the item's tag
- **UnreadScanCount** -- `i.Tag?.ScanEvents.Count(e => !e.IsRead) ?? 0` -- unread events only

These are used by [[Dashboard|ItemCard]] for the scan count overlay and the "Attention" filter.

---

## Scan Event Creation

[Back to top](#table-of-contents)

Scan events are created by the Finder app (Razor Pages), not by the API. The Finder app shares `AppDbContext` with the API and writes directly to the database.

### Scan-Type Event (Item Page)

Created in `ItemModel.OnGetAsync` when a finder loads `/item/{opaqueId}`:

1. Looks up the tag by `OpaqueId` where `Status == TagStatus.Active`, with includes for Item, Photos, FamilyMember, Categories, and Account
2. If tag not found, sets `IsInvalidTag = true` and renders the "Tag not recognised" view
3. If account is deleted (`AccountStatus.Deleted`), sets `IsAccountDeleted = true` and renders the "Account inactive" view
4. Creates a `ScanEvent` with `Type = ScanEventType.Scan`, the remote IP address, and the tag ID
5. Creates a `Notification` with `Type = NotificationType.Scan`, title "Item scanned: {name}", body "Your item's QR code was just scanned."
6. Saves both in a single `SaveChangesAsync` call
7. Scan event creation is wrapped in a try/catch -- if it fails, the page still renders (non-blocking)
8. The `[IgnoreAntiforgeryToken]` attribute is applied because the page is public-facing and does not use forms

### Report-Type Event (Report Page)

Created in `ReportModel.OnPostAsync` when a finder submits the found-item form at `/item/{opaqueId}/report`:

1. Validates `LocationText` is not empty (required field -- returns the form with a model error if blank)
2. Looks up the tag by `OpaqueId` (active tags only)
3. If a photo is uploaded (`FinderPhoto`), saves it to `uploads/finder-photos/` with a GUID filename. Validates extension (.jpg, .jpeg, .png, .webp, .heic) and enforces a 10 MB size limit. Invalid files are silently ignored (no error returned).
4. Creates a `ScanEvent` with `Type = ScanEventType.Report`, capturing: IP address, location text, finder name, finder contact, finder photo URL, GPS coordinates (latitude/longitude from client-side geolocation)
5. Creates a `Notification` with `Type = NotificationType.Report`, title "Found report: {name}", body includes finder name (if provided) and location text
6. Saves both, then redirects to `/Thanks` with the opaque ID. Location text and finder name are passed via `TempData`.
7. The Report page uses the `[EnableRateLimiting("finder-submit")]` policy (5 submissions per minute)

### Rate Limiting

Both Finder pages use fixed-window rate limiters configured in `Program.cs`:

- **finder-page**: 30 requests per minute (applied to Item page GET, Report page GET, Thanks page)
- **finder-submit**: 5 requests per minute (applied to Report page POST only)

---

## Component Structure

[Back to top](#table-of-contents)

**ItemScanEventsController** -- REST controller at `v1/items/{itemId}/scan-events`. Provides item-scoped read access and batch mark-read. Delegates to `IScanEventService`.

**TagScanEventsController** -- REST controller at `v1/tags/{tagId}/scan-events`. Provides tag-scoped read access. Delegates to `IScanEventService`.

**IScanEventService / ScanEventService** -- Shared service layer. Methods: `GetByItemAsync` (resolves tag ID from item with ownership check), `GetByTagAsync` (direct tag lookup with ownership check), `MarkAsReadAsync` (batch update via `ExecuteUpdateAsync`), `GetUnreadCountByItemAsync` (count query). All queries use `AsNoTracking`. DTO projection happens in-query via `Select`.

**ScanEventConfiguration** -- EF Core `IEntityTypeConfiguration<ScanEvent>`. Maps to `scan_events` table. Configures Type as string conversion, precision on geo fields, max lengths on string fields, default values for IsRead and CreatedAt. Defines index on TagId. Configures cascade delete from Tag.

**ItemModel (Finder)** -- Razor Page code-behind for `/item/{opaqueId}`. Creates Scan-type events and Scan-type notifications on every page load.

**ReportModel (Finder)** -- Razor Page code-behind for `/item/{opaqueId}/report`. Creates Report-type events and Report-type notifications on form submission. Handles photo upload to local filesystem.

**ThanksModel (Finder)** -- Razor Page for the post-submission confirmation. Reads location text and finder name from `TempData` set by the Report page redirect.

**ItemModal.razor (Dashboard)** -- Displays scan events in the "Activity" tab. Loads events via `GET /v1/items/{id}/scan-events` in parallel with item data on modal open. Sorts events by `CreatedAt` descending client-side. Displays event type (Scan vs Report) with distinct icons: eye icon for scans, speech bubble for reports. Shows location text, finder contact, and message for report events. Unread events receive visual distinction. Auto-marks all events as read on modal open via `POST mark-read`. Exposes a `[JSInvokable] ReloadActivity()` method for refreshing the feed after tag test scans.

**ItemDetailPanel.razor (Dashboard)** -- Older slide-out panel (partially superseded by ItemModal). Contains a similar activity feed with the same visual treatment and mark-read behaviour.

**ItemCard.razor (Dashboard)** -- Displays scan count overlay on each item card. Shows total count and "N new" indicator when `UnreadScanCount > 0`. Unread items show a green dot indicator. The `NeedsAttention` computed property combines `UnreadScanCount > 0 || IsLost` for the Attention filter.

**Dashboard.razor** -- The "Attention" filter uses `UnreadScanCount > 0 || Status == Lost` to identify items requiring attention. Attention count is computed client-side from the full item list.

---

## Key Decisions and Reasoning

[Back to top](#table-of-contents)

**Append-only storage.** Scan events are never updated or deleted, with the sole exception of the IsRead flag. This preserves audit integrity -- the owner can always see the complete history of who interacted with their tag. Even if a tag is deactivated or its item deleted, the scan events cascade-delete with the tag (not orphaned).

**Direct database writes from the Finder app (no API call).** The Finder app shares `AppDbContext` and the same PostgreSQL database as the API. Creating scan events via an internal API call would add latency to every QR scan page load with no benefit, since the Finder is a server-side Razor Pages app (not a SPA calling a remote API). The trade-off is tighter coupling between Finder and database schema.

**Dual access patterns (item-scoped and tag-scoped).** Items are the user's mental model (parents think about "my child's backpack"), but tags are the technical anchor (scan events belong to tags because a tag is the physical thing being scanned). Both access paths exist so the API can serve whichever context the caller has. The Dashboard uses item-scoped access; tag-scoped exists for potential future admin or internal tooling.

**Batch mark-read per item, not per event.** Users review all activity for an item at once -- they open the modal, see what happened, and are done. Marking events individually would require N API calls for no practical benefit. The batch operation uses `ExecuteUpdateAsync` for a single SQL UPDATE without loading entities.

**Non-blocking scan event creation.** On the Finder Item page, scan event creation is wrapped in try/catch. If the database write fails, the page still renders. The finder's experience (seeing the item details) is prioritised over the owner's audit trail. The Report page does not have this fallback -- a failed report submission is surfaced to the finder.

**No pagination on event queries.** Scan events per item are expected to be low volume (tens to hundreds over a tag's lifetime). The full list is fetched and sorted client-side. If a tag goes viral (e.g., shared on social media while lost), this would need revisiting.

**Notification co-creation with scan events.** Both Scan and Report events create a [[Notifications|Notification]] in the same database transaction. This ensures the owner is always notified, but it tightly couples scan event creation to the notification system. If notifications are ever moved to an async queue, this coupling would need to be broken.

---

## Known Tech Debt

[Back to top](#table-of-contents)

> [!review] Claude: No IP geolocation service integrated
> The `GeoCity` and `GeoCountry` fields on `ScanEvent` exist but are always null. The DESIGN.md specifies enriching scan events with location data derived from the IP address, but no geolocation provider (e.g., MaxMind GeoLite2, ipinfo.io) has been integrated. GPS coordinates are only populated from client-side geolocation on Report submissions.

> [!review] Claude: No data retention or purge mechanism for IP addresses
> The DESIGN.md specifies a 90-day retention policy for IP address data (privacy requirement). IP addresses are currently stored indefinitely with no scheduled cleanup or anonymisation job.

> [!review] Claude: No pagination on event queries
> `GetScanEventsByTagIdAsync` fetches all events for a tag without pagination. For the expected low volume per item this is fine, but a frequently-scanned item (lost item shared on social media) could accumulate enough events to cause slow API responses and heavy Dashboard rendering.

> [!review] Claude: Scan event creation and querying have no test coverage
> There are no unit or integration tests covering `ScanEventService`, the scan event controllers, or the Finder page scan event creation logic. This is listed as a known gap in TestStrategy.md.

> [!review] Claude: Finder photo upload uses local filesystem
> `ReportModel.SaveFinderPhotoAsync` writes to `uploads/finder-photos/` on the local filesystem with a `TODO: Migrate to IFileStorageService when moving to S3 storage` comment. This will not work in a multi-instance deployment.

> [!review] Claude: Silent failure on invalid photo uploads
> If a finder uploads a photo with an unsupported extension or exceeding 10 MB, `SaveFinderPhotoAsync` returns null silently. The scan event is created without a photo URL and no validation error is shown to the finder. This is arguably correct (the report itself is more important than the photo), but means finders may not realise their photo was rejected.

> [!review] Claude: GetByItemAsync and GetByTagAsync return empty list instead of 404
> Both service methods return an empty list when the item/tag does not exist or is not owned by the authenticated user. This makes it impossible for the caller to distinguish "no events" from "item not found" or "access denied." The Dashboard does not surface this distinction, but it could mask bugs.

> [!question] Claude: Should scan events survive tag deactivation?
> Scan events cascade-delete with their tag (configured in `ScanEventConfiguration`). If a tag is deactivated and its item deleted, all scan history is permanently lost. The append-only design intent suggests history should be preserved, but the cascade delete on the FK contradicts this. Consider whether deactivated tags should soft-delete while preserving their scan event history.
