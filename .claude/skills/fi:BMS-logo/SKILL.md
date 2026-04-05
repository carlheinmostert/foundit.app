---
name: fi:BMS-logo
description: >
  Generate and manage the FoundIt company logo — standalone QR mark with dot-matrix name
  and tagline, plus inline layout (QR left, text right). Supports multiple colour variants
  with workshop viewers and embedded JSON config. Use when asked to create logos, preview
  the logo, workshop logo parameters, or publish logo SVGs to the app.
---

# FoundIt Logo Generator

Create the company logo in three layouts:
- **Standalone** — QR code with dot-matrix "FOUNDLY.APP" and tagline centred below
- **Inline** — QR code on the left, dot-matrix name + tagline on the right
- **Powered By** — like inline, but with "POWERED BY" above the brand name (for attribution on outward-facing screens like the Finder page footer)

Each colour variant has its own workshop viewer with embedded JSON config.
Part of the Brand Management System (fi:bms).

---

## Before You Start

1. **Read** `.claude/skills/fi:bms/SKILL.md` § "Shared Rules" — these apply to ALL BMS sub-skills
2. **Read** `references/lockup-rendering.md` — lockup layout algorithm, text positioning, configurable parameters
3. **Read** `references/qr-rendering.md` — standalone QR rendering algorithm, Ring+Checkmark motif, dot-matrix font
4. **Scan** `references/variants/` — know which colour variants exist and their status

---

## Help & Unqualified Invocations

If invoked without arguments (`/fi:BMS-logo`) or user asks for help:

1. **Read** `HELP.md` from this skill's directory
2. **Also output in chat:**
   - Variant table (name, status, published version)
   - The 6 main actions (preview lockup, preview QR, workshop, manage, publish, config)
   - The "always name the variant" rule
3. Do NOT proceed to any action — let the user read first

---

## Variant Qualification Rule

**Every request that references brand identity MUST specify which variant.**

If the user says "preview lockup" without naming a variant, ask:

> "Which variant are you working on? (e.g. brand-standard, dark-navy)"

---

## Entry Point — Interactive Menu

**Header:** `"Logo"`
**Question:** `"What would you like to do?"`

| Option | Label | Description |
|--------|-------|-------------|
| 1 | **Preview Lockup** | Show a variant's horizontal lockup viewer in the preview panel. |
| 2 | **Preview Standalone QR** | Show a variant's standalone QR code viewer (QR + tagline, no text layout). |
| 3 | **Workshop** | Tweak parameters — colours, text spacing, sizes — with live preview. |
| 4 | **Manage Variants** | Add, remove, or list colour variants. |
| 5 | **Publish** | Promote workshop to published folder with version history. |
| 6 | **View Config** | Show the embedded JSON config for a variant. |

---

## Routing Table

| User says... | Route to |
|-------------|----------|
| `/fi:BMS-logo` (nothing else) | Main Menu |
| "list variants" / "show variants" | List Variants |
| "preview brand-standard" / "show lockup" | Preview Lockup |
| "preview QR brand-standard" / "show QR" | Preview Standalone QR |
| "workshop brand-standard" / "tweak lockup" | Workshop |
| "add a variant" | Add Variant |
| "remove dark-navy" | Remove Variant |
| "publish brand-standard" | Publish |
| "config brand-standard" | View Config |

---

## Preview Lockup

1. Read variant `.md` from `references/variants/`
2. Show the viewer in the preview panel — read `Brand/BMS/Brand Identity Generator Working Folder/workshops/{slug}/brand-viewer.html`
3. If viewer doesn't exist, generate: `python3 generate-brand-viewer.py {slug}`

---

## Preview Standalone QR

1. Read variant `.md` from `references/variants/`
2. Show the viewer in the preview panel — read `Brand/BMS/Brand Identity Generator Working Folder/workshops/{slug}/qr-viewer.html`
3. If viewer doesn't exist, generate: `python3 generate-qr-viewer.py {slug}`

The standalone QR viewer shows the branded QR code (with Ring+Checkmark motif and
dot-matrix tagline) at multiple sizes without the horizontal lockup text layout.

---

## Workshop Flow

1. **Read** `workshops/{slug}/brand-config.json`
2. **Show current params** — colours, lockup ratios, sizes, text
3. **Ask what to change:**
   - Colours (bg, module, ring, tick, tagline)
   - Lockup layout (padding, text zone, tagline scale, text gap)
   - Text (brand name, tagline)
   - Sizes (add/remove lockup/QR heights)
   - QR settings (error correction, margin, corner radius)
   - Motif settings (ring dots, checkmark path, dot sizes)
4. **Edit** both `brand-config.json` and embedded JSON in viewer HTMLs
5. **Preview** — show viewer in the preview panel
6. **Iterate** until happy

Re-sync: `python3 generate-brand-viewer.py {slug}` and/or `python3 generate-qr-viewer.py {slug}`

---

## Add Variant

1. Gather: name, slug, colours, description
2. Create `references/variants/{slug}.md`
3. Create `workshops/{slug}/brand-config.json` and `workshops/{slug}/qr-config.json`
4. Run generators for both lockup and standalone QR viewers
5. Show viewers in the preview panel

---

## Remove Variant

1. Confirm with user
2. Delete `references/variants/{slug}.md`
3. Delete `workshops/{slug}/` folder
4. Published copies are NOT deleted

---

## Publish

Publishing exports the company logo SVGs into the app's static asset folder using
**variant-independent file names**. The app references `logo.svg` and `logo-inline.svg`
by fixed paths — it never knows which variant produced them. Republishing a different
variant simply overwrites the same files.

### Publish Process

1. **Confirm variant** — show which variant will be published and its current version
2. **Get description** from the user — what changed in this version
3. **Bump version** in `workshops/{slug}/qr-config.json` and `workshops/{slug}/brand-config.json`
4. **Generate fresh SVGs** at canonical export sizes:
   - Standalone: render QR + centred brand name + tagline at 400px, export as transparent SVG
   - Inline: render QR left + text right at 80px height, export as transparent SVG
5. **Archive previous published SVGs** — if `src/FoundIt.Web/wwwroot/brand/logo.svg` exists,
   copy both to `Brand/BMS/Brand Identity Generator Working Folder/publish-history/` with
   variant-stamped names: `{slug}-v{old}-logo.svg`, `{slug}-v{old}-logo-inline.svg`
6. **Copy new SVGs to app asset folder:**
   - `src/FoundIt.Web/wwwroot/brand/logo.svg`
   - `src/FoundIt.Web/wwwroot/brand/logo-inline.svg`
   - `src/FoundIt.Web/wwwroot/brand/logo-powered-by.svg`
   Create the `brand/` folder if it doesn't exist.
7. **Update variant reference** — bump `published_version` in `references/variants/{slug}.md`
8. **Commit** — stage all changed files and commit with message like
   `"Publish brand logo v{version} ({slug})"`. Do NOT push.

### Variant-Independent Naming

The published file names are always:
- `logo.svg` — standalone layout
- `logo-inline.svg` — inline layout

The app references these fixed paths. The variant name only appears in:
- The commit message (for traceability)
- The archived copies in `publish-history/` (for rollback)
- The variant `.md` file's `published_version` field

### Publish Summary

After publishing, output:
```
Published {slug} v{version} as active brand logo:
  -> src/FoundIt.Web/wwwroot/brand/logo.svg
  -> src/FoundIt.Web/wwwroot/brand/logo-inline.svg
  Archived: publish-history/{slug}-v{old}-logo.svg
  Committed: "Publish brand logo v{version} ({slug})"
```

---

## View Config

Read `<script type="application/json" id="brand-config">` from `brand-viewer.html`,
display formatted. For standalone QR config, read from `qr-viewer.html`.

---

## Working Folder

```
Brand/BMS/Brand Identity Generator Working Folder/
  foundthat-brand-assets.html    <- Legacy (do not modify)
  generate-brand-viewer.py       <- Generates lockup viewer from config JSON
  generate-qr-viewer.py          <- Generates standalone QR viewer from config JSON
  workshops/
    brand-standard/
      brand-config.json          <- Lockup config source of truth
      brand-viewer.html          <- Generated lockup viewer
      qr-config.json             <- Standalone QR config source of truth
      qr-viewer.html             <- Generated standalone QR viewer
    dark-navy/
      brand-config.json
      brand-viewer.html
      qr-config.json
      qr-viewer.html
  published/
    brand-standard.html
    dark-navy.html
  publish-history/
```

---

## Key Principles

1. **Two asset types, one skill.** Lockups and standalone QR codes share the same colour
   variants, motif rendering, and dot-matrix font. They live together.
2. **One variant at a time.** Each variant has its own config and viewers.
3. **Workshop is safe.** Edits don't touch published files until explicit publish.
4. **Keep JSON in sync.** Config files and embedded blocks must match.
5. **Version everything.** Every publish bumps the version and archives the previous.
6. **Don't hand-edit viewers.** Always use the Python generators.
7. **Scan the variants folder.** Never assume a hardcoded list.
