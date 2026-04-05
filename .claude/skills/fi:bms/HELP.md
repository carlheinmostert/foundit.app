# Brand Management System — Help

Welcome to the FoundIt BMS. This hub manages all brand asset tools.

---

## Sub-Skills

| Skill | Command | Status | Description |
|-------|---------|--------|-------------|
| **Icon Generator** | `/fi:BMS-icons` | ready / LIVE | SVG icons for item categories |
| **QR Generator** | `/fi:BMS-qr` | ready | QR codes with Ring+Checkmark dot motif |
| **Brand Identity** | `/fi:BMS-brand` | planned | Brand lockups and collateral |

---

## What You Can Do

### View brand tokens
> "Show me the brand tokens"
> "What colours do we use?"

See the shared colour palette, fonts, and dot-matrix font specification.

### Audit consistency
> "Audit the brand"
> "Check all sub-skills"

Verify that all sub-skills have valid variant registries, working folders, and consistent brand tokens.

### Navigate to a sub-skill
> "Open the QR tool" → suggests `/fi:BMS-qr`
> "Work on icons" → suggests `/fi:BMS-icons`

---

## Folder Structure

```
Brand/BMS/
  Icon Generator Working Folder/    ← fi:BMS-icons
    workshops/{style-slug}/
    published/
  QR Generator Working Folder/      ← fi:BMS-qr
    workshops/{variant-slug}/
    published/
  Brand Identity Generator Working Folder/  ← fi:BMS-brand (planned)
    workshops/{variant-slug}/
    published/
```

---

## Rules

1. **Shared tokens** — all colours and fonts come from the canonical brand tokens file
2. **Embedded JSON config** — HTML viewers store config in `<script type="application/json">`, not localStorage
3. **One variant at a time** — always name the variant you're working on
4. **Workshop is safe** — edits don't affect published output until you explicitly publish
