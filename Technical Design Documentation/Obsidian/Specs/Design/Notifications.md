# Notifications — Design

[Back to Design Specs](.)

---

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

Notifications combine persistent database storage with real-time push via SignalR. When an event occurs that warrants a notification (a QR scan, a found-item report, an order update), the system creates a notification record in the database and simultaneously pushes it to the user's connected [[Dashboard]] session.

A background service (IHostedService) processes an in-memory queue, decoupling notification creation from delivery. The caller that triggers a notification (e.g., the [[Finder Page]] creating a scan event) enqueues the notification and returns immediately. The background service handles persistence and push delivery asynchronously.

---

## Data Model

[Back to top](#table-of-contents)

**Notification** entity:

- Id — Guid, primary key
- AccountId — Guid, foreign key to Account
- Type — enum: Scan, Report, OrderUpdate, System
- Title — string, short summary (e.g., "New scan on Backpack")
- Body — string, detail text (e.g., "Someone scanned your item at 14:32")
- Data — JsonDocument, nullable, structured payload for type-specific data (e.g., item ID, scan event ID). Stored as JSONB in PostgreSQL.
- IsRead — bool, default false
- CreatedAt — DateTime

**Relationships:**

- A Notification belongs to one Account

---

## API Contracts

[Back to top](#table-of-contents)

**GET /v1/notifications** — Returns notifications for the authenticated account, sorted by CreatedAt descending (newest first). Accepts an optional "limit" query parameter (default 50) to cap the result count.

**GET /v1/notifications/unread-count** — Returns an integer representing the number of unread notifications for the authenticated account. The [[Dashboard]] calls this on load and receives updates via SignalR thereafter.

**POST /v1/notifications/{id}/read** — Marks a single notification as read. Returns 204 No Content.

**POST /v1/notifications/read-all** — Marks all notifications for the authenticated account as read. Returns 204 No Content.

---

## Real-Time Architecture

[Back to top](#table-of-contents)

The real-time delivery pipeline has four components:

**NotificationHub (SignalR)** — A SignalR hub that authenticated [[Dashboard]] clients connect to. On connection, each client is added to a group named by their user ID. This means all of a user's open browser tabs receive the same push. On disconnection, SignalR automatically removes the connection from the group.

**NotificationQueue (singleton)** — A thread-safe in-memory ConcurrentQueue registered as a singleton in dependency injection. Any service can enqueue a notification object. The queue holds notifications temporarily between creation and processing.

**NotificationBackgroundService (hosted service)** — A long-running IHostedService that continuously monitors the NotificationQueue. When an item appears in the queue, the service persists it to the database and then broadcasts it to the user's SignalR group. Processing is sequential to avoid database contention.

**Dashboard integration** — The [[Dashboard]] header contains a notification bell with an unread count badge. When a push arrives via SignalR, the badge count increments and the notification appears in the dropdown without requiring a page reload. Clicking a notification navigates to the relevant item in the [[Dashboard]].

---

## Component Structure

[Back to top](#table-of-contents)

**NotificationsController** — REST controller exposing the list, unread-count, mark-read, and mark-all-read endpoints.

**NotificationService** — Creates notification objects, manages read state, and integrates with the SignalR hub context and the notification queue. Other services (e.g., the [[Finder Page]] scan event handler) call NotificationService to trigger notifications.

**NotificationHub** — SignalR hub handling connection and disconnection events. Groups connections by the authenticated user's ID claim.

**NotificationQueue** — Singleton service wrapping a ConcurrentQueue. Provides Enqueue and TryDequeue methods.

**NotificationBackgroundService** — Hosted service that runs for the lifetime of the application. Polls the queue, persists notifications to PostgreSQL, and pushes via the hub.

---

## Key Decisions and Reasoning

[Back to top](#table-of-contents)

**In-memory queue over a message broker.** For MVP scale (single server, low throughput), an in-memory ConcurrentQueue is simple, fast, and has no external dependencies. A proper message broker like RabbitMQ or Redis Streams would be needed for horizontal scaling (multiple server instances) or guaranteed delivery (surviving server restarts). The trade-off is accepted: queued-but-unprocessed notifications are lost on restart.

**SignalR over polling.** SignalR provides instant push delivery without the latency and bandwidth waste of periodic polling. It also handles transport negotiation automatically — preferring WebSocket, falling back to Server-Sent Events, then long polling if necessary. This is important because the [[Dashboard]] already maintains a Blazor Server SignalR circuit, so the infrastructure is already present.

**Grouped by user ID, not broadcast.** Notifications are personal. Pushing to a user-specific group ensures that scan notifications for one user's items are never visible to another user, even if SignalR message delivery were somehow intercepted.

**Database persistence alongside real-time push.** Notifications are stored in PostgreSQL so they survive server restarts and client disconnects. A user who was offline when a scan happened will see the notification when they next open the [[Dashboard]]. The real-time push is an enhancement for users who happen to be online.

---

## Known Tech Debt

[Back to top](#table-of-contents)

- In-memory queue means any notifications queued but not yet processed are lost if the server restarts. For MVP this is acceptable because the [[Scan Events and Activity|scan event]] is persisted synchronously on the [[Finder Page]] — only the push notification is lost, not the underlying data.
- No notification preferences UI or API exists. The Account entity has a NotificationPrefs JSONB field intended for per-type enable/disable settings, but it is unused. All notification types are always delivered.
- Only Scan and Report notification types are actively generated. The OrderUpdate and System types are defined in the enum but no code path creates them. OrderUpdate will be needed when [[Credits and Billing]] commerce is implemented.
- No notification batching or throttling. If an item is scanned 50 times in a minute (e.g., someone repeatedly scanning the same code), the owner receives 50 individual notifications. A batching strategy (e.g., "your item was scanned 50 times in the last minute") would be better for high-frequency scenarios.
- The SignalR hub has no automated tests. Connection handling, group membership, and push delivery are untested.
