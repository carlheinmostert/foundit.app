# Scan Events and Activity

[TOC](#scan-events-and-activity)

## What It Does
[back to top](#scan-events-and-activity)

Tracks every interaction between finders and tagged items. Each QR code scan and each found-item report creates a scan event. These events form the activity feed visible to item owners on the [[Dashboard]], showing when, where, and by whom their items were scanned or reported.

## Who Uses It and When
[back to top](#scan-events-and-activity)

- **Finders** implicitly create scan events by viewing the [[Finder Page]] (type: Scan) or submitting a report (type: Report)
- **Item owners** view the activity feed in the [[Dashboard]] item detail modal
- **Item owners** see unread indicators on item cards and can mark events as read
- **The system** creates [[Notifications]] based on scan events

## Business Rules and Logic
[back to top](#scan-events-and-activity)

- Two event types:
  - **Scan**: created when someone loads the finder page for an item (passive — just viewing)
  - **Report**: created when someone submits the found-item form (active — providing information)
- Each event records: timestamp, IP address, event type
- Report events additionally capture: location text, finder name, finder contact, finder photo URL, GPS coordinates (latitude/longitude), message
- Events have a read/unread flag — new events are unread by default
- Events can be marked as read individually (per item — marks ALL events for that item as read)
- The activity feed displays events chronologically with visual distinction:
  - Scans: eye icon, grey styling
  - Reports: message icon, green/lime styling, shows location and finder details
- Unread events show a green border and dot indicator
- Items with unread events appear in the "Attention" filter on the [[Dashboard]]

## Inputs, Outputs, and Validation
[back to top](#scan-events-and-activity)

- **List by item**: returns all scan events for an item (via its tag), ordered by creation date
- **List by tag**: returns all scan events for a tag directly
- **Mark read**: marks all events for an item as read, returns 204
- **Unread count**: returns count of unread events for an item

## Edge Cases and Error States
[back to top](#scan-events-and-activity)

- Items without tags have no scan events (tags are the anchor for events)
- Scan event creation on the finder page is non-blocking — if it fails, the page still renders
- IP addresses are stored but not currently used for geolocation lookup (see [[Finder Page]] gaps)

## Dependencies
[back to top](#scan-events-and-activity)

- [[Finder Page]] — creates scan and report events
- [[Tags and QR Codes]] — events are linked to tags (not directly to items)
- [[Dashboard]] — activity feed and unread indicators
- [[Notifications]] — scan events trigger notifications
- [[Items]] — "Attention" filter uses unread event count

## Gaps and Conflicts

- DESIGN.md specifies IP addresses should be discarded after 90 days. No retention/purge job exists in the code.
- DESIGN.md mentions IP-based geolocation (city/country from IP). Code stores IP but does not resolve it — geo fields are only populated from client-side GPS on report submissions.
- Scan event tests are listed as a known gap in TestStrategy.md.
- REQUIREMENTS.md (NOTIF-01) specifies scan event logging includes "timestamp, IP-based geolocation." The IP-to-geo lookup is not implemented.
