# Review Dashboard

Consolidated view of all review comments, questions, and action items across specs. Each entry links to the source spec where the comment appears in context.

**How to use:** Add your response in the **Response** column. Set **Status** to `Answered` when done. Claude will process all `Answered` rows on the next `/fi:update-spec` run — applying your decisions to the specs and removing resolved entries.

## Questions

| Spec                                | Question                                                                                                                        | Response | Status |
| ----------------------------------- | ------------------------------------------------------------------------------------------------------------------------------- | -------- | ------ |
| [[Design/Tags and QR Codes]]        | ScanEvent.Message field exists in entity but is never populated by any code path                                                |          | Open   |
| [[Design/Tags and QR Codes]]        | Transfer changes AccountId immediately — method named "initiate" but performs instant irreversible transfer with no accept step |          | Open   |
| [[Design/Authentication]]           | Missing Register.razor page — Login links to /register but no target exists                                                     |          | Open   |
| [[Design/Authentication]]           | Soft-delete vs unique-index conflict on email re-registration                                                                   |          | Open   |
| [[Design/Print Templates]]          | PDF generation does not check tag status — Draft tags can generate PDFs                                                         |          | Open   |
| [[Design/Print Templates]]          | PrintOrderStatus has no cancelled/failed states                                                                                 |          | Open   |
| [[Design/Print Templates]]          | ProductTemplate uses surrogate Id PK with no unique constraint on (PrintProductId, PrintTemplateId) — allows duplicates         |          | Open   |
| [[Design/Items]]                    | Is ItemStatus.Found intended as a persistent state? Code never assigns it                                                       |          | Open   |
| [[Design/Items]]                    | Can a Draft item be marked Lost? No guard exists                                                                                |          | Open   |
| [[Design/Items]]                    | Can the lost/found cycle repeat indefinitely? No restriction in code                                                            |          | Open   |
| [[Design/Family Members]]           | CreateFamilyMemberRequest requires DisplayName but entity allows null                                                           |          | Open   |
| [[Design/Family Members]]           | Should there be a member limit per account?                                                                                     |          | Open   |
| [[Design/Family Members]]           | Should UI require reassignment of items before deleting a member?                                                               |          | Open   |
| [[Design/Dashboard]]                | Should server-side pagination replace client-side filtering?                                                                    |          | Open   |
| [[Design/Dashboard]]                | Should filter state persist in URL for shareability/back button?                                                                |          | Open   |
| [[Design/Categories]]               | Unique index is on (AccountId, Name) not (ParentId, Name) — previous spec was incorrect                                         |          | Open   |
| [[Design/Categories]]               | Custom categories cannot have subcategories — no ParentId in CreateCategoryRequest                                              |          | Open   |
| [[Design/Photos]]                   | EnableUserPhotos feature flag is disabled — when will it be turned on?                                                          |          | Open   |
| [[Design/Photos]]                   | Finder photo pipeline inconsistent with dashboard pipeline (no WebP, no thumbnail)                                              |          | Open   |
| [[Design/Photos]]                   | Missing tests for photo upload/delete/reorder                                                                                   |          | Open   |
| [[Design/Photos]]                   | Double-encoding quality loss — client JPEG then server WebP re-encode                                                           |          | Open   |
| [[Design/Photos]]                   | URL construction diverges between API and Finder (localhost fallback)                                                           |          | Open   |
| [[Design/Finder Page]]              | Report page does not guard against deleted accounts — missing AccountStatus.Deleted check                                       |          | Open   |
| [[Design/Finder Page]]              | Report POST uses query filters but display GET ignores them — inconsistent IgnoreQueryFilters usage                             |          | Open   |
| [[Design/Finder Page]]              | Item photos are loaded but never displayed — PhotoUrls populated but templates only render category icons                       |          | Open   |
| [[Design/Scan Events and Activity]] | GeoCity/GeoCountry fields never populated — no IP geolocation service                                                           |          | Open   |
| [[Design/Scan Events and Activity]] | Cascade delete on Tag→ScanEvent contradicts append-only audit trail intent                                                      |          | Open   |
| [[Design/Notifications]]            | INotificationQueue / NotificationBackgroundService is dead code — never called                                                  |          | Open   |
| [[Design/Notifications]]            | No SignalR client in Blazor app — hub pushes to zero subscribers                                                                |          | Open   |
| [[Design/Entity Standard Form Pattern]] | Family Members form needs refactoring: immediate create, 1500ms debounce, inline toast, cleanup                                |          | Open   |
| [[Design/Entity Standard Form Pattern]] | Tag Variants list needs refactoring from MudTable to card grid                                                                  |          | Open   |
| [[Design/Entity Standard Form Pattern]] | Tag Variant editor needs auto-save (remove Save button), immediate create, cleanup                                              |          | Open   |
| [[Design/Entity Standard Form Pattern]] | Inline toast CSS (modal-toast) needs extracting from ItemForm scoped CSS to app.css                                             |          | Open   |
| [[Design/Entity Standard Form Pattern]] | Relationship Navigator: shared component vs inline per entity?                                                                   |          | Open   |
| [[Design/Entity Standard Form Pattern]] | Item Activities tab needs refactoring from inline tab to sub-route `/items/{id}/activities`                                      |          | Open   |
| [[Design/Notifications]]            | Account.NotificationPrefs is completely unused                                                                                  |          | Open   |
| [[Design/Notifications]]            | Only Scan and Report types generated — OrderUpdate and System have no code path                                                 |          | Open   |

## Reviews

| Spec | Issue | Response | Status |
|------|-------|----------|--------|
| [[Design/Authentication]] | Registration does not check for soft-deleted accounts — query filter hides them but DB unique index would block re-registration | | Open |
| [[Design/Print Templates]] | ShowBrandText, ShowTagline, AllowName flags on PrintTemplate are never read by BuildPdf — effectively dead code | | Open |
| [[Design/Print Templates]] | No crop marks rendered in PDFs despite previous spec claiming they existed | | Open |
| [[Design/Print Templates]] | PrintOrder, PrintProduct, ProductCategory have full entity definitions but zero API surface — Order Prints button is placeholder | | Open |
| [[Design/Print Templates]] | BrandedQrService instantiated via new() instead of DI — blocks testability | | Open |
| [[Design/Items]] | Status transition guards incomplete — only UpdateReward validates current status | | Open |
| [[Design/Items]] | Found state sets Active in code but Found exists as unused enum value | | Open |
| [[Design/Items]] | Dashboard Add flow bypasses AddItemPanel entirely | | Open |
| [[Design/Items]] | Client-side sort (UpdatedAt) diverges from API sort (CreatedAt) | | Open |
| [[Design/Items]] | BulkCreate only processes legacy CategoryIds, not new singular CategoryId | | Open |
| [[Design/Items]] | LockedAt is deprecated dead weight in schema | | Open |
| [[Design/Items]] | Photo URL prefix and localhost fallback are hardcoded | | Open |
| [[Design/Items]] | Attention filter is client-side only — will not scale | | Open |
| [[Design/Family Members]] | No member limit per account | | Open |
| [[Design/Family Members]] | Delete does not pre-check for assigned items | | Open |
| [[Design/Family Members]] | Reassign allows same-member no-op | | Open |
| [[Design/Family Members]] | Reassign-then-delete is not atomic | | Open |
| [[Design/Family Members]] | Family page does not surface the reassign endpoint | | Open |
| [[Design/Dashboard]] | Add Item flow bypasses AddItemPanel — dead code from Dashboard perspective | | Open |
| [[Design/Dashboard]] | Client-side Attention filter has no API equivalent — requires fetching all items | | Open |
| [[Design/Dashboard]] | Sort order diverges: Dashboard uses UpdatedAt, API uses CreatedAt | | Open |
| [[Design/Dashboard]] | Photo URL has hardcoded localhost:5100 fallback | | Open |
| [[Design/Dashboard]] | No frontend tests for complex filter interactions | | Open |
| [[Design/Dashboard]] | Session restoration is fragile (GitHub issue #5) | Fixed: `GetAuthenticationStateAsync` now self-restores via `EnsureSessionRestoredAsync` — session restore runs before auth state is evaluated, eliminating the race condition | Resolved |
| [[Design/Dashboard]] | Orders/Settings pages are navigation stubs | | Open |
| [[Design/Categories]] | No update/rename endpoint for custom categories | | Open |
| [[Design/Categories]] | "Sports" vs "Sports Equipment" naming inconsistency between CategoryIcons and seed data | | Open |
| [[Design/Categories]] | Seed gated by CreditBundles not Categories — non-idempotent for category changes | | Open |
| [[Design/Categories]] | Delete silently cascade-removes item assignments without warning | | Open |
| [[Design/Photos]] | No backup/redundancy for local file storage | | Open |
| [[Design/Photos]] | Hardcoded localhost URLs in photo paths | | Open |
| [[Design/Photos]] | EnableUserPhotos feature flag disabled — photos effectively off | | Open |
| [[Design/Photos]] | No content-type validation on upload | | Open |
| [[Design/Photos]] | Finder photos stored raw (no WebP, no thumbnail) | | Open |
| [[Design/Photos]] | Delete is non-atomic — DB record removed but file deletion can fail silently | | Open |
| [[Design/Photos]] | No CDN or external storage — local filesystem only | | Open |
| [[Design/Photos]] | SortOrder gap risk after deletions | | Open |
| [[Design/Finder Page]] | Missing IP geolocation — ScanEvent geo fields always null | | Open |
| [[Design/Finder Page]] | No lazy loading on finder pages | | Open |
| [[Design/Finder Page]] | Shared DB context between Finder and API — no isolation | | Open |
| [[Design/Finder Page]] | Local filesystem photo storage blocks horizontal scaling | | Open |
| [[Design/Scan Events and Activity]] | Report page scan creation is not wrapped in try/catch — unlike Item page | | Open |
| [[Design/Scan Events and Activity]] | Finder photo upload is local-filesystem-only with TODO for S3 | | Open |
| [[Design/Notifications]] | Bell icon click handler is a no-op — _unreadCount hardcoded to 0 | | Open |
| [[Design/Notifications]] | No pagination, batching, deletion, or archive for notifications | | Open |

## To Do

| Spec | Action | Response | Status |
|------|--------|----------|--------|
