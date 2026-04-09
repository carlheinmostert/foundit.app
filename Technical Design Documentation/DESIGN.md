# FoundIt — System Design Specification

> **Status**: Draft

---

## Version History
[Back to Table of Contents](#table-of-contents)

| Version | Date | Description |
|---------|------|-------------|
| 0.1 | 2026-03-29 | Initial system design — architecture, data model, API specification, technology recommendations |
| 0.2 | 2026-03-29 | Added glossary and expanded acronyms for non-technical readability |
| 0.3 | 2026-03-29 | Updated TOC to include all heading levels including #### subheadings |
| 0.4 | 2026-03-29 | Updated all technology recommendations from Node.js/TypeScript to C#/.NET 10 stack |
| 0.5 | 2026-03-29 | Renamed user_tags to categories to avoid confusion with QR tags |
| 0.6 | 2026-03-29 | Added tag_orders entity, redrawn ER diagram to show all foreign key relationships |
| 0.7 | 2026-03-29 | Expanded background job strategy with phased approach (IHostedService → Hangfire) and detailed notification dispatch flow |
| 0.8 | 2026-03-29 | Replaced ASCII ER diagram with Mermaid diagram showing all entities, columns, and 20 relationships |
| 0.9 | 2026-03-29 | Promoted class diagram to primary domain model (section 3.1), moved ERD to Appendix A |
| 0.10 | 2026-03-29 | Added OpenAPI/Swagger to API design principles, documented MCP access scope decision (read-only with future options) |
| 0.11 | 2026-03-29 | Redesigned file storage with phased architecture (local disk → S3), IFileStorageService abstraction, and Hetzner-friendly MVP approach |
| 0.12 | 2026-03-29 | Selected MudBlazor as the component library for all Blazor UI, documented comparison with Radzen |
| 0.13 | 2026-03-29 | Added interactive domain model diagram (DomainModel/catalogue-commerce.html) with multi-story walkthrough support (Buy Print Products, Buy Credit Bundle) |
| 0.14 | 2026-03-29 | Demo feedback: removed LockedAt from Item, added ShowNameOnTag/ShowNameOnFinder/CategoryId to Item, updated Category to system-managed with hierarchy, deprecated PriceCatalogue/TagOrder, added new catalogue & commerce entities |
| 0.15 | 2026-03-29 | Added Entity Form Design Standards — documents modal container, form layout, auto-save, toast notifications, delete/activation confirmation, spacing, and icon conventions derived from item modal implementation |
| 0.16 | 2026-04-09 | Single-order cart refactor + PayFast integration: updated §2.7 (PayFast confirmed, ITN/signature details), §3.1 (Order/OrderItem/OrderStatus/OrderItemType class diagram), §3.2 (orders/order_items/accounts tables), §3.3 (enumerations), §4.6 (actual cart+payment endpoints), §4.7 (print order status) |

---

## Table of Contents

- [Version History](#version-history)
- [Glossary](#glossary)
- [1. System Architecture](#1-system-architecture)
  - [1.1 Architecture Overview](#11-architecture-overview)
  - [1.2 Component Diagram](#12-component-diagram)
  - [1.3 Deployment Architecture](#13-deployment-architecture)
- [2. Technology Recommendations](#2-technology-recommendations)
  - [2.1 Backend API](#21-backend-api)
  - [2.2 Owner Web App](#22-owner-web-app)
    - [Component Library Decision — MudBlazor](#component-library-decision--mudblazor)
  - [2.3 Finder Page](#23-finder-page)
  - [2.4 Database](#24-database)
  - [2.5 File Storage](#25-file-storage)
  - [2.6 Authentication](#26-authentication)
  - [2.7 Payments](#27-payments)
  - [2.8 QR Code Generation](#28-qr-code-generation)
- [3. Data Model](#3-data-model)
  - [3.1 Domain Model (Class Diagram)](#31-domain-model-class-diagram)
  - [3.2 Table Definitions](#32-table-definitions)
    - [accounts](#accounts)
    - [auth_providers](#auth_providers)
    - [family_members](#family_members)
    - [items](#items)
    - [item_photos](#item_photos)
    - [categories (system-managed hierarchy)](#categories-system-managed-hierarchy)
    - [tags (QR tags — the core product)](#tags-qr-tags--the-core-product)
    - [scan_events](#scan_events)
    - [orders](#orders)
    - [order_items](#order_items)
    - [print_orders](#print_orders)
    - [tag_orders (DEPRECATED)](#tag_orders-deprecated)
    - [price_catalogue (DEPRECATED)](#price_catalogue-deprecated)
    - [print_products](#print_products)
    - [product_categories (join table)](#product_categories-join-table)
    - [print_templates](#print_templates)
    - [product_templates (purchasable SKU)](#product_templates-purchasable-sku)
    - [credit_bundles](#credit_bundles)
    - [invoices](#invoices)
    - [notifications](#notifications)
  - [3.3 Enumerations](#33-enumerations)
  - [3.4 Key Constraints & Rules](#34-key-constraints--rules)
- [4. API Specification](#4-api-specification)
  - [4.1 API Design Principles](#41-api-design-principles)
  - [4.2 Authentication Endpoints](#42-authentication-endpoints)
  - [4.3 Family Member Endpoints](#43-family-member-endpoints)
  - [4.4 Item Endpoints](#44-item-endpoints)
  - [4.5 Tag Endpoints](#45-tag-endpoints)
  - [4.6 Cart & Checkout Endpoints](#46-cart--checkout-endpoints)
  - [4.7 Print Order Endpoints](#47-print-order-endpoints)
  - [4.8 Finder Endpoints](#48-finder-endpoints)
  - [4.9 Notification Endpoints](#49-notification-endpoints)
  - [4.10 Admin Endpoints](#410-admin-endpoints)
  - [4.11 MCP Interface](#411-mcp-interface)
    - [MCP Access Scope — Design Decision](#mcp-access-scope--design-decision)
- [5. Finder Page Architecture](#5-finder-page-architecture)
  - [5.1 Request Flow](#51-request-flow)
  - [5.2 Page States](#52-page-states)
  - [5.3 Performance Budget](#53-performance-budget)
- [6. Security Design](#6-security-design)
  - [6.1 Authentication & Authorisation](#61-authentication--authorisation)
  - [6.2 Tag ID Generation](#62-tag-id-generation)
  - [6.3 Rate Limiting](#63-rate-limiting)
  - [6.4 Data Privacy](#64-data-privacy)
- [7. Notification Architecture](#7-notification-architecture)
  - [Background Job Strategy](#background-job-strategy)
    - [Phased Approach](#phased-approach)
    - [When to Migrate from IHostedService to Hangfire](#when-to-migrate-from-ihostedservice-to-hangfire)
  - [Notification Dispatch Flow](#notification-dispatch-flow)
- [8. File Storage & Image Processing](#8-file-storage--image-processing)
  - [8.1 Storage Abstraction](#81-storage-abstraction)
  - [8.2 Phased Storage Architecture](#82-phased-storage-architecture)
  - [8.3 Image Processing Pipeline](#83-image-processing-pipeline)
  - [8.4 Constraints](#84-constraints)
- [9. Internationalisation](#9-internationalisation)
- [10. Design Decisions & Trade-offs](#10-design-decisions--trade-offs)
- [11. Entity Form Design Standards](#11-entity-form-design-standards)
  - [11.1 Form Container](#111-form-container)
  - [11.2 Form Layout (Section Order)](#112-form-layout-section-order)
  - [11.3 Auto-Save Behaviour](#113-auto-save-behaviour)
  - [11.4 Notification Pattern](#114-notification-pattern)
  - [11.5 Delete Confirmation](#115-delete-confirmation)
  - [11.6 Activation Confirmation](#116-activation-confirmation)
  - [11.7 Section Spacing](#117-section-spacing)
  - [11.8 Icon Style](#118-icon-style)
  - [11.9 Applicability](#119-applicability)
- [Appendix A: Entity Relationship Diagram](#appendix-a-entity-relationship-diagram)

---

## Glossary
[Back to Table of Contents](#table-of-contents)

| Term | Full Name | Plain English Explanation |
|------|-----------|--------------------------|
| API | Application Programming Interface | A set of rules that allows different software systems to communicate with each other |
| CDN | Content Delivery Network | A network of servers around the world that delivers content (images, files) quickly to users nearby |
| CORS | Cross-Origin Resource Sharing | A security feature that controls which websites can access your API |
| CSS | Cascading Style Sheets | The language that controls how web pages look (colours, layout, fonts) |
| EFT | Electronic Funds Transfer | A digital bank transfer |
| ENUM | Enumeration | A data type that restricts a value to a predefined set of options |
| FK | Foreign Key | A database link that connects a record in one table to a record in another |
| GPS | Global Positioning System | Satellite-based system that determines precise geographic location |
| HEIC | High Efficiency Image Container | Apple's image format used by iPhones |
| HTML | HyperText Markup Language | The standard language for creating web page structure and content |
| HTTP/HTTPS | HyperText Transfer Protocol (Secure) | The protocol used to transfer web pages; HTTPS adds encryption for security |
| i18n | Internationalisation | Making software adaptable to different languages and regions (abbreviated because "internationalisation" has 18 letters between "i" and "n") |
| IP | Internet Protocol | The address assigned to every device connected to the internet |
| JS | JavaScript | A programming language that makes web pages interactive |
| JSONB | JSON Binary | A PostgreSQL data format for storing flexible, structured data efficiently |
| JWT | JSON Web Token | A secure, compact token used to verify a user's identity between systems |
| LTS | Long-Term Support | A software version guaranteed to receive updates and security fixes for an extended period |
| MCP | Model Context Protocol | A standard that allows AI tools (like Claude) to interact with external data and services |
| NanoID | Nano Identifier | A small, fast library for generating short, unique, URL-safe identifiers |
| OAuth | Open Authorisation | A standard protocol that lets you log in using your existing accounts (Google, Facebook, etc.) |
| ORM | Object-Relational Mapping | A tool that lets developers work with databases using code instead of writing raw database queries |
| PK | Primary Key | A unique identifier for each record in a database table |
| PNG | Portable Network Graphics | An image file format |
| QR Code | Quick Response Code | A scannable barcode that stores information, typically a web link |
| REST | Representational State Transfer | A standard way of designing web APIs using simple HTTP requests |
| SA | South Africa | |
| SLA | Service Level Agreement | A commitment to deliver a service within a defined timeframe or quality standard |
| SPA | Single Page Application | A web app that loads once and updates dynamically without full page reloads |
| SQL | Structured Query Language | The standard language for interacting with databases |
| SSR | Server-Side Rendering | The server builds the complete web page before sending it to the browser, rather than the browser building it |
| SVG | Scalable Vector Graphics | An image format that scales to any size without losing quality |
| TTL | Time To Live | How long a piece of cached content is considered valid before it needs refreshing |
| URL | Uniform Resource Locator | A web address (e.g., https://foundit.app) |
| UTC | Coordinated Universal Time | The global time standard used to store dates consistently across time zones |
| UUID | Universally Unique Identifier | A 128-bit number used to uniquely identify records in a database |
| VPS | Virtual Private Server | A virtual computer rented from a hosting provider to run your application |
| WebP | Web Picture | A modern image format that produces smaller file sizes than JPEG or PNG |
| ASP.NET Core | ASP.NET Core | Microsoft's cross-platform, high-performance framework for building web APIs and applications on .NET |
| Blazor | Blazor | A .NET framework for building interactive web UIs using C# instead of JavaScript |
| DI | Dependency Injection | A design pattern where objects receive their dependencies from an external source rather than creating them internally |
| EF Core | Entity Framework Core | Microsoft's Object-Relational Mapping (ORM) for .NET, enabling database access via C# LINQ queries |
| FluentEmail | FluentEmail | A .NET library for sending emails with a fluent, easy-to-use API |
| Hangfire | Hangfire | A .NET library for running background jobs and scheduled tasks reliably |
| IHostedService | IHostedService | A built-in ASP.NET Core interface for running long-running background tasks within the application |
| ImageSharp | SixLabors.ImageSharp | A pure .NET library for image processing (resize, compress, format conversion) with no native dependencies |
| Kestrel | Kestrel | The built-in, cross-platform web server for ASP.NET Core applications |
| MailKit | MailKit | A cross-platform .NET library for sending and receiving email via SMTP, IMAP, and POP3 |
| MudBlazor | MudBlazor | A free, open-source Blazor component library based on Material Design, providing 50+ UI components for building modern web applications |
| Nanoid.Net | Nanoid.Net | A .NET port of the NanoID library for generating short, unique, URL-safe identifiers |
| NuGet | NuGet | The package manager for .NET, used to install and manage third-party libraries |
| OpenAPI | OpenAPI Specification (formerly Swagger) | A standard format for describing REST APIs so that other systems and developers can discover, understand, and consume them programmatically |
| ProblemDetails | Problem Details (RFC 7807) | A standard format for returning structured error information from an API |
| QRCoder | QRCoder | A pure .NET library for generating QR codes in various formats (PNG, SVG, etc.) |
| Razor Pages | Razor Pages | An ASP.NET Core page-based programming model for building server-rendered web UI with .cshtml templates |
| SignalR | SignalR | A .NET library for adding real-time web functionality (live notifications, updates) via WebSockets or fallback transports |

---

## 1. System Architecture
[Back to Table of Contents](#table-of-contents)

### 1.1 Architecture Overview
[Back to Table of Contents](#table-of-contents)

FoundIt follows a **service-oriented architecture** with a clean separation between the Application Programming Interface (API) backend and its consumers. All business logic lives in the API. Frontends are presentation layers only.

```
┌─────────────────────────────────────────────────────────────────┐
│                        CONSUMERS                                 │
│                                                                   │
│  ┌──────────────┐  ┌──────────────┐  ┌──────────────┐            │
│  │  Owner Web   │  │  Finder Page │  │  Future      │            │
│  │  App (SPA)   │  │  (SSR)       │  │  Mobile App  │            │
│  │              │  │              │  │              │            │
│  │  Dashboard,  │  │  Ultra-light │  │  iOS/Android │            │
│  │  Registration│  │  Scan result │  │  API client  │            │
│  │  Cart, etc.  │  │  & reporting │  │              │            │
│  └──────┬───────┘  └──────┬───────┘  └──────┬───────┘            │
│         │                 │                 │                    │
│         └────────────┬────┴────────────────┘                    │
│                      │                                           │
│                      ▼                                           │
│         ┌────────────────────────┐                               │
│         │   API Gateway /        │                               │
│         │   Load Balancer        │                               │
│         └────────────┬───────────┘                               │
│                      │                                           │
├──────────────────────┼───────────────────────────────────────────┤
│                      ▼                    BACKEND                │
│         ┌────────────────────────┐                               │
│         │   FoundIt API          │                               │
│         │   (REST + MCP)         │                               │
│         │                        │                               │
│         │  ┌──────────────────┐  │                               │
│         │  │ Auth Module      │  │                               │
│         │  │ Item Module      │  │                               │
│         │  │ Tag Module       │  │                               │
│         │  │ Payment Module   │  │                               │
│         │  │ Fulfillment Mod. │  │                               │
│         │  │ Notification Mod.│  │                               │
│         │  │ Finder Module    │  │                               │
│         │  │ Admin Module     │  │                               │
│         │  └──────────────────┘  │                               │
│         └───┬──────┬──────┬──────┘                               │
│             │      │      │                                      │
│             ▼      ▼      ▼                                      │
│  ┌──────────┐ ┌────────┐ ┌───────────┐                          │
│  │PostgreSQL│ │ Object │ │ Payment   │                          │
│  │ Database │ │ Storage│ │ Provider  │                          │
│  │          │ │(Photos)│ │ (Stripe/  │                          │
│  │          │ │        │ │  PayFast) │                          │
│  └──────────┘ └────────┘ └───────────┘                          │
└─────────────────────────────────────────────────────────────────┘
```

### 1.2 Component Diagram
[Back to Table of Contents](#table-of-contents)

**Four deployable components:**

| Component | Purpose | Deployment |
|-----------|---------|------------|
| **FoundIt API** | All business logic, Representational State Transfer (REST) endpoints, Model Context Protocol (MCP) interface | Single server/container, scales horizontally |
| **Owner Web App** | Dashboard, registration, cart — Single Page Application (SPA) | Static hosting / Content Delivery Network (CDN) |
| **Finder Page** | Scan result display, report submission — Server-Side Rendering (SSR) | Lightweight server, CDN-cached where possible |
| **Admin Panel** | Fulfillment dashboard, price catalogue management | Part of Owner Web App (admin routes) or separate SPA |

### 1.3 Deployment Architecture
[Back to Table of Contents](#table-of-contents)

For MVP, a simple deployment:

```
                    ┌─────────────┐
                    │   CDN       │
                    │  (Images,   │
                    │   Static)   │
                    └──────┬──────┘
                           │
              ┌────────────┼────────────┐
              │            │            │
    ┌─────────▼──┐  ┌──────▼─────┐  ┌──▼──────────┐
    │ Owner App  │  │ Finder Page│  │ API Server  │
    │ (Blazor)   │  │(Razor Pages│  │(ASP.NET Core│
    │            │  │  SSR)      │  │  Kestrel)   │
    └────────────┘  └────────────┘  └──────┬──────┘
                                           │
                                    ┌──────▼──────┐
                                    │ PostgreSQL  │
                                    │ + Object    │
                                    │   Storage   │
                                    └─────────────┘
```

**Recommended hosting**: A single Virtual Private Server (VPS) or cloud provider (e.g., Hetzner for cost-effectiveness in South Africa (SA), or AWS/Azure for convenience). The Finder Page Razor Pages server and the API can run on the same Kestrel process initially, split later as traffic grows.

---

## 2. Technology Recommendations
[Back to Table of Contents](#table-of-contents)

### 2.1 Backend API
[Back to Table of Contents](#table-of-contents)

| Option | Recommendation | Rationale |
|--------|---------------|-----------|
| **Runtime** | .NET 10 Long-Term Support (LTS) on Kestrel | High-performance, cross-platform runtime. Excellent ecosystem for auth, payments, Quick Response Code (QR Code) generation via NuGet packages. |
| **Framework** | ASP.NET Core Minimal API or Controllers | Minimal API for lightweight endpoints; Controllers for richer feature sets. Both support the modular architecture needed. |
| **Language** | C# | Strong type safety across API contracts. Records and interfaces for clean domain models. |
| **API Style** | REST with JSON | Simple, well-understood, cacheable. GraphQL is overkill for this domain. |

### 2.2 Owner Web App
[Back to Table of Contents](#table-of-contents)

| Option | Recommendation | Rationale |
|--------|---------------|-----------|
| **Framework** | Blazor Server | Server-side rendering with real-time UI updates over SignalR. Built-in internationalisation (i18n) support via .resx resources. Responsive by default with modern Cascading Style Sheets (CSS). |
| **UI Library** | MudBlazor component library | Material Design component library for Blazor with 50+ pre-built components. Consumer-friendly design language, large community (10k+ GitHub stars, 21M+ NuGet downloads), and natural fits for FoundIt's UI patterns (chips for categories, snackbars for notifications, dialogs for confirmations). |
| **Real-time** | SignalR | Built-in real-time communication for live notifications, scan alerts, and dashboard updates. Replaces the need for separate polling or state management libraries. |

#### Component Library Decision — MudBlazor
[Back to Table of Contents](#table-of-contents)

MudBlazor was selected as the sole component library for all Blazor UI (owner dashboard, admin panel). A comparison was conducted against Radzen Blazor.

| Aspect | MudBlazor | Radzen |
|--------|-----------|--------|
| Components | 50+ | 100+ |
| GitHub stars | ~10,000 | ~2,400 |
| NuGet downloads | 21M+ | 3M+ |
| Licence | MIT (fully free) | Free for commercial use |
| Design language | Material Design | Material Design + Fluent UI |
| .NET 10 support | Yes (v9.2) | Yes (v9.0) |
| Community | Larger, more active | Smaller but well-supported |

**Decision**: MudBlazor for all Blazor UI.

**Rationale**:
- FoundIt is a consumer product, not a back-office data app. MudBlazor's Material Design feels friendlier and more polished — closer to what parents expect from a modern web app
- Larger community (4x GitHub stars, 7x NuGet downloads) means more examples and support
- Material Design language aligns with the clean, approachable FoundIt brand
- MudChip/MudChipSet is a natural fit for the category system
- MudSnackbar and MudDialog components are more refined for consumer-facing interactions
- .NET 10 project template available

Where Radzen is stronger (data grid, charts, file upload) matters more for admin panels, but MudBlazor's equivalents are sufficient for FoundIt's needs.

### 2.3 Finder Page
[Back to Table of Contents](#table-of-contents)

| Option | Recommendation | Rationale |
|--------|---------------|-----------|
| **Approach** | Server-side rendered, minimal JavaScript (JS) | Core requirement: works without JS, fast on poor connections. |
| **Implementation** | ASP.NET Core Razor Pages (dedicated project or area) | Returns fully rendered HyperText Markup Language (HTML) via Razor templating. Form submission via standard POST using OnPost() handlers. JS enhances with Global Positioning System (GPS), photo upload, retry logic. |
| **Alternative** | Could also be a Blazor Server route | Keeps it in the same codebase as the owner app, but heavier. Separate Razor Pages project is preferred for performance isolation. |

**Finder Page Tech Stack:**
- Server: ASP.NET Core Razor Pages with OnGet()/OnPost() handlers
- Templating: Razor syntax (.cshtml files)
- CSS: Inline critical CSS (no external stylesheet request)
- JS: Optional progressive enhancement script (~5KB max)
- Images: Served from CDN, lazy-loaded

### 2.4 Database
[Back to Table of Contents](#table-of-contents)

| Option | Recommendation | Rationale |
|--------|---------------|-----------|
| **Database** | PostgreSQL | Robust, excellent JSON support for flexible metadata, strong relational model for the tag/item/account relationships. Free and well-supported. |
| **ORM** | Entity Framework Core (EF Core) with Npgsql provider | Type-safe database access from C#. LINQ queries, change tracking, and rich mapping support. |
| **Migrations** | EF Core migrations | Version-controlled schema changes via `dotnet ef migrations add` / `dotnet ef database update`. |

### 2.5 File Storage
[Back to Table of Contents](#table-of-contents)

| Option | Recommendation | Rationale |
|--------|---------------|-----------|
| **Storage** | S3-compatible object storage | AWS S3, Cloudflare R2, or MinIO (self-hosted). Photos are uploaded, compressed, and served via CDN. |
| **Image Processing** | ImageSharp (pure .NET library, via SixLabors.ImageSharp NuGet) | Auto-compress and resize on upload. Generate thumbnails for card view. |
| **CDN** | Cloudflare or AWS CloudFront | Serve images fast globally. Critical for finder page performance. |

### 2.6 Authentication
[Back to Table of Contents](#table-of-contents)

| Option | Recommendation | Rationale |
|--------|---------------|-----------|
| **Solution** | ASP.NET Core Identity | Built-in support for email/password + social providers (Google, Facebook, Apple, Twitter/X). Account linking supported out of the box. |
| **Session** | JSON Web Token (JWT) (stateless) for API, HyperText Transfer Protocol (HTTP)-only cookies for web | Built-in JWT bearer authentication middleware. JWTs allow the future mobile app to authenticate without cookies. |
| **Social Providers** | Google, Facebook, Apple, Twitter/X via Open Authorisation (OAuth) 2.0 | ASP.NET Core has built-in OAuth middleware for all four providers. |

### 2.7 Payments
[Back to Table of Contents](#table-of-contents)

| Option | Decision | Rationale |
|--------|----------|-----------|
| **Primary (SA)** | **PayFast** | South African payment gateway — market leader in SA e-commerce. Supports credit card and instant EFT. Integrated and live on the `feature/payfast-integration` branch. |
| **International** | Stripe (future) | When expanding beyond SA. Supports Apple Pay, Google Pay natively. Not yet implemented. |
| **Architecture** | `IPayFastService` + `PaymentsController` | C# interface-based service injected into the controller. `PayFastService` handles checkout initiation, ITN webhook processing, and payment cancellation. |

#### PayFast Integration Details

**Checkout Flow**
1. Frontend calls `POST /v1/payments/checkout` (authenticated).
2. `PayFastService.InitiateCheckoutAsync` finds the single `Draft` cart order, calculates subtotal + 15% VAT, creates a `Payment` record, transitions the order to `Pending`, and returns a `PayFastCheckoutResult` containing the redirect URL and all form fields.
3. Frontend POSTs the form fields to `https://www.payfast.co.za/eng/process` (or the sandbox URL).

**Signature Generation**
PayFast requires an MD5 signature computed over URL-encoded form fields in a specific order (merchant → URLs → buyer → payment → transaction). The implementation uses PHP-compatible URL encoding (`PhpUrlEncode`) to match PayFast's behaviour — notably, spaces are encoded as `+` and the passphrase (if configured) is appended as `&passphrase=<value>` before hashing.

**ITN (Instant Transaction Notification) Webhook**
- Endpoint: `POST /v1/payments/notify` (anonymous — called directly by PayFast servers).
- Validates the source IP against PayFast's published IP ranges (skipped in sandbox mode).
- Re-validates the signature by rebuilding the parameter string from the **raw body** in original field order (preserving PayFast's ordering), excluding the `signature` field and appending the passphrase.
- On `COMPLETE`: transitions order to `Paid`, grants credits (for `CreditBundle` items), triggers invoice generation.
- On `FAILED`/`CANCELLED`: transitions order back to `Draft` so the user can retry.

**Sandbox Mode**
Controlled by `PayFast:SandboxMode` in `appsettings.json`. When `true`, the checkout redirects to `https://sandbox.payfast.co.za/eng/process` and IP validation is bypassed for ITN callbacks.

**Payment Cancellation**
- Endpoint: `POST /v1/payments/{paymentId}/cancel` (anonymous — linked from PayFast's cancel return URL).
- Restores the order to `Draft` status so the user can edit and retry checkout.

### 2.8 QR Code Generation
[Back to Table of Contents](#table-of-contents)

| Option | Recommendation | Rationale |
|--------|---------------|-----------|
| **Library** | QRCoder (NuGet package) | Server-side QR generation. Outputs Portable Network Graphics (PNG), Scalable Vector Graphics (SVG), or data Uniform Resource Locator (URL). Pure .NET, no native dependencies. |
| **Content** | URL: `https://foundit.app/item/{opaque_id}` | Simple URL encoding. No app-specific deep links needed. |
| **ID Format** | Nano Identifier (NanoID) via Nanoid.Net (21 chars, URL-safe alphabet) | Non-sequential, non-guessable, collision-resistant. ~149 years at 1000 IDs/hour before 1% collision probability. .NET port of the NanoID concept. |

---

## 3. Data Model
[Back to Table of Contents](#table-of-contents)

### 3.1 Domain Model (Class Diagram)
[Back to Table of Contents](#table-of-contents)

The domain model below represents the C# classes as they would be implemented in the codebase. These classes map directly to Entity Framework Core (EF Core) entities — the database schema is generated from them via migrations. Properties use C# types, nullable properties are marked with `?`, and navigation properties (e.g., `List~Item~ Items`) represent relationships between entities.

> **Interactive Domain Model**: For the full interactive domain diagram with clickable relationships and user story walkthroughs, open [DomainModel/catalogue-commerce.html](../DomainModel/catalogue-commerce.html) in a browser.

> For the database-level view (tables, foreign keys, column types), see [Appendix A: Entity Relationship Diagram](#appendix-a-entity-relationship-diagram).

```mermaid
classDiagram
    direction TB

    class Account {
        +Guid Id
        +string Email
        +string? PasswordHash
        +string DisplayName
        +AccountStatus Status
        +DateTime TermsAcceptedAt
        +DateTime PrivacyAcceptedAt
        +JsonDocument? NotificationPrefs
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +DateTime? DeletedAt
        +List~AuthProvider~ AuthProviders
        +List~FamilyMember~ FamilyMembers
        +List~Item~ Items
        +List~Order~ Orders
        +List~Tag~ Tags
        +List~Notification~ Notifications
    }

    class AuthProvider {
        +Guid Id
        +Guid AccountId
        +string Provider
        +string ProviderAccountId
        +DateTime CreatedAt
        +Account Account
    }

    class FamilyMember {
        +Guid Id
        +Guid AccountId
        +string Name
        +string DisplayName
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +Account Account
        +List~Item~ Items
    }

    class Item {
        +Guid Id
        +Guid AccountId
        +Guid? FamilyMemberId
        +Guid CategoryId
        +string Name
        +string? Description
        +ItemStatus Status
        +bool IsPinned
        +bool ShowNameOnTag
        +bool ShowNameOnFinder
        +decimal? RewardAmount
        +string? RewardCurrency
        +DateTime? LostAt
        +DateTime? FoundAt
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +Account Account
        +FamilyMember? FamilyMember
        +Category Category
        +Tag? Tag
        +List~ItemPhoto~ Photos
        +List~OrderItem~ OrderItems
    }

    class ItemPhoto {
        +Guid Id
        +Guid ItemId
        +string Url
        +string ThumbnailUrl
        +int SortOrder
        +DateTime CreatedAt
        +Item Item
    }

    class Category {
        +Guid Id
        +Guid? ParentId
        +string Name
        +string? IconUrl
        +int Depth
        +DateTime CreatedAt
        +Category? Parent
        +List~Category~ Children
        +List~Item~ Items
        +List~ProductCategory~ ProductCategories
    }

    class Tag {
        +Guid Id
        +string OpaqueId
        +Guid ItemId
        +Guid AccountId
        +TagStatus Status
        +string? QrCodeUrl
        +DateTime? ActivatedAt
        +DateTime? TransferredAt
        +DateTime CreatedAt
        +Item Item
        +Account Account
        +List~ScanEvent~ ScanEvents
        +List~OrderItem~ OrderItems
        +List~PrintOrder~ PrintOrders
    }

    class ScanEvent {
        +Guid Id
        +Guid TagId
        +ScanEventType Type
        +string? IpAddress
        +decimal? GeoLatitude
        +decimal? GeoLongitude
        +string? GeoCity
        +string? GeoCountry
        +string? LocationText
        +string? FinderName
        +string? FinderContact
        +string? FinderPhotoUrl
        +string? Message
        +DateTime CreatedAt
        +Tag Tag
    }

    class Order {
        +Guid Id
        +Guid AccountId
        +OrderStatus Status
        +decimal TotalAmount
        +string Currency
        +string? PaymentReference
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +Account Account
        +List~OrderItem~ OrderItems
        +Invoice? Invoice
    }

    class OrderItem {
        +Guid Id
        +Guid OrderId
        +OrderItemType Type
        +Guid? ItemId
        +Guid? TagId
        +Guid? TagVariantId
        +Guid? PrintTemplateId
        +Guid? ProductTemplateId
        +Guid? CreditBundleId
        +string? PrintFormat
        +int Quantity
        +decimal UnitPrice
        +DateTime CreatedAt
        +Order Order
        +Item? Item
        +Tag? Tag
        +CreditBundle? CreditBundle
        +PrintOrder? PrintOrder
        +TagOrder? TagOrder
    }

    class PrintOrder {
        +Guid Id
        +Guid OrderItemId
        +Guid TagId
        +string Format
        +PrintOrderStatus Status
        +string? TrackingNumber
        +DateTime? DispatchedAt
        +DateTime? DeliveredAt
        +DateTime CreatedAt
        +OrderItem OrderItem
        +Tag Tag
    }

    class Notification {
        +Guid Id
        +Guid AccountId
        +string Type
        +string Title
        +string Body
        +JsonDocument? Data
        +bool IsRead
        +DateTime CreatedAt
        +Account Account
    }

    class PriceCatalogue {
        <<deprecated>>
        +Guid Id
        +PriceCatalogueType Type
        +string Name
        +string? Description
        +decimal Price
        +string Currency
        +int? BundleSize
        +string? PrintFormat
        +bool IsActive
        +int SortOrder
        +DateTime CreatedAt
        +DateTime UpdatedAt
    }

    class TagOrder {
        <<deprecated>>
        +Guid Id
        +Guid OrderItemId
        +Guid TagId
        +TagOrderStatus Status
        +DateTime? QrCodeGeneratedAt
        +DateTime CreatedAt
        +OrderItem OrderItem
        +Tag Tag
    }

    class PrintProduct {
        +Guid Id
        +string Name
        +string? Description
        +bool IsActive
        +int SortOrder
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +List~ProductCategory~ ProductCategories
        +List~ProductTemplate~ ProductTemplates
    }

    class ProductCategory {
        +Guid PrintProductId
        +Guid CategoryId
        +PrintProduct PrintProduct
        +Category Category
    }

    class PrintTemplate {
        +Guid Id
        +string Name
        +int WidthMm
        +int HeightMm
        +string Shape
        +string LayoutRules
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +List~ProductTemplate~ ProductTemplates
    }

    class ProductTemplate {
        +Guid Id
        +Guid PrintProductId
        +Guid PrintTemplateId
        +decimal Price
        +string Currency
        +bool IsActive
        +int SortOrder
        +DateTime CreatedAt
        +DateTime UpdatedAt
        +PrintProduct PrintProduct
        +PrintTemplate PrintTemplate
    }

    class CreditBundle {
        +Guid Id
        +string Name
        +string? Description
        +int CreditCount
        +decimal Price
        +string Currency
        +bool IsActive
        +int SortOrder
        +DateTime CreatedAt
        +DateTime UpdatedAt
    }

    class Invoice {
        +Guid Id
        +Guid OrderId
        +string InvoiceNumber
        +string? PdfUrl
        +DateTime GeneratedAt
        +Order Order
    }

    class AccountStatus {
        <<enumeration>>
        Active
        Deleted
    }

    class ItemStatus {
        <<enumeration>>
        Draft
        Active
        Lost
        Found
    }

    class TagStatus {
        <<enumeration>>
        Active
        Deactivated
    }

    class ScanEventType {
        <<enumeration>>
        Scan
        Report
    }

    class OrderStatus {
        <<enumeration>>
        Draft
        Pending
        Paid
        Failed
        Refunded
    }

    class OrderItemType {
        <<enumeration>>
        Tag
        Print
        CreditBundle
    }

    class PrintOrderStatus {
        <<enumeration>>
        Queued
        Printing
        Shipped
        Delivered
    }

    class TagOrderStatus {
        <<enumeration>>
        Completed
        Failed
    }

    class PriceCatalogueType {
        <<enumeration>>
        Tag
        Print
        Bundle
        Reprint
    }

    Account "1" --> "*" AuthProvider : has
    Account "1" --> "*" FamilyMember : has
    Account "1" --> "*" Item : owns
    Account "1" --> "*" Order : places
    Account "1" --> "*" Tag : holds
    Account "1" --> "*" Notification : receives

    FamilyMember "1" --> "*" Item : assigned to

    Item "1" --> "*" ItemPhoto : has
    Item "1" --> "0..1" Tag : activated by
    Item "*" --> "1" Category : categorised as

    Category "1" --> "*" Category : parent of
    Category "1" --> "*" ProductCategory : linked via

    Tag "1" --> "*" ScanEvent : scanned
    Tag "1" --> "*" PrintOrder : printed as

    Order "1" --> "*" OrderItem : contains
    Order "1" --> "0..1" Invoice : invoiced as

    OrderItem "1" --> "0..1" PrintOrder : fulfilled by
    OrderItem "*" --> "0..1" Item : purchases
    OrderItem "*" --> "0..1" Tag : references

    PrintProduct "1" --> "*" ProductCategory : available for
    PrintProduct "1" --> "*" ProductTemplate : priced via

    ProductTemplate "*" --> "1" PrintTemplate : uses
```

### 3.2 Table Definitions
[Back to Table of Contents](#table-of-contents)

#### accounts
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | Universally Unique Identifier (UUID) | Primary Key (PK) | |
| email | VARCHAR(255) | UNIQUE, NOT NULL | Primary email for the account |
| password_hash | VARCHAR(255) | NULLABLE | Null if using social-only login |
| display_name | VARCHAR(100) | NOT NULL | Account holder's name |
| status | Enumeration (ENUM) | NOT NULL, DEFAULT 'active' | active, deleted |
| terms_accepted_at | TIMESTAMP | NOT NULL | When T&Cs were accepted |
| privacy_accepted_at | TIMESTAMP | NOT NULL | When privacy policy was accepted |
| notification_prefs | JSON Binary (JSONB) | DEFAULT '{}' | Channel preferences |
| shipping_address | TEXT | NULLABLE | Delivery address for physical print orders |
| created_at | TIMESTAMP | NOT NULL | |
| updated_at | TIMESTAMP | NOT NULL | |
| deleted_at | TIMESTAMP | NULLABLE | Soft delete |

#### auth_providers
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| account_id | UUID | Foreign Key (FK) → accounts | |
| provider | VARCHAR(50) | NOT NULL | google, facebook, apple, twitter |
| provider_account_id | VARCHAR(255) | NOT NULL | ID from the OAuth provider |
| created_at | TIMESTAMP | NOT NULL | |
| | | UNIQUE(provider, provider_account_id) | Prevent duplicate links |

#### family_members
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| account_id | UUID | FK → accounts, NOT NULL | |
| name | VARCHAR(100) | NOT NULL | Internal name (e.g., "Johnny Smith") |
| display_name | VARCHAR(100) | NOT NULL | Shown to finders (e.g., "Johnny") |
| created_at | TIMESTAMP | NOT NULL | |
| updated_at | TIMESTAMP | NOT NULL | |

#### items
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| account_id | UUID | FK → accounts, NOT NULL | |
| family_member_id | UUID | FK → family_members, NULLABLE | Nullable for items not assigned to a person |
| category_id | UUID | FK → categories, NOT NULL | Required — determines print product recommendations |
| name | VARCHAR(255) | NOT NULL | e.g., "Blue Nike backpack" |
| description | TEXT | NULLABLE | Freeform description |
| status | ENUM | NOT NULL, DEFAULT 'draft' | draft, active, lost, found |
| is_pinned | BOOLEAN | DEFAULT false | Pinned to dashboard |
| show_name_on_tag | BOOLEAN | NOT NULL, DEFAULT true | Controls name visibility on QR image/print labels (PRIV-07) |
| show_name_on_finder | BOOLEAN | NOT NULL, DEFAULT true | Controls name visibility on finder web page (PRIV-08) |
| reward_amount | DECIMAL(10,2) | NULLABLE | Set when status = lost |
| reward_currency | VARCHAR(3) | NULLABLE | e.g., "ZAR" |
| lost_at | TIMESTAMP | NULLABLE | When marked lost |
| found_at | TIMESTAMP | NULLABLE | When marked found |
| created_at | TIMESTAMP | NOT NULL | |
| updated_at | TIMESTAMP | NOT NULL | |

#### item_photos
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| item_id | UUID | FK → items, NOT NULL | |
| url | VARCHAR(500) | NOT NULL | Full-size image URL |
| thumbnail_url | VARCHAR(500) | NOT NULL | Compressed thumbnail |
| sort_order | INTEGER | NOT NULL, DEFAULT 0 | Display ordering |
| created_at | TIMESTAMP | NOT NULL | |

#### categories (system-managed hierarchy)
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| parent_id | UUID | FK → categories, NULLABLE | Null for L1 categories. Self-referencing for L2+. |
| name | VARCHAR(50) | NOT NULL | e.g., "Clothing" (L1), "Backpack" (L2) |
| icon_url | VARCHAR(500) | NULLABLE | Monochrome line icon for L1 categories. L2 categories have no icon. |
| depth | INTEGER | NOT NULL, DEFAULT 0 | Computed: 0 for L1, 1 for L2. Business logic limits to 2 levels. |
| | | UNIQUE(parent_id, name) | No duplicate names within a parent |
| created_at | TIMESTAMP | NOT NULL | |

> **Note**: Categories are no longer user-scoped. The `account_id` column has been removed. Categories are system-managed by admin. The `item_categories` join table has been removed — items now have a direct `category_id` FK to categories.

#### tags (QR tags — the core product)
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | Internal ID |
| opaque_id | VARCHAR(21) | UNIQUE, NOT NULL | NanoID — used in QR URL |
| item_id | UUID | FK → items, UNIQUE, NOT NULL | One tag per item, permanently bound |
| account_id | UUID | FK → accounts, NOT NULL | Current owner (changes on transfer) |
| status | ENUM | NOT NULL, DEFAULT 'active' | active, deactivated |
| qr_code_url | VARCHAR(500) | NULLABLE | Pre-generated QR image URL |
| activated_at | TIMESTAMP | NULLABLE | When the tag was activated (credit consumed). Replaces tag_orders entity. |
| transferred_at | TIMESTAMP | NULLABLE | Last transfer date |
| created_at | TIMESTAMP | NOT NULL | |

#### scan_events
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| tag_id | UUID | FK → tags, NOT NULL | |
| type | ENUM | NOT NULL | scan, report |
| ip_address | INET | NULLABLE | For Internet Protocol (IP)-based geolocation |
| geo_latitude | DECIMAL(9,6) | NULLABLE | From IP or GPS |
| geo_longitude | DECIMAL(9,6) | NULLABLE | From IP or GPS |
| geo_city | VARCHAR(100) | NULLABLE | Resolved from IP |
| geo_country | VARCHAR(100) | NULLABLE | Resolved from IP |
| location_text | TEXT | NULLABLE | Finder's free-text location (reports only) |
| finder_name | VARCHAR(100) | NULLABLE | Reports only |
| finder_contact | VARCHAR(255) | NULLABLE | Email or phone (reports only) |
| finder_photo_url | VARCHAR(500) | NULLABLE | Reports only |
| message | TEXT | NULLABLE | Reports only |
| created_at | TIMESTAMP | NOT NULL | |

#### orders
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| account_id | UUID | FK → accounts, NOT NULL | |
| status | ENUM | NOT NULL, DEFAULT 'draft' | draft, pending, paid, failed, refunded |
| total_amount | DECIMAL(10,2) | NOT NULL | |
| currency | VARCHAR(3) | NOT NULL | e.g., "ZAR" |
| payment_reference | VARCHAR(255) | NULLABLE | PayFast `pf_payment_id` recorded on ITN |
| created_at | TIMESTAMP | NOT NULL | |
| updated_at | TIMESTAMP | NOT NULL | Set on every status transition |

> **Single-cart model**: each account has at most one `Draft` order at a time — this is the cart. There is no separate `is_in_cart` flag; `status = 'draft'` serves as the cart discriminator.

#### order_items
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| order_id | UUID | FK → orders, NOT NULL | |
| type | ENUM | NOT NULL | tag, print, credit_bundle |
| item_id | UUID | FK → items, NULLABLE | Populated for print items |
| tag_id | UUID | FK → tags, NULLABLE | The specific tag to print |
| tag_variant_id | UUID | FK → tag_variants, NULLABLE | Selected tag visual variant |
| print_template_id | UUID | FK → print_templates, NULLABLE | Selected print size/shape |
| product_template_id | UUID | FK → product_templates, NULLABLE | Selected purchasable SKU |
| credit_bundle_id | UUID | FK → credit_bundles, NULLABLE | Populated for credit bundle purchases |
| print_format | VARCHAR(50) | NULLABLE | sticker, iron_on, sewn_in, etc. |
| quantity | INTEGER | NOT NULL, DEFAULT 1 | |
| unit_price | DECIMAL(10,2) | NOT NULL | Price at time of purchase |
| created_at | TIMESTAMP | NOT NULL | |

#### print_orders
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| order_item_id | UUID | FK → order_items, NOT NULL | |
| tag_id | UUID | FK → tags, NOT NULL | Which tag to print |
| format | VARCHAR(50) | NOT NULL | sticker, iron_on, sewn_in |
| status | ENUM | NOT NULL, DEFAULT 'queued' | queued, printing, shipped, delivered |
| tracking_number | VARCHAR(100) | NULLABLE | Shipping tracking |
| dispatched_at | TIMESTAMP | NULLABLE | |
| delivered_at | TIMESTAMP | NULLABLE | |
| created_at | TIMESTAMP | NOT NULL | |

#### tag_orders (DEPRECATED)
[Back to Table of Contents](#table-of-contents)

> **Deprecated**: Replaced by `Tag.ActivatedAt`. Tag activation is now recorded directly on the tag entity.

#### price_catalogue (DEPRECATED)
[Back to Table of Contents](#table-of-contents)

> **Deprecated**: Replaced by `CreditBundle` + `PrintProduct` + `ProductTemplate`. See new catalogue & commerce entities below.

#### print_products
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| name | VARCHAR(100) | NOT NULL | e.g., "Vinyl Sticker", "Iron-On", "Sewn-In Label" |
| description | TEXT | NULLABLE | |
| is_active | BOOLEAN | NOT NULL, DEFAULT true | |
| sort_order | INTEGER | NOT NULL, DEFAULT 0 | |
| created_at | TIMESTAMP | NOT NULL | |
| updated_at | TIMESTAMP | NOT NULL | |

#### product_categories (join table)
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| print_product_id | UUID | FK → print_products | |
| category_id | UUID | FK → categories | |
| | | PK(print_product_id, category_id) | Links print products to categories they are available for |

#### print_templates
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| name | VARCHAR(100) | NOT NULL | e.g., "Small Square 25mm", "Large Rectangle 60x40mm" |
| width_mm | INTEGER | NOT NULL | Physical width in millimetres |
| height_mm | INTEGER | NOT NULL | Physical height in millimetres |
| shape | VARCHAR(20) | NOT NULL | square, rectangle |
| layout_rules | TEXT | NOT NULL | Which branding elements fit at this size (ASSET-03) |
| created_at | TIMESTAMP | NOT NULL | |
| updated_at | TIMESTAMP | NOT NULL | |

#### product_templates (purchasable SKU)
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| print_product_id | UUID | FK → print_products, NOT NULL | |
| print_template_id | UUID | FK → print_templates, NOT NULL | |
| price | DECIMAL(10,2) | NOT NULL | |
| currency | VARCHAR(3) | NOT NULL | |
| is_active | BOOLEAN | NOT NULL, DEFAULT true | |
| sort_order | INTEGER | NOT NULL, DEFAULT 0 | |
| created_at | TIMESTAMP | NOT NULL | |
| updated_at | TIMESTAMP | NOT NULL | |
| | | UNIQUE(print_product_id, print_template_id) | One price per product+template combination |

#### credit_bundles
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| name | VARCHAR(100) | NOT NULL | e.g., "5-Pack", "10-Pack" |
| description | TEXT | NULLABLE | |
| credit_count | INTEGER | NOT NULL | Number of tag credits in the bundle |
| price | DECIMAL(10,2) | NOT NULL | |
| currency | VARCHAR(3) | NOT NULL | |
| is_active | BOOLEAN | NOT NULL, DEFAULT true | |
| sort_order | INTEGER | NOT NULL, DEFAULT 0 | |
| created_at | TIMESTAMP | NOT NULL | |
| updated_at | TIMESTAMP | NOT NULL | |

#### invoices
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| order_id | UUID | FK → orders, UNIQUE, NOT NULL | 1:1 with Order |
| invoice_number | VARCHAR(50) | UNIQUE, NOT NULL | Sequential invoice number |
| pdf_url | VARCHAR(500) | NULLABLE | URL to generated PDF |
| generated_at | TIMESTAMP | NOT NULL | |

#### notifications
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| account_id | UUID | FK → accounts, NOT NULL | |
| type | VARCHAR(50) | NOT NULL | scan, report, order_update, system |
| title | VARCHAR(255) | NOT NULL | |
| body | TEXT | NOT NULL | |
| data | JSONB | NULLABLE | Structured payload (item_id, scan_event_id, etc.) |
| is_read | BOOLEAN | NOT NULL, DEFAULT false | |
| created_at | TIMESTAMP | NOT NULL | |

### 3.3 Enumerations
[Back to Table of Contents](#table-of-contents)

```
AccountStatus:    active | deleted
ItemStatus:       draft | active | lost | found
TagStatus:        active | deactivated
ScanEventType:    scan | report
OrderStatus:      draft | pending | paid | failed | refunded
OrderItemType:    tag | print | credit_bundle
PrintOrderStatus: queued | printing | shipped | delivered
TagOrderStatus:   completed | failed  (DEPRECATED — see Tag.ActivatedAt)
PriceCatalogType: tag | print | bundle | reprint  (DEPRECATED — see CreditBundle, ProductTemplate)
PrintShape:       square | rectangle
AuthProvider:     email | google | facebook | apple | twitter
PrintFormat:      sticker | iron_on | sewn_in  (extensible)
NotificationType: scan | report | order_update | system
```

### 3.4 Key Constraints & Rules
[Back to Table of Contents](#table-of-contents)

| Rule | Enforcement | Req ID |
|------|-------------|--------|
| Items are fully editable after activation; only credit consumption is permanent | Application layer | ITEM-08 |
| One tag per item, permanently bound | UNIQUE constraint on tags.item_id | TAG-02 |
| Tag opaque_id is non-guessable | NanoID generation (21 chars) | TAG-07, ABUSE-02 |
| Max 5 photos per item | Application layer check on insert | ITEM-02 |
| Reward only settable when item status = lost | Application layer validation | LOST-02 |
| Finder contact always optional; reward serves as motivation | Finder page form validation (server-side) | FIND-11, FIND-14 |
| Account deletion soft-deletes, deactivates all tags | Application layer cascade | AUTH-03 |
| Tag transfer updates `account_id` on tag, not on item | Application layer | TAG-05 |

---

## 4. API Specification
[Back to Table of Contents](#table-of-contents)

### 4.1 API Design Principles
[Back to Table of Contents](#table-of-contents)

- **Base URL**: `https://api.foundit.app/v1`
- **Format**: JSON request/response (System.Text.Json serialisation)
- **Auth**: Bearer token (JWT) in `Authorization` header for authenticated endpoints (ASP.NET Core JWT bearer middleware)
- **Errors**: Consistent error envelope using `ProblemDetails` (RFC 7807) — the ASP.NET Core standard for structured error responses
- **Pagination**: Cursor-based for lists: `?cursor=xxx&limit=20`
- **Versioning**: URL path versioning (`/v1/`) using ASP.NET Core route groups or Asp.Versioning NuGet package
- **i18n**: `Accept-Language` header for localised error messages (via ASP.NET Core request localisation middleware)
- **API Documentation**: OpenAPI (Swagger) specification auto-generated from controllers/endpoints using ASP.NET Core's built-in `Microsoft.AspNetCore.OpenApi`. Swagger UI available at `/swagger` for interactive API exploration and testing. The OpenAPI spec enables third-party systems and developers to discover and consume the API programmatically.

### 4.2 Authentication Endpoints
[Back to Table of Contents](#table-of-contents)

```
POST   /v1/auth/register          Register with email/password
POST   /v1/auth/login             Login with email/password
POST   /v1/auth/social            Social login (provider + token)
POST   /v1/auth/link-provider     Link additional auth provider to account
DELETE /v1/auth/unlink-provider    Remove an auth provider from account
POST   /v1/auth/refresh           Refresh JWT token
POST   /v1/auth/logout            Invalidate session
DELETE /v1/auth/account           Delete account (soft delete + deactivate tags)
GET    /v1/auth/me                Get current account details
PATCH  /v1/auth/me                Update account details (name, notification prefs)
```

### 4.3 Family Member Endpoints
[Back to Table of Contents](#table-of-contents)

```
GET    /v1/family-members              List all family members
POST   /v1/family-members              Create a family member
GET    /v1/family-members/:id          Get a family member
PATCH  /v1/family-members/:id          Update name/display_name
DELETE /v1/family-members/:id          Remove a family member
```

### 4.4 Item Endpoints
[Back to Table of Contents](#table-of-contents)

```
GET    /v1/items                       List items (filterable by status, family_member, category)
POST   /v1/items                       Create item (draft status)
POST   /v1/items/bulk                  Bulk create items (rapid-add flow)
GET    /v1/items/:id                   Get item detail with photos, tags, activity
PATCH  /v1/items/:id                   Update item (always editable — name, description, photos, categories, privacy settings)
DELETE /v1/items/:id                   Delete draft item (blocked if activated)

POST   /v1/items/:id/photos            Upload photo(s)
DELETE /v1/items/:id/photos/:photoId   Remove a photo
PATCH  /v1/items/:id/photos/reorder    Reorder photos

POST   /v1/items/:id/lost              Mark item as lost (optional: reward_amount)
PATCH  /v1/items/:id/lost              Update reward amount
POST   /v1/items/:id/found             Mark item as found
POST   /v1/items/:id/pin               Pin item to dashboard
DELETE /v1/items/:id/pin               Unpin item from dashboard

PATCH  /v1/items/:id/reassign          Reassign to different family member

GET    /v1/items/:id/activity          Get scan events + reports (paginated)
```

**Categories (system-managed, read-only for users):**
```
GET    /v1/categories                  List all categories (hierarchical, with L1 and L2)
GET    /v1/categories/:id              Get category detail with children
```

> **Note**: Categories are now system-managed by admin. User CRUD endpoints have been removed. Category assignment is part of item creation/update via `category_id` on PATCH/POST /v1/items. Admin category management endpoints are under `/v1/admin/categories`.

### 4.5 Tag Endpoints
[Back to Table of Contents](#table-of-contents)

```
GET    /v1/tags                        List all tags (with item info)
GET    /v1/tags/:id                    Get tag details
GET    /v1/tags/:id/qr                 Get QR code image (PNG/SVG)
GET    /v1/tags/:id/qr/download        Download QR code as file
POST   /v1/tags/:id/transfer           Initiate transfer to another account (by email)
POST   /v1/tags/accept-transfer        Accept a pending transfer
```

### 4.6 Cart & Checkout Endpoints
[Back to Table of Contents](#table-of-contents)

The cart is the single `Draft` order for the authenticated account. There is no separate cart entity — `OrderStatus.Draft` IS the cart.

```
# Cart — read
GET    /v1/orders/cart                          Get current cart (returns null if empty)
GET    /v1/orders/cart/count                    Get total line-item count (for badge)
GET    /v1/orders/cart/item/:itemId             Get cart filtered to a specific item

# Cart — mutate
POST   /v1/orders                               Add/replace print items for an item (body: CreateDraftOrderRequest)
POST   /v1/orders/credit-bundle                 Add a credit bundle line to the cart (body: AddCreditBundleRequest)
PATCH  /v1/orders/:orderId/items/:itemId        Update a cart line (quantity, productTemplateId, unitPrice)
DELETE /v1/orders/:orderId/items/:itemId        Remove a line from the cart
DELETE /v1/orders/:id                           Clear / delete the entire cart order

# Order history (non-draft)
GET    /v1/orders/:id                           Get any order by ID
GET    /v1/orders/history                       List paid/failed/refunded orders

# Checkout — PayFast
POST   /v1/payments/checkout                    Initiate PayFast checkout; returns redirect URL + form fields
POST   /v1/payments/notify                      PayFast ITN webhook (anonymous; called by PayFast servers)
POST   /v1/payments/:paymentId/cancel           Cancel a pending payment, restore order to Draft
```

### 4.7 Print Order Endpoints
[Back to Table of Contents](#table-of-contents)

> **Status**: Print orders are created automatically on `OrderStatus.Paid` (via the ITN handler). A dedicated user-facing `PrintOrdersController` is not yet implemented — fulfillment tracking is currently admin-only.

```
# Admin — fulfillment (requires admin role)
GET    /v1/admin/print-orders                  List all print orders (filterable by status)
PATCH  /v1/admin/print-orders/:id              Update status (printing, shipped, delivered)
PATCH  /v1/admin/print-orders/:id/tracking     Set tracking number
POST   /v1/admin/print-orders/:id/dispatch     Mark as dispatched

# Catalogue — public read
GET    /v1/print-products              List active print products
GET    /v1/print-templates             List active print templates
```

### 4.8 Finder Endpoints
[Back to Table of Contents](#table-of-contents)

**These are PUBLIC — no authentication required.**

```
GET    /v1/finder/item/:opaqueId       Get item info for scan page (registers scan event)
POST   /v1/finder/item/:opaqueId/report Submit a found report
POST   /v1/finder/item/:opaqueId/photo  Upload a photo with report (multipart)
```

**GET /v1/finder/item/:opaqueId response:**
```json
{
  "item": {
    "name": "Blue Nike backpack",
    "description": "Medium size, has a keychain attached",
    "photos": [
      { "url": "https://cdn.foundit.app/...", "thumbnail_url": "..." }
    ],
    "status": "lost",
    "owner_display_name": "Johnny",
    "reward": {
      "amount": 500,
      "currency": "ZAR"
    },
    "reward_active": true,
    "show_name": true
  },
  "account_deleted": false
}
```

Note: **No owner personal details** are included. Only display_name (if `show_name_on_finder` is true for the item), item info, and reward info. The `owner_display_name` field is null when the per-item `ShowNameOnFinder` toggle is disabled (PRIV-08).

### 4.9 Notification Endpoints
[Back to Table of Contents](#table-of-contents)

```
GET    /v1/notifications               List notifications (paginated, filterable by type/read status)
GET    /v1/notifications/unread-count   Get unread count (for badge display)
PATCH  /v1/notifications/:id/read      Mark as read
POST   /v1/notifications/read-all      Mark all as read
GET    /v1/notifications/preferences   Get notification channel preferences
PATCH  /v1/notifications/preferences   Update notification channel preferences
```

### 4.10 Admin Endpoints
[Back to Table of Contents](#table-of-contents)

**Requires admin role.**

```
# Fulfillment
GET    /v1/admin/print-orders          List all print orders (filterable by status)
PATCH  /v1/admin/print-orders/:id      Update print order status (printing, shipped, delivered)
PATCH  /v1/admin/print-orders/:id/tracking  Set tracking number
POST   /v1/admin/print-orders/:id/dispatch  Mark as dispatched

# Price Catalogue
GET    /v1/admin/price-catalogue       List all pricing (including inactive)
POST   /v1/admin/price-catalogue       Create pricing tier
PATCH  /v1/admin/price-catalogue/:id   Update pricing tier
DELETE /v1/admin/price-catalogue/:id   Deactivate pricing tier

# Print Formats
GET    /v1/admin/print-formats         List all print formats
POST   /v1/admin/print-formats         Add new print format
PATCH  /v1/admin/print-formats/:id     Update print format
DELETE /v1/admin/print-formats/:id     Deactivate print format

# Categories (system-managed)
GET    /v1/admin/categories            List all categories (including inactive)
POST   /v1/admin/categories            Create category (L1 or L2)
PATCH  /v1/admin/categories/:id        Update category (name, icon)
DELETE /v1/admin/categories/:id        Deactivate category

# Print Products & Templates
GET    /v1/admin/print-products        List all print products
POST   /v1/admin/print-products        Create print product
PATCH  /v1/admin/print-products/:id    Update print product
GET    /v1/admin/print-templates       List all print templates
POST   /v1/admin/print-templates       Create print template
PATCH  /v1/admin/print-templates/:id   Update print template
GET    /v1/admin/product-templates     List all product templates (purchasable SKUs)
POST   /v1/admin/product-templates     Create product template
PATCH  /v1/admin/product-templates/:id Update product template

# Credit Bundles
GET    /v1/admin/credit-bundles        List all credit bundles
POST   /v1/admin/credit-bundles        Create credit bundle
PATCH  /v1/admin/credit-bundles/:id    Update credit bundle

# Overview
GET    /v1/admin/stats                 Dashboard stats (users, items, tags, orders, scans)
```

### 4.11 MCP Interface
[Back to Table of Contents](#table-of-contents)

The MCP (Model Context Protocol) server wraps the API and exposes tools that AI assistants can call. This enables natural language queries over account data.

**MCP Tools to expose:**

| Tool | Description | Example Query |
|------|-------------|---------------|
| `list_items` | List items with filters | "Show me all lost items" |
| `get_item_activity` | Get scans/reports for an item | "Has anyone scanned Johnny's backpack?" |
| `get_scan_summary` | Aggregate scan data | "How many scans did we get this week?" |
| `list_orders` | Order history | "What have I spent on tags?" |
| `list_notifications` | Recent notifications | "Any new reports today?" |
| `get_account_summary` | Account overview | "How many items do I have registered?" |
| `list_family_members` | Family overview | "Which family member has the most items?" |

**MCP Resource URIs:**
```
foundit://items/{id}
foundit://tags/{id}
foundit://orders/{id}
foundit://family-members/{id}
foundit://notifications
```

The MCP server authenticates using the same JWT tokens, so it respects account boundaries — an owner can only query their own data.

#### MCP Access Scope — Design Decision
[Back to Table of Contents](#table-of-contents)

The MCP interface deliberately exposes only **read-only query tools**. It does not cover writes, cart operations, or admin functions. Three options were evaluated:

| Option | Scope | Risk | Example |
|--------|-------|------|---------|
| **A — Read-only analytics (chosen)** | Queries only — items, scans, orders, notifications, family members | None — no data can be modified via AI tools | "How many scans did Johnny's backpack get this week?" |
| **B — Full API access** | All endpoints including writes, payments, account deletion | High — an AI tool could accidentally delete items, place orders, or modify account data | "Register these 5 items and assign them to Sarah" |
| **C — Tiered access** | Read tools + safe writes (mark lost/found, update reward, pin items) but excluding payments, deletion, and transfers | Low — only non-destructive writes exposed | "Mark Johnny's backpack as lost with a R200 reward" |

**Decision: Option A — read-only analytics layer.**

**Rationale:**
- The original intent of the MCP interface is to serve as the primary analytics tool, replacing the need for custom dashboards in the early phases
- Read-only access eliminates any risk of AI tools modifying data unintentionally
- The owner dashboard handles all write operations through a controlled, validated UI
- This is the simplest and safest starting point

**Future consideration:** Option C (tiered access) is a natural evolution if owners want to manage items via AI assistants. The API endpoints already exist — adding safe write tools to MCP would be a matter of curating which operations are exposed and adding confirmation flows. Option B (full access) is not recommended due to the risk of unintended financial or destructive operations.

---

## 5. Finder Page Architecture
[Back to Table of Contents](#table-of-contents)

### 5.1 Request Flow
[Back to Table of Contents](#table-of-contents)

```
Phone Camera → QR Code → HTTPS GET foundit.app/item/x7Kq9m
                                    │
                                    ▼
                         ┌─────────────────────┐
                         │ Razor Pages Server   │
                         │ (ASP.NET Core)       │
                         │                      │
                         │ 1. OnGet() handler   │
                         │    parses opaque_id  │
                         │ 2. Call API service:  │
                         │    GET /finder/item/ │
                         │    x7Kq9m            │
                         │ 3. Log scan event    │
                         │ 4. Render .cshtml    │
                         │    Razor template    │
                         │ 5. Return response   │
                         └──────────┬──────────┘
                                    │
                                    ▼
                         ┌─────────────────────┐
                         │  Browser renders:    │
                         │  - Item info + photo │
                         │  - Status message    │
                         │  - "I Found This"    │
                         │    button            │
                         │                      │
                         │  Form submits via    │
                         │  standard POST →     │
                         │  OnPost() handler    │
                         │  (no JS required)    │
                         │                      │
                         │  JS enhances:        │
                         │  - GPS location      │
                         │  - Photo upload      │
                         │  - Retry on failure  │
                         └─────────────────────┘
```

### 5.2 Page States
[Back to Table of Contents](#table-of-contents)

| State | Trigger | Content |
|-------|---------|---------|
| **Active (not lost)** | Item status = active | Item info + "The owner may not know this is missing" + report form |
| **Lost (no reward)** | Item status = lost, no reward | Item info + "[Name] is missing this!" + urgency styling + report form |
| **Lost (with reward)** | Item status = lost, reward set | Same as above + reward banner + contact field optional (reward motivates) |
| **Account deleted** | Account soft-deleted | "This item's account no longer exists" message, no report form |
| **Invalid tag** | opaque_id not found | "This tag is not recognised" error page |

### 5.3 Performance Budget
[Back to Table of Contents](#table-of-contents)

| Metric | Target | Approach |
|--------|--------|----------|
| **HTML payload** | < 15KB (gzipped) | Server-rendered, inline critical CSS |
| **Time to interactive** | < 2 seconds on 3G | No render-blocking resources |
| **Total page weight** | < 100KB (excluding item photos) | Minimal JS, no framework |
| **Item photos** | Lazy-loaded, thumbnails first | CDN-served, Web Picture (WebP) format |
| **JS bundle** | < 10KB (optional enhancement) | GPS, photo upload, retry logic |

---

## 6. Security Design
[Back to Table of Contents](#table-of-contents)

### 6.1 Authentication & Authorisation
[Back to Table of Contents](#table-of-contents)

| Concern | Approach |
|---------|----------|
| **Session tokens** | JWT with short expiry (15min access, 7-day refresh) via built-in JWT bearer middleware |
| **Password storage** | ASP.NET Core Identity (PBKDF2 with HMAC-SHA256 by default, configurable) |
| **Social OAuth** | Server-side OAuth flow via built-in OAuth middleware (not implicit grant) |
| **Admin access** | Role field on account, checked via `[Authorize(Roles = "Admin")]` attributes and policy-based authorisation |
| **API authorisation** | Every endpoint validates account ownership of requested resources via resource-based authorisation |
| **Cross-Origin Resource Sharing (CORS)** | Whitelist owner app domain only. Finder endpoints allow any origin. Configured via ASP.NET Core CORS middleware. |

### 6.2 Tag ID Generation
[Back to Table of Contents](#table-of-contents)

- **Algorithm**: NanoID with custom URL-safe alphabet (A-Za-z0-9), 21 characters
- **Entropy**: ~124 bits — comparable to UUIDv4
- **Collision probability**: Negligible at any realistic scale
- **Enumeration resistance**: 62^21 possible IDs — brute-force scanning is infeasible

### 6.3 Rate Limiting
[Back to Table of Contents](#table-of-contents)

| Endpoint Group | Limit | Window |
|---------------|-------|--------|
| Finder page loads | 30 requests | per minute per IP |
| Finder report submissions | 5 submissions | per minute per IP |
| Auth login attempts | 10 attempts | per minute per IP |
| API general | 100 requests | per minute per token |
| Admin endpoints | 200 requests | per minute per token |

**Implementation**: ASP.NET Core has built-in rate limiting middleware (`Microsoft.AspNetCore.RateLimiting`) supporting fixed window, sliding window, token bucket, and concurrency limiters. Applied via `[EnableRateLimiting]` attributes or globally.

### 6.4 Data Privacy
[Back to Table of Contents](#table-of-contents)

| Data | Visibility | Storage |
|------|-----------|---------|
| Owner email, phone, surname | Never exposed to finders | Encrypted at rest |
| Family member display_name | Visible to finders (owner-configured) | Plaintext |
| Finder contact details | Visible to item owner only | Encrypted at rest |
| IP addresses (scan events) | Visible to item owner as approximate location | Stored, resolved to city-level geo, IP discarded after 90 days |
| Item photos | Visible to finders on scan page | CDN-hosted, access controlled by tag status |

---

## 7. Notification Architecture
[Back to Table of Contents](#table-of-contents)

```
Scan Event / Report Created
         │
         ▼
┌─────────────────────┐
│ Notification Service│
│                     │
│ 1. Create DB record │
│    (web notification│
│     always)         │
│                     │
│ 2. Check account    │
│    preferences      │
│                     │
│ 3. Dispatch to      │
│    enabled channels:│
│    ┌───────────┐    │
│    │ Web (DB)  │◄───│── Always (MVP)
│    │ Email     │◄───│── Phase 2
│    │ SMS       │◄───│── Future
│    │ WhatsApp  │◄───│── Future
│    │ Push      │◄───│── Future (app)
│    └───────────┘    │
└─────────────────────┘
```

### Background Job Strategy
[Back to Table of Contents](#table-of-contents)

The system needs background processing for tasks that shouldn't block the user's request. Two .NET technologies are available, and we phase them in as complexity grows:

**IHostedService** (built-in to ASP.NET Core) — runs inside the application process with zero external dependencies. Suitable for simple fire-and-forget tasks.

**Hangfire** (NuGet package) — a full job management framework with automatic retries, a monitoring dashboard, scheduled/recurring jobs, and persistence to the database. Jobs survive application restarts. Uses the existing PostgreSQL database as its job store — no Redis or additional infrastructure required.

#### Phased Approach
[Back to Table of Contents](#table-of-contents)

| Phase | Jobs | Technology | Rationale |
|-------|------|-----------|-----------|
| **MVP** | Web notification after scan/report | IHostedService | Simple fire-and-forget. SignalR pushes to connected clients in real time. |
| **MVP** | QR code generation after tag purchase | IHostedService | Quick, reliable, no retry needed. |
| **MVP** | Image compression on upload | IHostedService | Runs inline or as a background task. |
| **Phase 2** | Email notification dispatch | Hangfire | Email delivery can fail — needs automatic retries with backoff. Hangfire dashboard gives visibility into failed sends. |
| **Future** | SMS / WhatsApp dispatch | Hangfire | External API calls need retry logic and monitoring. |
| **Future** | Scheduled digest notifications | Hangfire | Recurring job support built-in. |

#### When to Migrate from IHostedService to Hangfire
[Back to Table of Contents](#table-of-contents)

The trigger to introduce Hangfire is when **any** of these become true:
- A job needs **automatic retries** (e.g., email sending)
- You need **visibility** into failed jobs (a dashboard)
- You need **scheduled or recurring** jobs
- A job must **survive application restarts** (persist to database)

For MVP, IHostedService is sufficient. When email notifications are added (Phase 2), introduce Hangfire and migrate all background jobs to it for consistency.

### Notification Dispatch Flow
[Back to Table of Contents](#table-of-contents)

```
Scan Event / Report Created
         │
         ▼
┌──────────────────────────────────────────────┐
│ Notification Service                         │
│                                              │
│ 1. Create notification record in database    │
│    (web notification — always)               │
│                                              │
│ 2. Push to connected clients via SignalR     │
│    (real-time, if owner is online)           │
│                                              │
│ 3. Check account notification preferences    │
│                                              │
│ 4. Queue background jobs for enabled         │
│    channels:                                 │
│    ┌──────────────────────────────────────┐  │
│    │ Web (DB + SignalR)  ◄── Always (MVP) │  │
│    │ Email (MailKit)     ◄── Phase 2      │  │
│    │ SMS (Twilio)        ◄── Future       │  │
│    │ WhatsApp (Twilio)   ◄── Future       │  │
│    │ Push Notification   ◄── Future (app) │  │
│    └──────────────────────────────────────┘  │
│                                              │
│ MVP: IHostedService (fire-and-forget)        │
│ Phase 2+: Hangfire (retries, monitoring)     │
└──────────────────────────────────────────────┘
```

**Email dispatch**: Via MailKit or FluentEmail (NuGet packages). Hangfire handles retry logic — if an email fails, it retries with exponential backoff before flagging as failed in the dashboard.

---

## 8. File Storage & Image Processing
[Back to Table of Contents](#table-of-contents)

### 8.1 Storage Abstraction
[Back to Table of Contents](#table-of-contents)

All file storage is accessed through an `IFileStorageService` interface. This allows the storage backend to be swapped without changing any business logic — only a configuration change is needed.

```
IFileStorageService
├── SaveAsync(stream, fileName) → returns URL
├── DeleteAsync(fileName)
└── GetUrlAsync(fileName) → returns public URL

Implementations:
├── LocalFileStorageService    (MVP — files on disk)
└── S3FileStorageService       (later — S3-compatible object storage)
```

### 8.2 Phased Storage Architecture
[Back to Table of Contents](#table-of-contents)

| Phase | Storage Backend | Image Serving | CDN | When to Migrate |
|-------|----------------|---------------|-----|-----------------|
| **MVP** | Local disk on Hetzner VPS | ASP.NET Core serves static files directly via Kestrel | None | Sufficient for low traffic and early users |
| **Phase 2** | Local disk or Hetzner Object Storage (S3-compatible, ~€5/TB/month) | Cloudflare free tier in front of the server | Cloudflare (free) | When image load times impact finder page performance, or disk space becomes a concern |
| **Phase 3** | S3-compatible storage (Hetzner, AWS S3, or Cloudflare R2) | Cloudflare CDN or AWS CloudFront | Full CDN | When scaling internationally or traffic demands dedicated image infrastructure |

**MVP storage layout on the VPS:**
```
/var/foundit/uploads/
├── items/
│   ├── {item_id}/
│   │   ├── full_1.webp
│   │   ├── thumb_1.webp
│   │   ├── full_2.webp
│   │   └── thumb_2.webp
│   └── ...
└── reports/
    └── {scan_event_id}/
        └── photo.webp
```

ASP.NET Core serves these via `app.UseStaticFiles()` with a mapped path (e.g., `/uploads/items/...`). URLs stored in the database are relative paths, so when migrating to S3 the `IFileStorageService` implementation changes the URL prefix — no database migration needed.

### 8.3 Image Processing Pipeline
[Back to Table of Contents](#table-of-contents)

```
User uploads photo
         │
         ▼
┌─────────────────────┐
│  API Server         │
│                     │
│  1. Validate file   │
│     (type, size)    │
│  2. Compress with   │
│     ImageSharp:     │
│     - Full: max     │
│       1200px wide,  │
│       80% quality   │
│     - Thumb: 300px, │
│       60% quality   │
│     - Format: WebP  │
│       (JPEG fallbk) │
│  3. Save via        │
│     IFileStorage-   │
│     Service         │
│  4. Store URLs in   │
│     item_photos     │
└─────────────────────┘
         │
         ▼
┌─────────────────────┐
│  MVP: Kestrel       │
│  serves files       │
│  directly           │
│                     │
│  Later: CDN         │
│  (Cloudflare)       │
│  serves images with │
│  cache headers      │
│  (long TTL)         │
└─────────────────────┘
```

### 8.4 Constraints
[Back to Table of Contents](#table-of-contents)

- Max 5 photos per item
- Max upload size: 10MB per photo (before compression)
- Accepted formats: JPEG, PNG, WebP, High Efficiency Image Container (HEIC) (converted to WebP on upload)
- Finder report photos: same processing, stored separately

---

## 9. Internationalisation
[Back to Table of Contents](#table-of-contents)

| Aspect | Approach |
|--------|----------|
| **Framework** | Built-in `IStringLocalizer` / `IHtmlLocalizer` (ASP.NET Core localisation middleware) |
| **Translation files** | .resx resource files per locale: `Resources/SharedResource.en.resx`, future `af.resx`, `zu.resx`, etc. |
| **API** | Accepts `Accept-Language` header via ASP.NET Core request localisation middleware. Error messages and notification text are localised. |
| **Finder page** | Auto-detect browser language via `Accept-Language`. Fallback to English. |
| **Currency** | Multi-currency support in price catalogue and orders. Display formatting via `CultureInfo` and `ToString("C")` / custom formatters. |
| **Dates** | Stored as Coordinated Universal Time (UTC). Displayed in user's timezone via `TimeZoneInfo` and `CultureInfo`-aware formatting. |

---

## 10. Design Decisions & Trade-offs
[Back to Table of Contents](#table-of-contents)

| Decision | Choice | Alternative Considered | Rationale |
|----------|--------|----------------------|-----------|
| **Separate finder page project** | Yes (Razor Pages) | Same Blazor app as owner dashboard | Performance isolation. Finder page has radically different requirements (ultra-light, public, SSR). Separate Razor Pages project means independent scaling and optimisation. Can still share the same solution. |
| **PostgreSQL over MongoDB** | PostgreSQL | MongoDB | Strong relational model needed (account → members → items → tags → scans). JSONB gives flexibility where needed. Better for transactional integrity (payments, tag activation). |
| **JWT over sessions** | JWT | Server-side sessions | Stateless API supports future mobile app. Short-lived access tokens mitigate token theft risk. |
| **REST over GraphQL** | REST | GraphQL | Simpler for this domain. Clear resource boundaries. Easier caching. GraphQL adds complexity without proportional benefit here. |
| **NanoID over UUID for tag IDs** | NanoID (21 chars) | UUIDv4 (36 chars) | Shorter URLs in QR codes. URL-safe by default. Same collision resistance. |
| **Soft delete for accounts** | Soft delete | Hard delete | Tags exist in the physical world. If a deleted account's tag is scanned, we need to show "account deleted" rather than a 404. |
| **Reward data on item table** | Inline on items | Separate lost_items table | Simpler queries. Reward is a transient state of the item, not a separate entity. Avoids joins on every finder page load. |
| **Payment provider abstraction** | C# interface + DI | Direct integration | South Africa needs PayFast/Yoco; international needs Stripe. C# interfaces with ASP.NET Core dependency injection make the abstraction layer clean. Providers can be swapped without touching business logic. |
| **MCP from day one** | Yes | Add later | Founder's priority. Serves as primary analytics tool, reducing need for custom dashboards. Low implementation cost if API is well-structured. |
| **MudBlazor over Radzen** | MudBlazor | Radzen Blazor | Consumer-friendly Material Design, larger community (4x stars, 7x downloads), better chip/dialog/notification components. Radzen's data grid advantage is not critical for FoundIt's needs. |

---

## 11. Entity Form Design Standards
[Back to Table of Contents](#table-of-contents)

These standards govern all entity forms (view, edit, create) across the FoundIt application. They were established during the item modal implementation and apply to every entity form going forward.

### 11.1 Form Container
[Back to Table of Contents](#table-of-contents)

- **Full-page modal overlay** — dark semi-transparent overlay (`rgba(13,31,60,0.6)`) covering the entire viewport
- Centered white card, max-width **580px**, border-radius **16px**
- Card height: `max-height: calc(100vh - 120px)` with internal scrolling (the card scrolls, the background does not)
- Close via: **X button** (top-left), **Escape key**, or **click overlay** outside the card
- On mobile (<640px): full-width, no border-radius
- No slide-out panels — modals are the standard pattern for entity forms

### 11.2 Form Layout (Section Order)
[Back to Table of Contents](#table-of-contents)

Every entity form follows this top-to-bottom section order:

1. **Header** — navy bar with close button, entity name, and status badge
2. **Hero photo** — 220px height, displays first photo or a placeholder with the entity's initial letter
3. **Action buttons** — immediately below the photo (visible without scrolling): Mark Lost/Found, Pin, Reassign, Transfer, Delete
4. **Details section** — inline editable fields (Name, Description, Owner + Tagged on same line, Category)
5. **Photos section** — compact 56px thumbnails inline with a small "+" add button (same size as thumbnails). No large drop zone.
6. **Privacy section** — two-column layout with checkboxes side by side. The click target is the checkbox only, not the whole row.
7. **QR Tag section** — QR preview, URL with copy/download icons, Order Print button
8. **Activity feed** — at the bottom, scrollable

### 11.3 Auto-Save Behaviour
[Back to Table of Contents](#table-of-contents)

- **Field edits** (name, description): debounced **1.5 seconds** after the user stops typing, then auto-saved silently
- **Privacy toggles**: save **immediately** on toggle
- **No per-section save buttons** — everything auto-saves

### 11.4 Notification Pattern
[Back to Table of Contents](#table-of-contents)

- Single inline toast notification at **top-center** of the screen
- **Lime green background** (`#7fff4f`) with **navy text** (`#0d1f3c`) — on brand
- **3-second** auto-dismiss
- Error toasts use **red** background; warnings use **gold**
- Toasts fire for actions only: copy, download, mark lost/found, delete, activate, privacy toggle
- Field auto-saves show the same toast with a "Saved" message
- Toast is rendered as a **custom HTML element** (not MudBlazor Snackbar) to avoid z-index conflicts with the modal overlay

### 11.5 Delete Confirmation
[Back to Table of Contents](#table-of-contents)

- **Inline confirmation** inside the form (not a dialog or popup)
- Red-bordered box with warning text and Yes/No buttons
- For activated items: warns about QR deactivation and credit not being refunded
- For drafts: simple "this cannot be undone"

### 11.6 Activation Confirmation
[Back to Table of Contents](#table-of-contents)

- Native browser `confirm()` dialog (JS interop) — bypasses MudBlazor dialog z-index issues
- Warns that the credit is non-refundable
- No locking warnings (items are always editable after activation)

### 11.7 Section Spacing
[Back to Table of Contents](#table-of-contents)

- All sections use uniform padding: **10px vertical**, **24px horizontal**
- Section labels: **12px uppercase grey**, 6px margin-bottom
- Field rows: **6px** margin-bottom
- Consistent `border-bottom` (`#e8e5e0`) between sections

### 11.8 Icon Style
[Back to Table of Contents](#table-of-contents)

- All icons are **monochrome SVG line icons** (stroke-based, no fill)
- Single colour: navy or grey depending on context
- No emoji, no skeuomorphic icons, no coloured glyphs

### 11.9 Applicability
[Back to Table of Contents](#table-of-contents)

This pattern applies to all current and future entity forms:

- Item view/edit modal
- Item creation modal (same component, null `ItemId`)
- Family member edit (future)
- Order detail (future)

---

## Appendix A: Entity Relationship Diagram
[Back to Table of Contents](#table-of-contents)

The ERD (Entity Relationship Diagram) below shows the same domain model as the class diagram in [Section 3.1](#31-domain-model-class-diagram), but from a database perspective — with database column types, primary keys (PK), and foreign keys (FK). This view is generated by EF Core migrations from the C# classes above.

> **Interactive Domain Model**: For the full interactive domain diagram with clickable relationships and user story walkthroughs, open [DomainModel/catalogue-commerce.html](../DomainModel/catalogue-commerce.html) in a browser. This is the preferred view for exploring entity relationships.

```mermaid
erDiagram
    accounts ||--o{ auth_providers : "has"
    accounts ||--o{ family_members : "has"
    accounts ||--o{ items : "owns"
    categories ||--o{ categories : "parent of"
    accounts ||--o{ orders : "places"
    accounts ||--o{ notifications : "receives"
    accounts ||--o{ tags : "holds"

    family_members ||--o{ items : "assigned to"

    items ||--o{ item_photos : "has"
    items ||--|| tags : "activated by"
    items ||--o{ order_items : "purchased via"

    categories ||--o{ items : "contains"
    categories ||--o{ categories : "parent of"
    categories ||--o{ product_categories : "linked via"

    print_products ||--o{ product_categories : "available for"
    print_products ||--o{ product_templates : "priced via"
    print_templates ||--o{ product_templates : "used by"

    tags ||--o{ scan_events : "scanned"
    tags ||--o{ order_items : "referenced by"
    tags ||--o{ print_orders : "printed as"
    orders ||--o| invoices : "invoiced as"

    orders ||--o{ order_items : "contains"

    order_items ||--o| print_orders : "fulfilled by"

    accounts {
        uuid id PK
        varchar email
        varchar password_hash
        varchar display_name
        enum status
        jsonb notification_prefs
        timestamp terms_accepted_at
        timestamp privacy_accepted_at
        timestamp created_at
        timestamp deleted_at
    }

    auth_providers {
        uuid id PK
        uuid account_id FK
        varchar provider
        varchar provider_account_id
        timestamp created_at
    }

    family_members {
        uuid id PK
        uuid account_id FK
        varchar name
        varchar display_name
        timestamp created_at
        timestamp updated_at
    }

    items {
        uuid id PK
        uuid account_id FK
        uuid family_member_id FK
        uuid category_id FK
        varchar name
        text description
        enum status
        boolean is_pinned
        boolean show_name_on_tag
        boolean show_name_on_finder
        decimal reward_amount
        varchar reward_currency
        timestamp lost_at
        timestamp found_at
        timestamp created_at
        timestamp updated_at
    }

    item_photos {
        uuid id PK
        uuid item_id FK
        varchar url
        varchar thumbnail_url
        integer sort_order
        timestamp created_at
    }

    categories {
        uuid id PK
        uuid parent_id FK
        varchar name
        varchar icon_url
        integer depth
        timestamp created_at
    }

    tags {
        uuid id PK
        varchar opaque_id
        uuid item_id FK
        uuid account_id FK
        enum status
        varchar qr_code_url
        timestamp activated_at
        timestamp transferred_at
        timestamp created_at
    }

    scan_events {
        uuid id PK
        uuid tag_id FK
        enum type
        inet ip_address
        decimal geo_latitude
        decimal geo_longitude
        varchar geo_city
        varchar geo_country
        text location_text
        varchar finder_name
        varchar finder_contact
        varchar finder_photo_url
        text message
        timestamp created_at
    }

    orders {
        uuid id PK
        uuid account_id FK
        enum status
        decimal total_amount
        varchar currency
        varchar payment_reference
        timestamp created_at
        timestamp updated_at
    }

    order_items {
        uuid id PK
        uuid order_id FK
        enum type
        uuid item_id FK
        uuid tag_id FK
        uuid tag_variant_id FK
        uuid print_template_id FK
        uuid product_template_id FK
        uuid credit_bundle_id FK
        varchar print_format
        integer quantity
        decimal unit_price
        timestamp created_at
    }

    print_orders {
        uuid id PK
        uuid order_item_id FK
        uuid tag_id FK
        varchar format
        enum status
        varchar tracking_number
        timestamp dispatched_at
        timestamp delivered_at
        timestamp created_at
    }

    notifications {
        uuid id PK
        uuid account_id FK
        varchar type
        varchar title
        text body
        jsonb data
        boolean is_read
        timestamp created_at
    }

    print_products {
        uuid id PK
        varchar name
        text description
        boolean is_active
        integer sort_order
        timestamp created_at
        timestamp updated_at
    }

    product_categories {
        uuid print_product_id FK
        uuid category_id FK
    }

    print_templates {
        uuid id PK
        varchar name
        integer width_mm
        integer height_mm
        varchar shape
        text layout_rules
        timestamp created_at
        timestamp updated_at
    }

    product_templates {
        uuid id PK
        uuid print_product_id FK
        uuid print_template_id FK
        decimal price
        varchar currency
        boolean is_active
        integer sort_order
        timestamp created_at
        timestamp updated_at
    }

    credit_bundles {
        uuid id PK
        varchar name
        text description
        integer credit_count
        decimal price
        varchar currency
        boolean is_active
        integer sort_order
        timestamp created_at
        timestamp updated_at
    }

    invoices {
        uuid id PK
        uuid order_id FK
        varchar invoice_number
        varchar pdf_url
        timestamp generated_at
    }
```

**Relationship Summary:**

| From | To | Cardinality | Foreign Key |
|------|-----|-------------|-------------|
| accounts | auth_providers | one to many | auth_providers.account_id |
| accounts | family_members | one to many | family_members.account_id |
| accounts | items | one to many | items.account_id |
| accounts | orders | one to many | orders.account_id |
| accounts | tags | one to many | tags.account_id |
| accounts | notifications | one to many | notifications.account_id |
| family_members | items | one to many | items.family_member_id |
| items | item_photos | one to many | item_photos.item_id |
| items | tags | one to one | tags.item_id (UNIQUE) |
| items | categories | many to one | items.category_id |
| items | order_items | one to many | order_items.item_id |
| categories | categories | self-referencing (parent) | categories.parent_id |
| categories | product_categories | one to many | product_categories.category_id |
| tags | scan_events | one to many | scan_events.tag_id |
| tags | order_items | one to many | order_items.tag_id |
| tags | print_orders | one to many | print_orders.tag_id |
| orders | order_items | one to many | order_items.order_id |
| orders | invoices | one to one | invoices.order_id (UNIQUE) |
| order_items | print_orders | one to one (optional) | print_orders.order_item_id |
| print_products | product_categories | one to many | product_categories.print_product_id |
| print_products | product_templates | one to many | product_templates.print_product_id |
| print_templates | product_templates | one to many | product_templates.print_template_id |
