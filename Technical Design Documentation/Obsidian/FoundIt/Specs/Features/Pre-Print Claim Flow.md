# Pre-Print Claim Flow

[back to top](#pre-print-claim-flow)

## Table of Contents

- [What It Does](#what-it-does)
- [Who Uses It and When](#who-uses-it-and-when)
- [Business Rules and Logic](#business-rules-and-logic)
- [Inputs, Outputs, and Validation](#inputs-outputs-and-validation)
- [Edge Cases and Error States](#edge-cases-and-error-states)
- [Dependencies](#dependencies)
- [Gaps and Conflicts](#gaps-and-conflicts)

## What It Does
[back to top](#pre-print-claim-flow)

The claim flow is how a retail buyer of a pre-printed Foundly sticker attaches that sticker to one of their items in their account. A pre-printed sticker has a QR code that, when scanned, shows the buyer a "claim this tag" page. Once claimed, the pre-print sticker behaves identically to a self-print or custom tag: scans resolve to the normal [[Finder Page]] item display.

The flow spans two applications:

1. The [[Finder Page]] at `localhost:5269` (production: `finder.foundthat.app`) handles the physical scan and detects that the tag is `Unclaimed`.
2. The Web app at `localhost:5022` (production: `foundthat.app`) hosts the `/claim/{opaqueId}` page that the user lands on after the Finder redirects.

See [[Pre-Print Batches]] for how these tags are minted, and [[Tags and QR Codes]] for the data model.

## Who Uses It and When
[back to top](#pre-print-claim-flow)

- **A retail buyer** scans a pre-printed sticker for the first time, lands on the claim page, signs in or registers, and creates a new item to attach the sticker to
- **A returning buyer who already has an account** scans and is taken straight to the "Create an item for this tag" button after a single tap
- **An anonymous scanner** who is neither the buyer nor the owner lands on the same claim page — there is no owner to notify yet. First-scan-wins: whoever claims first owns the tag.

## Business Rules and Logic
[back to top](#pre-print-claim-flow)

### Finder detection and redirect

When the Finder receives a `GET /item/{opaqueId}` request:

1. Look up the tag by opaque ID.
2. If `Tag.Status = Unclaimed`, log a `ScanEventType.UnclaimedScan` event and return a **302 redirect** to the Web app's `/claim/{opaqueId}` page.
3. Otherwise fall through to the normal Finder flow ([[Finder Page]]).

The Finder does **not** render any HTML for the Unclaimed case — it is a pure handoff.

### Claim page states

The `/claim/{opaqueId}` page (ClaimTag.razor in Web) has four visual states, evaluated in order:

1. **Loading** — initial Blazor render while the page looks up the tag.
2. **Error** — the opaque ID does not resolve to a tag, or the tag is not in `Unclaimed` status (already claimed, or was never a pre-print). Shows an error message and a link back to the app.
3. **Unauthenticated** — the tag is Unclaimed but the visitor has no session. Shows two CTAs: **Sign in** and **Create account**, both with a `?return=/claim/{opaqueId}` query parameter appended so the user returns to the claim page after authenticating.
4. **Authenticated** — the tag is Unclaimed and the visitor is signed in. Shows a single **"Create an item for this tag"** button. Clicking it navigates to `/items/new?claim={opaqueId}`.

### Item creation with auto-claim

When `ItemPage.razor` loads with a `?claim={opaqueId}` query parameter:

1. It treats this as a special "create + claim" flow rather than the normal "create empty draft" flow.
2. It POSTs to `/v1/tags/claim/{opaqueId}/new-item` on the API.
3. The API atomically:
   - Creates a new [[Items|Item]] via `ItemService.CreateAsync(..., skipAutoTag: true)` — `skipAutoTag` is critical because the pre-print tag itself will become the item's tag
   - Calls `TagService.ClaimPrePrintTagAsync(opaqueId, accountId, newItemId)` which assigns `AccountId`, `ItemId`, sets `Status = Active`, stamps `ClaimedAt`
4. On success, the user is redirected into the normal item editor for the new item, where they can fill in details as they would for any freshly-created item.

### The existing-item picker was removed

Earlier versions of the claim flow offered the user a choice: "create a new item and claim this tag onto it" or "pick an existing item and claim this tag onto it". The existing-item branch was removed because:

- Every item now has a 1:1 auto-tag created by `ItemService.CreateAsync`.
- `Tag.ItemId` has a filtered unique index `WHERE ItemId IS NOT NULL`.
- Therefore attempting to link a second tag (the pre-print) to an existing item would violate the index and throw.

The only supported claim path is **create a new item and attach the pre-print tag to it**.

### Login/Register return-URL preservation

The Login and Register pages accept a `return` query parameter via `[SupplyParameterFromQuery(Name="return")]`. On successful auth they navigate to the return path. This is what allows the unauthenticated claim state to round-trip a user through sign-in and back onto the claim page.

Allowed return paths are limited to local paths (no open-redirect).

### Cross-origin consideration

In development the Finder and Web run on different ports and therefore do not share auth cookies. The claim flow deliberately avoids this by doing the claim on Web (where the auth cookie lives) and using only a 302 from Finder → Web with the opaque ID in the URL. Production will configure a shared `.foundthat.app` cookie domain so the approach continues to work without re-auth.

## Inputs, Outputs, and Validation
[back to top](#pre-print-claim-flow)

### Finder redirect (GET `/item/{opaqueId}`)

| Input | Type | Source |
|---|---|---|
| opaqueId | string | URL route parameter |

| Output | Condition |
|---|---|
| 302 to Web `/claim/{opaqueId}` | `Tag.Status = Unclaimed` |
| Normal item HTML | `Tag.Status = Active` (see [[Finder Page]]) |
| Tag not recognised HTML | Tag not found or Deactivated |
| `ScanEvent` with `Type = UnclaimedScan` | Created only for the Unclaimed redirect path |

### Claim page (Web `/claim/{opaqueId}`)

| Input | Type | Source |
|---|---|---|
| opaqueId | string | URL route parameter |
| Auth cookie | — | Browser |

The page is a pure read-and-route interaction — no form posts from the page itself. The CTA navigates to `/items/new?claim={opaqueId}`.

### Claim API (POST `/v1/tags/claim/{opaqueId}/new-item`)

| Input | Type | Required |
|---|---|---|
| opaqueId | string (route) | Yes |
| Auth token | JWT | Yes |

| Output | Condition |
|---|---|
| 201 with new Item DTO and claimed Tag DTO | Success |
| 404 | Opaque ID not found |
| 409 | Tag is not in Unclaimed status (race: another user claimed first) |
| 401 | No auth token |

## Edge Cases and Error States
[back to top](#pre-print-claim-flow)

- **Already-claimed tag** — if the visitor lands on `/claim/{opaqueId}` after the tag has been claimed (by them or anyone else), the page shows the error state. There is no "take me to the item" link for a claimed tag because the visitor may not own it.
- **Race between two claimers** — `TagService.ClaimPrePrintTagAsync` uses a `Status = Unclaimed` predicate in its UPDATE and checks the affected-row count. If zero rows were updated, it throws a domain exception that the claim endpoint surfaces as 409.
- **Back button from new-item editor** — if the user creates a new item via the claim path and then backs out, the item persists with the pre-print tag attached. There is no rollback of the claim once `ClaimPrePrintTagAsync` commits. This is consistent with the "no orphan items" feedback: the item has a tag, so it is not an orphan.
- **Deactivated pre-print tag** — a Deactivated tag (retired by admin) shows the generic "Tag not recognised" state on Finder; the claim page is never reached because the Finder never redirects.
- **Return-URL tampering** — Login/Register sanitise the `return` parameter to local paths only; absolute URLs are rejected.
- **`?claim=` on the item editor without a valid session** — the editor route requires authentication; an unauthenticated visit to `/items/new?claim=...` redirects to Login with `?return=/items/new?claim=...`, which returns after auth.

## Dependencies
[back to top](#pre-print-claim-flow)

- [[Tags and QR Codes]] — the underlying entity and `ClaimedAt`/`Status = Unclaimed` state
- [[Pre-Print Batches]] — source of Unclaimed tags
- [[Items]] — `ItemService.CreateAsync(skipAutoTag: true)` is the only code path that creates an item without auto-tagging it
- [[Finder Page]] — hosts the redirect decision
- [[Authentication]] — Login/Register return-URL handling
- [[Scan Events and Activity]] — `UnclaimedScan` event type

## Gaps and Conflicts
[back to top](#pre-print-claim-flow)

> [!question] Claude: Should `UnclaimedScan` events notify anyone?
> Currently `UnclaimedScan` events have no associated account and therefore trigger no notification. This means a retailer cannot see scan activity on the pre-print stock that has not yet been sold. If Foundly later wants retail analytics (how many stickers were scanned but not claimed?), the event is captured in the database but has no surfacing path.

> [!review] Claude: No rate limit on the claim endpoint
> `POST /v1/tags/claim/{opaqueId}/new-item` does not have a rate-limiting policy applied. A bot attempting to enumerate unclaimed opaque IDs and claim them would be limited only by normal auth rate limits. Consider a dedicated `claim` policy.

> [!review] Claude: Cross-origin cookie domain is a production-only concern
> The dev setup (`localhost:5269` vs `localhost:5022`) works because the claim page is on Web and the auth cookie lives on Web. In production, the Finder will be `finder.foundthat.app` and Web will be `foundthat.app` \u2014 a shared `.foundthat.app` cookie domain is required for the flow to keep working. This is not yet configured.
