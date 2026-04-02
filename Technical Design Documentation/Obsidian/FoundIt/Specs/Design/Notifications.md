# Notifications -- Design

## Table of Contents

- [Technical Approach](#technical-approach)
- [Data Model](#data-model)
- [API Contracts](#api-contracts)
- [Real-Time Architecture](#real-time-architecture)
- [Component Structure](#component-structure)
- [Key Decisions and Reasoning](#key-decisions-and-reasoning)
- [Known Tech Debt](#known-tech-debt)

---

## Technical Approach

[Back to top](#table-of-contents)

Notifications combine persistent database storage with real-time push via SignalR. When an event occurs that warrants a notification (a QR tag scan, a found-item report), the system creates a `Notification` record in PostgreSQL and simultaneously pushes a DTO to the owner's connected [[Dashboard]] session through SignalR WebSocket.

The delivery pipeline is decoupled via an in-memory channel queue (`System.Threading.Channels`). A caller that triggers a notification (e.g., the [[Finder Page]] creating a [[Scan Events and Activity|scan event]]) enqueues a `NotificationMessage` record and returns immediately. A `BackgroundService` dequeues messages, resolves the correct `INotificationService` method via a scoped DI container, persists the notification, and pushes the DTO to the user's SignalR group -- all asynchronously.

All notification operations are account-scoped. The authenticated user's account ID is extracted from the JWT `sub`/`NameIdentifier` claim and used as a mandatory filter on every query and mutation.

---

## Data Model

[Back to top](#table-of-contents)

![[Diagrams/notifications-context.svg]]

### Notification Entity

| Field | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| AccountId | Guid | FK to [[Authentication\|Account]], composite index with IsRead |
| Type | NotificationType enum | Required, stored as string conversion |
| Title | string | Required, max 255 |
| Body | string? | Nullable detail text |
| Data | JsonDocument? | JSONB column -- type-specific structured payload (e.g., `{ "tagId": "..." }`) |
| IsRead | bool | Default false, composite index with AccountId |
| CreatedAt | DateTime | Default `CURRENT_TIMESTAMP` |

### NotificationType Enum

`Scan`, `Report`, `OrderUpdate`, `System`

Only **Scan** and **Report** are actively generated. `OrderUpdate` and `System` are defined but no code path creates them.

### NotificationMessage Record (Queue DTO)

| Field | Type | Notes |
|---|---|---|
| Type | string | Lowercased notification type (e.g., "scan", "report") |
| AccountId | Guid | Target account |
| TagId | Guid | The tag that was scanned |
| ItemName | string | Item name for notification title |
| FinderName | string? | Only for Report type |
| LocationText | string? | Only for Report type |
| GeoCity | string? | Only for Scan type |
| GeoCountry | string? | Only for Scan type |

### NotificationDto (API Response)

| Field | Type | Notes |
|---|---|---|
| Id | Guid | |
| Type | string | Lowercased enum name (e.g., "scan") |
| Title | string | |
| Body | string | Empty string fallback for null |
| IsRead | bool | |
| CreatedAt | DateTime | |
| Data | JsonDocument? | |

### UnreadCountDto

| Field | Type |
|---|---|
| Count | int |

### Relationships

- Notification belongs to one [[Authentication|Account]] (many notifications per account)
- Notification references a [[Tags and QR Codes|Tag]] via the Data JSON payload (not a formal FK)
- [[Scan Events and Activity|ScanEvent]] creation is the upstream trigger for Scan and Report notifications (no direct entity relationship -- notifications are created as a side-effect of scan event processing)

---

## API Contracts

[Back to top](#table-of-contents)

### NotificationsController (`v1/notifications`)

All endpoints require authentication. Ownership is enforced via the JWT `sub`/`NameIdentifier` claim mapped to AccountId.

**GET /v1/notifications** -- Query params: `limit` (int, default 50). Returns `NotificationDto[]` sorted by CreatedAt descending (newest first). Uses `AsNoTracking`.

**GET /v1/notifications/unread-count** -- Returns `UnreadCountDto { Count }` representing the number of unread notifications for the authenticated account. The [[Dashboard]] calls this on load and receives incremental updates via SignalR thereafter.

**POST /v1/notifications/{id:guid}/read** -- Marks a single notification as read using `ExecuteUpdateAsync` (bulk-style update, no entity load). Returns 204 No Content.

**POST /v1/notifications/read-all** -- Marks all unread notifications for the authenticated account as read using `ExecuteUpdateAsync`. Returns 204 No Content.

---

## Real-Time Architecture

[Back to top](#table-of-contents)

The real-time delivery pipeline has four components:

**NotificationHub (SignalR)** -- Mapped to `/hubs/notifications`. Requires `[Authorize]`. On connection, each client is added to a SignalR group named by their user ID (extracted from `NameIdentifier` or `sub` claim). All of a user's open browser tabs share the same group. On disconnection, the connection is automatically removed from the group.

**NotificationQueue (singleton)** -- Wraps a `Channel<NotificationMessage>` (unbounded, single-reader). Registered as a singleton via `INotificationQueue`. Any service can call `QueueAsync` to enqueue a `NotificationMessage`. The channel provides backpressure-aware async enqueue/dequeue.

**NotificationBackgroundService (hosted service)** -- Registered as `IHostedService`. Runs a continuous loop that dequeues from `INotificationQueue`, creates a DI scope, resolves `INotificationService`, and dispatches based on `message.Type`:
- `"scan"` calls `CreateScanNotificationAsync`
- `"report"` calls `CreateReportNotificationAsync`
- Unknown types are logged as warnings and discarded

Processing is sequential (single-reader channel) to avoid database contention. Graceful shutdown on cancellation token. Errors are caught and logged without crashing the service.

**NotificationService** -- Scoped service that handles persistence and push. `CreateScanNotificationAsync` and `CreateReportNotificationAsync` each:
1. Build a `Notification` entity with formatted title/body and a `JsonDocument` data payload containing the tagId
2. Persist to PostgreSQL via `_db.Notifications.Add` + `SaveChangesAsync`
3. Map to `NotificationDto`
4. Push via `_hubContext.Clients.Group(accountId.ToString()).SendAsync("ReceiveNotification", dto)`

The SignalR event name is `ReceiveNotification`.

---

## Component Structure

[Back to top](#table-of-contents)

**NotificationsController** -- REST controller at `v1/notifications`. Exposes list, unread-count, mark-read, and mark-all-read endpoints. Extracts AccountId from JWT claims.

**INotificationService / NotificationService** -- Scoped business logic layer. Creates notifications (scan and report variants), manages read state, maps entities to DTOs, and integrates with the SignalR hub context for push delivery. The `MapToDto` method converts enum to lowercase string and falls back `Body` to empty string.

**NotificationHub** -- SignalR hub at `/hubs/notifications`. Handles connection/disconnection events. Groups connections by the authenticated user's ID claim.

**INotificationQueue / NotificationQueue** -- Singleton service wrapping a `Channel<NotificationMessage>`. Provides `QueueAsync` and `DequeueAsync` methods. Unbounded capacity, single-reader configuration.

**NotificationBackgroundService** -- Hosted service that runs for the application lifetime. Dequeues from the channel, creates a DI scope per message, and dispatches to the appropriate `INotificationService` method.

**NotificationConfiguration** -- EF Core `IEntityTypeConfiguration<Notification>`. Maps to `notifications` table. Configures Type as string conversion, Title max-length 255, Data as `jsonb`, CreatedAt default. Creates composite index on `(AccountId, IsRead)`.

**MainLayout.razor** -- Contains the notification bell button in the header nav. Displays `_unreadCount` badge when count > 0. The bell button's click handler is currently a no-op (`@(() => { })`). The `_unreadCount` field is initialised to 0 and is never updated from the API or SignalR in the current implementation.

---

## Key Decisions and Reasoning

[Back to top](#table-of-contents)

**Channel-based queue over ConcurrentQueue.** The implementation uses `System.Threading.Channels.Channel<T>` rather than `ConcurrentQueue`. Channels provide async-aware backpressure and native `ReadAsync`/`WriteAsync` with cancellation token support, which is cleaner for a `BackgroundService` loop than polling a `ConcurrentQueue` with `TryDequeue` and a delay.

**In-memory queue over a message broker.** For MVP scale (single server, low throughput), an in-memory channel is simple, fast, and has no external dependencies. A proper message broker (RabbitMQ, Redis Streams) would be needed for horizontal scaling or guaranteed delivery across restarts. The trade-off is accepted: queued-but-unprocessed notifications are lost on restart.

**SignalR over polling.** SignalR provides instant push delivery without the latency and bandwidth waste of periodic polling. It also handles transport negotiation automatically -- preferring WebSocket, falling back to Server-Sent Events, then long polling. The Blazor Server [[Dashboard]] already maintains a SignalR circuit, so the infrastructure cost is minimal.

**Grouped by user ID, not broadcast.** Notifications are personal. Pushing to a user-specific group ensures that scan notifications for one user's items are never visible to another user, even if message delivery were somehow intercepted.

**Database persistence alongside real-time push.** Notifications are stored in PostgreSQL so they survive server restarts and client disconnects. A user who was offline when a scan happened will see the notification when they next open the [[Dashboard]]. The real-time push is an optimisation for users who are currently online.

**Tag ID in JSON data payload, not a formal FK.** The notification's `Data` column stores `{ "tagId": "..." }` as JSONB rather than having a dedicated TagId foreign key column. This keeps the Notification entity generic -- the same structure can carry different payloads for different notification types (OrderUpdate might carry an orderId, System might carry arbitrary metadata).

**ExecuteUpdateAsync for mark-read operations.** Both `MarkAsReadAsync` and `MarkAllAsReadAsync` use EF Core's `ExecuteUpdateAsync` for bulk-style updates without loading entities into the change tracker. This is efficient for simple flag-flip operations.

---

## Known Tech Debt

[Back to top](#table-of-contents)

> [!review] Claude: Notification queue is never called from production code
> The `INotificationQueue` interface is registered in DI and the `NotificationBackgroundService` dequeues from it, but no controller, service, or event handler in the codebase actually calls `QueueAsync`. The `NotificationService.CreateScanNotificationAsync` and `CreateReportNotificationAsync` methods persist and push directly -- they do not go through the queue. The queue infrastructure exists but is effectively dead code. It appears the intended flow (caller enqueues, background service processes) was partially implemented: the background service dispatches to `NotificationService`, but no upstream caller uses the queue entry point.

> [!review] Claude: Bell icon click handler is a no-op
> The notification bell button in `MainLayout.razor` has `@onclick="@(() => { })"` -- a no-op. There is no notification dropdown, list panel, or navigation on click. The bell renders an SVG icon and an unread count badge, but the badge count (`_unreadCount`) is hardcoded to 0 and never fetched from the API or updated via SignalR.

> [!review] Claude: No SignalR client connection in the Blazor app
> While the API-side `NotificationHub` and push via `IHubContext` are fully implemented, the Blazor Web (`FoundIt.Web`) project contains no `HubConnection` setup, no `ReceiveNotification` event handler, and no code that connects to `/hubs/notifications`. Real-time push notifications are sent to a hub that no client subscribes to.

> [!review] Claude: No notification preferences UI or API
> The `Account` entity has a `NotificationPrefs` JSONB field intended for per-type enable/disable settings, but it is completely unused. No API endpoint reads or writes preferences, no UI exists for managing them, and `NotificationService` does not check preferences before creating notifications. All notification types are always delivered unconditionally.

> [!review] Claude: Only Scan and Report types are generated
> `NotificationType.OrderUpdate` and `NotificationType.System` are defined in the enum but no code path creates notifications of those types. The `NotificationBackgroundService` switch statement only handles `"scan"` and `"report"` -- all other types are logged as warnings and discarded. `OrderUpdate` will be needed when [[Specs/Planned/Credit System and Cart|commerce]] is implemented.

> [!review] Claude: No notification batching or throttling
> If an item is scanned 50 times in a minute (e.g., someone repeatedly scanning the same code), the owner receives 50 individual notifications. A batching strategy (e.g., "your item was scanned 50 times in the last minute") would be better UX for high-frequency scenarios.

> [!review] Claude: No pagination on notification list
> The `GetAllAsync` method uses a hard `Take(limit)` with a default of 50. There is no cursor-based or offset-based pagination. For accounts that accumulate hundreds of notifications over time, there is no way to fetch beyond the most recent 50 without increasing the limit, which would degrade performance.

> [!review] Claude: No delete or archive for notifications
> There is no endpoint to delete individual notifications or archive/clear old ones. Notifications accumulate indefinitely. Over time, the `notifications` table will grow unboundedly per account.

> [!question] Claude: Should notification creation be transactional with scan event creation?
> Currently, the [[Scan Events and Activity|ScanEventService]] creates a scan event, and notification creation is a separate, independent operation (either direct or via the queue). If the notification write fails, the scan event is still persisted. This is likely the correct behaviour (scan data is more important than the alert), but it means notifications can silently fail without the user knowing a scan occurred unless they check the scan events list.
