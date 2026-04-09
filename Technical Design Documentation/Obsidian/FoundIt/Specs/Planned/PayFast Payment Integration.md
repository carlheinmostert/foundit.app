# PayFast Payment Integration

**GitHub Issue**: #31 — Feature: PayFast payment integration
**Phase**: 5 — Commerce
**Status**: Built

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

## Implementation Notes

### Sandbox and Environment
- PayFast sandbox used for local and test development; production credentials swapped via appsettings.
- Credentials (merchant ID, merchant key, passphrase) stored in `appsettings.json` / user secrets — never hardcoded.

### Signature Encoding (PhpUrlEncode)
- PayFast expects PHP-compatible URL encoding: spaces encoded as `+`, all values trimmed before signing.
- A custom `PhpUrlEncode` helper is used instead of standard `Uri.EscapeDataString`, which would encode spaces as `%20`.
- **Field order matters**: the signature is computed over a specific ordered set of fields; omitting or reordering fields produces a verification failure.

### Checkout Flow
- `CheckoutAsync` on the PayFast provider creates a pending order record and returns a dict of POST fields.
- `/payment/redirect` page receives these fields, auto-submits a hidden HTML form to the PayFast hosted payment URL (no JavaScript redirect — a real POST is required).
- Checkout is idempotent: calling it multiple times for the same Draft order returns the same payment reference rather than creating duplicate orders.

### ITN (Instant Transaction Notification)
- PayFast POSTs a webhook to the configured notify URL on payment completion, cancellation, or failure.
- The ITN endpoint reads the raw request body (not model-bound form values) to preserve exact field order for signature re-validation.
- Signature is re-computed server-side and compared to the `signature` field in the ITN payload.
- On `COMPLETE`: order status set to Paid, PrintOrder records created, credits applied to account.
- On `CANCELLED` / `EXPIRED`: order restored to Draft so the user can retry checkout.

### Notify URL and Local Dev
- PayFast requires the notify URL to be publicly reachable; `localhost` is not accepted.
- **ngrok tunnel required for local development**: run `ngrok http 5100` and set `PayFast:NotifyUrl` in user secrets to the ngrok HTTPS URL.
- The notify endpoint is decorated with `[AllowAnonymous]` — PayFast does not authenticate the POST.

### Payment Pages
| Route | Purpose | Auth |
|---|---|---|
| `/payment/redirect` | Auto-submits POST form to PayFast | AllowAnonymous |
| `/payment/success` | Shown after PayFast redirects back on success | AllowAnonymous |
| `/payment/cancel` | Shown after user cancels on PayFast; triggers order restore to Draft | AllowAnonymous |

### Cancel / Expire Flow
- The `/payment/cancel` return URL hits a cancel endpoint that sets the order back to `Draft`.
- This allows the user to return to their cart and attempt checkout again without creating a duplicate order.

## Open Questions (resolved)

- **PayFast first, Yoco later**: PayFast implemented; IPaymentProvider abstraction kept so Yoco can be added.
- **Credentials**: managed via appsettings / user secrets.
- **Webhook security**: signature validation + IP whitelist check implemented in ITN handler.
- **Invoices**: generated automatically via QuestPDF on COMPLETE — see [[Print Orders and Fulfillment]].
- **VAT**: prices displayed inclusive of VAT; no separate checkout-time addition.
- **Apple Pay / Google Pay**: not in scope for MVP; IPaymentProvider interface accommodates future providers.
