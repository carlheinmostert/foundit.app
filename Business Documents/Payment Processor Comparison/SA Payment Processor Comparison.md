# South African Payment Processor Comparison

**Date:** 2026-04-07
**Context:** FoundIt — QR-based lost-and-found system selling physical printed products (stickers, labels, tags) priced in ZAR (R15-R65), targeting South African parents. .NET 10 backend.

---

## Summary Comparison

### Cost at FoundIt Price Points

| Processor | Fee Structure | Cost on R40 | Effective % | Cost on R65 | Effective % |
|-----------|-------------|-------------|-------------|-------------|-------------|
| **Ozow** | 1.5-2% flat | R0.80 | **2.0%** | R1.30 | **2.0%** |
| **Yoco** | 2.95% flat | R1.18 | **2.95%** | R1.92 | **2.95%** |
| **Peach Payments** | 2.85% + R0.99 | R2.13 | **5.3%** | R2.84 | **4.4%** |
| **Paystack** | 2.9% + R1 | R2.16 | **5.4%** | R2.89 | **4.4%** |
| **PayFast** | 3.2% + R2 | R3.28 | **8.2%** | R4.08 | **6.3%** |
| **PayGate** | 3.5% flat | R1.40 | **3.5%** | R2.28 | **3.5%** |

### Feature Comparison

| Factor | PayFast | Yoco | Peach | Ozow | Paystack |
|--------|---------|------|-------|------|----------|
| **Payment methods** | **18+** | Cards only | Cards+EFT+BNPL | EFT only | Cards+EFT |
| **.NET SDK** | **Yes (NuGet)** | No | No | No | No |
| **Monthly fee** | None | None | None | None | None |
| **Settlement** | 2-4 days | 2 days | **T+1** | **T+1** | **T+1** |
| **Recurring billing** | Yes | No | Yes | No | Yes |
| **Sandbox** | Yes | Yes | Yes | Yes | Yes |
| **Webhooks** | Yes (ITN) | Yes (HMAC) | Yes (HMAC) | Yes | Yes |
| **API quality** | Good | Good | **Excellent** | Adequate | Good |
| **SA market trust** | **Dominant** | Strong | Growing | Strong | Growing |

---

## Detailed Processor Profiles

### PayFast (by Network International) — RECOMMENDED PRIMARY

- **Transaction fees:** Cards 3.2% + R2; Instant EFT 2% (min R2); QR/Wallets 3.5% + R2
- **Monthly/setup fees:** None
- **Payout fee:** R8.70 per withdrawal
- **Settlement:** 2-4 business days
- **Payment methods:** 18+ (see full list below)
- **Recurring billing:** Yes (subscription tokens)
- **.NET SDK:** Yes — `PayFast` v2.0.0 and `PayFast.AspNetCore` v2.0.0 on NuGet
- **Sandbox:** Yes (dedicated sandbox environment)
- **PCI compliance:** Handled by PayFast (hosted payment page redirect)
- **Custom pricing:** Available at R50,000+/month volume
- **Market position:** Dominant SA gateway, largest market share

#### PayFast Payment Methods (Complete)

**Cards:**
| Method | Fee |
|--------|-----|
| Visa / Mastercard (credit/cheque) | 3.2% + R2 |
| Maestro / Visa Electron (debit) | 3.5% + R2 |
| RCS Store Cards (Game, Makro, Builders, CTM, etc.) | 3.2% + R2 |
| AMEX / Diners | NOT supported |

**Digital Wallets:**
| Method | Fee |
|--------|-----|
| Apple Pay | 3.2% + R2 |
| Samsung Pay | 3.2% + R2 |
| Scan to Pay (ex-Masterpass) | 3.5% + R2 |
| Google Pay | NOT supported |

**QR Code Payments:**
| Method | Fee | Notes |
|--------|-----|-------|
| Zapper | 3.5% + R2 | Also scannable via Absa, Capitec, FNB, Nedbank, VodaPay, MTN MoMo apps |
| SnapScan | 3.5% + R2 | Standard Bank owned, interoperable with Scan to Pay QR |

**Bank Payments (EFT):**
| Method | Fee | Notes |
|--------|-----|-------|
| Instant EFT | 2.0% (min R2) | Cheapest — FNB, Absa, Standard, Nedbank, Capitec, Investec, TymeBank |
| Capitec Pay | 2.0% + R2 | In-app approval, huge SA market share |
| Absa Pay | Standard rate | In-app approval |

**Buy Now Pay Later:**
| Method | Fee | Notes |
|--------|-----|-------|
| Mobicred | 3.5% (no flat fee) | Revolving credit |
| MoreTyme (TymeBank) | 5.5% + R2 | 3 payments over 60 days |

**Cash at Retail:**
| Method | Fee | Notes |
|--------|-----|-------|
| SCode | 4.5% + R5 | Shoprite, Checkers, Post Office (6,000+ outlets) |
| MukuruPay | 3.9% + R6 | Spar, Pick n Pay, Boxer (11,000+ points) |

---

### Yoco

- **Transaction fees:** Local cards 2.55-2.95%; International/AMEX 3.2-3.4%
- **Monthly/setup fees:** None
- **Settlement:** 2 business days
- **Payment methods:** Cards only (Visa, Mastercard, AMEX) — no EFT, no QR
- **Recurring billing:** No
- **.NET SDK:** No (REST API with pk/sk keys)
- **Market position:** Strong brand, popular with SMEs, primarily in-person POS

---

### Peach Payments

- **Transaction fees:** Cards 2.85% + R0.99; EFT volume-dependent
- **Monthly/setup fees:** None (Growth plan)
- **Settlement:** T+1 (next business day)
- **Payment methods:** Cards, Instant EFT, BNPL (PayFlex/PayJustNow), PayPal
- **Recurring billing:** Yes
- **.NET SDK:** No (server-to-server REST API)
- **Documentation:** Excellent (developer.peachpayments.com)
- **Market position:** Mid-market, growing with established e-commerce brands

---

### Ozow — RECOMMENDED SECONDARY (Phase 2)

- **Transaction fees:** 1.5-2.5% (volume-dependent); first year free under R1m/month
- **Monthly/setup fees:** None
- **Settlement:** T+1
- **Payment methods:** Instant EFT only (all major SA banks)
- **Recurring billing:** No
- **.NET SDK:** No (form-post integration)
- **Market position:** Dominant in instant EFT space, 47m+ bank accounts reachable

---

### PayGate (by Network International)

- **Transaction fees:** PayGate Plus 3.5% flat; Switch from 0.25% (requires merchant account)
- **Settlement:** 72 hours (Plus); real-time (Switch)
- **API:** Legacy SOAP/XML
- **Note:** Same parent as PayFast. Legacy enterprise product — PayFast is the modern choice.

---

### Stripe / Paystack

- **Stripe:** Not directly available in South Africa
- **Paystack (Stripe subsidiary):** 2.9% + R1; T+1 settlement
- **Verdict:** Indirect access adds complexity without benefit over local providers

---

### SnapScan

- **Fees:** 2.55-2.95% (volume-tiered)
- **Payment methods:** QR code only
- **Note:** Niche — already available as a method within PayFast. Not needed as standalone.

---

## Recommendation for FoundIt

### Phase 1 (MVP Launch): PayFast

**Why:**
- Only SA gateway with a .NET NuGet package — fastest integration
- 18+ payment methods — parents pay however they want
- Zero monthly fees
- SA parents already trust it
- PCI compliance fully offloaded via hosted payment page
- Integration estimate: 1-2 days

**Mitigation for high per-transaction fees:** Set minimum order ~R30-40 and encourage bundled orders.

### Phase 2 (Post-Validation): Add Ozow

**Why:**
- Instant EFT at 1.5-2% with no fixed fee — cheapest option
- Many SA parents prefer direct bank payment (especially Capitec users)
- First year free under R1m/month
- Integration: ~1 day (HTTP POST with HMAC signature)

### Phase 3 (If Volume Justifies): Consider Peach Payments

**Why:**
- BNPL options (PayFlex) if needed
- T+1 settlement
- Excellent API documentation
- Requires custom .NET HTTP wrapper

### Skip

- **Yoco** — Cards only, PayFast covers cards plus much more
- **PayGate** — Legacy, same parent as PayFast
- **SnapScan** — Already in PayFast
- **Stripe/Paystack** — Indirect, no advantage for ZAR-only

---

## Key Business Considerations

1. **Minimum order value:** At R15 per item, PayFast's R2 fixed fee is 16.5%. Enforce R30+ minimum or bundle products.
2. **Volume discount:** PayFast custom pricing at R50,000+/month. Plan to negotiate once volume grows.
3. **.NET compatibility:** PayFast NuGet package built for .NET 6 — verify against .NET 10 or write thin REST wrapper.
4. **Ozow first-year free:** Confirm promotion is still active before Phase 2.

---

## Sources

- PayFast: payfast.io/fees/, developers.payfast.co.za
- Yoco: yoco.com/za/pricing/, developer.yoco.com
- Peach Payments: peachpayments.com/fees/, developer.peachpayments.com
- Ozow: ozow.com
- Paystack: paystack.com/za/pricing
- SnapScan: snapscan.co.za/merchant
- PayGate: paygate.co.za
