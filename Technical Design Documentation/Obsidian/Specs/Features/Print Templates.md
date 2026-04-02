# Print Templates

[TOC](#print-templates)

## What It Does
[back to top](#print-templates)

Defines the physical print layouts for QR tag labels. Each template specifies dimensions, shape, and what content appears on the printed label. Templates are used to generate print-ready PDF files that owners can download or that fulfillment uses for physical print orders.

## Who Uses It and When
[back to top](#print-templates)

- **System administrators** define print templates (dimensions, shape, content rules)
- **Account holders** preview and download print-ready PDFs for their tags from the [[Dashboard]]
- **Fulfillment operators** (future) use templates to produce physical labels for [[Print Orders and Fulfillment]]

## Business Rules and Logic
[back to top](#print-templates)

- Each template defines: name, width and height in millimetres, shape (Square or Rectangle)
- Content toggles per template: ShowBrandText (FoundIt branding), ShowTagline ("Lost . Found . Returned"), AllowName (family member name on label)
- BleedMm defines the print bleed area (default 2mm) for professional printing
- Templates have an active/inactive flag and sort order for display
- Templates are publicly accessible (no auth required to list them) — allows the [[Finder Page]] or marketing to reference available formats
- PDF generation uses QuestPDF to render the template with the specific tag's QR code, branding elements, and optional name
- Individual template PDFs or a ZIP archive of all templates can be generated per tag

## Inputs, Outputs, and Validation
[back to top](#print-templates)

- **List templates**: returns all active templates with dimensions, shape, content toggles, sorted by sort order
- **Generate PDF**: tag ID + template ID returns PDF binary
- **Generate all PDFs**: tag ID returns ZIP archive of all active template PDFs

## Edge Cases and Error States
[back to top](#print-templates)

- Generating a PDF for a non-existent tag or template returns 404
- The template must be active to appear in the list
- PDF generation depends on QR code file existing on disk

## Dependencies
[back to top](#print-templates)

- [[Tags and QR Codes]] — QR code image used in PDF generation
- [[Dashboard]] — print preview tab in item modal, download buttons
- [[Items]] — item name and family member name may appear on labels
- [[Admin Price Catalogue]] (planned) — templates linked to print products via ProductTemplate pricing

## Gaps and Conflicts

- DESIGN.md mentions PrintProduct and ProductTemplate entities for commerce (linking templates to purchasable products with pricing). These entities exist in the database but no admin CRUD endpoints are built for them yet.
- TestStrategy.md notes that PrintAssetService and BrandedQrService are "untested in isolation" — only routability of the PrintTemplatesController is verified.
- REQUIREMENTS.md (PRINT-01 through PRINT-06) specifies sticker, iron-on, and sewn-in label formats. The template system is generic enough to support these but no specific templates for these formats are seeded.
- The Brand Config Tool (standalone HTML tool) defines visual parameters that should align with print template generation, but there is no automated sync between them.
