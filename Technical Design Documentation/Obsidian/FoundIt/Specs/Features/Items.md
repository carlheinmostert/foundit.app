# Items

## What It Does

Items are the core domain object -- each represents a physical belonging (e.g., a school bag, jacket, water bottle). Owners register items, describe them, assign them to [[Family Members|family members]] and [[Categories|categories]], upload [[Photos|photos]], and track their status through the lost-and-found lifecycle. An item starts as a Draft, becomes Active when a [[Tags and QR Codes|QR tag]] is allocated, can be marked Lost (with an optional financial reward), and returns to Active when marked Found.

## Who Uses It and When

- **Account holders** create items from the [[Dashboard]] (single or bulk), starting in Draft status
- **Account holders** edit item details: name, description, family member, category, privacy settings -- either in the add panel (pre-activation) or in the modal (post-creation)
- **Account holders** activate Draft items by allocating a [[Tags and QR Codes|QR tag]] credit from the Dashboard card or the item modal
- **Account holders** mark Active items as Lost (with optional reward in any currency)
- **Account holders** mark Lost items as Found (status returns to Active, reward is cleared)
- **Account holders** update the reward amount and currency while an item is Lost
- **Account holders** pin or unpin items to control their position at the top of the Dashboard grid
- **Account holders** reassign items to a different [[Family Members|family member]] or unassign them
- **Account holders** delete items (hard delete; tag is deactivated if present)
- **Finders** see item details on the [[Finder Page]] (name, description, photo, category, family member display name -- subject to privacy toggles)

## Business Rules and Logic

### Status Lifecycle
- Items start in **Draft** status when created
- A Draft item becomes **Active** when a [[Tags and QR Codes|QR tag]] is allocated (consumes 1 credit from the account)
- An Active item can be marked **Lost** (optional reward amount, currency, and lost message are recorded; LostAt timestamp is set)
- A Lost item can be marked **Found** (status resets to Active; FoundAt timestamp is set; reward amount and currency are cleared)
- The `ItemStatus.Found` enum value exists but is never assigned -- marking found sets the status to Active

> [!question] Claude: Is ItemStatus.Found intended as a persistent state?
> The enum defines `Found` but the code never assigns it. `MarkAsFoundAsync` sets status to `Active` and records a `FoundAt` timestamp. It is unclear whether Found was intended as a transient visible state that should appear briefly (e.g., for notifications) before reverting to Active, or if it is simply unused and the FoundAt timestamp serves the same purpose.

### Pinning
- Items can be **pinned** to appear first in the Dashboard grid
- Pinned items sort above unpinned items; within each group, items sort by date descending

### Privacy Toggles
- **ShowNameOnTag** (default true): controls whether the family member's display name appears on the printed QR label
- **ShowSurnameOnTag** (default false): controls whether the family member's surname also appears on the printed QR label
- **ShowNameOnFinder** (default true): controls whether the family member's display name appears on the [[Finder Page]] when someone scans the QR code
- **CustomCtaText** (optional): custom call-to-action text displayed on the finder page
- All toggles can be set at creation and updated later

> [!review] Claude: Drift — New privacy/display fields on Item
> Code added `ShowSurnameOnTag` (bool), `CustomCtaText` (string?), and `LostMessage` (string?) to the Item entity and DTOs. These were not in the previous spec.
> File: `src/FoundIt.Shared/Models/Entities/Item.cs`

### Ownership and Assignment
- Every item belongs to exactly one [[Authentication|Account]]
- Items can optionally be assigned to one [[Family Members|FamilyMember]]
- Reassignment validates the target family member belongs to the same account
- Passing null for family member ID unassigns the item

### Categories
- Items can have [[Categories]] via a many-to-many join table (`item_categories`)
- In practice, the UI and API treat this as single-select -- one category per item
- The API accepts a singular `CategoryId` (preferred) or a legacy `CategoryIds` list (obsolete)
- System categories (AccountId is null) and custom categories (AccountId matches the user's account) are both valid
- For display, the most specific category is preferred: an L2 child category is chosen over its L1 parent

### Photos
- Items can have up to 5 [[Photos|ItemPhotos]]
- Photos are uploaded separately from item creation (via a dedicated photo upload endpoint)
- Photos have a sort order for display sequencing
- Thumbnails are generated alongside full images; if no thumbnail exists, the full URL is used as fallback
- Photo upload in the add panel converts images client-side to JPEG at 1200x1200 max resolution
- User photos are gated behind an `EnableUserPhotos` feature flag; when disabled, category icons are shown instead

### Rewards
- A reward amount and currency can be set when marking an item as Lost
- The reward can be updated while the item remains Lost (requires both amount and currency)
- Attempting to update the reward on a non-Lost item returns 400
- When the item is marked Found, the reward is cleared (both amount and currency set to null)

### Bulk Creation
- Multiple items can be created at once via the bulk endpoint
- All bulk-created items start as Draft
- Categories are pre-loaded in a single query for efficiency

### Deletion
- Item deletion is a **hard delete** (item and cascade-deleted photos are removed from the database)
- If the item has an associated [[Tags and QR Codes|tag]], the tag is deactivated first (status set to `Deactivated`), so QR scans show "Tag not recognised"
- The credit used to activate the item is **not refunded** on deletion

## Inputs, Outputs, and Validation

- **Create**: name (required, max 255), description (optional), family member ID (optional), category ID (optional; legacy category IDs list also accepted), ShowNameOnTag (default true), ShowNameOnFinder (default true) -- returns item in Draft status with 201 Created
- **Bulk create**: array of create requests -- returns list of created items with 201 Created
- **Update**: any field can be partially updated (only non-null fields are applied); name max 255 -- returns updated item or 404
- **Delete**: hard delete -- returns 204 or 404
- **Mark lost**: optional lost message, reward amount, and currency -- sets status to Lost, records LostAt timestamp and lost message, returns updated item or 404
- **Mark found**: no input -- sets status to Active, records FoundAt, clears reward, returns updated item or 404
- **Pin / Unpin**: toggle pinned state -- returns 204 or 404
- **Reassign**: family member ID (required; null to unassign) -- validates member belongs to account, returns updated item or 404/400
- **Update reward**: amount (required), currency (required) -- must be in Lost status, returns updated item or 404/400
- **List**: filters by status (string), family member ID, category ID; cursor-based pagination (cursor = item Guid, limit 1-100, default 20); sorted pinned-first then by CreatedAt descending

## Edge Cases and Error States

- Marking a non-Lost item's reward for update returns 400 ("Reward can only be updated when the item is marked as lost")
- Reassigning to a family member that does not belong to the account returns 400 ("The specified family member does not exist")
- Deleting an item with an active tag: the tag is deactivated before deletion so QR scans gracefully fail
- Filtering by "Attention" status on the Dashboard shows items that are Lost OR have unread scan activity -- this is a client-side filter, not an API-supported status value
- Category assignment uses the most specific category (L2 preferred over L1 for primary display)
- An empty cursor or unparseable cursor string is silently ignored (returns first page)
- Status filter is case-insensitive; an unrecognised status string is silently ignored (no filter applied)
- The Dashboard auto-creates an item with a default name and category when the "Add" button is clicked, then opens the modal for editing -- this bypasses the AddItemPanel flow

> [!question] Claude: Can a Draft item be marked Lost?
> There is no status guard on `MarkAsLostAsync`. The code sets `Status = Lost` regardless of current status. It is unclear whether Draft-to-Lost is a valid transition or if a guard preventing it was omitted. The intended lifecycle suggests only Active items should be markable as Lost.

> [!question] Claude: Can a Found/Active item be marked Lost repeatedly?
> `MarkAsLostAsync` does not check current status, so an Active item can be marked Lost, then Found (resets to Active), then Lost again. Each transition overwrites the previous LostAt/FoundAt timestamps rather than maintaining history. It is unclear whether the lost/found cycle should be limited or if repeated cycles are intentional.

## Dependencies

- [[Tags and QR Codes]] -- activation creates a tag, consumes a credit, transitions Draft to Active; tag is deactivated on item delete
- [[Photos]] -- up to 5 photos per item, uploaded separately
- [[Categories]] -- hierarchical L1/L2 classification via many-to-many join table
- [[Family Members]] -- optional assignment; display name used on tags and finder page (subject to privacy toggles)
- [[Scan Events and Activity]] -- scan count and unread count displayed on item cards and in the "Attention" filter
- [[Finder Page]] -- displays item details (name, description, photo, category, family member name) to finders who scan the QR code
- [[Dashboard]] -- primary management interface; item grid with filtering, modal, and card components
- [[Notifications]] -- scan and report events on the item's tag trigger notifications to the owner

## Gaps and Conflicts

> [!review] Claude: Status transition guards are incomplete
> The MarkAsLost endpoint has no guard preventing a Draft item from being marked Lost. The MarkAsFound endpoint has no guard preventing a non-Lost item from being marked Found. Only UpdateReward checks for Lost status. The intended lifecycle (Draft -> Active -> Lost -> Found/Active) is not enforced in code.

> [!review] Claude: Found state is assigned Active in code but exists as an enum value
> `MarkAsFoundAsync` sets `Status = ItemStatus.Active`, not `ItemStatus.Found`. The `Found` enum value is never used. The FoundAt timestamp serves as the record of the "found" event. This creates a discrepancy between the documented four-state lifecycle and the actual three-state behaviour in the code.

> [!review] Claude: Dashboard "Add" flow bypasses AddItemPanel
> The Dashboard's `CreateAndOpenNewItem` method creates an item directly via the API with default values (first family member, "My Stuff" category), then opens the ItemModal for editing. The AddItemPanel component exists and provides a richer creation form, but the main Dashboard "Add" button does not use it. These two creation flows may confuse future maintenance.

> [!review] Claude: Client-side vs server-side sort divergence
> The API sorts by `CreatedAt` descending. The Dashboard's `FilteredItems` sorts by `UpdatedAt` descending. This means that after editing an item, the client-side order may differ from what the API would return, potentially causing visual inconsistency when paginated data is mixed with locally-sorted data.

> [!review] Claude: BulkCreate does not support the new single CategoryId field
> The bulk creation code path only processes the legacy `CategoryIds` list, not the newer singular `CategoryId`. Bulk-created items will not pick up a single category ID passed via the preferred field.

> [!review] Claude: LockedAt is deprecated but still in the schema
> The `LockedAt` property is marked `[Obsolete]` and referenced as an EF Core .NET 10 preview workaround (issue #8). It adds a column to every item row that is never read or written by business logic. Should be removed via migration when feasible.
