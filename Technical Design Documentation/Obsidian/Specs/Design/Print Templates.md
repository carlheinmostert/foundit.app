# Print Templates — Design

[Back to Design Specs](.)

---

## Table of Contents

- [Technical Approach](#technical-approach)
- [Data Model](#data-model)
- [API Contracts](#api-contracts)
- [Component Structure](#component-structure)
- [Key Decisions and Reasoning](#key-decisions-and-reasoning)
- [Known Tech Debt](#known-tech-debt)

---

## Technical Approach

[Back to top](#table-of-contents)

Print templates define the physical label layouts that parents use to produce FoundIt stickers, iron-on labels, and other tag formats. The system uses QuestPDF — a .NET library with a fluent composition API — to render print-ready PDFs with bleed marks, crop marks, and adaptive content based on template dimensions.

Templates are database entities managed by administrators. Each template defines a physical size, shape, and set of content flags (whether to show brand text, tagline, or the child's name). The [[Tags and QR Codes|tag]] endpoints accept a template ID and return a PDF tailored to that template's specifications.

The template system connects to commerce through a product-template linking model: print products (the thing a customer buys, like "Vinyl Sticker 5-pack") reference one or more templates (the layouts those stickers can be printed in). This separation allows flexible pricing and product bundling. See [[Credit System and Cart]] for the commerce layer.

---

## Data Model

[Back to top](#table-of-contents)

**PrintTemplate** entity:

- Id — Guid, primary key
- Name — string, human-readable label (e.g., "40mm Square", "60x25mm Rectangle")
- WidthMm — int, template width in millimetres
- HeightMm — int, template height in millimetres
- Shape — string: "Square" or "Rectangle"
- ShowBrandText — bool, whether to include "foundit.app" text on the label
- ShowTagline — bool, whether to include "Lost . Found . Returned" on the label
- AllowName — bool, whether the template has space for the family member's name
- BleedMm — int, default 2, the bleed area in millimetres around the trim edge
- IsActive — bool, controls visibility in the template listing
- SortOrder — int, controls display ordering
- CreatedAt — DateTime

**PrintProduct** entity:

- Id — Guid, primary key
- Name — string, the product name shown to customers (e.g., "Vinyl Sticker", "Iron-On Label")
- Description — string, product description
- ImageUrl — string, product image for the catalogue
- IsActive — bool, controls visibility
- SortOrder — int, controls display ordering

**ProductTemplate** (join entity linking products to templates with pricing):

- PrintProductId — Guid, foreign key to PrintProduct
- PrintTemplateId — Guid, foreign key to PrintTemplate
- Price — decimal, the price for this product-template combination
- Currency — string, default "ZAR", ISO currency code
- IsActive — bool

**ProductCategory** (join entity for catalogue organisation):

- Links PrintProducts to Categories for browsing and filtering in the product catalogue

**Relationships:**

- A PrintProduct has many PrintTemplates (through ProductTemplate)
- A PrintTemplate can belong to many PrintProducts (through ProductTemplate)
- A PrintProduct has many Categories (through ProductCategory)

---

## API Contracts

[Back to top](#table-of-contents)

**GET /v1/print-templates** — Public endpoint (no authentication required). Returns all active templates sorted by SortOrder. This allows marketing pages, the [[Finder Page]], and unauthenticated browsing to reference available print formats.

**GET /v1/tags/{id}/print/{templateId}** — Authenticated endpoint. Generates and returns a PDF binary for the specified [[Tags and QR Codes|tag]] using the specified template's dimensions and content flags. The PDF includes the branded QR code, any enabled text elements, and print marks (bleed and crop lines).

**GET /v1/tags/{id}/print/all** — Authenticated endpoint. Generates PDFs for all active templates and returns them as a ZIP archive. Useful for parents who want to download all formats and decide which to print.

---

## Component Structure

[Back to top](#table-of-contents)

**PrintTemplatesController** — REST controller with a single public GET endpoint for listing active templates.

**PrintAssetService** — The core PDF generation service. Receives a tag (with its QR image and associated item data) and a template configuration, then composes the PDF using QuestPDF's fluent layout API. Handles bleed area calculation, crop mark placement, QR code sizing relative to template dimensions, and conditional content rendering based on template flags (ShowBrandText, ShowTagline, AllowName).

**BrandedQrService** — Provides the QR code image data that PrintAssetService embeds in PDFs. See [[Tags and QR Codes]] for QR generation details.

**[[Dashboard]] Print Preview tab** — Within the ItemModal, the print preview tab shows a visual representation of available templates for the selected item. Users can preview the layout and download individual PDFs or the full ZIP archive.

---

## Key Decisions and Reasoning

[Back to top](#table-of-contents)

**QuestPDF over iText and PDFSharp.** QuestPDF provides a fluent C# API that maps naturally to layout composition — defining containers, columns, rows, and content elements in code rather than through coordinate-based positioning. This makes template rendering logic readable and maintainable. QuestPDF is also MIT-licensed for the features FoundIt needs, avoiding the commercial licensing complexity of iText.

**Bleed area as a configurable per-template parameter.** Professional print shops require bleed — artwork extending beyond the trim edge to prevent white borders from cutting inaccuracy. The standard bleed is 2-3mm, but different print methods may need different amounts. Making BleedMm a template field (defaulting to 2mm) allows each template to specify the appropriate bleed for its intended print method.

**Public template listing.** The template list endpoint requires no authentication. This allows the marketing website to show available print formats, the [[Finder Page]] to reference label types, and future catalogue browsing to display options before a user signs up. Template data contains no sensitive information.

**Template-Product separation.** Templates define physical layout (dimensions, shape, content flags). Products define what a customer purchases (name, description, price, image). A single product like "Vinyl Sticker Pack" might support multiple template sizes (40mm square, 60x25mm rectangle). Conversely, a single template size might be available across different product types (vinyl sticker, iron-on label). The ProductTemplate join entity captures the price for each specific combination, enabling flexible pricing — a 40mm vinyl sticker can cost differently from a 40mm iron-on label, even though they share a template.

---

## Known Tech Debt

[Back to top](#table-of-contents)

- No admin CRUD endpoints exist for managing templates, products, or product-template associations. These entities must currently be managed through direct database access or seed data. Admin endpoints are needed for the [[Admin Price Catalogue]] feature.
- No templates are seeded for specific real-world format types (sticker sheets, iron-on transfer paper, sewn-in labels). Only the generic template data structure exists. Specific templates need to be created based on actual print supplier specifications.
- PrintAssetService and BrandedQrService have no isolated tests. PDF generation is only tested manually by downloading and visually inspecting output. Automated tests could verify dimensions, content presence, and bleed calculations.
- Brand Config Tool visual parameters (colours, fonts, logo placement) are not automatically synced to the PDF generation pipeline. The values in BrandedQrService and PrintAssetService are hardcoded duplicates of what the Brand Config Tool defines. Changes to the brand configuration require manual code updates to keep PDFs in sync.
