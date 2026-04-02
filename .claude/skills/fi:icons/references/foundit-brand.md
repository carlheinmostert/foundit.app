# FoundIt Brand Reference — Icon System

This reference contains the brand tokens, CSS rendering rules, and integration specs
that govern how icons work in the FoundIt project. Read this file at the start of
every icon generation session.

---

## Design Tokens

| Token | CSS Variable | Value | Usage |
|-------|-------------|-------|-------|
| Navy (primary) | `--navy` | `#0d1f3c` | Text, backgrounds, icon stroke (small) |
| Navy 2 | `--navy2` | `#162440` | Darker navy variant |
| Black | `--black` | `#080f1e` | Deepest dark |
| Lime (accent) | `--lime` | `#7fff4f` | CTAs, active states, icon stroke (hero) |
| Lime 2 | `--lime2` | `#aaff3e` | Light lime variant |
| Lime 3 | `--lime3` | `#5dde20` | Hover/press lime |
| Cream | `--cream` | `#f5f0e8` | Page background |
| White | `--white` | `#ffffff` | Card backgrounds |
| Grey | `--grey` | `#8a8f9a` | Muted text |
| Red | `--red` | `#ff5555` | Lost state |
| Reward Gold | `--reward-gold` | `#FFC700` | Reward banners |

---

## Fonts

| Role | Family | Weights |
|------|--------|---------|
| Display / headers | Fraunces (serif) | 400, 600, 700, italic |
| Body / UI | DM Sans (sans-serif) | 300, 400, 500, 600, 700 |

Google Fonts import:
```
https://fonts.googleapis.com/css2?family=Fraunces:ital,wght@0,400;0,600;0,700;1,400&family=DM+Sans:wght@300;400;500;600;700&display=swap
```

---

## Icon Rendering Architecture

### Critical Rule: SVGs are colour-agnostic

Icons carry **no inline `fill` or `stroke` colour attributes**. The CSS applies colour
depending on the rendering context. This means every SVG must work with both navy stroke
on cream background AND lime stroke on navy background.

### CSS Rendering Rules (from app.css)

**Small icon in filter/selector (navy on cream):**
```css
.cat-icon-svg svg {
    width: 18px;
    height: 18px;
    stroke: var(--navy);    /* #0d1f3c */
    stroke-width: 1.5;
    fill: none;
}
```

**Hero icon (lime on navy):**
```css
.category-icon-hero {
    display: flex;
    align-items: center;
    justify-content: center;
    background: var(--navy);
    border-radius: 20%;
}
.category-icon-hero svg {
    width: 50%;
    height: 50%;
    stroke: var(--lime);    /* #7fff4f */
    stroke-width: 1.5;
    fill: none;
}
```

**Filter button container:**
```css
.cat-icon-btn {
    width: 36px;
    height: 36px;
    display: flex;
    align-items: center;
    justify-content: center;
}
.cat-icon-btn.active {
    background: var(--lime);
    border-color: var(--lime);
}
```

### Icon Usage Sizes

| Context | Container Size | SVG Rendered At | Where |
|---------|---------------|----------------|-------|
| Filter buttons | 36px | 18px | Dashboard toolbar |
| Selector tiles | 44px | 20px | CategorySelector grid |
| Item card (no photo) | 130px height | ~50% of container | ItemCard.razor |
| Finder page hero | 240px+ | 50% of container | Item.cshtml, ItemDetailPanel |

---

## SVG Construction Rules

1. **ViewBox:** Per-icon tight square viewBox (e.g. `12 14 76 76`) — NOT a fixed value.
   Each icon has its own viewBox that tightly wraps the drawn content with ~2px margin.
   The viewBox must be square (equal width and height) so the icon scales uniformly.
   No `width` or `height` attributes on the `<svg>` tag — CSS controls sizing per context.
2. **No inline colour overrides from CSS:** The charcoal style uses inline `fill="#1a1a1a"` on paths.
   CSS must NOT set `fill: none` or `stroke: var(--navy)` on these SVGs.
3. **Single-line format:** The SVG string must be a single line (no newlines) for the C# raw string literal
4. **Self-contained:** Each SVG is `<svg viewBox="x y w h">...</svg>` — no external references
5. **Filters are optional:** The charcoal grain filter (`url(#ch)`) and smudge filter (`url(#sm)`)
   can be included for large renderings but may need to be removed for small sizes (44px).
   Currently filters are removed from all icons for consistency.

---

## C# Integration Format

File: `src/FoundIt.Shared/Helpers/CategoryIcons.cs`

```csharp
public static readonly Dictionary<string, string> Icons = new(StringComparer.OrdinalIgnoreCase)
{
    ["Clothing"] = """<svg viewBox="12 14 76 76">...path data...</svg>""",
    ["All"] = """<svg viewBox="8 8 84 84">...path data...</svg>""",
};

private const string DefaultIcon = """<svg viewBox="10 10 80 80">...</svg>""";
```

- Dictionary uses `StringComparer.OrdinalIgnoreCase`
- Keys must match category names exactly
- **"All" is in the dictionary** — same as every other icon, accessed via `GetIcon("All")`
- `DefaultIcon` is a `private const` fallback — the only icon NOT in the dictionary
- Each SVG has its own tight viewBox (not a fixed value)
- No `width` or `height` attributes on SVG tags — CSS controls sizing
- SVG strings use C# raw string literals (`"""..."""`), one per line, single-line

---

## Key Files

| File | Purpose |
|------|---------|
| `src/FoundIt.Shared/Helpers/CategoryIcons.cs` | Icon SVG storage (C# dictionary) |
| `src/FoundIt.Web/wwwroot/app.css` | CSS rendering rules |
| `src/FoundIt.Web/Components/Shared/CategorySelector.razor` | Icon display in category picker |
| `src/FoundIt.Web/Components/Shared/ItemCard.razor` | Icon display in item cards |
| `src/FoundIt.Finder/Pages/Item.cshtml` | Icon hero on finder page |
| `Brand/Published Brand Config Tool/brand-config-tool.html` | Brand preview tool |

---

## Gallery Output Location

All generated HTML galleries and SVG exports go to:
```
Brand/Icon Generator Working Folder/
```
