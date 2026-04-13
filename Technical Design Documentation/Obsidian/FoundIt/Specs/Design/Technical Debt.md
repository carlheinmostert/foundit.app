# Technical Debt Register

Items identified during code review 2026-04-13. Prioritised by impact.

---

## High Priority

### TagVariantPdfExporter duplicated across projects
- `src/FoundIt.Api/Services/TagVariantPdfExporter.cs` (332 lines)
- `src/FoundIt.Web/Components/Shared/TagVariantPdfExporter.cs` (332 lines)
- Only namespace differs. Violates no-duplicate-code rule.
- **Fix:** Create `FoundIt.TagRendering` shared project holding the renderer + QuestPDF/QRCoder deps. Both API and Web reference it.

### Brand SVGs duplicated
- `src/FoundIt.Web/wwwroot/brand/` (5 SVGs)
- `src/FoundIt.Api/Resources/brand/` (5 identical SVGs)
- If one changes, the other becomes stale.
- **Fix:** Single source of truth — either embedded resources in Shared, or MSBuild copy task syncing Web → API at build time.

---

## Medium Priority

### RelationshipNav items repeated 6 times
- Same 4-entry list (Details/Activities/Print/Order Prints) defined inline in: ItemForm, ItemActivitiesPage, SelfPrintPage, ItemTagPreview, ItemPrintOrderPage, ItemSelectProductsPage.
- **Fix:** Static helper `RelationshipNav.ForItem(itemId, activePage, activityCount, variantCount)`.

### SheetCssVars duplicated
- Identical CSS variable string builder in SelfPrintPage and PrePrintBatchPrint.
- **Fix:** Static `PrintSheetHelper.BuildCssVars(...)` accepting the raw values.

### Three-way component duplication (ItemForm / ItemModal / ItemDetailPanel)
- Toast infrastructure (`ShowToast`, `_toastVisible`, timer) — identical in all three.
- `HeroL1Display`, `ApiPhotoUrl`, `CurrencySymbol` properties — identical.
- `IsActive`/`IsLost`/`IsDraft` status checks — identical string parsing.
- Photo gallery markup — duplicated.
- Activity feed markup — duplicated between Modal and DetailPanel.
- Delete confirmation UI — near-identical.
- `LoadItemDetails` method — same fetch + try/catch structure.
- `PhotoPreview` / `DraftPhoto` records — same shape declared separately.
- **Fix:** Extract shared base class or utility services. Toast → `IToastService`. Status helpers → extension methods on `ItemDto`. Photo gallery → shared component.

### Dead state in ItemModal
- `_showSavedIndicator` — toggled but never displayed (replaced by toast).
- `_saveMode` enum — written but never read in template.
- `_creditsRemaining` — loaded but never displayed.
- `IsAddMode` — may be unreachable if modal is never used for new items.
- **Fix:** Delete all four.

### Stringly-typed status comparisons
- Batch status compared as `"Draft"`, `"Minted"` etc. despite `PrePrintBatchStatus` enum existing.
- `PrintMediaStatus` uses raw strings `"Generating"`, `"Ready"`, `"Failed"` with no enum.
- Item status uses string comparisons in `IsActive`/`IsLost`/`IsDraft`.
- **Fix:** Use `nameof(PrePrintBatchStatus.Draft)` or `ToString()` pattern. Create `PrintMediaStatus` enum.

---

## Lower Priority

### Unbounded SVG cache in TagVariantSvgRenderer
- `_cache` dictionary grows per unique QR payload per Blazor circuit.
- Pre-print batch rendering creates 1 entry per tag (never reused).
- **Fix:** Add LRU cap (e.g., 100 entries) or a `ClearCache()` method called after batch operations.

### Double item fetch (ItemPage + ItemForm)
- ItemPage fetches the item DTO for the breadcrumb, then ItemForm fetches the same item again.
- **Fix:** Pass pre-fetched DTO via `[Parameter]` or callback.

### N×2 render calls for batch ZIP generation
- `GeneratePrintMediaAsync` calls `RenderToSvg` + `RenderToPdf` per tag. For 1000 tags = 2000 full renders.
- The variant config is identical — only the QR payload changes.
- **Fix:** Template-and-swap: render once with placeholder QR, then composite per-tag QR codes. Or use `Parallel.ForEachAsync` for immediate relief.

### DOM explosion on batch print
- `TriggerPrint` sets `_previewOnly = false`, rendering ALL sheets into DOM before `window.print()`.
- For 1000+ tags this could OOM the browser tab.
- **Fix:** Server-side PDF generation for large batches, or paginated print.

### Finder URL fallbacks reference old domains
- `PrePrintBatchPrint.razor` falls back to `https://foundthat.app`.
- Should use the config-driven `FinderBaseUrl` everywhere with no hardcoded fallback domain.

---

## Resolved (2026-04-13)

- [x] Poll timer in PrePrintBatches.razor — added `IDisposable` + `Dispose()`
- [x] Hardcoded `http://found.it/t/` URLs in 3 files — replaced with `Configuration["FinderBaseUrl"]`
- [x] Silent error swallowing in batch render loop — added `_logger.LogWarning`
- [x] Duplicate `.batch-status` CSS in 2 Razor files — moved to `app.css`
- [x] Created `FinderUrls.TagUrl()` shared helper in `FoundIt.Shared`
