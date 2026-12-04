# foundit.app — Developer Guide

## Project Overview

foundit.app is a lost-and-found tag platform. Users register items, claim QR tags, and are notified when a finder scans a tag. Built with ASP.NET Core (.NET 10) API, Blazor (FoundIt.Web), a separate Finder app (FoundIt.Finder), and PostgreSQL.

**Repo:** carlheinmostert/foundit.app
**Solution:** `src/FoundIt.slnx`

## Architecture

```
FoundIt.Api      → ASP.NET Core Web API (items, tags, notifications, orders, payments, …)
FoundIt.Finder   → Public scanner app (no auth — resolves QR codes, records scan events)
FoundIt.Web      → Authenticated owner dashboard (Blazor)
FoundIt.Shared   → DTOs, entity definitions shared across projects
FoundIt.Api.Tests → Integration test suite (xUnit + Testcontainers + FluentAssertions)
```

## Controller Conventions

### `BaseAuthController`

All authenticated controllers extend `BaseAuthController` (not `ControllerBase`):

```csharp
public abstract class BaseAuthController : ControllerBase
{
    protected Guid GetAccountId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(userId, out var id))
            throw new InvalidOperationException("Authenticated request is missing a valid account ID claim.");
        return id;
    }
}
```

- Returns a non-nullable `Guid` — safe because all routes are guarded by `[Authorize]`
- **Never** copy-paste a private `GetAccountId()` into a controller — extend the base class
- Located at `src/FoundIt.Api/Controllers/BaseAuthController.cs`

### Adding a New Authenticated Controller

```csharp
[ApiController]
[Authorize]
[Route("v1/my-resource")]
public sealed class MyResourceController : BaseAuthController
{
    // use GetAccountId() — no null check needed
}
```

## Error Handling Rules

- Never swallow exceptions with an empty `catch {}` block — log with `ILogger`
- Never return `ex.Message` in API responses — it leaks internals; use a generic message
- Fire-and-forget background work must always catch and log inside the `Task.Run` lambda
- Use `NotificationService.FireAndForgetWhatsApp` (private helper) for WhatsApp alerts — do not duplicate the `Task.Run` pattern

## Notification & WhatsApp

`NotificationService` fires WhatsApp alerts as fire-and-forget using a new `IServiceScope` (to avoid a scoped DbContext outliving the request). The helper is:

```csharp
private void FireAndForgetWhatsApp(Guid notificationId, Func<IWhatsAppService, Task> sendAlert, string context)
```

Pass the WhatsApp method as a delegate: `wa => wa.SendScanAlertAsync(notification.Id)`.

## Integration Tests

Tests live in `src/FoundIt.Api.Tests/`. They use Testcontainers to spin up a real PostgreSQL instance.

```bash
# Run all integration tests (requires Docker)
dotnet test src/FoundIt.Api.Tests

# Run with coverage
dotnet test src/FoundIt.Api.Tests --collect:"XPlat Code Coverage"
```

Covered areas:
- `AuthTests` — JWT auth flows
- `ItemTests` — CRUD, ownership isolation
- `CategoryTests` — category management
- `TagTests` — tag claiming and lookup
- `FamilyMemberTests` — family member management
- `DatabaseInfrastructureTests` — schema smoke tests

## Commands

```bash
# Build
dotnet build src/FoundIt.slnx

# Run API locally (with Postgres via Docker)
cd src && docker compose up postgres -d
dotnet run --project src/FoundIt.Api

# EF Migration
dotnet ef migrations add MigrationName --project src/FoundIt.Api --startup-project src/FoundIt.Api

# Health check
curl http://localhost:5000/health
```

## Configuration

- `appsettings.Development.json` (gitignored)
- `FinderBaseUrl` — base URL for QR code generation (default `https://foundthat.app`)
- Hangfire background jobs for print-media generation

## Rules

- All authenticated controllers must extend `BaseAuthController`
- Never null-check `GetAccountId()` — it throws on misconfigured auth, which is a programming error
- Every `catch {}` must `_logger.LogWarning` or `_logger.LogError` before rethrowing or recovering
- Fire-and-forget `Task.Run` blocks must always catch and log — naked `_ = Task.Run(...)` is forbidden
- `NotificationService.FireAndForgetWhatsApp` is the canonical pattern for async WhatsApp delivery
- CI uses Testcontainers; a Docker teardown `AggregateException` can fail the run even when all tests pass — re-trigger if CI fails with no test-level errors
