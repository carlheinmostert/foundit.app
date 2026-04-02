# Print Orders and Fulfillment

**GitHub Issue**: #32 — Feature: Print orders & fulfillment dashboard
**Phase**: 5 — Commerce
**Status**: Planned

## What It's Meant to Do

Handle the end-to-end lifecycle of physical print orders: from cart purchase through production, shipping, and delivery. Provides an admin fulfillment dashboard for operations to manage the print queue, and a user-facing order history view.

## Acceptance Criteria (from issue)

- Print order creation from cart (after successful payment)
- Admin fulfillment dashboard showing order queue
- Status updates through the pipeline: Pending, Printing, Shipped, Delivered
- Owner order history page showing all past and current orders

## How It Relates to Existing Features

- [[PayFast Payment Integration]] — triggers print order creation on successful payment
- [[Credit System and Cart]] — cart contains print order line items
- [[Admin Price Catalogue]] — defines available print products and templates
- [[Print Templates]] — determines the PDF layout for each print order
- [[Tags and QR Codes]] — each print order is for a specific tag's QR code
- [[Notifications]] — OrderUpdate notification type exists but isn't used yet; should notify owners of status changes
- [[Dashboard]] — order history and tracking page (the "Orders" nav link exists but leads nowhere)

## Open Questions

- REQUIREMENTS.md specifies 3-5 business day SLA for South African delivery. How is this tracked and enforced?
- Shipping tracking: is tracking number integration with a carrier API needed, or is it manual entry by admin?
- The PrintOrder entity exists with: OrderItemId, TagId, Format, Status, TrackingNumber, DispatchedAt, DeliveredAt. Is this sufficient or does it need address/shipping fields?
- Where is the shipping address captured? It's not on the Account entity. Does the Order need a shipping address?
- Bulk print batching: if an admin is printing 50 orders, can they batch-process status updates?
- DESIGN.md mentions print asset generation (vector PDFs with bleed/crop marks). Is the PrintAssetService output suitable for production printing, or does the fulfillment partner need a different format?
- Reprint pricing: REQUIREMENTS.md mentions reprints at reduced price. How is reprint detected and priced differently?
- The DESIGN.md specifies FULL-01 through FULL-06 requirements for fulfillment. The admin dashboard needs: order queue, status management, shipping tracking. Should this be a separate admin app or a section of the existing dashboard?
