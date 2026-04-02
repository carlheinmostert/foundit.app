# Scan Events and Activity — Design

[Back to Design Specs](.)

---

## Table of Contents

- [Technical Approach](#technical-approach)
- [Data Model](#data-model)
- [API Contracts](#api-contracts)
- [Component Structure](#component-structure)
- [Key Decisions and Reasoning](#key-decisions-and-reasoning)
- [Known Tech Debt](#known-tech-debt)

---

## Technical Approach

[Back to top](#table-of-contents)

Scan events are append-only log entries linked to [[Tags and QR Codes|tags]]. They serve a dual purpose: a security audit trail (who scanned what, when, from where) and a user-facing activity feed displayed in the [[Dashboard]].

Every time someone scans a QR code on the [[Finder Page]], a Scan-type event is recorded. If that person submits the "I Found This" report form, a Report-type event is created with the finder's contact details, message, location, and optional photo.

Two API controllers provide access to the same underlying data through different access patterns — one scoped by item, one scoped by tag. Both enforce ownership validation to ensure users can only see events for their own items.

---

## Data Model

[Back to top](#table-of-contents)

**ScanEvent** entity:

- Id — Guid, primary key
- TagId — Guid, foreign key to [[Tags and QR Codes|Tag]]
- Type — enum: Scan, Report
- IpAddress — string, nullable, the scanner's IP address
- GeoLatitude — decimal, nullable, GPS latitude from the finder's device (Report type only)
- GeoLongitude — decimal, nullable, GPS longitude from the finder's device (Report type only)
- GeoCity — string, nullable, intended for IP-based geolocation (not yet populated)
- GeoCountry — string, nullable, intended for IP-based geolocation (not yet populated)
- LocationText — string, nullable, free-text location description from the finder
- FinderName — string, nullable, the finder's self-reported name (Report type only)
- FinderContact — string, nullable, phone or email provided by the finder (Report type only)
- FinderPhotoUrl — string, nullable, path to the uploaded photo file (Report type only)
- Message — string, nullable, free-text message from the finder (Report type only)
- IsRead — bool, default false, toggled by the item owner from the [[Dashboard]]
- CreatedAt — DateTime

**Relationships:**

- A ScanEvent belongs to one [[Tags and QR Codes|Tag]]
- Through the tag, a ScanEvent is indirectly associated with one Item and one Account

---

## API Contracts

[Back to top](#table-of-contents)

**GET /v1/items/{itemId}/scan-events** — Returns all scan events for the item's associated tag. The server validates that the authenticated user owns the item. Returns an empty list if no events exist.

**POST /v1/items/{itemId}/scan-events/mark-read** — Marks ALL scan events for the item as read (sets IsRead to true on every event for the item's tag). Returns 204 No Content. This is a batch operation — there is no endpoint to mark individual events.

**GET /v1/tags/{tagId}/scan-events** — Returns scan events for the specified tag directly. Same ownership validation applies. This endpoint exists as an alternative access path for contexts where the tag ID is known but the item ID is not.

---

## Component Structure

[Back to top](#table-of-contents)

**ItemScanEventsController** — REST controller providing item-scoped access to scan events. Routes are nested under /v1/items/{itemId}/scan-events.

**TagScanEventsController** — REST controller providing tag-scoped access. Routes are nested under /v1/tags/{tagId}/scan-events.

**ScanEventService** — Shared service layer used by both controllers. Handles queries (with ownership validation), read marking, and unread count calculations. Both controllers delegate to this service.

**Dashboard Activity Feed** — The [[Dashboard]] renders scan events chronologically within the Item Modal's activity tab. Events display with type-specific icons (eye icon for scans, flag icon for reports) and contextual information (IP-derived location for scans, finder details for reports). Unread events are visually distinguished.

---

## Key Decisions and Reasoning

[Back to top](#table-of-contents)

**Append-only storage.** Scan events are never updated or deleted, with the sole exception of the IsRead flag. This preserves audit integrity — the owner can always see the complete history of who interacted with their tag and when. Even if a tag is deactivated, its scan history remains.

**Dual access patterns (item-scoped and tag-scoped).** Items are the user's mental model: parents think about "my child's backpack," not "tag abc123." But tags are the technical anchor: scan events belong to tags, not items, because a tag is the physical thing being scanned. Both access paths exist so the API can serve whichever context the caller has available. The [[Dashboard]] typically uses item-scoped access; internal services may use tag-scoped access.

**Batch mark-read per item, not per event.** Users typically review all activity for an item at once — they open the item in the [[Dashboard]], see what happened, and are done. Marking events individually would require N API calls for N events, adding latency and complexity for no practical benefit.

**No pagination.** Scan events per item are expected to be low volume — tens to hundreds of events over the lifetime of a tag. A simple list without pagination is sufficient for MVP. If a tag is scanned thousands of times (viral scenario), this decision would need to be revisited.

---

## Known Tech Debt

[Back to top](#table-of-contents)

- No IP geolocation service is integrated. The GeoCity and GeoCountry fields on the ScanEvent entity exist but are always null. The DESIGN.md specifies enriching scan events with location data derived from the IP address, but no geolocation provider has been integrated.
- No data retention or purge mechanism for IP addresses. The DESIGN.md specifies a 90-day retention policy for IP address data (to comply with privacy requirements), but IP addresses are stored indefinitely with no scheduled cleanup.
- No pagination on event queries. For the expected low volume per item this is fine, but a frequently-scanned item (e.g., a lost item shared on social media) could accumulate enough events to cause slow API responses and heavy [[Dashboard]] rendering.
- Scan event creation and querying are a known testing gap. There are no unit or integration tests covering the ScanEventService or the scan event controllers.
