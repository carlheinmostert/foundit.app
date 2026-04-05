# QR Tag Design — Help

Design physical printed QR tags for FoundIt. This tool controls the layout,
colours, and shape variants for tags that get printed as stickers and labels.

---

## Zone Model

Every tag has 3 vertical zones with adjustable proportions:

| Zone | Default | Controls |
|------|---------|----------|
| **Banner** | 15% | Logo, brand name ("FoundIt.app"), tagline, colours |
| **QR Code** | 73% | QR size, centre logo, background colour, aspect ratio |
| **Name** | 12% | Family member name, font, with/without surname |

---

## Shape Variants

Tags render in 4 shapes, each with **With Name** and **Without Name** versions:

| Shape | Aspect Ratio | Use Case |
|-------|-------------|----------|
| **Square** | 1:1 | Default sticker format |
| **Landscape** | ~4:3 | Wide labels, luggage tags |
| **Portrait** | ~3:4 | Tall labels, bag tags |
| **Circle** | 1:1 | Round stickers |

---

## What You Can Do

### Preview tag designs
> "Preview tags"
> "Show tag designs"

Opens the Brand Config Tool with the QR Tag Design tab showing all 4 shapes.

### Workshop the design
> "Workshop tags"
> "Tweak the banner colour"
> "Change the name font"

Interactively edit tag parameters with live preview. All edits are safe —
published config is not affected until you explicitly publish.

### View config
> "Show tag config"

Displays the JSON config that controls all tag rendering parameters.

### Publish
> "Publish tag design"

Saves the current config as a versioned snapshot.

---

## Backend Connection

The tag design config drives two C# services:
- **BrandedQrService** — generates branded QR PNGs
- **PrintAssetService** — generates print-ready PDFs with bleed/crop marks
- **7 PrintTemplates** — 20mm to 100mm, squares and rectangles

---

## Key Files

| File | What it is |
|------|-----------|
| `brand-config-tool.html` | The Brand Config Tool (QR Tag Design is one tab) |
| `history/brand-config-tool-v*.html` | Previous versions |
| `published/` | Published config snapshots |

All files under `Brand/BMS/QR Generator Working Folder/`.
