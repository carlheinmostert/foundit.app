# Contextual Guidance — Design

## Table of Contents

- [[#Technical Approach]]
- [[#Data Model]]
- [[#GuidanceService]]
- [[#Component Architecture]]
- [[#Print at Home Implementation]]
- [[#Trial Tag API Changes]]
- [[#Finder Page Changes]]
- [[#CSS and Animation]]
- [[#Key Decisions and Reasoning]]
- [[#Known Tech Debt]]

[← Back to Index](../INDEX.md)

## Technical Approach

The guidance system is entirely client-side. A scoped Blazor service (`GuidanceService`) computes a snapshot of the user's journey state from data already fetched by each page. Five reusable Razor components render guidance moments based on that snapshot. Dismissed hints are persisted in `ProtectedLocalStorage` (browser-side). No new API endpoints are needed for the guidance layer itself.

The trial tag model requires backend changes: new fields on the `Tag` entity, auto-creation logic in `TagService`, and expiry checking in the Finder page.

## Data Model

### Tag Entity Changes

**File**: `src/FoundIt.Shared/Models/Entities/Tag.cs`

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `IsTrialTag` | bool | false | True for the auto-created first tag |
| `ExpiresAt` | DateTime? | null | CreatedAt + 90 days for trial tags; null for permanent |
| `GracePeriodEndsAt` | DateTime? | null | ExpiresAt + 7 days for trial tags; null for permanent |
| `TrialScanLimit` | int? | null | 50 for trial tags; null for permanent |
| `TrialReportLimit` | int? | null | 10 for trial tags; null for permanent |

Trial expiry is triggered by whichever comes first: time (ExpiresAt), scan count (≥ TrialScanLimit), or report count (≥ TrialReportLimit). When a scan/report limit is hit, `ExpiresAt` is set to `DateTime.UtcNow` and `GracePeriodEndsAt` to `UtcNow + 7 days`, triggering the same soft expiry flow.

### Account Entity Changes

**File**: `src/FoundIt.Shared/Models/Entities/Account.cs`

| Field | Type | Default | Description |
|-------|------|---------|-------------|
| `HasUsedTrialTag` | bool | false | Set to true when first trial tag is created |

**Deprecated field**: `FreeCreditsRemaining` — retain for backward compatibility during migration, but stop using it in new flows. Remove in a future migration once permanent tag purchasing is live.

### GuidanceSnapshot (client-side only, not persisted)

```csharp
public class GuidanceSnapshot
{
    public int TotalItems { get; init; }
    public int TrialItems { get; init; }
    public int PermanentItems { get; init; }
    public int ActiveItems { get; init; }
    public int LostItems { get; init; }
    public int FamilyMemberCount { get; init; }
    public bool HasTrialTag { get; init; }
    public int? TrialDaysRemaining { get; init; }
    public bool IsTrialInGracePeriod { get; init; }
    public bool IsTrialExpired { get; init; }
    public bool HasEverOrderedPrints { get; init; }
    public bool HasUpgradedAnyTag { get; init; }
}
```

### JourneyStage Enum

```csharp
public enum JourneyStage
{
    BrandNew,
    FirstItem,
    Protected,
    ExpiryWarning,
    Upgraded,
    PowerUser
}
```

## GuidanceService

**Files**:
- `src/FoundIt.Web/Services/IGuidanceService.cs`
- `src/FoundIt.Web/Services/GuidanceService.cs`

**Registration**: `builder.Services.AddScoped<IGuidanceService, GuidanceService>();` in `Program.cs`

**Dependencies**: `ProtectedLocalStorage` (already registered as scoped)

### Interface

```csharp
public interface IGuidanceService
{
    GuidanceSnapshot BuildSnapshot(
        List<ItemDto> items,
        List<FamilyMemberDto> familyMembers,
        List<OrderDto>? orders = null);

    JourneyStage GetStage(GuidanceSnapshot snapshot);

    Task<bool> IsHintDismissedAsync(string hintId);
    Task DismissHintAsync(string hintId);
    Task<bool> IsMilestoneShownAsync(string milestoneId);
    Task MarkMilestoneShownAsync(string milestoneId);
}
```

### Key Design Decisions

- `BuildSnapshot` accepts data the page already has — no new API calls
- Items list includes `TagExpiresAt` and `TagIsTrialTag` from the DTO (new fields)
- Dismissed hints stored under localStorage key `"guidance_dismissed"` (HashSet<string>)
- Milestones stored under localStorage key `"guidance_milestones"` (HashSet<string>)
- Both caches are loaded once per circuit, then kept in memory

### Journey Stage Derivation

```
BrandNew:       TotalItems == 0
FirstItem:      TotalItems == 1 && HasTrialTag && !IsMilestoneShown("first-item-printed")
Protected:      HasTrialTag && TrialDaysRemaining > 14
ExpiryWarning:  HasTrialTag && (TrialDaysRemaining <= 14 || IsTrialInGracePeriod)
Upgraded:       HasUpgradedAnyTag && !HasEverOrderedPrints
PowerUser:      PermanentItems >= 3 && HasEverOrderedPrints
```

Evaluated in order; first match wins.

## Component Architecture

All components in `src/FoundIt.Web/Components/Guidance/` with Blazor CSS isolation (`.razor.css` scoped styles).

### SmartEmptyState.razor

**Parameters**:
- `Context` (enum: Dashboard, Family, Activities)
- `Snapshot` (GuidanceSnapshot)
- `OnAction` (EventCallback — for navigation)

**Rendering**: Switch on Context + Stage. Each case returns self-contained markup. No child content.

### InlineHint.razor

**Parameters**:
- `HintId` (string) — unique ID for dismissal tracking
- `Icon` (MarkupString) — SVG markup
- `Text` (string)
- `ActionText` (string?) — optional link text
- `ActionHref` (string?) — optional navigation target
- `Variant` (enum: Accent, Subtle, Urgent)
- `Dismissible` (bool, default true)

**Lifecycle**: On `OnInitializedAsync`, checks `IsHintDismissedAsync(HintId)`. If dismissed, renders nothing. On dismiss click, calls `DismissHintAsync(HintId)` and sets `_visible = false`.

### CelebrationMoment.razor

**Parameters**:
- `MilestoneId` (string)
- `Headline` (string)
- `Detail` (string)
- `NextActionText` (string?)
- `NextActionHref` (string?)
- `Variant` (enum: Normal, Somber)

**Lifecycle**: On `OnInitializedAsync`, checks `IsMilestoneShownAsync(MilestoneId)`. If already shown, renders nothing. Otherwise renders, calls `MarkMilestoneShownAsync`, and starts a 4-second timer that sets `_visible = false`.

### NextStepNudge.razor

**Parameters**:
- `NudgeId` (string)
- `Text` (string)
- `ActionText` (string)
- `ActionHref` (string)
- `Dismissible` (bool, default true)

**Lifecycle**: Same dismissal pattern as InlineHint.

### ExpiryBadge.razor

**Parameters**:
- `DaysRemaining` (int?)
- `IsGracePeriod` (bool)
- `IsExpired` (bool)

**Rendering**: Pure display component, no dismissal logic. Renders one of three visual states based on parameters.

## Print at Home Implementation

### QR Display Section

Within `ItemForm.razor`, the existing QR Tag section is extended. When `item.Tag?.IsTrialTag == true`:

- QR code image displayed at larger size (180×180px)
- "Print QR Code" button added below the QR image
- Trial badge: "Active for X days"
- Upsell link: "For a waterproof, professional tag — order prints"

### Print Mechanism

The "Print QR Code" button calls a JavaScript interop function:

```javascript
function printQrCode(qrImageUrl) {
    const win = window.open('', '_blank');
    win.document.write(`
        <html><head><style>
            body { display: flex; justify-content: center; align-items: center; height: 100vh; margin: 0; }
            img { max-width: 300px; }
            @media print { body { height: auto; } }
        </style></head><body>
            <img src="${qrImageUrl}" onload="window.print(); window.close();" />
        </body></html>
    `);
}
```

This uses the existing `/v1/tags/{id}/qr` endpoint that returns the branded PNG. No new server-side code needed.

## Trial Tag API Changes

### Item Creation (auto-trial-tag)

**File**: `src/FoundIt.Api/Services/ItemService.cs`

When creating an item, if `account.HasUsedTrialTag == false`:
1. Create the item (as currently)
2. Auto-create a Tag with `IsTrialTag = true`, `ExpiresAt = DateTime.UtcNow.AddDays(90)`, `GracePeriodEndsAt = ExpiresAt.AddDays(7)`
3. Set `account.HasUsedTrialTag = true`
4. Set `item.Status = Active` (skip Draft entirely)

If `account.HasUsedTrialTag == true`, item is created as Draft (existing behaviour — user needs to purchase a permanent credit).

### Tag Upgrade Endpoint

**New endpoint**: `POST /v1/tags/{id}/upgrade`

- Requires payment (via [[PayFast Payment Integration]])
- Sets `IsTrialTag = false`, clears `ExpiresAt` and `GracePeriodEndsAt`
- Returns updated TagDto

### ItemDto Changes

**File**: `src/FoundIt.Shared/Models/DTOs/Items/ItemDto.cs`

Add fields for the dashboard and item page to display trial state:
- `bool TagIsTrialTag`
- `DateTime? TagExpiresAt`

### Finder Page Changes

**File**: `src/FoundIt.Finder/Pages/Item.cshtml.cs`

Additional checks in `OnGetAsync`:
1. If `tag.IsTrialTag && tag.GracePeriodEndsAt < DateTime.UtcNow` → show "This tag is no longer active" (same as deactivated)
2. If `tag.IsTrialTag && tag.ExpiresAt < DateTime.UtcNow && tag.GracePeriodEndsAt >= DateTime.UtcNow` → show normal item details plus a subtle "Trial account" banner
3. Otherwise → show normal item details (no difference for active trial or permanent tags)

## CSS and Animation

### Shared Keyframes

Added to `src/FoundIt.Web/wwwroot/app.css`:

```css
@keyframes guidanceFadeSlideIn {
    from { opacity: 0; transform: translateY(8px); }
    to { opacity: 1; transform: translateY(0); }
}
@keyframes guidanceFadeOut {
    from { opacity: 1; }
    to { opacity: 0; }
}
```

### Component Scoped Styles

Each `.razor.css` file references CSS custom properties from `:root` (already defined in `app.css`):
- `--navy`, `--lime`, `--lime3`, `--cream`, `--grey`, `--red`, `--gold`
- Font families: `'DM Sans'`, `'Fraunces'`

This ensures guidance components automatically stay on-brand without duplicating tokens.

### ExpiryBadge States

```css
.expiry-badge { display: inline-flex; align-items: center; gap: 5px; font-size: 10px; font-weight: 600; padding: 3px 8px; border-radius: 8px; }
.expiry-badge.normal { background: rgba(138,143,154,0.12); color: var(--grey); }
.expiry-badge.warning { background: rgba(255,199,0,0.15); color: #b8930a; }
.expiry-badge.expired { background: rgba(255,85,85,0.12); color: var(--red); }
```

## Key Decisions and Reasoning

| Decision | Reasoning |
|----------|-----------|
| No backend guidance state | Guidance is ephemeral. If browser clears, showing hints again is fine and even desirable for returning users. Backend persistence adds complexity for zero benefit. |
| Trial tag auto-creation on first item | Eliminates the "allocate credit" friction step. Users get a working tag in seconds, not minutes. |
| 90-day trial, not 30 | A school term in South Africa is ~10 weeks. 90 days covers a full term, giving the tag time to prove its value through actual scans. |
| 7-day grace period with soft expiry | Hard cutoffs are punitive. A parent whose child's bag is lost the day after expiry deserves a grace window. |
| One trial per account, not per item | Prevents gaming (new trial every time). One item is enough to prove the concept. |
| Print at Home as section, not page | Reduces navigation. The user is already on the item page — show the QR there. A separate page adds a click with no benefit. |
| Print Flow guidance only after upgrade | During trial, users print at home. Professional print guidance before they've upgraded is premature and confusing. |
| No guidance for admin or Finder | Admin is power-user territory. Finder has its own UX needs (simplicity for strangers). |
| ProtectedLocalStorage over SessionStorage | Survives circuit reconnects in Blazor Server. Session storage dies with the tab. |

## Known Tech Debt

- **Notification integration**: Expiry warnings at 14 days and 3 days should also trigger push/email notifications. Currently in-app hints are the only channel because the [[Notifications]] system is partially built.
- **Payment integration**: The upgrade flow assumes [[PayFast Payment Integration]] is working. Until it is, the upgrade CTA should show pricing information but link to a "coming soon" state.
- **FreeCreditsRemaining field**: The Account entity retains this field for backward compatibility. It should be removed in a future migration once the trial tag model is fully live and permanent tag purchasing works via credits.
- **Hardcoded trial duration**: The 90-day period and 7-day grace period are hardcoded. If these need to be configurable (e.g., promotional campaigns with longer trials), they should move to a configuration table.
- **No server-side expiry job**: The system relies on the Finder page checking expiry at scan time. There is no background job that proactively deactivates expired tags. This is acceptable because the check is cheap, but a cleanup job may be needed at scale.
- **Guidance snapshot recomputation**: The snapshot is recomputed on every page load. For the current scale this is fine, but if the items list grows large, the snapshot could be cached for the circuit duration with invalidation on state changes.
