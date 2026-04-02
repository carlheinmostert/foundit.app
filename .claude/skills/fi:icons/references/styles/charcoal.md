---
name: Charcoal / Gestural
slug: charcoal
status: ready
description: >
  Hand-drawn market-sketch style with tapered strokes, charcoal grain texture, and
  optional smudge+hatch shading. Evokes a street artist's sketchbook — organic, warm,
  premium. Best suited for hero/marketing contexts where icons are large (130px+).
viewBox: "0 0 100 100"
colour_model: inline
  # Icons carry their own fill colours (#1a1a1a charcoal on paper).
  # NOT colour-agnostic — CSS stroke/fill overrides will NOT work.
  # Requires its own rendering CSS or standalone usage.
stroke_approach: filled_shapes
  # Lines are built as filled <path> shapes that taper, NOT stroke on <path>.
shading: smudge_and_hatch
  # Light source: top-right. Shadows: bottom-left. Consistent across all icons.
min_readable_size: 80px
  # Charcoal grain and tapered strokes lose definition below ~80px.
  # Not suitable for 36px filter buttons without a simplified fallback.
gallery_theme: paper
  # Warm paper background (#FDFCF8), paper-stack box-shadow, hover tilt.
fonts:
  title: "Caveat"
  title_weight: "700"
  title_colour: "#2a2a2a"
  subtitle: "Karla"
  subtitle_weight: "400"
  subtitle_colour: "#888"
  google_import: "https://fonts.googleapis.com/css2?family=Caveat:wght@400;700&family=Karla:wght@400;500&display=swap"
  # Caveat: handwritten script that feels like quick charcoal/pen marks — loose,
  # slightly uneven baseline, natural pressure variation. Not too polished.
  # Karla: clean geometric sans-serif — legible, neutral, doesn't compete with
  # the handwritten title or the gestural icons.
---

# Charcoal / Gestural — Style Reference

## Creative Brief

A set of hand-drawn charcoal sketch icons on off-white paper. Each icon is drawn in the
style of a market street artist — quick, confident gestural strokes with natural pressure
variation. Strokes are thick where the charcoal first touches the paper and taper to a fine
point as the hand lifts, occasionally overshooting corners and endpoints. Lines are slightly
wobbly and imprecise, never mechanical or perfectly straight. Shading is achieved through a
combination of soft finger-smudged tonal masses in the shadow areas and loose diagonal
hatching lines layered on top. Light source is consistently top-right, so shadows and hatching
always fall to the bottom-left. The overall texture has visible charcoal grain — rough, fibrous
edges where the medium breaks up against the paper tooth. Monochrome — dark charcoal grey
(`#1a1a1a`) on warm white (`#FDFCF8`). No colour, no fill, no clean vector edges. The drawing
feels fast, skilled, and human.

---

## The Core Idea

Hand-drawn charcoal market-sketch icons with three defining qualities:

1. **Tapered strokes** — wide where charcoal presses down, narrowing to a point as the hand lifts
2. **Overshoot** — lines intentionally extend 4–8px past corners
3. **Grain texture** — SVG filter breaks up stroke edges, simulating real charcoal on paper

These are NOT achieved with simple SVG `stroke` on a `<path>`. They require **filled path shapes**.

---

## SVG Filter Stack (NOT CURRENTLY IN PRODUCTION)

> **Status:** Filters have been removed from all production icons for small-size
> compatibility (the grain destroys icons below ~80px). The filter documentation
> below is retained for future use — when a size-aware dual-rendering system is
> implemented, filters can be re-added for hero contexts (200px+) while keeping
> clean fills for small contexts (44px).

Define once in a global `<svg width="0" height="0" style="position:absolute">` block.
All icon `<g>` elements reference it with `filter="url(#ch)"`.

```svg
<filter id="ch" x="-20%" y="-20%" width="140%" height="140%">
  <!-- Step 1: generate grain noise — higher octaves for finer grain -->
  <feTurbulence type="fractalNoise" baseFrequency="0.65" numOctaves="5"
    seed="7" stitchTiles="stitch" result="grain"/>
  <!-- Step 2: aggressive alpha mask — more edge breakup than v1 -->
  <feColorMatrix type="matrix"
    values="0 0 0 0 0  0 0 0 0 0  0 0 0 0 0  0 0 0 -3.2 2.6"
    in="grain" result="gm"/>
  <feComposite operator="in" in="SourceGraphic" in2="gm" result="grained"/>
  <!-- Step 3: stronger displacement for hand wobble -->
  <feTurbulence type="fractalNoise" baseFrequency="0.015" numOctaves="3"
    seed="21" result="warp"/>
  <feDisplacementMap in="grained" in2="warp" scale="2.4"
    xChannelSelector="R" yChannelSelector="G" result="warped"/>
  <!-- Step 4: tighter blur — keeps grain visible -->
  <feGaussianBlur in="warped" stdDeviation="0.28"/>
</filter>
```

### Smudge filters (sit OUTSIDE the `filter="url(#ch)"` group)
```svg
<filter id="sm"  x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="6"/></filter>
<filter id="sm2" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="4.5"/></filter>
<filter id="sm3" x="-50%" y="-50%" width="200%" height="200%"><feGaussianBlur stdDeviation="3"/></filter>
```

---

## Tapered Stroke Construction

Instead of `stroke-width` on a `<path>`, build each line as a **filled shape**:

```svg
<!-- A vertical stroke: wide at top (4px), tapers to a point at bottom -->
<path d="
  M 50 20              <!-- start top-left of stroke -->
  C 49 20 48 20 48 21  <!-- widen slightly -->
  L 50 80              <!-- taper toward point — right edge -->
  L 52 21              <!-- left edge, mirror -->
  C 52 20 51 20 50 20  <!-- close back to start -->
  Z
" fill="#1a1a1a"/>
```

### Shorthand pattern for straight tapered strokes

For a stroke from point A to point B, width W at A tapering to 0 at B:
- Compute a perpendicular offset of W/2 at point A
- The filled shape is: [A-left] → [B-tip] → [A-right] → close

### Curved tapered strokes

Use cubic bezier curves for both edges, with control points that naturally narrow:
```svg
<path d="
  M 35 40           <!-- start left edge, thick -->
  C 33 30 34 22 35 18   <!-- curve left edge -->
  L 36 18           <!-- tip (1px wide at top) -->
  C 37 22 37 30 37 40   <!-- curve right edge back down -->
  Z
" fill="#1a1a1a"/>
```

---

## Overshoot

At corners, the stroke should extend 4–8px past the turn point:

```svg
<!-- Corner: horizontal meets vertical — overshoot both -->
<!-- Horizontal stroke ends at x=82, but path goes to x=86 -->
<!-- Vertical stroke starts at y=38, but path comes from y=34 -->
```

Simulate by adding extra length to path endpoints before tapering to nothing.

---

## Shading System — Mix (Smudge + Hatch)

### Light source
Always top-right. Shadows always fall bottom-left. Consistent across ALL icons.

### Layer order (bottom to top)
1. Smudge ellipses (blurred, low opacity, outside filter group)
2. `<g filter="url(#ch)">` — everything inside gets the charcoal effect
3. Inside that group: hatching lines first, then outlines on top

### Smudge ellipses
Place 2–3 overlapping blurred ellipses at the shadow side:
```svg
<ellipse cx="26" cy="66" rx="12" ry="22" fill="#333" opacity="0.09" filter="url(#sm)"/>
<ellipse cx="20" cy="50" rx="7" ry="12" fill="#333" opacity="0.08" filter="url(#sm2)"/>
<ellipse cx="38" cy="74" rx="8" ry="7" fill="#333" opacity="0.07" filter="url(#sm2)"/>
```

Position smudges: cx ~20–30% from left edge, cy ~60–75% from top. Adjust per icon shape.

### Hatching lines
Diagonal lines at ~45°, bottom-left to top-right, clipped to the icon body:
```svg
<clipPath id="icon-body-clip">
  <path d="... icon outline path ..."/>
</clipPath>

<g clip-path="url(#icon-body-clip)" opacity="0.15">
  <line x1="17" y1="60" x2="40" y2="41" stroke="#111" stroke-width="1.1" stroke-linecap="round"/>
  <line x1="17" y1="70" x2="50" y2="41" stroke="#111" stroke-width="1.0" stroke-linecap="round"/>
  <line x1="17" y1="80" x2="58" y2="41" stroke="#111" stroke-width="0.9" stroke-linecap="round"/>
  <line x1="22" y1="86" x2="66" y2="44" stroke="#111" stroke-width="0.8" stroke-linecap="round"/>
  <line x1="17" y1="50" x2="28" y2="41" stroke="#111" stroke-width="1.2" stroke-linecap="round"/>
  <line x1="17" y1="44" x2="20" y2="41" stroke="#111" stroke-width="1.3" stroke-linecap="round"/>
</g>
```

Hatching rules:
- Stroke widths decrease from 1.3 → 0.7 moving away from the shadow corner
- Group opacity: 0.13–0.16 (subtle, not overwhelming)
- Lines go lower-left to upper-right at ~45°
- Denser clustering near bottom-left corner

---

## Colour Values

| Purpose | Value |
|---------|-------|
| Primary stroke / fill | `#1a1a1a` |
| Secondary / details | `#2a2a2a` or `#333` |
| Faint detail lines | `#444`, opacity 0.3–0.6 |
| Smudge blobs | `#333`, opacity 0.07–0.09 |
| Hatching lines | `#111`, opacity via group |
| Paper background | `#FDFCF8` |
| Page background | `#EDEBE4` |

---

## Gallery Theme — Paper Stack

```css
.card {
  background: #FDFCF8;
  border-radius: 3px;
  box-shadow: 1px 1px 0px #ddd, 2px 2px 0 #e8e5dd, 0 4px 24px rgba(0,0,0,0.06);
}
.card:hover {
  transform: translateY(-4px) rotate(0.3deg);
  box-shadow: 1px 1px 0px #ccc, 4px 4px 0 #dedad2, 0 14px 36px rgba(0,0,0,0.1);
}
```

Paper-stack box-shadow. Hover `rotate(0.3deg)` feels like picking up a card.

---

## Font Pairing

The charcoal style pairs with fonts that feel hand-made — not rigid or mechanical.

### Title: Caveat (700)
A handwritten font with natural baseline variation and loose letterforms. Feels like
someone jotted a label under their sketch with the same charcoal stick. Use at
`#2a2a2a` (slightly lighter than the icon's `#1a1a1a`) so it doesn't compete with
the icon itself.

### Subtitle: Karla (400)
A clean geometric sans-serif for secondary text (subcategories, labels). Legible,
neutral, and modern — it provides structure without fighting the handwritten title
or the gestural icons. Use at `#888` for a quiet, recessive feel.

### Google Fonts Import
```html
<link href="https://fonts.googleapis.com/css2?family=Caveat:wght@400;700&family=Karla:wght@400;500&display=swap" rel="stylesheet">
```

### Why These Fonts
- **Caveat** has pressure variation in its strokes that mirrors the tapered charcoal marks
- It's legible at small sizes (unlike many script fonts) but still feels informal
- **Karla** is the neutral counterweight — geometric enough to feel modern but warm
  enough not to clash with the hand-drawn aesthetic
- Together they create a "sketchbook with printed labels" feel

### CSS Mapping — Dashboard Item Cards

The fonts apply to the item card (no-photo state) where the icon sits next to the
item name. These are the only two classes that change per icon style — the rest of
the system typography (headers, nav, forms) stays as Fraunces/DM Sans.

| CSS Class | Role | Charcoal Value | Default (clean-outline) |
|-----------|------|---------------|------------------------|
| `.card-title` | L1 category name next to icon | Caveat 700, 22px, `#2a2a2a` | DM Sans 600, 17px, `var(--navy)` |
| `.card-subtitle` | Item name below category | Karla 400, 13px, `#888` | DM Sans 400, 14px, `var(--grey)` |
| `.card-icon svg` | Icon rendering in card | `overflow: visible` (no stroke/fill override) | `stroke: var(--navy); stroke-width: 1.5; fill: none` |
| `.category-icon-hero` | Hero icon background | `background: #FDFCF8` (warm paper) | `background: var(--navy)` |
| `.category-icon-hero svg` | Hero icon rendering | `overflow: visible` | `stroke: var(--lime); stroke-width: 1.5; fill: none` |

**When switching icon styles**, swap these 5 CSS declarations. Everything else stays the same.

Add Caveat + Karla to the Google Fonts import in `App.razor`:
```
&family=Caveat:wght@400;700&family=Karla:wght@400;500
```

---

## Common Mistakes

- **Don't use `stroke` for gestural lines** — use filled tapered path shapes
- **Don't put smudge ellipses inside the `filter="url(#ch)"` group** — they sit outside/behind
- **Don't make hatching too dark** — group opacity >0.2 looks overdone
- **Don't make all lines the same weight** — vary 1.3 → 0.7 across shadow area
- **Don't forget the light source** — every icon, shadows bottom-left
- **Don't skip the `clipPath`** — hatching without clipping bleeds outside the icon shape

---

## FoundIt Integration Notes

This style uses `viewBox="0 0 100 100"` and inline colours, which differs from the
current `CategoryIcons.cs` system (`0 0 24 24`, colour-agnostic). To integrate:

- The C# dictionary entries will contain the full SVG including fill colours
- CSS rules in `app.css` (`.cat-icon-svg svg`, `.category-icon-hero svg`) that set
  `stroke` and `fill: none` will need overrides or a new CSS class
- Consider a dual-icon approach: charcoal for hero contexts, simplified outline for small contexts
- Minimum readable size is ~80px — **not suitable for 36px filter buttons** without simplification
