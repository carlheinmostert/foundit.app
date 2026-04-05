# Logo — Help

Welcome to the FoundIt Logo Generator. This tool creates the company logo in five layouts:
- **Standalone** — QR code with dot-matrix name + tagline centred below
- **Inline** — QR code on the left, name + tagline on the right
- **Powered By** — "POWERED BY" above brand name, QR on left
- **Text Only** — dot-matrix brand name + tagline, no QR code
- **Checkmark Motif** — ring + checkmark circle, standalone brand mark

---

## Quick Start

Every command needs a **variant name**:

| Variant | Status | Published | Description |
|---------|--------|-----------|-------------|
| **brand-standard** | ready | -- | Lime on black (#080f1e) |
| **qrcodedesign** | ready | v2 | Lime on navy (#0d1f3c) |

---

## What You Can Do

### Preview
> "Preview brand-standard"

Opens the unified viewer with all five layouts, dynamic sliders, and background picker.

### Workshop a variant
> "Workshop brand-standard"
> "Tweak the qrcodedesign text spacing"

Interactive editing of parameters with live preview.

### Publish
> "Publish brand-standard"

Promotes workshop viewer to published folder with version history.

### Manage variants
> "List variants"
> "Add a new variant"

### View config
> "Config brand-standard"

---

## Rules

1. **Always name the variant.**
2. **Workshop is safe.** Published files untouched until explicit publish.
3. **One variant at a time.**

---

## Key Files

| File | What it is |
|------|-----------|
| `workshops/{slug}/qr-config.json` | Config source of truth |
| `workshops/{slug}/viewer.html` | Generated unified viewer |
| `published/{slug}.html` | Published output |
| `generate-viewer.py` | Regenerates viewer from config |

All files under `Brand/BMS/Logo Generator Working Folder/`.
