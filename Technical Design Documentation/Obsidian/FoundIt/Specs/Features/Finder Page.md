# Finder Page

[back to top](#finder-page)

## Table of Contents

- [What It Does](#what-it-does)
- [Who Uses It and When](#who-uses-it-and-when)
- [Business Rules and Logic](#business-rules-and-logic)
- [Inputs, Outputs, and Validation](#inputs-outputs-and-validation)
- [Edge Cases and Error States](#edge-cases-and-error-states)
- [Dependencies](#dependencies)
- [Gaps and Conflicts](#gaps-and-conflicts)

## What It Does
[back to top](#finder-page)

The Finder Page is the public-facing experience that strangers encounter when they scan a QR code on a lost item. It is a separate, lightweight web application designed for speed, simplicity, and zero friction. It shows item details, communicates urgency for lost items, and provides a simple form to report where the item was found. No app download or registration required.

## Who Uses It and When
[back to top](#finder-page)

- **Finders** (anonymous strangers) scan a QR code on a physical tag and land on the item display page
- **Finders** view item status, description, and owner info (privacy-controlled by [[Items|ShowNameOnFinder]])
- **Finders** submit a found-item report with location and optional contact details
- **Item owners** receive [[Notifications]] when their item is scanned or a report is submitted

## Business Rules and Logic
[back to top](#finder-page)

The finder experience has three distinct pages: a display page, a report form, and a thank-you confirmation.

### Page 1: Item Display

The page renders based on tag and item state, evaluated in this order:

1. **Invalid/unrecognised tag** -- OpaqueId not found or tag not in Active status. Shows "Tag not recognised" with possible reasons (damaged QR, not activated, incorrect link). No report option. No scan event created.
2. **Deleted account** -- Tag found but owner's account has been closed. Shows "Account no longer active" with suggestion to hand item to a nearby lost-and-found. No report option. No scan event created.
3. **Lost item (with reward)** -- Item status is Lost and `RewardAmount > 0`. Shows urgency banner with red pulsing "MISSING" badge, family member name (if [[Items|ShowNameOnFinder]] is true), item card with category icon, gold reward banner with currency/amount, and "I Found This" CTA. Note below CTA: "Leave your contact details to be eligible for the reward."
4. **Lost item (no reward)** -- Item status is Lost, no reward set. Same as above without the reward banner or contact-details note.
5. **Active item** -- Item exists, not marked lost. Shows item card with navy "Registered Item" badge, blue status banner ("The owner may not know this item is missing. You can help reunite them."), and "I Found This" CTA.

Every valid page load (states 3-5) creates:
- A [[Scan Events and Activity|ScanEvent]] with `Type=Scan`
- A [[Notifications|Notification]] with `Type=Scan`, title "Item scanned: {name}"

### Page 2: Report Form

Reached by clicking "I Found This" from the display page. Shows item summary (category icon thumbnail, item name, family member name if privacy allows) and a form with a single required field.

**Required field:**
- **Where is the item right now?** (textarea) -- "Be as specific as possible -- building, room, desk, etc."

**Optional details** (hidden behind a collapsible section, no JavaScript required to expand):
- Your name (text input)
- Your email or phone number (text input) -- "Only shared with the item's owner."
- Photo (file upload with in-browser preview) -- "Show where the item is, or its condition"
- GPS location (button-triggered browser geolocation with explicit consent)

If the item has a reward, a gold reminder banner appears above the form: "The owner is offering {currency} {amount} -- leave your contact details below so they can reach you."

The submit button ("Send Report") appears above the optional section to minimise friction. A finder can submit with only a location description.

### Page 3: Thank-You Confirmation

After successful submission, the finder sees:
- Animated success checkmark
- "Thank you! The owner has been notified."
- Summary card showing submitted location and name (if provided)
- "What happens now?" panel with three steps:
  1. The owner receives a notification with your report
  2. They'll arrange to collect the item from the location you described
  3. If you left your contact details, they may reach out to say thanks

## Inputs, Outputs, and Validation
[back to top](#finder-page)

### Display Page (GET `/item/{opaqueId}`)

| Input | Type | Source |
|---|---|---|
| opaqueId | string | URL route parameter |

| Output | Condition |
|---|---|
| Item display HTML | Valid tag with active account |
| "Tag not recognised" HTML | Tag not found or not active |
| "Account no longer active" HTML | Account status is Deleted |
| ScanEvent (Type=Scan) | Created for valid tags only |
| Notification (Type=Scan) | Created for valid tags only |

### Report Form GET (GET `/item/{opaqueId}/report`)

| Input | Type | Source |
|---|---|---|
| opaqueId | string | URL route parameter |

| Output | Condition |
|---|---|
| Report form HTML | Valid tag found |
| "Tag not recognised" HTML | Tag not found or not active |

### Report Form POST (POST `/item/{opaqueId}/report`)

| Input | Type | Required | Constraints |
|---|---|---|---|
| LocationText | string | Yes | Non-empty, non-whitespace |
| FinderName | string | No | Max 100 chars (DB constraint) |
| FinderContact | string | No | Max 255 chars (DB constraint) |
| FinderPhoto | IFormFile | No | .jpg/.jpeg/.png/.webp/.heic, max 10MB |
| Latitude | decimal | No | From browser geolocation |
| Longitude | decimal | No | From browser geolocation |

| Output | Condition |
|---|---|
| 302 redirect to thanks page | Successful submission |
| Re-rendered form with error | LocationText empty/whitespace |
| "Tag not recognised" HTML | Tag not found or not active |
| ScanEvent (Type=Report) | Created on success |
| Notification (Type=Report) | Created on success |

### Thanks Page (GET `/item/{opaqueId}/thanks`)

| Input | Type | Source |
|---|---|---|
| opaqueId | string | URL route parameter |
| LocationText | string? | TempData (one-time read) |
| FinderName | string? | TempData (one-time read) |

## Edge Cases and Error States
[back to top](#finder-page)

- **Location text is the only validated field** -- empty or whitespace-only LocationText returns a validation error and re-renders the form with previously entered values preserved
- **Photo upload validation** -- file extension must be .jpg, .jpeg, .png, .webp, or .heic; file size must be 10MB or less; invalid files are silently ignored (no error shown, ScanEvent created without photo URL)
- **GPS failure** -- if the browser cannot get the location, the button shows "Could not get location" and submission continues without coordinates
- **Rate limiting** -- 30 page loads per minute per IP (`finder-page` policy), 5 form submissions per minute per IP (`finder-submit` policy); excess requests receive a styled 429 HTML page
- **Non-blocking scan event logging** -- if the ScanEvent database write fails on the display page, the page still renders successfully; the error is logged via Serilog
- **TempData expiry** -- the thank-you page TempData clears after first read; refreshing the thanks page shows the animated checkmark and next-steps panel but no submission summary
- **Antiforgery token** -- the report form includes `@Html.AntiForgeryToken()` for CSRF protection; requests without a valid token return 400
- **Direct URL navigation** -- navigating directly to `/item/{opaqueId}/report` without first viewing the display page works (the report page loads item context independently); navigating to `/item/{opaqueId}/thanks` without submitting shows a generic thank-you
- **Concurrent account deletion** -- if an account is deleted between the display page view and report form submission, the tag query (which does not use `IgnoreQueryFilters` on POST) may fail to find the tag, showing "Tag not recognised"

## Dependencies
[back to top](#finder-page)

- [[Tags and QR Codes]] -- the opaque ID in the URL maps to a tag; tag must be in Active status
- [[Items]] -- item details (name, description, status, reward, privacy toggles) displayed to finder
- [[Family Members]] -- family member display name shown on finder page when `ShowNameOnFinder` is true
- [[Categories]] -- category name used to resolve the category icon SVG via `CategoryIcons` helper
- [[Scan Events and Activity]] -- each page load creates a Scan event; each report submission creates a Report event
- [[Notifications]] -- owner notified with Scan-type notification on page load and Report-type notification on form submission
- [[Authentication]] -- account status checked for deleted accounts; account ID used for notification targeting

## Gaps and Conflicts
[back to top](#finder-page)

> [!question] Claude: Report page does not guard against deleted accounts
> The display page (`Item.cshtml.cs`) explicitly checks for `AccountStatus.Deleted` and shows a dedicated message. The report page (`Report.cshtml.cs`) does not -- it only checks if the tag exists. A finder could navigate directly to `/item/{opaqueId}/report` for a deleted account and see the report form instead of the "Account no longer active" state.

> [!question] Claude: Report POST uses query filters but display GET ignores them
> `Item.cshtml.cs OnGetAsync` calls `IgnoreQueryFilters()` on the tag query, allowing it to find tags for soft-deleted accounts and handle them explicitly. `Report.cshtml.cs OnPostAsync` does not call `IgnoreQueryFilters()`. If the account has been soft-deleted, the tag may be invisible to the POST handler, causing a misleading "Tag not recognised" error.

> [!question] Claude: Item photos are loaded but not displayed
> The `Item.cshtml.cs` code-behind populates `PhotoUrls` from `Item.Photos`, but the Razor template never references this property. Both the display page and report form show a category icon SVG as the item hero/thumbnail. When photos are wired up, the template will need to handle the photo-vs-icon fallback.

> [!review] Claude: DESIGN.md specifies IP geolocation but it is not implemented
> DESIGN.md requires enriching scan events with city and country derived from the IP address. The code stores the raw IP but does not perform server-side geolocation. The `GeoCity` and `GeoCountry` fields on ScanEvent remain null. Only client-side GPS coordinates are captured.

> [!review] Claude: Performance targets are specified but not measured
> DESIGN.md requires the finder page payload to be under 15KB (gzipped) and to load in under 2 seconds on 3G. These targets are not formally tested or monitored. The inline-CSS-only approach and Razor Pages architecture make these targets achievable, but there is no CI gate or synthetic monitoring to enforce them.

> [!review] Claude: REQUIREMENTS.md (FIND-04) specifies lazy-loaded images
> The code uses standard `<img>` tags without a `loading="lazy"` attribute. Currently only category icon SVGs are rendered (not actual images), so the impact is zero, but this will need addressing when item photos are displayed.

> [!review] Claude: Finder page uses direct DB access, DESIGN.md implies API
> The original DESIGN.md specified API-mediated access for the finder page. The implementation connects directly to the database via `AppDbContext`. This is documented as an intentional MVP shortcut but diverges from the architectural vision for a scaled deployment where the finder page should be an independent service.
