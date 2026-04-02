# Categories

## What It Does

Provides a two-level hierarchical classification system for items. Level 1 (L1) categories are broad groups (e.g., Clothing, Bags, Electronics). Level 2 (L2) categories are optional sub-categories (e.g., Clothing to Jackets, Bags to Backpacks). Users can also create custom categories.

## Who Uses It and When

- **System administrators** define the seeded category hierarchy (built into the database)
- **Account holders** browse and select categories when registering or editing [[Items]]
- **Account holders** create custom categories for items that don't fit the system hierarchy
- **Dashboard** uses categories as a filter dimension on the item grid
- **Finder Page** displays the category icon on the item card

## Business Rules and Logic

- System categories have no account owner (AccountId is null) -- they are shared across all users
- Custom categories have an AccountId and are private to that account
- Categories are self-referencing: a category with a ParentId is an L2 child
- L1 categories have associated icons (SVG line art, monochrome)
- The 10 system L1 categories are: Clothing, Bags, Electronics, School, Sports, Drinkware, Lunchware, Accessories, Music, My Stuff (catch-all)
- Items can be assigned to either an L1 or L2 category
- When displaying an item's category, if it has an L2 category, the display shows "L1 > L2" (e.g., "Bags > Backpack")
- Category names must be unique per account (custom) or globally (system)
- System categories are read-only for regular users (only an anonymous-accessible endpoint serves them)

## Inputs, Outputs, and Validation

- **List (authenticated)**: returns system categories + user's custom categories with item counts
- **List system (public)**: returns hierarchical structure of system categories with children
- **Create custom**: name (required), parent ID (optional) -- returns new category
- **Delete custom**: removes user's custom category -- 204

## Edge Cases and Error States

- Duplicate category name within same account returns 409 Conflict
- Deleting a system category is not possible (no endpoint)
- Categories with items assigned can still be deleted (items retain the category reference until updated)

## Dependencies

- [[Items]] -- each item is assigned one or more categories
- [[Dashboard]] -- category filter chips on item grid
- [[Finder Page]] -- category icon displayed on item card
- [[Print Templates]] -- category icons may appear on printed labels

## Gaps and Conflicts

- ⚠️ REQUIREMENTS.md (CAT-01) specifies "system-managed hierarchy" and the code seeds categories, but the seeded data is not version-controlled separately -- it is embedded in the database seed method
- ⚠️ DESIGN.md describes CategoryIcons as SVG with icon_url on L1 categories. Code uses inline SVG in a static helper class rather than stored URLs. The entity has no icon_url column.
- ⚠️ REQUIREMENTS.md allows items to have multiple categories, but the code primarily assigns one category per item (single CategoryId on the create/update endpoints). The data model has a many-to-many via ItemCategories but the API surface treats it as single-select.
