# QR Rendering — Technical Reference

This document describes the rendering algorithm used by the FoundIt branded QR code viewer.
All parameters are configurable via `qr-config.json`.

---

## QR Library

- **Library:** Kazuhiko Arase QR Code Generator (MIT licence)
- **Error correction:** Level H (30% recovery — required for centre motif overlay)
- **Type number:** Auto-detected based on data length

---

## Module Rendering

QR modules (the individual squares) are rendered as **rounded rectangles** instead of
sharp squares for a softer, branded feel.

- Cell size: `cs = size / moduleCount`
- Corner radius: `cs * 0.15`
- Each module is drawn as an individual `<rect>` with `rx`/`ry` set to the corner radius
- Module colour comes from `colors.module` in the config

---

## Centre Clearing

A circular area at the centre of the QR code is cleared to make room for the
Ring + Checkmark motif.

- **motifSizeRatio:** `0.24` — the motif circle radius as a fraction of total QR size
- **dotRadiusRatio:** `0.04` — individual dot radius as a fraction of total QR size
- Any QR module whose centre falls within the motif circle is removed before rendering

---

## Ring + Checkmark Motif

The centre motif consists of two elements: a ring of dots and a checkmark made of dots.

### Ring

The ring is a circle of evenly-spaced dots surrounding the checkmark.

- **logoR** = `size / 2 - dotR` — ring radius (slightly inset from QR edge of motif area)
- **gap** = `dotR * ringGapMultiplier` where `ringGapMultiplier = 2.5`
- **n** = `max(8, round(2 * PI * logoR / gap))` — number of dots, minimum 8
- Dots are placed at equal angular intervals around the circle
- Ring colour comes from `colors.ring` in the config

### Checkmark

The checkmark is drawn as dots distributed along a path defined by 3 control points.

- **checkmarkScale:** `0.75` — scales the checkmark relative to the motif area
- **checkmarkDotMultiplier:** `1.15` — checkmark dots are slightly larger than ring dots
- **checkmarkSpacing:** `2.2` — spacing multiplier between checkmark dots

The 3 control points define the checkmark shape:
1. **Start** — upper-left arm tip
2. **Vertex** — bottom junction point
3. **End** — upper-right arm tip (higher than start, longer arm)

**Path distribution:** Dots are distributed evenly along the **full path length** (start-to-vertex + vertex-to-end combined), NOT per-segment. This ensures even spacing across the bend.

Algorithm:
1. Calculate total path length: `len1 + len2` (both segments)
2. Determine dot count: `totalLen / (dotR * checkmarkSpacing * 2)`
3. For each dot position `t` along total length:
   - If `t < len1`: interpolate along segment 1 (start to vertex)
   - Else: interpolate along segment 2 (vertex to end)
4. Draw each dot as a filled circle

Checkmark colour comes from `colors.tick` in the config.

---

## Dot-Matrix Font

The tagline text (e.g. "FOUND | THAT") is rendered using a custom dot-matrix font.

### Character Grid

- Each character occupies a **5 wide x 7 tall** grid
- Each dot in the grid is rendered as a filled circle
- Spacing between characters: 1 column gap
- Font colour comes from `colors.tagline` in the config

### Positioning

- Text is rendered below the QR code
- `taglineY`: vertical offset from QR bottom edge
- `taglineDotRadius`: individual dot size for text
- `taglineSpacing`: multiplier for dot spacing within characters

### DOT_FONT Character Map

The full bitmap definitions for each supported character (1 = dot, 0 = empty):

```javascript
const DOT_FONT = {
  'A': [
    [0,1,1,1,0],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,1,1,1,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1]
  ],
  'B': [
    [1,1,1,1,0],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,1,1,1,0],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,1,1,1,0]
  ],
  'C': [
    [0,1,1,1,0],
    [1,0,0,0,1],
    [1,0,0,0,0],
    [1,0,0,0,0],
    [1,0,0,0,0],
    [1,0,0,0,1],
    [0,1,1,1,0]
  ],
  'D': [
    [1,1,1,1,0],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,1,1,1,0]
  ],
  'E': [
    [1,1,1,1,1],
    [1,0,0,0,0],
    [1,0,0,0,0],
    [1,1,1,1,0],
    [1,0,0,0,0],
    [1,0,0,0,0],
    [1,1,1,1,1]
  ],
  'F': [
    [1,1,1,1,1],
    [1,0,0,0,0],
    [1,0,0,0,0],
    [1,1,1,1,0],
    [1,0,0,0,0],
    [1,0,0,0,0],
    [1,0,0,0,0]
  ],
  'G': [
    [0,1,1,1,0],
    [1,0,0,0,1],
    [1,0,0,0,0],
    [1,0,1,1,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [0,1,1,1,0]
  ],
  'H': [
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,1,1,1,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1]
  ],
  'I': [
    [1,1,1,1,1],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [1,1,1,1,1]
  ],
  'J': [
    [0,0,1,1,1],
    [0,0,0,1,0],
    [0,0,0,1,0],
    [0,0,0,1,0],
    [0,0,0,1,0],
    [1,0,0,1,0],
    [0,1,1,0,0]
  ],
  'K': [
    [1,0,0,0,1],
    [1,0,0,1,0],
    [1,0,1,0,0],
    [1,1,0,0,0],
    [1,0,1,0,0],
    [1,0,0,1,0],
    [1,0,0,0,1]
  ],
  'L': [
    [1,0,0,0,0],
    [1,0,0,0,0],
    [1,0,0,0,0],
    [1,0,0,0,0],
    [1,0,0,0,0],
    [1,0,0,0,0],
    [1,1,1,1,1]
  ],
  'M': [
    [1,0,0,0,1],
    [1,1,0,1,1],
    [1,0,1,0,1],
    [1,0,1,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1]
  ],
  'N': [
    [1,0,0,0,1],
    [1,1,0,0,1],
    [1,0,1,0,1],
    [1,0,1,0,1],
    [1,0,0,1,1],
    [1,0,0,0,1],
    [1,0,0,0,1]
  ],
  'O': [
    [0,1,1,1,0],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [0,1,1,1,0]
  ],
  'P': [
    [1,1,1,1,0],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,1,1,1,0],
    [1,0,0,0,0],
    [1,0,0,0,0],
    [1,0,0,0,0]
  ],
  'Q': [
    [0,1,1,1,0],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,1,0,1],
    [1,0,0,1,0],
    [0,1,1,0,1]
  ],
  'R': [
    [1,1,1,1,0],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,1,1,1,0],
    [1,0,1,0,0],
    [1,0,0,1,0],
    [1,0,0,0,1]
  ],
  'S': [
    [0,1,1,1,0],
    [1,0,0,0,1],
    [1,0,0,0,0],
    [0,1,1,1,0],
    [0,0,0,0,1],
    [1,0,0,0,1],
    [0,1,1,1,0]
  ],
  'T': [
    [1,1,1,1,1],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0]
  ],
  'U': [
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [0,1,1,1,0]
  ],
  'V': [
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [0,1,0,1,0],
    [0,1,0,1,0],
    [0,0,1,0,0]
  ],
  'W': [
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,0,0,1],
    [1,0,1,0,1],
    [1,0,1,0,1],
    [1,1,0,1,1],
    [1,0,0,0,1]
  ],
  'X': [
    [1,0,0,0,1],
    [1,0,0,0,1],
    [0,1,0,1,0],
    [0,0,1,0,0],
    [0,1,0,1,0],
    [1,0,0,0,1],
    [1,0,0,0,1]
  ],
  'Y': [
    [1,0,0,0,1],
    [1,0,0,0,1],
    [0,1,0,1,0],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0]
  ],
  'Z': [
    [1,1,1,1,1],
    [0,0,0,0,1],
    [0,0,0,1,0],
    [0,0,1,0,0],
    [0,1,0,0,0],
    [1,0,0,0,0],
    [1,1,1,1,1]
  ],
  '.': [
    [0,0,0,0,0],
    [0,0,0,0,0],
    [0,0,0,0,0],
    [0,0,0,0,0],
    [0,0,0,0,0],
    [0,0,0,0,0],
    [0,0,1,0,0]
  ],
  '|': [
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0],
    [0,0,1,0,0]
  ],
  ' ': [
    [0,0,0,0,0],
    [0,0,0,0,0],
    [0,0,0,0,0],
    [0,0,0,0,0],
    [0,0,0,0,0],
    [0,0,0,0,0],
    [0,0,0,0,0]
  ]
};
```

---

## Configurable Parameters

All parameters are stored in `qr-config.json` and embedded in the viewer HTML.

| Parameter | Location | Default | Description |
|-----------|----------|---------|-------------|
| `version` | root | 1 | Config version, bumped on each publish |
| `slug` | root | — | Variant identifier (kebab-case) |
| `name` | root | — | Human-readable variant name |
| `colors.bg` | colors | `#080f1e` | Background colour |
| `colors.module` | colors | `#7fff4f` | QR module (square) colour |
| `colors.ring` | colors | `#ffffff` | Ring dot colour |
| `colors.tick` | colors | `#7fff4f` | Checkmark dot colour |
| `colors.tagline` | colors | `#ffffff` | Tagline text dot colour |
| `qr.errorCorrection` | qr | `H` | Error correction level (must be H for motif) |
| `qr.cornerRadius` | qr | `0.15` | Module corner radius as fraction of cell size |
| `motif.sizeRatio` | motif | `0.24` | Motif area radius as fraction of QR size |
| `motif.dotRadiusRatio` | motif | `0.04` | Dot radius as fraction of QR size |
| `motif.ringGapMultiplier` | motif | `2.5` | Gap between ring dots as multiple of dot radius |
| `motif.checkmarkScale` | motif | `0.75` | Checkmark size relative to motif area |
| `motif.checkmarkDotMultiplier` | motif | `1.15` | Checkmark dot size relative to ring dots |
| `motif.checkmarkSpacing` | motif | `2.2` | Spacing between checkmark dots |
| `tagline.text` | tagline | `FOUND \| THAT` | Text rendered in dot-matrix below QR |
| `tagline.y` | tagline | — | Vertical offset from QR bottom |
| `tagline.dotRadius` | tagline | — | Dot size for tagline text |
| `tagline.spacing` | tagline | — | Dot spacing multiplier for tagline |
| `font.charWidth` | font | `5` | Character grid width |
| `font.charHeight` | font | `7` | Character grid height |
| `font.charGap` | font | `1` | Columns between characters |

---

## Rendering Pipeline

### Canvas Preview (on-screen)
1. **Generate QR data** using Kazuhiko Arase library with error correction H
2. **Calculate layout** — module count, cell size, total dimensions
3. **Clear centre** — clip and clear modules within motif circle
4. **Draw modules** — rounded rectangles via canvas 2D context
5. **Draw ring** — evenly-spaced dots via `ctx.arc()`
6. **Draw checkmark** — dots along the 3-point path via `ctx.arc()`
7. **Draw tagline** — dot-matrix text via `ctx.arc()` per lit pixel
8. **Composite** — all elements on canvas

### Vector SVG Export (download/publish)
1. **Generate QR data** — same Kazuhiko Arase library
2. **`svgQR()`** — emit `<rect rx ry>` per dark module, skip modules inside motif clear radius
3. **`svgRingCheck()`** — emit `<circle>` per ring dot and checkmark dot
4. **`svgDotText()`** — emit `<circle>` per lit dot-matrix pixel
5. **Compose** — wrap in `<g transform="translate(...)">` groups, final `<svg>` wrapper
6. **No rasterization** — no canvas, no `toDataURL`, no base64, no `<image>` elements
