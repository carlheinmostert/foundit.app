# Foundly — Contribution Summary

**Prepared:** 12 April 2026
**Period:** 29 March 2026 — 11 April 2026 (14 days)
**Repository:** github.com/carlheinmostert/foundit.app (private)

---

## Authorship

| Contributor | Commits | Nature of contributions |
|---|---|---|
| Carl Mostert | 237 | All source code, architecture, infrastructure, design system, tests, documentation |
| Anya | 3 | Brand illustration HTML previews, a sync script, an invoice PDF upload |

Anya's three commits contain **zero lines of application source code**. Her file contributions are:
- `foundly-illustrations.html` / `foundly-goggle-tag.html` (brand concept previews)
- `manual-sync.command` / `setup-hourly-sync.sh` (git sync helpers)
- `Invoice #0004 (1).pdf` (an uploaded document)

---

## What Carl Built

### Platform Architecture (5 projects)

| Project | Purpose |
|---|---|
| **FoundIt.Api** | RESTful API — authentication, item management, tags, orders, payments, notifications |
| **FoundIt.Web** | Owner dashboard — Blazor Server app with full item lifecycle management |
| **FoundIt.Finder** | Public-facing finder pages — what strangers see when they scan a QR tag |
| **FoundIt.Shared** | Shared domain models, DTOs, helpers, entity definitions |
| **FoundIt.Api.Tests** | Automated integration test suite with Testcontainers + PostgreSQL |

### Scale

| Metric | Count |
|---|---|
| Total lines of code (excl. migrations) | 36,500+ |
| API endpoints | 121 |
| Entity models | 25 |
| Data transfer objects | 50 |
| Backend services | 34 |
| Database migrations | 26 |
| Razor pages & components | 62 |
| CSS (custom) | 4,489 lines |
| JavaScript (custom) | 534 lines |
| Automated tests (all passing) | 52 |

### Feature Areas — All Designed and Implemented by Carl

**Core product**
- Multi-tenant account system with Google OAuth
- Item management (create, edit, categorise, assign to family members, privacy controls)
- Two-tier category taxonomy with system-seeded L1/L2 categories
- Family member management with avatar system
- QR tag generation with branded design (lime-on-navy, custom logo zone)
- Tag activation, transfer, and deactivation flows

**Commerce stack**
- Shopping cart with single-order architecture
- PayFast payment gateway integration (sandbox + production)
- ITN webhook verification and payment confirmation
- Invoice generation (PDF with QuestPDF)
- Print credit economy (buy credits, spend per sticker)
- Credit bundle catalogue with admin management

**Self-print system**
- 4-step printing wizard (Surface, Design, Layout, Print)
- Sheet layout engine with orientation/shape variants
- Tag variant renderer (SVG-based, configurable per design)
- Print session management with credit reserve-and-confirm flow
- Browser-native printing via window.print integration

**Order prints (custom fulfilment)**
- 5-step order flow (Preview, Products, Delivery, Cart, Payment)
- Product/template catalogue with admin CRUD
- Print order tracking with fulfilment status management
- Admin fulfilment dashboard

**Public finder experience**
- Privacy-respecting item display (configurable name/contact visibility)
- Found-item reporting with photo upload
- Scan event logging and analytics

**Notifications**
- In-app notification system
- WhatsApp integration via Meta Cloud API (scan alerts, found reports)
- Push notification infrastructure

**Infrastructure & DevOps**
- PostgreSQL database with EF Core (code-first, 26 migrations)
- Docker development environment
- Testcontainers-based integration tests
- CI pipeline configuration

**Design system**
- Custom brand design system (navy/lime/cream palette)
- Monoline Lucide-style category icon library (12 categories)
- Foundly Dot Matrix custom display font (WOFF2)
- Chalk-highlighter UI effects, branded QR codes
- Responsive mobile-first layout

---

## Anya's Contributions

- **Original concept:** QR-based lost-and-found service for parents
- **Initial requirements document** (co-authored, not committed by her)
- **Brand concept exploration:** two HTML illustration preview files
- **Terms & conditions draft** (referenced in specs, authorship unclear)

---

## Intellectual Property Position

- **All source code** was authored by Carl Mostert
- **No IP assignment agreement** has been signed
- **No partnership agreement** has been executed (document was sent, not countersigned)
- **No company** has been incorporated
- The **repository** is hosted under Carl's personal GitHub account
- All **infrastructure credentials** (database, payment gateway, API keys, domain) are held by Carl
- Under South African Copyright Act (Section 21(1)), copyright in a work vests in the author

---

*This summary was generated from the git repository's verifiable commit history and source code analysis. All metrics are reproducible via standard git tooling.*
