# Pre-Print Batches

[back to top](#pre-print-batches)

## Table of Contents

- [What It Does](#what-it-does)
- [Who Uses It and When](#who-uses-it-and-when)
- [Business Rules and Logic](#business-rules-and-logic)
- [Inputs, Outputs, and Validation](#inputs-outputs-and-validation)
- [Edge Cases and Error States](#edge-cases-and-error-states)
- [Dependencies](#dependencies)
- [Gaps and Conflicts](#gaps-and-conflicts)

## What It Does
[back to top](#pre-print-batches)

Pre-Print Batches is the admin-side tool that mints retail-ready batches of physical Foundly stickers. An admin defines a batch (name, SKU, quantity, sheet layout, tag variant), clicks **Mint**, and the system bulk-creates N [[Tags and QR Codes|Tag]] rows in `Unclaimed` status tied to that batch. The admin then opens the in-browser print view to produce the physical sheets, which are shipped to a retail partner for sale.

When a retail buyer later scans the sticker, the [[Pre-Print Claim Flow]] takes over and attaches the tag to a newly-created item in their account.

Pre-Print Batches is one of the three tag tiers (alongside self-print and custom). See [[Tags and QR Codes]] for the shared data model.

## Who Uses It and When
[back to top](#pre-print-batches)

- **Admins** create and edit Draft batches, including defining the sheet layout recipe
- **Admins** mint a Draft batch, which is a one-way, irreversible action
- **Admins** print the minted sheets via the in-browser print view
- **Admins** transition a batch through `Minted → Shipped → Retired` as physical stock moves through the pipeline
- **Admins** download a manifest CSV as a fallback for third-party fulfilment
- **Retail buyers** never interact with this feature directly — they only experience the [[Pre-Print Claim Flow]] after scanning a minted sticker

## Business Rules and Logic
[back to top](#pre-print-batches)

### Batch lifecycle (state machine)

`PrePrintBatch.Status` progresses through four states:

| State | Editable? | Deletable? | Mintable? | Meaning |
|---|---|---|---|---|
| `Draft` | Yes (auto-save) | Yes | Yes (one-way) | Batch being configured; no tags exist yet |
| `Minted` | No (read-only) | No | — | N Unclaimed Tag rows have been created; ready to print |
| `Shipped` | No | No | — | Physical stickers handed off to retail partner |
| `Retired` | No | No | — | Batch end-of-life; remaining unclaimed tags should no longer be sold |

Only `Draft` batches are editable or deletable. All fields lock on transition to Minted.

### Batch fields

| Field | Purpose |
|---|---|
| `Name` | Admin-facing label (e.g. "April 2026 Takealot Run") |
| `Notes` | Free-text notes for internal record-keeping |
| `Quantity` | Number of **unique tags** in the batch (= number of sheets produced) |
| `RetailSku` | SKU string used by the retail partner's inventory system |
| `TagVariantId` | Which [[Tag Variants|variant]] to print on each sticker (shape, aspect) |
| Sheet recipe (12 fields) | See below |
| `Status` | State machine value |
| `MintedAt` / `ShippedAt` / `RetiredAt` | Timestamps on transition |

### Sheet recipe (embedded, 12 fields)

The sheet recipe describes one physical sheet of stickers. It was initially stored as an FK to [[Print Templates|PrintTemplate]] but the `AddPrePrintBatchSheetRecipe` migration (Phase 6) flattened the 12 fields directly onto `PrePrintBatch` because pre-print sheet layouts evolve independently of the user-facing print template catalogue.

| Field | Unit | Meaning |
|---|---|---|
| `Shape` | enum | Square / Rectangle |
| `Orientation` | enum | Portrait / Landscape |
| `PaperWidthMm` | mm | Physical sheet width |
| `PaperHeightMm` | mm | Physical sheet height |
| `Cols` | int | Stickers per row |
| `Rows` | int | Rows per sheet |
| `CellWidthMm` | mm | Width of one sticker cell |
| `CellHeightMm` | mm | Height of one sticker cell |
| `MarginTopMm` | mm | Top margin before first row |
| `MarginLeftMm` | mm | Left margin before first column |
| `GapHorizontalMm` | mm | Horizontal gap between cells |
| `GapVerticalMm` | mm | Vertical gap between cells |

The recipe fields match the self-print sheet designer exactly so the admin UI can reuse the same layout editor component.

### Quantity semantics (critical)

- `Quantity` = the number of **unique tags** in the batch
- One sheet is produced per unique tag (so `Sheets = Quantity`)
- Each sheet is tiled with `Cols × Rows` **copies** of the same QR for that tag
- Total physical stickers produced = `Quantity × Cols × Rows`

So a batch with `Quantity = 100, Cols = 4, Rows = 5` mints 100 Tag rows, prints 100 sheets, and produces 2,000 physical stickers — 20 duplicates of each of the 100 unique tags. This matches the retail model where a sticker sheet contains multiple identical stickers of the same QR because a parent wants several copies of one tag for one item.

### Mint operation

Clicking **Mint** on a Draft batch:

1. Validates all required fields (Quantity ≥ 1, sheet recipe complete, TagVariantId set)
2. Calls `TagService.MintPrePrintBatchAsync(batchId, quantity)` which, inside a single transaction:
   - Bulk-inserts `Quantity` new `Tag` rows, each with `Status = Unclaimed`, `PrePrintBatchId = batchId`, a freshly generated NanoID, no account, no item
   - Updates the batch `Status = Minted` and `MintedAt = now`
3. Returns the admin to the read-only batch detail view

Mint is **one-way** — there is no "unmint" operation. If a mistake is made, the batch must be Retired and a new one created.

### In-browser print

The print view (`/admin/pre-print-batches/{id}/print`) loads the batch and all its Unclaimed tags and renders one `.self-print-sheet` div per tag, each tiled with `Cols × Rows` copies of that tag's real QR. An input lets the admin specify **Passes** — a multiplier that reprints every sheet N times for multi-copy runs (e.g. "print each of the 100 sheets twice for 200 sheets total").

Triggering print calls the `foundly.adminPrint.trigger` JS interop method, which mirrors the self-print helper but bypasses the credit/session/refund plumbing (admin prints are not metered).

The print CSS reuses `self-print.css` but overrides `@media print` with higher-specificity rules that force `page-break-after: always` on every sheet. Self-print.css normally blocks page breaks because self-print only ever prints one sheet; pre-print requires N sheets so this override is essential.

### Manifest CSV fallback

Every batch can be exported as a CSV manifest regardless of state. Columns:

- `index` — ordinal within batch
- `opaqueId` — NanoID
- `qrUrl` — `{FinderBaseUrl}/item/{opaqueId}` (built from configured `FinderBaseUrl`, never hardcoded)
- `shortCode` — abbreviated display code
- `batchName` — batch name for join-back

This is the fallback for handing a batch to a third-party printer when in-browser print is not being used.

## Inputs, Outputs, and Validation
[back to top](#pre-print-batches)

### List batches (`GET /admin/pre-print-batches`)

Admin-only. Returns all batches as cards showing batch name, SKU, status chip, tag counts (total / claimed / unclaimed), and sheet layout summary.

### Create/Edit batch (`/admin/pre-print-batches/{id}`)

- Standard Form Spec (auto-save on every field change, no save button)
- Fields locked once Status ≠ Draft
- Right-side live preview of the first sheet tiled with the chosen variant at true millimetre dimensions (print preview at actual size)

### Mint (`POST /admin/pre-print-batches/{id}/mint`)

- Requires `Status = Draft` and a complete sheet recipe
- On success: N tags inserted, batch transitions to `Minted`, redirects to read-only view
- One-way, no undo

### Print view (`/admin/pre-print-batches/{id}/print`)

- Requires `Status ∈ {Minted, Shipped}` (not Draft, not Retired)
- Renders sheets for in-browser print via `foundly.adminPrint.trigger`
- Passes multiplier is a plain number input

### Manifest CSV (`GET /admin/pre-print-batches/{id}/manifest.csv`)

- Available for any non-Draft batch
- Columns: `index, opaqueId, qrUrl, shortCode, batchName`

## Edge Cases and Error States
[back to top](#pre-print-batches)

- **Mint with invalid recipe** — any of the 12 sheet recipe fields missing or ≤ 0 blocks the Mint button and shows a validation summary
- **Mint with zero quantity** — blocked by validation
- **Deleting a Draft batch** — allowed; no tags exist yet so nothing to clean up
- **Attempting to edit a Minted batch** — all inputs are `readonly`; attempting the API PATCH returns 409
- **Printing a Draft batch** — not allowed; the print page redirects to the editor
- **Manifest CSV for a Draft batch** — returns an empty CSV with just the header row (no tags exist)
- **Claim race** — addressed in [[Pre-Print Claim Flow]]; the batch is unaffected by claims once minted
- **Retired batch with unclaimed stock** — remaining Unclaimed tags are still claimable by whoever scans them. Retirement is an admin signal only, not an enforcement. If hard retirement is needed, tags must be bulk Deactivated.

## Dependencies
[back to top](#pre-print-batches)

- [[Tags and QR Codes]] — the entity created en masse by mint; nullable `AccountId` / `ItemId`, `PrePrintBatchId` FK
- [[Pre-Print Claim Flow]] — the only path from Unclaimed to Active
- [[Tag Variants]] — the QR variant used on each sticker; picked per batch
- [[Print Templates]] — the sheet recipe is inspired by print templates but stored inline on the batch as of Phase 6
- [[Entity Standard Form Pattern]] — the batch editor follows auto-save, inline, no-save-button conventions
- [[Authentication]] — admin-only access gate

## Gaps and Conflicts
[back to top](#pre-print-batches)

> [!review] Claude: "Retired" status is advisory only
> Retiring a batch does not Deactivate its Unclaimed tags. A retail buyer who bought stock months after retirement could still claim it. If hard retirement is required, an explicit "Deactivate all unclaimed tags" action is needed.

> [!question] Claude: Should quantity be expressed as stickers or unique tags?
> The current convention is `Quantity = unique tags = sheets`. An admin thinking in "how many stickers will I end up with?" has to multiply by `Cols × Rows` mentally. The editor could surface a derived "total stickers" display to reduce confusion, but this has not been built.

> [!review] Claude: `self-print.css` page-break override is fragile
> The print view overrides `self-print.css` with higher-specificity `@media print` rules to force `page-break-after: always`. If self-print.css changes, the override may break silently. A dedicated `admin-print.css` would be cleaner.

> [!review] Claude: Sheet recipe duplicated across self-print and pre-print
> The 12 sheet recipe fields exist on `PrePrintBatch` and are also used by the self-print sheet designer. Today each stores its own copy; there is no shared "sheet recipe" entity. Deduplicating would simplify the Tag Variants / Print Templates relationship.

> [!review] Claude: No per-batch admin print metrics
> The admin print view triggers `window.print` via JS interop but does not record any server-side event when the print is triggered or completes. `PrintCount` on each tag is incremented (per the feature rules) but there is no per-batch "last printed at" timestamp. Useful if you need to answer "when was this batch last physically produced?".
