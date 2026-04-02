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
| Name | string | Required, max 100 -- internal full name for the account holder |
| DisplayName | string? | Max 100, nullable -- public-facing name shown to finders (first name or nickname) |
| CreatedAt | DateTime | Default `CURRENT_TIMESTAMP` |
| UpdatedAt | DateTime | Set on every mutation |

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

**FamilyMemberDto**: Id (Guid), Name (string), DisplayName (string -- falls back to `string.Empty` if null), ItemCount (int, computed), CreatedAt (DateTime), UpdatedAt (DateTime). All properties are `init`-only.

**CreateFamilyMemberRequest**: Name (required, max 100, `[Required]` + `[MaxLength]`), DisplayName (required, max 100, `[Required]` + `[MaxLength]`).

**UpdateFamilyMemberRequest**: Name (optional, max 100, `[MaxLength]`), DisplayName (optional, max 100, `[MaxLength]`).

> [!question] Claude: CreateFamilyMemberRequest requires DisplayName but entity allows null
> The `CreateFamilyMemberRequest` DTO marks `DisplayName` as `[Required]`, but the `FamilyMember` entity defines `DisplayName` as `string?` (nullable). The EF configuration does not add a `IsRequired()` constraint on DisplayName. The API-level validation enforces a stricter contract than the database schema. If a family member were created through a different code path (e.g., seed data, migration), DisplayName could be null at the database level.

## Component Structure

[Back to top](#family-members----design)

**FamilyMembersController** -- REST controller at `v1/family-members`. All endpoints extract AccountId from JWT claims (`NameIdentifier` or `sub`). Uses ProblemDetails for 404 error responses.

**IFamilyMemberService / FamilyMemberService** -- Business logic layer. Handles CRUD, ownership validation, DTO mapping, and bulk item reassignment. All queries filter by AccountId for tenant isolation. The `GetAllAsync` and `GetByIdAsync` methods use `AsNoTracking` and inline `Select` projections for efficiency. The `ReassignItemsAsync` method uses `ExecuteUpdateAsync` for a single-statement bulk update.

**FamilyMemberConfiguration** -- EF Core `IEntityTypeConfiguration<FamilyMember>`. Maps to `family_members` table. Configures Name max-length (100), DisplayName max-length (100), CreatedAt default, and the one-to-many relationship with Item using `SetNull` delete behaviour.

**Family.razor** -- Dedicated page at `/family`. Loads all family members on init via `GET /v1/family-members`. Displays a responsive grid of member cards (2 columns on `sm+`, 1 on `xs`). Each card shows an avatar with initials (derived from DisplayName), the full Name, the DisplayName, and an item count chip. Cards have Edit and Delete action buttons. Empty state shows a dashed-border placeholder with "Add Your First Family Member" CTA. Delete uses a `MudMessageBox` confirmation dialog that warns about item reassignment when the member has assigned items.

**FamilyMemberDialog.razor** -- MudBlazor dialog shared between create and edit flows. Two text fields: "Full name" (required, max 100) and "Display name" (required, max 100, helper text explains it is shown to finders). The dialog calls the API directly via `IApiClient` -- POST for create, PATCH for edit. Shows a `MudProgressCircular` spinner during save. On success, displays a Snackbar notification and closes with the result DTO. Button label is "Add" for create, "Update" for edit. Both fields use `Immediate="true"` for real-time validation. Brand colour (`#c8e64a` on `#1a1a1a`) used for the save button.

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

> [!review] Claude: DisplayName nullability mismatch between API and entity
> The `CreateFamilyMemberRequest` marks `DisplayName` as `[Required]`, enforcing a non-null value at the API level. However, the `FamilyMember` entity has `DisplayName` as `string?` and the EF configuration does not add `IsRequired()`. If data enters the system outside the API (seeds, migrations, direct DB writes), DisplayName could be null. The DTO mapping handles this with a `?? string.Empty` fallback, but the inconsistency could surface as unexpected behaviour.

> [!review] Claude: Delete does not pre-check for assigned items
> The `DeleteAsync` method performs a hard delete without checking whether the member has items. The EF `SetNull` behaviour handles orphaned items silently. The UI warns about this via the `MudMessageBox`, but the API itself has no guard -- a direct API call could delete a member with items without any reassignment step.

> [!review] Claude: Reassign endpoint does not validate members are different
> `ReassignItemsAsync` does not check whether `fromMemberId` and `toMemberId` are the same. Reassigning a member to itself would succeed as a no-op bulk update. Harmless but wasteful.

> [!review] Claude: UpdateAsync runs a separate count query
> After updating a family member, the service runs `_db.Items.CountAsync(i => i.FamilyMemberId == memberId)` as a separate query to populate `ItemCount` in the DTO. The `CreateAsync` method hard-codes `ItemCount = 0`. The `GetAllAsync` and `GetByIdAsync` methods compute the count inline via `fm.Items.Count` in the projection. This inconsistency in how ItemCount is derived could lead to stale counts if the separate query races with concurrent item changes.
