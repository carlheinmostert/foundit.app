# FoundIt — Developer Guide

## Project Overview

FoundIt is a lost-and-found tag platform. Physical QR tags are printed, linked to items, and scanned by finders to connect the finder with the owner. Built with ASP.NET Core 10 Web API, Blazor, PostgreSQL, Hangfire, and SignalR.

**Repo:** carlheinmostert/foundit.app
**Solution:** `src/FoundIt.slnx`

## Architecture

```
src/FoundIt.Api          → Web API (controllers, services, EF Core, Hangfire jobs)
src/FoundIt.Api.Tests    → Integration tests (Testcontainers Postgres)
src/FoundIt.Shared       → DTOs, entities, enums shared between Api and Finder
src/FoundIt.Finder       → Razor Pages app shown to the public finder
```

## Controller Convention: `ApiControllerBase`

All authenticated controllers inherit from `ApiControllerBase` (not `ControllerBase` directly).

```csharp
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid AccountId { get; }  // parsed from JWT claim, non-nullable
}
```

**Rules:**
- All routes carrying `[Authorize]` use `AccountId` — never parse the claim inline.
- Do **not** add `if (accountId is null) return Unauthorized()` checks after `[Authorize]`; the JWT middleware guarantees the claim is present.
- `[AllowAnonymous]` endpoints must **not** use `AccountId` (it will throw if the user is unauthenticated).

```csharp
// Good
[Authorize]
public async Task<IActionResult> GetAll()
{
    var items = await _itemService.GetAllAsync(AccountId, filter);
    return Ok(items);
}

// Bad — redundant null check behind [Authorize], leaked duplication
private Guid? GetAccountId() { ... }
if (accountId is null) return Unauthorized();
```

## Error Handling Rules

- **Never** use empty `catch { }` or `catch (Exception) { }` blocks that silently swallow errors.
- Always log with at least `LogWarning` when an exception is caught and execution continues.
- Use `catch (JsonException)` (not bare `catch`) when catching JSON parse failures.
- Services throw typed exceptions; controllers catch by type. Do **not** use magic-string prefixes (`CONFLICT:`, `NOCREDITS:`) in exception messages.

```csharp
// Good — observable
catch (Exception ex)
{
    _logger.LogWarning(ex, "Tag creation failed for item {ItemId}", item.Id);
}

// Bad — silent
catch (Exception) { }
```

## Fire-and-Forget WhatsApp Pattern

`NotificationService` dispatches WhatsApp alerts in a new DI scope so the scoped `DbContext` does not outlive the request:

```csharp
private void FireAndForgetWhatsApp(Guid notificationId, Func<IWhatsAppService, Task> alertAction, string alertType)
{
    _ = Task.Run(async () =>
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var whatsApp = scope.ServiceProvider.GetRequiredService<IWhatsAppService>();
        try { await alertAction(whatsApp); }
        catch (Exception ex) { _logger.LogError(ex, "WhatsApp {AlertType} alert failed for notification {Id}", alertType, notificationId); }
    });
}
```

Call it as: `FireAndForgetWhatsApp(notification.Id, w => w.SendScanAlertAsync(notification.Id), "scan");`

Do **not** inline this pattern — use the helper.

## Testing

**Location:** `src/FoundIt.Api.Tests/`

Integration tests use `FoundItWebFactory` (WebApplicationFactory + Testcontainers Postgres). All tests requiring a database extend the shared `[Collection("Database")]` collection to share the Postgres container.

```bash
# Requires Docker running
dotnet test src/FoundIt.slnx
```

**Test suites:** Auth, Items, Tags, Categories, FamilyMembers, DatabaseInfrastructure.

All test helper methods live in `FoundItWebFactory.CreateAuthenticatedClientAsync()`.

## Commands

```bash
# Build
dotnet build src/FoundIt.slnx

# Run API (with Docker Compose)
cd src && docker compose up -d

# EF Migration
dotnet ef migrations add MigrationName --project src/FoundIt.Api

# Run tests (Docker required)
dotnet test src/FoundIt.slnx
```

## Rules

- All authenticated controllers inherit `ApiControllerBase`; use `AccountId`, never parse claims inline
- Never add unreachable null checks after `[Authorize]`
- Every catch block that allows execution to continue must call `_logger.LogWarning` or `_logger.LogError`
- Use the `FireAndForgetWhatsApp` helper in `NotificationService` for all WhatsApp alerts — do not duplicate the Task.Run/scope pattern
- Never commit secrets or connection strings; use environment variables or `appsettings.Development.json` (gitignored)
