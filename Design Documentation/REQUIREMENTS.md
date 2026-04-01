# FoundIt — Requirements Specification

> **Status**: Draft

---

## Version History
[Back to Table of Contents](#table-of-contents)

| Version | Date | Description |
|---------|------|-------------|
| 0.1 | 2026-03-29 | Initial requirements discovery — core product, business model, finder experience |
| 0.2 | 2026-03-29 | Resolved open questions, added dashboard requirements, price catalogue, T&C template |
| 0.3 | 2026-03-29 | Added version history, table of contents, and navigation back-links |
| 0.4 | 2026-03-29 | Set document status to Draft |
| 0.5 | 2026-03-29 | Updated TOC to include all heading levels including #### subheadings |
| 0.6 | 2026-03-29 | Renamed organisational tags to categories to avoid confusion with QR tags |
| 0.7 | 2026-03-29 | Contact details always optional (FIND-11, FIND-14). Added free tier: 5 self-print tags per new account (PAY-14) |
| 0.8 | 2026-03-29 | Demo feedback: removed item locking, added branded QR codes, per-item privacy toggles, hierarchical categories, catalogue & commerce model, print asset generation |

---

## Table of Contents

- [Version History](#version-history)
- [1. Product Overview](#1-product-overview)
- [2. User Roles](#2-user-roles)
  - [2.1 Account Holder (Owner)](#21-account-holder-owner)
  - [2.2 Family Member](#22-family-member)
  - [2.3 Finder](#23-finder)
  - [2.4 Admin / Operations](#24-admin--operations)
- [3. Functional Requirements](#3-functional-requirements)
  - [3.1 Authentication & Account Management](#31-authentication--account-management)
  - [3.2 Family Member Management](#32-family-member-management)
  - [3.3 Item Registration](#33-item-registration)
  - [3.4 Tag System](#34-tag-system)
    - [3.4.1 Branded QR Codes](#341-branded-qr-codes)
  - [3.5 Cart & Checkout](#35-cart--checkout)
  - [3.6 Physical Print Orders](#36-physical-print-orders)
  - [3.7 Catalogue & Commerce](#37-catalogue--commerce)
    - [3.7.1 Category Hierarchy](#371-category-hierarchy)
    - [3.7.2 Print Products & Templates](#372-print-products--templates)
    - [3.7.3 Credits & Purchasing](#373-credits--purchasing)
    - [3.7.4 Print Asset Generation](#374-print-asset-generation)
  - [3.8 Fulfillment Management (Admin)](#38-fulfillment-management-admin)
  - [3.9 Lost Item Declaration](#39-lost-item-declaration)
  - [3.10 Finder Experience (Scan Page)](#310-finder-experience-scan-page)
    - [3.10.1 Scan Page — Item NOT Marked as Lost](#3101-scan-page--item-not-marked-as-lost)
    - [3.10.2 Scan Page — Item Marked as Lost](#3102-scan-page--item-marked-as-lost)
    - [3.10.3 Scan Page — Submission Form](#3103-scan-page--submission-form)
    - [3.10.4 Scan Page — Deleted Account](#3104-scan-page--deleted-account)
  - [3.11 Owner Dashboard](#311-owner-dashboard)
  - [3.12 Scan Events & Notifications](#312-scan-events--notifications)
  - [3.13 Abuse Prevention](#313-abuse-prevention)
  - [3.14 MCP API Interface](#314-mcp-api-interface)
- [4. Non-Functional Requirements](#4-non-functional-requirements)
  - [4.1 Architecture](#41-architecture)
  - [4.2 Performance](#42-performance)
  - [4.3 Privacy & Security](#43-privacy--security)
  - [4.4 Internationalisation](#44-internationalisation)
- [5. Marketing / Landing Page](#5-marketing--landing-page)
- [6. Out of Scope (Future Requirements)](#6-out-of-scope-future-requirements)
- [7. Open Questions (Resolved)](#7-open-questions-resolved)
- [8. Recommended Next Steps](#8-recommended-next-steps)

---

## 1. Product Overview
[Back to Table of Contents](#table-of-contents)

FoundIt is a physical-to-digital lost-and-found system. Users register personal items, purchase logical QR tags, and apply them to belongings. When a finder scans a tag, they land on a lightweight web page that allows them to notify the owner — without downloading any software.

**Initial market**: Parents in South Africa tired of children losing items at school.

**Core loop**: Register → Tag → Lose → Scan → Notify → Owner retrieves item independently.

---

## 2. User Roles
[Back to Table of Contents](#table-of-contents)

### 2.1 Account Holder (Owner)
[Back to Table of Contents](#table-of-contents)
- Typically a parent managing belongings for the whole family
- Single login per account; one person manages everything
- Registers family members as sub-profiles
- Registers items, assigns them to family members
- Purchases tags, orders prints, manages notifications

### 2.2 Family Member
[Back to Table of Contents](#table-of-contents)
- A sub-profile within an account (e.g., children, spouse)
- Does not have login credentials
- Items are assigned to them by the account holder
- The account holder controls what display name is shown to finders per family member

### 2.3 Finder
[Back to Table of Contents](#table-of-contents)
- Any person who scans a QR tag on a found item
- No account required, no app download, no registration
- Interacts solely via a lightweight web page

### 2.4 Admin / Operations
[Back to Table of Contents](#table-of-contents)
- Internal team managing fulfillment, customer support, and system operations

---

## 3. Functional Requirements
[Back to Table of Contents](#table-of-contents)

### 3.1 Authentication & Account Management
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| AUTH-01 | Email/password registration and login |
| AUTH-02 | Social login: Facebook, Google, Apple, Twitter/X |
| AUTH-06 | Multiple auth methods can be linked to one account (e.g., Google + email/password for recovery) |
| AUTH-03 | Account deletion — deactivates all tags; scanned items show "account deleted" message |
| AUTH-04 | Terms & conditions acceptance at registration (content to be provided later) |
| AUTH-05 | Privacy policy acceptance at registration |

### 3.2 Family Member Management
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| FAM-01 | Account holder can add family members (name + display name for finder page) |
| FAM-02 | Account holder controls the display name shown to finders per family member |
| FAM-03 | Account holder can edit or remove family members |
| FAM-04 | Items can be reassigned from one family member to another |

### 3.3 Item Registration
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| ITEM-01 | Register items with: name/label, description (freeform), assigned family member |
| ITEM-02 | Optional multiple photos per item (not required). Maximum 5 photos per item, auto-compressed on upload |
| ITEM-03 | System-managed hierarchical categories. Two-level structure (L1/L2) maintained by admin. Self-referencing entity supports N levels, limited to 2 by business logic. Items must be assigned to a category at either level (required field). |
| ITEM-04 | Card-based UI with photo thumbnails for browsing items |
| ITEM-05 | Searchable item list with additive filtering by family member and category (e.g., "Johnny" + "School" shows only Johnny's school items) |
| ITEM-06 | Bulk registration flow — streamlined rapid-add mode (name, photo, assign, next) |
| ITEM-07 | Newly registered items are in "Draft" status until a tag is purchased |
| ITEM-08 | Items are fully editable after activation. Only credit consumption is permanent. Name, description, photos, categories, and privacy settings can be changed at any time. |
| ITEM-09 | Item statuses: Draft, Active, Lost, Found (archived) |

### 3.4 Tag System
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| TAG-01 | A tag is a logical entity: a unique opaque ID + QR code |
| TAG-02 | Tags are bound to a single item permanently |
| TAG-03 | Purchasing a tag activates the item (Draft → Active) |
| TAG-04 | QR code is viewable/downloadable immediately upon purchase (DIY option) |
| TAG-05 | Tags can be transferred to another user's account |
| TAG-06 | On transfer: item details are visible to the new owner but not editable |
| TAG-07 | QR code URL format: `foundit.com/item/{opaque_id}` — non-sequential, non-guessable |
| TAG-08 | Tags remain active indefinitely — no expiry. This is a product promise. |

#### 3.4.1 Branded QR Codes
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| QR-BRAND-01 | QR codes use FoundIt brand colours — lime green (#7fff4f) modules on black (#000) background, with FoundIt checkmark logo centred (Level H error correction, 30% coverage tolerance). |
| QR-BRAND-02 | "foundit.app" text in Fraunces 700 font below QR code, always shown. |
| QR-BRAND-03 | "Lost · Found · Returned" tagline in DM Sans below brand name, always shown. |
| QR-BRAND-04 | Optional family member display name below tagline, controlled by ShowNameOnTag per-item toggle. |

### 3.5 Cart & Checkout
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| PAY-01 | Cart can contain: new tag purchases + print orders (mixed) |
| PAY-02 | Per-tag pricing supported |
| PAY-03 | Bundle pricing supported (e.g., 10 tags for a discounted price) |
| PAY-10 | Admin-configurable price catalogue — ability to create/edit/disable pricing tiers and bundles. *Superseded by CreditBundle + PrintProduct + ProductTemplate model (see 3.7).* |
| PAY-11 | Price catalogue supports: individual tag price, custom bundles (e.g., 10-pack, 20-pack) with configurable discounts. *Now implemented via CreditBundle (CRED-01).* |
| PAY-12 | Print pricing configurable per physical format (sticker, iron-on, etc.). *Now implemented via ProductTemplate (PRINT-TMPL-02).* |
| PAY-13 | Reprint pricing configurable separately (reduced rate) |
| PAY-04 | Physical prints priced separately from logical tags |
| PAY-05 | Reprints available at reduced price |
| PAY-06 | Payment methods: credit card, Apple Pay, Google Pay |
| PAY-07 | Architecture must support adding regional payment providers later |
| PAY-08 | Multi-currency aware — launching with ZAR, expandable internationally |
| PAY-09 | No recurring fees / subscriptions (one-time purchase model) |
| PAY-14 | Every new account receives 5 free self-print QR tags (no credit card required). This is the primary acquisition hook. |

### 3.6 Physical Print Orders
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| PRINT-01 | Print orders are separate from tag purchases |
| PRINT-02 | Configurable tag type catalogue (sticker, iron-on, sewn-in label, future formats) |
| PRINT-03 | New physical formats can be added as vendors are onboarded |
| PRINT-04 | User selects format at print order time |
| PRINT-05 | Bulk print orders — primary ordering mechanism |
| PRINT-06 | Reprints can be ordered for any active tag in any available format |

### 3.7 Catalogue & Commerce
[Back to Table of Contents](#table-of-contents)

#### 3.7.1 Category Hierarchy
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| CAT-01 | Categories are system-managed, not user-created. Admin maintains the hierarchy. |
| CAT-02 | Category hierarchy is self-referencing (ParentId). L1 categories have no parent. L2 categories reference an L1 parent. |
| CAT-03 | Items can be linked to any category level. Linking to L1 (e.g. "Clothing") means the item belongs to the broad category. Linking to L2 (e.g. "Backpack") is more specific. |
| CAT-04 | Category assignment is required when creating an item. Without a category, print product recommendations cannot be made. |
| CAT-05 | L1 categories have monochrome line icons (admin-configurable). L2 categories have no icons. |
| CAT-06 | Category selector UI uses compact icon tiles for L1 with tooltip labels, and chip-style selectors for L2 (progressive disclosure). |

#### 3.7.2 Print Products & Templates
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| PRINT-PROD-01 | Print products (e.g. Vinyl Sticker, Iron-On, Sewn-In Label) are system-managed catalogue items linked to categories via ProductCategory. |
| PRINT-PROD-02 | Category-to-product linking determines which print products are available for items in that category (e.g. sewn-in labels for Clothing, not Electronics). |
| PRINT-TMPL-01 | Print templates define physical dimensions (width/height mm), shape (square/rectangle), and layout rules (which branding elements fit at that size). |
| PRINT-TMPL-02 | Product templates link a print product to a print template with a specific price. This is the purchasable SKU. |

#### 3.7.3 Credits & Purchasing
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| CRED-01 | Tag credits are purchased as credit bundles (e.g. 5-Pack, 10-Pack) via the shopping cart. Credits activate items (create tags). |
| CRED-02 | Print orders are purchased directly (not via credits) through a standard cart+checkout flow. |
| INV-01 | Invoices are generated automatically after payment, in parallel with print asset generation. 1:1 with Order. PDF downloadable. |
| ASSET-01 | Self-print download provides a ZIP of print-ready PDFs, one per available PrintTemplate size. Same assets used by our internal print shop. |

#### 3.7.4 Print Asset Generation
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| ASSET-02 | Print-ready PDFs contain vector art with bleed and crop marks. Generated from item's QR data + PrintTemplate dimensions + privacy settings. |
| ASSET-03 | Layout adapts by size: Small (≤30mm) = QR + logo only. Medium (30-60mm) = QR + logo + brand text. Large (60mm+) = QR + logo + brand + tagline + optional name. |

> **Deprecated**: The `PriceCatalogue` entity is replaced by `CreditBundle` + `PrintProduct` + `ProductTemplate`. The `TagOrder` entity is replaced by `Tag.ActivatedAt`.

### 3.8 Fulfillment Management (Admin)
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| FULL-01 | Admin dashboard for managing print jobs |
| FULL-02 | Order queue with status tracking |
| FULL-03 | Shipping tracking |
| FULL-04 | Mark orders as dispatched |
| FULL-05 | In-house fulfillment (not third-party integrated) |
| FULL-06 | Default turnaround SLA: 3-5 business days (South Africa) |

### 3.9 Lost Item Declaration
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| LOST-01 | Owner can toggle an active item to "Lost" status |
| LOST-02 | Optional financial reward can be set when marking as lost |
| LOST-03 | Reward amount can be updated at any time while item is lost |
| LOST-04 | Owner can mark a lost item as "Found" — resets to Active, removes reward |
| LOST-05 | Lost items can be archived if unrecovered for extended periods |

### 3.10 Finder Experience (Scan Page)
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| FIND-01 | QR scan opens a web page — no app download required |
| FIND-02 | Page must be ultra-lightweight and fast on poor mobile connectivity |
| FIND-03 | Server-side rendered with graceful fallbacks — core flow (view item, submit report) must work even if JavaScript fails to load. JS can be used freely but with fallback error handling for all critical paths |
| FIND-04 | **Every page load is recorded as a scan event** regardless of whether the finder submits |

#### 3.10.1 Scan Page — Item NOT Marked as Lost
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| FIND-05 | Shows item photo(s) if available, item description |
| FIND-06 | Message: the owner is unaware this item may be missing; please follow instructions |
| FIND-07 | "I Found This" button leads to submission form |

#### 3.10.2 Scan Page — Item Marked as Lost
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| FIND-08 | Shows item photo(s) and description with heightened urgency messaging |
| FIND-09 | Shows family member display name (as configured by owner): "[Display name] is missing this!" — only shown if ShowNameOnFinder is enabled for the item (PRIV-08) |
| FIND-10 | If reward is set: prominently displays reward amount |
| FIND-11 | If reward is set: reward amount motivates the finder to leave contact details, but contact is never required |

#### 3.10.3 Scan Page — Submission Form
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| FIND-12 | Required field: "Where is the item?" (free text) |
| FIND-13 | Optional: finder name |
| FIND-14 | Optional: finder contact (email or phone) — always optional, reward serves as motivation |
| FIND-15 | Optional: photo upload |
| FIND-16 | Optional: GPS location (progressive enhancement, requires JS + user permission) |
| FIND-17 | Submission must be resilient on flaky connections (queue and retry) |
| FIND-18 | Thank you confirmation screen after submission |

#### 3.10.4 Scan Page — Deleted Account
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| FIND-19 | If the owner's account has been deleted, display a message stating the account no longer exists |

### 3.11 Owner Dashboard
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| DASH-01 | Dashboard shows item cards with indicators for items that have scan events or reports |
| DASH-02 | Owner can **pin** lost items to the dashboard for quick visibility |
| DASH-03 | Clicking an item card opens a detail screen showing all activity |
| DASH-04 | Activity view distinguishes between **scans** (page loads, passive) and **reports** (finder submissions, active) |
| DASH-05 | Scans show: timestamp, approximate location (IP-based) |
| DASH-06 | Reports show: timestamp, location description, finder contact (if provided), message, photo (if provided) |
| DASH-07 | Chronological activity list per item — multiple scans and reports visible |
| DASH-08 | Scan events and reports have a read/unread status per item. Viewing the item detail marks activity as read. |
| DASH-09 | "Attention" filter on dashboard — auto-selected on login if items need attention. Shows items that are: lost, have unread scans, or have unread reports. |
| DASH-10 | Items in the Attention filter sort to the top of the item grid automatically |
| DASH-11 | No sidebar navigation — flat single-page layout with sticky header containing text links (Family, Orders, Settings), search, filters, and user profile |
| DASH-12 | Search and filter bar remains sticky/visible when scrolling the item grid |

### 3.12 Scan Events & Notifications
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| NOTIF-01 | Every scan (page load) is logged with timestamp and IP-based geolocation |
| NOTIF-02 | Scan events are visible to the owner in the dashboard against the item |
| NOTIF-03 | Finder submissions generate a richer notification with all submitted details |
| NOTIF-04 | Notification channels (in priority order for implementation): |
|  | 1. Web app notifications (MVP) |
|  | 2. Email |
|  | 3. SMS / WhatsApp (API integrations, later) |
|  | 4. Push notifications (when native app exists) |
| NOTIF-05 | Users can manage notification channel preferences |

### 3.13 Abuse Prevention
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| ABUSE-01 | Rate limiting on scan page submissions, particularly from the same IP |
| ABUSE-02 | QR codes use opaque, non-guessable IDs to prevent enumeration |

### 3.14 MCP API Interface
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| MCP-01 | The backend API should be wrapped in an MCP interface from the start |
| MCP-02 | Enables owners to query their data via AI tools (e.g., Claude) |
| MCP-03 | Supports natural language questions about items, scan activity, order history, etc. |
| MCP-04 | Serves as the primary analytics mechanism initially (over building custom dashboards) |

---

## 4. Non-Functional Requirements
[Back to Table of Contents](#table-of-contents)

### 4.1 Architecture
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| ARCH-01 | Clean API separation — isolated backend API consumed by all frontends |
| ARCH-02 | Owner web app — full-featured dashboard (API consumer) |
| ARCH-03 | Finder web page — ultra-lightweight, separate deployment, optimised for speed |
| ARCH-04 | Future mobile app slots in as another API consumer with no backend redesign |
| ARCH-05 | Responsive web design from the start — mobile-friendly owner dashboard |

### 4.2 Performance
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| PERF-01 | Finder page: minimal payload, server-side rendered, JS permitted with graceful fallbacks for core flow |
| PERF-02 | Finder page: must load and be functional on poor mobile connectivity |
| PERF-03 | Finder page: images lazy-loaded; core message and action button render first |
| PERF-04 | Finder page: submission tolerant of network interruptions (retry mechanism) |

### 4.3 Privacy & Security
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| PRIV-01 | Privacy-first design — a core selling point of the product |
| PRIV-02 | Finder never sees owner's personal details (email, phone, surname) |
| PRIV-03 | Owner controls what display name is shown per family member |
| PRIV-04 | POPIA compliance to be addressed (South African data protection law) |
| PRIV-05 | Terms & conditions and privacy policy acceptance at registration |
| PRIV-06 | Opaque, non-guessable tag URLs |
| PRIV-07 | Per-item toggle `ShowNameOnTag` (default: true) — controls whether family member display name appears on QR image and print labels. Always editable. |
| PRIV-08 | Per-item toggle `ShowNameOnFinder` (default: true) — controls whether family member display name appears on finder web page. Always editable. Independent of ShowNameOnTag. |

### 4.4 Internationalisation
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| I18N-01 | i18n framework wired in from the start |
| I18N-02 | English only at launch; additional languages added later |
| I18N-03 | No architectural decisions that prevent international expansion |

---

## 5. Marketing / Landing Page
[Back to Table of Contents](#table-of-contents)

| ID | Requirement |
|----|-------------|
| LAND-01 | Unauthenticated landing page at root URL explaining the product |
| LAND-02 | Clear call-to-action: register / log in |
| LAND-03 | Standard e-commerce style landing page |

---

## 6. Out of Scope (Future Requirements)
[Back to Table of Contents](#table-of-contents)

| Item | Notes |
|------|-------|
| Native mobile app | Future; architecture supports it via API |
| In-app messaging between finder and owner | Privacy-preserving thread without revealing personal details |
| Cross-family tag transfer | Move a tag + item from one account to another |
| Reward payment facilitation | Rewards are promises managed outside the system |
| Community features / ratings | No community model initially |
| Custom analytics dashboards | MCP interface serves as primary analytics tool initially |
| Notification throttling/digest | Not needed initially; users manage preferences |
| Advanced fulfillment integrations | In-house only for now |
| POPIA compliance audit | Framework in place, full audit later |

---

## 7. Open Questions (Resolved)
[Back to Table of Contents](#table-of-contents)

| # | Question | Resolution |
|---|----------|------------|
| 1 | Reward liability | T&C template drafted (see `TERMS_AND_CONDITIONS.md`). To be reviewed by legal counsel. |
| 2 | Tag pricing | Resolved as requirement: admin-configurable price catalogue (PAY-10 through PAY-13). Specific prices TBD. |
| 3 | Print turnaround SLA | 3-5 business days within South Africa (FULL-06). |
| 4 | Photo storage limits | Max 5 photos per item, auto-compressed on upload (ITEM-02). |
| 5 | Account recovery | Multiple auth methods linkable to one account (AUTH-06). |
| 6 | Tag expiry | Tags never expire. T&Cs cover service continuity risk. |
| 7 | Multiple scan sources | Chronological activity list per item, distinguishing scans from reports (DASH-04 through DASH-07). |

---

## 8. Recommended Next Steps
[Back to Table of Contents](#table-of-contents)

1. **`/sc:design`** — System architecture, API design, data model
2. **`/sc:workflow`** — Implementation plan and phasing
3. **Wireframes** — Finder page (both states), owner dashboard, registration flow
4. **Legal** — Terms & conditions, privacy policy drafting
5. **Pricing model** — Tag pricing, bundle tiers, print pricing
