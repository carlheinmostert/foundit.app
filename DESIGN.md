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
  - [2.3 Finder Page](#23-finder-page)
  - [2.4 Database](#24-database)
  - [2.5 File Storage](#25-file-storage)
  - [2.6 Authentication](#26-authentication)
  - [2.7 Payments](#27-payments)
  - [2.8 QR Code Generation](#28-qr-code-generation)
- [3. Data Model](#3-data-model)
  - [3.1 Entity Relationship Overview](#31-entity-relationship-overview)
  - [3.2 Table Definitions](#32-table-definitions)
    - [accounts](#accounts)
    - [auth_providers](#auth_providers)
    - [family_members](#family_members)
    - [items](#items)
    - [item_photos](#item_photos)
    - [user_tags (labels for organisation)](#user_tags-labels-for-organisation)
    - [item_user_tags (join table)](#item_user_tags-join-table)
    - [tags (QR tags — the core product)](#tags-qr-tags--the-core-product)
    - [scan_events](#scan_events)
    - [orders](#orders)
    - [order_items](#order_items)
    - [print_orders](#print_orders)
    - [price_catalogue](#price_catalogue)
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
- [8. File Storage & Image Processing](#8-file-storage--image-processing)
- [9. Internationalisation](#9-internationalisation)
- [10. Design Decisions & Trade-offs](#10-design-decisions--trade-offs)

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
| MudBlazor | MudBlazor | A Material Design component library for Blazor, providing pre-built UI components |
| Nanoid.Net | Nanoid.Net | A .NET port of the NanoID library for generating short, unique, URL-safe identifiers |
| NuGet | NuGet | The package manager for .NET, used to install and manage third-party libraries |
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
| **UI Library** | MudBlazor or Radzen component library | Rich, pre-built Blazor components for rapid, responsive design. Material Design (MudBlazor) or Bootstrap-based (Radzen) styling out of the box. |
| **Real-time** | SignalR | Built-in real-time communication for live notifications, scan alerts, and dashboard updates. Replaces the need for separate polling or state management libraries. |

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

| Option | Recommendation | Rationale |
|--------|---------------|-----------|
| **Primary (SA)** | PayFast or Yoco | South African payment gateways. Support credit card, instant Electronic Funds Transfer (EFT). PayFast is the market leader in SA e-commerce. |
| **International** | Stripe | When expanding beyond SA. Supports Apple Pay, Google Pay natively. |
| **Architecture** | Payment provider abstraction layer (via NuGet packages) | C# interface-based design with built-in dependency injection (DI) makes the abstraction layer clean. Providers can be swapped without touching business logic. |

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

### 3.1 Entity Relationship Overview
[Back to Table of Contents](#table-of-contents)

```
┌──────────────┐       ┌──────────────┐       ┌──────────────┐
│   Account    │1─────*│ FamilyMember │1─────*│     Item     │
│              │       │              │       │              │
│ id           │       │ id           │       │ id           │
│ email        │       │ account_id   │       │ member_id    │
│ password_hash│       │ name         │       │ name         │
│ status       │       │ display_name │       │ description  │
│ created_at   │       │ created_at   │       │ status       │
│ deleted_at   │       │              │       │ created_at   │
└──────┬───────┘       └──────────────┘       │ locked_at    │
       │                                       └──────┬───────┘
       │                                              │
       │1                                          1  │
       │                                              │
       ▼*                                          *  ▼
┌──────────────┐                              ┌──────────────┐
│ AuthProvider │                              │   ItemPhoto  │
│              │                              │              │
│ id           │                              │ id           │
│ account_id   │                              │ item_id      │
│ provider     │                              │ url          │
│ provider_id  │                              │ thumbnail_url│
│ created_at   │                              │ sort_order   │
└──────────────┘                              └──────────────┘

┌──────────────┐       ┌──────────────┐       ┌──────────────┐
│     Item     │1─────1│     Tag      │1─────*│  ScanEvent   │
│              │       │              │       │              │
│              │       │ id           │       │ id           │
│              │       │ item_id      │       │ tag_id       │
│              │       │ opaque_id    │       │ type (scan/  │
│              │       │ account_id   │       │   report)    │
│              │       │ status       │       │ ip_address   │
│              │       │ created_at   │       │ geo_lat      │
│              │       │ transferred_ │       │ geo_lon      │
│              │       │   at         │       │ geo_city     │
│              │       └──────────────┘       │ location_text│
│              │                              │ finder_name  │
│              │                              │ finder_contact│
│              │                              │ finder_photo │
│              │                              │ message      │
│              │                              │ created_at   │
│              │                              └──────────────┘
│              │
│              │*─────*  ItemTag (join)  *─────*┌──────────────┐
│              │                               │  UserTag     │
└──────────────┘                               │  (label)     │
                                               │              │
                                               │ id           │
                                               │ account_id   │
                                               │ name         │
                                               └──────────────┘

┌──────────────┐       ┌──────────────┐
│    Order     │1─────*│  OrderItem   │
│              │       │              │
│ id           │       │ id           │
│ account_id   │       │ order_id     │
│ status       │       │ type (tag/   │
│ total_amount │       │   print)     │
│ currency     │       │ tag_id       │
│ payment_ref  │       │ print_format │
│ created_at   │       │ quantity     │
│ paid_at      │       │ unit_price   │
└──────────────┘       │ is_reprint   │
                       └──────────────┘

┌──────────────┐       ┌──────────────┐
│ PrintOrder   │       │ PriceCatalog │
│              │       │              │
│ id           │       │ id           │
│ order_item_id│       │ type (tag/   │
│ tag_id       │       │   print/     │
│ format       │       │   bundle)    │
│ status       │       │ name         │
│ tracking_num │       │ price        │
│ dispatched_at│       │ currency     │
│ created_at   │       │ bundle_size  │
│              │       │ print_format │
└──────────────┘       │ is_reprint   │
                       │ active       │
                       │ created_at   │
┌──────────────┐       └──────────────┘
│ Notification │
│              │
│ id           │
│ account_id   │
│ type         │
│ title        │
│ body         │
│ data (JSON)  │
│ read         │
│ created_at   │
└──────────────┘

┌──────────────┐
│  LostItem    │
│  (extension) │
│              │
│ item_id (FK) │
│ reward_amount│
│ reward_curr  │
│ lost_at      │
│ found_at     │
└──────────────┘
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
| name | VARCHAR(255) | NOT NULL | e.g., "Blue Nike backpack" |
| description | TEXT | NULLABLE | Freeform description |
| status | ENUM | NOT NULL, DEFAULT 'draft' | draft, active, lost, found |
| is_pinned | BOOLEAN | DEFAULT false | Pinned to dashboard |
| reward_amount | DECIMAL(10,2) | NULLABLE | Set when status = lost |
| reward_currency | VARCHAR(3) | NULLABLE | e.g., "ZAR" |
| lost_at | TIMESTAMP | NULLABLE | When marked lost |
| found_at | TIMESTAMP | NULLABLE | When marked found |
| locked_at | TIMESTAMP | NULLABLE | Set when tag purchased — details become immutable |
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

#### user_tags (labels for organisation)
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| account_id | UUID | FK → accounts, NOT NULL | |
| name | VARCHAR(50) | NOT NULL | e.g., "school", "sports" |
| | | UNIQUE(account_id, name) | No duplicate tag names per account |
| created_at | TIMESTAMP | NOT NULL | |

#### item_user_tags (join table)
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| item_id | UUID | FK → items | |
| user_tag_id | UUID | FK → user_tags | |
| | | PK(item_id, user_tag_id) | |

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
| status | ENUM | NOT NULL, DEFAULT 'pending' | pending, paid, failed, refunded |
| total_amount | DECIMAL(10,2) | NOT NULL | |
| currency | VARCHAR(3) | NOT NULL | e.g., "ZAR" |
| payment_provider | VARCHAR(50) | NULLABLE | payfast, stripe, etc. |
| payment_reference | VARCHAR(255) | NULLABLE | Provider's transaction ID |
| created_at | TIMESTAMP | NOT NULL | |
| paid_at | TIMESTAMP | NULLABLE | |

#### order_items
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| order_id | UUID | FK → orders, NOT NULL | |
| type | ENUM | NOT NULL | tag, print |
| item_id | UUID | FK → items, NULLABLE | For tag purchases |
| tag_id | UUID | FK → tags, NULLABLE | For print orders |
| print_format | VARCHAR(50) | NULLABLE | sticker, iron_on, sewn_in, etc. |
| quantity | INTEGER | NOT NULL, DEFAULT 1 | |
| unit_price | DECIMAL(10,2) | NOT NULL | Price at time of purchase |
| is_reprint | BOOLEAN | DEFAULT false | Reprint = reduced price |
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

#### price_catalogue
[Back to Table of Contents](#table-of-contents)

| Column | Type | Constraints | Notes |
|--------|------|-------------|-------|
| id | UUID | PK | |
| type | ENUM | NOT NULL | tag, print, bundle, reprint |
| name | VARCHAR(100) | NOT NULL | e.g., "Single Tag", "10-Pack", "Sticker Print" |
| description | TEXT | NULLABLE | |
| price | DECIMAL(10,2) | NOT NULL | |
| currency | VARCHAR(3) | NOT NULL | |
| bundle_size | INTEGER | NULLABLE | For bundles: how many tags included |
| print_format | VARCHAR(50) | NULLABLE | For print items: which format |
| is_active | BOOLEAN | NOT NULL, DEFAULT true | Can be disabled without deletion |
| sort_order | INTEGER | NOT NULL, DEFAULT 0 | Display ordering |
| created_at | TIMESTAMP | NOT NULL | |
| updated_at | TIMESTAMP | NOT NULL | |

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
OrderStatus:      pending | paid | failed | refunded
PrintOrderStatus: queued | printing | shipped | delivered
PriceCatalogType: tag | print | bundle | reprint
AuthProvider:     email | google | facebook | apple | twitter
PrintFormat:      sticker | iron_on | sewn_in  (extensible)
NotificationType: scan | report | order_update | system
```

### 3.4 Key Constraints & Rules
[Back to Table of Contents](#table-of-contents)

| Rule | Enforcement | Req ID |
|------|-------------|--------|
| Item details immutable after `locked_at` is set | Application layer + DB trigger | ITEM-08 |
| One tag per item, permanently bound | UNIQUE constraint on tags.item_id | TAG-02 |
| Tag opaque_id is non-guessable | NanoID generation (21 chars) | TAG-07, ABUSE-02 |
| Max 5 photos per item | Application layer check on insert | ITEM-02 |
| Reward only settable when item status = lost | Application layer validation | LOST-02 |
| Finder contact required when reward is active | Finder page form validation (server-side) | FIND-11, FIND-14 |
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
- **Errors**: Consistent error envelope: `{ "error": { "code": "...", "message": "..." } }` via custom middleware or `ProblemDetails`
- **Pagination**: Cursor-based for lists: `?cursor=xxx&limit=20`
- **Versioning**: URL path versioning (`/v1/`) using ASP.NET Core route groups or Asp.Versioning NuGet package
- **i18n**: `Accept-Language` header for localised error messages (via ASP.NET Core request localisation middleware)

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
GET    /v1/items                       List items (filterable by status, family_member, user_tag)
POST   /v1/items                       Create item (draft status)
POST   /v1/items/bulk                  Bulk create items (rapid-add flow)
GET    /v1/items/:id                   Get item detail with photos, tags, activity
PATCH  /v1/items/:id                   Update item (blocked if locked_at is set)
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

**User Tags (labels for organisation):**
```
GET    /v1/user-tags                   List all user tags
POST   /v1/user-tags                   Create a user tag
DELETE /v1/user-tags/:id               Delete a user tag
POST   /v1/items/:id/user-tags         Assign user tags to item
DELETE /v1/items/:id/user-tags/:tagId  Remove user tag from item
```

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

```
GET    /v1/cart                        Get current cart contents
POST   /v1/cart/items                  Add item to cart (tag purchase or print order)
PATCH  /v1/cart/items/:id              Update cart item (quantity, format)
DELETE /v1/cart/items/:id              Remove from cart
DELETE /v1/cart                        Clear cart

POST   /v1/checkout                    Create order from cart, initiate payment
GET    /v1/checkout/:orderId/status    Check payment status
POST   /v1/webhooks/payment            Payment provider webhook callback

GET    /v1/price-catalogue             Get active pricing (public)
```

### 4.7 Print Order Endpoints
[Back to Table of Contents](#table-of-contents)

```
GET    /v1/print-orders                List my print orders
GET    /v1/print-orders/:id            Get print order status

GET    /v1/print-formats               List available print formats (sticker, iron-on, etc.)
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
    "contact_required": true
  },
  "account_deleted": false
}
```

Note: **No owner personal details** are included. Only display_name (configured by the account holder), item info, and reward info.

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
| **Lost (with reward)** | Item status = lost, reward set | Same as above + reward banner + contact field required |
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

**Implementation approach**: Start with a simple synchronous notification on scan/report. Real-time delivery to connected clients via SignalR hub. As channels are added, move to an async background queue using `IHostedService` (built-in) or Hangfire (NuGet) to decouple notification dispatch from the request cycle. Email dispatch via MailKit or FluentEmail (NuGet packages).

---

## 8. File Storage & Image Processing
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
│  3. Upload to S3    │
│  4. Store URLs in   │
│     item_photos     │
└─────────────────────┘
         │
         ▼
┌─────────────────────┐
│  CDN (CloudFront /  │
│  Cloudflare)        │
│                     │
│  Serves images with │
│  cache headers      │
│  (long TTL)         │
└─────────────────────┘
```

**Constraints:**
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
