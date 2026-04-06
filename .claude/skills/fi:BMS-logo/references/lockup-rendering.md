# Lockup Rendering — Technical Reference

Brand lockups are horizontal layouts: QR code on the left, dot-matrix text on the right.
All layouts export as **pure vector SVG** — no canvas rasterization, no embedded PNGs.

---

## Layout Constants

```
TAG_RATIO       = 0.6375   — tagline size relative to name (used in standalone)
TAG_RATIO_SMALL = 0.4463   — 30% smaller tagline (used in inline, powered-by, text-only)
CHAR_W = 5, CHAR_H = 7, CHAR_GAP = 1  — dot-matrix font grid
```

---

## Standalone Layout

Given a QR size `px` from the slider:

```
nds           = px * 0.0104          (name dot size — 30% larger than original 0.008)
tagDotSize    = nds * TAG_RATIO      (tagline uses full TAG_RATIO here)
gapPull       = nds * 3              (pulls text closer to QR — 50% gap reduction)

totalW = max(qrWidth, nameWidth, tagWidth)
nameY  = qrHeight - gapPull
tagY   = nameY + nameHeight
totalH = tagY + tagHeight
```

Brand name and tagline are centred horizontally below the QR code.

---

## Inline Layout

Given a lockup height `h` from the slider:

```
charBlock    = CHAR_H + 2             (= 9)
totalScale   = charBlock * (1 + TAG_RATIO_SMALL)
nameDotSize  = h / totalScale
tagDotSize   = nameDotSize * TAG_RATIO_SMALL
qrPx         = h                      (square, full height)
gap          = max(3, h * 0.06)       (horizontal gap between QR and text)
```

QR on left, name + tagline stacked on right, vertically centred.

---

## Powered By Layout

Same as inline with an additional "POWERED BY" text row above the brand name:

```
PB_RATIO     = TAG_RATIO_SMALL * 0.7   (30% smaller than tagline)
totalScale   = charBlock * (PB_RATIO + 1 + TAG_RATIO_SMALL)
nameDotSize  = h / totalScale
tagDotSize   = nameDotSize * TAG_RATIO_SMALL
pbDotSize    = nameDotSize * PB_RATIO
```

Three text rows: POWERED BY (smallest), brand name (largest), tagline (medium).

---

## Text Only Layout

Same ratios as inline, without the QR code:

```
totalScale  = charBlock * (1 + TAG_RATIO_SMALL)
nameDotSize = h / totalScale
tagDotSize  = nameDotSize * TAG_RATIO_SMALL
```

Name + tagline centred, no QR.

---

## Vector SVG Export Pipeline

All exports produce pure vector SVGs using three builder functions:

| Builder | Output | SVG Elements |
|---------|--------|-------------|
| `svgDotText(text, dotSize, color, hPad)` | Dot-matrix text | `<circle>` per lit pixel |
| `svgRingCheck(cx, cy, size, dotR)` | Ring + checkmark motif | `<circle>` per dot |
| `svgQR(qr, sizePx)` | QR code with motif | `<rect rx ry>` per module + motif circles |

### QR Motif Transparency

QR modules whose centre falls within the motif clear radius are **skipped** (not emitted).
This gives genuinely transparent backgrounds — no bg-coloured circle overlay needed.

### SVG Composition

Each export builds a string of `<g transform="translate(x,y)">` groups wrapping the
builder output, then wraps in `<svg xmlns=... viewBox=...>`. No `<image>`, no `base64`,
no `xlink:href`, no `foreignObject`.

### Coordinate System

All SVG coordinates are in 1x logical space. No retina `*2` scaling — SVG is
resolution-independent. The `viewBox` dimensions come directly from slider values.

---

## Configurable Parameters (qr-config.json)

| Group | Key | Default | Description |
|-------|-----|---------|-------------|
| colors | bg | `#080f1e` | Background colour |
| colors | module | `#7fff4f` | QR module colour / brand name colour |
| colors | ring | `#ffffff` | Ring dot colour |
| colors | tick | `#7fff4f` | Checkmark dot colour |
| colors | tagline | `#ffffff` | Tagline text colour |
| qr | errorCorrection | `H` | Must be H for 30% recovery (motif overlay) |
| qr | margin | 2 | Quiet zone modules |
| qr | moduleCornerRadius | 0.15 | Corner radius as fraction of cell size |
| motif | sizeRatio | 0.24 | Motif area as fraction of QR size |
| motif | dotRadiusRatio | 0.04 | Dot radius as fraction of motif size |
| motif | ringGapMultiplier | 2.5 | Gap between ring dots |
| motif | checkmarkScale | 0.75 | Checkmark size relative to motif area |
| motif | checkmarkDotMultiplier | 1.15 | Checkmark dots slightly larger than ring dots |
| motif | checkmarkSpacing | 2.2 | Spacing between checkmark dots |
| text | brandName | `FOUNDLY.APP` | Dot-matrix brand name |
| text | tagline | `FOUND \| THAT` | Dot-matrix tagline text |
| sizes | (array) | [400,280,180] | Reference output sizes |
