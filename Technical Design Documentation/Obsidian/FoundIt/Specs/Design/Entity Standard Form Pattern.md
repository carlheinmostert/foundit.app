# Entity Standard Form Pattern — Design

[← Back to Index](../INDEX.md)

---

## Table of Contents
- [Technical Approach](#technical-approach)
- [List Page Pattern](#list-page-pattern)
- [Page Routing Pattern](#page-routing-pattern)
- [Form Component Pattern](#form-component-pattern)
- [Action Bar Pattern](#action-bar-pattern)
- [Relationship Navigator Pattern](#relationship-navigator-pattern)
- [Auto-Save Pattern](#auto-save-pattern)
- [Toast Notification Pattern](#toast-notification-pattern)
- [Abandonment Cleanup Pattern](#abandonment-cleanup-pattern)
- [Delete Confirmation Pattern](#delete-confirmation-pattern)
- [State Management Pattern](#state-management-pattern)
- [Key Decisions and Reasoning](#key-decisions-and-reasoning)
- [Compliance Status](#compliance-status)
- [Known Tech Debt](#known-tech-debt)

[← Back to top](#entity-standard-form-pattern--design)

---

## Technical Approach

All entity CRUD forms in the FoundIt Dashboard follow a single standardised pattern derived from the [[Design/Items|Item form]] — the first and most-tested entity form in the app. This spec defines the mandatory patterns for:

- **List pages** — how entities are browsed and selected
- **Form pages** — how entities are created and edited
- **Auto-save** — how changes persist without explicit Save buttons
- **Cleanup** — how abandoned drafts are removed

Every new entity form MUST follow this spec. Existing forms that deviate MUST be refactored to comply.

[← Back to top](#entity-standard-form-pattern--design)

---

## List Page Pattern

### Layout
- **Grid of clickable cards** using MudGrid or CSS grid
- Each card shows: primary identifier (name/title), secondary info (subtitle, status), and a key metric (count, chip)
- **Entire card is clickable** — navigates to the entity's form page
- No inline Edit/Delete buttons on cards (actions live on the form page)

### Add Card
- The last card in the grid is a **dashed-border Add card** that navigates to `/path/new`
- Style: `MudCard Elevation="0"` with `border: 2px dashed #d0cdc8; cursor: pointer;`
- Content: centred icon (lime green) + label text (e.g., "Add Member", "New Variant")
- The Add card is **always present** — it doubles as the empty state when no entities exist
- No standalone Add button outside the grid — the card IS the add affordance

### Empty State
- When no entities exist, the grid contains only the Add card
- No separate empty-state component or dashed-border panel needed

### Breadcrumb
- **Outside** `<MudContainer>` so it spans full width
- Format: `Home >> Entity Name`
- Uses standard `.breadcrumb-bar` CSS class

### Reference Implementation
- **Items**: Dashboard.razor — ghost card with dashed border, clickable cards navigate to `/items/{id}`
- **Family Members**: Family.razor — Add Member card in grid, clickable cards navigate to `/family/{id}`
- **Tag Variants**: TagVariants.razor — New Variant card in grid

[← Back to top](#entity-standard-form-pattern--design)

---

## Page Routing Pattern

### Routes
Every entity has two routes:

```
@page "/path/new"           // Create mode
@page "/path/{IdStr}"       // Edit mode
```

- `IdStr` is a string parameter parsed as `Guid`
- Invalid GUID → redirect to list page

### Page Structure

```
@page directives
@attribute [Authorize]
@rendermode InteractiveServer   // FamilyMemberPage has this; ItemPage omits it (inherits from Routes.razor)

@inject statements

<PageTitle>

<div class="breadcrumb-bar">  ← OUTSIDE MudContainer
    Home >> Entity >> Name
</div>

<MudContainer>
    @if (loading) { spinner }
    else { form content }
</MudContainer>

@code { ... }
```

### New Item Flow
1. Navigate to `/path/new`
2. **Immediately** POST to API with default values
3. Receive new entity ID
4. `NavigationManager.NavigateTo($"/path/{newId}", replace: true)` — replaces URL silently
5. Form enters edit mode with the new entity

### Edit Item Flow
1. Navigate to `/path/{id}`
2. Load entity from API
3. Populate `_edit*` fields from loaded data
4. Auto-save on changes

[← Back to top](#entity-standard-form-pattern--design)

---

## Form Component Pattern

### Breadcrumb-as-Header Pattern
The breadcrumb's last segment doubles as the page heading. It displays the entity name prominently, styled with `font-weight: 600` and `font-size: 20px`. Status badges (Active / Draft / Lost) appear inline next to the name within the breadcrumb bar. No separate heading element exists inside the form component — the `item-modal-header` div has been removed from ItemForm. The breadcrumb bar is the single source of entity identity and status context at the top of every form page.

### Form Fields in MudPaper Card
```html
<MudPaper Elevation="1" Style="border-radius: 12px; overflow: hidden;">
    <!-- Action Bar (full width, own padding) -->
    <div class="item-modal-actions"> ... </div>
    <!-- Form fields (own padding) -->
    <div style="padding: 24px;"> ... </div>
</MudPaper>
```

The card uses `overflow: hidden` and **no** `pa-*` padding class. The Action Bar and form field sections each handle their own padding, so the action bar can span the full card width with its bottom border. Complex multi-section forms like Items may use custom card wrappers (`.item-form-card`) instead of `MudPaper`.

### No Save/Cancel Buttons
All changes auto-save. There are NO explicit Save, Cancel, or Submit buttons.

### Field Binding

| Field Type | Binding | Save Trigger | Debounce |
|-----------|---------|-------------|----------|
| Text input | `@oninput` → handler | Debounce timer | 1500ms |
| Textarea | `@oninput` → handler | Debounce timer | 1500ms |
| Dropdown/Select | `@onchange` or `ValueChanged` | Immediate | None |
| Checkbox/Toggle | `@onchange` | Immediate | None |
| Slider | `@bind-Value` | `OnAfterRender` hash check | Per render cycle |

### Separate Edit State
```csharp
// Entity state from API
private EntityDto? _item;

// Edit fields (bound to UI)
private string _editName = string.Empty;
private string _editDescription = string.Empty;

// Touch tracking
private bool _nameTouchedByUser;
```

Edit fields are populated from `_item` on load. Changes go to `_edit*` fields first, then auto-save writes them to the API, and the response updates `_item`.

[← Back to top](#entity-standard-form-pattern--design)

---

## Action Bar Pattern

### Position
Immediately below the header/hero area, above the form fields. Separated by a bottom border. The Action Bar **always renders** — even for newly-created entities. When inside a `MudPaper` card, the card must use `overflow: hidden` (no `pa-*` padding class) so the action bar spans the full card width; form fields below handle their own padding.

### Structure
```html
<div class="item-modal-actions">
    <button class="btn-action [modifier]" @onclick="Handler">
        <svg><!-- icon --></svg>
        Button Text
    </button>
    <!-- more buttons -->
</div>
```

### CSS
```css
.item-modal-actions {
    padding: 16px 24px;
    display: flex;
    flex-wrap: wrap;
    gap: 8px;
    border-bottom: 1px solid #e8e5e0;
}
```

### Button Variants
| Variant | CSS Class | Use Case |
|---------|-----------|----------|
| Default | `.btn-action` | Standard actions (Pin, Reassign) |
| Danger | `.btn-action.danger` | Destructive actions (Delete, Mark as Lost) |
| Active state | `.btn-action.is-lost` | Urgent status actions (Mark as Found when lost) |

### Guidelines
- All entity-level actions live in the Action Bar — not scattered through the form
- Buttons are icon + text, flex-wrapped
- Conditional visibility based on entity status (e.g., "Mark as Found" only shows when lost)
- Destructive actions (Delete) trigger an [inline confirmation](#delete-confirmation-pattern), not a dialog

### Reference Implementation
Items: `ItemForm.razor`. Actions: Mark as Lost/Found, Pin, Reassign, Transfer, Allocate Tag (draft only), Delete.

[← Back to top](#entity-standard-form-pattern--design)

---

## Relationship Navigator Pattern

### Purpose
Below the Action Bar, a **Relationship Navigator** allows the user to navigate to owned sub-collections. Navigating a relationship opens the correlated entity form and extends the breadcrumb trail.

### Position
Immediately below the Action Bar, above the form fields.

### Structure
```html
<div class="relationship-nav">
    <button class="rel-nav-item @(_selectedRel == "details" ? "active" : "")"
            @onclick='() => NavigateRelationship("details")'>
        Details
    </button>
    <button class="rel-nav-item @(_selectedRel == "activities" ? "active" : "")"
            @onclick='() => NavigateRelationship("activities")'>
        Activities
        @if (_activityCount > 0) { <span class="rel-badge">@_activityCount</span> }
    </button>
    <button class="rel-nav-item @(_selectedRel == "preview" ? "active" : "")"
            @onclick='() => NavigateRelationship("preview")'>
        Print Preview
    </button>
</div>
```

### Navigation Behaviour
Each relationship link navigates to a **sub-route** that extends the entity path:

| Relationship | Route | Breadcrumb |
|-------------|-------|-----------|
| Details (default) | `/items/{id}` | Home >> Item Name |
| Activities | `/items/{id}/activities` | Home >> Item Name >> Activities |
| Print Preview | `/items/{id}/preview` | Home >> Item Name >> Print Preview |

### Guidelines
- The entity's main form is the **Details** view (default, no sub-path)
- Each sub-collection is a separate Blazor page at a sub-route
- The breadcrumb extends naturally: `Home >> Entity >> Sub-collection`
- Back-navigation via breadcrumb returns to the parent entity
- Badge counts show on relationship links where relevant (e.g., activity count)
- Sub-collection pages load their own data but share the entity context via the route parameter

### Applicability per Entity

| Entity | Sub-Collections |
|--------|----------------|
| **Items** | Details (`/items/{id}`), Activities (`/items/{id}/activities`), Print Preview (`/items/{id}/preview`) |
| **Family Members** | Items (`/family/{id}/items`) — list of items assigned to this member |
| **Tag Variants** | *(none currently)* |

### Status
**Implemented.** The Relationship Navigator is a shared `<RelationshipNav>` component that accepts a `List<RelNavItem>` parameter, where:

```csharp
RelNavItem = (string Label, string Route, int? BadgeCount, bool IsActive)
```

On the **Details** page, the component is rendered inside the form card, immediately below the Action Bar and above the form fields. On **sub-collection** pages (Activities, Print Preview), it is rendered at page level below the breadcrumb. Each entity page independently includes the component and supplies its own list of relationship items. The Items form currently uses it with three tabs:

| Tab | Route | Notes |
|-----|-------|-------|
| Details | `/items/{id}` | Default view, the main form |
| Activities | `/items/{id}/activities` | Dedicated page for activity log |
| Print Preview | `/items/{id}/preview` | Existing QR/tag preview page |

[← Back to top](#entity-standard-form-pattern--design)

---

## Auto-Save Pattern

### Debounce Timer
```csharp
private System.Threading.Timer? _debounceTimer;
private const int DebounceMs = 1500;

private void OnFieldEdit(string field, string? value)
{
    HasUserEdits = true;
    // Update edit field...
    
    _debounceTimer?.Dispose();
    _debounceTimer = new System.Threading.Timer(async _ =>
    {
        await InvokeAsync(async () =>
        {
            await AutoSaveFields();
            StateHasChanged();
        });
    }, null, DebounceMs, System.Threading.Timeout.Infinite);
}
```

### AutoSaveFields
```csharp
private async Task AutoSaveFields()
{
    if (_item is null) return;
    try
    {
        var request = new UpdateEntityRequest { /* edit fields */ };
        _item = await Api.PatchAsync<UpdateEntityRequest, EntityDto>(
            $"/v1/entities/{_id}", request);
        ShowToast("Saved");
    }
    catch (Exception ex)
    {
        Logger.LogError(ex, "Auto-save failed");
    }
}
```

### Immediate Save (dropdowns, toggles)
```csharp
private async Task OnDropdownChanged(string value)
{
    _editField = value;
    HasUserEdits = true;
    // Immediately PATCH to API
    var request = new UpdateEntityRequest { Field = value };
    _item = await Api.PatchAsync<...>($"/v1/entities/{_id}", request);
    ShowToast("Saved");
}
```

### Resource Cleanup
```csharp
@implements IAsyncDisposable

public ValueTask DisposeAsync()
{
    _debounceTimer?.Dispose();
    return ValueTask.CompletedTask;
}
```

[← Back to top](#entity-standard-form-pattern--design)

---

## Toast Notification Pattern

### Inline Toast (preferred over MudBlazor Snackbar)
```csharp
private bool _toastVisible;
private string _toastMessage = "";
private string _toastSeverity = "success"; // success | error | warning
private System.Threading.Timer? _toastTimer;

private void ShowToast(string message, string severity = "success")
{
    _toastMessage = message;
    _toastSeverity = severity;
    _toastVisible = true;
    StateHasChanged();

    _toastTimer?.Dispose();
    _toastTimer = new System.Threading.Timer(_ =>
    {
        InvokeAsync(() => { _toastVisible = false; StateHasChanged(); });
    }, null, 3000, Timeout.Infinite);
}
```

### HTML
```html
@if (_toastVisible)
{
    <div class="modal-toast @(_toastSeverity)">
        <span class="modal-toast-icon">@(_toastSeverity == "success" ? "✓" : "✕")</span>
        @_toastMessage
    </div>
}
```

[← Back to top](#entity-standard-form-pattern--design)

---

## Abandonment Cleanup Pattern

### Purpose
When a user navigates to `/path/new`, a record is created immediately. If the user navigates away without making any edits, the empty record should be deleted.

### Implementation
```csharp
// In the page component (not the form component)
private bool _isNew;
private bool _deleted;

// On breadcrumb back-click
private async Task HandleGoBack()
{
    await CleanupAbandonedAsync();
    Navigation.NavigateTo("/list-path");
}

private async Task CleanupAbandonedAsync()
{
    if (_isNew && !_deleted && _id.HasValue)
    {
        var hasEdits = _form?.HasUserEdits ?? false;
        if (!hasEdits)
        {
            try { await Api.DeleteAsync($"/v1/entities/{_id}"); }
            catch { /* best effort */ }
        }
    }
}

// Safety net for browser back button
public void Dispose()
{
    if (_isNew && !_deleted && _id.HasValue && _form is { HasUserEdits: false })
    {
        _ = Task.Run(async () =>
        {
            try { await Api.DeleteAsync($"/v1/entities/{_id}"); }
            catch { }
        });
    }
}
```

### Sub-Route Navigation Caveat
When an entity has sub-routes via the Relationship Navigator (e.g., `/items/{id}/activities`, `/items/{id}/preview`), the abandonment cleanup must **not** trigger when the user navigates between sub-routes of the same entity. Use `NavigationManager.LocationChanged` to detect whether the new location stays within the entity context (`/items/{id}/*`). Only run cleanup when navigation leaves the entity scope entirely.

[← Back to top](#entity-standard-form-pattern--design)

---

## Delete Confirmation Pattern

### Inline Confirmation (not dialog)
```html
@if (_showDeleteConfirm)
{
    <div class="item-modal-section" style="background: #fff5f5; border-radius: 8px; padding: 12px;">
        <MudText Typo="Typo.body2">Delete this entity? This cannot be undone.</MudText>
        <div class="d-flex gap-2 mt-2">
            <MudButton Variant="Variant.Filled" Color="Color.Error" Size="Size.Small"
                       OnClick="ConfirmDelete">Delete</MudButton>
            <MudButton Variant="Variant.Text" Size="Size.Small"
                       OnClick="@(() => _showDeleteConfirm = false)">Cancel</MudButton>
        </div>
    </div>
}
```

Destructive actions ALWAYS require inline confirmation. Never use MudBlazor dialog for delete.

[← Back to top](#entity-standard-form-pattern--design)

---

## State Management Pattern

### HasUserEdits
```csharp
public bool HasUserEdits { get; private set; }
```

Set to `true` when:
- User edits any text field
- User changes any dropdown/select
- User toggles any checkbox
- User uploads any file

Used by:
- Abandonment cleanup (don't delete if user has edited)
- Parent page's `Dispose()` safety net

### Touch Tracking
```csharp
private bool _fieldTouchedByUser;
```

Prevents auto-population from overwriting user input. Set to `true` when the user explicitly edits a field. Checked before auto-populating derived values.

[← Back to top](#entity-standard-form-pattern--design)

---

## Key Decisions and Reasoning

1. **Auto-save over explicit save**: Reduces cognitive load. Users don't worry about losing work. Aligns with modern SaaS patterns (Notion, Google Docs).

2. **Immediate create on /new**: Simplifies the form — every field change is a PATCH, not a POST-then-PATCH dance. The cleanup pattern handles abandoned records.

3. **1500ms debounce**: Balances responsiveness with API load. Fast enough to feel real-time, slow enough to batch keystrokes.

4. **Inline toast over Snackbar**: Avoids z-index issues with MudBlazor's snackbar. The toast is contextually positioned within the form.

5. **Cards over tables**: Consistent visual language. Cards are touch-friendly and scale to mobile. Tables reserved for truly tabular data (reports, logs).

6. **Breadcrumb as heading**: Eliminates redundant headings. The breadcrumb provides both navigation and context.

[← Back to top](#entity-standard-form-pattern--design)

---

## Compliance Status

| Entity | List: Cards | Routing | Immediate Create | Auto-Save | No Save Button | Inline Toast | Cleanup | Delete Confirm | Rel Nav |
|--------|------------|---------|-----------------|-----------|---------------|-------------|---------|---------------|---------|
| **Items** | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ |
| **Family Members** | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ❌ (planned) |
| **Tag Variants** | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ✅ | ❌ (n/a) |

Legend: ✅ Compliant · ⚠️ Partial · ❌ Non-compliant

[← Back to top](#entity-standard-form-pattern--design)

---

## Known Tech Debt

1. **Family Members** — Now follows the Standard Form Pattern (FamilyMemberPage.razor with auto-save, immediate create, inline toast, cleanup). Relationship Navigator with Items sub-collection (`/family/{id}/items`) not yet built
2. The Tag Variant editor auto-saves via config hash comparison in `OnAfterRender` with 1500ms debounce — monitor for performance with rapid slider changes
3. The shared `<RelationshipNav>` component is implemented and ready for reuse by Family Members and any future entity that requires sub-route navigation

[← Back to top](#entity-standard-form-pattern--design)
