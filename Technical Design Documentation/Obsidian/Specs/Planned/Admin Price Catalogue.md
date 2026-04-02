# Admin Price Catalogue

**GitHub Issue**: #29 — Feature: Admin price catalogue
**Phase**: 5 — Commerce
**Status**: Planned

## What It's Meant to Do

Provide an administrative interface for managing the product catalogue: print products (sticker, iron-on, sewn-in label), print templates linked to products with pricing, and credit bundles. Administrators set prices, toggle product availability, and manage the combinations of products and templates that customers can purchase.

## Acceptance Criteria (from issue)

- CRUD for print products and templates
- Product-template pricing combinations (ProductTemplate entity with per-combination pricing)
- Credit bundle management (name, credit count, price, currency, active flag, sort order)
- Active/inactive toggle for all catalogue items

## How It Relates to Existing Features

- [[Print Templates]] — templates already exist as entities and have a public list endpoint. This feature adds admin management and links templates to purchasable products.
- [[Tags and QR Codes]] — credits purchased through bundles are used to create tags
- [[Credit System and Cart]] — the catalogue defines what's available for purchase
- [[Print Orders and Fulfillment]] — print products define the physical output formats

## Open Questions

- Where does the admin UI live? A separate admin panel application, or a section within the existing [[Dashboard]]?
- Who has admin access? Is there a role system, or is it based on specific account flags?
- Should prices include VAT or be VAT-exclusive with VAT calculated at checkout?
- How are price changes handled for existing orders? Are orders locked to the price at time of purchase?
- The database entities already exist (PrintProduct, ProductTemplate, ProductCategory, CreditBundle) — do they need schema changes?
- DESIGN.md specifies admin endpoints under /v1/admin/* — should these be a separate controller group with role-based authorization?
