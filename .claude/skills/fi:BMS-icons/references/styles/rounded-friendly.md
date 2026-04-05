---
name: Rounded & Friendly
slug: rounded-friendly
status: draft
description: >
  Bubbly, approachable icons with thicker strokes, generous corner radii, and rounded
  endpoints. Feels playful and safe — ideal for a kids/parents audience. Sits between
  the clean outline and bold solid styles in visual weight.
viewBox: "0 0 24 24"
colour_model: agnostic
  # Same as clean-outline — no inline colours; CSS applies navy/lime per context.
stroke_approach: stroke_attribute
  # Standard SVG stroke, but thicker (2.0–2.5) with round caps and joins everywhere.
shading: none
min_readable_size: 24px
  # Thicker strokes mean slightly less fine detail at very small sizes,
  # but the bold shapes compensate with stronger recognition.
gallery_theme: foundit_brand
---

# Rounded & Friendly — Style Reference

Bubbly, approachable icons with thick rounded strokes. Feels like a children's book
illustration — warm, safe, playful.

**Status: DRAFT** — This style has not been workshopped yet. The construction rules
below are a starting point. Use the workshop flow to refine with test icons before
generating a full set.

---

## The Core Idea

Rounded & friendly icons have three defining qualities:

1. **Thick, even strokes** — heavier than clean outline (2.0–2.5 vs 1.5)
2. **Fully rounded everything** — `stroke-linecap="round"`, `stroke-linejoin="round"`, generous `rx` values
3. **Simplified shapes** — fewer path segments, more curves, less angular geometry

---

## SVG Construction Rules

### ViewBox
`0 0 24 24` — same as clean outline for CSS compatibility.

### Stroke Weight
Heavier than clean outline. Two approaches:

**Option A — CSS-controlled (recommended for FoundIt integration):**
Keep SVGs colour-agnostic and add a CSS class that sets `stroke-width: 2.0` or `2.5`.
This requires a new CSS class (e.g. `.rounded-icon svg { stroke-width: 2.0; }`).

**Option B — Inline stroke-width:**
Set `stroke-width="2"` on SVG elements. Simpler but breaks the CSS-driven architecture
and means the same SVG renders differently from clean-outline icons.

### Rounding Rules
Every element must have rounded treatment:
```svg
<!-- Always include on the <svg> or a wrapper <g> -->
stroke-linecap="round"
stroke-linejoin="round"

<!-- Rectangles always have corner radius -->
<rect x="3" y="6" width="18" height="12" rx="3"/>  <!-- rx=3, not rx=2 -->
```

### Shape Simplification
Reduce path complexity compared to clean outline:
- Favour `<circle>` and `<rect rx>` over complex `<path>` data
- Use arcs (`A` command) instead of sharp corners in paths
- Maximum 2–3 distinct elements per icon (even fewer than clean outline)
- Larger minimum gaps between elements (~3px in 24×24 space)

---

## Design Principles

### Personality
These icons should feel like they're smiling. The curves and weight convey:
- Safety (no sharp edges)
- Approachability (chunky, easy to parse)
- Playfulness (slightly oversized proportions)

### Proportions
- Make objects slightly wider/rounder than realistic
- Exaggerate curves — a backpack strap should arc more than necessary
- Corners should feel pillowy, not just rounded

### Consistency
- Same stroke weight across ALL icons (2.0 or 2.5 — decide during workshop)
- Same corner radius on all rectangles (3 or 4 — decide during workshop)
- Same visual density — these should feel lighter than bold-solid but heavier than clean-outline

---

## Colour Rendering

Same as clean-outline — colour-agnostic SVGs with CSS-applied colours.
If using Option A (CSS class), the new class would be:
```css
.rounded-icon svg {
    stroke-width: 2.0;
    stroke-linecap: round;
    stroke-linejoin: round;
}
```

---

## Workshop Checklist

Before this style is marked as `ready`, these decisions need to be made:

- [ ] **Stroke weight**: 2.0 or 2.5? (render test icon at both weights, compare at 36px)
- [ ] **Corner radius**: rx=3 or rx=4? (compare on a rectangle-heavy icon like Lunchware)
- [ ] **CSS approach**: New CSS class, or inline stroke-width? (impacts integration)
- [ ] **Path simplification rules**: How much simpler than clean-outline? (compare Bags icon in both)
- [ ] **Min readable size**: Does 2.0 stroke still read at 18px? Or do we need 24px minimum?
- [ ] **Test at all 4 sizes**: 36px, 44px, 130px, 240px — does the weight feel right at each?

---

## Common Mistakes

- **Don't mix sharp and rounded corners** — everything must be rounded in this style
- **Don't keep clean-outline path complexity** — simplify shapes to match the heavier weight
- **Don't make strokes too thick** — above 2.5 in a 24×24 viewBox, shapes start to merge
- **Don't forget `stroke-linecap="round"`** — without it, line endpoints look flat and break the style
