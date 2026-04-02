# Dashboard

[TOC](#dashboard)

## What It Does
[back to top](#dashboard)

The owner-facing web application where account holders manage their items, track activity, and take actions. Built as a Blazor Server app with MudBlazor UI components, it provides a responsive grid of item cards with filtering, a detail modal for individual items, and real-time updates via SignalR.

## Who Uses It and When
[back to top](#dashboard)

- **Authenticated account holders** access the dashboard after login
- **Primary use**: viewing items, checking scan activity, marking items lost/found, managing family members
- **Secondary use**: adding new items, downloading QR codes, managing categories

## Business Rules and Logic
[back to top](#dashboard)

### Layout

- Sticky header: FoundIt brand/logo, navigation links (Family, Orders, Settings), notification bell with unread count badge, user avatar with name and dropdown
- Sticky credit bar: "Add Item" button, remaining free QR tag credits display, "Order QR Tag Credits" link, "Order Prints" link
- The header and credit bar remain visible while scrolling the item grid

### Item Grid

- Responsive auto-fill grid of item cards
- Each card shows: primary photo or category icon placeholder, status badge (colour-coded), reward pill (if applicable), scan count, unread indicator dot, item name
- Draft items have a hatched background pattern with "Allocate credit" action button
- Lost items have a red border accent
- Items with unread activity have a lime border accent

### Filtering

- **Status filters**: Attention (auto-selected on login if applicable), All, Active, Lost, Draft — each shows count
- **"Attention" filter**: shows items that are Lost OR have unread scan/report activity — this is the default view
- **Family member filter**: chips showing each family member with item count, additive with status filter
- **Category filter**: L1 system category icon tiles, additive with other filters

### Item Detail Modal

Full-page overlay modal with:

- Hero photo (or category icon)
- Status badge and reward display
- Action buttons: Mark Lost/Found, Pin/Unpin, Reassign, Transfer, Delete
- Editable fields: name, description, family member assignment, category
- Privacy toggles: ShowNameOnFinder, ShowNameOnTag
- Photo management: upload, remove (up to 5)
- QR section: QR code preview, URL display, "Test tag" link, download button, order prints button
- Tabbed section with Activity feed and Print Preview
- Activity feed shows [[Scan Events and Activity]] with type icons, timestamps, locations, read/unread state
- Delete confirmation with warning about tag deactivation and non-refundable credit

### Add Item

- Slide-out panel or section within modal
- Shows free credits remaining
- Form: name, family member dropdown, description, photos, privacy toggles, categories
- Two save modes: "Save and allocate credit" (creates item + tag in one step) and "Save and add another" (saves as Draft)
- Bulk add mode available for rapid multi-item creation

### Family Management (separate page)

- Grid of family member cards with avatar, name, display name, item count
- Add/edit via dialog, delete with confirmation

## Inputs, Outputs, and Validation
[back to top](#dashboard)

- All data flows through the API client using JWT bearer authentication
- Item creation validates name is required and max 255 characters
- Family member dialog validates name and display name (max 100 characters each)

## Edge Cases and Error States
[back to top](#dashboard)

- Session loss on page refresh (GitHub issue #5) — redirects to login
- Toast notifications appear for successful actions (inline toast system to work around MudBlazor z-index issues)
- Empty state displayed when no items exist
- "Orders" and "Settings" navigation links are present but their pages are not yet built

## Dependencies
[back to top](#dashboard)

- [[Authentication]] — JWT-based session, login/logout flow
- [[Items]] — CRUD operations, status management
- [[Tags and QR Codes]] — tag allocation, QR display and download
- [[Family Members]] — assignment, filtering, management page
- [[Categories]] — filtering, selection in forms
- [[Photos]] — upload, display, management
- [[Scan Events and Activity]] — activity feed, unread counts
- [[Notifications]] — real-time push and bell badge
- [[Print Templates]] — print preview tab in item modal

## Gaps and Conflicts

- "Orders" and "Settings" pages are in the navigation but not built — they depend on [[Credit System and Cart]] and [[Admin Price Catalogue]].
- The wireframes show a "Buy Credits" page integrated into the dashboard flow — not yet implemented.
- DESIGN.md specifies auto-save with 1.5s debounce. Code uses explicit save for most fields; only privacy toggles auto-save in the modal.
- The ItemDetailPanel (slide-out) and ItemModal (overlay) both exist in the code. The modal appears to be the current/preferred approach, but the panel code remains.
- No frontend tests exist (bUnit or Playwright) — listed as a known gap in TestStrategy.md.
- The brand theme (navy, lime, cream, Fraunces/DM Sans fonts) is implemented in App.razor's MudBlazor theme config but some components use hardcoded CSS values instead of theme tokens.
