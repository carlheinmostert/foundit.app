# Print Orders and Fulfillment

**GitHub Issue**: #32 — Feature: Print orders & fulfillment dashboard
**Phase**: 5 — Commerce
**Status**: Partial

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

## Implementation Notes

### What Is Built

#### PrintOrder Creation
- `PrintOrder` records are created by the ITN handler when PayFast posts a `COMPLETE` notification.
- One `PrintOrder` row is created per print `OrderItem` on the paid `Order`.
- Status starts as `Pending` (awaiting admin fulfillment).

#### Order History Page
- Route: `/orders`
- Shows all past orders for the current account with a timeline view of order status.
- Each order displays line items, amounts, and current status.
- Invoice PDF download available per order.

#### Invoice Generation
- Invoices generated automatically on payment completion using **QuestPDF**.
- Invoice PDF includes: Foundly logo, bill-to details, line items with quantities and unit prices, subtotal and total.
- Download link appears on the `/orders` history page.

#### Shipping Address
- Stored on `Account.ShippingAddress` (confirmed during the checkout flow).
- Captured / confirmed via the `/delivery` page using **Google Places autocomplete**.
- The delivery page is step 4 of the 5-step print flow.

#### 5-Step Print Flow
| Step | Route | Description |
|---|---|---|
| 1 | `/qr-designs` | Select QR design(s) to print |
| 2 | `/products` | Choose print product / format |
| 3 | `/order` | Review cart and line items |
| 4 | `/delivery` | Confirm shipping address (Google Places) |
| 5 | `/checkout` | Redirect to PayFast payment |

### What Is NOT Built (Phase 6)

- **Admin fulfillment dashboard**: the queue view, status management (Pending → Printing → Shipped → Delivered), and bulk batch processing are not yet implemented.
- Shipping tracking number entry by admin.
- OrderUpdate notifications to owners on status change.
- 3-5 business day SLA tracking.

## Open Questions (resolved)

- **Shipping address location**: stored on `Account.ShippingAddress`, not on the `Order` entity directly; captured via Google Places on the `/delivery` page.
- **Invoice generation**: automatic via QuestPDF on COMPLETE ITN.
- **Admin dashboard scope**: deferred to Phase 6; will be a section within the existing dashboard, not a separate app.

## Open Questions (still open)

- Shipping tracking: manual entry by admin or carrier API integration?
- Bulk status updates: batch-processing for admin when handling many orders simultaneously.
- Reprint pricing: reprint detection and reduced pricing not yet implemented.
- DESIGN.md FULL-01 through FULL-06 fulfillment requirements: to be addressed in Phase 6 admin dashboard work.
