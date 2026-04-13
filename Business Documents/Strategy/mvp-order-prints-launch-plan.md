# MVP Order Prints Launch Plan — Waterproof QR Stickers

**Created:** 12 April 2026
**Status:** Planning
**Goal:** Launch a physical sticker product that customers can order through Foundly, fulfilled in-house with a single printer and courier account.

---

## Product Summary

Two SKUs at launch, both on A5 waterproof polypropylene sheets with kiss-cut 35x35mm square stickers:

| SKU | Labels per sheet | Target price |
|---|---|---|
| **Starter Pack (12)** | 12 stickers on 1x A5 sheet | R99 - R129 |
| **Family Pack (24)** | 24 stickers on 1x A5 sheet | R179 - R219 |

Each sticker is a personalised branded QR code linking to the customer's item on Foundly. Waterproof, dishwasher-safe, permanent adhesive. Suitable for lunch boxes, water bottles, devices, bags, stationery, sports equipment.

---

## Estimated Unit Economics

| Component | Cost per sticker | 12-pack total | 24-pack total |
|---|---|---|---|
| Polypropylene sheet (est.) | R0.50 - R0.85 | R6 - R10 | R12 - R20 |
| Ink (pigment, EcoTank) | ~R0.03 | ~R0.36 | ~R0.72 |
| Rigid mailer envelope | — | R8 - R15 | R8 - R15 |
| Insert card | — | R2 | R2 |
| Courier (Bob Go, economy) | — | R50 - R70 | R50 - R70 |
| **Total cost per order** | | **~R66 - R97** | **~R73 - R108** |
| **Sell price** | | **R99 - R129** | **R179 - R219** |
| **Gross margin** | | **25 - 40%** | **50 - 60%** |

Note: courier cost dominates at low volumes. Consider offering free shipping above a threshold (e.g., R199+) to push customers toward the 24-pack.

---

## Equipment & Supplies

### One-time purchases

| Item | What | Where to buy | Est. cost |
|---|---|---|---|
| Printer | Epson EcoTank L6570 (pigment ink, all-in-one) | Takealot, Incredible Connection, FirstShop | R16,000 - R22,000 |
| Paper trimmer | Rotary/guillotine trimmer (backup, for edge cleanup) | Takealot | R500 - R1,500 |
| Waybill pouches | Clear self-adhesive pouches, bulk pack | Packaging suppliers, Takealot | R200 - R400 (100-pack) |

### Recurring supplies

| Item | Source | Est. cost |
|---|---|---|
| Custom die-cut polypropylene sheets (A5) | Bidvest Labels or Labels for Africa | R7,000 - R15,000 per 1,000 sheets |
| Rigid mailer envelopes (A5, 176x250mm) | Packaging supplier, Takealot | R5 - R15 each (cheaper at bulk) |
| Insert cards (branded) | Local print shop or Vistaprint | R1 - R3 each at 500+ qty |
| Ink refill bottles (Epson 502/512 pigment) | Takealot, Incredible Connection | R300 - R500/year |

### Total startup investment

| Category | Cost |
|---|---|
| Printer | R16,000 - R22,000 |
| First label sheet order (1,000 sheets) | R7,000 - R15,000 |
| Mailers + pouches + trimmer | R1,500 - R3,000 |
| Insert cards (500) | R500 - R1,500 |
| **Total** | **R25,000 - R41,500** |

---

## Action Items

### Week 1 — Quotes & accounts

- [ ] **Send label house quote requests** to both suppliers (use template in `label-house-quote-request.md`)
  - Bidvest Labels — bidlabels.co.za
  - Labels for Africa — labelsforafrica.co.za
  - Request: 500 / 1,000 / 2,500 qty pricing for both 12-up and 24-up A5 layouts
- [ ] **Open a Bob Go account** — bobgo.co.za — sign up for their e-commerce courier aggregator. Verify address, link payment method.
- [ ] **Check Foundly trademark status** — search CIPC (cipc.co.za) for "Foundly". File if not yet registered.
- [ ] **Price the Epson L6570** — check stock at Takealot, Incredible Connection, FirstShop. Buy from whoever has stock at best price.

### Week 2 — Purchase & setup

- [ ] **Buy the Epson EcoTank L6570** — set up, test print on plain paper, load pigment ink tanks.
- [ ] **Order label sheets** from whichever supplier wins the quote (price, lead time, minimum order).
- [ ] **Order rigid mailer envelopes** — A5 size (176x250mm), peel-and-seal, rigid/hard-backed. Start with 100.
- [ ] **Order waybill pouches** — clear self-adhesive, A5/A6 size. Pack of 100.
- [ ] **Design the insert card** — small card (A6 or business card size) with:
  - Foundly logo + tagline
  - "How to use" — peel, stick to any smooth surface, scan QR to register
  - "Need more?" — URL to reorder
  - Print 500 at a local print shop or order via Vistaprint
- [ ] **Test print on polypropylene** — when label sheets arrive, run test prints. Verify QR scannability at 35mm, ink adhesion, colour accuracy, waterproofness (soak test, dishwasher test).

### Week 3 — Software & fulfilment workflow

- [ ] **Add the two sticker products to the Foundly catalogue** — via admin Print Products page. Set prices, descriptions, images.
- [ ] **Build the print template** for QR sticker sheet generation — the system needs to render a customer's branded QR codes in a grid matching the die-cut layout (12-up or 24-up on A5). Registration marks optional but helpful.
- [ ] **Test the end-to-end order flow** — place a test order, pay via PayFast sandbox, print the sheet, pack it, generate a Bob Go waybill, book a collection.
- [ ] **Set up Bob Go shipping rates** in the checkout flow — either flat-rate (e.g., R65 standard delivery) or live rate lookup via Bob Go API (later optimisation).
- [ ] **Update the order fulfilment admin page** — ensure it shows print-order details clearly: which item, which QR, which product, quantity, delivery address.

### Week 4 — Go live

- [ ] **Final QA pass** — order, print, pack, ship a few test orders to yourself and a friend. Verify the sticker survives a dishwasher cycle and the QR scans reliably.
- [ ] **Set shipping policy** — delivery timeframe (e.g., "3-5 working days"), returns policy (faulty only, since stickers are personalised).
- [ ] **Go live** — enable the Order Prints flow for all users. Announce via in-app banner or email to existing accounts.

### Later optimisations (not MVP)

- [ ] **Bob Go API integration** — auto-generate waybills from the admin dashboard, auto-book collections, push tracking numbers to customers.
- [ ] **Custom branded rigid mailers** — order at 500+ qty from a packaging supplier for a branded unboxing experience.
- [ ] **Silhouette Cameo cutter** — if you move to custom shapes/sizes beyond the standard die-cut, invest in a cutting machine (~R8,000).
- [ ] **Outsource fulfilment** — when volume exceeds what one person can handle (~200+ orders/month), contract a fulfilment house or dedicated employee.

---

## Iron-On School Uniform Labels — For Discussion with Anya

**Status:** Under consideration — not yet committed to MVP scope.

### Why iron-on in addition to BOPP

BOPP stick-on labels work perfectly on smooth hard surfaces (lunchboxes, water bottles, devices). But for school uniforms specifically, two problems make iron-on necessary:

1. **Cut-tag problem** — Many parents cut out the neck/care tag entirely. With no tag to stick a BOPP label onto, there is no smooth surface available. Iron-on bonds directly to the fabric.
2. **Tiny URL problem** — On a 35mm label stuck inside a garment, the short URL is small and hard to read. A finder needs to type it manually if they can't scan (bad angle, poor lighting inside a collar). Iron-on labels can be placed in more visible, scannable positions (e.g., inside the collar area, hem, or sleeve cuff) rather than being constrained to a care tag.

**Bottom line:** Parents will arrive at "this is how I've done it" — some will stick, some will iron. We need both options or we lose the uniform market entirely.

### Product concept

| SKU | Labels per sheet | Transfer type | Target price |
|---|---|---|---|
| **Uniform Pack — Light (12)** | 12 iron-on labels on 1x A4 | Light fabric (white/light shirts) | TBD |
| **Uniform Pack — Dark (12)** | 12 iron-on labels on 1x A4 | Dark fabric (navy jerseys, dark bags) | TBD |

- **Sheet size:** A4 (iron-on transfer paper is standard A4, not A5)
- **Label size:** 35x35mm (same QR size as BOPP) — customer cuts along printed guidelines
- **Material cost per label:** ~R0.25–R0.50 (roughly 2× BOPP)

### QR design consideration

The branded lime-on-navy QR won't work reliably on fabric — texture softens module edges and contrast degrades with washing. Iron-on labels need a **high-contrast variant**:

- **Black modules on white background**, FoundIt logo in centre quiet zone
- Error Correction Level H (30% damage tolerance)
- Reserve the branded lime-on-navy colourway for BOPP stickers where print fidelity is pixel-perfect

This means the software needs to support generating a second QR colour variant per tag.

### Durability expectations

- **20–30 washes** with household iron application
- **40–50+ washes** with a heat press (better heat/pressure consistency)
- Pigment ink (L6570) is the correct ink type — waterproof, UV-resistant, transfers well
- Must be clearly communicated to customers: iron-on labels are consumable, not permanent. Budget 1–2 packs per school year.

### Production differences from BOPP

| | BOPP stick-on | Iron-on |
|---|---|---|
| Paper source | Custom die-cut from label house | Off-the-shelf transfer paper (SA Inkjet Media, Takealot) |
| Pre-cutting | Kiss-cut by supplier | Customer cuts along printed guidelines, OR pre-cut with Silhouette/Cricut (~R2,000–R8,000) |
| Two variants needed? | No (one paper type) | Yes — light fabric + dark fabric are different products |
| Print mode | Normal | Light: mirrored. Dark: normal with overlay |
| Customer skill required | Peel and stick | Iron at 1400W+, 30–45 seconds, correct positioning |

### Supplier shortlist (SA)

| Supplier | What they carry | Notes |
|---|---|---|
| **SA Inkjet Media** (sa-inkjetmedia.co.za) | A4 light + dark transfer paper | Best bet for bulk/trade pricing |
| **Takealot** | TRIBE, Mecolour branded sheets | Retail pricing, good for initial test stock |

### Open questions for Anya discussion

1. **Do we pre-cut or let customers cut?** Pre-cutting adds equipment cost and a production step, but dramatically improves customer experience. Could start with printed cut-lines and upgrade to pre-cut later.
2. **Do we include application instructions in-box?** Almost certainly yes — with a clear "how to iron" card. Botched applications will generate support tickets.
3. **Do we bundle or sell separately?** A "Back to School" combo (BOPP pack for lunchbox + iron-on pack for uniform) could be compelling. Or keep them as separate SKUs.
4. **Woven label alternative?** Outsourced woven QR labels (Wunderlabel, Dutch Label Shop) survive hundreds of washes and look premium. R5–R15/label in small runs. Could be a future premium tier — no in-house production needed, but longer lead times and higher unit cost.
5. **Pricing?** Higher material cost + customer support overhead suggests iron-on should be priced above BOPP per-label, but needs to stay accessible for the school-parent market.

### Risks specific to iron-on

| Risk | Mitigation |
|---|---|
| Customer botches application → support load | Clear instruction card + video tutorial link on website |
| QR degrades after 15–20 washes | Set expectations: "lasts one school term, reorder for next term" — turns into recurring revenue |
| Light vs dark confusion (customer buys wrong type) | Clear product naming + fabric-colour selector in order flow |
| Scannability on fabric is marginal | Test extensively on real uniforms before launch; high-contrast QR variant; 35mm + Level H error correction |

---

## Fulfilment Workflow (Per Order)

Once everything is set up, each order follows this process:

1. **Order notification** — Foundly admin dashboard shows new paid order
2. **Print** — load A5 polypropylene sheet into L6570, print the customer's personalised QR sticker sheet
3. **Pack** — place sticker sheet + insert card into rigid mailer, seal
4. **Waybill** — log into Bob Go portal, enter recipient details, print waybill on plain paper, insert into waybill pouch on mailer
5. **Ship** — place in collection area; courier picks up (daily collection or on-demand booking)
6. **Update** — mark order as shipped in Foundly admin, tracking number auto-sent to customer

**Estimated handling time per order: 3-5 minutes.**

---

## Key Risks

| Risk | Mitigation |
|---|---|
| QR not scannable at 35mm | Test extensively before ordering bulk sheets. 35mm at error correction H should work — validate with branded QR on polypropylene |
| Ink doesn't adhere to polypropylene | L6570 pigment ink is formulated for synthetics. Test on sample sheets before bulk order |
| Label house lead time delays launch | Send quotes to both suppliers simultaneously; go with whoever delivers first |
| Courier costs eat margin on small orders | Set minimum order value or charge shipping separately below R199 |
| Low initial volume doesn't justify equipment cost | The L6570 is also your office printer — dual purpose. Label sheets keep indefinitely |

---

## Decision Log

| Date | Decision | Rationale |
|---|---|---|
| 2026-04-12 | Two SKUs only at launch (12-pack, 24-pack) | Minimise complexity, single sheet size, one die |
| 2026-04-12 | A5 sheet size, not A4 | Smaller packaging, lower courier weight, sheets ship flat in rigid mailer |
| 2026-04-12 | 35x35mm square stickers | Minimum viable size for branded QR scannability with margin |
| 2026-04-12 | Polypropylene (BOPP), not paper | Waterproof without lamination; dishwasher-safe claim |
| 2026-04-12 | Epson L6570 (pigment ink) | Waterproof prints on synthetic substrates without spray/laminate step |
| 2026-04-12 | Bob Go courier aggregator | Single account, multiple couriers, best-rate selection, future API integration |
| 2026-04-12 | ~~Skip iron-on at launch~~ | ~~Adds heat press step + fabric compatibility complexity; stick-on is market default~~ |
| 2026-04-13 | Reconsider iron-on for uniforms | Parents cut neck tags (no BOPP surface); tiny URLs hard to read inside garments; need both options. Under discussion with Anya |
| 2026-04-12 | Skip clothing labels at launch | Care-tag labels can't fit a QR code; add as a complementary name-only product later |
| 2026-04-12 | In-house fulfilment to start | Low volume doesn't justify third-party fulfilment; outsource at ~200 orders/month |
