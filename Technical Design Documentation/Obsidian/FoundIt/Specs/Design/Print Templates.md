# Print Templates — Design

[Back to Design Specs](.)

---

## Table of Contents

- [Technical Approach](#technical-approach)
- [Data Model](#data-model)
- [Entity Context Diagram](#entity-context-diagram)
- [API Contracts](#api-contracts)
- [Component Structure](#component-structure)
- [PDF Generation Pipeline](#pdf-generation-pipeline)
- [PrintOrder State Machine](#printorder-state-machine)
- [Key Decisions and Reasoning](#key-decisions-and-reasoning)
- [Known Tech Debt](#known-tech-debt)

---

## Technical Approach

[Back to top](#table-of-contents)

Print templates define the physical label layouts that parents use to produce FoundIt stickers, iron-on labels, and other tag formats. The system uses QuestPDF — a .NET library with a fluent composition API — to render print-ready PDFs with bleed areas and adaptive content based on template dimensions.

Templates are database entities managed by administrators. Each template defines a physical size (mm), shape, and a set of content flags (whether to show brand text, tagline, or the child's name). The [[Tags and QR Codes|tag]] endpoints accept a template ID and return a PDF tailored to that template's specifications.

The template system connects to commerce through a product-template linking model: print products (the thing a customer buys, like "Vinyl Sticker 5-pack") reference one or more templates (the layouts those stickers can be printed in). This separation allows flexible pricing and product bundling. See [[Credit System and Cart]] for the commerce layer.

Fulfilment is tracked through [[PrintOrder]], which links an [[OrderItem]] one-to-one with a [[Tags and QR Codes|Tag]] and progresses through a linear status state machine (Queued, Printing, Shipped, Delivered).

---

## Data Model

[Back to top](#table-of-contents)

### PrintTemplate

| Column | Type | Constraints | Notes |
|---|---|---|---|
| Id | Guid | PK | |
| Name | string | required, max 100 | Human-readable label, e.g. "40mm Square" |
| WidthMm | int | required | Template width in millimetres |
| HeightMm | int | required | Template height in millimetres |
| Shape | string | required, max 20, default "Square" | "Square" or "Rectangle" |
| ShowBrandText | bool | | Include "foundit.app" text on label |
| ShowTagline | bool | | Include "LOST . FOUND . RETURNED" on label |
| AllowName | bool | | Template has space for the family member's name |
| BleedMm | int | default 2 | Bleed area in mm around the trim edge |
| IsActive | bool | default true | Controls visibility in template listing |
| SortOrder | int | | Controls display ordering |
| CreatedAt | DateTime | server default CURRENT_TIMESTAMP | |

**Table**: `print_templates`
**Relationships**: Has many [[#ProductTemplate]] (cascade delete).

### PrintProduct

| Column | Type | Constraints | Notes |
|---|---|---|---|
| Id | Guid | PK | |
| Name | string | required, max 100 | Product name shown to customers |
| Description | string? | max 500 | Product description |
| ImageUrl | string? | max 500 | Product image for catalogue |
| IsActive | bool | default true | Controls visibility |
| SortOrder | int | | Controls display ordering |
| CreatedAt | DateTime | server default CURRENT_TIMESTAMP | |
| UpdatedAt | DateTime | | |

**Table**: `print_products`
**Relationships**: Has many [[#ProductTemplate]] (cascade delete), has many [[#ProductCategory]] (cascade delete).

### ProductTemplate

Join entity linking products to templates with per-combination pricing.

| Column | Type | Constraints | Notes |
|---|---|---|---|
| Id | Guid | PK | |
| PrintProductId | Guid | FK to PrintProduct | |
| PrintTemplateId | Guid | FK to PrintTemplate | |
| Price | decimal | precision 10,2 | Price for this product-template combination |
| Currency | string | required, max 3, default "ZAR" | ISO currency code |
| IsActive | bool | default true | |
| CreatedAt | DateTime | server default CURRENT_TIMESTAMP | |

**Table**: `product_templates`

### ProductCategory

Join entity linking print products to categories for catalogue organisation.

| Column | Type | Constraints | Notes |
|---|---|---|---|
| CategoryId | Guid | FK to Category, composite PK | |
| PrintProductId | Guid | FK to PrintProduct, composite PK | |

**Table**: `product_categories`
**Delete behaviour**: Cascade on both sides.

### PrintOrder

Tracks the fulfilment lifecycle for a physical print job linked to a purchased order item.

| Column | Type | Constraints | Notes |
|---|---|---|---|
| Id | Guid | PK | |
| OrderItemId | Guid | FK to OrderItem, 1:1 unique | |
| TagId | Guid | FK to Tag | Delete restricted (tag must not be deleted while order exists) |
| Format | string | required, max 50 | Print format descriptor |
| Status | PrintOrderStatus | required, stored as string | Enum: Queued, Printing, Shipped, Delivered |
| TrackingNumber | string? | max 100 | Shipping tracking number, populated at Shipped |
| CreatedAt | DateTime | server default CURRENT_TIMESTAMP | |
| UpdatedAt | DateTime | | |

**Table**: `print_orders`
**Relationships**: One-to-one with OrderItem (cascade delete). Many-to-one with [[Tags and QR Codes|Tag]] (restrict delete).

### PrintOrderStatus Enum

```csharp
public enum PrintOrderStatus
{
    Queued,    // Order placed, awaiting print
    Printing,  // Being produced
    Shipped,   // In transit, TrackingNumber populated
    Delivered  // Received by customer (terminal)
}
```

Stored as a string column in the database via EF Core `HasConversion<string>()`.

---

## Entity Context Diagram

[Back to top](#table-of-contents)

![[print-templates-context.svg]]

Gold entities belong to the **Catalogue** zone (product definitions and categorisation). Magenta entities belong to the **Print** zone (template layouts, fulfilment).

---

## API Contracts

[Back to top](#table-of-contents)

### Template Listing

**GET /v1/print-templates** — Public endpoint (`[AllowAnonymous]`). Returns all active templates sorted by SortOrder. Response is `List<PrintTemplateDto>`.

PrintTemplateDto fields: `Id`, `Name`, `WidthMm`, `HeightMm`, `Shape`, `ShowBrandText`, `ShowTagline`, `AllowName`, `BleedMm`, `SortOrder`.

> [!question] Claude:
> The DTO omits `IsActive` and `CreatedAt`. This is intentional — the endpoint filters to active-only, so the flag is redundant in the response. Is there a case where the dashboard needs to know about inactive templates (e.g. admin views)?

### PDF Generation

**GET /v1/tags/{id}/print/{templateId}** — Authenticated. Generates and returns a PDF binary (`application/pdf`) for the specified [[Tags and QR Codes|tag]] using the specified template's dimensions and content flags. Ownership is validated via `accountId` extracted from the auth token.

- Returns `401` if not authenticated.
- Returns `404` if tag not found, tag not owned by account, or template not found/inactive.
- Response header includes `Content-Disposition` with filename `FoundIt-Print-{templateId}.pdf`.

**GET /v1/tags/{id}/print/all** — Authenticated. Generates PDFs for all active templates and returns them as a ZIP archive (`application/zip`). Each entry is named `FoundIt-{TemplateName}-{Width}x{Height}mm.pdf`.

- Returns `404` if tag not found or no active templates exist.
- Response filename: `FoundIt-Print-Templates.zip`.

> [!question] Claude:
> Neither print endpoint checks whether the tag is in an Active state. A tag in Draft status (before credit allocation) can still generate PDFs. Is this intentional to allow preview before activation?

---

## Component Structure

[Back to top](#table-of-contents)

### API Layer

**PrintTemplatesController** (`v1/print-templates`) — Single `[AllowAnonymous]` GET endpoint. Uses `AppDbContext` directly (no service layer). Queries active templates, projects to `PrintTemplateDto`, returns with `AsNoTracking()`.

**TagsController** (print endpoints at `v1/tags/{id}/print/...`) — Two authenticated GET endpoints that delegate to `PrintAssetService`. Injects the service via `[FromServices]`.

**PrintAssetService** — Core PDF generation service. Constructor-injected with `AppDbContext` and `IConfiguration` (for `FinderBaseUrl`). Creates `BrandedQrService` inline (not DI-registered). Key methods:

- `GeneratePdfAsync(accountId, tagId, templateId)` — loads tag (with Item and FamilyMember includes) and template, generates branded QR, builds PDF. Returns `byte[]?` (null on not-found).
- `GenerateAllPdfsZipAsync(accountId, tagId)` — loads tag, loads all active templates, generates QR once, builds a PDF per template, packages into a ZIP. Returns `byte[]?`.
- `BuildPdf(qrImagePng, template)` — static method. Converts mm to points (1mm = 2.835pt), calculates total page size including bleed, composes QuestPDF document with centred QR image fitting the content area.

**BrandedQrService** — Generates branded QR code PNG images. Uses QRCoder for the raw QR matrix, SixLabors.ImageSharp for compositing. Renders:
1. Lime (#7fff4f) modules on black (#000000) background.
2. White circle with lime checkmark logo in QR centre.
3. "foundit.app" in Fraunces Bold 32pt (white).
4. "LOST . FOUND . RETURNED" tagline in DM Sans 14pt (grey #8a8f9a).
5. Optional family member name with grey divider line (DM Sans 18pt, white).

Font resolution: tries brand fonts (Fraunces, DM Sans), falls back to Helvetica, Arial, DejaVu Sans, then first available system font.

> [!review] Claude:
> `BrandedQrService` is instantiated inline (`new()`) in `PrintAssetService` rather than registered in DI. This prevents mocking for unit tests and means the branded QR service cannot access configuration or other DI services. Consider registering it as a singleton.

### Dashboard Layer

**ItemModal.razor** — Contains the Print Preview tab, visible when the item has an assigned tag. Key behaviours:

- **Tab activation**: Selecting the "Print Preview" tab triggers `SelectPrintTab()`, which lazily loads templates from `GET /v1/print-templates` (cached in `_printTemplates` for the modal session).
- **Template carousel**: Renders each template as a card showing a QR preview image (from `_qrImageUrl`), template name, dimensions, and feature badges (Brand, Tagline, Name).
- **Individual download**: `DownloadPrintPdf(templateId, name)` fetches the PDF as bytes via `GET /v1/tags/{tagId}/print/{templateId}`, converts to base64, and triggers a browser download via JS interop (`downloadFileFromBase64`).
- **Bulk download**: `DownloadAllPrintPdfs()` fetches the ZIP via `GET /v1/tags/{tagId}/print/all` and triggers download.
- **"Order Prints" button**: Present in the modal but currently shows a JS alert placeholder ("Print ordering coming soon!"). No commerce integration yet.

---

## PDF Generation Pipeline

[Back to top](#table-of-contents)

```
User clicks "Download" in Print Preview tab
        |
        v
Dashboard fetches GET /v1/tags/{tagId}/print/{templateId}
        |
        v
TagsController.GetPrintPdf() -> PrintAssetService.GeneratePdfAsync()
        |
        v
Load Tag (with Item.FamilyMember) + Load PrintTemplate
        |
        v
BrandedQrService.Generate(finderUrl, familyMemberName?, showNameOnTag)
  - QRCoder generates raw QR matrix (ECC Level H)
  - ImageSharp composites: black canvas, lime QR, white circle + lime checkmark,
    "foundit.app", tagline, optional name with divider
  - Returns PNG byte[]
        |
        v
PrintAssetService.BuildPdf(qrPng, template)
  - Convert WidthMm/HeightMm to points (x 2.835)
  - Total page = content + bleed on all sides
  - QuestPDF document: single page, zero margin, bleed padding, centred QR image
  - Returns PDF byte[]
        |
        v
Controller returns File(pdf, "application/pdf")
```

The QR URL format is `{FinderBaseUrl}/item/{tag.OpaqueId}` — using the tag's opaque ID, not its GUID, for privacy.

---

## PrintOrder State Machine

[Back to top](#table-of-contents)

![[printorder-states.svg]]

| Transition | Trigger | Side Effects |
|---|---|---|
| (init) -> Queued | OrderItem created for a print product | PrintOrder row created |
| Queued -> Printing | Fulfilment operator begins production | UpdatedAt set |
| Printing -> Shipped | Operator marks as shipped | TrackingNumber populated, UpdatedAt set |
| Shipped -> Delivered | Delivery confirmed | UpdatedAt set (terminal state) |

> [!question] Claude:
> The enum is a simple linear progression with no cancelled/failed states. If a print job fails or is returned, there is no way to represent that. Should a `Cancelled` or `Failed` status be added?

---

## Key Decisions and Reasoning

[Back to top](#table-of-contents)

**QuestPDF over iText and PDFSharp.** QuestPDF provides a fluent C# API that maps naturally to layout composition — containers, columns, rows, and content elements in code rather than coordinate-based positioning. This makes template rendering logic readable and maintainable. QuestPDF is MIT-licensed for the features FoundIt needs, avoiding the commercial licensing complexity of iText.

**Bleed area as a configurable per-template parameter.** Professional print shops require bleed — artwork extending beyond the trim edge to prevent white borders from cutting inaccuracy. The standard is 2-3mm but different print methods may need different amounts. Making `BleedMm` a template field (defaulting to 2mm) allows each template to specify the appropriate bleed for its intended print method.

**Public template listing.** The template list endpoint requires no authentication. This allows the marketing website to show available print formats, the [[Finder Page]] to reference label types, and future catalogue browsing to display options before a user signs up. Template data contains no sensitive information.

**Template-Product separation.** Templates define physical layout (dimensions, shape, content flags). Products define what a customer purchases (name, description, price, image). A single product like "Vinyl Sticker Pack" might support multiple template sizes. Conversely, a single template size might be available across different product types. The ProductTemplate join entity captures the price for each specific combination, enabling flexible pricing — a 40mm vinyl sticker can cost differently from a 40mm iron-on label.

**PrintOrder linked 1:1 to OrderItem, not to ProductTemplate.** The PrintOrder tracks fulfilment for a specific purchased line item, not a catalogue entry. The OrderItem already captures what was bought (format, price, quantity). PrintOrder adds the fulfilment state (status, tracking) and the specific tag to print. The Tag FK uses restrict-delete to prevent orphaning a print order whose physical label is in transit.

**BrandedQR uses ECC Level H.** Error Correction Level H (30% recovery) is chosen because the QR code has a logo overlay in its centre, which destroys a portion of the data modules. Level H provides enough redundancy for reliable scanning despite the logo.

---

## Known Tech Debt

[Back to top](#table-of-contents)

- **No admin CRUD endpoints** exist for managing templates, products, or product-template associations. These entities must currently be managed through direct database access or seed data. Admin endpoints are needed for the [[Admin Price Catalogue]] feature.
- **No specific templates seeded** for real-world format types (sticker sheets, iron-on transfer paper, sewn-in labels). Only the generic data structure exists. Templates need creation based on actual print supplier specifications.
- **PrintAssetService and BrandedQrService have no isolated tests.** PDF generation is only tested manually by downloading and inspecting output. Automated tests could verify dimensions, content presence, and bleed calculations.
- **Brand Config Tool values not synced to PDF pipeline.** Visual parameters (colours, fonts, logo placement) in BrandedQrService and PrintAssetService are hardcoded. Changes to the Brand Config Tool require manual code updates to keep PDFs in sync.
- **BrandedQrService not DI-registered.** It is instantiated inline in PrintAssetService (`new BrandedQrService()`), preventing injection of configuration and blocking isolated testing.
- **BuildPdf renders QR only.** The `BuildPdf` method centres the QR image in the content area but does not use the template's `ShowBrandText`, `ShowTagline`, or `AllowName` flags. These flags exist on the entity but the PDF composition ignores them — the branded QR image already contains those elements baked in by BrandedQrService. This means template flags are redundant with what BrandedQrService always renders.
- **No crop marks in PDF output.** The existing design spec mentions crop marks but `BuildPdf` does not render them — it only applies bleed padding around the QR image.
- **PrintOrder has no API endpoints.** The entity and configuration exist but no controller or service exposes CRUD or status-transition operations. Fulfilment workflow is not yet implemented.
- **No cancelled/failed state** in PrintOrderStatus enum. Linear-only progression cannot represent failed prints or returns.
