# Print Templates

[Back to top](#print-templates)

---

## Table of Contents

- [What It Does](#what-it-does)
- [Who Uses It and When](#who-uses-it-and-when)
- [Business Rules and Logic](#business-rules-and-logic)
- [Inputs, Outputs, and Validation](#inputs-outputs-and-validation)
- [Edge Cases and Error States](#edge-cases-and-error-states)
- [Dependencies](#dependencies)
- [Gaps and Conflicts](#gaps-and-conflicts)

---

## What It Does

[Back to top](#print-templates)

Defines the physical print layouts for QR tag labels. Each template specifies dimensions, shape, and what content appears on the printed label. Templates are used by [[PrintAssetService]] to generate print-ready PDF files that account holders can preview and download from the [[Dashboard]].

The feature spans two concerns:

1. **Template definitions** — administrator-managed records describing physical label dimensions, shapes, and content rules (brand text, tagline, family member name).
2. **PDF generation** — on-demand rendering of a branded QR code into a print-ready PDF sized to a specific template, including bleed area for professional cutting.

A parallel commerce model ([[PrintProduct]], [[ProductTemplate]]) links templates to purchasable products with per-combination pricing, but this layer has no API surface yet.

Fulfilment is modelled by [[PrintOrder]], which tracks the lifecycle of a physical print job from order placement through delivery.

---

## Who Uses It and When

[Back to top](#print-templates)

- **System administrators** define and manage print templates (dimensions, shape, content flags). Currently via direct database access — no admin UI or API exists.
- **Account holders** browse available templates in the Print Preview tab of the [[Dashboard]] item modal, then download individual PDFs or a ZIP archive of all formats for a specific tag.
- **Unauthenticated visitors** can list available templates via the public API endpoint. This supports marketing pages and the [[Finder Page]] showing available print formats.
- **Fulfilment operators** (planned) will use [[PrintOrder]] status transitions to track production and shipping of physical labels.

---

## Business Rules and Logic

[Back to top](#print-templates)

### Template Definition Rules

- Each template defines: name, width and height in millimetres, shape ("Square" or "Rectangle").
- Content toggles per template: `ShowBrandText` (FoundIt branding), `ShowTagline` ("LOST . FOUND . RETURNED"), `AllowName` (family member name on label).
- `BleedMm` defines the print bleed area (default 2mm) for professional printing. Each template can override this.
- Templates have an `IsActive` flag and `SortOrder` for display ordering.
- Only active templates appear in the public listing and are available for PDF generation.

### PDF Generation Rules

- PDF generation requires an authenticated user who owns the tag.
- The QR code URL uses the tag's `OpaqueId` (not the GUID) for privacy: `{FinderBaseUrl}/item/{opaqueId}`.
- The branded QR image includes: lime (#7fff4f) QR modules on black, white circle with lime checkmark logo in centre, "foundit.app" brand text, "LOST . FOUND . RETURNED" tagline.
- If `ShowNameOnTag` is true on the item AND the item has a family member assigned, the family member's `DisplayName` (or `Name`) appears on the QR image.
- PDF page size = template dimensions + bleed on all four sides, converted from mm to points (1mm = 2.835pt).
- The QR image is centred in the content area (inside the bleed boundary) and scaled to fit.

### Product-Template Pricing Rules

- A [[PrintProduct]] can be linked to multiple templates via [[ProductTemplate]], each with its own price and currency.
- A template can belong to multiple products (many-to-many through ProductTemplate).
- Products are organised into [[Categories]] via [[ProductCategory]] for catalogue browsing.
- Default currency is ZAR.

### Print Order Rules

- Each [[PrintOrder]] is linked one-to-one with an [[OrderItem]] and references a specific [[Tags and QR Codes|Tag]].
- Status progresses linearly: Queued -> Printing -> Shipped -> Delivered.
- `TrackingNumber` is populated when status moves to Shipped.
- Tag deletion is restricted while a PrintOrder references it.

---

## Inputs, Outputs, and Validation

[Back to top](#print-templates)

### List Templates

- **Input**: None (public endpoint, no auth required).
- **Output**: `List<PrintTemplateDto>` — Id, Name, WidthMm, HeightMm, Shape, ShowBrandText, ShowTagline, AllowName, BleedMm, SortOrder.
- **Filtering**: Only `IsActive = true` templates returned.
- **Sorting**: By `SortOrder` ascending.

### Generate Single PDF

- **Input**: Tag ID (path), Template ID (path). Auth token required.
- **Validation**: Tag must exist and be owned by the authenticated account. Template must exist and be active.
- **Output**: PDF binary (`application/pdf`), filename `FoundIt-Print-{templateId}.pdf`.

### Generate All PDFs (ZIP)

- **Input**: Tag ID (path). Auth token required.
- **Validation**: Tag must exist and be owned by the authenticated account. At least one active template must exist.
- **Output**: ZIP archive (`application/zip`), filename `FoundIt-Print-Templates.zip`. Each entry named `FoundIt-{TemplateName}-{Width}x{Height}mm.pdf`.

---

## Edge Cases and Error States

[Back to top](#print-templates)

- **Non-existent tag or template**: Returns 404.
- **Tag not owned by authenticated account**: Returns 404 (not 403, to avoid leaking existence).
- **No active templates**: ZIP generation returns 404 (null result from service).
- **Template inactive**: Individual PDF generation returns 404 (template query filters by `IsActive`).
- **Tag has no item assigned**: PDF still generates — the QR image will not include a family member name regardless of template flags.
- **Brand fonts not installed on server**: BrandedQrService falls back through Helvetica -> Arial -> DejaVu Sans -> first available system font. No error thrown.
- **Large number of templates**: ZIP generation loads all active templates into memory and generates all PDFs sequentially. No streaming or pagination.

> [!question] Claude:
> PDF generation does not check tag status. A Draft tag (before credit allocation and activation) can still produce PDFs. Is this a valid preview use case, or should generation be restricted to Active tags?

---

## Dependencies

[Back to top](#print-templates)

- [[Tags and QR Codes]] — QR code URL and tag ownership validation. PrintOrder references Tag with restrict-delete.
- [[Items]] — Item's `ShowNameOnTag` flag and `FamilyMember.DisplayName` determine whether a name appears on the branded QR.
- [[Family Members]] — DisplayName/Name used on branded QR labels when privacy toggle allows.
- [[Dashboard]] — Print Preview tab in ItemModal provides the user-facing download experience.
- [[Credit System and Cart]] — OrderItem is the parent of PrintOrder; ProductTemplate holds pricing.
- [[Categories]] — ProductCategory links print products to categories for catalogue browsing.
- [[Admin Price Catalogue]] (planned) — Will provide admin CRUD for PrintProduct, ProductTemplate, and template management.

---

## Gaps and Conflicts

[Back to top](#print-templates)

> [!review] Claude:
> **Template content flags are redundant with BrandedQrService output.** The `ShowBrandText`, `ShowTagline`, and `AllowName` flags exist on PrintTemplate but are never read by `BuildPdf`. Instead, BrandedQrService *always* renders the brand text and tagline, and conditionally renders the name based on the Item's `ShowNameOnTag` flag — not the template's `AllowName` flag. The template flags currently have no effect on PDF output. Either the flags should drive BrandedQrService behaviour, or they should be removed from the entity.

> [!review] Claude:
> **No crop marks rendered.** The previous design spec stated that PDFs include "bleed marks, crop marks." The implementation applies bleed padding but does not draw crop marks on the PDF. QuestPDF supports custom drawing that could add these.

> [!review] Claude:
> **PrintOrder has no API surface.** The entity, enum, and EF configuration are fully defined, but no controller, service, or DTO exists for PrintOrder. The "Order Prints" button in the dashboard shows a placeholder alert. The entire fulfilment workflow is unimplemented.

> [!review] Claude:
> **PrintProduct and ProductCategory have no API surface.** These catalogue entities exist in the database layer but cannot be managed or queried through any endpoint. The product catalogue is not exposed.

- **BrandedQrService hardcodes visual parameters** that should come from the Brand Config Tool. Colour values (#7fff4f, #000000, #8a8f9a, #ffffff), font choices (Fraunces, DM Sans), and layout ratios (QR is 420px of 600px canvas, logo is 20% of QR) are all inline constants.
- **No validation on template dimensions.** There is no minimum/maximum enforcement on WidthMm/HeightMm. A template with 0mm dimensions or extremely large values would produce a degenerate PDF.
- **PrintOrderStatus has no error states.** The linear Queued -> Printing -> Shipped -> Delivered progression cannot represent failed prints, returns, or cancellations.
- **ZIP generation is unbounded.** All active templates are loaded and rendered into memory. With many templates or large QR images, this could cause memory pressure. No pagination or streaming.
- **ProductTemplate has a surrogate `Id` PK** rather than a composite key on (PrintProductId, PrintTemplateId). This allows duplicate product-template combinations in the database — there is no unique constraint preventing the same product-template pair from being linked twice with different prices.
