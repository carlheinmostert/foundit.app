# Family Members

## What It Does

Lets account holders create sub-profiles representing family members (typically children). Items are assigned to family members so the owner can organise belongings by person and control what name appears to finders.

## Who Uses It and When

- **Account holders** manage family members from the Family page or during [[Onboarding Flow]]
- **Item registration** optionally assigns an item to a family member
- **Finders** see the family member's display name (not surname) on the [[Finder Page]] if the privacy toggle allows it

## Business Rules and Logic

- Each family member has a full name (internal) and a display name (public-facing, typically first name or nickname -- no surnames for privacy)
- Family members belong to a single account
- Items can be reassigned between family members
- Bulk reassignment: when deleting a family member, their items can be moved to another member
- Display name is what finders see when scanning a tagged item (controlled by the item's ShowNameOnFinder toggle)

## Inputs, Outputs, and Validation

- **Create**: name (required, max 100), display name (optional, max 100) -- returns family member with ID
- **Update**: name and/or display name -- returns updated member
- **Delete**: removes family member (items must be handled -- reassigned or unassigned)
- **List**: returns all family members for account with item count per member
- **Reassign items**: moves all items from one member to another

## Edge Cases and Error States

- Deleting a family member with items: dashboard shows confirmation warning about item reassignment
- Deleting a non-existent member returns 404
- Family member names do not need to be unique within an account

## Dependencies

- [[Items]] -- each item optionally belongs to a family member
- [[Finder Page]] -- display name shown to finders (if privacy toggle on)
- [[Dashboard]] -- family filter on item grid, Family page for management

## Gaps and Conflicts

- ⚠️ No documented limit on number of family members per account (neither in requirements nor code)
- ⚠️ The wireframe for onboarding shows pre-filled example family members -- this is UI-only, not seeded in code
