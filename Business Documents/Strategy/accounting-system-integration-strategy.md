# Accounting System Selection & Integration Strategy

**Created:** 13 April 2026
**Status:** Decision made
**Goal:** Select a cloud accounting system for invoicing and bookkeeping, integrated with FoundIt via API, with MCP access for AI-assisted financial analysis.

---

## Table of Contents

- [Decision Summary](#decision-summary)
- [Requirements](#requirements)
- [Systems Evaluated](#systems-evaluated)
- [Comparison Matrix](#comparison-matrix)
- [Why Xero](#why-xero)
- [Why Not the Others](#why-not-the-others)
- [Integration Architecture](#integration-architecture)
- [What Gets Mirrored (and What Doesn't)](#what-gets-mirrored-and-what-doesnt)
- [Refund Handling](#refund-handling)
- [MCP Access for Financial Analysis](#mcp-access-for-financial-analysis)
- [Budget Alternative](#budget-alternative)
- [Open Questions](#open-questions)

---

## Decision Summary

**Selected system: Xero**

Xero is the primary recommendation based on its combination of an official MCP server (50+ tools), a mature .NET SDK on NuGet, native PayFast integration, Yoco auto-reconciliation, and appropriate South African VAT/ZAR support.

The accounting system serves as the **book of record for finances only**. FoundIt remains the book of record for operations (orders, fulfilment, print credits). Only paid invoices are mirrored into Xero — the accounting system never sits in the payment critical path.

[Back to top](#table-of-contents)

---

## Requirements

Ranked by priority:

| # | Requirement | Type |
|---|---|---|
| 1 | MCP server so Claude can query company finances | Hard |
| 2 | REST API / .NET SDK for programmatic invoice creation from FoundIt.Api | Hard |
| 3 | Cloud / online | Hard |
| 4 | South African VAT (15%), ZAR currency, SARS compliance | Hard |
| 5 | Affordable for a small startup | Should have |
| 6 | PayFast and/or Yoco integration | Should have |
| 7 | Inventory / stock tracking for sticker sheets and BOPP material | Nice to have |

[Back to top](#table-of-contents)

---

## Systems Evaluated

Six cloud accounting platforms were assessed:

1. **Xero** — Global cloud accounting, strong SA presence
2. **QuickBooks Online** — Intuit's platform, comprehensive API
3. **Zoho Books** — Budget-friendly, SA edition available
4. **Sage Business Cloud Accounting** — Dominant SA market player (formerly Sage One)
5. **FreshBooks** — Freelancer-focused, North American origin
6. **Wave** — Free accounting tool (eliminated — exited Africa in Dec 2020)

[Back to top](#table-of-contents)

---

## Comparison Matrix

| Criterion | **Xero** | **QuickBooks Online** | **Zoho Books** | **Sage Cloud** | **FreshBooks** |
|---|---|---|---|---|---|
| **MCP Server** | Official (XeroAPI GitHub, 50+ tools) | Official (Intuit, 143 tools) | Official page + community repos | Community only, read-only | Community only |
| **.NET SDK** | NuGet, .NET Standard 2.0 | Official, .NET Core 2.1+ | No SDK (REST via HttpClient) | Sample project only | None |
| **SA VAT/SARS** | Excellent | Good | Good (SA edition, VAT 201) | Best (direct SARS filing) | Basic |
| **PayFast** | Native "Click to Pay" on invoices | Third-party connector | Native integration | Limited | None |
| **Yoco** | Auto-reconciliation daily | Via Amaka partner | Not supported | Supported | None |
| **ZAR Pricing** | ~R275-R550/mo | ~R365-R491/mo | Free (<R1M rev), else R99/mo | R220-R400/mo | USD only |
| **Inventory** | Basic | Yes (Plus plan) | Yes (Professional) | Basic | Limited |

[Back to top](#table-of-contents)

---

## Why Xero

1. **MCP server ready to go.** The XeroAPI GitHub org maintains a server with 50+ tools covering invoices, contacts, payments, P&L, balance sheet, aged receivables, and payroll. Queryable directly from Claude.

2. **Mature .NET SDK.** `Xero.NetStandard.OAuth2` on NuGet, .NET Standard 2.0 compatible. Full CRUD on invoices, contacts, and payments, plus webhook support for real-time notifications.

3. **Native PayFast integration.** Invoices can include a "Pay Now" button supporting 18+ payment methods with auto-reconciliation.

4. **Yoco auto-reconciliation.** Daily sync of Yoco transactions into Xero — relevant if FoundIt ever takes in-person payments at markets or events.

5. **SA-appropriate.** ZAR pricing, 15% VAT pre-configured, growing South African accountant adoption.

[Back to top](#table-of-contents)

---

## Why Not the Others

**QuickBooks Online** — Strongest MCP server (143 tools), but pricier, PayFast requires a third-party connector, and SA accountants overwhelmingly prefer Sage or Xero. The MCP advantage doesn't outweigh the practical friction.

**Zoho Books** — Best value (free under R1M revenue), but no .NET SDK, no Yoco support, and MCP servers are community-maintained. Viable as a budget alternative (see below).

**Sage Business Cloud** — The SA market leader with the best SARS integration (direct VAT 201 submission). However, no official MCP server exists (only a community read-only one), the API has a 5,000 req/day limit, and there is no proper .NET SDK. The MCP hard requirement eliminates it.

**FreshBooks** — No ZAR pricing (billed in USD), no SA edition, no .NET SDK, no official MCP server. Designed for US/Canadian freelancers. Poor fit.

**Wave** — Exited all markets outside North America in December 2020. Cannot sign up from South Africa.

[Back to top](#table-of-contents)

---

## Integration Architecture

The accounting system is **not** in the payment critical path. FoundIt owns the order lifecycle and payment flow. Xero receives a record of completed financial transactions after the fact.

```
PAYMENT FLOW (synchronous, Xero not involved):

  Customer places order in FoundIt
    --> FoundIt.Api creates internal Invoice entity
      --> PayFast payment initiated
        --> PayFast IPN callback confirms payment
          --> FoundIt.Api marks invoice as paid

LEDGER SYNC (asynchronous background job):

  FoundIt.Api (invoice marked paid)
    --> Background job / queue picks up event
      --> Xero .NET SDK creates invoice in Xero (pre-marked as paid)
        --> XeroInvoiceId stored on FoundIt Invoice entity
          --> Correlation complete

FINANCIAL ANALYSIS (on demand):

  Claude Desktop / Claude Code
    --> Xero MCP Server
      --> "Show me this month's revenue"
      --> "List unpaid invoices"
      --> "What's our margin on sticker packs?"
```

### Key Design Decisions

- **Async sync only.** A background job mirrors paid invoices to Xero. If Xero is down, customers are unaffected — the job retries later.
- **Paid invoices only.** Every invoice that lands in Xero represents money received. No draft, pending, or abandoned invoices clutter the books.
- **Correlation ID.** The FoundIt `Invoice` entity stores a `XeroInvoiceId` field linking it to the Xero record for traceability and reconciliation.
- **No operational mirroring.** Orders, fulfilment status, shipping, and print credits are not synced to Xero. The accounting system reflects money in and money out — nothing more.

[Back to top](#table-of-contents)

---

## What Gets Mirrored (and What Doesn't)

| Data | Mirrored to Xero? | Reason |
|---|---|---|
| Paid invoices | Yes | Core bookkeeping |
| Refunds / credit notes | Yes | Financial accuracy |
| Customer contact (name, email) | Yes | Required on invoice |
| Courier expense (Bob Go) | Future | Track as expense per shipment via API |
| Orders (draft, pending) | No | Operational, not financial |
| Fulfilment / shipping status | No | Bob Go owns this |
| Abandoned carts | No | Not a financial event |
| Print credits / internal balances | No | Internal system concept |
| Inventory (BOPP sheets, stickers) | No (initially) | FoundIt DB tracks stock; Xero inventory is too basic |

[Back to top](#table-of-contents)

---

## Refund Handling

When a refund is issued in FoundIt, the async job must also create a **credit note** in Xero against the original invoice. This ensures the books stay accurate without manual intervention.

Two events the background job handles:
1. `InvoicePaid` --> Create Xero invoice (marked as paid)
2. `RefundIssued` --> Create Xero credit note linked to the original Xero invoice

Plan for this from the start to avoid reconciliation headaches.

[Back to top](#table-of-contents)

---

## MCP Access for Financial Analysis

The Xero MCP server (maintained under the XeroAPI GitHub org) exposes 50+ tools including:

- List and search invoices
- Profit & Loss reports
- Balance sheet
- Aged receivables / payables
- Contact management
- Payment records

This allows querying FoundIt's financial position directly through Claude without logging into the Xero dashboard.

**Repository:** `github.com/XeroAPI/xero-mcp-server`

[Back to top](#table-of-contents)

---

## Budget Alternative

If minimising cost is the priority during early revenue stages:

**Zoho Books** offers a genuine free plan for businesses under R1M annual revenue, with paid plans from R99/mo. The REST API is clean (call via `HttpClient` from .NET), PayFast integrates natively, and community MCP servers exist.

Trade-offs vs Xero:
- No official .NET SDK (more manual HTTP work)
- No Yoco support
- MCP servers are community-grade, not officially maintained
- Weaker SA accountant adoption

A viable path: start on Zoho Books free, migrate to Xero when revenue or complexity warrants it.

[Back to top](#table-of-contents)

---

## Open Questions

1. **Accountant preference.** SA accountants heavily favour Sage. If Carl and Anya engage an accountant, confirm they are comfortable with Xero before committing.

2. **VAT registration timing.** The compulsory threshold is R2.3M from April 2026. FoundIt may not need to register immediately. Consult a tax advisor on whether voluntary registration is worthwhile (input VAT recovery on equipment like the L6570 printer could be beneficial).

3. **Xero plan tier.** The Standard plan (~R275/mo) should suffice initially. Multi-currency support (for future international sales) requires a higher tier.

4. **Bob Go cost tracking.** No accounting system has native Bob Go integration. Courier costs can be pushed as expenses to Xero via API when Bob Go dispatches a shipment — implement this after the core invoice sync is stable.

5. **Inventory depth.** Xero's stock tracking is basic. FoundIt's database should own BOPP sheet and sticker stock management natively, pushing only cost-of-goods-sold to Xero per order.

[Back to top](#table-of-contents)
