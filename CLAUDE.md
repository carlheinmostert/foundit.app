# FoundIt — Developer Guide

## Project Overview

FoundIt is a lost-and-found SaaS platform. Items get QR-code tags; finders scan to report them found. Built with ASP.NET Core 10, PostgreSQL, Hangfire, SignalR, and React (FoundIt.Finder/FoundIt.Web).

**Repo:** carlheinmostert/foundit.app
**Solution:** `src/FoundIt.slnx`

## Architecture

```
src/
  FoundIt.Api      → ASP.NET Core API (controllers, services, background jobs)
  FoundIt.Shared   → Shared entities, DTOs, enums (no framework dependencies)
  FoundIt.Web      → Blazor Web app (account management UI)
  FoundIt.Finder   → Public finder page (React/Vite — scanned by QR code)
  FoundIt.Api.Tests → Integration tests (Testcontainers PostgreSQL)
```

## Controller Patterns

### ApiControllerBase

All authenticated controllers inherit `ApiControllerBase` (not `ControllerBase` directly):

```csharp
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid AccountId { get; } // reads ClaimTypes.NameIdentifier or sub claim
}
```

- Use `AccountId` directly — no per-controller `GetAccountId()` helper
- Controllers NOT needing identity (public endpoints, some admin read-only) can inherit `ControllerBase`
- Admin controllers use `[Authorize(Roles = "Admin")]` — never plain `[Authorize]`

### Exception handling

Typed exceptions (not magic-string prefixes):

| Exception | When | HTTP result |
|-----------|------|------------|
| `TagConflictException` | Item already has tag / batch already minted | 409 Conflict |
| `InsufficientCreditsException` | Not enough print credits | 400 Bad Request |
| `InvalidOperationException` | General business rule violation | 400 Bad Request |

Both live in `src/FoundIt.Api/Exceptions/`.

### Authorization

Roles defined in `Program.cs`:
- `"User"` — regular account (assigned on register)
- `"Admin"` — internal admin access

Policy shortcuts: `"RequireAdmin"`, `"RequireUser"`

Admin controllers MUST use `[Authorize(Roles = "Admin")]`.

## Background Jobs — Hangfire

WhatsApp notifications use Hangfire (NOT fire-and-forget `Task.Run`):

```csharp
_backgroundJobs.Enqueue<IWhatsAppService>(s => s.SendScanAlertAsync(notification.Id));
```

Hangfire is configured with PostgreSQL storage (`Hangfire.PostgreSql`). The Hangfire dashboard is at `/hangfire` (no auth in dev — do NOT expose in production without protection).

Recurring jobs are registered at startup in `Program.cs` via `RecurringJob.AddOrUpdate`.

## Tag Lifecycle

```
Draft item → CreateAsync/CreateTrialTagAsync → Active item + tag (with QR PNG)
Pre-print tag (Unclaimed) → ClaimPrePrintTagAsync → Active item + tag
Trial tag (90-day) → UpgradeTagAsync → Permanent tag
```

Trial tags: free for first item per account, expire after 90 days (+7 grace).

## Testing

### Infrastructure

Tests use `WebApplicationFactory<Program>` with a Testcontainers PostgreSQL:

```
src/FoundIt.Api.Tests/
  Infrastructure/
    FoundItWebFactory.cs    — starts PostgreSQL container, replaces AppDbContext
    DatabaseCollection.cs   — [CollectionDefinition("Database")] ICollectionFixture
    TestBase.cs             — base class with Factory + unauthenticated Client
    DatabaseInfrastructureTests.cs — migration, schema, stale-DLL checks
  AuthTests.cs, ItemTests.cs, TagTests.cs, etc.
  SecurityTests.cs          — auth boundaries, cross-account isolation, admin 403
```

All test classes use `[Collection("Database")]` to share a single container.

`CreateAuthenticatedClientAsync(email, password)` registers a new account and returns a pre-authenticated `HttpClient`.

### Running tests

```bash
cd src
dotnet test
```

Docker must be running for Testcontainers to start PostgreSQL.

### Key test invariants

- Unauthenticated → 401 on all protected endpoints
- Cross-account item/tag/member access → 404 (not 403 — don't leak existence)
- Admin endpoints with regular user → 403
- Item lists are isolated per account (no cross-account leakage)

## Commands

```bash
# Build
cd src && dotnet build

# Run API
cd src && dotnet run --project FoundIt.Api

# Database migration
cd src && dotnet ef migrations add <Name> --project FoundIt.Api

# Tests
cd src && dotnet test
```

## Configuration

`appsettings.json` has defaults. Override via `appsettings.Development.json` (gitignored for secrets):
- `ConnectionStrings:DefaultConnection` — PostgreSQL
- `Jwt:Key` — must be ≥32 chars in production
- `Hangfire` — uses same PostgreSQL connection
- `WhatsApp` — Cloud API credentials
- `PayFast` — payment gateway

## Rules

- Never use plain `[Authorize]` on admin controllers — always add `Roles = "Admin"`
- Never throw `new InvalidOperationException("CONFLICT:...")` — use `TagConflictException`
- Never use `Task.Run` fire-and-forget for WhatsApp — use `IBackgroundJobClient.Enqueue`
- Every controller endpoint needs try/catch with ILogger on failure paths
- Cross-account lookups must filter by `accountId` and return 404 (not 403) on miss
