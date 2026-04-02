# Bulk Operations

**GitHub Issue**: #39 — Feature: Bulk operations
**Phase**: Phase 2+
**Status**: Planned

## What It's Meant to Do

Enable batch actions on multiple items at once from the [[Dashboard]], reducing repetitive work for families with many items.

## Acceptance Criteria (from issue)

- Bulk status change (mark multiple items as lost/found)
- Bulk print order (order prints for multiple items at once)
- Bulk category assignment

## How It Relates to Existing Features

- [[Items]] — status changes and category assignment already work for individual items
- [[Dashboard]] — the item grid would need a multi-select mode (checkboxes on cards)
- [[Print Orders and Fulfillment]] — bulk print ordering feeds into the fulfillment pipeline
- [[Categories]] — bulk category assignment extends the existing category system
- Bulk item creation already exists via the BulkAddPanel component and /v1/items/bulk endpoint

## Open Questions

- UI pattern: checkboxes on item cards, or a "select mode" toggle?
- Should bulk operations have their own confirmation dialog?
- Bulk lost: should all items get the same reward, or should reward be per-item?
- API design: individual calls per item, or a new bulk endpoint?
- Maximum items per bulk operation?
