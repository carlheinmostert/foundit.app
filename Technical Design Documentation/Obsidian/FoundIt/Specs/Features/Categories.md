# Categories

## Table of Contents

- [[#What It Does]]
- [[#Who Uses It and When]]
- [[#Business Rules and Logic]]
- [[#Inputs, Outputs, and Validation]]
- [[#Edge Cases and Error States]]
- [[#Dependencies]]
- [[#Gaps and Conflicts]]

---

## What It Does

[Back to top](#table-of-contents)

Provides a two-level hierarchical classification system for [[Items]]. Level 1 (L1) categories are broad groups (Clothing, Bags, Electronics, etc.). Level 2 (L2) categories are optional subcategories nested under an L1 parent (e.g., Clothing > School Uniform, Bags > Backpack). The system ships with 10 seeded L1 categories and approximately 36 L2 subcategories covering common children's belongings. Users can also create flat custom categories scoped to their account.

Categories serve three purposes: organising items on the [[Dashboard]], displaying context on the [[Finder Page]] (via category icons), and filtering which [[Print Templates|print products]] are suitable for a given item (via the ProductCategory relationship).

## Who Uses It and When

[Back to top](#table-of-contents)

- **Account holders** select a category when creating or editing an [[Items|item]] -- via the CategorySelector icon grid (L1) and chip picker (L2)
- **Account holders** create custom categories from the CategoryManagement chip panel when the system hierarchy does not cover their item
- **Account holders** use category filter chips on the [[Dashboard]] to narrow the item grid to a single L1 category (L2 children are included automatically)
- **Finders** see the category icon on the [[Finder Page]] item card -- provides visual context for the lost item without revealing personal details
- **The print ordering flow** uses ProductCategory mappings to determine which print products (vinyl sticker, iron-on, sewn-in label, clip-on tag) are appropriate for items in a given category

## Business Rules and Logic

[Back to top](#table-of-contents)

### System vs Custom Categories
- System categories have `AccountId = null` -- they are shared across all users and read-only via the API
- Custom categories have a non-null `AccountId` and are private to that account
- The authenticated list endpoint returns both system and custom categories for the caller
- The anonymous endpoint returns only system categories in hierarchical form

### Hierarchy
- L1 categories have `ParentId = null`
- L2 categories reference an L1 parent via `ParentId`
- The schema supports arbitrary depth but the UI and seed data enforce exactly two levels
- Parent deletion is restricted (`DeleteBehavior.Restrict`) -- an L1 with children cannot be removed without first removing the children

### Naming and Uniqueness
- Category names must be unique within the `(AccountId, Name)` scope
- Two different accounts can have custom categories with the same name
- System categories (AccountId = null) share a single global namespace
- Name max length is 50 characters

### Category Assignment to Items
- Items reference categories via the `item_categories` many-to-many join table
- In practice, the UI and API treat this as single-select -- one category per item
- The API accepts a singular `CategoryId` (preferred) or a legacy `CategoryIds` list (obsolete)
- When displaying an item's category, the most specific level is preferred: an L2 is shown as "L1 > L2" breadcrumb format (e.g., "Bags > Backpack")

### Category Icons
- Each L1 category has an associated SVG icon (monochrome line art) resolved by name via the `CategoryIcons` static helper
- Icons are used in the CategorySelector grid, ItemCard display, and Finder Page
- Unknown or custom category names fall back to a default "+" circle icon
- An "All" grid icon is used for the unfiltered dashboard state

### Print Product Suitability
- The `ProductCategory` join maps which [[Print Templates|PrintProducts]] are appropriate for which categories
- Vinyl Sticker is universal (mapped to all categories)
- Iron-On Transfer and Sewn-In Woven Label are mapped to Clothing and its L2 children only
- Clip-On Tag is mapped to Bags, Bags L2 children, Accessories, and Accessories L2 children
- These mappings are seeded at startup and not editable via the API

## Inputs, Outputs, and Validation

[Back to top](#table-of-contents)

### List Categories (authenticated)
- **Input**: None (account ID from JWT)
- **Output**: `CategoryDto[]` -- flat list of system + user categories, each with `Id`, `Name`, `ItemCount`, `CreatedAt`
- **Sort**: Alphabetical by Name

### List System Categories (public)
- **Input**: None
- **Output**: `SystemCategoryDto[]` -- L1 categories with nested `Children` arrays, each with `Id`, `Name`, `ParentId`, `IconUrl` (always null), `SortOrder` (computed alphabetical index)
- **Sort**: Alphabetical at both L1 and L2 levels

### Create Custom Category (authenticated)
- **Input**: `Name` (required, max 50 characters)
- **Output**: `CategoryDto` with `Id`, `Name`, `ItemCount = 0`, `CreatedAt`
- **Validation**: Name is required, max 50 chars (data annotation). Duplicate name within the same account returns 409 Conflict with ProblemDetails.

### Delete Custom Category (authenticated)
- **Input**: Category ID (path parameter)
- **Output**: 204 No Content on success
- **Validation**: Category must exist and belong to the caller's account. Returns 404 if not found or not owned. No check for existing item assignments.

## Edge Cases and Error States

[Back to top](#table-of-contents)

- **Duplicate custom category name**: POST returns 409 Conflict with title "Duplicate category" and detail message including the name
- **Delete system category**: Not possible -- the delete endpoint filters by `AccountId == callerAccountId`, so system categories (AccountId = null) will never match and return 404
- **Delete category with items assigned**: Succeeds silently. The `item_categories` join rows are cascade-deleted, removing the category assignment from all affected items. No warning or confirmation.
- **Category name at exactly 50 characters**: Accepted (max length is inclusive)
- **Empty or whitespace name**: Rejected by `[Required]` validation at the model binding level (400 Bad Request)
- **Custom category with same name as system category**: Allowed -- the unique index is scoped by `AccountId`, and null (system) vs non-null (custom) are different scopes
- **Selecting L1 then deselecting**: Re-clicking a selected L1 tile in CategorySelector clears the selection entirely (both L1 and L2)
- **L2 selection without explicit L1 click**: Not possible in the UI -- the L2 chips only appear after selecting an L1

## Dependencies

[Back to top](#table-of-contents)

- [[Items]] -- items reference categories via the `item_categories` join table; the ItemDto includes `CategoryId`, `CategoryName`, `ParentCategoryName`, and `Categories` list
- [[Dashboard]] -- category filter chips on the item grid use L1 categories with automatic L2 child inclusion; CategorySelector is used in ItemModal for editing
- [[Finder Page]] -- displays the category icon on the item card for visual context
- [[Print Templates]] -- ProductCategory mappings control which print products appear for items in a given category
- [[Authentication]] -- custom categories are scoped to an Account via AccountId FK; the CategoriesController requires JWT authentication

## Gaps and Conflicts

[Back to top](#table-of-contents)

> [!question] Claude: Custom categories are flat only -- no subcategory support
> `CreateCategoryRequest` only contains `Name`. There is no `ParentId` field, so custom categories are always L1 (top-level). The entity supports hierarchy via `ParentId`, but the API does not expose it for creation. It is unclear whether this is intentional (custom categories should be simple) or a missing feature.

> [!question] Claude: IconUrl on SystemCategoryDto is always null
> The DTO has an `IconUrl` property that is never populated by the service. Icons are resolved client-side by name via `CategoryIcons.GetIcon()`. The property exists as a placeholder for a potential future database-driven icon system, but currently it is dead data on the wire.

> [!review] Claude: Many-to-many schema with single-select UI
> The `item_categories` join table supports multiple categories per item, but the UI (CategorySelector) and API (`CategoryId` singular field) treat assignment as single-select. The legacy `CategoryIds` list property is marked `[Obsolete]`. The schema is over-provisioned for current usage.

> [!review] Claude: No update endpoint for custom categories
> Users can create and delete custom categories but cannot rename them. There is no PATCH or PUT endpoint. To rename, a user must delete and recreate, which would remove the category from all assigned items.

> [!review] Claude: Seed data is not idempotent for categories
> The seed gate checks `CreditBundles.Any()`, not `Categories.Any()`. If the seed has already run, adding new L1 or L2 categories to `SeedData.cs` will not take effect. A separate migration or manual seeding script would be required.

> [!review] Claude: CategoryManagement and CategorySelector use different data shapes
> CategoryManagement consumes `CategoryDto` (flat, from authenticated endpoint). CategorySelector consumes `SystemCategoryDto` (hierarchical, from anonymous endpoint). Both are used on the Dashboard but fetched from different API endpoints. This means category-related data is loaded twice with different shapes.
