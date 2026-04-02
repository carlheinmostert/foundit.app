# Finder Page — Design

[Back to Design Specs](.)

---

## Table of Contents

- [Technical Approach](#technical-approach)
- [Architecture Decisions](#architecture-decisions)
- [Page Flow](#page-flow)
- [Data Model Access](#data-model-access)
- [Component Structure](#component-structure)
- [Rate Limiting](#rate-limiting)
- [Key Decisions and Reasoning](#key-decisions-and-reasoning)
- [Known Tech Debt](#known-tech-debt)

---

## Technical Approach

[Back to top](#table-of-contents)

The Finder Page is a separate ASP.NET Core Razor Pages application — intentionally not Blazor. Razor Pages generates plain HTML with form POST handlers, requiring zero JavaScript for core functionality. This achieves the sub-15KB payload target and ensures the page works on any device, any connection quality, and any browser.

The page is what a stranger sees when they scan a FoundIt QR code. It must load fast, display clearly, and make it easy to report a found item. Everything about this application's design serves that single goal.

---

## Architecture Decisions

[Back to top](#table-of-contents)

**Separate application from the [[Dashboard]].** The finder page has completely different requirements from the dashboard. The finder page is public, must be ultra-lightweight, and works without JavaScript. The dashboard is authenticated, uses rich interactive components, and requires a persistent SignalR connection. Sharing a single Blazor application would force compromises on both sides.

**Direct database access, not API calls.** The finder application shares the EF Core data context with the API. This avoids an HTTP hop for what is a server-side rendered page. For the single-server MVP deployment, this is simpler and faster. The original DESIGN.md specified API-mediated access, but direct database reads are an appropriate shortcut at current scale.

**Progressive enhancement.** The core experience — displaying item information and submitting a found-item report — works with HTML and form POSTs alone, no JavaScript required. JavaScript enhances the experience by adding GPS coordinate capture, photo upload preview, and potential retry logic. If JavaScript fails to load or is blocked, the page still functions.

---

## Page Flow

[Back to top](#table-of-contents)

The finder experience is a two-page flow: a display page and a report form.

**Step 1 — Item display.** A person scans a QR code, which resolves to a GET request for /item/{opaqueId}. The server queries the [[Tags and QR Codes|Tag]] by its OpaqueId, loads the associated Item with its relationships, creates a [[Scan Events and Activity|ScanEvent]] and a [[Notifications|Notification]], then renders the page. The page has five visual states depending on item status: active (showing item details), lost (showing item details with a "this item is lost" banner), lost with reward (same as lost plus reward amount), deleted (showing a "this item has been removed" message), and invalid (showing a "tag not found" message for unknown opaque IDs).

**Step 2 — Report form.** The finder clicks "I Found This", which navigates to GET /item/{opaqueId}/report. The server loads the item context and renders a form with fields for the finder's name, contact details, an optional message, optional photo upload, and a GPS capture button.

**Step 3 — Form submission.** The finder submits the form via POST /item/{opaqueId}/report. The server validates the location data, saves the uploaded photo if present, creates a Report-type [[Scan Events and Activity|ScanEvent]] and [[Notifications|Notification]], then redirects to the thank-you page.

**Step 4 — Confirmation.** GET /item/{opaqueId}/thanks reads TempData (set during the redirect) and renders a confirmation message.

---

## Data Model Access

[Back to top](#table-of-contents)

**Reads:** Tag (looked up by OpaqueId), Item (with eager-loaded Photos, Categories, FamilyMember, and Account).

**Writes:** ScanEvent (both Scan and Report types), Notification (both Scan and Report types), finder photo file (saved to disk).

---

## Component Structure

[Back to top](#table-of-contents)

**Item.cshtml / Item.cshtml.cs** — The display page. OnGetAsync handles the initial scan: looks up the tag, loads the item, logs the scan event, and selects the appropriate visual state. Five rendering paths based on item status.

**Report.cshtml / Report.cshtml.cs** — The report form. OnGetAsync loads item context for display above the form. OnPostAsync validates input, saves any uploaded photo, creates the report scan event and notification, sets TempData, and redirects. The form includes a collapsible "optional details" section.

**Thanks.cshtml / Thanks.cshtml.cs** — The confirmation page. OnGet reads from TempData and renders. If TempData is empty (direct navigation or page refresh), displays a generic thank-you message.

**_Layout.cshtml** — Shared layout with the FoundIt header and footer. Minimal markup.

**wwwroot/** — Contains only a favicon. All CSS is inlined in the layout and page files to eliminate external stylesheet requests.

---

## Rate Limiting

[Back to top](#table-of-contents)

Two rate limiting policies protect against abuse:

- **"finder-page" policy:** 30 requests per minute per IP address, applied to page load endpoints. This is generous enough for legitimate use (a person scanning multiple items) while preventing automated scraping.
- **"finder-submit" policy:** 5 requests per minute per IP address, applied to form submission. This is tighter because each submission creates database records and potentially sends notifications.

When a rate limit is exceeded, the server returns 429 Too Many Requests with a styled error page (not a raw status code).

---

## Key Decisions and Reasoning

[Back to top](#table-of-contents)

**Inline CSS over external stylesheets.** Every external resource request adds latency, especially on slow mobile connections. Inlining all CSS into the HTML response means the page renders completely from a single HTTP response. This is critical for the 3G performance target where each round-trip can take 300-600ms.

**TempData for the thank-you page.** After form submission, the server redirects to the thanks page (POST-Redirect-GET pattern). The confirmation data is passed via TempData, which is a one-time-read store that auto-clears after being read. This avoids query parameters (which could be bookmarked or shared, creating a misleading "already reported" page) and avoids server-side session state (which requires cookie configuration).

**Antiforgery tokens on all forms.** The report form is public — anyone who visits the URL can submit it. CSRF protection via antiforgery tokens prevents malicious sites from triggering form submissions on behalf of visitors. This is particularly important because submissions create database records and trigger [[Notifications|notifications]] to the item owner.

**Non-blocking scan event logging.** If saving the scan event fails (database timeout, constraint violation, etc.), the page still renders successfully. The primary purpose of the finder page is to show item information to the person who found it. Logging the scan is secondary. A failed scan event log is an acceptable loss; a blank page is not.

**Photo stored locally in /uploads/finder-photos/.** Simple file storage with no external dependency. The file path is referenced by URL in the ScanEvent record. This is appropriate for MVP but will need to move to object storage (e.g., S3 or Azure Blob) for production scaling.

---

## Known Tech Debt

[Back to top](#table-of-contents)

- No IP-to-geolocation lookup is implemented. The DESIGN.md specifies enriching scan events with city and country from the IP address, but the code only stores the raw IP. The GeoCity and GeoCountry fields on [[Scan Events and Activity|ScanEvent]] remain null.
- No lazy loading attribute on item images (a requirement from FIND-04 in REQUIREMENTS.md). Images load eagerly, which is fine for the single-image case but could matter if multiple photos are displayed.
- Performance targets (sub-15KB payload, sub-2-second load on 3G) are specified but not formally tested or monitored. There is no synthetic monitoring or performance regression testing.
- The finder application shares the database connection string and EF Core context with the API. In a scaled deployment, these should be separated — either through a read replica or by routing finder reads through the API.
- Finder photo storage has no cleanup or retention policy. Photos accumulate indefinitely.
- No image processing is applied to finder-uploaded photos. They are stored at whatever size and format the user's device produces. Large photos waste storage and slow down display in the [[Dashboard]] activity feed.
