# Foundly Dot Matrix Font

Custom TTF/WOFF2 font that matches the dot-matrix text rendered in the Foundly logo
SVGs. Each glyph is composed of round dots on a 5×7 grid — the same grid used by
`svg_dot_text()` in `../generate-svgs.py`.

This toolkit is **standalone**. It does not import from `generate-svgs.py` — the
20 existing glyphs are copy-pasted verbatim into `glyph-map.py` to decouple the two
systems. If the logo generator ever changes its glyph definitions, update them here
manually.

## Character set

78 glyphs:

- **Uppercase letters:** A–Z (all 26)
- **Lowercase letters:** a–z (all 26) — with proper x-height, ascenders, and descenders
- **Digits:** 0–9
- **Punctuation:** `.` `,` `!` `?` `'` `"` `-` `+` `:` `;` `(` `)` `&` `/` `|`
- **Whitespace:** space

## Metrics

| Key | Value |
|-----|-------|
| Units per em | 1000 |
| Grid | 7 columns × 9 rows |
| Grid cell | 90 units |
| Glyph bbox (max) | 630 × 810 units |
| Advance width | **proportional, 180–720 units** (per-glyph, based on ink bbox + 1 cell right padding) |
| Space advance | 270 units (3 cells) |
| Dot radius | 36 units (0.4 × cell) |
| Cap height | 630 (rows 0–6 × 90) |
| x-height | 450 (rows 2–6 × 90) |
| Ascender | 700 |
| Descender | −200 |
| Line gap | 100 |

Dots are drawn as 4-segment quadratic Bézier contours using the bounding-box
corners as control points. The ~0.1px approximation error at typical display
sizes is well below perceptible.

### Proportional spacing

The font is proportional, not monospace. Every glyph is drawn flush-left in its
own coordinate space (the leftmost lit column → col 0), then advance is set to
`(ink_width + 1) * cell`. Examples:

| Glyph | Ink width | Advance | Notes |
|-------|-----------|---------|-------|
| `i` | 1 cell (col 3 only) | 180 | Narrow stem |
| `!` | 1 cell | 180 | Narrow stem |
| `l` | 3 cells (cols 2–4) | 360 | Stem + foot |
| `t` | 5 cells (cols 0–4) | 540 | Stem + crossbar |
| `M` | 7 cells (cols 0–6) | 720 | Full bbox |
| `L` | 7 cells | 720 | Bottom bar reaches col 6 |
| space | — | 270 | Manually set |
| `.notdef` | — | 720 | Hollow rectangle |

## Build

```bash
cd "Brand/BMS/Logo Generator Working Folder/font"
python3 -m venv .venv
source .venv/bin/activate
pip install -r requirements.txt
python3 generate-font.py
```

Outputs:
- `foundly-dot-matrix.ttf` — debug copy
- `foundly-dot-matrix.woff2` — deploy this to `src/FoundIt.Web/wwwroot/fonts/`

## Deploying to the app

1. Copy the `.woff2` to `src/FoundIt.Web/wwwroot/fonts/`.
2. `app.css` already has the `@font-face` declaration, the `--font-dotmatrix`
   CSS custom property, and the `.font-dotmatrix` utility class.
3. Rebuild and navigate to `/brand-fonts` for the visual test page.

## Caveats

- **Display face only.** Below ~16px the 5×7 grid antialiases to grey mush.
- **Uppercase only.** Use the `.font-dotmatrix` utility class so source copy can
  stay naturally cased; the class forces uppercase.
- **Internal use.** The font name table marks the font as proprietary — do not
  redistribute. "Foundly" trademark has not yet been cleared via USPTO TESS.
- **Glyph drift.** If `generate-svgs.py` ever changes the DOT_FONT dict, update
  `glyph-map.py` here manually. The copy-paste is intentional — tight coupling
  between the logo generator and the font toolkit was deliberately avoided.

## Regenerating

Just re-run `python3 generate-font.py`. The output files are regenerated in place.
After rebuilding, re-copy the `.woff2` to the app's `wwwroot/fonts/` folder.
