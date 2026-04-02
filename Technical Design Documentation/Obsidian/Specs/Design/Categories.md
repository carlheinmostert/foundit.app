# Categories — Design

## Technical Approach

Categories use a self-referencing table for two-level hierarchy. System categories are seeded at database startup; user categories are created per-account. The API splits into authenticated (user's categories + system) and public (system-only, hierarchical) endpoints.

## Data Model

- **Category**: Id (Guid), AccountId (Guid FK nullable — null for system categories), ParentId (Guid FK nullable — null for L1), Name (string), CreatedAt.
- **Unique constraint**: (ParentId, Name) — prevents duplicate names within the same parent.
- System categories are identified by AccountId being null.
- L1 categories have ParentId null; L2 categories reference an L1 as parent.

## Seeded System Categories (10 L1)

Clothing, Bags, Electronics, School, Sports, Drinkware, Lunchware, Accessories, Music, My Stuff — each with relevant L2 subcategories (e.g., Clothing has Jackets, Shirts, Pants, Shoes, Hats; Bags has Backpack, Lunch Bag, Sports Bag, and others).

## API Contracts

- **GET /v1/categories** (authenticated) — returns flat list of system + user categories with [[Items|item]] counts.
- **GET /v1/system-categories** (public, anonymous) — returns hierarchical structure: L1 categories with nested L2 children array. Used by the [[Finder Page]] and marketing pages.
- **POST /v1/categories** (authenticated) — CreateCategoryRequest (name, parentId optional). Returns 201 or 409 if duplicate.
- **DELETE /v1/categories/{id}** (authenticated) — deletes user's custom category. Returns 204.

## Component Structure

- **CategoriesController**: authenticated CRUD.
- **SystemCategoriesController**: public read-only hierarchical endpoint.
- **CategoryService**: business logic with duplicate checking.
- **CategorySelector.razor** (dashboard): compact icon-grid for L1, expandable chips for L2.
- **CategoryManagement.razor** (dashboard): multi-select chips with custom category creation.
- **CategoryIcons** (static helper): inline SVG icons for each L1 category — monochrome line art.

## Key Decisions and Reasoning

- **Self-referencing table** over separate L1/L2 tables: simpler schema, supports potential depth expansion, standard pattern for hierarchical data.
- **System vs user categories via nullable AccountId**: avoids a separate table for system categories while cleanly separating ownership.
- **Icons as inline SVG** rather than stored URLs: eliminates a storage dependency, ensures icons load instantly, and keeps the icon set consistent. Trade-off: adding new icons requires a code change.
- **Two-level limit**: enforced by convention, not by schema. The UI only renders two levels but the data model could support deeper nesting.
- **Public system categories endpoint**: allows the [[Finder Page]] and marketing pages to display category information without [[Authentication]].

## Known Tech Debt

- Icon management via static helper class means new categories require code deployment.
- The original DESIGN.md specifies an icon_url column on L1 categories — this was not implemented; icons live in code.
- Admin endpoints for managing system categories are specified in DESIGN.md but not built (only read access exists).
