# MCP Analytics Interface

**GitHub Issue**: #41 — Feature: MCP analytics interface
**Phase**: Phase 2+
**Status**: Planned

## What It's Meant to Do

Expose read-only data through an MCP (Model Context Protocol) interface, allowing AI tools like Claude to query item activity, scan summaries, account data, and order history. This is designed to be the primary analytics tool — no traditional analytics dashboard is planned.

## Acceptance Criteria (from issue)

- MCP tools for item activity queries
- Scan summary by date range
- Account summary dashboard data

## Design Intent (from DESIGN.md)

Seven MCP tools are specified:

- list_items: query items with filters
- get_item_activity: scan events for a specific item
- get_scan_summary: aggregate scan data by date range
- list_orders: order history
- list_notifications: notification history
- get_account_summary: account overview (items, credits, activity stats)
- list_family_members: family member list with item counts

All tools are read-only — no writes through MCP.

## How It Relates to Existing Features

- [[Items]], [[Scan Events and Activity]], [[Notifications]], [[Family Members]] — all provide data that MCP tools would query
- [[Credit System and Cart]], [[Print Orders and Fulfillment]] — order data for MCP queries
- The official C# MCP SDK is available from Microsoft/Anthropic

## Open Questions

- Authentication: how does MCP authenticate? Per-user tokens, or a special MCP API key?
- Should MCP tools be deployed as a separate endpoint or integrated into the existing API?
- Privacy: should MCP tools have the same data access scope as the authenticated user, or is it admin-only?
- Real-time: can MCP subscribe to scan events, or is it purely request-response?
