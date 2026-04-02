# Categories -- Design

## Table of Contents

- [[#Technical Approach]]
- [[#Context Diagram]]
- [[#Data Model]]
- [[#Seeded System Categories]]
- [[#API Contracts]]
- [[#Component Structure]]
- [[#Key Decisions and Reasoning]]
- [[#Known Tech Debt]]

---

## Technical Approach

[Back to top](#table-of-contents)

Categories provide a two-level hierarchical classification for [[Items]]. The hierarchy uses a single self-referencing table with a nullable `ParentId` -- L1 categories have `ParentId = null`, L2 categories reference their L1 parent. Ownership is split by a nullable `AccountId`: null means the category is a system-managed seed available to all users, while a non-null value scopes the category to a single account as a custom category.

The API surface is split into two controllers. `CategoriesController` is authenticated and returns the union of system categories and the caller's custom categories as a flat list with item counts. `SystemCategoriesController` is anonymous and returns system categories only, pre-assembled into a hierarchical DTO with L1 parents containing nested L2 children arrays. This public endpoint serves the [[Finder Page]] and any marketing page that needs category information without authentication.

A separate join entity `ProductCategory` connects categories to [[Print Templates|PrintProducts]], encoding which print products are suitable for items in a given category. This is seeded alongside the categories -- for example, iron-on transfers are linked to Clothing categories only, while vinyl stickers are linked to all categories. This relationship drives the catalogue filtering in the print ordering flow.

## Context Diagram

[Back to top](#table-of-contents)

![[Diagrams/categories-context.svg]]

## Data Model

[Back to top](#table-of-contents)

### Category Entity

| Field | Type | Constraints |
|---|---|---|
| Id | Guid | PK |
| AccountId | Guid? | FK to [[Authentication\|Account]], null for system categories |
| ParentId | Guid? | Self-referencing FK, null for L1, Restrict delete |
| Name | string | Required, max 50 |
| CreatedAt | DateTime | Default `CURRENT_TIMESTAMP` |

**Table name**: `categories`

**Indexes**: Unique composite on `(AccountId, Name)` -- prevents duplicate names within the same scope (system or per-account).

**Relationships**:
- Category has optional Parent (self-referencing, many children per parent)
- Category has many Children (inverse of Parent)
- Category has many [[Items]] via the `item_categories` implicit join table (many-to-many)
- Category has many ProductCategories (link to [[Print Templates|PrintProduct]])

### ProductCategory Join Entity

| Field | Type | Constraints |
|---|---|---|
| CategoryId | Guid | Composite PK, FK to Category, cascade delete |
| PrintProductId | Guid | Composite PK, FK to PrintProduct, cascade delete |

**Table name**: `product_categories`

This is an explicit C# entity (`ProductCategory.cs`) with navigation properties to both `Category` and `PrintProduct`. Cascade deletes on both sides -- removing a category or a print product cleans up the join records.

### ItemCategory Join Table

| Column | Type | Notes |
|---|---|---|
| ItemId | Guid | Composite PK, FK to Item, cascade delete |
| CategoryId | Guid | Composite PK, FK to Category, cascade delete |

**Table name**: `item_categories`

Configured as an EF Core implicit join entity (no C# class) in `ItemConfiguration`. See [[Items]] for the full configuration.

## Seeded System Categories

[Back to top](#table-of-contents)

System categories are seeded via `SeedData.SeedCatalogueDataAsync` on application startup. They have `AccountId = null` and are shared across all accounts. The seed runs only once (gated by checking for existing `CreditBundles`).

**10 L1 categories**: Clothing, Bags, Electronics, School Supplies, Sports Equipment, Drinkware, Lunchware, Accessories, Musical Instruments, My Stuff (catch-all).

**L2 subcategories** (examples per L1):
- **Clothing**: School Uniform, Casual Wear, Sportswear, Outerwear, Swimwear
- **Bags**: Backpack, Lunch Bag, Sports Bag, Travel Bag
- **Electronics**: Laptop, Tablet, Phone, Headphones, Smartwatch
- **School Supplies**: Pencil Case, Calculator, Stationery Set
- **Sports Equipment**: Cricket Bat, Soccer Boots, Tennis Racket, Hockey Stick, Skateboard
- **Drinkware**: Water Bottle, Flask, Sippy Cup
- **Lunchware**: Lunch Box, Food Container
- **Accessories**: Watch, Sunglasses, Jewellery, Keys, Wallet
- **Musical Instruments**: Guitar, Violin, Recorder, Keyboard

**My Stuff** has no L2 subcategories -- it acts as a catch-all.

**Product-Category mappings** (also seeded):
- Vinyl Sticker -- all categories (universal)
- Iron-On Transfer -- Clothing and all Clothing L2 children
- Sewn-In Woven Label -- Clothing and all Clothing L2 children
- Clip-On Tag -- Bags, Bags L2 children, Accessories, Accessories L2 children

## API Contracts

[Back to top](#table-of-contents)

### CategoriesController (`v1/categories`)

All endpoints require authentication. Account ID is extracted from the JWT `sub`/`NameIdentifier` claim.

**GET /v1/categories** -- Returns `CategoryDto[]`. Includes system categories (AccountId is null) and the caller's custom categories. Each DTO includes an `ItemCount` reflecting how many items use that category. Sorted by Name ascending. Uses `AsNoTracking`.

**POST /v1/categories** -- Body: `CreateCategoryRequest`. Creates a custom category scoped to the caller's account. Duplicate name check is per-account (not global). Returns 201 with `CategoryDto` on success, 409 with ProblemDetails if name already exists for that account.

**DELETE /v1/categories/{id}** -- Deletes a custom category owned by the caller. Returns 204 on success, 404 if not found or not owned by the caller. Does not check for existing item assignments before deletion.

### SystemCategoriesController (`v1/system-categories`)

**GET /v1/system-categories** -- Anonymous access (`[AllowAnonymous]`). Returns `SystemCategoryDto[]` -- L1 categories only, each with a nested `Children` array of L2 `SystemCategoryDto`. Sorted alphabetically at both levels. The service loads all system categories in one query, builds the hierarchy in memory via a `ToLookup` on `ParentId`, and assigns computed `SortOrder` values based on alphabetical position.

### DTOs

**CategoryDto**: Id (Guid), Name (string), ItemCount (int), CreatedAt (DateTime). Used by the authenticated flat-list endpoint.

**SystemCategoryDto**: Id (Guid), Name (string), ParentId (Guid?), IconUrl (string? -- unused, always null), SortOrder (int -- computed, not persisted), Children (List of SystemCategoryDto). Used by the public hierarchical endpoint.

**CreateCategoryRequest**: Name (string, required, max 50). Validated via `[Required]` and `[MaxLength(50)]` data annotations.

## Component Structure

[Back to top](#table-of-contents)

**CategoriesController** -- REST controller at `v1/categories`. Authenticated CRUD for categories. Extracts account ID from JWT claims. Uses ProblemDetails for 409 (duplicate) and 404 (not found) error responses.

**SystemCategoriesController** -- REST controller at `v1/system-categories`. Anonymous read-only endpoint serving the hierarchical system category tree. Delegates entirely to `ICategoryService.GetSystemCategoriesAsync()`.

**ICategoryService / CategoryService** -- Business logic layer. `GetAllAsync(accountId)` returns a flat list of system + user categories with item counts. `GetSystemCategoriesAsync()` builds the L1/L2 hierarchy in memory. `CreateAsync(accountId, request)` checks for duplicate names within the account and creates the category. `DeleteAsync(accountId, categoryId)` removes a user-owned category.

**CategoryConfiguration** -- EF Core `IEntityTypeConfiguration<Category>`. Maps to `categories` table. Configures Name max-length (50), CreatedAt default, self-referencing Parent/Children relationship with `Restrict` delete behaviour, and unique composite index on `(AccountId, Name)`.

**ProductCategoryConfiguration** -- EF Core `IEntityTypeConfiguration<ProductCategory>`. Maps to `product_categories` table. Composite PK on `(CategoryId, PrintProductId)`. Cascade deletes on both FK sides.

**CategorySelector.razor** -- Compact dropdown-style component for selecting a single category. Shows a dashed-underline trigger button that expands into a floating picker panel. L1 categories render as an icon grid (44px tiles with SVG icons from `CategoryIcons`). Selecting an L1 that has children reveals L2 chip buttons below. Selecting an L1 with no children auto-collapses; selecting an L2 also auto-collapses. Re-clicking a selected L1 clears the selection. Display label shows "L1 > L2" breadcrumb format. Uses `aria-label`, `aria-pressed`, and `role="radiogroup"` for accessibility.

**CategoryManagement.razor** -- Multi-select chip component for assigning categories in the add/edit item flow. Renders all available categories as toggle chips with `role="checkbox"` and `aria-checked`. Includes a "+ Custom" button that reveals an inline text input for creating new categories via `POST /v1/categories`. Calls `IApiClient` directly. Supports keyboard interaction (Enter to create).

**CategoryIcons** -- Static helper class mapping category names to inline SVG strings (monochrome line art, `viewBox="0 0 24 24"`). Provides icons for all 10 L1 categories plus a default "+" icon for unknown categories and an "All" grid icon. `GetIcon(name)` performs case-insensitive lookup. `GetIconHtml(name, sizePx, withBackground)` wraps the SVG in a styled div for hero-size rendering.

## Key Decisions and Reasoning

[Back to top](#table-of-contents)

**Self-referencing table over separate L1/L2 tables.** Simpler schema, standard pattern for hierarchical data, and supports potential depth expansion without migration. The two-level limit is enforced by convention in the UI and seed data, not by a database constraint.

**System vs custom categories via nullable AccountId.** Avoids a separate table for system categories while cleanly separating ownership. The unique index on `(AccountId, Name)` allows different accounts to create categories with the same name, and the null AccountId scope covers system-wide uniqueness.

**Icons as inline SVG rather than stored URLs.** Eliminates a storage/CDN dependency, ensures icons load instantly without network requests, and keeps the icon set visually consistent. The `SystemCategoryDto` has an `IconUrl` property but it is never populated -- icons are resolved client-side by name via `CategoryIcons.GetIcon()`.

**Split controllers for authenticated and anonymous access.** The authenticated endpoint returns a flat list with item counts (useful for dashboard filtering). The anonymous endpoint returns a hierarchy (useful for display on the [[Finder Page]] and marketing pages). Different shapes for different consumers, rather than one endpoint trying to serve both.

**Restrict delete on parent self-reference.** Prevents accidental deletion of an L1 category that has L2 children. An L1 category must have its children removed first. This protects the hierarchy integrity.

**ProductCategory as explicit join entity.** Unlike ItemCategory (which is an EF Core implicit join), ProductCategory is a first-class C# entity with its own configuration. This was done because the product-category relationship is seeded with specific business logic (mapping product suitability to categories) and may need additional columns in the future.

**Flat list with item counts for authenticated endpoint.** The dashboard needs to know how many items are in each category for filter chip badges. Computing this in the query (via `c.Items.Count`) avoids a second round-trip. The trade-off is that custom categories with zero items still appear in the list.

## Known Tech Debt

[Back to top](#table-of-contents)

> [!review] Claude: Icon management requires code deployment
> Adding or renaming a system category requires updating the `CategoryIcons` static dictionary and redeploying. The `SystemCategoryDto.IconUrl` property exists but is never populated -- the original design intended icon URLs stored in the database, but the implementation uses client-side name-based lookup instead.

> [!review] Claude: Unique index is on (AccountId, Name) not (ParentId, Name)
> The unique composite index is on `(AccountId, Name)`, meaning two system categories cannot share a name at any level. A system L1 "Sports" and an L2 "Sports" under a different parent would conflict. This works today because the seed data uses distinct names, but it constrains future category naming. The previous spec incorrectly stated the unique constraint was on `(ParentId, Name)`.

> [!review] Claude: No admin endpoints for system category management
> System categories are seeded at startup and cannot be modified via the API. There are no admin endpoints for creating, updating, reordering, or deleting system categories. Changes require modifying `SeedData.cs` and redeploying -- and since the seed is gated by existing CreditBundles, changes to the seed method will not apply to databases that have already been seeded.

> [!review] Claude: Seed is gated by CreditBundles, not Categories
> `SeedCatalogueDataAsync` checks `if (await db.CreditBundles.AnyAsync()) return;` to determine whether to seed. This means if categories need to be re-seeded (e.g., adding new L1 or L2 categories), the entire catalogue seed must be re-run or a separate migration must be written. The gate is a proxy check, not a direct check on the categories table.

> [!review] Claude: Delete does not validate item assignments
> `DeleteAsync` removes a custom category without checking whether any items reference it. The item_categories join rows will be cascade-deleted, silently removing the category assignment from those items. There is no warning or confirmation flow.

> [!review] Claude: GetAllAsync returns flat list without hierarchy
> The authenticated endpoint returns categories as a flat list without ParentId or hierarchy information. The dashboard's `CategorySelector` component uses the `SystemCategoryDto` hierarchical endpoint instead. The flat `CategoryDto` endpoint is used by `CategoryManagement` for chip display, where hierarchy is not needed. This split means two different API calls for two different category UI components.

> [!question] Claude: Should CreateCategory support ParentId?
> `CreateCategoryRequest` only has a `Name` field. Custom categories cannot be created as L2 children of existing categories. The `ICategoryService.CreateAsync` method does not set `ParentId`. If the intent is for custom categories to always be flat (L1-only), this is correct but undocumented. If users should be able to create subcategories, the request DTO needs a `ParentId` field.

> [!question] Claude: Sports vs Sports Equipment naming inconsistency
> The `CategoryIcons` dictionary has entries for both "Sports" and "Sports Equipment" (mapping to the same SVG). The seeded L1 category is named "Sports Equipment". The previous spec listed "Sports" as the L1 name. This dual-mapping in the icon dictionary suggests a rename occurred but the old key was kept for backward compatibility.
