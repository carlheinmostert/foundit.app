# Family Members

## What It Does

[Back to top](#family-members)

Family members are sub-profiles within an account that represent the people whose belongings are tracked. Typically these are children in a household. Each family member has a full name (internal, for the account holder) and a display name (public-facing, shown to finders). Items are assigned to family members so the owner can organise belongings by person and control what name a finder sees when they scan a QR tag.

## Who Uses It and When

[Back to top](#family-members)

- **Account holders** create family members from the dedicated Family page (`/family`), typically during initial setup
- **Account holders** edit family member names and display names as needed
- **Account holders** delete family members when they are no longer relevant (e.g., a child has outgrown the system)
- **Account holders** reassign all items from one family member to another before deleting a member
- **Account holders** assign items to family members during [[Items|item creation]] or editing
- **Finders** see the family member's display name on the [[Finder Page]] when scanning a tagged item, subject to the item's `ShowNameOnFinder` privacy toggle
- **Dashboard** uses family members as a filter dimension on the item grid

## Business Rules and Logic

[Back to top](#family-members)

### Name Separation for Privacy
- Each family member has three name fields: **Name** (first name), **Surname** (optional), and **DisplayName** (computed)
- **DisplayName** is auto-computed server-side as `Name + " " + Surname` (or just `Name` if no surname)
- DisplayName is no longer a user-editable field -- it derives from the structured name fields
- Name/Surname are used within the dashboard for the account holder's reference
- A **Relationship** field (Mother, Father, Child, Other) categorises the family member's relationship to the account holder
- The item's `ShowNameOnFinder` toggle controls whether the family member's DisplayName appears on the [[Finder Page]]; `ShowSurnameOnTag` controls whether the surname also appears on the printed QR label

> [!review] Claude: Drift — Family member model restructured with Surname and Relationship
> Code changed the family member model: `Name` is now first name (was full name), `Surname` is a new optional field, `DisplayName` is computed (was user-editable), `Relationship` is a new dropdown field. The privacy model is preserved but the data structure is different.
> File: `src/FoundIt.Shared/Models/Entities/FamilyMember.cs`

### Ownership and Scoping
- Family members belong to exactly one [[Authentication|Account]]
- All operations are scoped to the authenticated account -- a user can only see and manage their own family members
- Family member names do not need to be unique within an account

### Item Assignment
- [[Items]] can optionally be assigned to one family member via `Item.FamilyMemberId` (nullable FK)
- Multiple items can belong to the same family member
- Items can be reassigned between family members or unassigned (set to null)
- The item's `ShowNameOnTag` and `ShowNameOnFinder` privacy toggles control whether the family member's display name appears on the printed QR label and the [[Finder Page]] respectively

### Deletion Behaviour
- Family member deletion is a **hard delete** -- the record is permanently removed
- When a family member is deleted, their assigned items are **not deleted** -- the `FamilyMemberId` FK is set to null (items become unassigned)
- The UI warns the user about this before confirming deletion, showing the count of affected items
- A separate **bulk reassignment** endpoint allows moving all items from one member to another before deletion

## Inputs, Outputs, and Validation

[Back to top](#family-members)

- **Create**: name (required, max 100), surname (optional, max 100), relationship (optional, max 50) -- returns the new family member with ID, computed display name, timestamps, and item count of 0. Response code 201 Created.
- **Update**: name (optional, max 100), surname (optional, max 100), relationship (optional, max 50) -- partial update, only non-null fields applied. DisplayName is recomputed. Returns the updated member with current item count. Response code 200 OK.
- **Delete**: no body -- hard deletes the member. Items are unassigned. Response code 204 No Content.
- **List**: no parameters -- returns all family members for the account, sorted by name, each with a computed item count. Response code 200 OK.
- **Get by ID**: returns a single family member with item count, or 404 if not found.
- **Reassign items**: specify source and target member IDs in the URL -- bulk moves all items from source to target. Both members must belong to the same account. Response code 204 No Content.

## Edge Cases and Error States

[Back to top](#family-members)

- Deleting a family member that has assigned items: the UI shows a warning with the item count. The API proceeds regardless -- items become unassigned via `SetNull`.
- Deleting a non-existent family member: returns 404 with ProblemDetails.
- Reassigning items when one or both members do not exist: returns 404 with ProblemDetails (`"One or both family members were not found"`).
- Reassigning items to the same member (source = target): succeeds as a no-op. No validation prevents this.
- Creating a family member with a duplicate name: succeeds. Names are not required to be unique within an account.
- Display name null at the database level: the DTO mapping coalesces to empty string. The UI enforces `[Required]` on create, so this should not occur through the API.

> [!question] Claude: Should there be a maximum number of family members per account?
> There is no limit enforced in the API or database. The product context (parents managing children's items) suggests low numbers, but there is no protection against creating hundreds of members. A reasonable limit (e.g., 20) would prevent abuse without affecting normal use.

> [!question] Claude: Should the UI prevent deletion without reassignment?
> The UI warns about item orphaning on delete but does not require reassignment first. The bulk reassign endpoint exists and could be called before delete, but the flow is not enforced. Should the API require items to be reassigned (or explicitly unassigned) before allowing a delete?

## Dependencies

[Back to top](#family-members)

- [[Items]] -- items are assigned to family members via `FamilyMemberId`. Item privacy toggles (`ShowNameOnTag`, `ShowNameOnFinder`) control where the family member's display name appears.
- [[Finder Page]] -- displays the family member's `DisplayName` to finders when they scan a QR tag, if the item's `ShowNameOnFinder` toggle is enabled.
- [[Dashboard]] -- family members appear as a filter on the item grid. The Dashboard also loads family members to populate dropdowns in item creation and editing.
- [[Tags and QR Codes]] -- the printed QR label may include the family member's display name, controlled by the item's `ShowNameOnTag` toggle.

## Gaps and Conflicts

[Back to top](#family-members)

> [!review] Claude: No limit on family members per account
> Neither the API nor the database enforces a maximum number of family members. The list endpoint returns all members without pagination, which compounds the issue -- a large number of members would result in an oversized response and slow rendering.

> [!review] Claude: Reassign-then-delete is not an atomic flow
> Reassigning items and deleting a member are two separate API calls. If the client calls delete without reassigning first, items become silently unassigned. The UI handles this by showing a warning, but a direct API consumer could orphan items unknowingly. There is no transactional guarantee across the two calls.

> [!review] Claude: RESOLVED — DisplayName is now computed, not user-provided
> ~~DisplayName was `[Required]` in the API but nullable in the entity.~~ This is now resolved: DisplayName is auto-computed from `Name + Surname` server-side and is not accepted as input. The nullability concern is eliminated.

> [!review] Claude: Drift — Family page now uses Standard Form Pattern but still no reassign UI
> The Family.razor page was refactored from dialog-based editing to the [[Entity Standard Form Pattern]] (clickable cards navigating to `/family/{id}` form page). The FamilyMemberPage.razor replaces FamilyMemberDialog.razor. However, the bulk reassignment endpoint (`POST /v1/family-members/{id}/reassign/{toMemberId}`) still has no UI affordance.
> File: `src/FoundIt.Web/Components/Pages/FamilyMemberPage.razor`
