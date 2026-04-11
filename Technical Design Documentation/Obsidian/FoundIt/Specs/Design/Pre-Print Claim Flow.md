# Pre-Print Claim Flow — Design

[back to top](#pre-print-claim-flow--design)

## Table of Contents

- [Technical Approach](#technical-approach)
- [Sequence](#sequence)
- [Component Structure](#component-structure)
- [Data Writes](#data-writes)
- [Key Decisions and Reasoning](#key-decisions-and-reasoning)
- [Known Tech Debt](#known-tech-debt)

## Technical Approach
[back to top](#pre-print-claim-flow--design)

The claim flow is a cross-application handoff between the [[Finder Page]] (Razor Pages, port 5269) and the Web app (Blazor Server, port 5022). The Finder recognises the Unclaimed state and 302s to Web, which takes the user through sign-in if needed and then through a single-click item-creation path that atomically claims the pre-print tag.

The atomic claim is the most important technical decision: item creation and tag-to-item linking happen in a single transaction so there is never a moment where the user has a half-claimed tag or an item without its tag.

## Sequence
[back to top](#pre-print-claim-flow--design)

1. User scans physical sticker → `GET http://localhost:5269/item/{opaqueId}`
2. `Item.cshtml.cs OnGetAsync` loads the tag; detects `Status = Unclaimed`
3. Finder writes a `ScanEvent` with `Type = UnclaimedScan`
4. Finder returns **302** to `http://localhost:5022/claim/{opaqueId}`
5. `ClaimTag.razor OnInitializedAsync` loads the tag via API; sets state (Loading → Unauthenticated | Authenticated | Error)
6. If Unauthenticated: user clicks Sign In → navigated to `/login?return=/claim/{opaqueId}` → authenticates → navigated back to claim page → state re-evaluates to Authenticated
7. Authenticated: user clicks "Create an item for this tag" → `NavigationManager.NavigateTo($"/items/new?claim={opaqueId}")`
8. `ItemPage.razor OnInitializedAsync` sees `?claim=` and POSTs `/v1/tags/claim/{opaqueId}/new-item`
9. API calls `ItemService.CreateAsync(..., skipAutoTag: true)` inside a transaction
10. API calls `TagService.ClaimPrePrintTagAsync(opaqueId, accountId, newItemId)` inside the same transaction; UPDATE uses `WHERE Status = 'Unclaimed'` to prevent races
11. Transaction commits; API returns the new item + claimed tag
12. `ItemPage.razor` switches to the normal edit mode for the new item; user fills in details

## Component Structure
[back to top](#pre-print-claim-flow--design)

**Finder — `Item.cshtml.cs`** — the same page that handles normal finder scans. The three-tier refactor added an early branch: if the tag is Unclaimed, log an UnclaimedScan event, build the absolute Web claim URL from config (`WebBaseUrl + "/claim/" + opaqueId`), and return `Redirect(url)` before the normal page rendering path runs. The Web base URL is read from appsettings per the "no hardcoded URLs" convention.

**Web — `ClaimTag.razor` (`/claim/{opaqueId}`)** — Blazor Server page that renders one of four states based on a backing enum. The page makes an unauthenticated API call to fetch minimal tag metadata (so it can distinguish "Unclaimed" from "already claimed" without needing the user to sign in first). Uses the app's standard auth state cascade to decide between Unauthenticated and Authenticated rendering.

**Web — `Login.razor` / `Register.razor`** — both pages were updated to accept `[SupplyParameterFromQuery(Name="return")] string? Return`. After successful authentication they navigate to the return path (sanitised to local paths). When they render, they pass the current `return` value through the signup/login links to each other, so a user can switch from Register to Login and still round-trip back to `/claim/{opaqueId}`.

**Web — `ItemPage.razor`** — added a `[SupplyParameterFromQuery(Name="claim")] string? ClaimOpaqueId` parameter. If present on `OnInitializedAsync`, the page POSTs the claim API and uses the returned item as the page's working item instead of creating a local Draft via the normal path.

**API — `TagsController.cs`** — added `POST /v1/tags/claim/{opaqueId}/new-item`. The controller authenticates, calls an orchestration service method that runs both `ItemService.CreateAsync(skipAutoTag: true)` and `TagService.ClaimPrePrintTagAsync` inside a single EF Core transaction, and returns the combined DTO.

**API — `TagService.ClaimPrePrintTagAsync`** — new method. Executes an UPDATE on the Tag row scoped by `WHERE OpaqueId = @opaqueId AND Status = 'Unclaimed'` and the affected-row count is checked. Zero rows means the tag was claimed by someone else (or never existed); throws a domain exception mapped to 409 by the controller. On success, sets `AccountId`, `ItemId`, `Status = Active`, `ClaimedAt = now`.

**API — `ItemService.CreateAsync(skipAutoTag: bool)`** — the `skipAutoTag` parameter was added specifically for the claim path. When true, the normal auto-tag creation (which is how items normally get their 1:1 tag) is skipped, leaving room for the pre-print tag to take that slot.

## Data Writes
[back to top](#pre-print-claim-flow--design)

| Entity | Operation | When |
|---|---|---|
| `ScanEvent` | INSERT (Type = UnclaimedScan) | Finder detects Unclaimed, before redirect |
| `Item` | INSERT | API claim endpoint, via `ItemService.CreateAsync(skipAutoTag: true)` |
| `Tag` | UPDATE `Status = Active, AccountId, ItemId, ClaimedAt` WHERE `Status = Unclaimed` | API claim endpoint, via `TagService.ClaimPrePrintTagAsync` |

Both the INSERT and UPDATE happen in a single EF Core transaction; a failure in either rolls both back.

## Key Decisions and Reasoning
[back to top](#pre-print-claim-flow--design)

**Redirect from Finder to Web rather than rendering claim UI on Finder.** The Finder is a public, JS-free Razor Pages app with no auth. Claim requires an authenticated session and rich interaction. It is cleaner to push the user to the existing Web app that already has Login, Register, and item creation than to duplicate any of that into the Finder.

**Atomic item-plus-claim over two-step.** A user-facing sequence of "create the item, now pick which item to claim the tag onto" is what we started with. The existing-item picker was removed because the `Tag.ItemId` unique index makes it impossible to link a pre-print tag to an item that already has an auto-tag. That collapsed the flow to a single "create + claim" action which is simpler anyway.

**Filtered unique index instead of a plain UNIQUE constraint on `Tag.ItemId`.** The filtered index `WHERE ItemId IS NOT NULL` allows many Tag rows with `ItemId = NULL` (all unclaimed pre-print stickers in a batch) while still enforcing 1:1 between tags and items that do have items.

**`skipAutoTag` parameter on `ItemService.CreateAsync` rather than a separate Create method.** The claim path is the only caller that needs it; the boolean keeps the code diff small and makes the intent obvious at the call site. A dedicated `CreateWithoutTagAsync` was considered and rejected on the grounds of duplication.

**Return URL preserved via `?return=` query parameter rather than TempData or a cookie.** Query-parameter state is stateless, survives cross-origin hops, and is visible in the URL for debugging. Sanitising to local-only paths prevents open-redirect abuse.

**Unclaimed scans logged but not notified.** There is no account to notify for an unclaimed tag, so the scan is captured in `ScanEvent` for analytics but not wired to `NotificationService`. A retailer could later surface "stickers scanned in store" from these events.

## Known Tech Debt
[back to top](#pre-print-claim-flow--design)

> [!review] Claude: No rate limit on the claim API
> `POST /v1/tags/claim/{opaqueId}/new-item` inherits the default auth rate limiting but has no per-opaque-ID policy. A script that enumerated opaque IDs could claim unsold retail stickers before their legitimate buyers.

> [!review] Claude: Shared cookie domain not configured
> Dev works because claim + auth both live on the Web app. Production needs `.foundthat.app` as the cookie domain so the Finder can eventually (if needed) share session state.

> [!question] Claude: No UI for an owner to "unclaim" a tag
> Once a pre-print tag is claimed, there is no admin or self-service way to detach it from its item and return it to Unclaimed status. If a user claims the wrong sticker, their only recourse is deletion of the item (which cascades the tag to Deactivated via the existing item-delete path, not Unclaimed).

> [!review] Claude: Finder UnclaimedScan events store no finder metadata
> Unlike Report events, `UnclaimedScan` captures only IP. No location text, no photo, no geolocation. This is appropriate for now (the scan is not yet a report) but means retail analytics cannot easily answer "where is this batch being scanned?".
