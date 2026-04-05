# BMS Sub-Skills Registry

| Skill | Command | Status | Working Folder | Description |
|-------|---------|--------|---------------|-------------|
| Icon Generator | fi:BMS-icons | ready | Brand/BMS/Icon Generator Working Folder/ | SVG icons for item categories |
| QR Tag Design | fi:BMS-qr | ready | Brand/BMS/QR Generator Working Folder/ | Physical printed tag layouts — shapes, zones, print config |
| Logo | fi:BMS-logo | ready | Brand/BMS/Logo Generator Working Folder/ | Brand lockups and standalone QR code previews |

## Folder Convention

Each sub-skill has:
- Skill definition: `.claude/skills/{command}/`
- Working folder: `Brand/BMS/{Name} Working Folder/`
- Workshop sandbox: `{working folder}/workshops/{variant-slug}/`
- Published output: `{working folder}/published/`
- Version history: `{working folder}/publish-history/`

## Shared Patterns

All sub-skills follow the same lifecycle:
1. **Variant/style registry** — `.md` files with YAML frontmatter in `references/`
2. **Workshop sandbox** — per-variant folder, safe to edit freely
3. **Embedded JSON config** — `<script type="application/json">` in viewer HTMLs
4. **Python generator** — reads config JSON, produces self-contained HTML viewer
5. **Publish pipeline** — archive, copy to published, version bump, commit
6. **Qualification rule** — every command must name the variant

## Skill Boundaries

| Concern | Skill | Notes |
|---------|-------|-------|
| Standalone QR code previews | fi:BMS-logo | Ring+Checkmark motif, dot-matrix tagline, multiple sizes |
| Horizontal lockups (QR + text) | fi:BMS-logo | QR on left, dot-matrix name + tagline on right |
| Physical printed tag design | fi:BMS-qr | Zone layout, shapes, aspect ratios, name toggle |
| SVG category icons | fi:BMS-icons | Item category icons, C# dictionary export |
