# FoundIt Brand Reference — Canonical Tokens

> **This is the CANONICAL copy.** All BMS sub-skills should reference this file for brand tokens.

---

## Design Tokens

| Token | CSS Variable | Value | Usage |
|-------|-------------|-------|-------|
| Navy (primary) | `--navy` | `#0d1f3c` | Text, backgrounds, icon stroke (small) |
| Navy 2 | `--navy2` | `#162440` | Darker navy variant |
| Black | `--black` | `#080f1e` | Deepest dark |
| Lime (accent) | `--lime` | `#7fff4f` | CTAs, active states, icon stroke (hero) |
| Lime 2 | `--lime2` | `#aaff3e` | Light lime variant |
| Lime 3 | `--lime3` | `#5dde20` | Hover/press lime |
| Cream | `--cream` | `#f5f0e8` | Page background |
| White | `--white` | `#ffffff` | Card backgrounds |
| Grey | `--grey` | `#8a8f9a` | Muted text |
| Red | `--red` | `#ff5555` | Lost state |
| Reward Gold | `--reward-gold` | `#FFC700` | Reward banners |

---

## Fonts

| Role | Family | Weights |
|------|--------|---------|
| Display / headers | Fraunces (serif) | 400, 600, 700, italic |
| Body / UI | DM Sans (sans-serif) | 300, 400, 500, 600, 700 |

Google Fonts import:
```
https://fonts.googleapis.com/css2?family=Fraunces:ital,wght@0,400;0,600;0,700;1,400&family=DM+Sans:wght@300;400;500;600;700&display=swap
```

---

## Dot-Matrix Font

Used by QR Generator and Brand Identity skills for dot-rendered text.

- **Character dimensions:** 5 pixels wide x 7 pixels tall
- **Gap between characters:** 1 pixel
- **Dot shape:** Circle with radius = dotSize * 0.4
- **Supported characters:** A-Z uppercase, period (.), pipe (|), space
- **Encoding:** 7-row binary arrays, each row is 5 bits (e.g. `0b11111`)
- **Implementation:** Embedded inline in each viewer HTML as the `DOT_FONT` constant

---

## Brand Text Constants

| Constant | Value | Where Used |
|----------|-------|-----------|
| Brand name | `FOUNDTHAT.APP` | QR codes, lockups, all brand collateral |
| Tagline | `LOST\|FOUND\|RETURNED` | QR codes, lockups, all brand collateral |
