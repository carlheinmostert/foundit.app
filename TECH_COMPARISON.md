# FoundIt — Technology Stack Comparison

> **Status**: Decision Pending
> **Purpose**: Compare the recommended Node.js/TypeScript stack against a C#/.NET stack to inform a technology decision

---

## Version History
[Back to Table of Contents](#table-of-contents)

| Version | Date | Description |
|---------|------|-------------|
| 0.1 | 2026-03-29 | Initial comparison — Node.js/TypeScript vs C#/.NET for all system components |
| 0.2 | 2026-03-29 | Added detailed rationale for why Blazor is excluded from finder page (section 2.3) |
| 0.3 | 2026-03-29 | Updated TOC to include all heading levels |

---

## Table of Contents

- [Version History](#version-history)
- [Glossary](#glossary)
- [1. Executive Summary](#1-executive-summary)
- [2. Component-by-Component Comparison](#2-component-by-component-comparison)
  - [2.1 Backend API](#21-backend-api)
  - [2.2 Owner Web App (Dashboard)](#22-owner-web-app-dashboard)
  - [2.3 Finder Page](#23-finder-page)
    - [Why not Blazor for the finder page?](#why-not-blazor-for-the-finder-page)
  - [2.4 Database & ORM](#24-database--orm)
  - [2.5 Authentication](#25-authentication)
  - [2.6 Payments](#26-payments)
  - [2.7 QR Code Generation](#27-qr-code-generation)
  - [2.8 File Storage & Image Processing](#28-file-storage--image-processing)
  - [2.9 MCP Interface](#29-mcp-interface)
  - [2.10 Internationalisation](#210-internationalisation)
  - [2.11 Notifications](#211-notifications)
- [3. Finder Page Deep Dive](#3-finder-page-deep-dive)
- [4. What You Gain with .NET](#4-what-you-gain-with-net)
- [5. What You Lose with .NET](#5-what-you-lose-with-net)
- [6. Recommended .NET Stack](#6-recommended-net-stack)
- [7. Verdict](#7-verdict)
  - [Functionality comparison: can .NET do everything?](#functionality-comparison-can-net-do-everything)
  - [Recommendation](#recommendation)
  - [Suggested .NET Stack](#suggested-net-stack)

---

## Glossary
[Back to Table of Contents](#table-of-contents)

| Term | Full Name | Plain English |
|------|-----------|---------------|
| .NET | .NET Platform | Microsoft's open-source framework for building applications |
| ASP.NET Core | ASP.NET Core | Microsoft's web framework for building APIs (Application Programming Interfaces) and web applications |
| Blazor | Blazor | A Microsoft framework that lets you build interactive web pages using C# instead of JavaScript |
| Razor Pages | Razor Pages | A simpler way to build server-rendered web pages in ASP.NET Core |
| MVC | Model-View-Controller | A design pattern that separates data, logic, and presentation into three parts |
| Entity Framework (EF Core) | Entity Framework Core | Microsoft's tool for working with databases using C# code instead of raw SQL (Structured Query Language) |
| Minimal API | Minimal API | A lightweight way to build APIs in .NET with less boilerplate code |
| SignalR | SignalR | A Microsoft library for adding real-time features (like live notifications) to web apps |
| NuGet | NuGet | The package manager for .NET (like an app store for code libraries) |
| npm | Node Package Manager | The package manager for Node.js |
| Next.js | Next.js | A React-based framework for building web applications with server-side rendering |
| React | React | A JavaScript library for building user interfaces |
| Fastify | Fastify | A fast, lightweight Node.js web framework |
| SPA | Single Page Application | A web app that loads once and updates dynamically without full page reloads |
| SSR | Server-Side Rendering | The server builds the complete web page before sending it to the browser |
| MCP | Model Context Protocol | A standard that allows AI tools (like Claude) to interact with external data |
| ORM | Object-Relational Mapping | A tool that lets developers work with databases using code instead of raw queries |
| JWT | JSON Web Token | A secure, compact token used to verify a user's identity |
| i18n | Internationalisation | Making software adaptable to different languages and regions |
| CDN | Content Delivery Network | A network of servers that delivers content quickly to users worldwide |
| REST | Representational State Transfer | A standard way of designing web APIs |
| CSS | Cascading Style Sheets | Controls how web pages look |
| JS | JavaScript | A programming language that makes web pages interactive |

---

## 1. Executive Summary
[Back to Table of Contents](#table-of-contents)

**The short answer: Yes, everything in the design can be built with C#/.NET without giving up any functionality.**

The .NET ecosystem in 2026 is mature, performant, and has equivalents for every component in the original Node.js/TypeScript recommendation. In several areas (.NET's built-in authentication, Entity Framework Core, SignalR for real-time notifications), the .NET stack is arguably *stronger* out of the box.

The original recommendation favoured Node.js/TypeScript for full-stack JavaScript consistency. But if your practical reality is that your available developer support knows C#/.NET deeply, that advantage evaporates — and the risk of building in an unfamiliar stack becomes the bigger concern.

Below is a detailed, honest comparison.

---

## 2. Component-by-Component Comparison
[Back to Table of Contents](#table-of-contents)

### 2.1 Backend API
[Back to Table of Contents](#table-of-contents)

| Aspect | Node.js / TypeScript | C# / .NET |
|--------|---------------------|-----------|
| **Framework** | Fastify or Express | ASP.NET Core (Minimal API or MVC Controllers) |
| **Language** | TypeScript | C# |
| **Performance** | Fast (V8 engine) | Faster — .NET consistently outperforms Node.js in benchmarks, especially under load |
| **Type safety** | TypeScript (compile-time) | C# (compile-time, stronger — no `any` escape hatch) |
| **API structure** | Express middleware pattern | ASP.NET Core middleware + controller pattern (very similar concept) |
| **Dependency injection** | Manual or third-party (e.g., tsyringe) | Built-in, first-class. One of .NET's strongest features |
| **Modular architecture** | Manual folder/module structure | Projects, namespaces, and assemblies give natural modularity |
| **Background jobs** | BullMQ + Redis (third-party) | Hosted Services (built-in) or Hangfire — no Redis needed for basic queuing |
| **Maturity for APIs** | Very mature | Very mature — ASP.NET Core is one of the most battle-tested API frameworks |

**Verdict**: **.NET is equal or stronger** for API development. Built-in dependency injection, better performance under load, and stronger type system. No functionality lost.

### 2.2 Owner Web App (Dashboard)
[Back to Table of Contents](#table-of-contents)

This is where the comparison gets interesting. There are two approaches with .NET:

| Approach | Technology | How It Works |
|----------|-----------|--------------|
| **Option A** | Blazor Server or Blazor WebAssembly | Build the entire dashboard in C# — no JavaScript needed. Interactive UI components written in C#/Razor syntax. |
| **Option B** | ASP.NET Core backend + React/Next.js frontend | Keep the original React frontend recommendation but power it with a .NET API instead of Node.js. |
| **Option C** | Razor Pages + minimal JS | Server-rendered pages with lightweight JavaScript for interactivity. Simpler, less framework overhead. |

| Aspect | Next.js (React) | Blazor | Razor Pages |
|--------|----------------|--------|-------------|
| **Language** | TypeScript / JavaScript | C# | C# + minimal JS |
| **Interactivity** | Excellent — React ecosystem | Good — improving rapidly | Basic — requires JS for rich interactions |
| **Responsive design** | Tailwind CSS, mature ecosystem | Same CSS tools available | Same CSS tools available |
| **Card-based UI, drag-and-drop** | Many React libraries available | Fewer component libraries, but growing | Would need JS libraries |
| **Real-time updates** | WebSocket libraries | SignalR (built-in, excellent) | SignalR |
| **Developer familiarity** | Requires JS/TS knowledge | C# developers can build UI without learning JS deeply | C# developers feel at home |
| **Mobile responsiveness** | Excellent | Excellent | Excellent |
| **SEO / marketing pages** | Built-in SSR | Blazor Server = SSR, WebAssembly = no SSR | Naturally server-rendered |
| **Ecosystem / components** | Massive (npm) | Growing (NuGet + community) | Smaller |

**Verdict**: If your developer is strong in C# and less comfortable with React/JavaScript, **Blazor** gives you the richest interactive experience without leaving C#. **Razor Pages** works well for simpler pages. You can mix both — Razor Pages for the marketing site and simple flows, Blazor for the interactive dashboard.

No functionality is lost with either approach. The trade-off is in the richness of third-party UI component libraries (React has more), but Blazor component libraries like MudBlazor, Radzen, and Syncfusion are solid and cover everything FoundIt needs (cards, lists, forms, modals, file upload).

### 2.3 Finder Page
[Back to Table of Contents](#table-of-contents)

| Aspect | Node.js (Handlebars/EJS) | .NET (Razor Pages) |
|--------|-------------------------|-------------------|
| **Approach** | Lightweight SSR with HTML templates | Razor Pages — purpose-built for this exact scenario |
| **Performance** | Fast, minimal overhead | Equally fast — Razor Pages are very lightweight |
| **Works without JS** | Yes — standard HTML form POST | Yes — standard HTML form POST. Razor Pages excel at this |
| **Inline CSS** | Manual | Same — inline styles in the Razor template |
| **Progressive enhancement** | Add JS for GPS, photo upload | Identical — same JS enhancement approach |
| **Separate deployment** | Easy — standalone Node.js server | Easy — standalone ASP.NET Core app or a separate area within the main API |

**Verdict**: **Razor Pages are a perfect fit** for the finder page. They were literally designed for this pattern: server-render a page, handle a form POST, return a result. No functionality difference whatsoever. Arguably cleaner than the Node.js approach because Razor's model binding automatically handles form data.

#### Why not Blazor for the finder page?
[Back to Table of Contents](#table-of-contents)

Blazor was deliberately excluded from the finder page comparison. The finder page has unique constraints that differ from the rest of the system — the finder is a stranger with no app, no account, visiting for the first time, likely on a phone with poor signal. Two core requirements (FIND-03 and PERF-01/02) demand that the page works without JavaScript and loads fast on poor connectivity.

| Blazor Mode | How It Works | Why It Doesn't Fit |
|-------------|-------------|-------------------|
| **Blazor Server** | Maintains a live WebSocket connection to the server. All user interactions travel through that connection in real time. | If the connection drops (poor mobile signal), the page becomes completely unresponsive. More critically, Blazor Server *requires* JavaScript to establish the SignalR connection — the page will not render at all if JS fails to load. This violates requirement FIND-03. |
| **Blazor WebAssembly** | Downloads a .NET runtime into the browser (typically 2-5MB), then executes C# code client-side. | The initial download is far too large for a finder on a 3G connection at a school. Load times of 10+ seconds would be typical. This violates the performance budget (PERF-01/02). It also requires JavaScript to bootstrap. |

**Razor Pages avoid both problems**: they send plain HTML from the server, handle form submissions via standard HTTP POST, and require zero JavaScript for the core flow. The total page weight stays under 15KB.

Blazor is the right choice for the **owner dashboard**, where the user is logged in, on a stable connection, and expects rich interactivity. The finder page has fundamentally different constraints — and Razor Pages are the right tool for those constraints.

### 2.4 Database & ORM
[Back to Table of Contents](#table-of-contents)

| Aspect | Node.js (Prisma/Drizzle) | .NET (Entity Framework Core) |
|--------|-------------------------|------------------------------|
| **ORM** | Prisma or Drizzle | Entity Framework Core (EF Core) |
| **Type safety** | Good (Prisma generates types) | Excellent — C# models are the source of truth |
| **Migrations** | ORM-managed | EF Core migrations — very mature, version-controlled |
| **Raw SQL** | Supported in both | Supported — plus LINQ (Language Integrated Query) for type-safe queries |
| **PostgreSQL support** | Excellent | Excellent (Npgsql provider) |
| **Performance** | Good | Good — EF Core has improved dramatically. Dapper available for hot paths |
| **JSONB support** | Prisma: limited. Drizzle: good | EF Core 8+: excellent PostgreSQL JSONB support |

**Verdict**: **EF Core is the more mature ORM** with stronger typing and better migration tooling. Database is PostgreSQL either way — no change needed. No functionality lost.

### 2.5 Authentication
[Back to Table of Contents](#table-of-contents)

| Aspect | Node.js (Auth.js/Lucia) | .NET (ASP.NET Core Identity) |
|--------|------------------------|------------------------------|
| **Email/password** | Supported | Built-in — password hashing, account lockout, email confirmation |
| **Social login** | Auth.js adapters | ASP.NET Core has built-in OAuth middleware for Google, Facebook, Apple, Twitter |
| **Account linking** | Supported but requires config | Built-in — multiple providers per user is a first-class feature |
| **JWT tokens** | Manual setup or library | Built-in JWT bearer authentication |
| **Role-based access** | Manual middleware | Built-in `[Authorize(Roles = "Admin")]` attribute |
| **Two-factor auth** | Third-party | Built-in (for future use) |

**Verdict**: **.NET is significantly stronger here.** ASP.NET Core Identity is one of the most comprehensive auth systems in any framework. Everything FoundIt needs — email/password, social login, account linking, JWT, roles — is built in. Less code to write, fewer third-party dependencies.

### 2.6 Payments
[Back to Table of Contents](#table-of-contents)

| Aspect | Node.js | .NET |
|--------|---------|------|
| **PayFast SDK** | npm package available | NuGet package available — PayFast has official .NET support |
| **Yoco SDK** | npm package | .NET SDK available |
| **Stripe SDK** | Official npm package | Official NuGet package — Stripe.net is well-maintained |
| **Abstraction layer** | Manual interface design | C# interfaces + dependency injection make this cleaner |
| **Webhook handling** | Express/Fastify routes | ASP.NET Core controllers — same pattern |

**Verdict**: **Equal.** All payment providers support both stacks. The abstraction layer pattern is arguably cleaner in C# thanks to built-in interfaces and dependency injection.

### 2.7 QR Code Generation
[Back to Table of Contents](#table-of-contents)

| Aspect | Node.js | .NET |
|--------|---------|------|
| **Library** | `qrcode` (npm) | QRCoder (NuGet) or SkiaSharp |
| **Output formats** | PNG, SVG, data URL | PNG, SVG, PDF, BMP — more options |
| **Server-side generation** | Yes | Yes |
| **Quality** | Good | Excellent — QRCoder is very full-featured |

**Verdict**: **Equal or better in .NET.** QRCoder is a mature, feature-rich library.

### 2.8 File Storage & Image Processing
[Back to Table of Contents](#table-of-contents)

| Aspect | Node.js | .NET |
|--------|---------|------|
| **Image processing** | Sharp (libvips wrapper) | ImageSharp (pure .NET, no native dependencies) or SkiaSharp |
| **S3 client** | AWS SDK for JS | AWS SDK for .NET — same features |
| **Compression, resize, thumbnails** | Sharp handles all | ImageSharp handles all — same capabilities |
| **WebP support** | Yes | Yes (ImageSharp) |
| **HEIC support** | Via Sharp | ImageSharp: partial. SkiaSharp: full |

**Verdict**: **Equal.** ImageSharp is the .NET equivalent of Sharp. Same capabilities. ImageSharp has the advantage of being pure .NET (no native library dependencies), making deployment simpler.

### 2.9 MCP Interface
[Back to Table of Contents](#table-of-contents)

| Aspect | Node.js | .NET |
|--------|---------|------|
| **MCP SDK** | Official TypeScript MCP SDK (`@modelcontextprotocol/sdk`) | Official C# MCP SDK (`ModelContextProtocol` NuGet package) |
| **Maturity** | More examples and community adoption | Supported by Microsoft and Anthropic — production-ready |
| **Integration** | Runs as a separate process or in-process | Same — can run as a standalone server or within the ASP.NET Core app |
| **Tool definitions** | TypeScript interfaces | C# classes with attributes |

**Verdict**: **Equal.** Both stacks have official MCP SDKs. The C# SDK is well-supported. No functionality difference.

### 2.10 Internationalisation
[Back to Table of Contents](#table-of-contents)

| Aspect | Node.js (i18next) | .NET (built-in) |
|--------|-------------------|-----------------|
| **Framework** | i18next (third-party) | Built-in `IStringLocalizer` and resource files |
| **Resource format** | JSON files | .resx files (XML) or JSON |
| **Middleware** | i18next-http-middleware | Built-in `RequestLocalizationMiddleware` |
| **Currency/date formatting** | `Intl` API (JavaScript) | `CultureInfo` (C#) — extremely comprehensive |
| **Blazor/Razor support** | N/A | First-class — `@inject IStringLocalizer<T>` |

**Verdict**: **.NET is stronger.** Internationalisation is built into the framework. C#'s `CultureInfo` and `IStringLocalizer` are more mature than JavaScript's `Intl` API. Resource files are well-tooled.

### 2.11 Notifications
[Back to Table of Contents](#table-of-contents)

| Aspect | Node.js | .NET |
|--------|---------|------|
| **Web notifications (real-time)** | Socket.io or WebSocket library | SignalR — built-in, battle-tested, handles reconnection automatically |
| **Email** | Nodemailer (third-party) | Built-in `SmtpClient` or FluentEmail or MailKit |
| **Background processing** | BullMQ + Redis | Built-in `IHostedService` or Hangfire (no Redis needed for simple jobs) |
| **SMS/WhatsApp** | Twilio SDK (npm) | Twilio SDK (NuGet) — same |

**Verdict**: **.NET is stronger for notifications.** SignalR is significantly better than anything in the Node.js ecosystem for real-time web notifications. It handles connection management, reconnection, and fallback transports automatically. And background jobs don't require Redis.

---

## 3. Finder Page Deep Dive
[Back to Table of Contents](#table-of-contents)

This is the most performance-critical component. Here's specifically how it would work in .NET:

```
Phone scans QR → GET https://foundit.app/item/x7Kq9m
                              │
                              ▼
                 ┌──────────────────────┐
                 │  ASP.NET Core        │
                 │  Razor Page          │
                 │                      │
                 │  OnGet():            │
                 │  1. Parse opaque_id  │
                 │  2. Query database   │
                 │  3. Log scan event   │
                 │  4. Return Page()    │
                 │     (rendered HTML)  │
                 │                      │
                 │  OnPost():           │
                 │  1. Validate form    │
                 │  2. Save report      │
                 │  3. Send notification│
                 │  4. Return thank-you │
                 └──────────────────────┘
```

**Razor Page for the finder flow:**
- `OnGet()` — renders the item page with photos, status, and the "I Found This" form
- `OnPost()` — handles the form submission via standard HTML POST (no JavaScript required)
- Progressive enhancement JS is identical — same small script for GPS and photo upload

**Performance characteristics:**
- ASP.NET Core's Kestrel web server is one of the fastest HTTP servers available
- Razor Pages render server-side with minimal overhead
- Response caching middleware can cache static parts of the page
- Output is the same: a lightweight HTML page with inline CSS

**Conclusion: Razor Pages are arguably the best technology for this specific use case.** The page handler model (OnGet/OnPost) maps perfectly to the finder flow.

---

## 4. What You Gain with .NET
[Back to Table of Contents](#table-of-contents)

1. **Your support network** — the most important practical advantage. When you're stuck at 2am, having someone who can help in the actual codebase language is invaluable.

2. **Built-in auth** — ASP.NET Core Identity gives you email/password, social login, account linking, roles, and JWT out of the box. Less code to write, fewer security risks from third-party dependencies.

3. **SignalR for real-time** — built-in, production-grade real-time notifications. Handles reconnection, fallback transports, and scaling. Nothing in Node.js matches it for simplicity and reliability.

4. **Stronger type system** — C# has no `any` type, no implicit type coercion, no `undefined vs null` confusion. Fewer runtime surprises.

5. **Built-in dependency injection** — cleaner architecture, easier testing, better separation of concerns. Perfect for the payment provider abstraction layer.

6. **Background job support** — `IHostedService` for simple background work without needing Redis or a separate job queue.

7. **Performance** — ASP.NET Core consistently ranks among the top web frameworks in benchmarks. Under load, it significantly outperforms Node.js.

8. **Enterprise readiness** — if FoundIt grows and needs enterprise customers, .NET is a familiar and trusted stack in that world.

---

## 5. What You Lose with .NET
[Back to Table of Contents](#table-of-contents)

Being honest about the trade-offs:

1. **Full-stack language consistency** — with Node.js, JavaScript/TypeScript runs everywhere (API, frontend, server rendering). With .NET, the frontend (if using React) is a different language. **However**: if you use Blazor, you stay in C# everywhere, eliminating this concern.

2. **npm ecosystem size** — npm has more packages than NuGet. In practice, this rarely matters because NuGet has equivalents for everything FoundIt needs. But for niche requirements, you might find a Node.js solution faster.

3. **Startup/indie perception** — Node.js/React is perceived as the "startup" stack. .NET is perceived as "enterprise." This is purely perception and has zero impact on the product. Your users will never know or care what language the backend is written in.

4. **Blazor component ecosystem** — if you choose Blazor for the dashboard, you have fewer third-party UI component libraries compared to React. However, MudBlazor, Radzen, and Syncfusion cover card layouts, data grids, forms, file upload, drag-and-drop, and modals — everything the FoundIt dashboard needs.

5. **Hosting flexibility** — Node.js runs anywhere cheaply. ASP.NET Core also runs on Linux and in Docker, so this gap has largely closed. But some ultra-cheap hosting options (like Vercel, Netlify) are Node.js-native. .NET hosting options include Azure App Service, AWS, DigitalOcean, Hetzner (in Docker), and Railway.

---

## 6. Recommended .NET Stack
[Back to Table of Contents](#table-of-contents)

The full system built on .NET:

| Component | Technology | Rationale |
|-----------|-----------|-----------|
| **Backend API** | ASP.NET Core (C#) | Where your support network is strongest. All business logic lives here. |
| **Finder Page** | ASP.NET Core Razor Pages | Perfect fit. Lightweight, SSR (Server-Side Rendering), form POST, no JavaScript needed. |
| **Owner Dashboard** | Blazor Server | Rich interactive UI in C#. Real-time updates via SignalR. No JavaScript required. |
| **Admin Panel** | Blazor Server or Razor Pages | Internal tool — doesn't need to be fancy. Razor Pages may be sufficient. |
| **Database** | PostgreSQL + EF Core (Entity Framework Core) | No change from original design. |
| **MCP Interface** | C# MCP (Model Context Protocol) SDK | Wraps the same API. |

**A note on flexibility**: because the API is the boundary between backend and frontend, the dashboard technology could be swapped in the future without touching the backend. If Blazor's component ecosystem ever felt limiting, a React frontend could replace it — consuming the same API. But there is no reason to introduce a second language (JavaScript) unless a clear need arises.

---

## 7. Verdict
[Back to Table of Contents](#table-of-contents)

### Functionality comparison: can .NET do everything?
[Back to Table of Contents](#table-of-contents)

| Requirement Area | Node.js/TS | C#/.NET | Functionality Lost? |
|-----------------|-----------|---------|-------------------|
| REST API | ✅ | ✅ | None |
| Social login + email/password | ✅ | ✅ (stronger) | None — .NET is better |
| Account linking | ✅ | ✅ (built-in) | None |
| PostgreSQL + ORM | ✅ | ✅ | None |
| QR code generation | ✅ | ✅ | None |
| Image processing | ✅ | ✅ | None |
| S3 file storage | ✅ | ✅ | None |
| Finder page (SSR, no JS) | ✅ | ✅ (stronger) | None — Razor Pages are ideal |
| Real-time notifications | ✅ | ✅ (stronger) | None — SignalR is better |
| Payment integration | ✅ | ✅ | None |
| MCP interface | ✅ | ✅ | None |
| i18n | ✅ | ✅ (stronger) | None — .NET is better |
| Background jobs | ✅ | ✅ (simpler) | None — no Redis needed |
| Rate limiting | ✅ | ✅ (built-in middleware) | None |
| JWT authentication | ✅ | ✅ (built-in) | None |
| Responsive web design | ✅ | ✅ | None |

### Recommendation
[Back to Table of Contents](#table-of-contents)

**Switch to C#/.NET.** You lose nothing in functionality. You gain practical support access, stronger built-in features (auth, real-time, i18n, DI), and better performance. The only meaningful trade-off is a smaller frontend component ecosystem if you choose Blazor — but it's sufficient for FoundIt's needs.

### Suggested .NET Stack
[Back to Table of Contents](#table-of-contents)

| Component | Technology |
|-----------|-----------|
| Backend API | ASP.NET Core 10 Minimal API or Controllers (.NET 10 LTS — supported until November 2028) |
| Owner Dashboard | Blazor Server + MudBlazor component library (stays in C#, real-time via SignalR) |
| Finder Page | ASP.NET Core Razor Pages (lightweight, SSR) |
| Database | PostgreSQL + Entity Framework Core |
| Auth | ASP.NET Core Identity + OAuth providers |
| Payments | PayFast/Yoco NuGet packages behind an abstraction interface |
| Image Processing | ImageSharp |
| QR Codes | QRCoder |
| File Storage | AWS SDK for .NET (S3-compatible) |
| Real-time Notifications | SignalR (built-in) |
| Background Jobs | IHostedService (built-in) |
| MCP Interface | Official C# MCP SDK |
| i18n | Built-in IStringLocalizer + resource files |
| Hosting | Azure App Service, AWS, or Docker on Hetzner/DigitalOcean |
