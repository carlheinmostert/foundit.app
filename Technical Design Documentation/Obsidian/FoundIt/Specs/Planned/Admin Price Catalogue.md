# Admin Price Catalogue

**GitHub Issue**: #29 — Feature: Admin price catalogue (closed 2026-04-08)
**Phase**: 5 — Commerce
**Status**: Built (PR #50, merged 2026-04-08)

## What It Does

Administrative interface for managing the product catalogue at `/admin`. Accessible from the Admin Hub which provides card-based navigation to all catalogue entities.

## Entities Managed

| Entity | UI Page | API Controller |
|--------|---------|---------------|
| Categories | `/admin/categories` — tree editor with inline rename | `AdminCategoriesController` |
| Print Products | `/admin/print-products` → `/admin/print-products/{id}` | `AdminPrintProductsController` |
| Print Templates | `/admin/print-templates` → `/admin/print-templates/{id}` | `AdminPrintTemplatesController` |
| Credit Bundles | `/admin/credit-bundles` → `/admin/credit-bundles/{id}` | `AdminCreditBundlesController` |
| Pricing Matrix | `/admin/pricing` — grid of products × templates with inline price editing | `AdminProductTemplatesController` |
| Product Categories | `/admin/product-categories` — checkbox grid mapping categories to products | `AdminProductCategoriesController` |
| Tag Variants | `/admin/tag-variants` → `/admin/tag-variants/{id}` (pre-existing) | `AdminTagVariantsController` |

## UI Pattern

All entity editors follow the [[Entity Standard Form Pattern]]:
- Immediate create on `/new` (POST, then NavigateTo `/{id}` with `replace: true`)
- Auto-save via `@bind-Value:after="Save"` with `_initialized` guard to prevent premature saves
- Inline toast notifications (success/error)
- Abandonment cleanup (`OnLocationChanged` deletes entity if `_hasEdits == false`)
- `OnParametersSetAsync` for route param changes (not `OnInitializedAsync`)
- Breadcrumb-as-header navigation

## How It Relates to Other Features

- [[Print Templates]] — templates are managed here and used in PDF generation
- [[Tags and QR Codes]] — credits purchased through bundles are used to create tags
- [[Credit System and Cart]] — the catalogue defines what's available for purchase
- [[Print Orders and Fulfillment]] — print products define the physical output formats
- [[Categories]] — L1/L2 hierarchy managed here with CategoryIcons SVGs

## Resolved Open Questions

- **Where does the admin UI live?** — Section within the existing Dashboard at `/admin`
- **Who has admin access?** — `[Authorize]` attribute; role-based restrictions deferred to later
- **VAT handling?** — Prices entered in ZAR, VAT handling deferred to checkout
- **Schema changes needed?** — No, all entities already existed. Only admin API endpoints and DTOs were added.
- **Controller group?** — Yes, all under `/v1/admin/*` with separate controllers per entity
