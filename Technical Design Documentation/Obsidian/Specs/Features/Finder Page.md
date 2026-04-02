# Finder Page

[TOC](#finder-page)

## What It Does
[back to top](#finder-page)

The Finder Page is the public-facing experience that strangers encounter when they scan a QR code on a lost item. It is a separate, lightweight web application designed for speed, simplicity, and zero friction. It shows item details, communicates urgency for lost items, and provides a simple form to report where the item was found. No app download or registration required.

## Who Uses It and When
[back to top](#finder-page)

- **Finders** (anonymous strangers) scan a QR code on a physical tag and land on the item display page
- **Finders** view item status, description, and owner info (privacy-controlled)
- **Finders** submit a found-item report with location and optional contact details
- **Item owners** receive [[Notifications]] when their item is scanned or reported

## Business Rules and Logic
[back to top](#finder-page)

The finder experience has two distinct pages: a display page and a report form.

### Page 1: Item Display

The page adapts based on item state:

- **Active item (not marked lost)**: Shows item details with a blue banner: "The owner may not know this item is missing." CTA: "I Found This"
- **Lost item (no reward)**: Shows urgency banner with red "MISSING" badge (pulsing animation), family member name if privacy allows. CTA: "I Found This"
- **Lost item (with reward)**: Same as above plus a gold reward banner showing the amount and currency. Note about contact details required to claim reward
- **Deleted account**: Shows "Account no longer active" with suggestion to hand item to a lost-and-found. No report option.
- **Invalid/unrecognised tag**: Shows "Tag not recognised" with possible reasons (damaged QR, not activated, incorrect link). No report option.

Every valid page load creates a scan event and notification for the owner.

### Page 2: Report Form

- **Location** (required, textarea): "Where is the item right now?" — this is the ONLY required field
- **Optional section** (collapsible): finder name, email/phone, photo of item/location, GPS coordinates
- The optional section uses a native HTML collapsible element — no JavaScript required to expand it
- GPS is captured via browser geolocation API with user consent
- Photo upload: max 10MB, stored locally as finder photo
- Reward reminder banner appears if item has a reward set
- On submission: creates a Report-type scan event, creates a notification for the owner, redirects to thank-you page

### Thank-You Page

- Celebratory confirmation with animated checkmark
- Shows what was submitted (location and name if provided)
- Explains next steps: owner notified, owner arranges collection, owner may reach out

## Inputs, Outputs, and Validation
[back to top](#finder-page)

- **Display page**: opaque ID from URL renders item details or error state
- **Report form GET**: opaque ID renders form with item context
- **Report form POST**: location text (required), finder name (optional), finder contact (optional), photo file (optional), GPS lat/lng (optional) creates scan event + notification, redirects to thanks
- **Thanks page**: reads from temporary storage (one-time read)

## Edge Cases and Error States
[back to top](#finder-page)

- Location text is the only server-side validated field — empty/whitespace returns validation error and re-renders form
- Photo upload validates file extension (.jpg, .jpeg, .png, .webp, .heic) and size (10MB or less)
- GPS failure is handled gracefully — button shows "Could not get location" and submission continues without coordinates
- Rate limiting: 30 page loads per minute per IP, 5 form submissions per minute per IP
- If scan event logging fails, the page still renders (non-blocking)
- TempData for thank-you page clears after first read — refreshing the thanks page shows empty summary

## Dependencies
[back to top](#finder-page)

- [[Tags and QR Codes]] — the opaque ID in the URL maps to a tag
- [[Items]] — item details displayed to finder
- [[Family Members]] — display name shown if ShowNameOnFinder is true
- [[Photos]] — item photos displayed (lazy-loaded)
- [[Categories]] — category icon displayed on item card
- [[Scan Events and Activity]] — each page load and report creates scan events
- [[Notifications]] — owner notified on scan and report

## Gaps and Conflicts

- DESIGN.md specifies the finder page payload must be under 15KB (gzipped) and work on 3G in under 2 seconds. These performance targets are not formally tested.
- REQUIREMENTS.md (FIND-03) specifies the page must work without JavaScript. The code does work without JS for core display and form submission, but GPS and photo preview require JS. This matches the "progressive enhancement" approach in the design.
- DESIGN.md mentions IP-based geolocation for scan events. Code captures the IP address but does not perform server-side geolocation lookup — the geo fields (city, country) come from the optional client-side GPS only.
- The finder page connects directly to the database (shares AppDbContext with the API) rather than calling the API over HTTP. DESIGN.md implies the finder page should use the API, but this architectural shortcut works for the single-server MVP.
- REQUIREMENTS.md (FIND-04) specifies lazy-loaded images. Code uses standard img tags — no explicit lazy loading attribute was observed.
- Antiforgery (CSRF) tokens protect the report form. This is implemented but not called out in DESIGN.md.
