# Scan Events and Activity

## Table of Contents

- [What It Does](#what-it-does)
- [Who Uses It and When](#who-uses-it-and-when)
- [Business Rules and Logic](#business-rules-and-logic)
- [Inputs, Outputs, and Validation](#inputs-outputs-and-validation)
- [Edge Cases and Error States](#edge-cases-and-error-states)
- [Dependencies](#dependencies)
- [Gaps and Conflicts](#gaps-and-conflicts)

---

## What It Does

[Back to top](#table-of-contents)

Tracks every interaction between finders and tagged items. Each QR code scan and each found-item report creates a scan event. These events form the activity feed visible to item owners on the [[Dashboard]], showing when, where, and by whom their items were scanned or reported found.

---

## Who Uses It and When

[Back to top](#table-of-contents)

- **Finders** implicitly create Scan-type events by loading the [[Finder Page]] (`/item/{opaqueId}`)
- **Finders** create Report-type events by submitting the found-item form (`/item/{opaqueId}/report`) with location details, optional contact info, optional GPS coordinates, and an optional photo
- **Item owners** view the activity feed in the [[Dashboard]] item modal's "Activity" tab
- **Item owners** see unread scan count and "new" indicators on [[Dashboard]] item cards
- **Item owners** implicitly mark all events as read when they open an item modal
- **The system** creates [[Notifications]] alongside each scan event (Scan notification or Report notification)

---

## Business Rules and Logic

[Back to top](#table-of-contents)

### Event Types

- **Scan**: created automatically when someone loads the finder page for an item. Passive -- just viewing. Records only timestamp and IP address.
- **Report**: created when someone submits the found-item form. Active -- the finder is providing information to help reunite the item. Records location text (required), finder name, finder contact, GPS coordinates, photo, and message.

### Read/Unread State

- New events are **unread** by default (`IsRead = false`)
- All events for an item are marked as read in a single batch when the owner opens the item modal on the [[Dashboard]]
- There is no way to mark individual events as read/unread
- There is no way to mark events as unread again once read
- Unread event count drives the "Attention" filter on the [[Dashboard]] (`UnreadScanCount > 0` OR item status is Lost)

### Activity Feed Display

- Events are displayed chronologically (newest first) in the item modal's "Activity" tab
- Summary line shows total scan count and report count separately (e.g., "12 scans . 2 reports")
- Scans show an eye icon and the text "Item scanned -- no report submitted"
- Reports show a speech bubble icon and the text "Someone submitted a found report for this item"
- Report events additionally display: location text, finder contact (if provided), message (if provided, shown in italics)
- Each event shows a timestamp (`dd MMM yyyy, HH:mm` format) and geo location (city, country) if available
- Unread events have visual distinction (highlighted styling)

### Item Card Indicators

- Active/Lost item cards show a scan count overlay (eye icon + count)
- When unread events exist, the overlay shows "N . M new" format
- An unread dot indicator (green) appears on items with unread events
- Items with unread events are classified as "Needs Attention" alongside Lost items

### Rate Limiting

- Finder page loads are rate-limited to 30 requests per minute per client
- Report form submissions are rate-limited to 5 per minute per client

---

## Inputs, Outputs, and Validation

[Back to top](#table-of-contents)

### Scan Event Creation (Finder Page Load)

- **Input**: QR code opaque ID (URL path parameter)
- **Output**: Page renders with item details; scan event written to database in background
- **Validation**: Tag must exist and be Active. Account must not be Deleted.

### Report Submission (Finder Report Form)

- **Input**: Location text (required), finder name (optional), finder contact (optional), finder photo (optional, max 10 MB, allowed: .jpg, .jpeg, .png, .webp, .heic), GPS latitude/longitude (optional, from browser geolocation)
- **Output**: Redirect to Thanks page with location summary in TempData
- **Validation**: Location text must not be empty (server-side check). Photo extension must be in allowed set and under 10 MB (silent rejection if invalid).

### List Events by Item

- **Input**: Item ID (path), authenticated user's account ID (JWT)
- **Output**: `ScanEventDto[]` ordered by CreatedAt descending
- **Validation**: Item must exist, belong to the authenticated account, and have an associated tag. Returns empty list otherwise.

### List Events by Tag

- **Input**: Tag ID (path), authenticated user's account ID (JWT)
- **Output**: `ScanEventDto[]` ordered by CreatedAt descending
- **Validation**: Tag must exist and belong to the authenticated account. Returns empty list otherwise.

### Mark Events as Read

- **Input**: Item ID (path), authenticated user's account ID (JWT)
- **Output**: 204 No Content
- **Validation**: Item must exist and belong to the authenticated account. Silent no-op otherwise.

### Unread Count

- **Input**: Item ID (path), authenticated user's account ID (JWT)
- **Output**: Integer count of unread events
- **Validation**: Same ownership check. Returns 0 if item has no tag.

---

## Edge Cases and Error States

[Back to top](#table-of-contents)

- **Item without a tag**: No scan events can exist (events belong to tags). API returns empty list. Item cards do not show scan overlay for Draft items.
- **Deactivated tag**: The Finder page only looks up Active tags. Scanning a deactivated tag's QR code shows "Tag not recognised" and no scan event is created.
- **Deleted account**: The Finder page checks `Account.Status == Deleted` and shows "Account Inactive" without creating a scan event.
- **Scan event write failure**: On the Finder Item page, database save errors are caught and logged. The page still renders -- the finder sees item details even if the audit event was not recorded. On the Report page, there is no such try/catch -- a database failure surfaces as a server error.
- **Invalid finder photo**: Unsupported extension or oversized file is silently ignored. The scan event is created without a photo URL. No error message is shown to the finder.
- **Rate limit exceeded**: Returns HTTP 429 Too Many Requests. The Finder pages do not have custom 429 handling -- the default ASP.NET response is shown.
- **Concurrent mark-read**: `ExecuteUpdateAsync` is an atomic SQL UPDATE. Multiple concurrent calls are safe -- the second call simply updates zero rows.

---

## Dependencies

[Back to top](#table-of-contents)

- [[Finder Page]] -- creates Scan and Report events directly via `AppDbContext`
- [[Tags and QR Codes]] -- events are linked to tags via FK; cascade delete means tag removal deletes all events
- [[Items]] -- accessed indirectly through tags; `ScanCount` and `UnreadScanCount` are computed on the `ItemDto`
- [[Dashboard]] -- activity feed in item modal, scan count overlay on item cards, "Attention" filter
- [[Notifications]] -- Scan and Report notifications are co-created in the same database transaction as scan events
- [[Authentication]] -- ownership validation on all API read/write operations

---

## Gaps and Conflicts

[Back to top](#table-of-contents)

> [!question] Claude: IP geolocation is specified but not implemented
> DESIGN.md and REQUIREMENTS.md (NOTIF-01) specify scan event logging includes "timestamp, IP-based geolocation." The code stores the IP address but does not resolve it to city/country. The `GeoCity` and `GeoCountry` fields exist on the entity but are always null for Scan events. GPS coordinates are only populated from client-side geolocation on Report submissions.

> [!question] Claude: IP address retention policy is specified but not enforced
> DESIGN.md specifies a 90-day retention policy for IP address data. No background job, scheduled task, or retention mechanism exists in the code. IP addresses are stored indefinitely.

> [!question] Claude: Cascade delete may conflict with audit trail intent
> Scan events cascade-delete when their parent tag is removed. If the intent is to preserve an immutable audit trail, this contradicts the cascade delete configuration. Tag deactivation (status change) preserves events, but tag deletion (via item hard-delete) destroys them permanently.

> [!review] Claude: No test coverage for scan event flows
> Scan event tests are listed as a known gap in TestStrategy.md. There are no unit tests for `ScanEventService`, no integration tests for the controllers, and no tests for the Finder page scan event creation logic.

> [!review] Claude: Report photo storage is not production-ready
> Finder photos are saved to the local filesystem (`uploads/finder-photos/`). A `TODO` comment references migration to `IFileStorageService` for S3 storage. This will not work in a containerised or multi-instance deployment.
