---
name: Bold & Solid
slug: bold-solid
status: draft
description: >
  High-contrast filled icons using solid shapes instead of strokes. Strong silhouettes
  that read clearly even at very small sizes. Modern, confident, graphic.
  Think: iOS SF Symbols "fill" variant or Material Symbols "filled" weight.
viewBox: "0 0 24 24"
colour_model: fill_based
  # Icons use `fill` instead of `stroke`. The CSS architecture needs adjustment:
  # instead of `stroke: var(--navy); fill: none;` it needs `fill: var(--navy); stroke: none;`
  # This is a different rendering model from clean-outline.
stroke_approach: filled_shapes
  # Shapes are solid fills, not stroked outlines.
  # Some detail lines may use thin strokes for interior features (cutouts, divisions).
shading: none
min_readable_size: 16px
  # Solid shapes have the strongest silhouette — readable even below 18px.
  # Best small-size performance of all styles.
gallery_theme: foundit_brand
---

# Bold & Solid — Style Reference

High-contrast filled icons. Shapes are solid masses, not outlines. Maximum impact,
maximum legibility at tiny sizes.

**Status: DRAFT** — This style has not been workshopped yet. The construction rules
below are a starting point. Use the workshop flow to refine with test icons before
generating a full set.

---

## The Core Idea

Bold & solid icons have three defining qualities:

1. **Filled shapes** — the icon IS the shape, not an outline of it
2. **Strong silhouette** — recognisable even as a tiny blob at 16px
3. **Negative space for detail** — interior features are cut out of the fill, not drawn on top

---

## SVG Construction Rules

### ViewBox
`0 0 24 24` — same grid as other styles.

### Fill-Based Rendering
```svg
<svg viewBox="0 0 24 24">
  <!-- Main shape is a filled path -->
  <path d="M6 2l-4 6 3 1.5V22h14V9.5L22 8l-4-6h-4a2 2 0 01-4 0H6z"/>
  <!-- Interior detail as a cutout or separate lighter element -->
</svg>
```

Unlike clean-outline where CSS sets `stroke: navy; fill: none`, bold-solid needs:
```css
.bold-icon svg {
    fill: var(--navy);       /* or var(--lime) for hero */
    stroke: none;
}
```

### Shape Construction Techniques

**Positive fill:**
The main body is a single filled `<path>` or compound shape.

**Negative cutouts (for interior detail):**
Use `fill-rule="evenodd"` to create holes inside filled shapes:
```svg
<path fill-rule="evenodd" d="
  M3 6h18v12a2 2 0 01-2 2H5a2 2 0 01-2-2V6z  <!-- outer shape -->
  M7 10h10v4H7z                                  <!-- inner cutout -->
"/>
```

**Accent strokes (sparingly):**
Thin white or background-colour strokes can separate elements within a filled shape:
```svg
<line x1="3" y1="10" x2="21" y2="10" stroke="currentColor" stroke-width="1" opacity="0.3"/>
```
Use these rarely — the style's strength is in solid masses, not details.

### Shape Simplification
Even more simplified than rounded-friendly:
- Each icon should be describable as 1–2 shapes maximum
- Favour compound paths with cutouts over multiple separate elements
- The silhouette should be the entire icon — imagine stamping it in ink

---

## Design Principles

### Silhouette Test
Cover the icon with a solid colour. If you can still identify what it represents,
the silhouette works. If not, simplify further.

### Negative Space
Interior detail comes from what's NOT filled:
- A laptop screen is a rectangle cut out of the laptop body
- A backpack's straps are gaps between the fill
- A watch face is a lighter circle inside the watch body

### Visual Weight
- All icons should have roughly the same visual mass (ink coverage)
- A thin tall icon (pencil) needs to be wider than realistic to match a chunky icon (backpack)
- Circular icons should fill slightly more of the grid than rectangular ones

### Corner Treatment
Decide during workshop:
- **Sharp corners**: More modern, geometric, graphic
- **Slight rounding (rx=1–2)**: Softer, less aggressive
- **Mix**: Sharp outer edges, rounded inner cutouts

---

## CSS Integration

This style requires different CSS from clean-outline. Two approaches:

**Option A — New CSS class:**
```css
.bold-icon svg {
    fill: var(--navy);
    stroke: none;
}
.category-icon-hero .bold-icon svg {
    fill: var(--lime);
}
```

**Option B — Dual-class toggle:**
Add a body class or data attribute that switches the icon rendering model:
```css
[data-icon-style="solid"] .cat-icon-svg svg {
    fill: var(--navy);
    stroke: none;
}
```

The approach should be decided during workshop.

---

## Workshop Checklist

Before this style is marked as `ready`, these decisions need to be made:

- [ ] **Corner treatment**: Sharp, slight rounding (rx=1–2), or mixed?
- [ ] **CSS approach**: New class, dual-class toggle, or something else?
- [ ] **Cutout technique**: `fill-rule="evenodd"` paths, or separate elements with `fill="white"`?
- [ ] **Detail level**: How much interior detail via negative space? (compare 2–3 options)
- [ ] **Visual weight balance**: Render all 10 L1 icons — does the set feel even?
- [ ] **Active state**: How does a filled icon look on a lime background? (may need colour inversion)
- [ ] **Test at all sizes**: Especially 36px — filled icons can feel heavy at small sizes

---

## Common Mistakes

- **Don't mix filled and outlined elements** — commit to the filled approach
- **Don't add too much interior detail** — the strength is simplicity; resist the urge to add lines
- **Don't forget the CSS change** — `fill: none` (current CSS) will make solid icons invisible
- **Don't make icons too dense** — leave some negative space; a solid blob is not an icon
- **Don't use the same paths as clean-outline** — these need to be redesigned as filled shapes, not just filled versions of the outline paths (which will look too heavy)
