# Lockup Rendering — Technical Reference

Brand lockups are horizontal layouts: QR code on the left, dot-matrix text on the right.

---

## Layout Algorithm

Given a lockup height `h` (in retina pixels = displayHeight * 2):

```
motifPad   = h * paddingRatio        (0.08)
textZoneH  = h * textZoneRatio       (0.82)
dotSize    = textZoneH / 16
qrSize     = h                       (square, full height)
qrGap      = motifPad * 1.5
totalWidth = motifPad + qrSize + qrGap + textWidth + motifPad
```

### Text Positioning

```
nameHeight    = CHAR_H * dotSize
tagDotSize    = dotSize * taglineScale   (0.595)
tagHeight     = CHAR_H * tagDotSize
gapBetween    = dotSize * textGapRatio   (1.2)
totalTextH    = nameHeight + gapBetween + tagHeight
textY         = (h - totalTextH) / 2     (vertically centred)
```

Brand name: drawn at `dotSize`, colour from `colors.module`
Tagline: drawn at `tagDotSize`, colour from `colors.tagline`

---

## QR Code (Left Side)

The QR code is rendered at full lockup height with the Ring+Checkmark motif.
Same rendering as fi:BMS-qr — see `fi:BMS-qr/references/qr-rendering.md` for details.

---

## Configurable Parameters (brand-config.json)

| Group | Key | Default | Description |
|-------|-----|---------|-------------|
| lockup | paddingRatio | 0.08 | Left/right padding as fraction of height |
| lockup | textZoneRatio | 0.82 | Text layout height as fraction of total |
| lockup | taglineScale | 0.595 | Tagline dot size relative to name |
| lockup | textGapRatio | 1.2 | Vertical gap between name and tagline |
| sizes | (array) | [80,56,40,28] | Output heights in display pixels |

All other parameters (colours, motif, QR, text) are shared with fi:BMS-qr.
