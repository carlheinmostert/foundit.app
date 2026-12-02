# FoundIt — Cloud Architecture Migration Impact Assessment

> **Status**: Investigation — no decision taken
> **Purpose**: Assess the feasibility, cost, risk, and effort of porting FoundIt from the current self-hosted C#/.NET stack to a Vercel + Supabase platform-as-a-service architecture. Pairs with [TECH_COMPARISON.md](./TECH_COMPARISON.md), which already made the C# vs. Node/TS call at the language level; this document answers the separate question of whether to move the runtime target from containers-on-Dokploy to managed PaaS.

---

## Version History
[Back to Table of Contents](#table-of-contents)

| Version | Date       | Description |
|---------|------------|-------------|
| 0.1     | 2026-04-17 | Initial impact assessment — Vercel + Supabase vs current .NET-on-Dokploy stack |

---

## Table of Contents

- [Version History](#version-history)
- [1. Executive Summary](#1-executive-summary)
- [2. Current Architecture Snapshot](#2-current-architecture-snapshot)
- [3. Target Architecture Sketch](#3-target-architecture-sketch)
- [4. Component-by-Component Migration Map](#4-component-by-component-migration-map)
  - [4.1 Finder Page](#41-finder-page)
  - [4.2 Owner Dashboard](#42-owner-dashboard)
  - [4.3 REST API](#43-rest-api)
  - [4.4 Postgres and EF Core](#44-postgres-and-ef-core)
  - [4.5 Authentication](#45-authentication)
  - [4.6 Background Jobs (Hangfire)](#46-background-jobs-hangfire)
  - [4.7 Real-time Notifications (SignalR)](#47-real-time-notifications-signalr)
  - [4.8 QR and Print Pipeline](#48-qr-and-print-pipeline)
  - [4.9 File Storage](#49-file-storage)
  - [4.10 Payments (PayFast)](#410-payments-payfast)
  - [4.11 WhatsApp, Claude, Google Places](#411-whatsapp-claude-google-places)
  - [4.12 MCP Endpoint](#412-mcp-endpoint)
  - [4.13 Tests and CI/CD](#413-tests-and-cicd)
- [5. Gap Zones — Where Vercel+Supabase Alone Is Not Enough](#5-gap-zones--where-vercelsupabase-alone-is-not-enough)
- [6. Migration Strategy Options](#6-migration-strategy-options)
  - [6.1 Option A — Finder-Only on Vercel (Strangler)](#61-option-a--finder-only-on-vercel-strangler)
  - [6.2 Option B — Incremental per Surface](#62-option-b--incremental-per-surface)
  - [6.3 Option C — Big-Bang Rewrite](#63-option-c--big-bang-rewrite)
- [7. Effort, Cost, and Timeline Estimates](#7-effort-cost-and-timeline-estimates)
- [8. Risks and Unknowns](#8-risks-and-unknowns)
- [9. Decision Framework and Recommendation](#9-decision-framework-and-recommendation)
- [10. Open Questions for Carl and Anya](#10-open-questions-for-carl-and-anya)

---

## 1. Executive Summary
[Back to Table of Contents](#table-of-contents)

**Bottom line**: the migration is technically achievable and the finder page is a genuinely good fit for Vercel. The whole application is not a clean fit — Hangfire, SignalR, QuestPDF PDF generation, and ASP.NET Identity have no drop-in PaaS equivalent and each forces either a rewrite, a third-party service, or a small container stuck on the side. Realistic effort for a full port is **10–16 weeks** for one engineer at current code volume (~76K LOC, 29 controllers, 25+ entities, 67 EF migrations). That is a rewrite, not a port — you would not be translating C# line-by-line, you would be rebuilding in Next.js/TypeScript on top of a different authorization model (RLS instead of `[Authorize]`).

**What you gain**
- Near-zero ops: no Dokploy, no Hetzner VM, no docker-compose in production, no Hangfire dashboard to monitor, no Postgres upgrade path to plan.
- Preview deployments per PR (Vercel) and per git branch (Supabase Branching) — very strong fit for the "workshop the design, then publish" loop you already use for BMS.
- Supabase Realtime, Storage, Auth, and Postgres in one console, all talking through RLS.
- Edge-cached finder pages globally — first-scan latency from anywhere in the world.
- A clearer cost model that scales to zero when nobody's using the app (matters pre-launch).

**What you lose / what hurts**
- Background jobs become a third service (Inngest or Trigger.dev most likely) with its own pricing, not a Hangfire row in the same Postgres.
- SignalR → Supabase Realtime or Pusher. Realtime's story is good, but you lose the server-pushed notification pattern where the API controls fan-out in-process.
- QuestPDF has no Node equivalent that's as pleasant. PDF generation needs either Puppeteer-in-function (fragile, 250 MB bundle limit), a third-party (Browserless, DocRaptor), or a tiny container on Fly.io.
- No South African Vercel or Supabase region as of April 2026 — nearest is Frankfurt. Worth a POPIA residency check before signing.
- Password migration from ASP.NET Identity's PBKDF2 hashes to Supabase's bcrypt requires a re-hash-on-login strategy (standard, but it's code you have to write and dev accounts will need forcing through reset).

**Recommendation in one line**: if you want to move, the highest-leverage, lowest-risk first step is **porting only the finder page to Next.js on Vercel** while keeping the API and dashboard on .NET. That proves the stack, gets you edge caching on the surface that needs it most, and does not commit you to the full migration. Details in [§6.1](#61-option-a--finder-only-on-vercel-strangler).

---

## 2. Current Architecture Snapshot
[Back to Table of Contents](#table-of-contents)

Inventory from a full codebase pass (April 2026):

| Surface | Tech | Port | Notes |
|---|---|---|---|
| `FoundIt.Api` | ASP.NET Core 10 (preview), EF Core, Hangfire, SignalR | 5100 | 168 files; 29 controllers; MCP tool server at `/mcp` |
| `FoundIt.Web` (Dashboard) | Blazor Server + MudBlazor | 5022 | 17 files; cookie auth backed by API JWT |
| `FoundIt.Finder` | Razor Pages | 5269 | 4 files; 3 public pages (Item / Report / Thanks) |
| `FoundIt.Shared` | DTOs + entities | — | 97 types |
| `FoundIt.Api.Tests` | xUnit + Testcontainers.PostgreSQL | — | 5 test classes |
| Postgres 16 | Local Docker on :5433, Docker Compose on :5434 | — | 67 migrations |
| Hangfire | PostgreSQL backend, worker count 2 | — | 1 recurring job (`ExpireStaleReservationsJob`, every 2 min); scan-alert + report-alert jobs enqueued from Finder |
| SignalR | `/hubs/notifications`, JWT-auth, user-grouped | — | Single hub |
| Logging | Serilog file + console | — | Daily rolling files |
| Build / CI | GitHub Actions → GHCR → Dokploy webhook | — | 3 Docker images; Hetzner hosting pending |

**Key non-portable .NET libraries**: Hangfire (work queue + scheduler, no clean serverless equivalent), QuestPDF (PDF generation, proprietary .NET-only), SixLabors.ImageSharp (replaceable with `sharp`), QRCoder (replaceable with `qrcode`), ASP.NET Identity (replaceable but password migration matters), SignalR (replaceable with Supabase Realtime or Pusher but the server-push model changes).

**Key custom assets**: `BrandedQrService` (600×600 QR with lime-on-black modules, checkmark overlay, brand text), `PrintAssetService` (QuestPDF-based multi-template PDF generation), MCP tool server, WhatsApp webhook handling.

---

## 3. Target Architecture Sketch
[Back to Table of Contents](#table-of-contents)

```
┌─────────────────────────────────────────────────────────────┐
│  Vercel (compute + CDN)                                      │
│  ┌─────────────────┐  ┌─────────────────┐  ┌──────────────┐ │
│  │ foundthat.app   │  │ app.foundthat   │  │ api.foundthat│ │
│  │ Finder          │  │ Dashboard       │  │ (Next.js API │ │
│  │ Next.js App     │  │ Next.js App     │  │  routes +    │ │
│  │ Router (SSR +   │  │ Router (mostly  │  │  Server      │ │
│  │ Cache Components│  │ Server Actions) │  │  Actions)    │ │
│  │ — edge cached)  │  │                 │  │              │ │
│  └────────┬────────┘  └────────┬────────┘  └──────┬───────┘ │
│           │                    │                  │          │
│           │      Routing Middleware (auth/geo)    │          │
└───────────┼────────────────────┼──────────────────┼──────────┘
            │                    │                  │
            ▼                    ▼                  ▼
┌─────────────────────────────────────────────────────────────┐
│  Supabase                                                    │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────────┐│
│  │ Postgres │  │ Auth     │  │ Storage  │  │ Realtime     ││
│  │ (+ RLS,  │  │ (JWT,    │  │ (photos, │  │ (notifs via  ││
│  │  pg_cron)│  │  MFA,    │  │  PDFs,   │  │  Postgres    ││
│  │          │  │  OAuth)  │  │  QR PNGs)│  │  Changes or  ││
│  │          │  │          │  │          │  │  Broadcast)  ││
│  └──────────┘  └──────────┘  └──────────┘  └──────────────┘│
└─────────────────────────────────────────────────────────────┘
            │                                  │
            ▼                                  ▼
   ┌────────────────┐                 ┌─────────────────────┐
   │ Inngest /      │                 │ Optional: tiny       │
   │ Trigger.dev    │                 │ container on Fly.io  │
   │ (background    │                 │ for heavy PDF /      │
   │  jobs, retries,│                 │ Puppeteer work if    │
   │  schedules)    │                 │ in-function fails    │
   └────────────────┘                 └─────────────────────┘

External: PayFast (unchanged), WhatsApp Cloud API (unchanged),
Anthropic (via Vercel AI Gateway), Resend for email (new).
```

Key decisions encoded in this sketch:
- **Three Next.js projects** (finder, dashboard, api) — not one monolith. Mirrors today's three-project split and gives you independent deploy cadences + cleaner cache strategies per surface.
- **Supabase as the system of record** for DB + Auth + Storage. You do not keep a separate managed Postgres; Supabase is the Postgres.
- **Background jobs live outside Vercel** — Inngest or Trigger.dev. Cron alone is not enough for Hangfire's workload (see [§4.6](#46-background-jobs-hangfire)).
- **Optional container** on the side for anything that breaks in a function — this is a pragmatic escape hatch, not the default.

---

## 4. Component-by-Component Migration Map
[Back to Table of Contents](#table-of-contents)

### 4.1 Finder Page
[Back to Table of Contents](#table-of-contents)

**Today**: Razor Pages, 3 pages, no auth, server-rendered. Reads tag + item data, records scan, shows report form.

**Target**: Next.js App Router, Server Components for the read path, Server Action for the report submission. Cache Components (`"use cache"` with `cacheTag('tag:{opaqueId}')`) on the item-read page so Vercel's edge serves it directly; `updateTag()` from the dashboard invalidates when the owner edits.

**Fit**: **Very good.** This is Vercel's sweet spot — mostly read traffic, globally distributed (QR scans come from wherever the child is), and the per-tag cache tag gives you near-zero cold-path reads.

**Complexity**: Low. Maybe 1–2 weeks including the report submission path, geolocation capture, and WhatsApp alert enqueue (via Inngest or direct API call to whatever service owns notifications).

**Gotchas**: the scan-alert enqueue pattern changes — instead of `BackgroundJob.Enqueue(...)` you POST to Inngest or call a Supabase Edge Function; design the boundary so the finder does not wait on it.

### 4.2 Owner Dashboard
[Back to Table of Contents](#table-of-contents)

**Today**: Blazor Server + MudBlazor, ~28 pages. Stateful SignalR-style circuit per user; UI interactions round-trip to server DOM diffs.

**Target**: Next.js App Router with Server Components as default and Client Components where interactivity is heavy. MudBlazor → shadcn/ui or Chakra. Forms become Server Actions with optimistic updates.

**Fit**: Workable but this is the **largest rewrite surface**. Blazor Server's model (one circuit, server-side state, minimal JS) is conceptually different from Next's (stateless request/response, selective hydration). You do not port — you re-design forms, state, and validation.

**Complexity**: High. Your existing `feedback_standard_form_spec.md` rules (auto-save, immediate create, cards, no save button, no modal overlays) all port, but every one of those behaviors needs to be rebuilt in React idioms. Realistically 5–8 weeks for the 28-page dashboard, including BMS skill integrations and the guidance editor.

**Gotchas**:
- No Blazor-style circuits — if a form has a truly long server computation open, you need streaming responses or background jobs.
- MudBlazor's `MudDataGrid` has no 1:1 replacement; TanStack Table or AG Grid fill the gap but their API shape is different.
- Your "inline forms, not modals" and "auto-save, no save button" rules are easier to honor in React if you pick server-first primitives (Server Actions, React Hook Form or Conform) rather than client-state-heavy libraries.

### 4.3 REST API
[Back to Table of Contents](#table-of-contents)

**Today**: 29 ASP.NET controllers, JWT auth, `[Authorize]` + role policies, rate limiting (30/min global, 5/min for submissions), OpenAPI.

**Target options**:

1. **Next.js API routes / Server Actions inside each Next app.** No separate API project. Auth via Supabase Auth JWTs + RLS in Postgres. Rate limiting via Upstash Ratelimit or Vercel's firewall rules.
2. **A dedicated Next.js-as-API project** (the middle box in the sketch). Exists when you want `api.foundthat.app` as a public contract for the mobile app (future) or third parties.
3. **No API layer at all for internal reads** — the Supabase client libraries hit PostgREST directly from the browser, RLS enforces authorization. This is the "Supabase-native" shape and the one that saves the most code.

The realistic mix is **(1) + (3)**: reads go via Supabase client with RLS; writes and side-effect-producing endpoints go via Server Actions. A separate `api.foundthat.app` only gets built when you have a non-web client.

**Fit**: Good if you adopt RLS wholeheartedly. Bad if you keep the "API controls all access" model — you end up writing a thin wrapper around PostgREST and losing most of the benefit.

**Complexity**: Medium. The work is less about translating controllers than about re-thinking authorization as SQL policies, which is where bugs hide. Plan a dedicated RLS review pass.

### 4.4 Postgres and EF Core
[Back to Table of Contents](#table-of-contents)

**Today**: Npgsql + EF Core 10, 25+ entities, 67 migrations, Fluent configuration per entity, JsonDocument columns for WhatsApp/notification metadata, no geospatial indexes yet.

**Target**: Supabase Postgres + Drizzle ORM or Prisma.

**Migration path**:
1. `pg_dump` the schema (minus EF migration history).
2. Re-express the schema in Drizzle schema files (preferred over Prisma for type ergonomics and because it generates migrations, not a proprietary schema language). Drizzle lets you write SQL when you need to; Prisma abstracts more aggressively.
3. Data copy via `pg_dump --data-only --inserts` → Supabase restore. Small tables this works out of the box; anything over a few million rows, use `COPY` through the Supabase connection pooler (Supavisor).
4. RLS policies added per table before enabling the Supabase client's anon key.
5. Backfill migration history in a new tool (Drizzle has its own migrations table).

**Fit**: Mostly good. Postgres is Postgres. Supabase adds RLS, pg_cron, pg_net, pgvector (you're not using this yet but it's handy if guidance ever needs embeddings), Vault, and Foreign Data Wrappers.

**Gotchas**:
- **Connection pooling mandatory.** Serverless functions do not hold connections; you must route through Supavisor in transaction mode or use the HTTP PostgREST layer.
- **EF Core `JsonDocument` columns** become `jsonb` — same on the wire, different in the ORM. Drizzle has native `jsonb` type support.
- **EF computed columns / triggers** (if any exist; inventory says none currently) would need re-authoring as Postgres functions.
- **Migration tooling is not interchangeable.** Your 67 EF migrations are thrown away; new baseline in the new tool.

### 4.5 Authentication
[Back to Table of Contents](#table-of-contents)

**Today**: ASP.NET Core Identity + JWT Bearer, PBKDF2 password hashes, 15-min access / 7-day refresh tokens, cookie-auth for dashboard, dev-login account (`parent@test.com` / `Test1234!`), WhatsApp OTP for ownership verification, roles (User, Admin).

**Target**: Supabase Auth. JWT access token + refresh token (same model, different library). Email/password + OAuth + anonymous + OTP all built in. RLS reads `auth.uid()` and `auth.jwt()` claims directly.

**Password migration** is the sharpest edge:
- Supabase stores **bcrypt** (and accepts Argon2 on import). ASP.NET Core Identity defaults to **PBKDF2**. There is no hash-compatible import.
- Standard pattern: custom sign-in endpoint that verifies the old PBKDF2 hash, then writes a bcrypt hash to Supabase and deletes the legacy row. Users who don't log in within a grace window get pushed to password reset.
- For a pre-launch product with a small user count, the simpler option is "everyone resets their password once." Fine for dev accounts and Anya + Carl + early testers.

**Roles**: Supabase uses a `roles` custom claim or a `user_roles` table referenced from RLS. No direct equivalent to `[Authorize(Roles = "Admin")]`, but `auth.jwt() ->> 'role' = 'admin'` in an RLS policy is the same idea.

**WhatsApp OTP**: stays as your code — Supabase Auth supports phone OTP but only via Twilio/MessageBird out of the box. Your WhatsApp path is custom and remains so; you'd issue a Supabase session after verifying the code yourself via the admin API.

**Fit**: Good. Auth is the one place where Supabase genuinely takes work off your plate — MFA, OAuth providers, magic links all ship.

**Complexity**: Medium. 2–3 weeks including password migration wiring, role mapping, and the WhatsApp OTP bridge.

### 4.6 Background Jobs (Hangfire)
[Back to Table of Contents](#table-of-contents)

**Today**: Hangfire with Postgres backend. Worker count 2. One recurring job (`ExpireStaleReservationsJob`, every 2 min, expires stale print reservations and restores credits). Ad-hoc enqueues from Finder (`SendScanAlertAsync`, `SendReportAlertAsync`).

**This is the sharpest gap in the migration.** Vercel Functions time out at 300 s default / 800 s max. Cron Jobs are just timed function invocations, not durable workflows. There is no Hangfire equivalent inside Vercel.

**Options ranked by fit**:

1. **Inngest** (recommended). Event-driven step functions; your code still runs on Vercel endpoints, Inngest calls you with retries, sleeps, fan-out, and a dashboard. Free tier covers FoundIt's current volume easily. DX is closest to Hangfire mental model. The 2-min reservation-expiry job becomes a single Inngest cron function; scan-alert and report-alert become Inngest events your finder emits and a separate handler consumes.
2. **Trigger.dev v3**. Jobs run on Trigger's dedicated compute (not your Vercel functions), so nothing is bound by the 800 s cap. Better for anything that might grow into heavier work (PDF generation, bulk import).
3. **Supabase pg_cron + pg_net**. Pure Postgres — `pg_cron` schedules SQL, `pg_net` calls out to a Supabase Edge Function or Vercel route. Cheapest, closest to the data, but weakest on observability and retry semantics. Good enough for the reservation-expiry job on its own; not a great default for all jobs.
4. **QStash (Upstash)**. Dumb HTTP queue with retries and schedules. Cheapest managed queue. Good for fan-out; no workflow logic.
5. **Run a tiny BackgroundService container on Fly.io**. You keep Hangfire, you keep the Postgres schema, you pay ~$3/month for the smallest VM. Fastest path but you now own another deploy target. Worth it if the scope of background work grows past what Inngest comfortably covers.

**Fit of each option to FoundIt today**:
- Reservation expiry every 2 min → any of the five works; Inngest cron is tidiest.
- WhatsApp scan alert on finder scan → Inngest event pattern maps cleanly; finder emits event, handler does the WhatsApp POST.
- Future: WhatsApp delivery retry, order status polling, PayFast reconciliation — these will appear, and they're easier in Inngest/Trigger than in pg_cron.

**Recommendation**: Inngest for general-purpose, with pg_cron used only for cleanup jobs that are already SQL-expressed.

**Complexity**: Medium. 1–2 weeks to port the existing 3 job patterns and wire the enqueue path. Operational debt is real — you now have three dashboards (Vercel, Supabase, Inngest) instead of one.

### 4.7 Real-time Notifications (SignalR)
[Back to Table of Contents](#table-of-contents)

**Today**: SignalR hub at `/hubs/notifications`, JWT-authenticated, user-grouped. Server pushes `ReceiveNotification` events to the dashboard.

**Target options**:
1. **Supabase Realtime Postgres Changes.** Insert a row into `notifications`, every subscribed client filtered by RLS gets the event. Fits cleanly because notifications are already a table in your schema. Authorization is the RLS policy on `notifications` — no separate "is this user allowed to see this?" logic. This is the Supabase-native pattern.
2. **Supabase Realtime Broadcast.** Ephemeral pub/sub if you want to avoid the DB write for transient events. Less natural fit because your notifications are intentionally persisted.
3. **Pusher Channels** or **Ably.** Use if Supabase Realtime's throughput or filter latency isn't enough. Ably gives you exactly-once delivery guarantees if that ever matters. Generous free tiers.

**Fit**: Good — (1) is a genuine improvement over SignalR because the write-to-DB and the push-to-client become the same operation, not two.

**Gotchas**:
- Postgres Changes throughput is bounded by RLS auth cost at scale. Below ~100 changes/sec on a few hundred subscribers it's fine. FoundIt's volume won't approach this pre-launch or in year one.
- No server-side "broadcast to users matching criteria X but not subscribed yet" — you write the row and subscribed clients see it.

**Complexity**: Low. Porting one hub is straightforward once RLS is in place. ~3–5 days.

### 4.8 QR and Print Pipeline
[Back to Table of Contents](#table-of-contents)

**Today**:
- `BrandedQrService`: QRCoder 1.6.0 + ImageSharp 3.1.7 to render 600×600 branded QR PNGs (lime on black, logo overlay, brand text + tagline).
- `PrintAssetService`: QuestPDF 2025.3.3 for print-ready PDFs (templates, margins, multi-template ZIPs).

**Target**:
- **Branded QR**: `qrcode` (Node) outputs SVG → `sharp` or `resvg-js` rasterizes to PNG. Trivially fits in a Vercel Function. The branded overlay (logo, text, tagline) becomes SVG composition, which is actually cleaner than ImageSharp's drawing API.
- **Print PDFs**: the hard part. **QuestPDF has no equivalent in Node.** Options:
  1. `@react-pdf/renderer` — React-based PDF rendering. Good for templated documents with defined layouts. Works in a Vercel Function. Probably the right default.
  2. `pdfkit` / `pdf-lib` — lower-level; good for assembling pages, not great for complex layouts with CSS-like styling.
  3. **Puppeteer** (HTML → PDF). Most flexible because you design the page as HTML/Tailwind and print it. Fragile in Vercel Functions — 250 MB bundle limit forces `@sparticuz/chromium-min`, cold starts are 2–4 s, and complex PDFs hit memory ceilings. Not impossible but needs care.
  4. **Browserless** or **DocRaptor** as hosted HTML→PDF services. Pragmatic escape valve if Puppeteer-in-function flakes out.
  5. **Tiny Fly.io container** running Chromium + a Node HTTP server, triggered from Vercel. Last resort; reliable; $3–5/month.

**Fit for QR**: very good.
**Fit for PDF**: workable but the one place you might end up with a sidecar service. If most of your prints are structured layouts (stickers, labels with QR + name + badge), `@react-pdf/renderer` is clean. If prints get heavy (full-page guidance, multi-page documents), budget for a Browserless subscription or a sidecar container.

**Complexity**: Medium. QR: 2–3 days. PDF: 1–2 weeks depending on template complexity and whether you land on `@react-pdf/renderer` or a hosted service.

### 4.9 File Storage
[Back to Table of Contents](#table-of-contents)

**Today**: `LocalFileStorageService` writes to `/uploads` on the local filesystem, served via static file middleware.

**Target**: Supabase Storage (S3-compatible, RLS-governed buckets, built-in image transformations).

**Fit**: Excellent. Supabase Storage is the cleanest migration in the whole plan. Buckets are public or private, object access is gated by RLS, and the on-the-fly image transformations (resize, format conversion via URL params) mean you stop maintaining ImageSharp-based resize logic.

**Complexity**: Low. Swap the file-storage service implementation, migrate files with `aws s3 sync`-style tooling or a one-time script. ~3–5 days including URL rewriting and image pipeline changes.

### 4.10 Payments (PayFast)
[Back to Table of Contents](#table-of-contents)

**Today**: PayFast redirect flow. IPN webhook at `/v1/payments/notify`. Merchant ID, key, passphrase in config. Sandbox + prod modes.

**Target**: Same PayFast integration, re-implemented as a Next.js API route (IPN receiver) and Server Actions (initiate payment form POST). PayFast is purely HTTP + form-post; no SDK dependency matters.

**Fit**: Good. The integration is portable — it's a protocol, not a library. Worth considering **Paystack** as a parallel option for this project because the DX from a Next.js app is materially better (hosted checkout popup, clear failure states, typed SDK), but that's a business decision separate from the migration.

**Complexity**: Low. 2–3 days to port the webhook verifier + order-state machine.

### 4.11 WhatsApp, Claude, Google Places
[Back to Table of Contents](#table-of-contents)

**Today**: WhatsApp Cloud API (Graph v21.0), Anthropic Claude (haiku-4.5 model via direct `/v1/messages` POST), Google Maps/Places API key in config.

**Target**:
- **WhatsApp**: same API, same webhook pattern. Next.js route for inbound; server-side fetch for outbound. Unchanged in substance.
- **Claude**: route through **Vercel AI Gateway**. Gives you cost dashboards, failover, BYOK without markup. No reason not to.
- **Google Places**: client-side library unchanged; server-side key as env var.

**Fit**: Good. These are all HTTP protocols.

**Complexity**: Low. ~1 week total across the three.

### 4.12 MCP Endpoint
[Back to Table of Contents](#table-of-contents)

**Today**: MCP tool server at `/mcp`, API-key authenticated, exposed via `FoundItMcpTools` class.

**Target**: MCP is protocol-level (JSON-RPC over HTTP or stdio). Re-implement as a Next.js API route using `@modelcontextprotocol/sdk` (TypeScript SDK is first-party). API key auth is a middleware check.

**Fit**: Good — TypeScript MCP support is strong and actively maintained by Anthropic.

**Complexity**: Low to medium depending on how many tools are exposed. Inventory implies a handful. ~1 week.

### 4.13 Tests and CI/CD
[Back to Table of Contents](#table-of-contents)

**Today**: xUnit + Testcontainers.PostgreSQL (real Postgres per run), FluentAssertions, WebApplicationFactory for integration. GitHub Actions → GHCR → Dokploy webhooks (currently disabled).

**Target**:
- Unit: Vitest (Jest replacement with ESM-native, faster).
- Integration: Vitest + a local Supabase via `supabase start` (Docker) or Testcontainers for plain Postgres if you want to test RLS policies in isolation.
- E2E: Playwright against a Vercel preview deployment per PR.
- CI: GitHub Actions unchanged structurally. `vercel deploy --prebuilt` and `supabase db push` become your deploy steps. No GHCR, no Dokploy.

**Fit**: Very good. Vercel preview deployments per PR (including per-branch Supabase from Branching) significantly improve the review loop — each PR gets a full-stack URL reviewers can click.

**Complexity**: Medium to rewrite the 5 test classes; mostly mechanical. ~1 week. The bigger cost is learning new tools (Playwright instead of Blazor-specific testing, Supabase local dev vs Docker Postgres).

---

## 5. Gap Zones — Where Vercel+Supabase Alone Is Not Enough
[Back to Table of Contents](#table-of-contents)

The honest list of things neither platform handles well for your specific app:

| Gap | Your need | Fill-in |
|---|---|---|
| **Background jobs** | Hangfire replacement for scheduled + ad-hoc tasks | Inngest (primary) or Trigger.dev |
| **Heavy PDF generation** | Multi-template print PDFs | `@react-pdf/renderer` in-function for simple; Browserless or Fly.io sidecar for complex |
| **South African data residency** | POPIA compliance, SA customers | **No ZA region on either platform as of April 2026**; nearest Frankfurt. Needs legal review. |
| **WebSocket server-side control** | SignalR-style "server decides who gets what event" | Supabase Realtime with RLS (good fit) or Pusher/Ably |
| **Long-running computations** | Future: bulk import, large reports | Vercel Workflow for multi-step; Fly.io container for single long tasks |
| **Headless Chrome for non-PDF** | Any browser-rendered screenshotting / previews | Browserless or sidecar container |
| **Specialized native binaries** | e.g. future barcode scanners, image recognition | Won't fit in a 250 MB function bundle; sidecar |

**The pattern**: Vercel + Supabase + Inngest covers ~85% of FoundIt cleanly. The remaining 15% is PDF complexity and anything long-running, each of which has a ~$5–20/month sidecar solution.

---

## 6. Migration Strategy Options
[Back to Table of Contents](#table-of-contents)

### 6.1 Option A — Finder-Only on Vercel (Strangler)
[Back to Table of Contents](#table-of-contents)

Port only `FoundIt.Finder` (3 pages) to Next.js on Vercel. Keep the API, dashboard, Hangfire, Postgres, everything else as-is.

**Why**: Finder is the surface that gains the most from Vercel (edge caching, global distribution), is the smallest surface (4 C# files, 3 pages), is already isolated behind `FinderBaseUrl`, and has no auth coupling. A successful port proves the stack without committing to anything else.

**How**:
- New Next.js project, deployed to `finder.foundthat.app` (or stays on `foundthat.app` with the dashboard on `app.foundthat.app`).
- Reads directly from the existing API via HTTP — no DB access from Vercel yet, no Supabase migration yet.
- Scan-alert enqueue: finder POSTs to existing API's `/v1/finder/scan-alert` endpoint, API does the Hangfire enqueue. Zero change in the backend.
- One-time Cache Components integration for tag lookups.

**Effort**: 1–2 weeks. One engineer.
**Risk**: Low. If it goes wrong, roll the DNS back to the C# finder.
**Gain**: Proof of the stack; edge-cached scans worldwide; Vercel preview deployments for wireframe iteration.

### 6.2 Option B — Incremental per Surface
[Back to Table of Contents](#table-of-contents)

After Option A, port surfaces in sequence: Finder → Storage → Auth → API → Dashboard. DB migration happens mid-way (once Auth moves, RLS starts mattering).

**Sequence**:
1. Finder on Vercel, still calling .NET API. (Option A.)
2. File storage → Supabase Storage. Swap the storage service behind a feature flag; re-point URLs. .NET API still owns writes.
3. Auth → Supabase Auth. Dual-run period where both .NET Identity and Supabase Auth validate tokens; new logins go to Supabase; password migration on login.
4. DB schema → Supabase Postgres. `pg_dump` from Dokploy Postgres, restore to Supabase, flip API `ConnectionStrings:DefaultConnection`. Still the C# API at this point.
5. API → Next.js + Supabase client with RLS. Port controllers in rough order of traffic: auth, items, tags, scans first; admin last.
6. Background jobs → Inngest. Cutover Hangfire jobs one by one.
7. Dashboard → Next.js.
8. Decommission Dokploy, Hetzner VM, .NET containers.

**Effort**: 10–16 weeks total (including Option A).
**Risk**: Medium — every intermediate state is a dual-running system that can drift.
**Gain**: You can pause between any two steps and still have a working product.

### 6.3 Option C — Big-Bang Rewrite
[Back to Table of Contents](#table-of-contents)

Build the full stack on Vercel + Supabase in parallel to the existing one, cut over in a single weekend.

**Effort**: 10–14 weeks (same total as Option B but compressed with no partial deployments).
**Risk**: High. You discover unknowns at cutover, when you're committed.
**Gain**: No dual-running complexity; single mental model throughout.

**Don't do this** unless you have a reason to — which at pre-launch, you likely do not. Option B is strictly better for a product that's still evolving.

---

## 7. Effort, Cost, and Timeline Estimates
[Back to Table of Contents](#table-of-contents)

**Engineering effort** (one engineer, assuming React + Next + TS + Postgres familiarity — ramp-up on Supabase RLS is the main learning curve):

| Phase | Weeks | Notes |
|---|---|---|
| Finder-only port (Option A) | 1–2 | Proves stack |
| File storage migration | 0.5–1 | Behind feature flag |
| Auth migration + password re-hash | 2–3 | Sharpest edge pre-launch |
| DB schema + data migration | 1–2 | Small data volume helps |
| API port (29 controllers) | 3–5 | Largest chunk |
| Background jobs (Hangfire → Inngest) | 1–2 | |
| SignalR → Supabase Realtime | 0.5–1 | |
| Dashboard port (28 pages) | 5–8 | Largest surface |
| Print/QR pipeline | 1–2 | PDF is the risk |
| MCP, payments, integrations | 1 | Mostly mechanical |
| Tests + CI/CD | 1 | |
| **Total Option B** | **16–28 weeks** | **Net of overlaps, realistic: 10–16 weeks full-time** |

**Runtime cost (rough monthly, pre-launch traffic)**:

| Service | Pre-launch / dev | 1–10K MAU launch estimate |
|---|---|---|
| Vercel Pro | $20 (team) | $20–50 with usage |
| Supabase Pro | $25 | $25–50 |
| Inngest | $0 (free tier) | $0–20 |
| Resend | $0 (3K/mo free) | $20 at scale |
| PayFast | transactional % only | transactional % only |
| Vercel AI Gateway | $0 + Anthropic list | usage-based |
| **Monthly total** | **~$45–55** | **~$100–200** |

Compare to current plan (Hetzner VM + Dokploy + managed Postgres): likely €15–30/mo for the VM, plus your time on ops. The PaaS stack is ~2–3× the infra cost — paid back fast if it saves a single day of ops work per month.

**Cost unknowns**:
- Vercel Image Optimization can surprise at scale if the dashboard is image-heavy. Finder scans, mostly HTML, stay cheap.
- Supabase egress charges matter once photo uploads grow. Budget a CDN in front of Storage at scale.
- If PDF generation ends up on Browserless or a sidecar, add $10–30/mo.

---

## 8. Risks and Unknowns
[Back to Table of Contents](#table-of-contents)

**Technical risks**:

1. **Password migration edge cases.** Re-hash-on-login works cleanly; the edge is users who never log in again — their accounts stay on legacy hashes until you force a reset. Small user base today makes this trivial; worth planning for post-launch.
2. **RLS bugs are load-bearing security bugs.** A wrong policy silently exposes rows. Mitigate with a dedicated RLS review, unit tests against policies using Supabase local dev, and a "least privilege by default" posture where tables deny-all until policies open them.
3. **Cold starts on the API path** when an endpoint isn't warmed. Fluid Compute reduces this but does not eliminate it. User-facing reads cached at the edge dodge this; writes and rare admin endpoints pay the ~1–2 s cold-start cost.
4. **PDF pipeline flakiness in serverless.** Mitigate by choosing `@react-pdf/renderer` where possible and keeping a sidecar container as the escape valve.
5. **Supabase outages**. Status page is good, but when Supabase is down, Auth, DB, and Storage are all down at once. Single-vendor risk higher than self-hosted. Acceptable at this stage; revisit if you ever have enterprise SLA obligations.

**Product / business risks**:

1. **POPIA data residency.** No ZA region. Supabase's DPA covers cross-border processing, but if any enterprise or school customer requires in-country hosting, you'd have to either wait for a ZA region or run Supabase self-hosted on a local VM — which defeats the purpose.
2. **Vendor lock-in.** Less than it sounds — Postgres is Postgres, you can `pg_dump` off Supabase anytime. The lock-in is in Auth (password hashes, OAuth config) and Storage (URLs), both of which are migratable but annoying.
3. **Pricing cliffs.** Vercel Pro → Enterprise has no self-service tier in between. If usage grows mid-scale (say 100K+ MAU) you may hit quota overages that add up fast before Enterprise makes sense. Supabase has gentler scaling.

**People / process risks**:

1. **Team size of one.** A rewrite of this scope is a real commitment for a solo engineer. If anything competes for attention (partnership negotiation, pre-launch prep, brand rebrand), the timeline stretches unpredictably.
2. **Learning curve**. You're comfortable with .NET. RLS, Next.js App Router idioms, Supabase Auth quirks, Inngest patterns — each is a couple days to learn, sum to weeks.
3. **Partial migration tax.** During Option B, you maintain both stacks. Bug fixes land in both. Budget 10–15% overhead on any work done during the migration window.

---

## 9. Decision Framework and Recommendation
[Back to Table of Contents](#table-of-contents)

**When Vercel + Supabase clearly wins** for FoundIt:
- You want to stop spending time on Dokploy, Hetzner, docker-compose, and Hangfire dashboards.
- The finder surface is globally distributed and you want edge caching.
- Preview-per-branch deployments accelerate the design → review → publish loop you already use.
- You want one managed stack instead of a VM + managed DB.

**When the current stack clearly wins**:
- POPIA requires in-country data residency that neither Vercel nor Supabase offers today.
- You want tight in-process control over background jobs + notifications without a third service.
- The dashboard rewrite cost (5–8 weeks) is a cost you cannot afford this close to launch.

**Recommendation**:

**Do Option A now. Commit to the rest only after A is in production and the business case is clearer.**

Option A (finder-only) is cheap (1–2 weeks), low-risk, and hits the surface where Vercel is most clearly better than the status quo. It teaches you the stack on a small scope. It does not force you to rewrite the dashboard or port Hangfire under time pressure.

If the post-A experience is good — faster deploys, cleaner edge caching, you stop fighting Dokploy — move forward with Option B one step at a time starting with **file storage → Supabase** (cheap, reversible) followed by **auth → Supabase Auth** before the user base grows past easy-to-migrate size.

If the post-A experience is mixed, you have lost nothing. The finder is the one surface that benefits unambiguously regardless of the rest.

**Explicit non-recommendation**: do not do Option C. Big-bang rewrites on a pre-launch product under a two-person team is how timelines disappear.

---

## 10. Open Questions for Carl and Anya
[Back to Table of Contents](#table-of-contents)

1. **POPIA residency**: does the legal read require SA in-country hosting, or is cross-border processing via a DPA acceptable? This is the single most important gating question.
2. **Partnership / timing**: the partnership negotiation (memory: equity split not yet resolved) and the brand rename (re.store / recla.im) are both open. A migration is a bad thing to sequence during unresolved business uncertainty. Is there a window where this is genuinely the right focus?
3. **Team growth**: any plan to add engineers pre-launch or immediately post? A second engineer changes the Option B timeline meaningfully.
4. **Dashboard rewrite appetite**: MudBlazor → shadcn/ui is the biggest single chunk of work. Are you ok re-designing the dashboard in React, or is the preference to keep Blazor and only move the finder + storage + auth? (Hybrid: Blazor dashboard + Next finder + Supabase DB is viable.)
5. **PDF pipeline**: are upcoming print templates structured layouts (manageable in `@react-pdf/renderer`) or rich HTML pages (needing Puppeteer/Browserless)? Dictates which PDF path to commit to.
6. **Payments**: if we're already re-architecting, is this the moment to consider Paystack alongside PayFast, given the DX advantage? Separate decision but the migration is a natural trigger.
7. **Cutover criteria**: what signals "good enough" at the end of Option A? Edge latency numbers? Preview deploy cadence? Subjective "this feels better"?

---
