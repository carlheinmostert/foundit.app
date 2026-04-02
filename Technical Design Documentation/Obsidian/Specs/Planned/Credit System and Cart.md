# Credit System and Cart

**GitHub Issue**: #30 — Feature: Credit system & cart
**Phase**: 5 — Commerce
**Status**: Planned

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

## Open Questions

- Should purchased credits be tracked separately from free credits, or merged into a single balance?
- Is there a maximum credit balance?
- Do credits expire?
- What happens to unused credits if an account is deleted?
- Reprint detection: how is "reprint" defined? Same tag + same template = reprint? Or any print for a tag that has been printed before?
- DESIGN.md specifies Order/OrderItem entities for this. Should the cart be server-side (persisted) or client-side (session/local storage)?
- Multi-currency: the design specifies ZAR as primary with display formatting. Should the cart support multiple currencies or is everything converted to ZAR?
