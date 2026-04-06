# Dashboard

[Back to top](#dashboard)

---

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

[Back to top](#dashboard)

The owner-facing web application where authenticated account holders manage their items, track scan activity, and take actions. Built as a Blazor Server app with MudBlazor UI components, it provides a responsive grid of item cards with three-dimensional filtering (status, family member, category), a full-page modal for viewing and editing individual items, and real-time feedback via SignalR.

The Dashboard is the landing page after login (route `/`). It loads all items, system categories, and family members in parallel on initialisation, then applies client-side filtering and sorting.

---

## Who Uses It and When

[Back to top](#dashboard)

- **Authenticated account holders** access the Dashboard after login -- it is the root route
- **Primary use**: viewing the item grid, checking which items need attention (Lost or with unread scans), marking items lost or found, reviewing scan activity
- **Secondary use**: adding new items (via the credit bar's "Add Item" button), downloading QR codes, managing print templates, allocating tag credits
- **Navigation hub**: the header provides links to Family, Orders, Settings, and a notification bell

---

## Business Rules and Logic

[Back to top](#dashboard)

### Layout Structure

- **Sticky header**: FoundIt brand checkmark and name (clickable, navigates to `/`), navigation links (Family, Orders, Settings), notification bell with unread count badge, user avatar showing initials and first name
- **Sticky credit bar** (visible when authenticated): "Add Item" button, remaining QR tag credits count, "Order QR Tag Credits" link (to `/credits`), "Order Prints" link (to `/prints`)
- **Content area**: filter toolbar followed by responsive item grid

The header and credit bar remain fixed while scrolling the item grid.

### Item Grid

- Responsive `auto-fill` grid: `minmax(250px, 1fr)` columns on desktop, `minmax(160px, 1fr)` on mobile (600px breakpoint)
- Each card shows: category icon with composite L1/family-member label and item name (or user photo if feature flag enabled), status badge (colour-coded), reward pill (if applicable), scan count with unread indicator, unread dot
- Draft items display with a "Allocate QR tag credit" action button
- Active items display with an "Order Prints" action button
- Lost items have a red visual treatment
- Items with unread activity have a lime/attention visual treatment
- Clicking a card opens the ItemModal overlay
- Empty states: "No items yet" when account has zero items; "No items match your filters" when filters exclude all items

### Filtering

Three independent, combinable filter dimensions in the sticky toolbar:

**Status filters** -- five mutually exclusive chips, each showing a live count:

| Filter | Shows items where | Auto-behaviour |
|---|---|---|
| Attention | `UnreadScanCount > 0` OR `Status == "Lost"` | Auto-selected on page load if count > 0 |
| All | No status filter | Default if Attention count is 0 |
| Active | `Status == "Active"` | -- |
| Lost | `Status == "Lost"` | -- |
| Draft | `Status == "Draft"` | -- |

If the Attention count drops to zero (e.g., after marking an item found), the filter auto-resets to "All".

**Family member filter** -- horizontal chips for each family member, showing per-member item count. "All" chip to clear. Additive with status and category filters.

**Category filter** -- L1 system categories as icon tiles (44x44px). Selecting a category matches both the L1 ID and all its L2 children. "All" tile to clear. Additive with status and family filters.

### Sorting

Pinned items first (`IsPinned desc`), then by last updated (`UpdatedAt desc`). This gives owners explicit control over which items appear at the top of the grid.

### Item Creation ("Add Item")

When the "Add Item" button in the credit bar is clicked:

1. MainLayout fires the `OnAddItemRequested` event
2. Dashboard creates a default item via `POST /v1/items` with:
   - Name: `"{FirstFamilyMember}'s My Stuff"` (or `"My Stuff"` if no family members)
   - CategoryId: the "My Stuff" system category (if found)
   - FamilyMemberId: the first family member (if any)
3. Item is created in Draft status
4. The ItemModal opens for the new item
5. Items are reloaded

> [!question] Claude: Should the default item name be configurable?
> The auto-created item always gets a name like "Alice's My Stuff". The user must then rename it in the modal. An alternative would be to open the modal with a blank name and require the user to type one, which would prevent meaningless default names from persisting if the user closes the modal without editing.

### Credit Allocation

From an ItemCard's "Allocate QR tag credit" button (Draft items only):

1. JavaScript `confirm()` dialog warns the credit is non-refundable
2. `POST /v1/tags` with the item ID
3. Success notification via Snackbar
4. Items reloaded (item transitions from Draft to Active)

> [!review] Claude: Drift — Item Detail Modal replaced by dedicated ItemPage
> The full-page modal overlay (`ItemModal.razor`) has been replaced by `ItemPage.razor` (route `/items/{id}`) with embedded `ItemForm.razor` following the [[Entity Standard Form Pattern]]. Activities and Print Preview are now sub-route pages. All references to "modal" below describe the legacy pattern.
> File: `src/FoundIt.Web/Components/Pages/ItemPage.razor`

### Item Detail (ItemPage / ItemForm)

Dedicated page opened by clicking an ItemCard (navigates to `/items/{id}`). Provides:

- **View/edit mode**: hero photo (or category icon), status badge, reward display
- **Action buttons** (contextual):
  - Active items: "Mark as Lost" (calls `POST /v1/items/{id}/lost`)
  - Lost items: "Mark as Found" (calls `POST /v1/items/{id}/found`)
  - All items: Pin/Unpin, Reassign, Transfer, Delete
- **Inline editing**: family member (dropdown), category (CategorySelector), name (text input), description (textarea)
- **Privacy toggles**: "Show name to finders" (ShowNameOnFinder), "Show name on QR tag" (ShowNameOnTag)
- **Photo management**: upload new photos, remove existing photos, up to 5 total (gated by `EnableUserPhotos` feature flag)
- **QR Tag section**: QR code image preview, tag URL (`foundit.app/item/{opaqueId}`), "Test tag" link (opens finder page), download button, "Order Prints" or "Allocate QR Tag Credit" button
- **Tabbed section**:
  - **Activity tab**: chronological feed of [[Scan Events and Activity|scan events]] with type icon (scan vs report), detail text, location, finder contact (for reports), message (for reports), timestamp, city/country, read/unread state
  - **Print Preview tab**: carousel of [[Print Templates|print templates]] with preview dimensions, feature badges (Brand, Tagline, Name), individual PDF download buttons, and "Download All" button
- **Delete confirmation**: two-step -- first click shows red confirmation panel with explicit warning about tag deactivation and non-refundable credit, second click confirms

### Order Prints

The "Order Prints" button on Active ItemCards and in the credit bar currently shows a placeholder `alert()` message: "Print ordering coming soon!" This depends on the Print Orders feature.

---

## Inputs, Outputs, and Validation

[Back to top](#dashboard)

### API Calls Made

| Trigger | Method | Endpoint | Purpose |
|---|---|---|---|
| Page load | GET | `/v1/items` | Load all items for grid |
| Page load | GET | `/v1/system-categories` | Load L1/L2 category tree for filter bar |
| Page load | GET | `/v1/family-members` | Load family members for filter bar |
| Add Item | POST | `/v1/items` | Create default Draft item |
| Allocate Credit | POST | `/v1/tags` | Allocate QR tag, transition Draft to Active |
| Modal open | GET | `/v1/items/{id}` | Load full item detail |
| Modal open | GET | `/v1/scan-events/by-item/{id}` | Load scan event history |
| Modal open | GET | `/v1/family-members` | Load members for edit dropdown |
| Modal open | GET | `/v1/system-categories` | Load categories for edit selector |
| Modal open | GET | `/v1/print-templates` | Load templates for print preview tab |
| Mark Lost | POST | `/v1/items/{id}/lost` | Set status to Lost |
| Mark Found | POST | `/v1/items/{id}/found` | Set status to Active |
| Pin/Unpin | POST/DELETE | `/v1/items/{id}/pin` | Toggle pin state |
| Delete | DELETE | `/v1/items/{id}` | Hard delete item |
| Edit fields | PATCH | `/v1/items/{id}` | Update name, description, etc. |
| Download QR | GET | `/v1/tags/{id}/qr` | Download QR code image |
| Download PDF | GET | `/v1/print-templates/{id}/pdf` | Download print-ready PDF |

All API calls use JWT bearer authentication. The token is managed by `IAuthService` and attached by `IApiClient`.

### Validation

- Item name: required, max 255 characters (enforced by API; client has `maxlength="255"`)
- Family member reassignment: validated server-side (must belong to same account)
- Credit allocation: client-side JS confirm before API call; server validates credit availability

---

## Edge Cases and Error States

[Back to top](#dashboard)

- **Session loss on refresh**: Blazor Server circuit drops; `TryRestoreSessionAsync` attempts recovery on first render. If restoration fails, user is redirected to login. Tracked as GitHub issue #5.
- **API failure on load**: Caught by try/catch in `OnInitializedAsync`; Snackbar displays error message; loading spinner is dismissed.
- **API failure on reload**: Caught separately in `ReloadItems`; Snackbar displays error; existing grid state is preserved.
- **Empty item list**: "No items yet" empty state with prompt to add first item.
- **No filter matches**: "No items match your filters" empty state with prompt to adjust filters.
- **Attention count drops to zero**: If the selected filter is "Attention" and a reload clears all qualifying items, the filter auto-resets to "All".
- **Modal toast vs Snackbar**: Feedback during modal operations uses the inline toast system (not MudBlazor Snackbar) to avoid z-index conflicts.
- **Photo upload failure**: Errors during photo upload are caught and displayed; existing photos are preserved.
- **Delete with active tag**: Delete confirmation warns that the QR tag will be deactivated and the credit is non-refundable.

---

## Dependencies

[Back to top](#dashboard)

- [[Authentication]] -- JWT session, login/logout, account info (display name, credit count), session restoration
- [[Items]] -- CRUD operations, status transitions (Draft/Active/Lost), pin/unpin, reward management
- [[Tags and QR Codes]] -- tag allocation (credit consumption), QR code display and download, tag URL resolution
- [[Family Members]] -- assignment to items, filter chips with counts, edit dropdown in modal
- [[Categories]] -- L1/L2 hierarchy for filter icon tiles and item assignment, CategorySelector component
- [[Photos]] -- upload, display, removal in modal (gated by feature flag)
- [[Scan Events and Activity]] -- activity feed in modal, unread counts on cards and in Attention filter
- [[Notifications]] -- bell badge in header (unread count display)
- [[Print Templates]] -- print preview tab in modal, PDF download

---

## Gaps and Conflicts

[Back to top](#dashboard)

> [!review] Claude: "Add Item" bypasses AddItemPanel entirely
> The Dashboard's "Add Item" button creates a default item via the API and opens ItemModal for editing. The AddItemPanel component provides a richer creation form (description, photos, categories, privacy toggles, two save modes) but is not reachable from the primary flow. This means the AddItemPanel is dead code from the Dashboard's perspective. Either the panel should be removed or the creation flow should be revised to use it.

> [!review] Claude: Client-side "Attention" filter is not an API concept
> The "Attention" filter combines `UnreadScanCount > 0 OR Status == "Lost"` client-side. The API does not support an `attention` status parameter. This requires fetching all items to compute the attention count, which will not scale for large accounts. A server-side attention query or dedicated endpoint would be needed.

> [!review] Claude: Orders and Settings pages are navigation stubs
> The header contains links to `/orders` and `/settings` that render placeholder content. These depend on [[Credits and Billing]] and account management features not yet built. Users can navigate to these routes but see no functional UI.

> [!review] Claude: Sort order diverges from API
> The Dashboard sorts by `UpdatedAt desc` but the API sorts by `CreatedAt desc`. After editing an item, the client-side order may differ from what the API returns. This will cause visual inconsistency if the Dashboard is ever updated to use paginated API data instead of client-side filtering.

> [!review] Claude: Print ordering is a placeholder
> The "Order Prints" button on Active ItemCards and in the credit bar shows a `window.alert` stub. The print ordering workflow depends on features not yet implemented.

> [!question] Claude: Should the Dashboard paginate server-side?
> The current approach loads all items at once and filters client-side. The API supports cursor-based pagination (`cursor`, `limit` parameters) but the Dashboard does not use it. For the current target audience (families with tens of items), client-side filtering is fast and responsive. If the product expands to support schools, camps, or organisations with hundreds of items per account, server-side pagination and filtering would be necessary.

> [!question] Claude: Should filter state be persisted in the URL?
> Currently, filter selections (status, family member, category) are in-memory component state and reset on page reload. Encoding filter state in URL query parameters would allow bookmarking, sharing, and browser back/forward navigation through filter states.
