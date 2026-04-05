---
name: fi:BMS-qr
description: >
  Design and configure QR tag layouts for FoundIt physical printed tags. Controls zone
  distribution (banner, QR code, name), shape variants (square, landscape, portrait,
  circle), aspect ratios, and all visual parameters. Workshop the tag design in the
  Brand Config Tool and publish configs that feed BrandedQrService and PrintAssetService
  in the C# backend.
---

# FoundIt QR Tag Design

Design physical printed QR tags for FoundIt. This skill manages the **QR Tag Design**
tab of the Brand Config Tool — configuring zone layout, shape variants, colours, text,
and the centre logo for tags that get printed as stickers and labels.

The QR Tag Design config drives `BrandedQrService` (PNG generation) and
`PrintAssetService` (print-ready PDFs with bleed/crop marks) in the C# backend.

---

## Before You Start

1. **Read** `.claude/skills/fi:bms/SKILL.md` § "Shared Rules" — these apply to ALL BMS sub-skills
2. **Read** `references/tag-design.md` — zone model, shape system, parameter inventory
3. **Read** `references/qr-rendering.md` — Ring+Checkmark motif algorithm, QR module rendering

---

## Help & Unqualified Invocations

If invoked without arguments (`/fi:BMS-qr`) or the user asks for help:

1. **Read** `HELP.md` from this skill's directory
2. **Also output in chat:**
   - The zone model (Banner / QR Code / Name)
   - The 4 shape variants (Square, Landscape, Portrait, Circle)
   - The main actions (preview, workshop, view config, publish)
   - With Name / Without Name modes
3. Do NOT proceed to any action — let the user read first

---

## Entry Point — Interactive Menu

**Header:** `"QR Tag Design"`
**Question:** `"What would you like to do?"`

| Option | Label | Description |
|--------|-------|-------------|
| 1 | **Preview Tag Designs** | Show current tag layouts in the preview panel — all 4 shapes. |
| 2 | **Workshop** | Tweak tag parameters — zones, colours, logo, text, aspect ratios — with live preview. |
| 3 | **View Config** | Show the current qrTag JSON config. |
| 4 | **Publish** | Promote the workshop config to published, with version history. |

---

## Routing Table

| User says... | Route to |
|-------------|----------|
| `/fi:BMS-qr` (nothing else) | Main Menu |
| "preview tags" / "show tag designs" | Preview |
| "workshop" / "tweak tags" / "edit tag design" | Workshop |
| "config" / "show config" / "tag config" | View Config |
| "publish" | Publish |

---

## Zone Model

Every QR tag is divided into 3 vertical zones:

```
┌─────────────────────┐
│      BANNER ZONE     │  heightPct (default 15%)
│  Logo + Title + Tag  │  — brand name, tagline, checkmark logo
├─────────────────────┤
│                      │
│    QR CODE ZONE      │  100% - banner - name (auto-calculated)
│                      │  — the actual QR code with optional centre logo
│                      │
├─────────────────────┤
│      NAME ZONE       │  heightPct (default 12%)
│   "Emma Johnson"     │  — family member name (optional, privacy toggle)
└─────────────────────┘
```

Zone distribution is controlled by two sliders (banner height + name height).
The QR code zone gets the remaining space. Constraint: banner + name ≤ 80%.

---

## Shape System

Tags render in **4 shape variants**, each with optional per-shape overrides:

| Shape | Key | Description |
|-------|-----|-------------|
| Square | `square` | Default 1:1 ratio |
| Landscape | `rectangleLandscape` | Wide format (default ratio 1.33) |
| Portrait | `rectanglePortrait` | Tall format (default ratio 0.75) |
| Circle | `circle` | Circular tag with curved banner |

Each shape has a **With Name** and **Without Name** version (8 total).
The user toggles between modes to see both sets.

**Shape overrides:** Any zone parameter can be overridden per shape without
affecting the global config. The workshop UI shows override badges and dots.

---

## Preview

Show the Brand Config Tool in the preview panel with the QR Tag Design tab active:

1. Read the current `brand-config-tool.html` from the working folder
2. Show in preview panel
3. Navigate to the QR Tag Design tab

Working folder: `Brand/BMS/QR Generator Working Folder/`

---

## Workshop Flow

Workshop mode edits the `qrTag` section of the Brand Config Tool's config.

### Workshop Process

1. **Open** the Brand Config Tool in the preview panel (`Brand/BMS/QR Generator Working Folder/brand-config-tool.html`)
2. **Read current config** — extract the `qrTag` section from the embedded config or localStorage
3. **Present zone summary** — show current values for each zone:
   - Banner: height, colour, logo size/position, title text/font/size, tagline
   - QR Area: background, QR size, centre logo toggle, aspect ratio
   - Name: font, size, colour, background, name display options
4. **Ask what to change** — let user pick zone or parameter
5. **Edit** — update the config JSON
6. **Preview** — show updated tag designs in all 4 shapes
7. **Iterate** — repeat until satisfied

### Parameter Reference

See `references/tag-design.md` for the complete parameter inventory with
types, defaults, min/max ranges, and DOM IDs.

---

## View Config

1. Read the `qrTag` section from the Brand Config Tool's config
2. Pretty-print the JSON with zone groupings
3. Present in a formatted code block

---

## Publish

Publishing saves the current workshop config as a versioned snapshot.

### Publish Process

1. **Read current config** from the Brand Config Tool
2. **Get description** from the user
3. **Bump version** in config
4. **Archive** — if a published config exists, copy to `publish-history/`
5. **Save** workshop config to `published/`
6. **Commit** — stage and commit (do NOT push)

---

## Working Folder

```
Brand/BMS/QR Generator Working Folder/
├── brand-config-tool.html         ← The Brand Config Tool (QR Tag Design is one tab)
├── history/
│   ├── brand-config-tool-v2.html  ← Previous versions of the tool
│   ├── brand-config-tool-v3.html
│   ├── ...
│   └── brand-config-tool-v6.html
├── published/                     ← Published config snapshots
├── publish-history/               ← Versioned archives
└── generate-qr-viewer.py          ← Legacy (may be repurposed or removed)
```

---

## Connection to C# Backend

The QR tag design config feeds two backend services:

### BrandedQrService (`src/FoundIt.Api/Services/BrandedQrService.cs`)
- Generates branded QR code PNGs (600px canvas)
- Uses QRCoder (Level H error correction) + SixLabors.ImageSharp
- Composites: background, QR modules, centre logo, brand text, tagline, optional name
- **Currently hardcoded** — brand params should eventually be read from published config

### PrintAssetService (`src/FoundIt.Api/Services/PrintAssetService.cs`)
- Generates print-ready PDFs using QuestPDF
- Reads `PrintTemplate` dimensions (mm), adds bleed area
- Centers branded QR image in content area
- Supports single-template and ZIP-all-templates downloads

### PrintTemplate Entity
7 seeded templates: 20mm-100mm squares and rectangles, each with flags for
`ShowBrandText`, `ShowTagline`, `AllowName`, and `BleedMm`.

### API Endpoints
- `GET /v1/tags/{id}/qr` — branded QR PNG (inline)
- `GET /v1/tags/{id}/qr/download` — branded QR PNG (download)
- `GET /v1/tags/{id}/print/{templateId}` — print-ready PDF
- `GET /v1/tags/{id}/print/all` — ZIP of all active template PDFs

---

## Key Principles

1. **Tag design, not brand identity.** This skill designs physical printed tags. Brand lockups and standalone QR previews live in `fi:BMS-brand`.
2. **Zone-based layout.** Every tag is Banner + QR Code + Name, with adjustable proportions.
3. **Shape overrides.** Each shape can override any global parameter without affecting others.
4. **With/Without Name.** Every shape has both modes — maps to the `ShowNameOnTag` privacy toggle.
5. **Workshop is safe.** Edits don't affect published config until explicit publish.
6. **Backend connection.** Published configs should eventually drive `BrandedQrService` — currently hardcoded.
