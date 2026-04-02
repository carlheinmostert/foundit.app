# Tags and QR Codes

[TOC](#tags-and-qr-codes)

## What It Does
[back to top](#tags-and-qr-codes)

A tag is a logical entity that links a physical QR code to a registered item. When a tag is created, a unique opaque ID is generated, a branded QR code image is produced, and the item transitions from Draft to Active. Tags are the bridge between the physical and digital worlds — every QR sticker or label corresponds to exactly one tag.

## Who Uses It and When
[back to top](#tags-and-qr-codes)

- **Account holders** allocate a tag to a Draft item (consumes 1 free credit or purchased credit)
- **Account holders** download the QR code image for self-printing
- **Account holders** can generate print-ready PDFs from available [[Print Templates]]
- **Account holders** can transfer tags to other accounts
- **Finders** scan the QR code, which resolves to the [[Finder Page]] at `foundit.app/item/{opaqueId}`

## Business Rules and Logic
[back to top](#tags-and-qr-codes)

- Each tag has a 21-character NanoID (URL-safe, 124-bit entropy) — non-sequential and non-guessable
- One tag per item, one item per tag (strict 1:1)
- Tags can only be created for items in Draft status
- Creating a tag consumes 1 credit (free credits first, then purchased)
- The QR code is branded: lime green (#7fff4f) modules on black background, with FoundIt checkmark logo centre, "foundit.app" text below, and "Lost . Found . Returned" tagline
- Optionally shows the family member's name on the QR label (controlled by item's ShowNameOnTag toggle)
- QR codes use 30% error correction (H level) to accommodate the centre logo
- Tags do not expire — they remain active for the lifetime of the service
- Tag transfer changes the owning account but the opaque ID and QR code remain the same
- When an account is deleted, all its tags are deactivated (status set to Deactivated)
- Deactivated tags show "account no longer active" on the [[Finder Page]]
- Tags can generate print-ready PDFs using configured [[Print Templates]] — individual template PDFs or a ZIP of all templates

## Inputs, Outputs, and Validation
[back to top](#tags-and-qr-codes)

- **Create**: item ID (must be Draft, must belong to account, must not already have a tag, account must have credits) returns tag with opaque ID, QR code URL, status Active
- **List**: returns all tags for the authenticated account
- **Get QR image**: returns the PNG image of the QR code
- **Download QR**: returns the QR code as a downloadable file attachment
- **Get print PDF**: tag ID + template ID returns PDF binary
- **Get all prints**: tag ID returns ZIP of all active template PDFs
- **Transfer**: initiates transfer to another account (sets TransferredAt timestamp)

## Edge Cases and Error States
[back to top](#tags-and-qr-codes)

- Attempting to create a tag for an item that already has one returns 409 Conflict
- Attempting to create a tag with zero credits returns 400
- Attempting to create a tag for a non-Draft item returns 400
- The QR code file is generated and stored on disk — if the file is missing, the download endpoint returns an error
- NanoID collision is statistically near-impossible (62^21 combinations) but uniqueness is enforced at the database level

## Dependencies
[back to top](#tags-and-qr-codes)

- [[Items]] — tags activate items (Draft to Active)
- [[Authentication]] — free credits allocated at registration
- [[Finder Page]] — QR URL resolves to finder experience
- [[Print Templates]] — PDF generation for physical labels
- [[Credit System and Cart]] (planned) — purchasing additional credits

## Gaps and Conflicts

- DESIGN.md describes tag transfer with an accept-transfer endpoint (two-step: initiate + accept). Code has only the initiate endpoint; the accept side is not implemented.
- Credit purchase is not yet built — only the 5 free credits from registration exist. Once credits run out, no more tags can be created until [[Credit System and Cart]] is built.
- DESIGN.md specifies QR code generation via QRCoder library. The code uses QRCoder for generation and QuestPDF for print template rendering — QuestPDF dependency is not mentioned in DESIGN.md.
- The Brand Config Tool (a standalone HTML tool) is used to define QR visual parameters but is not integrated into the API — brand values are hardcoded in the QR generation service.
