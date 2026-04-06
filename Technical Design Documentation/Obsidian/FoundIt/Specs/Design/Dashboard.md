# Dashboard -- Design

[Back to Design Specs](.)

---

## Table of Contents

- [Technical Approach](#technical-approach)
- [Context Diagram](#context-diagram)
- [Component Architecture](#component-architecture)
- [Data Flow](#data-flow)
- [Filtering and Sorting](#filtering-and-sorting)
- [Brand Theme Implementation](#brand-theme-implementation)
- [Architecture Decisions](#architecture-decisions)
- [Key Decisions and Reasoning](#key-decisions-and-reasoning)
- [Known Tech Debt](#known-tech-debt)

---

## Technical Approach

[Back to top](#table-of-contents)

The Dashboard is a Blazor Server page mounted at the root route (`/`). It is the primary authenticated view where account holders manage their items, track scan activity, and take actions. All UI logic executes server-side in C#; DOM updates are sent to the browser over a persistent SignalR circuit. The browser receives only rendered HTML diffs, not application code.

The page uses MudBlazor for infrastructure components (progress spinners, snackbar, dialogs) but implements its own custom HTML/CSS for the item grid, filter toolbar, and card layout. Communication with the FoundIt API is over HTTP using JWT bearer authentication via the `IApiClient` abstraction -- the Dashboard never accesses the database directly.

On initialisation, the Dashboard loads three datasets in parallel: items (`/v1/items`), system categories (`/v1/system-categories`), and family members (`/v1/family-members`). All filtering is performed client-side on these loaded datasets. The page renders a sticky filter toolbar and a responsive grid of [[Items|ItemCard]] components.

---

## Context Diagram

[Back to top](#table-of-contents)

![[Diagrams/dashboard-context.svg]]

The Dashboard page sits in the UI layer and communicates with five API endpoint groups. Each API endpoint maps to a domain entity in the Core, Catalogue, or Identity bounded context. Dashed lines represent HTTP/JWT calls from UI components to the API; solid lines represent entity ownership.

---

## Component Architecture

[Back to top](#table-of-contents)

### MainLayout.razor

The persistent layout frame rendered on every authenticated page. Contains the header bar (brand logo, navigation links to Family/Orders/Settings, [[Notifications]] bell with unread badge, user menu with avatar and name), and a sticky credit bar showing remaining QR tag credits with "Add Item", "Order QR Tag Credits", and "Order Prints" buttons.

MainLayout exposes itself as a `CascadingValue` named `"MainLayout"` so child components can subscribe to layout-level events. It exposes an `OnAddItemRequested` event that the Dashboard subscribes to, allowing the "Add Item" button in the credit bar to trigger item creation on the Dashboard page.

MainLayout injects `IAuthService` for session state and `ApiAuthStateProvider` for session restoration on first render. The credit count is read from `AuthService.CurrentAccount.FreeCreditsRemaining`.

### Dashboard.razor

The main items page at route `/`. On `OnInitializedAsync`, it:

1. Subscribes to `Layout.OnAddItemRequested` for add-item triggers from the credit bar
2. Loads items, system categories, and family members in parallel via `Task.WhenAll`
3. Computes filter counts for all five status categories
4. Auto-selects the "Attention" filter if any items qualify (unread scans or Lost status)

Renders a sticky toolbar with three filter groups (status, family member, L1 category) and a responsive auto-fill grid of [[Items|ItemCard]] components. Empty states are shown when no items exist or no items match the current filter combination.

The "Add Item" flow creates a default item via the API (name based on first family member + "My Stuff" category), then navigates to `/items/{newId}` (the [[Items|ItemPage]]) for editing.

### ItemCard.razor

A compact card rendered in the Dashboard grid. Displays:

- **Photo area**: User photo (gated by `EnableUserPhotos` feature flag) or a composite of category icon + L1/family-member label + item name
- **Status badge**: Top-right, colour-coded (red for Lost, transparent for Draft, navy default for Active)
- **Reward pill**: Shown when `RewardAmount > 0`, displays currency + amount
- **Scan overlay**: Bottom-left, shows total scan count and unread count with "new" label
- **Unread dot**: Lime indicator when `UnreadScanCount > 0`
- **Action button**: "Allocate QR tag credit" for Draft items, "Order Prints" for Active items

Card receives `Item`, `OnClick`, `OnAllocateCredit`, and `OnOrderPrints` as parameters. Visual modifiers: `.lost` (red border), `.attention-item` (lime border), `.draft` (hatched background).

### ItemPage.razor / ItemForm.razor

> [!review] Claude: Drift — ItemModal replaced by ItemPage + ItemForm with sub-route pages
> The full-page modal overlay (`ItemModal.razor`) has been replaced by a dedicated page (`ItemPage.razor` at `/items/{id}`) with an embedded `ItemForm.razor` component. The Activity tab and Print Preview tab have been extracted into sub-route pages (`ItemActivitiesPage.razor` at `/items/{id}/activities` and `ItemTagPreview.razor` at `/items/{id}/preview`) with a shared `RelationshipNav` component. This follows the [[Entity Standard Form Pattern]].
> File: `src/FoundIt.Web/Components/Pages/ItemPage.razor`

Dedicated form page following the [[Entity Standard Form Pattern]]. Routes: `/items/new` (create) and `/items/{ItemIdStr}` (edit). Clicking an ItemCard navigates to `/items/{id}`. Features:

- **Breadcrumb-as-header**: breadcrumb shows `Home >> Item Name` with status badge inline
- **Action bar**: Mark Lost/Found (contextual), Pin/Unpin, Reassign, Transfer, Allocate Tag (draft only), Delete
- **Relationship Navigator**: three tabs -- Details (default), Activities (`/items/{id}/activities`), Print Preview (`/items/{id}/preview`)
- **Form fields**: inline editing for family member (dropdown), category ([[Categories|CategorySelector]]), name (text input), description (textarea), privacy toggles (ShowNameOnFinder, ShowNameOnTag, ShowSurnameOnTag), CustomCtaText
- **Delete confirmation**: inline two-step with explicit warning about tag deactivation and non-refundable credits
- **Auto-save**: 1500ms debounce for text fields, immediate save for dropdowns/toggles
- **Inline toast**: in-component toast notifications (not MudBlazor Snackbar)
- **Abandonment cleanup**: deletes auto-created items if user navigates away without editing
- **Photo management**: Upload, remove, up to 5 photos (gated by feature flag)
- **QR Tag section**: QR code preview image, tag URL, "Test tag" link, download button

### AddItemPanel.razor (deprecated)

Slide-out drawer for creating a single item. Superseded by the auto-create + ItemPage flow. May be removed.

### ItemDetailPanel.razor (deprecated)

Older slide-out detail panel superseded by ItemPage/ItemForm. May be removed.

### CategorySelector.razor

Two-level category picker used in ItemModal's edit mode. Level 1 categories display as a grid of icon tiles; selecting one expands Level 2 subcategory options.

---

## Data Flow

[Back to top](#table-of-contents)

### Initialisation Sequence

```
Dashboard.OnInitializedAsync
  ├─ Subscribe to Layout.OnAddItemRequested
  ├─ Task.WhenAll:
  │   ├─ GET /v1/items              → _items
  │   ├─ GET /v1/system-categories  → _systemCategories
  │   └─ GET /v1/family-members     → _familyMembers
  ├─ UpdateFilterCounts()
  └─ Auto-select "Attention" filter if count > 0
```

### Add Item Flow

```
MainLayout "Add Item" button
  → OnAddItemRequested event
  → Dashboard.CreateAndOpenNewItem
    ├─ Resolve defaults (first family member, "My Stuff" category)
    ├─ POST /v1/items (CreateItemRequest)
    ├─ Set _selectedItemId, open modal
    └─ ReloadItems()
```

### Allocate Credit Flow

```
ItemCard "Allocate QR tag credit" button
  → Dashboard.HandleAllocateCredit
    ├─ JS confirm dialog (warns about non-refundable credit)
    ├─ POST /v1/tags (CreateTagRequest { ItemId })
    ├─ Snackbar success notification
    └─ ReloadItems()
```

### Item Reload

```
Dashboard.ReloadItems
  ├─ GET /v1/items → _items
  ├─ UpdateFilterCounts()
  └─ StateHasChanged()
```

Reload is triggered after: item creation, credit allocation, and modal close.

---

## Filtering and Sorting

[Back to top](#table-of-contents)

All filtering is client-side, operating on the full item list loaded at initialisation. Three independent filter dimensions can be combined:

### Status Filters

Five mutually exclusive status chips, each showing a live count:

| Filter | Logic | Auto-select |
|---|---|---|
| Attention | `UnreadScanCount > 0 OR Status == "Lost"` | Yes, on load if count > 0 |
| All | No filter | Default if Attention count is 0 |
| Active | `Status == "Active"` | No |
| Lost | `Status == "Lost"` | No |
| Draft | `Status == "Draft"` | No |

If the Attention count drops to zero while Attention is selected (after reload), the filter resets to "All".

### Family Member Filter

Chips for each family member with per-member item counts. "All" chip to clear the filter. Additive with status filter.

### Category Filter

L1 system categories rendered as icon tiles (using `CategorySelector.GetIcon` and `CategorySelector.AllIcon`). Selecting a category matches the L1 category ID and all its L2 children via `HashSet<Guid>`. "All" tile to clear the filter. Additive with other filters.

### Sort Order

Client-side sort: `IsPinned descending, UpdatedAt descending`. Pinned items always appear first; within each group, most recently updated items appear first.

> [!review] Claude: Sort divergence with API
> The Dashboard sorts by `UpdatedAt` descending, but the API's list endpoint sorts by `CreatedAt` descending. This means the client-side order diverges from what the API returns after any item is edited. This discrepancy could cause visual inconsistency if paginated API data is mixed with locally-sorted data in the future.

---

## Brand Theme Implementation

[Back to top](#table-of-contents)

The FoundIt brand theme is configured in App.razor via the MudBlazor theme provider:

- **Primary colour**: navy (#0d1f3c) -- headers, primary buttons, emphasis
- **Secondary colour**: lime (#7fff4f) -- accents, CTAs, active states, unread indicators
- **Background colour**: cream (#f5f0e8) -- page background
- **Surface colour**: white -- card and dialog backgrounds
- **Error colour**: red -- Lost status badges, delete confirmations

Typography:

- **Fraunces** (serif, weight 700) for headings
- **DM Sans** (sans-serif) for body text, labels, and UI elements

The item grid uses a responsive `auto-fill` grid: `minmax(250px, 1fr)` on desktop, `minmax(160px, 1fr)` on mobile (breakpoint 600px). MudBlazor Snackbar is configured for bottom-right, auto-dismiss after 5 seconds, suppress duplicates.

---

## Architecture Decisions

[Back to top](#table-of-contents)

**Blazor Server over Blazor WebAssembly.** No large WebAssembly download, near-instant page loads, C# code stays server-side. Trade-off: dependency on persistent WebSocket -- UI freezes on connection drop. Appropriate for a dashboard used on home Wi-Fi or mobile data rather than offline scenarios.

**MudBlazor over Radzen.** Material Design suits consumer-facing products. Larger community (approximately 10,000 GitHub stars, 7x NuGet downloads vs Radzen at time of evaluation). Component coverage meets all current UI needs.

**JWT API client pattern.** Dashboard communicates with the API over HTTP with JWT tokens. No direct database access. Business rules enforced consistently at the API layer. Dashboard could be replaced without touching the API.

**Client-side filtering over server-side.** All items are loaded once on init, then filtered in-memory. This is fast for typical account sizes (tens to low hundreds of items) and avoids extra API round-trips per filter change. The trade-off is that it fetches the entire item list regardless of filter state, which will not scale for accounts with thousands of items.

**CascadingValue for layout communication.** MainLayout exposes itself as a CascadingValue so child components can trigger layout actions (e.g., opening the add-item flow). This avoids event bus complexity for the single layout-level interaction currently needed.

---

## Key Decisions and Reasoning

[Back to top](#table-of-contents)

**"Attention" as the default filter.** The Dashboard auto-selects the Attention filter on load if any items qualify. This surfaces actionable items (Lost or with unread scans) immediately, reducing the number of clicks to reach the most important information. If no items need attention, the filter falls back to "All".

**Auto-create item on "Add" button click.** The "Add Item" button in the credit bar creates a default item (first family member, "My Stuff" category) via the API and opens the ItemModal for editing. This gives the user an immediate visual result and lets them edit in context, rather than filling out a form in a separate panel before seeing the item in the grid.

**Inline toast in ItemModal.** MudBlazor's Snackbar renders at a fixed z-index that can be obscured by the modal overlay. The ItemModal implements a lightweight toast component within the modal's stacking context. This guarantees feedback visibility during item editing without patching MudBlazor internals.

**Dual item views during transition.** ItemDetailPanel (slide-out) and ItemModal (full-page overlay) both exist in the codebase. ItemModal is the primary view; the panel is retained during transition for reference and as a fallback.

**Feature flag for photos.** `EnableUserPhotos` gates all photo upload UI. This allows toggling photo functionality without code deployment if storage costs or moderation become concerns.

---

## Known Tech Debt

[Back to top](#table-of-contents)

> [!review] Claude: ItemDetailPanel should be removed
> The slide-out ItemDetailPanel is superseded by ItemModal. Both exist in the codebase. Once ItemModal is confirmed stable and all functionality is migrated, ItemDetailPanel should be deleted to reduce maintenance surface.

> [!review] Claude: AddItemPanel bypassed by main flow
> The Dashboard's "Add Item" button creates a default item and opens ItemModal, bypassing the AddItemPanel's richer form. AddItemPanel exists but is not reachable from the primary Dashboard flow. Its future role should be clarified or the component removed.

> [!review] Claude: Hardcoded CSS instead of theme tokens
> Some components use hardcoded colour values and font sizes rather than referencing MudBlazor theme tokens or CSS custom properties. These should be consolidated for brand consistency and to simplify future theme changes.

> [!review] Claude: No frontend tests
> No bUnit component tests or Playwright end-to-end browser tests exist. UI regressions are caught manually. This is the highest-risk gap for a page with complex filter interactions and modal state management.

> [!review] Claude: Photo URL prefix is hardcoded
> ItemCard.razor contains a hardcoded `http://localhost:5100` fallback for photo URLs that do not start with `http`. This is not production-ready and should be replaced with a configurable base URL.

> [!review] Claude: Client-side filtering will not scale
> All items are loaded on init and filtered in-memory. The "Attention" filter computes its count from the full list. For accounts with hundreds or thousands of items, this fetches unnecessary data and creates client-side performance bottlenecks. Server-side filtering with the API's existing query parameters should be adopted at scale.

> [!review] Claude: Orders and Settings pages are stubs
> Navigation links for Orders and Settings exist in the header but render placeholder content. These depend on [[Credits and Billing]] and account management features that are not yet built.

> [!review] Claude: Session persistence is fragile
> Blazor Server circuit reconnection can lose authentication state under certain timing conditions. Tracked as GitHub issue #5. The `TryRestoreSessionAsync` call in `OnAfterRenderAsync` mitigates but does not fully resolve this.
