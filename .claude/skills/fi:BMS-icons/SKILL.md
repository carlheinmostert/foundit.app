---
name: fi:BMS-icons
description: >
  Generate or update SVG icons for FoundIt item categories. Produces an HTML gallery
  preview styled with FoundIt brand tokens, plus C# dictionary entries ready to paste
  into CategoryIcons.cs. Also manages a style registry — list available styles, workshop
  a style's construction rules, or add entirely new styles. Use when asked to create icons,
  update category icons, design icons for new categories, refresh the icon set, preview
  icons at different sizes, list icon styles, workshop a style, or add a new icon style.
---

# FoundIt Icon Generator

A guided, conversational process for designing SVG icons for FoundIt item categories.
Supports multiple visual styles through a persistent style registry. Each style has its
own reference file with construction rules, SVG examples, and integration notes.

---

## Before You Start

1. **Read** `.claude/skills/fi:bms/SKILL.md` § "Shared Rules" — these apply to ALL BMS sub-skills
2. **Read** `references/foundit-brand.md` — brand tokens, CSS icon rules, integration format
3. **Read** `references/foundit-categories.md` — L1/L2 category manifest with icon concepts
4. **Scan** the `references/styles/` folder to know which styles are available

---

## Help & Unqualified Invocations

If the skill is invoked without any qualification (e.g. just `/fi:BMS-icons` with nothing else),
or the user asks for help ("help with icons", "icon help", "how do I use this"):

1. **Read** `HELP.md` from this skill's directory using the Read tool
   — in Claude Code Desktop this opens it in the preview panel automatically
2. **Also output a short summary in chat** covering:
   - The available styles table (name, status, published)
   - The 5 main actions (preview, change, publish, browse styles, workshop)
   - The "always name the style" rule
   - A prompt like: "What would you like to do? Give me a style-qualified request like 'refresh charcoal icons'."
3. This ensures the help is visible whether the user is in the Desktop app (preview panel)
   or the CLI terminal (chat output only)
4. Do NOT proceed to the menu or any action — let the user read the help first

---

## Style Qualification Rule

**Every request that references icons MUST specify which style.**

If the user says "refresh icons", "update the icons", "workshop the icons", or any
action involving icons without naming a style, **do not proceed**. Ask them to clarify:

> "Which style are you working on? (e.g. charcoal, clean-outline)"

Valid examples:
- "refresh charcoal icons" — clear, proceed
- "workshop the charcoal style" — clear, proceed
- "generate icons for Bags in clean-outline" — clear, proceed

Invalid examples (must prompt for clarification):
- "refresh icons" — which style?
- "update the icon for Clothing" — which style?
- "publish icons" — which style's icons.json?

This prevents accidentally editing the wrong style's workshop files or publishing
the wrong set to production.

---

## Entry Point — Interactive Menu

When this skill is invoked without a specific request (e.g. the user just runs `/fi:BMS-icons`
or says "icons" or "icon tool"), **always present the main menu**. Do not guess intent —
show the menu and let the user choose.

If the user's message clearly matches a specific action (e.g. "generate icons for Bags
in charcoal style"), skip the menu and route directly to the right section.

### Main Menu

Present this using AskUserQuestion so the user can click to choose:

**Header:** `"Icon Tool"`
**Question:** `"What would you like to do?"`

| Option | Label | Description |
|--------|-------|-------------|
| 1 | **Generate Icons** | Create or update SVG icons for FoundIt categories. Walk through style selection, build a full set, and export to code. |
| 2 | **Styles** | Browse available icon styles, see what each looks like, add new styles, or workshop a draft style. |
| 3 | **Quick Generate** | Skip style exploration — regenerate icons using the current production style (Clean Outline) and go straight to building. |
| 4 | **Export / Integration** | Re-export a previous icon set, update CategoryIcons.cs, or generate individual SVG files. |

---

### Submenu: Styles (option 2)

When the user picks **Styles**, read all `.md` files in `references/styles/` and
present a second menu. First show a summary table of all styles:

```
Available styles:

| Style               | Status | Min Size | Description                          |
|---------------------|--------|----------|--------------------------------------|
| Clean Outline       | ready  | 18px     | Current production style. Line art.  |
| Charcoal / Gestural | ready  | 80px     | Hand-drawn, tapered, grain texture.  |
| ...                 | ...    | ...      | ...                                  |
```

Then ask:

**Header:** `"Styles"`
**Question:** `"What would you like to do with styles?"`

| Option | Label | Description |
|--------|-------|-------------|
| 1 | **View a Style** | See full details of a specific style — construction rules, colour model, examples, and integration notes. |
| 2 | **Workshop a Style** | Refine a style's look using test icons. Iterate on stroke weight, corners, shading, and other parameters until it's ready for production. |
| 3 | **Add a New Style** | Describe a visual concept and I'll create a new style definition you can workshop and refine. |
| 4 | **Compare Styles** | See the same icon rendered in two or more styles side by side to compare. |

---

### Submenu: View a Style

When the user picks **View a Style**, list the style names and let them pick one.
Then read the full style file and present:

1. **Summary card** — name, status, viewBox, colour model, min readable size
2. **Core idea** — the 2–3 defining qualities
3. **Key construction rules** — abbreviated, with SVG examples
4. **Integration notes** — what CSS changes are needed, compatibility with current system
5. **Workshop checklist** — if status is `draft`, show which decisions are still open

End with: "Want to **workshop** this style, **generate icons** with it, or **go back**?"

---

### Submenu: Workshop a Style

When the user picks **Workshop a Style**, list the styles and let them pick one.
Flag `draft` styles as "needs workshopping" and `ready` styles as "already complete
but you can still refine it".

Then enter the **Workshop Flow** (see dedicated section below).

---

### Submenu: Add a New Style

When the user picks **Add a New Style**, ask:

1. "Describe the visual feel you're going for — even a rough description like
   'retro pixel art' or 'watercolour wash' is enough to start."
2. "What size range should it work at? (e.g. 'only for hero/marketing use at 130px+'
   or 'needs to work at all sizes including 36px')"

Then create a new style file in `references/styles/` with `status: draft` and
a workshop checklist. Present the result and offer to enter workshop mode immediately.

---

### Submenu: Compare Styles

When the user picks **Compare Styles**:

1. Ask which styles to compare (default: all `ready` styles)
2. Ask which icon to use as the test subject (suggest "Bags" — backpack)
3. Render the test icon in each selected style, side by side in an HTML file
4. Save to `Brand/Icon Generator Working Folder/style-comparison.html`

---

### Quick Generate (option 3 from main menu)

Read `references/styles/clean-outline.md` and `references/foundit-categories.md`,
then ask only: "Which categories? All 10, or specific ones?"
Skip stages 2–6 entirely and go straight to **Stage 7 — Build the Full Set**.

---

### Export / Integration (option 4 from main menu)

For users who already have icons and want to re-export or integrate:

**Header:** `"Export"`
**Question:** `"What do you need?"`

| Option | Label | Description |
|--------|-------|-------------|
| 1 | **Update CategoryIcons.cs** | Take icons from the latest gallery and write them into the C# source file. |
| 2 | **Export Individual SVGs** | Save each icon as a separate .svg file to the working folder. |
| 3 | **Regenerate Gallery** | Rebuild the HTML gallery preview from the current CategoryIcons.cs entries. |

---

## Routing Summary

| User says... | Route to |
|-------------|----------|
| `/fi:BMS-icons` (nothing else) | Main Menu |
| "icons" / "icon tool" | Main Menu |
| "list styles" / "show styles" / "what styles are there" | Styles submenu |
| "describe charcoal" / "tell me about the outline style" | View a Style (direct) |
| "workshop rounded" / "refine charcoal" / "tweak the bold style" | Workshop Flow (direct) |
| "add a new style" / "create a style" | Add a New Style (direct) |
| "delete the rounded style" / "remove bold-solid" | Delete a Style (direct) |
| "compare styles" / "show me styles side by side" | Compare Styles (direct) |
| "make icons" / "generate icons for Bags" / "redesign the icon set" | Stage 1 — Scope |
| "quick generate" / "just regenerate with current style" | Quick Generate |
| "update CategoryIcons.cs" / "export SVGs" | Export submenu |

---

## Style Registry

Styles live as individual markdown files in `references/styles/`. Each file has YAML
frontmatter with metadata and a body with full construction rules.

### Style File Format

Every style file in `references/styles/` follows this structure:

```yaml
---
name: Human-Readable Name
slug: kebab-case-id
status: ready | draft
description: >
  One-paragraph description of the style's visual character and best use cases.
viewBox: "0 0 24 24"  # or "0 0 100 100" for complex styles
colour_model: agnostic | inline | fill_based
stroke_approach: stroke_attribute | filled_shapes
shading: none | smudge_and_hatch | [other]
min_readable_size: 18px
gallery_theme: foundit_brand | paper | [custom]
fonts:
  title: "Font Name"       # Google Fonts name for category/item title text
  title_weight: "400"      # Weight for title
  title_colour: "#1a1a1a"  # Colour for title (should feel part of the icon style)
  subtitle: "Font Name"    # Google Fonts name for secondary/label text
  subtitle_weight: "400"   # Weight for subtitle
  subtitle_colour: "#666"  # Lighter than title
  google_import: "https://fonts.googleapis.com/css2?family=..."  # CDN import URL
---

# Style Name — Style Reference

[Full construction rules, SVG examples, design principles, common mistakes,
integration notes, font pairing rationale, and workshop checklist if status is draft]
```

### Font Pairing Requirement

Every style MUST include a font recommendation that matches the icon aesthetic.
The font pairing appears in:

1. **The gallery** — each icon card shows a sample title (e.g. "Emma's Clothing")
   and subtitle (e.g. "School Uniform · Casual Wear") in the recommended fonts,
   with the font name in brackets after each.
2. **The style description** — when viewing or listing a style, include the font
   pairing as part of the summary.
3. **The export** — when generating icons, include the CSS changes for `.card-title`,
   `.card-subtitle`, `.card-icon svg`, `.category-icon-hero`, and
   `.category-icon-hero svg` as part of the deployment output.
4. **The CSS mapping table** — every style file must include a "CSS Mapping — Dashboard
   Item Cards" section listing the exact values for the 5 CSS classes that change per style.
   These are the ONLY classes that change — the rest of the system typography stays as-is.

The title font should feel like it was written by the same hand that drew the icons.
The subtitle font should be legible and complementary but can be more neutral.

### What Changes Per Icon Style (exactly 5 CSS classes)

| CSS Class | What It Controls |
|-----------|-----------------|
| `.card-title` | Category name font on item cards |
| `.card-subtitle` | Item name font on item cards |
| `.card-icon svg` | Icon SVG rendering in cards |
| `.category-icon-hero` | Hero icon container background |
| `.category-icon-hero svg` | Hero icon SVG rendering |

Plus the Google Fonts `<link>` in `App.razor` if new font families are needed.
Everything else (headers, nav, forms, buttons) stays as Fraunces / DM Sans.

### List Styles

When the user asks to list or see available styles, read every `.md` file in
`references/styles/` and present a summary table:

```
| Style               | Status | ViewBox    | Colour Model  | Min Size | Description                          |
|---------------------|--------|------------|---------------|----------|--------------------------------------|
| Clean Outline       | ready  | 0 0 24 24  | agnostic      | 18px     | Current production style. Line art.  |
| Charcoal / Gestural | ready  | 0 0 100 100| inline        | 80px     | Hand-drawn, tapered, grain texture.  |
| Rounded & Friendly  | draft  | 0 0 24 24  | agnostic      | 24px     | Bubbly, thick strokes, playful.      |
| Bold & Solid        | draft  | 0 0 24 24  | fill_based    | 16px     | Filled shapes, strong silhouettes.   |
```

After the table, explain:
- **ready** = fully specified, can generate icons immediately
- **draft** = starting-point rules exist but the style needs workshopping before use
- Offer: "Want to **workshop** a draft style, **add** a new style, or **generate icons** using a ready style?"

### Describe a Style

When the user asks about a specific style, read its full file from `references/styles/`
and present:
1. The frontmatter metadata as a summary card
2. The core idea (defining qualities)
3. Key construction rules (abbreviated)
4. Integration notes (CSS impact, viewBox, colour model)
5. If draft: the workshop checklist showing what decisions remain

### Add a New Style

When the user wants to add a style:

1. **Gather the concept.** Ask:
   - What's the visual character? (e.g. "retro pixel art", "watercolour wash", "neon glow")
   - Any reference images or descriptions?
   - What size range should it work at?

2. **Create the file.** Write a new `.md` file in `references/styles/` with:
   - Frontmatter filled in (status: `draft` initially)
   - Core idea section describing the defining qualities
   - SVG construction rules (best guess based on the concept)
   - A workshop checklist of decisions to make
   - Common mistakes section

3. **Confirm.** Show the user the file summary and suggest workshopping it next.

### Update an Existing Style

When the user wants to modify a style's rules:

1. Read the current style file
2. Apply the requested changes
3. Show a before/after diff of the key changes
4. If the change affects the frontmatter (e.g. colour_model changes), update it too
5. If all workshop checklist items are resolved, change status from `draft` to `ready`

### Delete a Style

When the user asks to delete or remove a style:

1. **Read the style file** to confirm it exists
2. **Check if it's the live/published style.** If so, warn:
   > "This style is currently published to production. Deleting it won't remove the
   > icons from `CategoryIcons.cs`, but you'll lose the style reference for future edits.
   > Are you sure?"
3. **Confirm with the user** before deleting — show the style name and status
4. **Delete the style file** from `references/styles/`
5. **Delete the workshop folder** (if one exists) at
   `Brand/Icon Generator Working Folder/workshops/{slug}/`
6. **Confirm** deletion: "Removed {style name} and its workshop files."

---

## Workshop Flow

Workshop mode is for iterating on a style's construction rules using a single test icon
before committing to a full set. It's the design equivalent of a spike.

### When to Enter Workshop Mode
- User explicitly asks to "workshop" or "refine" a style
- User picks a `draft` style during icon generation (redirect to workshop first)
- User just added a new style and wants to develop it

### Workshop Process

1. **Pick a test icon.** Suggest "Bags" (backpack) — it has curves, straight lines, and
   enclosed shapes, making it a good stress test. Let the user pick a different one if preferred.

2. **Read the style file.** Load the full reference from `references/styles/{slug}.md`.

3. **Render the test icon.** Build the icon using the current construction rules and show it
   in the gallery format (all 4 sizes, both colour contexts).

4. **Review loop.** For each iteration:
   - Show the current render
   - Ask what to change (stroke weight, corner radius, detail level, filter params, etc.)
   - Apply the change and re-render
   - Ask: "Better? Keep iterating, or lock this decision?"

5. **Update the style file.** After each locked decision:
   - Update the construction rules in the style's `.md` file
   - Check off the relevant workshop checklist item
   - Show progress: "3 of 6 decisions made"

6. **Render a second test icon.** Once the first icon feels right, build a second icon
   (suggest "Electronics" — laptop/screen, very different shape) to verify the rules
   generalise across different icon shapes.

7. **Mark as ready.** When all workshop checklist items are resolved and both test icons
   look good, change the style's status from `draft` to `ready`.

8. **Save workshop artifacts.** Save the test icon renders to:
   `Brand/Icon Generator Working Folder/workshops/{slug}/`
   These serve as reference examples for future icon generation in this style.

---

## Stage 1 — Scope

FoundIt is a QR-based lost-and-found system for parents. Icons represent item categories
(Clothing, Bags, Electronics, etc.) and appear at 4 sizes:
- **36px** — dashboard filter buttons
- **44px** — category selector tiles
- **130px** — item cards (when no photo)
- **240px+** — finder page hero display

There are **10 L1 categories** that need icons (see `references/foundit-categories.md`).
L2 subcategories currently use text chips, not icons.

### Ask the user:

> Which categories do you want to work on?
> - **All 10 L1 categories** (full set redesign)
> - **Specific L1s** (name them)
> - **L2 subcategories** for a specific L1
> - **A new category** not yet in the system

Then ask which style to use. List available styles (read `references/styles/` folder)
and present the summary table. If the user picks a `draft` style, redirect to the
Workshop Flow first.

### Fast path:

> Want to **match the existing clean-outline style** and just generate new/improved icons?
> If yes, I'll use the clean-outline rules and go straight to building icons.

If the user takes the fast path → read `references/styles/clean-outline.md` and skip
to **Stage 7**.

---

## Stage 2 — Style Direction

**This stage is now powered by the style registry.** Instead of a hardcoded 4-option table:

1. Read all style files from `references/styles/`
2. Show a **single reference icon** (suggest "Bags") rendered in each `ready` style
3. List `draft` styles with a note that they need workshopping first
4. If the user describes a style that doesn't match any existing style, offer to
   **add it as a new style** (→ Style Registry: Add a New Style)

State the current production baseline:
> Existing FoundIt icons use the **Clean Outline** style. Choosing a different style
> means replacing all icons for visual consistency.

If the user picks a style → read its full reference file and proceed. The style's
`colour_model`, `stroke_approach`, and `shading` fields determine which of stages 3–6
are relevant (see each stage for skip conditions).

---

## Stage 3 — Colour Treatment

**Skip condition:** If the chosen style's `colour_model` is `agnostic`, briefly confirm:
> "This style is colour-agnostic — CSS applies navy or lime automatically per context.
> No colour decisions needed. Moving on."

**For `inline` or `fill_based` styles:** show colour options using FoundIt brand tokens:
- Navy (`#0d1f3c`) on cream (`#f5f0e8`)
- Navy with lime (`#7fff4f`) accents
- Dark charcoal (`#1a1a1a`) on warm paper (`#FDFCF8`)
- Custom — ask the user

Note the CSS impact: "Inline-colour icons need different CSS rules from the current
system. I'll include the required CSS changes in the export."

---

## Stage 4 — Stroke Weight

**Skip condition:** If the chosen style's `stroke_approach` is `filled_shapes`, skip.

State the current value from the style reference. Show 3 weights using 3 icons.
If the user keeps the default, move on immediately.

---

## Stage 5 — Corner Style

Quick confirmation. Read the current corner treatment from the style reference and
ask if the user wants to change it. Brief stage.

---

## Stage 6 — Shading

**Skip condition:** If the chosen style's `shading` is `none`, skip with a note.

For styles with shading, present the options from the style's reference file.

---

## Stage 7 — Build the Full Set

Once all decisions are locked (or fast path taken), build all icons in a
**single HTML gallery file**.

### Gallery Layout

Read the chosen style's `gallery_theme` to determine the look:

**`foundit_brand` theme (default for outline/rounded/bold styles):**
```
Background:    #f5f0e8 (cream)
Card BG:       #ffffff
Fonts:         Fraunces (category names), DM Sans (labels, body)
Grid:          CSS grid, auto-fill, min 280px columns
```

**`paper` theme (for charcoal style):**
```
Background:    #EDEBE4
Card BG:       #FDFCF8
Box-shadow:    paper-stack effect
Hover:         translateY(-4px) rotate(0.3deg)
```

**Each icon card shows:**
1. **Category name** in Fraunces italic at top
2. **Style badge** — small label showing which style was used
3. **The SVG icon** rendered at hero size (200px) with appropriate context styling
4. **Font sample** — a sample title next to the icon using the style's recommended
   title font (e.g. "Emma's Clothing") with the font name in brackets, plus a subtitle
   in the style's recommended subtitle font (e.g. "School Uniform · Casual Wear")
   with its font name in brackets. The title font should feel like it was drawn by the
   same hand as the icons — not a rigid typeface.
5. **Size strip** — the same icon at 36px, 44px, 80px, 130px
6. **Dual context** — both colour treatments side by side (if applicable)
7. **L2 subcategories** listed as small text chips
8. **"Copy SVG" button** and **"Copy C#" button**

### SVG Construction Rules

**Read the chosen style's reference file** for the full construction rules.
The style file specifies viewBox, element types, attribute rules, and common mistakes.

General rules that apply to ALL styles:
- **Single-line:** the final SVG must be one line (for C# raw string literal)
- **Self-contained:** no external references, fonts, or linked resources
- **Legibility:** test at the style's `min_readable_size` — if it doesn't read, simplify

### Per-Icon Review Loop

After building the full set, show the gallery and ask:
1. Does any icon feel **wrong** (shape, proportion, concept)?
2. Does any icon look like **something unintended**?
3. Does any icon fail at **the minimum readable size** for this style?
4. Does any icon look out of place **next to the others**?

For flagged icons: ask for a replacement concept, show a standalone preview, get approval,
then update the gallery. Repeat until satisfied.

---

## Stage 8 — Export

### Output 1: HTML Gallery Preview

Save to: `Brand/Icon Generator Working Folder/icon-gallery.html`

Self-contained HTML with all icons, brand styling, size previews, copy buttons,
and a header noting the style used and generation date.

### Output 2: C# Dictionary Entries

Present a complete code block matching the `CategoryIcons.cs` format:

```csharp
public static readonly Dictionary<string, string> Icons = new(StringComparer.OrdinalIgnoreCase)
{
    ["Clothing"] = """<svg viewBox="12 14 76 76">...single line path data...</svg>""",
    ["Bags"] = """<svg viewBox="8 4 84 84">...single line path data...</svg>""",
    // ... all L1 categories
    ["All"] = """<svg viewBox="8 8 84 84">...single line path data...</svg>""",
};

private const string DefaultIcon = """<svg viewBox="10 10 80 80">...</svg>""";
```

**Rules:**
- Dictionary uses `StringComparer.OrdinalIgnoreCase`
- Keys match category names exactly
- **"All" is in the dictionary** — same code path as every other icon, accessed via `GetIcon("All")`
- `DefaultIcon` is a `private const` fallback — the only icon NOT in the dictionary
- Include both `"Sports"` and `"Sports Equipment"` unless user confirms consolidation
- Each SVG has its own **tight square viewBox** (not a fixed value) — wraps content with ~2px margin
- **No `width` or `height`** attributes on SVG tags — CSS controls sizing per context
- SVG strings are single-line inside C# raw string literals (`"""..."""`)

If the chosen style uses a different `colour_model` or `viewBox` than clean-outline,
**also output the required CSS changes** for `app.css`.

After presenting, ask:
> "Want me to update `CategoryIcons.cs` directly with these icons?"

### Output 3: Individual SVG Files (optional)

Only if requested. Save to: `Brand/Icon Generator Working Folder/svgs/`
One file per icon: `clothing.svg`, `bags.svg`, etc. (lowercase, kebab-case).

### Post-Export Next Steps

- **Update CategoryIcons.cs** — apply the C# code directly
- **Generate L2 icons** — subcategory icons for a specific L1
- **Workshop another style** — refine a draft style using the same categories
- **Compare styles** — render the same category set in two styles side by side
- **Scale test** — verify readability at 24px, 18px, 16px
- **Add to Brand Config Tool** — add an Icon System section to the brand configurator

---

## Reference Files

### Always read at session start:
- `references/foundit-brand.md` — Brand tokens, CSS rules, integration format
- `references/foundit-categories.md` — L1/L2 category manifest with icon concepts

### Style registry (read as needed):
- `references/styles/clean-outline.md` — **[ready]** Current production style
- `references/styles/charcoal.md` — **[ready]** Hand-drawn gestural style
- `references/styles/rounded-friendly.md` — **[draft]** Bubbly, playful style
- `references/styles/bold-solid.md` — **[draft]** Filled shapes, strong silhouettes
- *(additional style files may exist — always scan the folder)*

---

## Workshop Pipeline

**CRITICAL: Never edit `CategoryIcons.cs` directly during workshopping.**

All icon edits happen in a safe sandbox. Production code is only updated on explicit "publish".

### Files

```
icons.json (workshop sandbox — edit freely)
    ↓  python3 generate-gallery.py <style-slug>
gallery HTML (visual preview in Claude Code preview panel)
    ↓  "publish" (explicit user request only)
CategoryIcons.cs (production code — app compiles from here)
```

| File | Purpose | When modified |
|------|---------|---------------|
| `Brand/Icon Generator Working Folder/workshops/<slug>/icons.json` | Working copy of all SVGs | During workshop — every edit |
| `Brand/Icon Generator Working Folder/workshops/<slug>/<slug>-gallery.html` | Generated gallery preview | Regenerated after each edit |
| `src/FoundIt.Shared/Helpers/CategoryIcons.cs` | Production C# dictionary | **ONLY on explicit "publish"** |

### Workshop Workflow

1. **Edit** `icons.json` — change an SVG, add a new icon, tweak a viewBox
2. **Generate** gallery: `python3 generate-gallery.py <slug>`
3. **Review** in the preview panel
4. **Iterate** steps 1–3 until satisfied
5. **Publish** (only when explicitly asked) — convert `icons.json` to C# and overwrite `CategoryIcons.cs`

### icons.json Format

```json
{
  "style": "charcoal",
  "version": 4,
  "icons": {
    "Clothing": "<svg viewBox=\"12 14 76 76\">...</svg>",
    "All": "<svg viewBox=\"8 8 84 84\">...</svg>"
  },
  "defaultIcon": "<svg viewBox=\"10 10 80 80\">...</svg>"
}
```

- `"All"` is in the `icons` dictionary like every other icon
- `defaultIcon` is the fallback (only icon NOT in the dictionary in production)
- Each SVG has its own tight viewBox, no `width`/`height` attributes

---

## Key Principles

1. **Always show before asking.** Never ask the user to imagine — show a rendered mockup.
2. **One decision at a time.** Don't combine stages into a single question.
3. **Iterate per icon.** The full set is never done on the first pass — expect 1–3 revisions.
4. **Consistent system.** Every icon must feel like it came from the same hand.
5. **Test at min size.** If it doesn't read at the style's minimum readable size, simplify.
6. **Respect the style's colour model.** Agnostic styles carry no colour. Inline styles do.
7. **Match the C# format exactly.** The export must paste cleanly into `CategoryIcons.cs`.
8. **Working folder output.** All generated files go to `Brand/Icon Generator Working Folder/`.
9. **Styles are persistent.** Workshop decisions update the style file for future sessions.
10. **Scan the styles folder.** Never assume a hardcoded list — new styles may have been added.
