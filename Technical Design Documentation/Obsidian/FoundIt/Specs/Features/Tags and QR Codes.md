# Tags and QR Codes

[back to top](#tags-and-qr-codes)

## Table of Contents

- [What It Does](#what-it-does)
- [The Three Tag Tiers](#the-three-tag-tiers)
- [Who Uses It and When](#who-uses-it-and-when)
- [Business Rules and Logic](#business-rules-and-logic)
- [Inputs, Outputs, and Validation](#inputs-outputs-and-validation)
- [Edge Cases and Error States](#edge-cases-and-error-states)
- [Dependencies](#dependencies)
- [Gaps and Conflicts](#gaps-and-conflicts)

## What It Does
[back to top](#tags-and-qr-codes)

A tag is a logical entity that links a physical or virtual QR code to a registered [[Items|item]]. When a tag is created, a unique 21-character opaque ID is generated and a branded QR code is produced. Tags are the bridge between the physical and digital worlds — every QR sticker or label corresponds to exactly one tag.

When someone scans a QR code, they land on the [[Finder Page]] which either shows item details (for claimed tags) or redirects to the claim flow (for unclaimed pre-print tags). Every scan is recorded as a ScanEvent linked to the tag, and the item owner — if any — receives a [[Notifications|notification]].

Since the three-tier refactor, the single `Tag` entity supports three distinct acquisition flows: self-print, pre-print, and custom. The tier a tag belongs to is **derived** from other fields — `Tag.Mode` does not exist. See [[Pre-Print Claim Flow]] and [[Pre-Print Batches]] for the pre-print-specific flows, and [[Print Orders and Fulfillment]] for the custom flow.

## The Three Tag Tiers
[back to top](#tags-and-qr-codes)

All three tiers share one `Tag` row. Tier is derived from a combination of fields:

| Tier | Detection | Owner at mint | Physical production |
|---|---|---|---|
| **Self-print** | `Tag.Status = Active` AND `PrePrintBatchId IS NULL` AND has `PrintSession` rows | Account holder | User prints at home in-browser |
| **Pre-print** | `PrePrintBatchId IS NOT NULL` (before claim: `Status = Unclaimed`; after: `Status = Active`) | No account (minted in bulk by admin) | Stickers produced at retail; bought physically |
| **Custom** | `Tag.Status = Active` AND has `PrintOrder` rows | Account holder | 5-step Order Prints flow → professional fulfilment |

All three tiers show both the **Print** (self-print in-browser) button and the **Order Prints** (custom fulfilment) button on the dashboard. The buttons are always available — they are not gated by tier.

## Who Uses It and When
[back to top](#tags-and-qr-codes)

- **Account holders** create self-print tags for their items and print them in-browser
- **Account holders** order custom professional prints via the 5-step Order Prints flow
- **Account holders** claim a pre-print sticker they bought at retail via the [[Pre-Print Claim Flow]]
- **Account holders** download the branded QR code image for their tags
- **Account holders** transfer tags to other registered accounts by email
- **Account holders** view scan activity and found reports on the [[Dashboard]]
- **Admins** mint retail batches of pre-print stickers (see [[Pre-Print Batches]])
- **Finders** scan a QR code, which resolves to `/item/{opaqueId}` on the [[Finder Page]]
- **Finders of unclaimed pre-print stickers** are redirected to the claim flow (but they do not see this — a claimed tag looks identical to a self-print or custom tag)
- **System** deactivates all tags when an account is deleted (except unclaimed pre-print tags, which have no account)

## Business Rules and Logic
[back to top](#tags-and-qr-codes)

### Tag Lifecycle

- Each tag has a 21-character NanoID (URL-safe alphabet, 124-bit entropy) — non-sequential and non-guessable
- One tag per item, one item per tag (strict 1:1 enforced by a **filtered unique index** on `Tag.ItemId WHERE ItemId IS NOT NULL`)
- `Tag.AccountId` and `Tag.ItemId` are **nullable** — an unclaimed pre-print tag has neither until claimed
- Self-print and custom tags are created for items in Draft status
- Self-print/custom tag creation no longer decrements a standalone tag credit (the item already has an auto-tag from `ItemService.CreateAsync`)
- Tags do not expire
- When an account is deleted, the account's Active tags are bulk-deactivated; unclaimed pre-print tags are unaffected

### Tag Status

`TagStatus` has three values:

- **Unclaimed** — new, only used for pre-print tags minted into a batch. No account, no item, waiting for a retail buyer to scan and claim.
- **Active** — normal working state. Has an account and (for the 1:1 index) an item.
- **Deactivated** — retired, no longer resolvable on the Finder.

### Pre-Print Claim

- Scanning an Unclaimed tag logs a `ScanEventType.UnclaimedScan` and 302s to the Web `/claim/{opaqueId}` page (see [[Pre-Print Claim Flow]])
- Claiming atomically creates a new item (with `skipAutoTag=true` because the pre-print tag itself will become the item's tag) and calls `TagService.ClaimPrePrintTagAsync` to assign `AccountId`, `ItemId`, set `Status = Active`, and stamp `ClaimedAt`
- The existing-item claim picker was **removed**: every item already has a 1:1 auto-tag, so linking a second tag would violate the `Tag.ItemId` filtered unique index
- First-scan-wins: once a pre-print tag is claimed, subsequent scans are normal Scan events and cannot be re-claimed by another account

### QR Code Branding

- QR module colour: lime green (#7fff4f) on black (#000000) background
- Error correction: Level H (30%) to accommodate the centre logo
- Centre logo: white circle with lime checkmark icon
- Below the QR matrix: "foundly.app" brand text, tagline "LOST . FOUND . RETURNED", optional family member name (controlled by `Item.ShowNameOnTag`)
- Encoded URL format: `{FinderBaseUrl}/item/{opaqueId}` — same for all three tiers
- See [[Tag Variants]] for shape/aspect variants

### Print Count Tracking

- `Tag.PrintCount` increments every time a self-print session commits (sheet successfully printed in-browser)
- Pre-print tags never increment PrintCount at scan time — they only increment when an admin reprints from `/admin/pre-print-batches/{id}/print`
- Custom print orders increment PrintCount on fulfilment (existing behaviour)

### Tag Transfer

- Transfer requires the target account's email address
- Target account must exist and must not be the same as the source
- Transfer immediately reassigns ownership
- The opaque ID and QR code remain the same after transfer
- `TransferredAt` timestamp is recorded
- Unclaimed pre-print tags cannot be transferred (there is no owner)

### Scan Events

- **Scan** event: created on a normal claimed-tag finder page view
- **Report** event: created when a finder submits the found report form
- **UnclaimedScan** event: created when a finder scans an unclaimed pre-print tag; has no `AccountId` to notify
- Scan and Report events trigger a [[Notifications|notification]] to the tag owner; UnclaimedScan events do not

## Inputs, Outputs, and Validation
[back to top](#tags-and-qr-codes)

- **Create tag** (legacy): item ID. Returns tag with opaque ID. Used for explicit tag creation; most items now get their tag via the auto-tag path in `ItemService.CreateAsync`
- **Claim pre-print tag by new item** (`POST /v1/tags/claim/{opaqueId}/new-item`): authenticated. Atomically creates a new item with `skipAutoTag=true` and claims the pre-print tag onto it. Returns the claimed tag DTO or 404 if the opaque ID does not exist or is not in Unclaimed status.
- **List tags**: returns all tags owned by the authenticated account. Unclaimed pre-print tags (no owner) are not returned.
- **Get QR image / download QR**: unchanged; returns branded PNG inline or as attachment
- **Transfer tag**: unchanged
- **List scan events by tag / by item**: unchanged
- **Submit found report** (Finder): unchanged

## Edge Cases and Error States
[back to top](#tags-and-qr-codes)

- Scanning an Unclaimed pre-print tag on the Finder logs `UnclaimedScan` and 302s to Web `/claim/{opaqueId}` — the Finder does not render an item page for Unclaimed tags
- Scanning a Deactivated tag or non-existent opaque ID shows "Tag not recognised" on the Finder (unchanged)
- Attempting to claim a pre-print tag that is no longer Unclaimed (race condition — another user claimed it first) returns 409 or 404 depending on timing
- The `Tag.ItemId` filtered unique index means you cannot link two tags to the same item. The claim endpoint therefore always creates a **new** item rather than accepting an existing one.
- An unclaimed pre-print tag has `AccountId = NULL` and `ItemId = NULL` — any code that dereferences these without a null check will fault
- `Tag.Mode` does not exist — any code attempting to switch on it will fail to compile
- Cross-origin between Finder (`localhost:5269`) and Web (`localhost:5022`): `?return=` parameter is preserved by Login/Register via `[SupplyParameterFromQuery(Name="return")]`; production will use a shared `.foundthat.app` cookie domain

## Dependencies
[back to top](#tags-and-qr-codes)

- [[Items]] — tags link to items (1:1); auto-tag is created by `ItemService.CreateAsync` unless `skipAutoTag=true`
- [[Authentication]] — account ownership; nullable for unclaimed pre-print tags
- [[Family Members]] — display name optionally shown on QR code and Finder page
- [[Finder Page]] — QR URL resolves here; handles the three tiers uniformly for claimed tags and redirects for Unclaimed
- [[Pre-Print Claim Flow]] — handles the Unclaimed → Active transition
- [[Pre-Print Batches]] — admin minting of Unclaimed tags in bulk
- [[Print Templates]] — shape / dimensions for self-print and custom output
- [[Tag Variants]] — visual variants used by both self-print and pre-print printing
- [[Notifications]] — scan and report events trigger notifications for claimed tags
- [[Print Orders and Fulfillment]] — the custom tier
- [[Credit System and Cart]] — purchased print credits fund self-print sessions

## Gaps and Conflicts
[back to top](#tags-and-qr-codes)

> [!review] Claude: Tag tier is derived, not stored
> Because `Tag.Mode` was deliberately scrapped (migration `DropTagMode`), any reporting or admin filter that wants to show "only self-print tags" has to join `PrintSession` and `PrintOrder`. There is no index on this derivation. A tag with zero PrintSessions and zero PrintOrders is ambiguous — it could be a self-print that has never been printed, or a custom that has never been ordered.

> [!review] Claude: ClaimedAt is set only for pre-print tags
> Self-print and custom tags never set `ClaimedAt`. The field is non-null only for tags that went through `TagService.ClaimPrePrintTagAsync`. Reports distinguishing "pre-print that was claimed" from "self-print that was created" should filter on `PrePrintBatchId IS NOT NULL` rather than `ClaimedAt IS NOT NULL` to be explicit.

> [!review] Claude: The existing-item claim picker was removed
> Earlier design work assumed a user could scan a pre-print sticker and pick an existing item to attach it to. This was removed because `ItemService.CreateAsync` now always creates a 1:1 auto-tag, and the `Tag.ItemId` filtered unique index prevents a second tag from linking to the same item. The only claim path is "create a new item and claim the pre-print onto it".

> [!question] Claude: Cross-origin auth cookies in dev vs production
> Finder at `localhost:5269` and Web at `localhost:5022` do not share cookies. The claim flow works around this by sending unauthenticated finders through `/claim/{opaqueId}` on Web with a `?return=` parameter. Production intends to use a shared `.foundthat.app` cookie domain so the same flow works without cross-origin handoffs; this is not yet configured.

- Tag transfer is still "initiate-only" with no accept/reject flow (pre-existing issue; unchanged by the three-tier refactor)
- Brand parameters for QR generation remain hardcoded in `BrandedQrService` rather than read from the Brand Config Tool (pre-existing issue)
