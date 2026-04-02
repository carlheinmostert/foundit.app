# Finder Page -- Design

## Table of Contents

- [Technical Approach](#technical-approach)
- [Data Model](#data-model)
- [Page Flow](#page-flow)
- [Component Structure](#component-structure)
- [Rate Limiting](#rate-limiting)
- [Key Decisions and Reasoning](#key-decisions-and-reasoning)
- [Known Tech Debt](#known-tech-debt)

## Technical Approach
[back to top](#table-of-contents)

The Finder Page is a separate ASP.NET Core Razor Pages application (`FoundIt.Finder`, port 5200) -- intentionally not Blazor. Razor Pages generates plain HTML with form POST handlers, requiring zero JavaScript for core functionality. This achieves the sub-15KB payload target and ensures the page works on any device, any connection quality, and any browser. JavaScript is used only for progressive enhancement: GPS coordinate capture, photo upload preview, and the collapsible optional-details section animation.

The application connects directly to the shared PostgreSQL database via `AppDbContext` rather than calling the [[Items|API]] over HTTP. This avoids an HTTP hop for what is a server-side rendered page and is an appropriate shortcut for the single-server MVP.

## Data Model
[back to top](#table-of-contents)

![[Diagrams/finder-page-context.svg]]

### Entities Read

| Entity | Access Pattern | Notes |
|---|---|---|
| [[Tags and QR Codes\|Tag]] | Lookup by `OpaqueId` where `Status == Active` | Entry point for every finder page load |
| [[Items\|Item]] | Eager-loaded via Tag navigation | Includes Photos, Categories (with Parent), FamilyMember |
| [[Authentication\|Account]] | Eager-loaded via Tag navigation | Checked for `AccountStatus.Deleted` |
| [[Family Members\|FamilyMember]] | Eager-loaded via Item navigation | Display name shown only if `Item.ShowNameOnFinder == true` |
| [[Categories\|Category]] | Eager-loaded via Item navigation | L1 name resolved for category icon display (`Parent?.Name ?? Name`) |

### Entities Written

| Entity | Event | Fields Set |
|---|---|---|
| [[Scan Events and Activity\|ScanEvent]] | Page load (Scan type) | Id, TagId, Type=Scan, IpAddress, IsRead=false, CreatedAt |
| [[Scan Events and Activity\|ScanEvent]] | Report submission (Report type) | Id, TagId, Type=Report, IpAddress, LocationText, FinderName?, FinderContact?, FinderPhotoUrl?, GeoLatitude?, GeoLongitude?, IsRead=false, CreatedAt |
| [[Notifications\|Notification]] | Page load (Scan type) | Id, AccountId, Type=Scan, Title="Item scanned: {name}", Body, IsRead=false, CreatedAt |
| [[Notifications\|Notification]] | Report submission (Report type) | Id, AccountId, Type=Report, Title="Found report: {name}", Body (includes finder name and location), IsRead=false, CreatedAt |

### Enums

**ScanEventType**: `Scan`, `Report`

**NotificationType**: `Scan`, `Report` (among others)

### ScanEvent Entity

| Field | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| TagId | Guid | FK to [[Tags and QR Codes\|Tag]], indexed, cascade delete |
| Type | ScanEventType enum | Required, stored as string |
| IpAddress | string(45)? | IPv4/IPv6 |
| GeoLatitude | decimal(9,6)? | From browser geolocation |
| GeoLongitude | decimal(9,6)? | From browser geolocation |
| GeoCity | string(100)? | Reserved for IP geolocation (not implemented) |
| GeoCountry | string(100)? | Reserved for IP geolocation (not implemented) |
| LocationText | string? | Finder's description of where item is (Report type only) |
| FinderName | string(100)? | Optional, Report type only |
| FinderContact | string(255)? | Email or phone, Report type only |
| FinderPhotoUrl | string(500)? | Relative path to uploaded photo |
| Message | string? | Reserved, not used by finder page |
| IsRead | bool | Default false, set true by [[Dashboard]] when owner views |
| CreatedAt | DateTime | Default `CURRENT_TIMESTAMP` |

## Page Flow
[back to top](#table-of-contents)

![[Diagrams/finder-scan-sequence.svg]]

The finder experience is a three-page flow with a thank-you confirmation.

### Step 1 -- Item Display (`/item/{opaqueId}`)

A person scans a QR code, which resolves to a GET request. The server queries the [[Tags and QR Codes|Tag]] by its `OpaqueId` (filtered to `TagStatus.Active`), eager-loads the associated [[Items|Item]] with Photos, Categories (including parent), FamilyMember, and Account. Query filters are ignored (`IgnoreQueryFilters`) to ensure deleted accounts are handled explicitly rather than silently excluded.

The page renders one of five visual states:

1. **Invalid tag** -- OpaqueId not found or tag not active. Shows "Tag not recognised" with possible reasons. No ScanEvent created.
2. **Deleted account** -- Tag found but `Account.Status == Deleted`. Shows "Account no longer active" with suggestion to hand item to a lost-and-found. No ScanEvent created.
3. **Active item** -- Item exists, status is not Lost. Shows item card with navy "Registered Item" badge, status banner ("The owner may not know this item is missing"), and "I Found This" CTA.
4. **Lost item (no reward)** -- Item status is Lost, no reward set. Shows urgency banner with red pulsing "MISSING" badge, family member name (if `ShowNameOnFinder` is true), item card, and "I Found This" CTA.
5. **Lost item (with reward)** -- Same as above plus a gold gradient reward banner showing currency and amount. Contact-details note below CTA.

For states 3-5, the server creates a `ScanEvent` (Type=Scan) and a `Notification` (Type=Scan) before rendering. If the database write fails, the page still renders -- scan logging is non-blocking.

### Step 2 -- Report Form (`/item/{opaqueId}/report`)

The finder clicks "I Found This", which navigates to the report page. The server loads the same Tag/Item context (without creating another ScanEvent) and renders a form.

The form has a single required field: **"Where is the item right now?"** (textarea). The submit button appears immediately after this field -- above the optional section -- to minimise friction.

Optional details are hidden behind a native HTML `<details>/<summary>` progressive disclosure pattern:
- Finder name (text input)
- Email or phone number (text input, shared only with owner)
- Photo upload (file input, with client-side preview via JavaScript)
- GPS location (button triggers browser `navigator.geolocation`, coordinates stored in hidden fields)

If the item has a reward, a gold reminder banner appears above the form fields.

### Step 3 -- Form Submission (POST `/item/{opaqueId}/report`)

Server-side validation: only `LocationText` is validated (non-empty/non-whitespace). If invalid, the form re-renders with an error message and the submitted values preserved.

On valid submission:
1. Photo saved to `/uploads/finder-photos/{guid}.{ext}` if present (validated: .jpg/.jpeg/.png/.webp/.heic, max 10MB)
2. `ScanEvent` created with Type=Report and all submitted fields
3. `Notification` created with Type=Report, including finder name and location in the body
4. `TempData` set with LocationText and FinderName
5. Redirect to thanks page (POST-Redirect-GET pattern)

### Step 4 -- Confirmation (`/item/{opaqueId}/thanks`)

Reads `TempData` (one-time read, clears after access). Shows animated success checkmark, summary card with submitted location and name, and "What happens now?" steps. If TempData is empty (direct navigation or refresh), the page still renders with a generic thank-you message.

## Component Structure
[back to top](#table-of-contents)

**Program.cs** -- Application entry point. Configures Serilog logging (console + rolling file), PostgreSQL via `AppDbContext`, Razor Pages, and rate limiting. No authentication middleware -- the entire application is public.

**_Layout.cshtml** -- Shared layout. FoundIt header (checkmark icon, brand name, tagline), `@RenderBody()`, and footer (powered-by line, privacy disclaimer). All CSS is inlined -- no external stylesheets. The `@section Styles` and `@section Scripts` render points allow page-specific CSS and JavaScript. Desktop breakpoint (480px+) renders the page as a centered cream card on a navy background.

**Item.cshtml / Item.cshtml.cs** -- The display page. `OnGetAsync` handles the initial scan: queries the tag, checks for invalid/deleted states, logs the scan event and notification, then calls `PopulateViewProperties` to map entity data to view properties. Five Razor conditional rendering paths based on state. The `[IgnoreAntiforgeryToken]` attribute is set because this page only handles GET requests. `[EnableRateLimiting("finder-page")]` applies the 30/min limit.

**Report.cshtml / Report.cshtml.cs** -- The report form. `OnGetAsync` loads item context for display above the form. `OnPostAsync` validates input, saves any uploaded photo (via a local `SaveFinderPhotoAsync` method), creates the report scan event and notification, sets TempData, and redirects. `[EnableRateLimiting("finder-submit")]` applies the 5/min limit on POST. The form uses `@Html.AntiForgeryToken()` for CSRF protection.

**Thanks.cshtml / Thanks.cshtml.cs** -- The confirmation page. `OnGet` reads from `TempData` and renders. If TempData is empty, displays a generic thank-you with the next-steps panel.

### Privacy Controls

The `ShowNameOnFinder` boolean on [[Items|Item]] controls whether the family member's display name appears on the finder page. When false, the urgency banner omits the "{Name} is missing this!" line and the "Belongs to" label is hidden. The privacy check occurs in `PopulateViewProperties` -- `FamilyMemberDisplayName` is only set when both `ShowNameOnFinder` is true and `FamilyMember` is not null. The display name preference is `FamilyMember.DisplayName ?? FamilyMember.Name`.

### Category Icon Resolution

Both the item display page and the report form display a category icon in the item hero/thumbnail area. The icon is resolved via the `CategoryIcons` helper, which maps category names to inline SVG strings. The category name preference is the L1 parent: `category.Parent?.Name ?? category.Name`. If no category is assigned, the fallback is "My Stuff".

## Rate Limiting
[back to top](#table-of-contents)

Two fixed-window rate limiting policies are configured in `Program.cs`:

| Policy | Limit | Window | Applied To |
|---|---|---|---|
| `finder-page` | 30 requests | 1 minute | Item display, Report GET, Thanks page |
| `finder-submit` | 5 requests | 1 minute | Report POST only |

When a rate limit is exceeded, the server returns HTTP 429 with a styled HTML error page ("Too Many Requests -- Please wait a moment and try again."). No queue -- excess requests are rejected immediately (`QueueLimit = 0`).

## Key Decisions and Reasoning
[back to top](#table-of-contents)

**Separate application from the [[Dashboard]].** The finder page has completely different requirements. It is public, must be ultra-lightweight, and works without JavaScript. The [[Dashboard]] is authenticated, uses Blazor WASM with MudBlazor, and requires a SignalR connection. Sharing a single application would force compromises on both.

**Direct database access, not API calls.** The finder application shares the EF Core `AppDbContext` with the API. This avoids an HTTP hop for what is a server-side rendered page. For the single-server MVP deployment, this is simpler and faster than API-mediated access.

**Razor Pages over Blazor.** Razor Pages generates plain HTML on the server. The output is a single HTTP response with all CSS inlined -- no WebAssembly download, no JavaScript framework, no second round-trip. This is critical for the 3G performance target where each round-trip can take 300-600ms.

**Progressive enhancement.** Core functionality (display + form submission) works with pure HTML. JavaScript enhances with GPS capture, photo preview, and animation. If JavaScript fails to load or is blocked, the page still functions completely.

**Inline CSS over external stylesheets.** Every external resource request adds latency on slow mobile connections. Inlining all CSS means the page renders from a single HTTP response.

**TempData for the thank-you page.** The POST-Redirect-GET pattern prevents duplicate submissions on refresh. TempData is a one-time-read store that auto-clears, avoiding query parameters (bookmarkable, misleading) and server-side session state (requires cookie configuration).

**Antiforgery tokens on all forms.** The report form is public. CSRF protection prevents malicious sites from triggering form submissions on behalf of visitors. This is important because submissions create database records and trigger [[Notifications|notifications]].

**Non-blocking scan event logging.** If saving the scan event fails (database timeout, constraint violation), the page still renders. Showing the item to the finder is the primary goal; logging is secondary. A failed scan log is acceptable; a blank page is not.

**`IgnoreQueryFilters` on tag lookups.** The application explicitly checks for deleted accounts rather than relying on EF Core global query filters. This allows the page to show a helpful "Account no longer active" message instead of silently treating it as an invalid tag.

**Photo stored locally in `/uploads/finder-photos/`.** Simple file storage with no external dependency. The file path is referenced by URL in the ScanEvent record. File names are GUIDs to prevent enumeration.

## Known Tech Debt
[back to top](#table-of-contents)

> [!review] Claude: No IP-to-geolocation lookup
> The DESIGN.md specifies enriching scan events with city and country from the IP address, but the code only stores the raw IP. The `GeoCity` and `GeoCountry` fields on [[Scan Events and Activity|ScanEvent]] remain null unless the finder shares GPS coordinates via the browser API, which populates `GeoLatitude`/`GeoLongitude` instead.

> [!review] Claude: No lazy loading on images
> REQUIREMENTS.md (FIND-04) specifies lazy-loaded images. The code uses standard `<img>` tags without `loading="lazy"`. Currently the page only shows a category icon SVG (not user photos), so the impact is minimal, but this will matter when item photos are displayed.

> [!review] Claude: Performance targets are not formally tested
> The sub-15KB payload and sub-2-second-on-3G targets from DESIGN.md are not monitored. There is no synthetic performance testing or regression detection.

> [!review] Claude: Shared database context with API
> The finder application shares the connection string and EF Core context with the API. In a scaled deployment, these should be separated -- either through a read replica or by routing finder reads through the API.

> [!review] Claude: Finder photo storage has no retention policy
> Uploaded finder photos accumulate indefinitely in `/uploads/finder-photos/`. There is no cleanup job, no size monitoring, and no image processing (photos are stored at whatever size/format the device produces).

> [!review] Claude: Photo upload uses local file storage
> `SaveFinderPhotoAsync` writes directly to the local filesystem. The TODO comment references migrating to `IFileStorageService` when moving to S3/Azure Blob. This is appropriate for MVP but blocks horizontal scaling.

> [!question] Claude: Should scan events be created for deleted-account or invalid-tag states?
> Currently, no ScanEvent is created when the tag is invalid or the account is deleted. This means there is no visibility into how often invalid QR codes are scanned. Logging these as a separate event type could help detect damaged tags or tag reuse after account deletion.

> [!question] Claude: Should the report form re-query the database for POST?
> `OnPostAsync` performs a second database query to load the tag (without `IgnoreQueryFilters` this time, unlike the GET handler). If the account is soft-deleted between GET and POST, the query filter may exclude the tag, causing the report to fail with "Tag not recognised" rather than a specific error.

> [!review] Claude: Item photos are not displayed to finders
> Both the item display page and the report form show a category icon SVG instead of actual item photos. The `PhotoUrls` property is populated in the code-behind but never referenced in the Razor template. The code is ready to display photos but the UI has not been wired up.

> [!review] Claude: Report form GET does not check for deleted accounts
> `Report.cshtml.cs OnGetAsync` checks for a null tag (invalid) but does not check `Account.Status == Deleted`. A finder could navigate to the report form for a deleted account and see the form rather than the "Account no longer active" message. Only `Item.cshtml.cs` has the deleted-account guard.
