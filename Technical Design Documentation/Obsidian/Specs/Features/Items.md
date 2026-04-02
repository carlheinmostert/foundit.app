# Items

## What It Does

Items are the core domain object -- each represents a physical belonging (e.g., a school bag, jacket, water bottle). Owners register items, describe them, assign them to family members and categories, upload photos, and track their status through the lost-and-found lifecycle.

## Who Uses It and When

- **Account holders** create items from the [[Dashboard]] (single or bulk)
- **Account holders** manage item status: mark as lost (with optional reward), mark as found
- **Account holders** edit details, reassign to different [[Family Members]], pin important items
- **Finders** see item details on the [[Finder Page]] (name, description, photo, category, family member display name)

## Business Rules and Logic

- Items start in **Draft** status when created
- A Draft item becomes **Active** when a [[Tags and QR Codes|QR tag]] is allocated (consumes 1 credit)
- An Active item can be marked **Lost** (with optional financial reward in any currency)
- A Lost item can be marked **Found** (resets to Active, clears reward)
- Items can be **pinned** to appear first in the dashboard grid
- Each item has privacy toggles:
  - **ShowNameOnTag**: controls whether the family member's name appears on the printed QR label
  - **ShowNameOnFinder**: controls whether the family member's display name appears on the finder page
- Items belong to one account and optionally one family member
- Items have one or more [[Categories]] (system or custom)
- Items can have up to 5 [[Photos]]
- Each item has at most one [[Tags and QR Codes|tag]] (1:1 relationship)
- Reward amount and currency can be set when marking lost, and updated while lost
- Bulk creation allows adding multiple items at once (all as drafts)

## Inputs, Outputs, and Validation

- **Create**: name (required, max 255), description (optional), family member ID (optional), category ID (optional), privacy toggles (default true) -- returns item in Draft status
- **Bulk create**: array of item definitions -- returns list of created items
- **Update**: any field can be partially updated
- **Delete**: hard delete (removes item and associated data)
- **Mark lost**: optional reward amount and currency -- sets status to Lost, records timestamp
- **Mark found**: no input -- sets status to Found, records timestamp
- **Pin/Unpin**: toggle pinned state
- **Reassign**: family member ID (or null to unassign) -- updates assignment
- **Update reward**: amount (required), currency (required) -- updates reward on lost item
- **List**: filters by status, family member, category; cursor-based pagination; pinned items first

## Edge Cases and Error States

- Creating a tag on a non-Draft item returns 400
- Deleting an item with an active tag: the tag is effectively orphaned (deactivated)
- Filtering by "Attention" status shows items that are Lost OR have unread scan activity
- Category assignment uses the most specific category (L2 preferred over L1 for display)

## Dependencies

- [[Tags and QR Codes]] -- activation creates tag, consumes credit
- [[Photos]] -- up to 5 per item
- [[Categories]] -- hierarchical classification
- [[Family Members]] -- optional assignment
- [[Scan Events and Activity]] -- activity feed per item
- [[Finder Page]] -- displays item details to finders
- [[Dashboard]] -- primary management interface

## Gaps and Conflicts

- ⚠️ DESIGN.md mentions an **auto-save** pattern (1.5s debounce for text, immediate for toggles) -- the code uses explicit save buttons instead for most fields, though privacy toggles auto-save in the modal view
- ⚠️ REQUIREMENTS.md specifies item status transitions as Draft to Active to Lost to Found. Code allows Active to Lost to Found but Found doesn't explicitly prevent re-marking as Lost (no guard in code)
- ⚠️ The LockedAt property exists in the database as a workaround for an EF Core .NET 10 preview bug (GitHub issue #8) -- it is marked obsolete and unused in business logic
