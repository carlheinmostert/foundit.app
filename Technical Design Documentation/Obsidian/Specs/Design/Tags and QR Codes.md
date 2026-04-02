# Tags and QR Codes — Design

[Back to Design Specs](.)

---

## Table of Contents

- [Technical Approach](#technical-approach)
- [Data Model](#data-model)
- [API Contracts](#api-contracts)
- [QR Code Design Specification](#qr-code-design-specification)
- [Component Structure](#component-structure)
- [Key Decisions and Reasoning](#key-decisions-and-reasoning)
- [Known Tech Debt](#known-tech-debt)

---

## Technical Approach

[Back to top](#table-of-contents)

Tags are the bridge entity between physical QR codes and digital items. A tag is a database record that connects one physical sticker (identified by a short, unique opaque ID) to one item in the system.

QR code generation uses the QRCoder library, producing PNG images with H-level error correction. The high error correction level is necessary because the centre of the QR code is overlaid with the FoundIt logo, and H-level tolerates up to 30% obscuration. Print-ready PDF generation uses QuestPDF, a fluent .NET library for composing PDF layouts. See [[Print Templates]] for the template system that drives PDF output.

Tag identifiers use NanoID — a 21-character string drawn from a URL-safe alphabet (A-Za-z0-9_-), providing 124 bits of entropy. This is the publicly-visible identifier embedded in the QR URL and displayed on the [[Finder Page]].

---

## Data Model

[Back to top](#table-of-contents)

**Tag** entity:

- Id — Guid, primary key
- AccountId — Guid, foreign key to Account
- ItemId — Guid, foreign key to Item, nullable, UNIQUE constraint (enforces 1:1)
- OpaqueId — string, 21-character NanoID, UNIQUE INDEX
- Status — enum: Active, Deactivated
- QrCodeUrl — string, nullable, path to the stored QR image file
- ActivatedAt — DateTime, nullable, set when the tag is created and linked to an item
- TransferredAt — DateTime, nullable, set when a transfer is initiated
- CreatedAt — DateTime
- UpdatedAt — DateTime

**Relationships:**

- A Tag belongs to one Account
- A Tag belongs to one Item (1:1, enforced by UNIQUE on ItemId)
- A Tag has many [[Scan Events and Activity|ScanEvents]]

---

## API Contracts

[Back to top](#table-of-contents)

**POST /v1/tags** — Create a tag and activate an item. Request body includes the item ID. The server performs this as a transaction: validates the item is in Draft status, confirms no tag already exists for it, checks the account has available credits, generates the NanoID, generates the QR image, creates the tag record, sets the item to Active status, and decrements the account's credits. Returns 201 with the tag data.

**GET /v1/tags** — List all tags belonging to the authenticated account.

**GET /v1/tags/{id}** — Retrieve a single tag by its ID, or 404 if not found or not owned by the caller.

**GET /v1/tags/{id}/qr** — Returns the QR image as a PNG binary response.

**GET /v1/tags/{id}/qr/download** — Returns the QR image with a Content-Disposition attachment header, triggering a browser download.

**POST /v1/tags/{id}/transfer** — Initiates a transfer by setting TransferredAt on the tag. Returns the updated tag. (Accept endpoint not yet implemented.)

**GET /v1/tags/{id}/print/{templateId}** — Returns a print-ready PDF for the tag using the specified [[Print Templates|print template]]. See [[Print Templates]] for template details.

**GET /v1/tags/{id}/print/all** — Returns a ZIP archive containing PDFs for all active print templates.

---

## QR Code Design Specification

[Back to top](#table-of-contents)

The generated QR code follows the FoundIt brand guidelines:

- Module colour: lime green (#7fff4f) on black (#000000) background
- Error correction: Level H (30%) to accommodate the centre logo
- Centre logo: FoundIt checkmark icon rendered in lime
- Below the QR matrix: "foundit.app" in Fraunces 700 weight, lime colour
- Tagline: "Lost . Found . Returned" in DM Sans, grey
- Optional: the family member's name in DM Sans 500, white — controlled by the ShowNameOnTag privacy toggle on the item. See [[Items and Photos]] for privacy controls.
- Encoded URL format: foundit.app/item/{opaqueId}

---

## Component Structure

[Back to top](#table-of-contents)

**TagsController** — REST controller exposing all tag endpoints. Validates ownership via the authenticated account claim.

**TagService** — Orchestrates the tag creation transaction: NanoID generation, QR image generation, credit decrement, and item status transition. Also handles transfer initiation and bulk deactivation when an account is deleted.

**BrandedQrService** — Generates the branded QR code images using QRCoder with the FoundIt visual parameters described above. Composes the QR matrix, logo overlay, brand text, and optional name into a single PNG.

**PrintAssetService** — Generates print-ready PDFs using QuestPDF. Reads [[Print Templates|template configuration]] for dimensions, bleed, and content flags, then composes the QR image and brand elements into the PDF layout.

**NanoID generation** — Uses the Nanoid .NET library with the default URL-safe alphabet (A-Za-z0-9_-) and 21-character length.

---

## Key Decisions and Reasoning

[Back to top](#table-of-contents)

**NanoID over UUID for public identifiers.** NanoIDs are 21 characters versus UUID's 36, producing shorter and cleaner QR code URLs. At 124 bits of entropy, collision resistance is equivalent to UUID for practical purposes. The URL-safe alphabet means no percent-encoding is needed in URLs.

**1:1 Tag-Item relationship.** Each tag maps to exactly one item, enforced by a unique constraint on the ItemId column. This simplifies the mental model for parents — one sticker equals one item. It eliminates confusion about which item a scanned tag points to. If an item needs a new sticker, a new tag is created (consuming a credit) and the old tag is deactivated.

**Credits as the gating mechanism.** Item creation is free and unlimited — parents can catalogue everything. Tag creation (which activates an item for scanning) costs a credit. This separation lets users set up items at their own pace before committing credits. See [[Credits and Billing]] for the credit system.

**QR stored as a file, generated once.** The QR image is generated at tag creation time and stored on disk. Subsequent requests serve the stored file rather than regenerating. This avoids CPU cost on repeated access and guarantees visual consistency — the QR image for a given tag never changes.

**Transaction for tag creation.** The credit decrement, item status change, and tag creation are wrapped in a database transaction. All three must succeed or all three must roll back. A partial state — such as a credit consumed but no tag created, or an item marked Active with no tag — would be a business logic error that's difficult to detect and repair.

---

## Known Tech Debt

[Back to top](#table-of-contents)

- Transfer is half-implemented: the initiate endpoint exists but there is no accept endpoint. A transferred tag currently just has a timestamp with no actual ownership change.
- Brand parameters for QR generation (colours, fonts, logo) are hardcoded in BrandedQrService. These should be read from the Brand Config Tool configuration to keep visual output in sync with brand changes.
- No purchased credit system exists yet. Accounts receive 5 free credits on creation and there is no mechanism to acquire more. See [[Credits and Billing]] for planned commerce.
- QR image format is PNG. SVG would be better for scalability (especially for print) but QRCoder's PNG output was simpler to implement initially.
- The opaque ID is not validated against a character whitelist when received on the [[Finder Page]] URL. Any string is attempted as a database lookup, which is safe but wasteful for garbage input.
