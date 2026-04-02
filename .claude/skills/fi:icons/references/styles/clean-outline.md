---
name: Clean Outline
slug: clean-outline
status: ready
description: >
  Minimal line-art icons using uniform-width strokes with no fill. The current default
  style in the FoundIt production system. Works at all sizes from 18px to 240px+.
  Colour-agnostic — CSS applies navy or lime depending on context.
viewBox: "0 0 24 24"
colour_model: agnostic
  # SVGs carry NO inline fill or stroke colour.
  # CSS applies: navy (#0d1f3c) for small contexts, lime (#7fff4f) for hero contexts.
  # This is the only style that integrates zero-friction with the current CSS architecture.
stroke_approach: stroke_attribute
  # Uses standard SVG stroke on <path>, <line>, <circle>, <rect> elements.
  # stroke-width is applied by CSS (currently 1.5), NOT inline on the SVG.
shading: none
min_readable_size: 18px
  # Designed to be legible at 18px (inside a 36px filter button).
gallery_theme: foundit_brand
  # Cream background (#f5f0e8), white cards, Fraunces + DM Sans typography.
---

# Clean Outline — Style Reference

Minimal stroke-based icons. This is the **current production style** in FoundIt.

---

## The Core Idea

Clean outline icons have three defining qualities:

1. **Uniform stroke weight** — every line is the same width (controlled by CSS, currently 1.5)
2. **No fill** — shapes are outlines only, letting the background show through
3. **Colour-agnostic** — the SVG contains zero colour information; CSS applies colour per context

---

## SVG Construction Rules

### Element Types
Use standard SVG primitives — pick whichever best represents the shape:
- `<path>` — complex shapes, curves, compound outlines
- `<circle>` — circular elements (watch faces, balls)
- `<rect>` — rectangular elements (screens, boxes) — use `rx` for rounded corners
- `<line>` — single straight lines (handles, dividers, steam lines)
- `<polyline>` — connected line segments (arrows, checkmarks)

### ViewBox
Always `0 0 24 24`. Every coordinate in the icon is within this 24×24 grid.

### Attributes — What to Include
```svg
<svg viewBox="0 0 24 24">
  <path d="M6 2l-4 6 3 1.5V22h14V9.5L22 8l-4-6h-4a2 2 0 01-4 0H6z"/>
</svg>
```

- `viewBox="0 0 24 24"` on the `<svg>` element — always
- `stroke-linecap="round"` — when curved or diagonal lines need soft endpoints
- `stroke-linejoin="round"` — when corners should be rounded (friendly feel)
- `rx` on `<rect>` — for rounded rectangles (use `2` as default radius)

### Attributes — What to NEVER Include
- `fill` — never (CSS controls this)
- `stroke` — never (CSS controls this)
- `stroke-width` — never (CSS controls this, currently `1.5`)
- `width` or `height` on the `<svg>` — never (container controls sizing)
- `class` or `style` — never (keep SVGs pure)
- `xmlns` — not needed for inline SVG in HTML

### Path Data Guidelines
- Keep paths simple — aim for the minimum number of points that reads clearly at 18px
- Prefer straight lines and simple arcs over complex bezier curves
- Leave breathing room — don't fill the entire 24×24 grid; keep 2–3px margin on all sides
- Test mentally: "Would I recognise this shape as a 18px thumbnail?"

---

## Design Principles

### Legibility at Small Sizes
Every icon must be recognisable when the SVG is rendered at **18px** inside a **36px** button.
This means:
- Maximum 3–4 distinct visual elements per icon
- No fine detail (buttons, patterns, text)
- Clear silhouette — the overall shape should be distinctive even as a blob
- Minimum gap between elements: ~2px in the 24×24 coordinate space

### Visual Consistency
All icons in the set must feel like they came from the same hand:
- Same effective stroke weight (controlled by CSS — currently 1.5)
- Same corner treatment (choose rounded or sharp, apply consistently)
- Same visual density — don't mix a 3-path icon with a 15-path icon
- Same margin/padding within the 24×24 grid

### Optical Balance
- Centre the visual mass, not the bounding box
- Tall thin icons (pencil) may need to be slightly larger to feel the same weight as wide icons (laptop)
- Circular icons (watch, ball) should be slightly larger than rectangular ones to feel equal

---

## Colour Rendering (CSS-driven)

The FoundIt CSS applies colour automatically:

**Small context (filter buttons, selector tiles, item cards):**
```css
.cat-icon-svg svg {
    stroke: var(--navy);    /* #0d1f3c */
    stroke-width: 1.5;
    fill: none;
}
```

**Hero context (finder page, detail panel):**
```css
.category-icon-hero svg {
    stroke: var(--lime);    /* #7fff4f */
    stroke-width: 1.5;
    fill: none;
}
```

**Active state (selected filter button):**
The button gets `background: var(--lime)` but the SVG stroke stays navy — creating
a lime-background + navy-icon combination.

---

## C# Integration Format

Single-line SVG in a raw string literal:
```csharp
["Clothing"] = """<svg viewBox="0 0 24 24"><path d="M6 2l-4 6 3 1.5V22h14V9.5L22 8l-4-6h-4a2 2 0 01-4 0H6z"/></svg>""",
```

Rules:
- Entire SVG on one line
- No newlines or extra whitespace inside the SVG
- No inline colour/stroke attributes
- Dictionary key matches category name exactly

---

## Gallery Theme — FoundIt Brand

```css
body { background: #f5f0e8; font-family: 'DM Sans', sans-serif; }
.card { background: #ffffff; border-radius: 12px; box-shadow: 0 2px 8px rgba(0,0,0,0.06); }
h1, h2, .category-name { font-family: 'Fraunces', serif; }
```

Each card shows the icon in both rendering contexts:
1. Navy stroke on white (small context simulation)
2. Lime stroke on navy background (hero context simulation)

---

## Font Pairing

Clean outline uses the standard FoundIt system fonts — no handwritten fonts needed.

### Title: DM Sans (600)
The default system body font. Clean, geometric, matches the precision of outline icons.

### Subtitle: DM Sans (400)
Same family, lighter weight.

### CSS Mapping — Dashboard Item Cards

| CSS Class | Role | Clean Outline Value |
|-----------|------|-------------------|
| `.card-title` | L1 category name next to icon | DM Sans 600, 17px, `var(--navy)` |
| `.card-subtitle` | Item name below category | DM Sans 400, 14px, `var(--grey)` |
| `.card-icon svg` | Icon rendering in card | `stroke: var(--navy); stroke-width: 1.5; fill: none` |
| `.category-icon-hero` | Hero icon background | `background: var(--navy)` |
| `.category-icon-hero svg` | Hero icon rendering | `stroke: var(--lime); stroke-width: 1.5; fill: none` |

---

## Common Mistakes

- **Don't add inline `fill` or `stroke`** — the CSS handles this; inline attributes will override CSS
- **Don't use `stroke-width` in the SVG** — CSS sets it to 1.5; inline values will conflict
- **Don't over-detail** — if it doesn't read at 18px, simplify
- **Don't fill the whole grid** — leave 2–3px breathing room on all sides
- **Don't mix rounded and sharp corners** — pick one and be consistent across the set
