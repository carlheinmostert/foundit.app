# PayFast Payment Integration

**GitHub Issue**: #31 — Feature: PayFast payment integration
**Phase**: 5 — Commerce
**Status**: Planned

## What It's Meant to Do

Integrate with PayFast (South African payment gateway) to process payments for credit bundles and print orders. Implements a checkout flow with redirect to PayFast, webhook-based payment verification, and order status tracking.

## Acceptance Criteria (from issue)

- IPaymentProvider interface (abstraction for swapping providers)
- PayFast provider implementation (test mode + production)
- Checkout flow with redirect to PayFast hosted payment page
- Webhook endpoint for payment verification (PayFast ITN — Instant Transaction Notification)
- Order status page showing payment and fulfillment status

## How It Relates to Existing Features

- [[Credit System and Cart]] — provides the cart contents that become an order
- [[Admin Price Catalogue]] — provides the pricing for line items
- [[Print Orders and Fulfillment]] — successful payment triggers print order creation
- [[Tags and QR Codes]] — successful credit purchase adds credits to the account
- [[Dashboard]] — order status page and order history

## Open Questions

- DESIGN.md also mentions Yoco as an alternative South African payment provider. Should both be implemented, or PayFast first?
- Payment abstraction: the IPaymentProvider interface is specified — what methods does it need? (CreatePayment, VerifyPayment, RefundPayment?)
- PayFast sandbox vs production: how are credentials managed? Environment variables, appsettings, or a secrets manager?
- Webhook security: PayFast ITN requires IP whitelist verification and signature validation. How is this configured?
- What happens if a payment webhook is received but the order can't be found? Retry logic?
- Refund flow: is it automated or admin-initiated?
- DESIGN.md mentions Apple Pay and Google Pay as future additions — should the abstraction accommodate these from the start?
- The Invoice entity exists in the database — should invoices be generated automatically on successful payment?
- VAT calculation: South Africa requires 15% VAT. Should it be included in displayed prices or added at checkout?
