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

> "Which variant are you working on? (e.g. brand-standard, qrcodedesign)"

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
| "remove qrcodedesign" | Remove Variant |
| "publish brand-standard" | Publish |
| "config brand-standard" | View Config |

---

## Preview

1. Read variant `.md` from `references/variants/`
2. Show the unified viewer in the system browser — `Brand/BMS/Logo Generator Working Folder/workshops/{slug}/viewer.html`
3. If viewer doesn't exist, generate: `python3 generate-viewer.py {slug}`

The unified viewer contains all layouts in one page with dynamic size sliders:
Standalone QR, Inline, Powered By, Text Only, and Checkmark Motif.

---

## Workshop Flow

1. **Read** `workshops/{slug}/qr-config.json`
2. **Show current params** — colours, sizes, text, motif
3. **Ask what to change:**
   - Colours (bg, module, ring, tick, tagline)
   - Text (brand name, tagline)
   - Sizes (standalone QR sizes, inline layout heights)
   - QR settings (error correction, margin, corner radius)
   - Motif settings (ring dots, checkmark path, dot sizes)
4. **Edit** `qr-config.json` and regenerate viewer
5. **Preview** — show viewer in system browser
6. **Iterate** until happy

Re-sync: `python3 generate-viewer.py {slug}`

---

## Add Variant

1. Gather: name, slug, colours, description
2. Create `references/variants/{slug}.md`
3. Create `workshops/{slug}/qr-config.json`
4. Run `python3 generate-viewer.py {slug}`
5. Show viewer in system browser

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
3. **Bump version** in `workshops/{slug}/qr-config.json`
4. **Generate fresh SVGs** at canonical export sizes:
   - `logo.svg` — Standalone: QR + centred brand name + tagline at 400px, transparent
   - `logo-inline.svg` — Inline: QR left + text right at 80px height, transparent
   - `logo-powered-by.svg` — Powered By: "POWERED BY" + brand name + tagline at 80px
   - `logo-textonly.svg` — Text Only: dot-matrix brand name + tagline at 80px
   - `logo-motif.svg` — Checkmark Motif: ring + checkmark circle at 200px
5. **Save local copies** to `workshops/{slug}/published/`:
   - `logo.svg`, `logo-inline.svg`, `logo-powered-by.svg`, `logo-textonly.svg`, `logo-motif.svg`
   Create the `published/` subfolder if it doesn't exist.
6. **Archive previous published SVGs** — if `src/FoundIt.Web/wwwroot/brand/logo.svg` exists,
   copy all to `Brand/BMS/Logo Generator Working Folder/publish-history/` with
   variant-stamped names: `{slug}-v{old}-logo.svg`, `{slug}-v{old}-logo-inline.svg`, etc.
7. **Copy new SVGs to app asset folder:**
   - `src/FoundIt.Web/wwwroot/brand/logo.svg`
   - `src/FoundIt.Web/wwwroot/brand/logo-inline.svg`
   - `src/FoundIt.Web/wwwroot/brand/logo-powered-by.svg`
   - `src/FoundIt.Web/wwwroot/brand/logo-textonly.svg`
   - `src/FoundIt.Web/wwwroot/brand/logo-motif.svg`
   Create the `brand/` folder if it doesn't exist.
8. **Update variant reference** — bump `published_version` in `references/variants/{slug}.md`
9. **Commit** — stage all changed files and commit with message like
   `"Publish brand logo v{version} ({slug})"`. Do NOT push.

### Variant-Independent Naming

The published file names are always:
- `logo.svg` — standalone layout
- `logo-inline.svg` — inline layout
- `logo-powered-by.svg` — powered by layout
- `logo-textonly.svg` — text only layout
- `logo-motif.svg` — checkmark motif

The app references these fixed paths. The variant name only appears in:
- The commit message (for traceability)
- The archived copies in `publish-history/` (for rollback)
- The variant `.md` file's `published_version` field

### Publish Summary

After publishing, output:
```
Published {slug} v{version} as active brand logo:
  Local:    workshops/{slug}/published/ (5 SVGs)
  App:      src/FoundIt.Web/wwwroot/brand/ (5 SVGs)
  Archived: publish-history/{slug}-v{old}-*.svg
  Committed: "Publish brand logo v{version} ({slug})"
```

---

## View Config

Read `<script type="application/json" id="qr-config">` from `viewer.html`,
display formatted.

---

## Working Folder

```
Brand/BMS/Logo Generator Working Folder/
  foundthat-brand-assets.html    <- Legacy (do not modify)
  generate-viewer.py             <- Generates unified viewer from qr-config.json
  workshops/
    brand-standard/
      qr-config.json             <- Config source of truth
      viewer.html                <- Generated unified viewer
      published/                 <- Local copies of last publish
    qrcodedesign/
      qr-config.json
      viewer.html
      published/
  published/
    brand-standard.html
    qrcodedesign.html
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
