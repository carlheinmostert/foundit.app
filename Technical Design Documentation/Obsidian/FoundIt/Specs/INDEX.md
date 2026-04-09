# FoundIt Specification Index

> Cross-referenced from codebase, design documentation, and GitHub issues.
> Status: **Built** = implemented and working · **Partial** = partially built · **Planned** = not yet started

---

## Core Features

| Feature | Status | Feature Spec | Design Spec | Planned Spec |
|---------|--------|-------------|-------------|--------------|
| [[Authentication]] | Partial | [[Features/Authentication]] | [[Design/Authentication]] | — |
| [[Family Members]] | Built | [[Features/Family Members]] | [[Design/Family Members]] | — |
| [[Items]] | Built | [[Features/Items]] | [[Design/Items]] | — |
| [[Categories]] | Built | [[Features/Categories]] | [[Design/Categories]] | — |
| [[Photos]] | Built | [[Features/Photos]] | [[Design/Photos]] | — |
| [[Tags and QR Codes]] | Partial | [[Features/Tags and QR Codes]] | [[Design/Tags and QR Codes]] | — |
| [[Finder Page]] | Built | [[Features/Finder Page]] | [[Design/Finder Page]] | — |
| [[Scan Events and Activity]] | Built | [[Features/Scan Events and Activity]] | [[Design/Scan Events and Activity]] | — |
| [[Notifications]] | Partial | [[Features/Notifications]] | [[Design/Notifications]] | — |
| [[Dashboard]] | Built | [[Features/Dashboard]] | [[Design/Dashboard]] | — |
| [[Print Templates]] | Built | [[Features/Print Templates]] | [[Design/Print Templates]] | — |
| [[Tag Variants]] | Built | — | — | — |
| [[Contextual Guidance]] | Planned | [[Features/Contextual Guidance]] | [[Design/Contextual Guidance]] | — |

## Cross-Cutting Patterns

| Pattern | Status | Design Spec |
|---------|--------|-------------|
| [[Entity Standard Form Pattern]] | Built | [[Design/Entity Standard Form Pattern]] |

### Status Notes on Partial Features

- **Authentication**: email/password works. Social login (Google, Facebook, Apple, Twitter/X), refresh tokens, and account linking return 501 Not Implemented.
- **Tags and QR Codes**: creation, QR generation, download, and print PDFs work. Transfer is half-implemented (initiate only, no accept). Credit purchase not built — only 5 free credits.
- **Notifications**: API endpoints, SignalR hub, background service, and notification bell icon exist. However, the queue is never called (dead code), the bell click is a no-op, no Blazor SignalR client connects to the hub, and the unread count is hardcoded to 0. Email, SMS, WhatsApp, and push channels are not built. Notification preferences UI is missing.

---

## Phase 5 — Commerce (Planned)

| Feature | Status | Planned Spec | GitHub Issue |
|---------|--------|-------------|--------------|
| [[Admin Price Catalogue]] | Built | [[Planned/Admin Price Catalogue]] | #29 |
| [[Credit System and Cart]] | Built | [[Planned/Credit System and Cart]] | #30 |
| [[PayFast Payment Integration]] | Built | [[Planned/PayFast Payment Integration]] | #31 |
| [[Print Orders and Fulfillment]] | Partial | [[Planned/Print Orders and Fulfillment]] | #32 |

> Database entities for commerce already exist. Admin catalogue UI and API endpoints are built (PR #50). Single-order cart refactor and PayFast integration are built (PR #52). Admin fulfillment dashboard not yet built.

---

## Phase 6 — Launch Readiness (Planned)

| Feature | Status | Planned Spec | GitHub Issue |
|---------|--------|-------------|--------------|
| [[Landing Page]] | Planned | [[Planned/Landing Page]] | #33 |
| [[Onboarding Flow]] | Superseded | [[Planned/Onboarding Flow]] | #34 |
| [[i18n Framework]] | Planned | [[Planned/i18n Framework]] | #35 |
| [[Security Hardening]] | Planned | [[Planned/Security Hardening]] | #36 |
| [[Deployment Pipeline]] | Planned | [[Planned/Deployment Pipeline]] | #37 |

---

## Phase 2+ — Enhancements (Planned)

| Feature | Status | Planned Spec | GitHub Issue |
|---------|--------|-------------|--------------|
| [[Email Notifications]] | Planned | [[Planned/Email Notifications]] | #38 |
| [[Bulk Operations]] | Planned | [[Planned/Bulk Operations]] | #39 |
| [[OpenAPI Documentation]] | Planned | [[Planned/OpenAPI Documentation]] | #40 |
| [[MCP Analytics Interface]] | Planned | [[Planned/MCP Analytics Interface]] | #41 |

---

## Future (Parked)

| Feature | Status | Planned Spec | GitHub Issue |
|---------|--------|-------------|--------------|
| [[Native Mobile App]] | Planned | [[Planned/Native Mobile App]] | #42 |
| [[SMS and WhatsApp Notifications]] | Planned | [[Planned/SMS and WhatsApp Notifications]] | #43 |
| [[Finder-Owner Messaging]] | Planned | [[Planned/Finder-Owner Messaging]] | #44 |
| [[My School Program]] | Discussion | [[Planned/My School Program]] | #3 |
| [[Self-Print Brand Compliance]] | Discussion | [[Planned/Self-Print Brand Compliance]] | #7 |

---

## One-Line Summaries

### Built Features
- **Authentication** — Email/password registration and login with JWT tokens and 5 free credits per account
- **Family Members** — Sub-profiles for organising items by family member with privacy-controlled display names
- **Items** — Core domain: register belongings, track through Draft → Active → Lost → Found lifecycle
- **Categories** — Two-level hierarchy (10 system L1 categories with L2 subcategories) plus custom user categories
- **Photos** — Upload up to 5 photos per item with server-side thumbnail generation
- **Tags and QR Codes** — Branded QR codes (lime on black) with 21-char NanoID, 1:1 with items, PDF print generation
- **Finder Page** — Lightweight public page for strangers who scan a QR: shows item, collects location report
- **Scan Events and Activity** — Append-only log of every scan and report with read/unread tracking
- **Notifications** — Real-time web push via SignalR plus persistent database storage
- **Dashboard** — Blazor Server + MudBlazor owner app with item grid, filters, detail modal, family management
- **Print Templates** — Configurable label layouts with QuestPDF generation for download or fulfillment

### Planned Features
- **Admin Price Catalogue** — CRUD for print products, templates, credit bundles, pricing matrix, categories, and product-category mappings (built 2026-04-08)
- **Credit System and Cart** — Purchase credits in bundles, mixed cart with credits and print orders
- **PayFast Payment Integration** — South African payment gateway with checkout redirect and webhook verification
- **Print Orders and Fulfillment** — Order lifecycle from payment through printing, shipping, and delivery
- **Landing Page** — Marketing page with value proposition, how-it-works, pricing, and registration CTA
- **Contextual Guidance** — Trial tag model (90-day free tag, print at home) with non-intrusive contextual hints, celebrations, and expiry nudges — supersedes the original Onboarding Flow
- ~~**Onboarding Flow**~~ — Superseded by Contextual Guidance
- **i18n Framework** — IStringLocalizer setup with English .resx files and Accept-Language support
- **Security Hardening** — Endpoint auth audit, input validation, CORS, CSP headers, rate limiting review
- **Deployment Pipeline** — GitHub Actions CI/CD, Hetzner VPS, Nginx, Let's Encrypt, database backups
- **Email Notifications** — Email channel for scan/report alerts with branded templates
- **Bulk Operations** — Batch status changes, print orders, and category assignment
- **OpenAPI Documentation** — Swagger UI with schema examples and JWT auth helper
- **MCP Analytics Interface** — Read-only AI tool access for item activity, scan summaries, account data
- **Native Mobile App** — API-consumer mobile app with push notifications and offline QR scanning
- **SMS and WhatsApp Notifications** — SMS and WhatsApp Business API notification channels
- **Finder-Owner Messaging** — Privacy-preserving message thread between finders and owners
- **My School Program** — School partnerships with revenue sharing for viral distribution
- **Self-Print Brand Compliance** — Guidelines and enforcement for users who self-print QR tags

---

## Key Gaps Found During Specification

These are the most significant discrepancies between the design documentation, codebase, and GitHub issues:

1. **Social login not implemented** — REQUIREMENTS.md specifies Google, Facebook, Apple, Twitter/X. API returns 501.
2. **Refresh tokens not implemented** — DESIGN.md specifies 15min access + 7day refresh. Using 120min access as workaround.
3. **IP geolocation not implemented** — DESIGN.md specifies IP-to-city/country lookup for scan events. Only raw IP stored.
4. **Category icons in code, not database** — DESIGN.md specifies icon_url column. Code uses inline SVG helper.
5. **Single-select categories** — Data model is many-to-many but API treats as single-select.
6. **Tag transfer half-built** — Initiate exists but accept endpoint is missing.
7. **No credit purchase** — ~~Only 5 free credits exist. Catalogue admin built, payment integration in progress.~~ **Resolved (PR #52):** Single-order cart and PayFast integration are built. Credits can now be purchased.
8. **Finder page uses direct DB** — DESIGN.md implies API-mediated access but finder connects directly.
9. **Auto-save implemented** — Entity Standard Form Pattern with `@bind-Value:after="Save"` and `_initialized` guard. All admin editors follow this pattern.
10. **Session persistence fragile** — GitHub issue #5. Blazor prerender causes redirect before circuit establishes.
