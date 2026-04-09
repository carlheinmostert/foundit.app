# Credit System and Cart

**GitHub Issue**: #30 — Feature: Credit system & cart
**Phase**: 5 — Commerce
**Status**: Built

## What It's Meant to Do

Enable users to purchase QR tag credits in bundles and add items to a shopping cart that can contain both credit bundles and print orders. Credits are the currency for activating tags — currently only 5 free credits exist per account with no way to buy more.

## Acceptance Criteria (from issue)

- Buy credits page with bundle selection
- Shopping cart with mixed items (credits and prints)
- Credit balance display and decrement on use
- Reprint detection (reduced price for reprinting an existing tag's label)

## How It Relates to Existing Features

- [[Authentication]] — FreeCreditsRemaining on the Account entity is the current credit mechanism. This feature extends it with purchased credits.
- [[Tags and QR Codes]] — tag creation consumes credits; this feature provides the way to get more
- [[Admin Price Catalogue]] — defines available bundles and pricing
- [[PayFast Payment Integration]] — handles the actual payment transaction
- [[Dashboard]] — the credit bar already shows remaining credits and has "Order QR Tag Credits" link (currently non-functional)
- [[Print Orders and Fulfillment]] — print orders go through the same cart

## Implementation Notes

### Cart Model
- The cart is a **single `Order` entity with `Status = Draft`** — there is no separate cart table or session-based cart.
- `IsInCart` field considered during design but not used; Draft status serves as the "in cart" signal.
- `GetOrCreateCartAsync` on the order service guarantees exactly one Draft order per account at any time. If one exists it is returned; otherwise a new one is created.

### OrderItems
- Each cart line is an `OrderItem` linked to a `PricePoint` from the Admin Price Catalogue.
- Items can be credit bundles or print products — both live as `OrderItem` rows on the same `Order`.
- **EF Core gotcha**: always use `db.OrderItems.Add(item)` to attach a new line to the cart, not `cart.OrderItems.Add(item)`. The latter can cause concurrency/tracking errors when the cart was loaded in a separate DbContext scope.

### Credits Page
- Route: `/credits`
- Displays bundle cards sourced from the Admin Price Catalogue (credit-type PricePoints).
- Each card has an "Add to Cart" button that calls `GetOrCreateCartAsync` then appends an `OrderItem`.
- Navigating to the cart shows all items (prints + bundles) together.

### Cart Badge
- A cart item count badge appears in the main navigation.
- `MainLayout.RefreshCartCountAsync` is called on every navigation event to keep the count current.
- The refresh queries the Draft order's item count for the current account.

### Credits Balance
- Free credits (`FreeCreditsRemaining`) and purchased credits are merged into a single displayed balance.
- On successful payment, purchased credits are added to the account; no separate purchased-credits ledger in MVP.

## Open Questions (resolved)

- **Single balance**: free and purchased credits merged into `FreeCreditsRemaining` for MVP simplicity.
- **Credit expiry**: not implemented; no expiry in MVP.
- **Cart persistence**: server-side (Draft Order entity) — survives browser close/re-open.
- **Currency**: ZAR only for MVP; no multi-currency.
- **Reprint detection**: not implemented in MVP; standard pricing applies to all print orders.
