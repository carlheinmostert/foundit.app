# Notifications

[TOC](#notifications)

## What It Does
[back to top](#notifications)

Delivers real-time and stored alerts to item owners when their items are scanned or reported found. Notifications appear in the dashboard header bell icon and are pushed to connected clients via WebSocket.

## Who Uses It and When
[back to top](#notifications)

- **Item owners** receive notifications when someone scans or reports one of their items
- **Dashboard users** see a notification count badge on the bell icon in the header
- **Dashboard users** can view notification list, mark individual notifications as read, or mark all as read

## Business Rules and Logic
[back to top](#notifications)

- Four notification types: Scan, Report, OrderUpdate, System (only Scan and Report are currently generated)
- Each notification has: title, body, type, optional data payload (JSON), read/unread flag
- Notifications are created by:
  - A tag scan on the [[Finder Page]] producing "Item scanned: [Item Name]" with optional location
  - A found-item report on the [[Finder Page]] producing "Found report: [Item Name]" with finder name and location
- Real-time delivery via SignalR WebSocket hub — connected [[Dashboard]] clients receive instant push
- Notifications are also persisted to the database for later retrieval
- A background service processes a notification queue (in-memory) — decouples creation from delivery
- Notification list is sorted by creation date, newest first, with configurable limit (default 50)
- Unread count endpoint for the badge display

## Inputs, Outputs, and Validation
[back to top](#notifications)

- **List**: optional limit returns notifications (ID, type, title, body, read flag, creation date, data)
- **Unread count**: returns integer count
- **Mark read**: notification ID marks single notification as read
- **Mark all read**: marks all notifications for the account as read

## Edge Cases and Error States
[back to top](#notifications)

- If the SignalR connection drops, notifications are still persisted — the client will see them on next load
- The in-memory notification queue is not persistent — if the server restarts, queued but unprocessed notifications are lost
- Notification creation failure does not block the [[Finder Page]] from rendering

## Dependencies
[back to top](#notifications)

- [[Finder Page]] — triggers scan and report notifications
- [[Scan Events and Activity]] — notifications are created alongside scan events
- [[Dashboard]] — displays notification bell with count, notification list

## Gaps and Conflicts

- DESIGN.md specifies notification preferences (per-channel opt-in/opt-out stored as JSONB). The Account entity has a NotificationPrefs field but no UI or API endpoint exists to manage preferences.
- DESIGN.md mentions email, SMS, WhatsApp, and push notification channels (phased). Only web notifications via SignalR are implemented.
- SignalR NotificationHub tests are listed as a known gap in TestStrategy.md.
- REQUIREMENTS.md (NOTIF-03) specifies multi-channel notifications. GitHub issues #38 and #43 track email and SMS/WhatsApp as separate future features.
