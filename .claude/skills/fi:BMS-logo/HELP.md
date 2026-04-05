# Logo — Help

Welcome to the FoundIt Logo Generator. This tool creates the company logo in two layouts:
- **Standalone** — QR code with dot-matrix name + tagline centred below
- **Inline** — QR code on the left, name + tagline on the right

---

## Quick Start

Every command needs a **variant name**:

| Variant | Status | Published | Description |
|---------|--------|-----------|-------------|
| **brand-standard** | ready | -- | Lime on black (#080f1e) |
| **dark-navy** | ready | -- | Lime on navy (#0d1f3c) |

---

## What You Can Do

### Preview a lockup
> "Preview brand-standard"

Opens the lockup viewer — horizontal layouts at all configured heights.

### Preview a standalone QR
> "Preview QR brand-standard"

Opens the standalone QR viewer — QR codes at multiple sizes with tagline.

### Workshop a variant
> "Workshop brand-standard"
> "Tweak the dark-navy text spacing"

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
| `workshops/{slug}/brand-config.json` | Lockup config source of truth |
| `workshops/{slug}/brand-viewer.html` | Generated lockup viewer |
| `workshops/{slug}/qr-config.json` | Standalone QR config source of truth |
| `workshops/{slug}/qr-viewer.html` | Generated standalone QR viewer |
| `published/{slug}.html` | Published output |
| `generate-brand-viewer.py` | Regenerates lockup viewer from config |
| `generate-qr-viewer.py` | Regenerates standalone QR viewer from config |

All files under `Brand/BMS/Brand Identity Generator Working Folder/`.
