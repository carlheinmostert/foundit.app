# Family Members -- Design

## Technical Approach

[Back to top](#family-members----design)

Family members are lightweight sub-profiles within an [[Authentication|Account]]. They carry no authentication or login capability -- they exist purely for [[Items]] organisation and as a privacy-controlled display name shown to finders. The domain is a straightforward CRUD entity with one additional bulk operation: reassigning all items from one member to another.

All family member operations are account-scoped -- the authenticated user's account ID is extracted from the JWT and used as a mandatory filter on every query. There is no cross-account visibility.

## Data Model

[Back to top](#family-members----design)

![[Diagrams/family-members-context.svg]]

### FamilyMember Entity

| Field | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| AccountId | Guid | FK to [[Authentication\|Account]], required |
| Name | string | Required, max 100 -- first name for the account holder |
| Surname | string? | Max 100, nullable -- family member's surname |
| DisplayName | string? | Max 100, nullable -- now **computed** as `Name + " " + Surname` (no longer user-editable) |
| Relationship | string? | Max 50, nullable -- relationship to account holder (Mother, Father, Child, Other) |
| CreatedAt | DateTime | Default `CURRENT_TIMESTAMP` |
| UpdatedAt | DateTime | Set on every mutation |

> [!review] Claude: Drift — FamilyMember entity restructured with Surname and Relationship fields
> Code added `Surname` (string?) and `Relationship` (string?) fields. `DisplayName` is now computed server-side as `Name + " " + Surname` (no longer a separate user-editable field). `Name` changed meaning from "full name" to "first name". The UI now shows First Name, Surname, and Relationship dropdown (Mother/Father/Child/Other).
> File: `src/FoundIt.Shared/Models/Entities/FamilyMember.cs`

### Relationships

- FamilyMember belongs to one [[Authentication|Account]] (many family members per account)
- FamilyMember has many [[Items|Item]] (one-to-many; FK `Item.FamilyMemberId` is nullable with `SetNull` on delete)

### EF Core Configuration

Table name: `family_members`. Primary key on `Id`. `Name` is required with max length 100. `DisplayName` has max length 100. `CreatedAt` uses `CURRENT_TIMESTAMP` default. The `Items` relationship uses `SetNull` delete behaviour -- when a family member is deleted, their items have `FamilyMemberId` set to null rather than being cascade-deleted.

## API Contracts

[Back to top](#family-members----design)

### FamilyMembersController (`v1/family-members`)

All endpoints require authentication. Ownership is enforced via the JWT `sub`/`NameIdentifier` claim mapped to AccountId.

**GET /v1/family-members** -- Returns `FamilyMemberDto[]` for the authenticated account. Results sorted by `Name` ascending. Each DTO includes a computed `ItemCount` (count of items assigned to that member). Uses `AsNoTracking`.

**GET /v1/family-members/{id}** -- Returns a single `FamilyMemberDto` with `ItemCount`, or 404 ProblemDetails (`"Family member not found"`).

**POST /v1/family-members** -- Body: `CreateFamilyMemberRequest`. Creates a new family member. `Id` is server-generated (`Guid.NewGuid()`). `CreatedAt` and `UpdatedAt` are both set to `DateTime.UtcNow`. Returns 201 with `FamilyMemberDto` via `CreatedAtAction` pointing to GetById.

**PATCH /v1/family-members/{id}** -- Body: `UpdateFamilyMemberRequest` (all fields optional). Partial update: only non-null fields are applied. Sets `UpdatedAt` to `DateTime.UtcNow`. After save, runs a separate count query for `ItemCount`. Returns 200 with updated `FamilyMemberDto` or 404.

**DELETE /v1/family-members/{id}** -- Hard delete. Returns 204 or 404. On deletion, items belonging to this member have `FamilyMemberId` set to null via the EF Core `SetNull` delete behaviour.

**POST /v1/family-members/{id}/reassign/{toMemberId}** -- Bulk reassigns all items from one family member to another within the same account. Both members must exist and belong to the authenticated account. Uses `ExecuteUpdateAsync` for efficient bulk update (sets `FamilyMemberId` and `UpdatedAt` in a single SQL statement). Returns 204 or 404 (`"One or both family members were not found"`).

### DTOs

**FamilyMemberDto**: Id (Guid), Name (string), Surname (string?), DisplayName (string -- computed as `Name + " " + Surname`, falls back to `Name`), Relationship (string?), ItemCount (int, computed), CreatedAt (DateTime), UpdatedAt (DateTime). All properties are `init`-only.

**CreateFamilyMemberRequest**: Name (required, max 100, `[Required]` + `[MaxLength]`), Surname (optional, max 100, `[MaxLength]`), Relationship (optional, max 50, `[MaxLength]`).

**UpdateFamilyMemberRequest**: Name (optional, max 100, `[MaxLength]`), Surname (optional, max 100, `[MaxLength]`), Relationship (optional, max 50, `[MaxLength]`).

> [!review] Claude: Drift — CreateFamilyMemberRequest no longer requires DisplayName
> `DisplayName` was removed from request DTOs. It is now computed server-side from `Name + Surname`. The old `[Required]` constraint on `DisplayName` in the request is gone. `Surname` and `Relationship` were added as new optional fields.
> File: `src/FoundIt.Shared/Models/DTOs/FamilyMembers/CreateFamilyMemberRequest.cs`

> [!review] Claude: RESOLVED — CreateFamilyMemberRequest no longer requires DisplayName
> ~~The `CreateFamilyMemberRequest` DTO marks `DisplayName` as `[Required]`, but the entity allows null.~~ This is now resolved: `DisplayName` is computed server-side from `Name + Surname` and is no longer present in request DTOs. The nullability mismatch is gone.

## Component Structure

[Back to top](#family-members----design)

**FamilyMembersController** -- REST controller at `v1/family-members`. All endpoints extract AccountId from JWT claims (`NameIdentifier` or `sub`). Uses ProblemDetails for 404 error responses.

**IFamilyMemberService / FamilyMemberService** -- Business logic layer. Handles CRUD, ownership validation, DTO mapping, and bulk item reassignment. All queries filter by AccountId for tenant isolation. The `GetAllAsync` and `GetByIdAsync` methods use `AsNoTracking` and inline `Select` projections for efficiency. The `ReassignItemsAsync` method uses `ExecuteUpdateAsync` for a single-statement bulk update.

**FamilyMemberConfiguration** -- EF Core `IEntityTypeConfiguration<FamilyMember>`. Maps to `family_members` table. Configures Name max-length (100), DisplayName max-length (100), CreatedAt default, and the one-to-many relationship with Item using `SetNull` delete behaviour.

**Family.razor** -- Dedicated page at `/family`. Loads all family members on init via `GET /v1/family-members`. Displays a responsive grid of member cards. Each card shows member Name, item count, and is fully clickable (navigates to `/family/{id}`). Empty state uses the standard dashed-border Add card pattern. Follows the [[Entity Standard Form Pattern]] list page pattern.

**FamilyMemberPage.razor** -- Dedicated form page following the [[Entity Standard Form Pattern]]. Routes: `/family/new` (create mode) and `/family/{MemberIdStr}` (edit mode). Create mode immediately POSTs a new member with default name "New Member" and redirects to edit URL. Form fields: First Name, Surname (optional), Relationship dropdown (Mother/Father/Child/Other). Uses 1500ms debounce auto-save, inline toast, action bar with Delete button, inline delete confirmation, and abandonment cleanup. No explicit Save button.

> [!review] Claude: Drift — FamilyMemberDialog.razor replaced by FamilyMemberPage.razor
> The old MudBlazor dialog (`FamilyMemberDialog.razor`) with explicit Save button has been replaced by `FamilyMemberPage.razor` following the Entity Standard Form Pattern (auto-save, immediate create, inline toast, abandonment cleanup). The Family page now uses clickable cards navigating to the form page instead of opening a dialog.
> File: `src/FoundIt.Web/Components/Pages/FamilyMemberPage.razor`

## Key Decisions and Reasoning

[Back to top](#family-members----design)

**Separate Name and DisplayName.** Name is the full internal name for the account holder's reference. DisplayName is what finders see -- typically a first name or nickname, never a surname. This is central to the privacy-first design. The [[Finder Page]] renders DisplayName; the [[Items|item]] controls visibility via the `ShowNameOnFinder` toggle.

**Hard delete for family members.** Unlike [[Authentication|accounts]] which use soft delete, family members are internal organisational constructs with no external references that persist. The `SetNull` delete behaviour on the Item FK ensures items are preserved but unassigned when a member is deleted.

**Bulk reassignment as a dedicated endpoint.** Rather than requiring callers to update each item individually, the `reassign` endpoint moves all items atomically with a single `ExecuteUpdateAsync`. This is used before deleting a member so items can be transferred to another member first.

**No pagination on list endpoint.** Family members are expected to number in the low single digits per account (parent, children). The list endpoint returns all members in a single response, sorted alphabetically by Name.

**FamilyMemberDto coalesces null DisplayName.** The DTO maps `null` DisplayName to `string.Empty` rather than propagating the null. This simplifies the UI and avoids null checks in display components.

## Known Tech Debt

[Back to top](#family-members----design)

> [!review] Claude: No limit on family members per account
> There is no server-side or database constraint on the number of family members an account can create. While unlikely to be abused given the product context (parents managing children's items), there is no protection against an account creating an excessive number of members.

> [!review] Claude: RESOLVED — DisplayName nullability mismatch no longer applies
> ~~DisplayName was `[Required]` in the request DTO but nullable in the entity.~~ This is now resolved: `DisplayName` is computed server-side from `Name + Surname` and is no longer accepted as input. The nullability mismatch is eliminated.

> [!review] Claude: Delete does not pre-check for assigned items
> The `DeleteAsync` method performs a hard delete without checking whether the member has items. The EF `SetNull` behaviour handles orphaned items silently. The UI warns about this via the `MudMessageBox`, but the API itself has no guard -- a direct API call could delete a member with items without any reassignment step.

> [!review] Claude: Reassign endpoint does not validate members are different
> `ReassignItemsAsync` does not check whether `fromMemberId` and `toMemberId` are the same. Reassigning a member to itself would succeed as a no-op bulk update. Harmless but wasteful.

> [!review] Claude: UpdateAsync runs a separate count query
> After updating a family member, the service runs `_db.Items.CountAsync(i => i.FamilyMemberId == memberId)` as a separate query to populate `ItemCount` in the DTO. The `CreateAsync` method hard-codes `ItemCount = 0`. The `GetAllAsync` and `GetByIdAsync` methods compute the count inline via `fm.Items.Count` in the projection. This inconsistency in how ItemCount is derived could lead to stale counts if the separate query races with concurrent item changes.
