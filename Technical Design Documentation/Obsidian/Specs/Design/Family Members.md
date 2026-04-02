# Family Members — Design

## Technical Approach

Simple CRUD entity linked to accounts. Family members are lightweight profiles — no authentication, no direct login. They exist purely for [[Items]] organisation and as a privacy-controlled display name for finders.

## Data Model

- **FamilyMember**: Id (Guid), AccountId (Guid FK), Name (string, internal full name), DisplayName (string nullable, public-facing), CreatedAt, UpdatedAt.
- Relationship: Account 1:many FamilyMember, FamilyMember 1:many [[Items|Item]].

## API Contracts

- **GET /v1/family-members** — returns list with item count per member, sorted by name.
- **GET /v1/family-members/{id}** — returns single member or 404.
- **POST /v1/family-members** — CreateFamilyMemberRequest (name required, displayName optional). Returns 201.
- **PATCH /v1/family-members/{id}** — partial update of name/displayName. Returns 200.
- **DELETE /v1/family-members/{id}** — hard delete. Returns 204.
- **POST /v1/family-members/{id}/reassign/{toMemberId}** — bulk move all items from one member to another. Returns 204.

## Component Structure

- **FamilyMembersController**: REST endpoints with account-scoped authorization.
- **FamilyMemberService**: business logic with ownership validation.
- **Family.razor** (dashboard page): grid of member cards, add/edit dialog, delete with confirmation.
- **FamilyMemberDialog.razor**: MudBlazor dialog for create/edit with form validation.

## Key Decisions and Reasoning

- **Separate Name and DisplayName**: Name is for the owner's internal reference (full name). DisplayName is what finders see — typically just a first name or nickname, never a surname. This supports the privacy-first design central to FoundIt. See [[Finder Page]] for how DisplayName is rendered.
- **Hard delete for family members** (vs soft delete for [[Authentication|accounts]]): family members are internal organizational constructs, not public-facing entities. No external references depend on them surviving deletion.
- **Bulk reassignment on delete**: when a family member is removed, their [[Items]] need a new home. The UI warns about this and the API supports bulk reassign.

## Known Tech Debt

- No limit on family members per account — could be abused but unlikely given the product context.
- DisplayName is nullable — if null, the [[Finder Page]] would show nothing for the family member field. The UI should enforce a default.
