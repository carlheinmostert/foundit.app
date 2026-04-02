# Tags and QR Codes

## What It Does

A tag is a logical entity that links a physical QR code to a registered [[Items|item]]. When a tag is created, a unique 21-character opaque ID is generated, a branded QR code image is produced, and the item transitions from Draft to Active. Tags are the bridge between the physical and digital worlds — every QR sticker or label corresponds to exactly one tag.

When someone scans the QR code, they land on the [[Finder Page]] which shows item details and allows them to submit a found report. Every scan and report is recorded as a ScanEvent linked to the tag, and the item owner receives a [[Notifications|notification]].

## Who Uses It and When

- **Account holders** allocate a tag to a Draft item from the [[Dashboard]] (consumes 1 free credit)
- **Account holders** download the branded QR code image for self-printing
- **Account holders** generate print-ready PDFs using available [[Print Templates]]
- **Account holders** transfer tags to other registered accounts by email
- **Account holders** view scan activity and found reports on the dashboard
- **Account holders** mark scan events as read
- **Finders** scan the QR code, which resolves to `foundit.app/item/{opaqueId}` on the [[Finder Page]]
- **Finders** submit a found report with location description, optional name, contact info, photo, and geolocation
- **System** deactivates all tags when an account is deleted

## Business Rules and Logic

### Tag Lifecycle
- Each tag has a 21-character NanoID (URL-safe alphabet, 124-bit entropy) — non-sequential and non-guessable
- One tag per item, one item per tag (strict 1:1 enforced by unique database constraint)
- Tags can only be created for items in Draft status
- Creating a tag consumes 1 free credit from the account
- Tags start in Active status and can be set to Deactivated
- Tags do not expire — they remain active for the lifetime of the service
- When an account is deleted, all its tags are bulk-deactivated

### QR Code Branding
- QR module colour: lime green (#7fff4f) on black (#000000) background
- Error correction: Level H (30%) to accommodate the centre logo
- Centre logo: white circle with lime checkmark icon
- Below the QR matrix: "foundit.app" in Fraunces 700, white
- Tagline: "LOST . FOUND . RETURNED" in DM Sans, grey (#8a8f9a)
- Optional: the family member's display name in DM Sans, white — controlled by the item's ShowNameOnTag privacy toggle (see [[Items]])
- Encoded URL format: `foundit.app/item/{opaqueId}`
- Canvas width: 600px, height dynamic based on content

### Tag Transfer
- Transfer requires the target account's email address
- Target account must exist and must not be the same as the source
- Transfer immediately reassigns the tag's account ownership
- The opaque ID and QR code remain the same after transfer
- TransferredAt timestamp is recorded

### Scan Events
- A **Scan** event is created automatically when a finder visits the item page
- A **Report** event is created when a finder submits the found report form
- Both event types trigger a [[Notifications|notification]] to the tag owner
- Scan events record the finder's IP address
- Report events additionally capture: location description (required), finder name, finder contact, finder photo (up to 10MB, jpg/jpeg/png/webp/heic), and browser geolocation (latitude/longitude)
- Scan events have a read/unread status; owners can mark all events for an item as read
- Rate limiting is applied to both scan page views and report submissions

### Print Output
- Tags can generate print-ready PDFs using configured [[Print Templates]]
- Individual template PDF or a ZIP of all active templates
- PDF dimensions include bleed area from template configuration

## Inputs, Outputs, and Validation

- **Create tag**: item ID (must be Draft, must belong to account, must not already have a tag, account must have credits). Returns tag with opaque ID, QR code URL, status Active
- **List tags**: returns all tags for the authenticated account, ordered by creation date descending
- **Get tag**: tag ID. Returns tag details or 404
- **Get QR image**: tag ID. Returns branded PNG inline (dynamically generated with current family member name)
- **Download QR**: tag ID. Returns branded PNG as file download
- **Get print PDF**: tag ID + template ID. Returns PDF binary
- **Get all prints**: tag ID. Returns ZIP of all active template PDFs
- **Transfer tag**: tag ID + target email (required, must be valid email). Returns updated tag or 400
- **List scan events by item**: item ID. Returns scan event list
- **List scan events by tag**: tag ID. Returns scan event list
- **Mark events read**: item ID. Marks all unread events as read, returns 204
- **Submit report** (Finder): opaque ID + location text (required) + optional finder name, contact, photo, geolocation. Redirects to thanks page

## Edge Cases and Error States

- Attempting to create a tag for an item that already has one returns 409 Conflict
- Attempting to create a tag with zero credits returns 400 with "No credits available"
- Attempting to create a tag for a non-Draft item returns 400
- Attempting to transfer to a non-existent account returns 400
- Attempting to transfer to yourself returns 400
- Scanning a deactivated tag or non-existent opaque ID shows an error state on the Finder page (IsInvalidTag)
- Scanning a tag belonging to a deleted account shows "account no longer active" (IsAccountDeleted)
- Scan event logging failure is non-critical — the Finder page is still displayed if the save fails
- Finder photo upload silently fails (returns null) if the file exceeds 10MB or has a disallowed extension
- NanoID collision is statistically near-impossible (62^21 combinations) but uniqueness is enforced at the database level
- Querying scan events for an item with no tag returns an empty list (not an error)

## Dependencies

- [[Items]] — tags activate items (Draft to Active); 1:1 relationship
- [[Authentication]] — free credits allocated at registration (5 per account); account ownership for all operations
- [[Family Members]] — display name optionally shown on QR code and Finder page
- [[Finder Page]] — QR URL resolves to finder experience; creates scan events
- [[Print Templates]] — PDF generation for physical labels
- [[Notifications]] — scan and report events trigger notifications
- [[Credit System and Cart]] (planned) — purchasing additional credits beyond the 5 free

## Gaps and Conflicts

- Tag transfer is described as "initiate" but the code performs an immediate, irreversible ownership change. There is no accept/reject step or pending state. The naming suggests a two-step flow was intended but only step one was built.
- Credit purchase is not yet built — only the 5 free credits from registration exist. Once credits run out, no more tags can be created until [[Credit System and Cart]] is implemented.
- The ScanEvent entity has GeoCity and GeoCountry fields that are never populated. Only raw latitude/longitude are captured from the browser's geolocation API. Reverse geocoding would be needed to fill these.
- The ScanEvent entity has a Message field that is never populated by any code path.
- Finder photo uploads use local disk storage rather than IFileStorageService — marked as a TODO in the code.
- Brand parameters (colours, fonts, logo geometry) are hardcoded in BrandedQrService rather than being read from the Brand Config Tool.
