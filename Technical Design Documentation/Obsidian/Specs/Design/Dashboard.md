# Dashboard — Design

[Back to Design Specs](.)

---

## Table of Contents

- [Technical Approach](#technical-approach)
- [Architecture Decisions](#architecture-decisions)
- [Component Architecture](#component-architecture)
- [Brand Theme Implementation](#brand-theme-implementation)
- [Key Decisions and Reasoning](#key-decisions-and-reasoning)
- [Known Tech Debt](#known-tech-debt)

---

## Technical Approach

[Back to top](#table-of-contents)

The dashboard is a Blazor Server application using MudBlazor as its component library. It runs server-side: all UI logic executes in C# on the server, and DOM updates are sent to the browser over a persistent SignalR circuit. The browser receives only the rendered HTML diffs, not application code.

MudBlazor provides a Material Design-based component set including cards, dialogs, forms, snackbars, data grids, and responsive layout primitives. The FoundIt brand theme overrides MudBlazor's default Material palette with the FoundIt colour scheme and typography.

The dashboard is where parents manage their items, view scan activity, mark items as lost, and prepare print assets. It is an authenticated application — all routes require login.

---

## Architecture Decisions

[Back to top](#table-of-contents)

**Blazor Server over Blazor WebAssembly.** Server-side rendering means no large WebAssembly download on first visit, near-instant page loads, and C# code that never ships to the client. The trade-off is a dependency on a persistent WebSocket connection — if the connection drops, the UI freezes until reconnection. For a dashboard application used primarily on home Wi-Fi or mobile data (not offline), this trade-off is appropriate.

**MudBlazor over Radzen.** Both are mature Blazor component libraries. MudBlazor was chosen because Material Design is better suited for consumer-facing products (vs Radzen's enterprise aesthetic), MudBlazor has a significantly larger community (approximately 10,000 GitHub stars and seven times the NuGet downloads compared to Radzen at time of evaluation), and its component coverage meets all of FoundIt's current UI needs.

**JWT API client pattern.** The dashboard communicates with the FoundIt API over HTTP, authenticating with JWT tokens. It does not access the database directly. This enforces business rules consistently (the API is the single source of truth for write operations) and means the dashboard could theoretically be replaced with a different frontend without touching the API. See [[Tags and QR Codes]], [[Scan Events and Activity]], and [[Notifications]] for the API contracts the dashboard consumes.

---

## Component Architecture

[Back to top](#table-of-contents)

**App.razor** — The root component. Configures the MudBlazor theme provider with the FoundIt brand palette (navy, lime, cream), typography (Fraunces for headings, DM Sans for body), and global MudBlazor settings. Wraps the application in CascadingAuthenticationState so all child components can access the current user's identity.

**Routes.razor** — Handles routing with AuthorizeRouteView. Unauthenticated users are redirected to the login page at /login. Authenticated users proceed to their requested route.

**MainLayout.razor** — The persistent layout frame rendered on every page. Contains the header bar (brand logo, navigation links, [[Notifications]] bell with unread badge, user menu), a sticky credit bar showing remaining tag credits, and the main content area. Exposes itself as a cascading value so child components can trigger layout-level actions.

**Dashboard.razor** — The main items page, mounted at the root route. On initialisation, it loads the user's items, categories, and family members from the API. Renders a filter toolbar (status filters: All, Active, Lost, Attention, Draft) and a responsive grid of item cards. The "Attention" filter is auto-selected on load, surfacing items with unread scan events.

**ItemModal.razor** — A full-page overlay for viewing and editing a single item. Opened by clicking an item card. Contains tabs for item details (editable fields, status controls, photo management), [[Scan Events and Activity|activity feed]] (chronological list of scan events), and [[Print Templates|print preview]] (template selection and PDF download). Implements its own inline toast notification system as a workaround for MudBlazor z-index conflicts with modals.

**ItemCard.razor** — A compact card rendered in the Dashboard grid. Displays the item's primary photo or category icon, name, status badge (colour-coded), total scan count, and an unread activity dot. Clicking opens the ItemModal.

**AddItemPanel.razor** — A slide-out drawer for creating a single new item. Form fields for name, description, category selection, family member assignment, photo upload, and privacy toggles. On submission, creates the item via the API and optionally allocates a [[Tags and QR Codes|tag]] (consuming a credit).

**BulkAddPanel.razor** — A drawer for rapid multi-item creation. Users queue multiple items with minimal fields (name, category), then batch-create them. Intended for initial setup when a parent is cataloguing many items at once.

**CategorySelector.razor** — A two-level category selection component. Level 1 categories display as a grid of 44x44px icon tiles. Selecting a Level 1 category expands a row of Level 2 chips for subcategory selection. Used in item creation and editing forms.

**CategoryManagement.razor** — A multi-select chip component for managing an item's categories. Supports both predefined categories and custom category creation.

**FamilyMemberDialog.razor** — A MudBlazor dialog for creating, editing, and deleting family members. Family members can be assigned to items and optionally displayed on [[Tags and QR Codes|QR codes]] (controlled by the ShowNameOnTag toggle).

**MarkLostDialog.razor** — A confirmation dialog for marking an item as lost. Includes an optional reward field with currency selection (defaulting to ZAR) and amount input.

---

## Brand Theme Implementation

[Back to top](#table-of-contents)

The FoundIt brand theme overrides MudBlazor's default Material Design palette:

- **Primary colour:** navy (#0d1f3c) — used for headers, primary buttons, and emphasis
- **Secondary colour:** lime (#7fff4f) — used for accents, CTAs, and active states
- **Background colour:** cream (#f5f0e8) — the page background
- **Surface colour:** white — card and dialog backgrounds

Typography uses two font families:

- **Fraunces** (serif, weight 700) for all headings (H1 through H6). This gives the brand a distinctive, friendly character.
- **DM Sans** (sans-serif) for all body text, labels, and UI elements. Clean and highly legible at small sizes.

MudBlazor Snackbar (toast notifications) is configured to appear at bottom-right, suppress duplicate messages, stack newest on top, and auto-dismiss after 5 seconds.

---

## Key Decisions and Reasoning

[Back to top](#table-of-contents)

**API client over direct database access.** The dashboard calls the API for all data operations rather than querying PostgreSQL directly. This ensures all business rules (credit validation, status transitions, ownership checks) are enforced consistently regardless of which client initiates the request. It also means the dashboard and API can be deployed and scaled independently.

**Inline toast workaround in ItemModal.** MudBlazor's Snackbar service renders toasts at a fixed z-index that can be obscured by modal overlays. Rather than fighting the z-index stacking or patching MudBlazor, the ItemModal implements a lightweight toast component that renders within the modal's own stacking context. This guarantees visibility for feedback messages during item editing.

**Dual item views during transition.** The original item detail view was a slide-out panel (ItemDetailPanel). It was replaced by the full-page ItemModal overlay for better screen utilisation and tab support. Both components exist in the codebase during the transition period. The ItemModal is the primary view; the panel is deprecated.

**Feature flag for photos.** The EnableUserPhotos flag gates all photo upload UI in the dashboard. This allows photo functionality to be toggled off if storage costs or moderation concerns arise, without deploying code changes.

**Cascading MainLayout reference.** MainLayout exposes itself as a CascadingValue, allowing child components to call methods on the layout directly. For example, a child component can trigger the "Add Item" panel to open or refresh the credit count display. This is a pragmatic Blazor pattern that avoids event bus complexity for layout-level interactions.

---

## Known Tech Debt

[Back to top](#table-of-contents)

- ItemDetailPanel (the slide-out view) should be removed once the ItemModal is confirmed stable and all functionality has been migrated. Both exist in the codebase currently.
- Some components use hardcoded CSS values (colours, spacing, font sizes) instead of referencing MudBlazor theme tokens. These should be consolidated to ensure brand consistency and simplify future theme changes.
- No frontend tests of any kind exist. Neither bUnit (component unit tests) nor Playwright (end-to-end browser tests) are set up. UI regressions are caught manually.
- The Orders page and Settings page exist as navigation links but render placeholder content. These are stubs for future [[Credits and Billing]] and account management features.
- Session persistence on browser refresh is fragile. The Blazor Server circuit reconnects, but authentication state can be lost under certain timing conditions. This is tracked as issue #5.
- .NET 10 preview has a known issue with static asset serving that requires symlink workarounds in the development environment. This is tracked as issue #4 and is expected to resolve when .NET 10 reaches general availability.
