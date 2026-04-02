# FoundIt — Implementation Workflow

> **Status**: Draft

---

## Version History
[Back to Table of Contents](#table-of-contents)

| Version | Date | Description |
|---------|------|-------------|
| 0.1 | 2026-03-29 | Initial implementation workflow — 6 phases from project scaffold to launch readiness |
| 0.2 | 2026-03-31 | Phase 4 marked complete (demo2 tag) — all checkpoint criteria verified |

---

## Table of Contents

- [Version History](#version-history)
- [Glossary](#glossary)
- [1. Overview](#1-overview)
- [2. Phase 1 — Foundation](#2-phase-1--foundation)
  - [2.1 Project Scaffold](#21-project-scaffold)
  - [2.2 Database & Entity Framework](#22-database--entity-framework)
  - [2.3 Authentication](#23-authentication)
  - [2.4 Checkpoint 1](#24-checkpoint-1)
- [3. Phase 2 — Core Domain](#3-phase-2--core-domain)
  - [3.1 Family Members](#31-family-members)
  - [3.2 Items & Categories](#32-items--categories)
  - [3.3 Image Processing & Storage](#33-image-processing--storage)
  - [3.4 Tags & QR Codes](#34-tags--qr-codes)
  - [3.5 Checkpoint 2](#35-checkpoint-2)
- [4. Phase 3 — Finder Experience](#4-phase-3--finder-experience)
  - [4.1 Finder Page (Razor Pages)](#41-finder-page-razor-pages)
  - [4.2 Scan Events & Reports](#42-scan-events--reports)
  - [4.3 Notifications (Web)](#43-notifications-web)
  - [4.4 Checkpoint 3](#44-checkpoint-3)
- [5. Phase 4 — Owner Dashboard](#5-phase-4--owner-dashboard)
  - [5.1 Dashboard Layout & Navigation](#51-dashboard-layout--navigation)
  - [5.2 Item Cards & Filtering](#52-item-cards--filtering)
  - [5.3 Item Detail Panel](#53-item-detail-panel)
  - [5.4 Item Registration & Bulk Add](#54-item-registration--bulk-add)
  - [5.5 Lost Declaration & Rewards](#55-lost-declaration--rewards)
  - [5.6 Family Management Page](#56-family-management-page)
  - [5.7 Checkpoint 4](#57-checkpoint-4)
- [6. Phase 5 — Commerce](#6-phase-5--commerce)
  - [6.1 Price Catalogue (Admin)](#61-price-catalogue-admin)
  - [6.2 Credit System & Cart](#62-credit-system--cart)
  - [6.3 Payment Integration](#63-payment-integration)
  - [6.4 Print Orders & Fulfillment Dashboard](#64-print-orders--fulfillment-dashboard)
  - [6.5 Checkpoint 5](#65-checkpoint-5)
- [7. Phase 6 — Launch Readiness](#7-phase-6--launch-readiness)
  - [7.1 Landing Page](#71-landing-page)
  - [7.2 Onboarding Flow](#72-onboarding-flow)
  - [7.3 MCP Interface](#73-mcp-interface)
  - [7.4 OpenAPI Documentation](#74-openapi-documentation)
  - [7.5 i18n Framework](#75-i18n-framework)
  - [7.6 Security Hardening](#76-security-hardening)
  - [7.7 Deployment](#77-deployment)
  - [7.8 Checkpoint 6 — Launch Ready](#78-checkpoint-6--launch-ready)
- [8. Dependency Map](#8-dependency-map)
- [9. What Is NOT in This Plan](#9-what-is-not-in-this-plan)

---

## Glossary
[Back to Table of Contents](#table-of-contents)

| Term | Full Name | Plain English |
|------|-----------|---------------|
| EF Core | Entity Framework Core | A tool that lets developers work with databases using C# code instead of writing raw database queries |
| DI | Dependency Injection | A design pattern where components receive their dependencies from outside, making code easier to test and swap |
| JWT | JSON Web Token | A secure, compact token used to verify a user's identity between systems |
| SSR | Server-Side Rendering | The server builds the complete web page before sending it to the browser |
| MCP | Model Context Protocol | A standard that allows AI tools to interact with external data and services |
| CRUD | Create, Read, Update, Delete | The four basic operations for managing data |
| SignalR | SignalR | A .NET library for adding real-time features like live notifications |
| Scaffold | Project Scaffold | The initial project setup — folder structure, configuration files, and base code |

---

## 1. Overview
[Back to Table of Contents](#table-of-contents)

This plan breaks the FoundIt MVP into **6 phases**, ordered by dependency. Each phase builds on the previous one. No phase can start until its dependencies are complete.

**Guiding principles:**
- Build the API first, then the UI that consumes it
- Get data flowing end-to-end as early as possible
- The finder page is the product's core moment — build and test it early
- Commerce (payments, credits) comes after the core domain works
- Polish (landing page, onboarding, MCP) comes last

**Each phase ends with a checkpoint** — a concrete, testable milestone where you can verify everything works before moving on.

---

## 2. Phase 1 — Foundation
[Back to Table of Contents](#table-of-contents)

**Goal:** A running API with a database, authentication, and the ability to register and log in.

**Duration estimate:** Not provided (focus on what, not when).

### 2.1 Project Scaffold
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Create .NET 10 solution | ARCH-01 | Solution with separate projects: `FoundIt.Api` (ASP.NET Core), `FoundIt.Web` (Blazor Server + MudBlazor), `FoundIt.Finder` (Razor Pages), `FoundIt.Shared` (shared models/DTOs) |
| 2 | Configure PostgreSQL connection | — | EF Core + Npgsql provider, connection string in configuration |
| 3 | Set up project structure | — | Folders: Controllers/Endpoints, Services, Models, Data, Migrations |
| 4 | Add NuGet packages | — | EF Core, Npgsql, ASP.NET Core Identity, MudBlazor, QRCoder, Nanoid.Net, ImageSharp, System.Text.Json |
| 5 | Configure middleware pipeline | — | Authentication, authorisation, CORS, rate limiting, OpenAPI, error handling (ProblemDetails) |
| 6 | Set up Git branching strategy | — | Main branch protection, feature branches |
| 7 | Add .gitignore | — | .NET template + `uploads/` directory for local file storage |

### 2.2 Database & Entity Framework
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Create all entity classes | — | All 15 entities + 1 join table as defined in the class diagram (DESIGN.md section 3.1) |
| 2 | Create all enumerations | — | AccountStatus, ItemStatus, TagStatus, ScanEventType, OrderStatus, OrderItemType, PrintOrderStatus, TagOrderStatus, PriceCatalogueType, NotificationType |
| 3 | Configure DbContext | — | Entity relationships, constraints (unique tag per item, unique category name per account), indexes |
| 4 | Create initial migration | — | Generate and apply the full schema |
| 5 | Add seed data | — | Default price catalogue entries (can be empty initially), admin account |

### 2.3 Authentication
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Configure ASP.NET Core Identity | AUTH-01 | User manager, password hashing, account lockout |
| 2 | Implement email/password registration | AUTH-01, AUTH-04, AUTH-05 | Registration endpoint with T&C and privacy policy acceptance timestamps |
| 3 | Implement email/password login | AUTH-01 | Login endpoint returning JWT access + refresh tokens |
| 4 | Configure JWT bearer authentication | — | Short-lived access tokens (15min), refresh tokens (7 days) |
| 5 | Implement token refresh | — | Refresh endpoint |
| 6 | Configure OAuth providers | AUTH-02 | Google, Facebook, Apple, Twitter/X via ASP.NET Core OAuth middleware |
| 7 | Implement social login endpoint | AUTH-02 | Accept provider + token, create or link account |
| 8 | Implement account linking | AUTH-06 | Link/unlink additional providers to existing account |
| 9 | Implement account deletion | AUTH-03 | Soft delete, deactivate all tags, cascade |
| 10 | Implement GET/PATCH /auth/me | — | Get and update current account details |
| 11 | Add admin role | — | Role-based authorisation with `[Authorize(Roles = "Admin")]` |

### 2.4 Checkpoint 1
[Back to Table of Contents](#table-of-contents)

**You can verify Phase 1 is complete when:**
- [ ] The API starts and connects to PostgreSQL
- [ ] You can register a new account with email/password via Swagger
- [ ] You can log in and receive a JWT token
- [ ] You can call GET /auth/me with the token and see your account
- [ ] You can register via a social provider (at least Google)
- [ ] You can link a second auth provider to the same account
- [ ] You can delete your account and verify soft-delete in the database

---

## 3. Phase 2 — Core Domain
[Back to Table of Contents](#table-of-contents)

**Goal:** Family members, items, categories, photos, tags, and QR codes all working via the API.

### 3.1 Family Members
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement family member CRUD endpoints | FAM-01, FAM-02, FAM-03 | Name + display name, scoped to authenticated account |
| 2 | Implement item reassignment | FAM-04 | PATCH endpoint to change family_member_id on an item |

### 3.2 Items & Categories
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement item CRUD endpoints | ITEM-01, ITEM-07, ITEM-09 | Create (draft status), read, list with filters |
| 2 | Implement item locking logic | ITEM-08 | Reject updates when `locked_at` is set. Enforce in service layer. |
| 3 | Implement bulk item creation | ITEM-06 | POST /items/bulk — accept array of items, create all as drafts |
| 4 | Implement category CRUD | ITEM-03 | Create, list, delete categories. Unique per account. |
| 5 | Implement item-category assignment | ITEM-03 | Assign/remove categories from items via join table |
| 6 | Implement item list filtering | ITEM-05 | Filter by status, family_member_id, category_id. Additive (AND). |
| 7 | Implement item pin/unpin | DASH-02 | POST/DELETE /items/:id/pin |

### 3.3 Image Processing & Storage
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Create IFileStorageService interface | ARCH-03 | SaveAsync, DeleteAsync, GetUrlAsync |
| 2 | Implement LocalFileStorageService | — | Save to `/var/foundit/uploads/`, serve via static files middleware |
| 3 | Implement image processing pipeline | ITEM-02 | ImageSharp: validate type/size, compress to WebP (full 1200px + thumb 300px), max 5 per item |
| 4 | Implement photo upload endpoint | ITEM-02 | POST /items/:id/photos — multipart upload |
| 5 | Implement photo delete and reorder | — | DELETE /items/:id/photos/:photoId, PATCH /items/:id/photos/reorder |

### 3.4 Tags & QR Codes
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement tag creation | TAG-01, TAG-02, TAG-03 | Create tag with NanoID opaque_id, bind to item, set item status to Active, set locked_at |
| 2 | Implement QR code generation | TAG-04, TAG-07 | QRCoder generates QR for `https://foundit.app/item/{opaque_id}`, store as file via IFileStorageService |
| 3 | Implement QR download endpoint | TAG-04 | GET /tags/:id/qr — return PNG. GET /tags/:id/qr/download — return as file attachment |
| 4 | Implement tag transfer | TAG-05, TAG-06 | Initiate transfer (by email), accept transfer. Update account_id on tag. Item details remain locked and visible. |
| 5 | Implement free credits logic | PAY-14 | New accounts start with 5 credits. Tag creation consumes a credit. Track remaining credits on account. |

### 3.5 Checkpoint 2
[Back to Table of Contents](#table-of-contents)

**You can verify Phase 2 is complete when:**
- [ ] You can create family members via Swagger
- [ ] You can create items (drafts), upload photos, assign categories
- [ ] You can create a tag for an item — it generates a QR code and locks the item
- [ ] You can download the QR code as a PNG
- [ ] You can filter items by status, family member, and category (additive)
- [ ] You can transfer a tag to another account
- [ ] New accounts start with 5 free credits, creating a tag consumes one
- [ ] Item details cannot be edited after tag activation

---

## 4. Phase 3 — Finder Experience
[Back to Table of Contents](#table-of-contents)

**Goal:** A stranger can scan a QR code, see the item, and notify the owner. This is the core product moment.

### 4.1 Finder Page (Razor Pages)
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Create FoundIt.Finder Razor Pages project | ARCH-03, FIND-01 | Separate lightweight project. References shared models. |
| 2 | Implement GET /item/{opaqueId} page | FIND-01, FIND-04 | OnGet: look up tag by opaque_id, log scan event, render page |
| 3 | Implement "not lost" page state | FIND-05, FIND-06, FIND-07 | Item photo, description, "owner may not know" message, "I Found This" button |
| 4 | Implement "lost" page state | FIND-08, FIND-09, FIND-10 | Urgency messaging, display name, reward banner |
| 5 | Implement "account deleted" state | FIND-19 | "Account no longer exists" message, no report form |
| 6 | Implement "invalid tag" state | — | "Tag not recognised" with possible reasons |
| 7 | Apply FoundIt brand styling | — | Inline CSS using brand tokens (navy, lime, cream, Fraunces, DM Sans) |
| 8 | Performance optimisation | PERF-01, PERF-02, PERF-03 | Target <15KB HTML, lazy-load images, inline critical CSS |

### 4.2 Scan Events & Reports
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement scan event logging | FIND-04, NOTIF-01 | Log every page load with timestamp, IP, IP-based geolocation (use a free geo-IP service) |
| 2 | Implement report submission form | FIND-12 to FIND-16 | OnPost handler. Required: location_text. Optional: name, contact, photo, GPS. Progressive disclosure UI. |
| 3 | Implement form fallback (no JS) | FIND-03 | Standard HTML form POST works without JavaScript |
| 4 | Implement JS enhancements | FIND-16, FIND-17 | GPS location capture, photo upload preview, retry on flaky connection. <10KB JS bundle. |
| 5 | Implement thank-you page | FIND-18 | Confirmation with submitted summary and "what happens next" |
| 6 | Implement read/unread tracking | DASH-08 | Scan events and reports created as "unread". Viewing item detail marks them read. |
| 7 | Implement rate limiting | ABUSE-01 | 30 page loads/min/IP, 5 submissions/min/IP |

### 4.3 Notifications (Web)
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement notification service | NOTIF-03 | Create notification records on scan events and reports |
| 2 | Implement notification endpoints | NOTIF-02 | List, unread count, mark read, mark all read |
| 3 | Implement SignalR hub | NOTIF-04 | Push new notifications to connected dashboard clients in real-time |
| 4 | Implement IHostedService for background dispatch | — | Decouple notification creation from the request cycle |

### 4.4 Checkpoint 3
[Back to Table of Contents](#table-of-contents)

**You can verify Phase 3 is complete when:**
- [ ] Scanning a QR code URL in a browser loads the finder page
- [ ] The page shows item photo, description, and correct state (active/lost/deleted/invalid)
- [ ] Submitting "I Found This" creates a scan event of type "report" in the database
- [ ] The form works without JavaScript (standard POST)
- [ ] The owner receives a web notification when a report is submitted
- [ ] The finder sees a thank-you page after submitting
- [ ] Rate limiting blocks excessive submissions from the same IP
- [ ] Page loads in <2 seconds on throttled 3G (Chrome DevTools simulation)

**This is the most important checkpoint.** If this works, the core product works.

---

## 5. Phase 4 — Owner Dashboard
[Back to Table of Contents](#table-of-contents)

**Goal:** The Blazor Server dashboard where the owner manages everything.

### 5.1 Dashboard Layout & Navigation
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Set up Blazor Server project with MudBlazor | — | Install MudBlazor, configure theme with FoundIt brand colours |
| 2 | Implement layout | DASH-11 | Sticky header with logo, tagline, Family/Orders/Settings links, notification bell, user menu |
| 3 | Implement sticky credit bar | — | "+ Add Item", credit count, "Buy Credits" button. Sticky below header. |
| 4 | Implement authentication flow | — | Login/register pages in Blazor, JWT token management, redirect to dashboard |

### 5.2 Item Cards & Filtering
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement item card component | ITEM-04, DASH-01 | Photo/initial placeholder, status badge, name, owner, scan count, categories, unread indicator |
| 2 | Implement item grid | — | Responsive grid layout (auto-fill, min 230px) |
| 3 | Implement status filter | DASH-09, DASH-10 | Attention (auto-selected on login), All, Active, Lost, Draft. Attention = lost + unread activity. |
| 4 | Implement family member filter | ITEM-05 | Chip buttons with counts. Additive with category filter. |
| 5 | Implement category filter | ITEM-05 | Chip buttons with counts. Additive with family filter. |
| 6 | Implement sticky filter bar | DASH-12 | Filters stick below credit bar on scroll |
| 7 | Implement real-time updates | — | SignalR pushes new scan events. Dashboard updates card indicators without page reload. |

### 5.3 Item Detail Panel
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement slide-out panel (MudDrawer) | DASH-03 | Opens from right on card click. Dashboard visible behind overlay. |
| 2 | Implement item info section | — | Photo, name, owner, tagged date, description, categories |
| 3 | Implement action buttons | — | Mark as Lost/Found, Edit Reward, Reassign, Transfer |
| 4 | Implement QR section | TAG-04 | Mini QR preview, URL, download and order print buttons |
| 5 | Implement activity feed | DASH-04 to DASH-07 | Mixed timeline of scans and reports. Visual distinction (grey eye for scans, green message for reports). |
| 6 | Implement read/unread indicators | DASH-08 | Green left border + dot for unread. Opening panel marks activity as read. |
| 7 | Implement status change log | — | Show "Marked as Lost", "Tag activated" events in timeline |

### 5.4 Item Registration & Bulk Add
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement add-item slide-out panel | ITEM-01 | Same panel style. Form: name, family member, description, photos, categories. |
| 2 | Implement "Save & allocate credit" | PAY-14 | Create item + tag in one action. Deduct free credit if available. |
| 3 | Implement "Save & add another" | ITEM-06 | Clear form, stay in panel, show success toast |
| 4 | Implement bulk mode | ITEM-06 | Streamlined rapid-add: name, family member, next. Minimal fields. |

### 5.5 Lost Declaration & Rewards
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement "Mark as Lost" dialog | LOST-01, LOST-02 | Confirmation dialog with optional reward amount input |
| 2 | Implement "Mark as Found" | LOST-04 | Confirmation, reset status to Active, clear reward |
| 3 | Implement reward editing | LOST-03 | Update reward amount while item is lost |

### 5.6 Family Management Page
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement family member list | FAM-01 | Cards or list showing name, display name, item count |
| 2 | Implement add/edit/remove | FAM-01 to FAM-03 | Inline form or dialog. Explain display name purpose. |

### 5.7 Checkpoint 4
[Back to Table of Contents](#table-of-contents)

> **Phase 4 complete** — verified at `demo2` tag (2026-03-31). All checkpoint criteria below confirmed passing. Bugs resolved during this phase: #13, #10, #5.

**You can verify Phase 4 is complete when:**
- [x] You can log in to the Blazor dashboard
- [x] The dashboard shows item cards with correct status badges and activity indicators
- [x] The Attention filter auto-selects and shows items needing attention
- [x] Clicking a card opens the slide-out detail panel with activity feed
- [x] You can add a new item via the slide-out panel and it appears in the grid
- [x] You can mark an item as lost, set a reward, and mark it as found
- [x] Real-time: scanning a QR code causes the dashboard to update without page reload
- [x] You can manage family members from the Family page

---

## 6. Phase 5 — Commerce
[Back to Table of Contents](#table-of-contents)

**Goal:** Users can buy credit bundles, order physical prints, and admin can manage fulfillment.

### 6.1 Price Catalogue (Admin)
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement admin price catalogue CRUD | PAY-10 to PAY-13 | Create/edit/disable pricing tiers: individual tags, bundles, print formats, reprints |
| 2 | Implement admin print format management | PRINT-02, PRINT-03 | Add/edit/disable print formats (sticker, iron-on, sewn-in) |
| 3 | Implement public price catalogue endpoint | — | GET /v1/price-catalogue — returns active pricing for the storefront |

### 6.2 Credit System & Cart
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement "Buy Credits" page | PAY-01 to PAY-03 | Show available bundles from price catalogue. Select quantity. |
| 2 | Implement cart | PAY-01 | Cart can contain tag credit bundles + print orders. Mixed. |
| 3 | Implement print order selection | PRINT-04, PRINT-05 | Select items to print, choose format per item, bulk ordering |
| 4 | Implement reprint logic | PAY-05, PRINT-06 | Detect if a tag already has a print order — offer reprint at reduced price |

### 6.3 Payment Integration
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Create IPaymentProvider interface | PAY-07 | Abstract: CreatePayment, VerifyPayment, HandleWebhook |
| 2 | Implement PayFast provider | PAY-06 | PayFast NuGet package. Credit card, instant EFT. |
| 3 | Implement checkout flow | — | Create order, redirect to payment, handle callback |
| 4 | Implement payment webhook | — | Verify payment, update order status, allocate credits, generate tags |
| 5 | Implement order status page | — | Show payment result, link to newly activated items |
| 6 | Handle multi-currency | PAY-08 | Store prices in ZAR. Display formatting via CultureInfo. |

### 6.4 Print Orders & Fulfillment Dashboard
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Create print order records on purchase | PRINT-01 | One print_order per tag per format ordered |
| 2 | Implement admin fulfillment dashboard | FULL-01, FULL-02 | List all print orders, filter by status (queued/printing/shipped/delivered) |
| 3 | Implement status updates | FULL-04 | Mark as printing, add tracking number, mark dispatched, mark delivered |
| 4 | Implement order history page (owner) | — | Show all orders with status, link to items |

### 6.5 Checkpoint 5
[Back to Table of Contents](#table-of-contents)

**You can verify Phase 5 is complete when:**
- [ ] Admin can create pricing tiers and print formats
- [ ] A user can buy a credit bundle via PayFast (test mode)
- [ ] Credits are allocated after successful payment
- [ ] A user can order prints for tagged items and choose formats
- [ ] Admin sees new print orders in the fulfillment dashboard
- [ ] Admin can update print order status through to "delivered"
- [ ] The user can see their order history

---

## 7. Phase 6 — Launch Readiness
[Back to Table of Contents](#table-of-contents)

**Goal:** Everything needed to put the product in front of real users.

### 7.1 Landing Page
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement landing page | LAND-01 to LAND-03 | Based on wireframe: hero, 4-step how-it-works, "First 5 FREE FOR LIFE" hook, features, pricing teaser, testimonials, footer |
| 2 | Implement as Razor Page or Blazor SSR | — | Unauthenticated. SEO-friendly. Fast load. |

### 7.2 Onboarding Flow
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Implement registration page | AUTH-01, AUTH-02 | Social login buttons + email/password form + T&C checkbox. Based on wireframe. |
| 2 | Implement family setup step | FAM-01 | Skippable. Add family members with display names. |
| 3 | Implement first item step | ITEM-01, PAY-14 | Guided item registration with free credit reminder. Skippable. |
| 4 | Implement success/QR page | TAG-04 | Show generated QR code with download/order print. "Go to dashboard." |

### 7.3 MCP Interface
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Install C# MCP SDK | MCP-01 | ModelContextProtocol NuGet package |
| 2 | Implement MCP tools | MCP-02, MCP-03 | list_items, get_item_activity, get_scan_summary, list_orders, list_notifications, get_account_summary, list_family_members |
| 3 | Implement MCP resource URIs | — | foundit://items/{id}, foundit://tags/{id}, etc. |
| 4 | JWT authentication for MCP | — | Same tokens as API, respects account boundaries |

### 7.4 OpenAPI Documentation
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Configure Swagger UI | — | Available at /swagger. All endpoints documented with request/response schemas. |
| 2 | Add API descriptions and examples | — | Meaningful descriptions on each endpoint group |

### 7.5 i18n Framework
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Wire up IStringLocalizer | I18N-01 | Resource files for all user-facing strings |
| 2 | Create en.resx file | I18N-02 | English strings for API errors, notifications, UI labels |
| 3 | Configure request localisation middleware | — | Accept-Language header support |

### 7.6 Security Hardening
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Review all endpoints for authorisation | PRIV-01 | Every endpoint validates account ownership of requested resources |
| 2 | Verify finder page exposes no personal data | PRIV-02 | Only display_name, item info, reward. No email, phone, surname. |
| 3 | Verify rate limiting on all public endpoints | ABUSE-01 | Finder page loads, report submissions, login attempts |
| 4 | Verify tag IDs are non-guessable | ABUSE-02, PRIV-06 | NanoID 21 chars, no sequential patterns |
| 5 | Add HTTPS enforcement | — | Required for .app domain |
| 6 | Add CORS configuration | — | Whitelist owner app domain. Finder endpoints allow any origin. |
| 7 | Implement IP address data retention | — | Discard raw IP addresses after 90 days, keep only city/country |

### 7.7 Deployment
[Back to Table of Contents](#table-of-contents)

| # | Task | Requirements | Details |
|---|------|-------------|---------|
| 1 | Set up Hetzner VPS | — | Ubuntu, .NET 10 runtime, PostgreSQL, Nginx as reverse proxy |
| 2 | Configure DNS | — | foundit.app → VPS IP. Subdomains if needed (api.foundit.app) |
| 3 | Set up SSL certificates | — | Let's Encrypt via Certbot. Required for .app TLD. |
| 4 | Deploy API + Finder + Dashboard | — | All three as systemd services behind Nginx |
| 5 | Configure local file storage path | — | /var/foundit/uploads/ with appropriate permissions |
| 6 | Set up database backups | — | pg_dump on cron schedule to offsite storage |
| 7 | Set up basic monitoring | — | Health check endpoints, uptime monitoring |

### 7.8 Checkpoint 6 — Launch Ready
[Back to Table of Contents](#table-of-contents)

**You can verify launch readiness when:**
- [ ] Landing page loads at foundit.app with SSL
- [ ] A new user can register, add family members, register an item, and get a QR code
- [ ] The QR code scans on a phone and loads the finder page
- [ ] A finder can submit a report and the owner sees it in real-time on the dashboard
- [ ] A user can buy credits via PayFast (live mode) and order prints
- [ ] Admin can manage print orders through to dispatch
- [ ] The MCP interface responds to natural language queries about account data
- [ ] All public endpoints are rate-limited
- [ ] No personal data is exposed on the finder page
- [ ] The system runs stably on the Hetzner VPS

---

## 8. Dependency Map
[Back to Table of Contents](#table-of-contents)

```mermaid
graph TD
    P1[Phase 1: Foundation] --> P2[Phase 2: Core Domain]
    P2 --> P3[Phase 3: Finder Experience]
    P2 --> P4[Phase 4: Owner Dashboard]
    P3 --> P4
    P2 --> P5[Phase 5: Commerce]
    P4 --> P5
    P5 --> P6[Phase 6: Launch Readiness]
    P4 --> P6
    P3 --> P6

    style P1 fill:#162440,color:#fff
    style P2 fill:#162440,color:#fff
    style P3 fill:#7fff4f,color:#0d1f3c
    style P4 fill:#162440,color:#fff
    style P5 fill:#162440,color:#fff
    style P6 fill:#7fff4f,color:#0d1f3c
```

**Key dependencies:**
- Phase 3 (Finder) requires Phase 2 (items + tags must exist to scan)
- Phase 4 (Dashboard) requires Phase 2 (items to display) and Phase 3 (activity feed needs scan events)
- Phase 5 (Commerce) requires Phase 4 (dashboard provides the purchase UI)
- Phase 6 (Launch) requires all previous phases

**Phases 3 and 4 can partially overlap** — the API work in Phase 3 can happen while Phase 4's Blazor setup begins. But the dashboard's activity feed depends on the scan events from Phase 3.

---

## 9. What Is NOT in This Plan
[Back to Table of Contents](#table-of-contents)

These are explicitly deferred to post-launch. See REQUIREMENTS.md section 6 (Out of Scope) for the full list.

| Feature | Why Deferred |
|---------|-------------|
| Email notifications | Requires Hangfire + MailKit setup. Web notifications are sufficient for MVP. |
| SMS / WhatsApp notifications | Requires Twilio account and API integration. |
| Push notifications | Requires a native mobile app. |
| Native mobile app | Architecture supports it (API consumer), but web-first for MVP. |
| In-app messaging (finder ↔ owner) | Privacy-preserving thread feature. Complex. Not needed for core loop. |
| Cross-family tag transfer | Item moves between accounts. Future requirement. |
| CDN for images | Local file serving is sufficient for early traffic. Move to Cloudflare when needed. |
| S3 object storage | Local disk is fine for MVP. IFileStorageService abstraction makes migration easy. |
| POPIA compliance audit | Framework in place (T&Cs, privacy policy, data controls). Full audit is a legal exercise. |
| Additional languages | i18n framework wired in, but English only at launch. |
| Stripe (international payments) | PayFast/Yoco covers South Africa. Stripe when expanding. |
| My School Program | Partnership model — discussion phase (GitHub issue #3). |
