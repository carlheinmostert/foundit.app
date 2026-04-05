---
name: fi:bms
description: >
  Brand Management System hub. Lists and audits all BMS sub-skills (fi:BMS-icons, fi:BMS-qr, fi:BMS-logo),
  enforces shared brand tokens, and routes to the right sub-skill. Use when asked about brand
  management, brand audit, brand tokens, or to see an overview of all brand tools.
---

# FoundIt Brand Management System

Hub skill for the FoundIt Brand Management System. Coordinates sub-skills that generate
brand assets (icons, QR codes, brand identity), enforces shared design tokens, and provides
audit and navigation across the entire brand toolchain.

---

## Before You Start

1. **Read** `references/foundit-brand.md` — canonical brand tokens (colours, fonts, dot-matrix font, text constants)
2. **Read** `references/sub-skills.md` — registry of all BMS sub-skills with status and folder locations

---

## Help & Unqualified Invocations

If the skill is invoked without any qualification (e.g. just `/fi:bms` with nothing else),
or the user asks for help ("brand help", "BMS help", "what brand tools are there"):

1. **Read** `HELP.md` from this skill's directory using the Read tool
2. **Also output a short summary in chat** covering:
   - The sub-skills table (name, status, description)
   - The 3 main actions (view tokens, audit, navigate to sub-skill)
   - A prompt like: "What would you like to do? Pick an action or name a sub-skill."
3. Do NOT proceed to any action — let the user read the help first

---

## Entry Point — Interactive Menu

When this skill is invoked, present the BMS dashboard. First show the sub-skills table:

```
BMS Sub-Skills:

| Skill            | Command       | Status  | Description                              |
|------------------|---------------|---------|------------------------------------------|
| Icon Generator   | fi:BMS-icons  | ready   | SVG icons for item categories            |
| QR Tag Design    | fi:BMS-qr     | ready   | Physical printed tag layouts (shapes, zones, print config) |
| Logo   | fi:BMS-logo  | ready   | Brand lockups and standalone QR previews |
```

Then present 3 actions using AskUserQuestion:

**Header:** `"Brand Management System"`
**Question:** `"What would you like to do?"`

| Option | Label | Description |
|--------|-------|-------------|
| 1 | **View Brand Tokens** | Show the shared colour palette, font stack, dot-matrix font spec, and brand text constants. |
| 2 | **Audit** | Check consistency across all sub-skills — variant registries, working folders, brand token alignment. |
| 3 | **Navigate to Sub-Skill** | Route to fi:BMS-icons, fi:BMS-qr, or fi:BMS-logo for hands-on work. |

---

## Routing Table

| User says... | Route to |
|-------------|----------|
| `/fi:bms` (nothing else) | Entry Point menu |
| "brand tools" / "brand management" / "BMS" | Entry Point menu |
| "brand tokens" / "show tokens" / "colours" / "fonts" | Tokens section |
| "audit" / "check brand" / "consistency check" | Audit section |
| "icons" / "icon generator" / "fi:BMS-icons" | Invoke fi:BMS-icons skill |
| "QR" / "QR codes" / "fi:BMS-qr" | Invoke fi:BMS-qr skill |
| "brand identity" / "lockups" / "fi:BMS-logo" | Invoke fi:BMS-logo skill |
| "dot-matrix" / "pixel font" | Tokens section (dot-matrix subsection) |
| "working folders" / "folder structure" | Show folder convention from sub-skills.md |

---

## Tokens Section

When the user asks to view brand tokens:

1. **Read** `references/foundit-brand.md`
2. Present in organised sections:
   - **Colour Palette** — all CSS variables with hex values and usage notes
   - **Font Stack** — display (Fraunces) and body (DM Sans) with weights and Google Fonts import
   - **Dot-Matrix Font** — 5x7 pixel grid spec, supported characters, gap rules
   - **Brand Text Constants** — FOUNDTHAT.APP, LOST|FOUND|RETURNED
3. End with: "These tokens are canonical — all sub-skills reference this file. Want to edit a token or run an audit?"

---

## Audit Section

When the user asks for an audit, check the following:

### 1. Sub-Skill Registry Completeness

- Read `references/sub-skills.md`
- For each sub-skill with status `ready`:
  - Verify the skill definition directory exists at `.claude/skills/{command}/`
  - Verify the skill has a `SKILL.md` file
  - Verify the working folder exists at `Brand/BMS/{Name} Working Folder/`

### 2. Variant Registries

- For each `ready` sub-skill, check that its `references/` folder contains variant/style
  definition files (e.g. `references/styles/` for fi:BMS-icons, `references/variants/` for fi:BMS-qr)
- Report: number of variants, their statuses (ready/draft)

### 3. Brand Token Consistency

- Read the canonical `fi:bms/references/foundit-brand.md`
- Read each sub-skill's local brand reference (e.g. `fi:BMS-icons/references/foundit-brand.md`)
- Compare colour tokens, font definitions — flag any drift
- Report: "in sync" or list specific differences

### 4. Working Folder Structure

- For each sub-skill, verify the expected folder convention:
  - `workshops/` subfolder exists (for ready skills)
  - `published/` subfolder exists (if skill has published output)
  - `publish-history/` subfolder exists (if skill has versioned output)

### Audit Output

Present results as a table:

```
| Check                    | fi:BMS-icons | fi:BMS-qr | fi:BMS-logo |
|--------------------------|----------|-------|----------|
| Skill definition exists  | pass     | pass  | --       |
| Working folder exists    | pass     | pass  | --       |
| Variant registry         | 4 styles | ...   | --       |
| Brand tokens in sync     | pass     | pass  | --       |
| Workshop folder          | pass     | ...   | --       |
```

End with recommendations for any failures.

---

## Shared Rules

These rules apply to ALL BMS sub-skills. Enforce them during audits and when creating
new sub-skills.

### 1. Working Folder Convention

All working folders live under `Brand/BMS/`:
```
Brand/BMS/Icon Generator Working Folder/
Brand/BMS/QR Generator Working Folder/
Brand/BMS/Logo Generator Working Folder/
```

Each working folder contains:
- `workshops/{variant-slug}/` — safe sandbox for iterating on a variant
- `published/` — current production output
- `publish-history/` — versioned archives

### 2. Canonical Brand Tokens

Brand tokens are defined once in `fi:bms/references/foundit-brand.md`. Sub-skills may
keep a local copy for convenience but the BMS copy is authoritative. The audit checks
for drift between canonical and local copies.

### 3. Variant Registry + Workshop + Publish Pattern

Every sub-skill follows the same lifecycle:
1. **Variant registry** — markdown files with YAML frontmatter defining each variant's
   construction rules (e.g. `references/styles/` for icons, `references/variants/` for QR)
2. **Workshop sandbox** — per-variant folder where iteration happens safely, no production impact
3. **Publish pipeline** — explicit user action to promote workshop output to production

### 4. Embedded JSON Config

All HTML viewers use embedded JSON configuration via `<script type="application/json">` tags.
No localStorage, no external config files. The viewer HTML is fully self-contained.

### 5. One Variant at a Time (Qualification Rule)

Every command that targets a specific variant MUST name which variant. If the user says
"generate icons" without specifying a style, or "make a QR" without naming a variant,
the sub-skill must ask for clarification before proceeding. This prevents accidentally
editing the wrong variant's workshop files.

### 6. Python Generators

Each sub-skill uses Python scripts to produce self-contained HTML viewers from config JSON.
The generator reads the JSON, applies brand tokens, and outputs a single HTML file with
all CSS, fonts, and assets inlined or loaded from CDN.

### 7. Preview in System Browser

All HTML viewer previews open in the system browser using the `open` command (e.g.
`open "path/to/viewer.html"`). This allows multiple previews to be open simultaneously
in separate browser tabs — the Desktop preview panel only supports one at a time.

### 8. Sub-Skill Naming Convention (BMS- Prefix)

All BMS sub-skill directories and command names MUST be prefixed with `BMS-` to make them
easy to find among other skills. Format: `fi:BMS-{name}` (e.g. `fi:BMS-icons`, `fi:BMS-qr`,
`fi:BMS-logo`). The hub itself (`fi:bms`) does not use the prefix.

### 9. Preview Identification Banner

Every HTML preview MUST display a clear identification banner at the very top of the page.
The banner must state:

- **Which BMS tool** generated this preview (e.g. "Logo", "QR Tag Design", "Icon Generator")
- **Which variant** is being shown (e.g. "qrcodedesign", "brand-standard", "charcoal")

The banner should be visually prominent — high contrast, fixed or sticky at the top —
so the user can always tell at a glance what they're looking at, especially when multiple
previews are open in different browser tabs.

Format example:
```
┌─────────────────────────────────────────┐
│  Logo — qrcodedesign           │
└─────────────────────────────────────────┘
```

Python generators must include this banner in the generated HTML. Existing viewers should
be updated to include it on next regeneration.

---

## Reference Files

### Always read at session start:
- `references/foundit-brand.md` — Canonical brand tokens (colours, fonts, dot-matrix, text constants)
- `references/sub-skills.md` — Sub-skill registry with status, folders, and shared patterns

### Sub-skill definitions (read when routing):
- `.claude/skills/fi:BMS-icons/SKILL.md` — Icon Generator skill
- `.claude/skills/fi:BMS-qr/SKILL.md` — QR Generator skill
- `.claude/skills/fi:BMS-logo/SKILL.md` — Logo skill (when created)
