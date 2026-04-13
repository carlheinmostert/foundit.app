# Contextual Guidance

## Table of Contents

- [[#What It Does]]
- [[#Who Uses It and When]]
- [[#Trial Tag Model]]
- [[#Journey Stages]]
- [[#Guidance Components]]
- [[#Guidance Map by Page]]
- [[#Print at Home]]
- [[#Trial Expiry and Upgrade]]
- [[#Business Rules and Logic]]
- [[#Edge Cases and Error States]]
- [[#Dependencies]]
- [[#Gaps and Conflicts]]

[← Back to Index](../INDEX.md)

## What It Does

Contextual Guidance is a non-intrusive system that helps users understand what to do next at every point in their journey — without product tours, modal overlays, or walkthrough wizards. The system observes the user's current state (items count, tag status, trial days remaining, whether they've ordered prints) and surfaces inline guidance that appears when relevant and disappears naturally as the user progresses.

The system supports a **trial tag model**: new accounts receive one free trial tag with a 90-day expiry. Users create an item, receive an instant working QR tag, and print it at home. After 90 days, the tag expires unless upgraded to a permanent tag. This gets users to value in minutes rather than days, and creates a natural conversion point.

## Who Uses It and When

- **Brand new users** (0 items) — see a smart empty state on the [[Dashboard]] that explains the product and invites them to add their first item
- **First-time item creators** — see celebration and "Print at Home" guidance after creating their first item and receiving the auto-issued trial tag
- **Trial users** (tag active, >14 days remaining) — see subtle trial badge on item cards and occasional tips about family members and scan activity
- **Expiry-approaching users** (≤14 days remaining) — see upgrade nudges on the [[Dashboard]], [[Items|Item Page]], and Tags & Pricing page
- **Upgraded users** (permanent tag, no prints ordered) — see guidance toward the professional print ordering flow
- **Power users** (multiple items, prints ordered) — see no guidance; the workspace is clean

The system never shows guidance to **admin users** or on **admin pages**. The [[Finder Page]] has its own UX and is not covered by this system.

## Trial Tag Model

The trial tag model replaces the previous "5 free credits" approach. Instead of giving users credits they need to manually allocate, the system auto-creates a working tag when the first item is created.

| Parameter | Value |
|-----------|-------|
| Trial tags per account | 1 |
| Trial duration | 90 days from tag creation |
| Scan limit | 50 scans (passive views of finder page) |
| Report limit | 10 reports (finder submits found report form) |
| Expiry warning | 14 days before expiry (first nudge) |
| Final warning | 3 days before expiry |
| Grace period | 7 days after expiry (tag still works, finder page shows "trial" banner) |
| After grace period | Tag stops resolving — finder sees "This tag is no longer active" |
| Free permanent credits | 0 — the trial tag replaces all free credits |

Trial expires when **any** limit is reached: 90 days elapsed, 50 scans, or 10 reports — whichever comes first. The same soft expiry and grace period behaviour applies regardless of which limit triggered expiry.

### How Trial Tags Work

1. User registers and creates their first item
2. System auto-creates a trial tag (no "allocate credit" step)
3. Item transitions directly from creation to Active with a trial tag
4. User prints the QR code at home (screenshot, home printer, any method)
5. Tag works identically to a permanent tag for 90 days: scans, notifications, found reports, location tracking — everything
6. At 14 days remaining, upgrade nudges appear across the dashboard, item page, and pricing page
7. At 3 days remaining, nudges become more prominent
8. At expiry, a 7-day grace period begins — tag still resolves but the [[Finder Page]] shows a subtle "trial account" banner
9. After grace period, tag stops resolving — finder sees an inactive tag message
10. If the user upgrades at any point, the tag becomes permanent, all scan history is preserved, and expiry is removed

### Restrictions

- Only one trial tag per account (prevents gaming)
- Trial tags cannot be transferred
- Additional items beyond the first require purchasing permanent tag credits
- If a trial tag expires and the user later purchases a permanent tag, the original trial tag is upgraded (not replaced) — preserving scan history

## Journey Stages

The guidance system derives the user's journey stage from their account state. These are not stored — they are computed on each page load.

| Stage | Condition | Description |
|-------|-----------|-------------|
| Brand New | TotalItems == 0 | Just registered, empty dashboard |
| First Item | TotalItems == 1 && HasTrialTag && no scans yet | Trial tag issued, needs to print at home |
| Protected | HasTrialTag && TrialDaysRemaining > 14 | Tag working, value being delivered |
| Expiry Warning | HasTrialTag && TrialDaysRemaining ≤ 14 | Upgrade nudges appear |
| Upgraded | HasUpgradedAnyTag && !HasEverOrderedPrints | Permanent tag, guide to print ordering |
| Power User | PermanentItems ≥ 3 && HasEverOrderedPrints | No guidance needed |

Stages are not mutually exclusive in all cases. The system evaluates conditions in priority order and uses the first match.

## Guidance Components

Five reusable Blazor components render all guidance moments. They share the Foundly brand tokens and blend with the existing UI.

### SmartEmptyState

Replaces the current minimal empty states ("No items match your filters" with a logo). Shows journey-aware content with an illustration, headline, body text, and a call-to-action button.

- **Visual**: Cream background, centred layout, navy SVG icon in a dark rounded container, Fraunces headline, DM Sans body, lime CTA button
- **Behaviour**: Renders when the page has no content to show (0 items, 0 family members, 0 scans). Disappears naturally when content is added — no dismiss action.
- **Contexts**: Dashboard (0 items), Family (0 members), Activities (0 scans)

### InlineHint

A small inline block embedded in the normal page flow. Two visual variants:

- **Accent**: White background, 3px lime left-border. Used for important guidance (upgrade prompts, print-at-home instructions)
- **Subtle**: Cream background, grey border. Used for optional tips (add family members, view activities)

Both include an icon, text, optional action link, and optional dismiss "×" button. Entry animation: fade + slide-up (0.3s). Dismissing a hint stores its ID in browser localStorage so it does not reappear.

### CelebrationMoment

A brief inline banner shown after key milestones. Not a modal — it sits in the content flow.

- **Visual**: Navy background, lime Fraunces headline, white DM Sans detail, confetti dot accents, optional "next action" link
- **Somber variant**: Used for "We're on it" when marking an item as lost — red accent instead of lime
- **Behaviour**: Auto-dismisses after 4 seconds. Shows once per milestone (tracked in localStorage). User can click anywhere to dismiss early.

### NextStepNudge

A persistent suggestion below the main content area. The "what should I do next?" signal.

- **Visual**: Cream background, dashed border (matches the ghost card aesthetic), centred, max-width 480px, arrow icon before action text, dismiss "×" button
- **Behaviour**: Appears below the items grid or main content. Dismissible. Points to the next logical action (print at home, order professional prints, add family members).

### ExpiryBadge

A countdown indicator for trial tags. Three visual states:

- **Normal** (>14 days): Grey background, grey text — "Trial · 72 days left"
- **Warning** (≤14 days): Amber background — "Trial · 14 days left"
- **Expired** (grace period): Red background — "Trial expired"

Appears on item cards in the dashboard and in the breadcrumb bar on the item page.

## Guidance Map by Page

### Dashboard (`/`)

| User State | Component | Content | Position |
|------------|-----------|---------|----------|
| 0 items | SmartEmptyState | "Protect your first item — free for 90 days, no card required" + Add Item CTA | Replaces items grid |
| First item just created | CelebrationMoment | "Your item is protected! Print the QR code and stick it on." → Print at Home | Top of content area |
| Trial active, >14 days | ExpiryBadge (normal) | "Trial · X days left" | On trial item card |
| Trial ≤14 days | InlineHint (accent) + ExpiryBadge (warning) | "Your trial tag expires in X days — upgrade to permanent" | Above grid + on card |
| Trial in grace period | InlineHint (urgent/red) | "Your trial tag has expired. Upgrade now to stay protected." | Above grid |
| Just upgraded | CelebrationMoment | "Tag upgraded! All scan history preserved." → Order prints | Top of content |
| Upgraded, no prints ordered | NextStepNudge | "Your home-printed QR works great. Want a waterproof, professional tag?" | Below grid |
| 0 family members, 2+ items | InlineHint (subtle) | "Add family members to organise items by person" | Above grid |
| Power user | — (no guidance) | — | — |

### Item Page (`/items/{id}`)

| User State | Component | Content | Position |
|------------|-----------|---------|----------|
| Trial, just created | CelebrationMoment | "Protected for 90 days! Print the QR code below and stick it on." | Top of content |
| Trial, 0 scans | InlineHint (accent) | "Print the QR code and stick it on the item. When someone scans it, you'll be notified." | Below QR section |
| Trial ≤14 days | InlineHint (accent) + ExpiryBadge | "This trial tag expires in X days. Upgrade to keep it active forever." | Below breadcrumb |
| Trial in grace period | InlineHint (urgent/red) | "This trial tag has expired. Scans will stop resolving in X days." | Below breadcrumb |
| Just upgraded | CelebrationMoment | "Tag upgraded! This tag now works permanently." → Order prints | Top of content |
| Just marked lost | CelebrationMoment (somber) | "We're on it — you'll be notified if someone scans it" | Top of content |

### Print at Home (section within Item Page)

Shown prominently when a trial tag is first created. The QR code section of the item form expands to include:

- Large QR code display (180×180px on navy background)
- "Print this QR code" button (triggers browser print dialog)
- "Or screenshot it — any method works"
- Trial badge: "Active for 90 days"
- Subtle upsell: "For a waterproof, professional tag — order prints anytime"

This section is always accessible on the item page but is visually prominent (celebration + hint) only on first creation.

### Print Flow (after upgrade)

| Page | Component | Content | Position |
|------|-----------|---------|----------|
| QR Designs (Step 1) | InlineHint (accent) | "Choose a design for your professional printed tag" | Above variant grid |
| Products (Step 2) | InlineHint (accent) | "Vinyl stickers are most popular — waterproof and durable" | Above product grid |
| Order (Step 3) | InlineHint (accent) | "Check quantities. Order for multiple items at once." | Above order summary |
| Cart (Step 4) | CelebrationMoment | "Almost there! Checkout takes under a minute." | Top of content |
| Cart (Step 4) | NextStepNudge | "Add tags for more items? Order everything in one go." | Below cart |

Print flow guidance only appears for users who have not previously completed a print order. After the first order, the existing PrintFlowNav step labels are sufficient.

### Family Page (`/family`)

| User State | Component | Content | Position |
|------------|-----------|---------|----------|
| 0 members | SmartEmptyState | "Who are you protecting items for? Add your kids, partner, or anyone." | Replaces member grid |
| 1+ members, 0 items assigned | InlineHint (subtle) | "Assign items to members from the dashboard" | Below member cards |

### Tags & Pricing Page (replaces Credits)

| User State | Component | Content | Position |
|------------|-----------|---------|----------|
| Trial active, not upgraded | InlineHint (accent) | "Your trial tag works for 90 days. Buy permanent tags for lifetime protection." | Above pricing cards |
| Trial ≤14 days | InlineHint (accent) | "X days left. Upgrade now — your scan history carries over." | Above pricing cards |

### Activities Page (`/items/{id}/activities`)

| User State | Component | Content | Position |
|------------|-----------|---------|----------|
| 0 scans | SmartEmptyState | "Print your QR tag and stick it on the item. When someone scans it, details appear here." | Replaces activity feed |

## Print at Home

A new section within the Item Page that enables users to self-print their QR code during the trial period. This is not a separate page — it is an expanded view of the QR Tag section in the item form.

### What It Shows

- The full branded QR code (same as generated by BrandedQrService)
- A "Print QR Code" button that opens the browser's print dialog with just the QR image
- Alternative instructions: "Or screenshot it — any method works"
- Trial duration badge: "Active for 90 days"
- Subtle upsell link: "For a waterproof, professional tag — order prints anytime"

### When It's Prominent

The print-at-home section is visually prominent (full-size QR, celebration banner, accent hint) when:
- The user has just created their first item (CelebrationMoment triggers)
- The user has a trial tag with 0 scans (InlineHint nudges toward printing)

Once the user has scans on the item, the print-at-home section returns to its normal compact QR display.

### Print Mechanism

The "Print QR Code" button uses JavaScript to open a new window with just the QR image, styled for print media, and triggers `window.print()`. No server-side PDF generation is needed for home printing — the existing QR PNG endpoint is sufficient.

## Trial Expiry and Upgrade

### Expiry Behaviour

| Timeframe | Tag Behaviour | Finder Page | Dashboard |
|-----------|---------------|-------------|-----------|
| Day 1–76 | Fully active | Normal finder experience | ExpiryBadge (normal grey) |
| Day 77–87 (14 days left) | Fully active | Normal finder experience | ExpiryBadge (amber) + InlineHint upgrade nudge |
| Day 88–90 (3 days left) | Fully active | Normal finder experience | ExpiryBadge (amber, prominent) + stronger nudge |
| Day 91–97 (grace period) | Still resolves | Shows "trial account" banner on finder page | ExpiryBadge (red) + urgent InlineHint |
| Day 98+ (expired) | Stops resolving | "This tag is no longer active" | Item card shows "Expired" status, upgrade CTA |

### Upgrade Flow

1. User clicks "Upgrade" from any nudge location (dashboard, item page, pricing page)
2. Navigates to Tags & Pricing page showing the upgrade card
3. Permanent tag pricing: one-time payment per tag (e.g., R29)
4. Payment via [[PayFast Payment Integration]]
5. On successful payment:
   - Tag's `IsTrialTag` flag set to false
   - `ExpiresAt` and `GracePeriodEndsAt` cleared (null)
   - All scan history preserved — no data loss
   - CelebrationMoment shown on next dashboard/item page load
6. User is then guided toward ordering professional printed tags (print flow)

### Data Model Changes to Tag Entity

The [[Tags and QR Codes]] entity needs these additions:

- `IsTrialTag` (bool, default false) — true for the auto-created first tag
- `ExpiresAt` (DateTime?, nullable) — set to creation + 90 days for trial tags, null for permanent
- `GracePeriodEndsAt` (DateTime?, nullable) — set to ExpiresAt + 7 days for trial tags, null for permanent

### Data Model Changes to Account Entity

- Remove `FreeCreditsRemaining` (replaced by trial tag logic)
- Add `HasUsedTrialTag` (bool, default false) — set to true when first trial tag is created, prevents a second trial

## Business Rules and Logic

### Guidance Dismissal
- Dismissed hint IDs stored in `ProtectedLocalStorage` (browser-side, survives page refresh and circuit reconnect)
- No backend persistence — if browser storage is cleared, hints reappear (acceptable and even desirable)
- CelebrationMoments are tracked separately and never shown twice for the same milestone
- SmartEmptyStates have no dismiss — they disappear when content is added

### Guidance Snapshot
- The guidance system computes a `GuidanceSnapshot` from data already loaded by each page (items, family members, tag expiry)
- No additional API endpoint is needed — the dashboard already fetches all required data
- Snapshot is not cached across navigations — each page load recomputes

### Guidance Priority
When multiple guidance moments could apply, the system shows the highest-priority one:
1. Urgent (trial expired/grace period) — always shown
2. Warning (trial ≤14 days) — shown unless urgent overrides
3. Celebration (just activated, just upgraded) — shown once, auto-dismiss
4. Standard hints (print at home, family members, activities) — shown unless higher priority present
5. Nudges (order prints) — lowest priority, shown below content

### What the System Never Does
- Never shows modal overlays or popups
- Never blocks user actions or navigation
- Never requires the user to complete guidance before proceeding
- Never shows guidance on admin pages
- Never shows guidance on the Finder page
- Never persists guidance state to the backend
- Never shows more than one CelebrationMoment at a time

## Edge Cases and Error States

- **User clears browser storage**: All dismissed hints reappear. This is acceptable — the user will progress past them quickly if they're already advanced.
- **User creates an item but navigates away before printing**: The "Print at Home" nudge appears next time they visit the dashboard or item page.
- **User's trial expires while they're actively using the app**: The ExpiryBadge transitions from amber to red on the next page load. No in-session interruption.
- **User upgrades during grace period**: Tag immediately becomes permanent. All scan events during the grace period are preserved. Finder page banner disappears instantly.
- **User never upgrades**: After grace period, tag stops resolving. Item remains in the account but the card shows "Expired" status with an "Upgrade to reactivate" CTA.
- **Multiple items with trial tag**: Not possible — only 1 trial tag per account. Second item requires purchasing a permanent tag credit.
- **Trial tag on a lost item**: Expiry still applies. If the item is lost and the trial expires during grace period, the finder page shows both the "Missing" banner and the "trial account" banner. After grace period, the tag stops resolving entirely — the lost item is no longer scannable until the user upgrades.

## Dependencies

- [[Tags and QR Codes]] — trial tag model extends the Tag entity with expiry fields
- [[Items]] — first item creation auto-triggers trial tag issuance
- [[Dashboard]] — primary surface for guidance components and expiry badges
- [[Authentication]] — account-level trial tag tracking (HasUsedTrialTag)
- [[Finder Page]] — shows trial/expired banner during grace period
- [[Print Templates]] — professional prints available after upgrade
- [[PayFast Payment Integration]] — payment for permanent tags
- [[Notifications]] — expiry warning notifications at 14 days and 3 days (future: email channel)

## Gaps and Conflicts

- The existing [[Onboarding Flow]] planned spec (GitHub #34) describes a step-by-step wizard approach that is superseded by Contextual Guidance. The onboarding spec should be marked as superseded and reference this spec instead.
- The current [[Tags and QR Codes]] spec states "Tags do not expire — they remain active for the lifetime of the service." This must be updated to reflect trial tag expiry.
- The current [[Tags and QR Codes]] spec states "Creating a tag consumes 1 free credit from the account." The trial tag auto-creation bypasses the credit system entirely.
- The `FreeCreditsRemaining` field on Account becomes obsolete under the trial tag model and should be removed once permanent tag purchasing is built via [[Credit System and Cart]].
- Expiry warning notifications (at 14 days and 3 days) require the [[Notifications]] system to work. Currently notifications are partially built (dead code). In-app InlineHints serve as the primary expiry notification channel until email/push notifications are implemented.
- The trial tag model assumes [[PayFast Payment Integration]] is available for the upgrade flow. If payment is not yet built, the upgrade CTA should link to a "coming soon" state rather than a broken checkout.
- Brand parameters for the QR code (used in Print at Home) are currently hardcoded in BrandedQrService. The Print at Home feature depends on the existing QR PNG endpoint and inherits this limitation.
