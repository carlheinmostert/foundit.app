# Items — Design

## Technical Approach

Items are the central domain entity. They follow a state machine pattern (Draft, Active, Lost, Found) driven by explicit API actions rather than automatic transitions. The API uses cursor-based pagination for the list endpoint to support large collections efficiently.

## Data Model

- **Item**: Id (Guid), AccountId (Guid FK), FamilyMemberId (Guid FK nullable), Name (string), Description (string nullable), Status (enum: Draft/Active/Lost/Found), IsPinned (bool), RewardAmount (decimal nullable), RewardCurrency (string nullable), LostAt (DateTime nullable), FoundAt (DateTime nullable), ShowNameOnTag (bool, default true), ShowNameOnFinder (bool, default true), LockedAt (DateTime nullable, DEPRECATED — kept for EF Core compatibility), CreatedAt, UpdatedAt.
- **Relationships**: Item belongs to [[Authentication|Account]], optionally to [[Family Members|FamilyMember]], has one [[Tags and QR Codes|Tag]], has many [[Photos|ItemPhotos]], has many [[Categories]] (via join table).

## API Contracts

- **GET /v1/items** — query params: status, familyMemberId, categoryId, cursor. Returns paginated list of ItemDto. Sorting: pinned first, then CreatedAt descending. Cursor is an item ID.
- **GET /v1/items/{id}** — returns ItemDto with full details or 404.
- **POST /v1/items** — CreateItemRequest (name required max 255, description, familyMemberId, categoryId, privacy toggles). Returns 201 in Draft status.
- **POST /v1/items/bulk** — BulkCreateItemRequest. Returns 201 with list of created items.
- **PATCH /v1/items/{id}** — partial update. Returns 200.
- **DELETE /v1/items/{id}** — hard delete. Returns 204.
- **POST /v1/items/{id}/pin** and **DELETE /v1/items/{id}/pin** — toggle pin. Returns 204.
- **POST /v1/items/{id}/lost** — optional RewardAmount/Currency. Returns 200, sets Lost status.
- **POST /v1/items/{id}/found** — returns 200, sets Found status.
- **PATCH /v1/items/{id}/reward** — required amount/currency. Returns 200.
- **PATCH /v1/items/{id}/reassign** — familyMemberId (nullable). Returns 200.

## Component Structure

- **ItemsController**: REST endpoints with account-scoped authorization.
- **ItemService**: business logic including ownership validation, status transitions, DTO mapping.
- **ItemDto**: flattened view including [[Tags and QR Codes|tag]] info, [[Photos|photo]] URLs, [[Categories|category]] names, scan counts, unread counts.
- **Dashboard.razor**: item grid with filtering.
- **ItemModal.razor**: detail view/edit with tabs for activity and print preview.
- **AddItemPanel.razor**: creation form with credit allocation.
- **ItemCard.razor**: compact card for grid display.

## Key Decisions and Reasoning

- **Cursor-based pagination** over offset-based: more efficient for large datasets and immune to item insertion/deletion between pages.
- **Pinned items first**: gives owners control over which items appear at the top of their grid regardless of creation date.
- **Inline reward on Item entity** rather than a separate Reward table: rewards are transient (only while lost) and tightly coupled to item state — a separate table would add join complexity for a simple use case.
- **Hard delete for items**: unlike [[Authentication|accounts]], items do not have external physical references that persist. [[Tags]] are deactivated when items are deleted.
- **Draft status as default**: items start as drafts to allow setup ([[Photos]], [[Categories]], description) before committing a credit to activate. See [[Tags]] for activation and credit allocation.

## Known Tech Debt

- LockedAt property is a deprecated workaround for an EF Core .NET 10 preview bug (issue #8) — should be removed when .NET 10 stabilizes.
- The "Attention" filter logic (Lost OR unread activity) is computed client-side from the full item list rather than as a server-side query — will need optimization at scale.
- Item-category relationship is many-to-many in the database but the API treats it as single-select — the UI only allows one [[Categories|category]] per item.
- Status transition guards are incomplete — nothing prevents marking a Found item as Lost again, or marking a Draft item as Found.
