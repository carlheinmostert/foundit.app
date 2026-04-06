# Items -- Design

## Technical Approach

Items are the central domain entity in FoundIt. Each item represents a physical belonging registered by a parent or account holder. Items follow a state machine pattern with four states -- Draft, Active, Lost, Found -- driven by explicit API actions rather than automatic transitions. The Draft-to-Active transition is coupled to [[Tags and QR Codes|tag allocation]] and credit consumption; all other transitions are direct status changes via dedicated endpoints.

The API uses cursor-based pagination for the list endpoint. The cursor is an item ID; the server resolves the cursor item's pin state and creation timestamp to determine the page boundary. Sorting is always pinned-first, then by CreatedAt descending, with ID as tiebreaker.

All item operations are account-scoped -- the authenticated user's account ID is extracted from the JWT and used as a mandatory filter on every query.

## Data Model

![[Diagrams/items-context.svg]]

### Item Entity

| Field | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| AccountId | Guid | FK to [[Authentication\|Account]], indexed |
| FamilyMemberId | Guid? | FK to [[Family Members\|FamilyMember]], nullable, indexed |
| Name | string | Required, max 255 |
| Description | string? | |
| Status | ItemStatus enum | Required, stored as string, indexed |
| IsPinned | bool | Default false |
| RewardAmount | decimal(10,2)? | Precision 10, scale 2 |
| RewardCurrency | string(3)? | ISO currency code, max 3 chars |
| LostMessage | string? | Owner message displayed on finder page when item is lost |
| LostAt | DateTime? | Set when marked lost |
| FoundAt | DateTime? | Set when marked found |
| ShowNameOnTag | bool | Default true -- controls family member name on printed QR label |
| ShowSurnameOnTag | bool | Default false -- controls whether surname also appears on printed QR label |
| ShowNameOnFinder | bool | Default true -- controls family member name on [[Finder Page]] |
| CustomCtaText | string? | Custom call-to-action text for the finder page |
| LockedAt | DateTime? | **DEPRECATED** -- kept for EF Core DB compatibility (issue #8), marked `[Obsolete]`, unused in business logic |

> [!review] Claude: Drift — Three new fields added to Item entity since last spec sync (now documented above)
> Code added: `LostMessage` (string?, set when marking lost), `ShowSurnameOnTag` (bool, controls surname display on printed QR label), `CustomCtaText` (string?, custom CTA for finder page). Data model table, DTO, and request DTOs updated in this sync.
> File: `src/FoundIt.Shared/Models/Entities/Item.cs`
| CreatedAt | DateTime | Default `CURRENT_TIMESTAMP` |
| UpdatedAt | DateTime | Set on every mutation |

### ItemPhoto Entity

| Field | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| ItemId | Guid | FK to Item, cascade delete |
| Url | string | Required, relative path (prefixed with `/uploads/` in DTO mapping) |
| ThumbnailUrl | string? | Falls back to Url if null |
| SortOrder | int | Display ordering |
| CreatedAt | DateTime | |

### Category Entity

| Field | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| AccountId | Guid? | Null for system categories, FK for custom |
| ParentId | Guid? | Self-referencing FK for L1/L2 hierarchy |
| Name | string | Required |
| CreatedAt | DateTime | |

### ItemCategory Join Table

| Column | Type | Notes |
|---|---|---|
| ItemId | Guid | Composite PK, FK to Item, cascade delete |
| CategoryId | Guid | Composite PK, FK to Category, cascade delete |

Table name: `item_categories`. Configured as an EF Core implicit join entity (no C# class).

### Enums

**ItemStatus**: `Draft`, `Active`, `Lost`, `Found`

![[Diagrams/item-states.svg]]

### Relationships

- Item belongs to one [[Authentication|Account]] (many items per account)
- Item optionally belongs to one [[Family Members|FamilyMember]] (many items per member)
- Item has zero or one [[Tags and QR Codes|Tag]] (1:1, enforced by UNIQUE on Tag.ItemId)
- Item has many ItemPhotos (cascade delete)
- Item has many [[Categories]] via the `item_categories` join table (many-to-many in schema)

## API Contracts

### Items Controller (`v1/items`)

All endpoints require authentication. Ownership is enforced via the JWT `sub`/`NameIdentifier` claim mapped to AccountId.

**GET /v1/items** -- Query params: `status` (string, case-insensitive enum parse), `familyMemberId` (Guid), `categoryId` (Guid), `cursor` (Guid string -- item ID to start after), `limit` (int, default 20, clamped 1-100). Returns `ItemDto[]`. Sort order: IsPinned descending, CreatedAt descending, Id ascending (tiebreaker). Uses split queries and `AsNoTracking`.

**GET /v1/items/{id}** -- Returns full `ItemDto` with all includes, or 404 ProblemDetails.

**POST /v1/items** -- Body: `CreateItemRequest`. Creates item in Draft status. Assigns category via `CategoryId` (preferred) or legacy `CategoryIds` (obsolete fallback). Returns 201 with `ItemDto` via `CreatedAtAction` pointing to GetById.

**POST /v1/items/bulk** -- Body: `BulkCreateItemRequest` containing `Items: CreateItemRequest[]`. Pre-loads all referenced categories in a single query for efficiency. All items created as Draft. Returns 201 with `ItemDto[]`.

**PATCH /v1/items/{id}** -- Body: `UpdateItemRequest` (all fields optional). Partial update: only non-null fields are applied. Category update uses `CategoryId` (preferred) or legacy `CategoryIds`; clears existing categories before setting new ones. Returns 200 with updated `ItemDto` or 404.

**DELETE /v1/items/{id}** -- Hard delete. If item has a tag, deactivates the tag first (sets `TagStatus.Deactivated`). Removes item and cascade-deletes photos. Returns 204 or 404.

**POST /v1/items/{id}/pin** -- Sets `IsPinned = true`. Returns 204 or 404.

**DELETE /v1/items/{id}/pin** -- Sets `IsPinned = false`. Returns 204 or 404.

**POST /v1/items/{id}/lost** -- Body: optional `MarkAsLostRequest { LostMessage?, RewardAmount?, RewardCurrency? }`. Sets status to Lost, records `LostAt`, sets reward fields and lost message. Returns 200 with `ItemDto` or 404.

**POST /v1/items/{id}/found** -- No body. Sets status to Active (not Found), records `FoundAt`, clears `RewardAmount` and `RewardCurrency`. Returns 200 with `ItemDto` or 404.

**PATCH /v1/items/{id}/reward** -- Body: `UpdateRewardRequest { Amount (required), Currency (required) }`. Guards: item must be in Lost status or returns 400 via `InvalidOperationException`. Returns 200 with `ItemDto` or 404.

**PATCH /v1/items/{id}/reassign** -- Body: `ReassignRequest { FamilyMemberId? }`. Validates target family member belongs to the same account (if non-null) or returns 400. Passing null unassigns the member. Returns 200 with `ItemDto` or 404.

### DTOs

**ItemDto**: Id, Name, Description, Status (string), IsPinned, RewardAmount, RewardCurrency, LostMessage, LostAt, FoundAt, ShowNameOnTag, ShowSurnameOnTag, ShowNameOnFinder, CustomCtaText, FamilyMemberId, FamilyMemberDisplayName, CategoryId (primary -- prefers L2 over L1), CategoryName, ParentCategoryName, Categories (list of all category names), Photos (list of ItemPhotoDto), ScanCount (from tag's scan events), UnreadScanCount, TagId, TagOpaqueId, CreatedAt, UpdatedAt.

**ItemPhotoDto**: Id, Url (prefixed with `/uploads/`), ThumbnailUrl (prefixed, falls back to Url), SortOrder.

**CreateItemRequest**: Name (required, max 255), Description?, FamilyMemberId?, CategoryId?, CategoryIds (obsolete), ShowNameOnTag (default true), ShowSurnameOnTag (default false), ShowNameOnFinder (default true), CustomCtaText?.

**UpdateItemRequest**: Name? (max 255), Description?, FamilyMemberId?, CategoryId?, CategoryIds? (obsolete), ShowNameOnTag?, ShowSurnameOnTag?, ShowNameOnFinder?, CustomCtaText?.

**BulkCreateItemRequest**: Items (required, list of CreateItemRequest).

**ItemListRequest**: Status?, FamilyMemberId?, CategoryId?, Cursor?, Limit (default 20).

**MarkAsLostRequest** (inline in controller): LostMessage?, RewardAmount?, RewardCurrency?.

**UpdateRewardRequest** (inline in controller): Amount (required), Currency (required).

**ReassignRequest** (inline in controller): FamilyMemberId?.

## Component Structure

**ItemsController** -- REST controller at `v1/items`. All endpoints extract AccountId from JWT claims (`NameIdentifier` or `sub`). Uses ProblemDetails for error responses.

**IItemService / ItemService** -- Business logic layer. Handles all CRUD, ownership validation, status transitions, DTO mapping, and cursor-based pagination. Category preference logic: when mapping to DTO, the "primary" category prefers an L2 child (has ParentId) over an L1 parent, and resolves the parent's name for display.

**ItemConfiguration** -- EF Core `IEntityTypeConfiguration<Item>`. Maps to `items` table. Configures Name max-length, Status as string conversion, RewardAmount precision, default values for privacy toggles and CreatedAt. Defines indexes on AccountId, Status, FamilyMemberId. Configures the many-to-many Category relationship via the `item_categories` join table with cascade deletes on both sides.

**Dashboard.razor** -- Main item grid. Loads items, system categories, and family members in parallel on init. Client-side filtering by status (All, Attention, Active, Lost, Draft), family member, and L1 category (with automatic L2 child inclusion). "Attention" filter: items where `UnreadScanCount > 0` OR status is Lost. Auto-selects Attention filter on load if any items qualify. Client-side sort: pinned first, then by UpdatedAt descending. Status filter chips show live counts. "Add item" triggered from MainLayout cascading parameter -- creates a default item with "My Stuff" category and first family member, then navigates to `/items/{id}`.

> [!review] Claude: Drift — ItemModal replaced by ItemPage/ItemForm with sub-routes
> The full-page modal overlay (`ItemModal.razor`) has been replaced by a dedicated page (`ItemPage.razor` at `/items/new` and `/items/{id}`) with an embedded `ItemForm.razor` component following the [[Entity Standard Form Pattern]]. Activity and Print Preview tabs are now sub-route pages (`/items/{id}/activities` and `/items/{id}/preview`) with a `RelationshipNav` component.
> File: `src/FoundIt.Web/Components/Pages/ItemPage.razor`

**ItemPage.razor** -- Dedicated page at `/items/new` (create) and `/items/{ItemIdStr}` (edit). Manages new-item creation (POST with defaults, redirect to edit URL), breadcrumb-as-header with status badge, and abandonment cleanup. Embeds `ItemForm.razor` for the form content.

**ItemForm.razor** -- Reusable form component for viewing and editing items. Action bar with Mark Lost/Found, Pin, Reassign, Transfer, Allocate Tag (draft only), Delete. Relationship Navigator with Details/Activities/Print Preview tabs. Inline editing for name, description, family member, category, privacy toggles (ShowNameOnTag, ShowSurnameOnTag, ShowNameOnFinder, CustomCtaText). Auto-save with 1500ms debounce for text fields, immediate save for dropdowns/toggles. Inline toast notifications. Inline delete confirmation.

**ItemActivitiesPage.razor** -- Sub-route page at `/items/{id}/activities`. Displays chronological scan event feed with type icons, location, contact details, read/unread state, and mark-all-read functionality.

**ItemTagPreview.razor** -- Sub-route page at `/items/{id}/preview`. QR code preview, tag URL, download buttons, print template carousel.

**AddItemPanel.razor** -- (Deprecated) Slide-out panel for creating new items. Superseded by ItemPage auto-create flow.

**ItemDetailPanel.razor** -- (Deprecated) Older slide-out detail panel. Superseded by ItemPage/ItemForm.

**ItemCard.razor** -- Compact card for grid display. Shows category icon with L1/family-member composite label, item name, status badge (colour-coded: red for Lost, transparent for Draft), reward pill, scan count overlay with unread indicator, and unread dot. Draft cards show "Allocate QR tag credit" button; Active cards show "Order Prints" button. User photos are gated behind a `EnableUserPhotos` feature flag.

## Key Decisions and Reasoning

**Cursor-based pagination over offset-based.** The cursor resolves pin state and creation timestamp to handle the compound sort (pinned first, then chronological). This is more efficient for large datasets and immune to item insertion/deletion between pages.

**Pinned items first.** Gives owners explicit control over which items appear at the top of the grid regardless of creation or update date.

**Inline reward on Item entity rather than a separate Reward table.** Rewards are transient (only meaningful while lost) and tightly coupled to item state. A separate table would add join complexity for a simple two-field use case. Reward is cleared when marked found.

**Hard delete for items.** Unlike [[Authentication|accounts]], items do not have external physical references that persist. The associated [[Tags and QR Codes|tag]] is deactivated (not deleted) before the item is removed, so QR scans show "Tag not recognised" rather than a broken page.

**Draft status as default.** Items start as Drafts to allow setup ([[Photos]], [[Categories]], description) before committing a credit to activate. This separates the item definition workflow from the credit-spending decision. See [[Tags and QR Codes]] for activation and credit allocation.

**"Found" sets status to Active, not Found.** Despite the ItemStatus enum having a `Found` value, `MarkAsFoundAsync` sets the status to `Active`. The `FoundAt` timestamp is recorded but the item returns to the Active lifecycle state. The `Found` enum value is unused in practice.

**Category preference: L2 over L1 for primary display.** When an item has categories, the DTO mapper selects the most specific (child) category as the "primary" for display. The parent L1 category name is resolved separately for the card label.

**CategoryId vs CategoryIds migration.** The API supports both a new `CategoryId` (single Guid, preferred) and a legacy `CategoryIds` (list, marked `[Obsolete]`). The single-select approach matches the UI, which only allows one category per item. The old list property is preserved for backward compatibility.

## Known Tech Debt

> [!review] Claude: LockedAt is a deprecated column
> The `LockedAt` property on Item is marked `[Obsolete]` with a comment referencing an EF Core .NET 10 preview bug (issue #8). It exists solely for database schema compatibility. Should be removed via migration when .NET 10 stabilizes.

> [!review] Claude: "Attention" filter is client-side only
> The Dashboard "Attention" filter (Lost OR unread scan activity) is computed client-side from the full item list. The API does not support an `attention` status filter. At scale, this means fetching all items to compute attention counts, which will not perform well for accounts with hundreds of items.

> [!review] Claude: Many-to-many in schema, single-select in UI
> The `item_categories` join table and EF configuration support many-to-many Item-Category relationships. However, the UI only allows one category per item, and the new `CategoryId` API field is singular. The `CategoryIds` field is marked obsolete. The schema is over-provisioned for current usage but would support future multi-category assignment without migration.

> [!review] Claude: No status transition guards
> `MarkAsLostAsync` sets status to Lost unconditionally -- it does not check that the item is currently Active. A Draft item could be marked Lost, and a Found/Active item could be marked Lost again without restriction. Similarly, `MarkAsFoundAsync` does not validate the item is currently Lost. Only `UpdateRewardAsync` has a guard (requires Lost status).

> [!review] Claude: MarkAsFound sets status to Active, not Found
> The `ItemStatus.Found` enum value exists but is never assigned by any code path. `MarkAsFoundAsync` sets `Status = ItemStatus.Active`. The Found state in the enum is effectively dead code. It is unclear whether the intent is for Found to be a transient display state (the FoundAt timestamp serves that purpose) or if the enum value should be used and then auto-transition to Active.

> [!review] Claude: Dashboard sorts by UpdatedAt but API sorts by CreatedAt
> The API list endpoint sorts items by `IsPinned desc, CreatedAt desc, Id asc`. The Dashboard.razor `FilteredItems` property sorts by `IsPinned desc, UpdatedAt desc`. This means the client-side sort order diverges from the server sort after any item is modified, which could cause visual inconsistency with paginated data.

> [!review] Claude: BulkCreate uses legacy CategoryIds only
> `BulkCreateAsync` only processes the legacy `CategoryIds` list property, not the new `CategoryId` singular property. Items created via bulk will not pick up a single CategoryId.

> [!review] Claude: Photo URL prefix is hardcoded
> `MapToDto` prepends `/uploads/` to photo URLs. `ItemCard.razor` has a hardcoded `http://localhost:5100` fallback for photo URLs that do not start with `http`. Neither pattern is production-ready.
