#!/usr/bin/env python3
"""
Build the Foundly Dot Matrix font as TTF and WOFF2.

Reads:  glyph-map.py (DOT_FONT dict)
Writes: foundly-dot-matrix.ttf
        foundly-dot-matrix.woff2

Requires:
    pip install fonttools>=4.50 brotli>=1.1

Run:
    python3 generate-font.py
"""

import os
import sys

from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen

from importlib.util import spec_from_file_location, module_from_spec

# ── Load glyph-map.py (hyphen in filename, so manual import) ──
_here = os.path.dirname(os.path.abspath(__file__))
_spec = spec_from_file_location("glyph_map", os.path.join(_here, "glyph-map.py"))
_glyph_map = module_from_spec(_spec)
_spec.loader.exec_module(_glyph_map)

DOT_FONT = _glyph_map.DOT_FONT
CHAR_W = _glyph_map.CHAR_W
CHAR_H = _glyph_map.CHAR_H
_glyph_map.validate()

# ── Font metrics (7x9 grid, proportional spacing) ──
#
# Grid is 7 cols × 9 rows. Font is PROPORTIONAL — each glyph gets its own
# advance width based on its ink bounding box, not a fixed cell count.
# See build_glyph() for the per-glyph advance calculation.
#
# Row layout (top to bottom):
#   Rows 0..6 → cap-height area (uppercase, ascenders, digits, most punct)
#   Rows 2..6 → x-height (lowercase body)
#   Rows 7..8 → descender area (g j p q y comma semicolon)
#
# Baseline sits at the boundary between row 6 and row 7.
UPM = 1000
CELL = 90                           # units per grid cell (9 rows × 90 = 810)
GLYPH_W = CHAR_W * CELL             # 630 — upper bound for any glyph bbox
GLYPH_H = CHAR_H * CELL             # 810
SPACE_ADVANCE = 3 * CELL            # 270 — fixed advance for the space char
NOTDEF_ADVANCE = 8 * CELL           # 720 — widest possible advance
DOT_RADIUS = 36                     # 0.4 × CELL — same ratio as before

# Baseline position: after row 6, so 2 rows of descender are below (rows 7-8)
CAP_ROWS = 7                        # rows 0..6
DESCENDER_ROWS = 2                  # rows 7..8
BASELINE_Y = DESCENDER_ROWS * CELL  # 200 units — y coord of baseline in Y-up
ASCENDER = CAP_ROWS * CELL          # 700 — ascent above baseline
DESCENDER = -BASELINE_Y             # -200 — descent below baseline
LINE_GAP = 100
CAP_HEIGHT = CAP_ROWS * CELL        # 700
X_HEIGHT = 5 * CELL                 # 500 (rows 2..6 inclusive = 5 rows)

# ── Adobe Glyph List names for non-letter characters ──
GLYPH_NAMES = {
    ' ': 'space', '!': 'exclam', '"': 'quotedbl', '&': 'ampersand',
    "'": 'quotesingle', '(': 'parenleft', ')': 'parenright', '+': 'plus',
    ',': 'comma', '-': 'hyphen', '.': 'period', '/': 'slash',
    '0': 'zero', '1': 'one', '2': 'two', '3': 'three', '4': 'four',
    '5': 'five', '6': 'six', '7': 'seven', '8': 'eight', '9': 'nine',
    ':': 'colon', ';': 'semicolon', '?': 'question',
    '|': 'bar',
}


def glyph_name_for(ch):
    if ch in GLYPH_NAMES:
        return GLYPH_NAMES[ch]
    if 'A' <= ch <= 'Z':
        return ch
    if 'a' <= ch <= 'z':
        return ch   # AGL uses the lowercase letter itself as the glyph name
    raise KeyError(f"No glyph name mapping for {ch!r}")


def draw_circle(pen, cx, cy, r):
    """
    Draw a filled circle as a closed 4-segment quadratic contour.
    Uses the bounding-box corner as each off-curve control point.
    Direction is counterclockwise in the TrueType Y-up system so the
    contour fills correctly under the non-zero winding rule.
    """
    pen.moveTo((cx + r, cy))
    pen.qCurveTo((cx + r, cy + r), (cx, cy + r))     # E → NE corner → N
    pen.qCurveTo((cx - r, cy + r), (cx - r, cy))     # N → NW corner → W
    pen.qCurveTo((cx - r, cy - r), (cx, cy - r))     # W → SW corner → S
    pen.qCurveTo((cx + r, cy - r), (cx + r, cy))     # S → SE corner → E
    pen.closePath()


def build_glyph(rows):
    """
    Build a TTGlyph and its advance width from a 9-row bit-pattern list.

    Proportional spacing: each glyph's advance is based on its ink bounding
    box, not a fixed cell count. Ink is drawn flush-left — the leftmost lit
    column is rendered at col 0 of the glyph's own coordinate space — so
    narrow letters like I, l, i, j, 1, ! take visibly less horizontal space
    than wide ones like M, W, H.

    Coordinate system: TrueType Y-up. Baseline sits at y=0. Rows 0..6 map
    above the baseline (cap area), rows 7..8 map below (descender area).

    Returns: (glyph, advance_width)
    """
    # Find the ink bounding box (leftmost and rightmost lit columns across all rows).
    lit_cols = set()
    for r in range(CHAR_H):
        bits = rows[r]
        for c in range(CHAR_W):
            if (bits >> (CHAR_W - 1 - c)) & 1:
                lit_cols.add(c)

    if not lit_cols:
        # Empty glyph — caller overrides advance (used for space).
        return TTGlyphPen(None).glyph(), CELL

    left_col = min(lit_cols)
    right_col = max(lit_cols)
    ink_cells = right_col - left_col + 1

    pen = TTGlyphPen(None)
    for r in range(CHAR_H):
        bits = rows[r]
        for c in range(CHAR_W):
            if (bits >> (CHAR_W - 1 - c)) & 1:
                # Shift left by left_col so the leftmost ink sits at col 0
                # of this glyph's own coordinate space.
                shifted_col = c - left_col
                cx = shifted_col * CELL + CELL // 2
                cy = GLYPH_H - BASELINE_Y - (r * CELL + CELL // 2)
                draw_circle(pen, cx, cy, DOT_RADIUS)

    # Advance = ink width + 1 cell of right padding.
    advance = (ink_cells + 1) * CELL
    return pen.glyph(), advance


def build_notdef():
    """Hollow rectangle glyph for unmapped characters. Sits between baseline
    and cap height."""
    pen = TTGlyphPen(None)
    top = ASCENDER
    bottom = 0
    # Outer rectangle — counterclockwise in Y-up (fills interior)
    pen.moveTo((50, bottom))
    pen.lineTo((GLYPH_W - 50, bottom))
    pen.lineTo((GLYPH_W - 50, top))
    pen.lineTo((50, top))
    pen.closePath()
    # Inner rectangle — clockwise in Y-up (punches hole)
    pen.moveTo((100, bottom + 50))
    pen.lineTo((100, top - 50))
    pen.lineTo((GLYPH_W - 100, top - 50))
    pen.lineTo((GLYPH_W - 100, bottom + 50))
    pen.closePath()
    return pen.glyph()


def build_empty():
    """Empty glyph (no contours) for space."""
    pen = TTGlyphPen(None)
    return pen.glyph()


def main():
    # ── Glyph order (index 0 MUST be .notdef) ──
    ordered_chars = sorted(DOT_FONT.keys())
    glyph_order = ['.notdef'] + [glyph_name_for(ch) for ch in ordered_chars]

    # ── Build glyphs (each glyph returns its own advance width) ──
    glyphs = {'.notdef': build_notdef()}
    advance_widths = {'.notdef': NOTDEF_ADVANCE}
    cmap = {}

    for ch in ordered_chars:
        name = glyph_name_for(ch)
        if ch == ' ':
            glyphs[name] = build_empty()
            advance_widths[name] = SPACE_ADVANCE
        else:
            glyph, advance = build_glyph(DOT_FONT[ch])
            glyphs[name] = glyph
            advance_widths[name] = advance
        cmap[ord(ch)] = name

    # ── FontBuilder ──
    fb = FontBuilder(UPM, isTTF=True)
    fb.setupGlyphOrder(glyph_order)
    fb.setupCharacterMap(cmap)
    fb.setupGlyf(glyphs)
    fb.setupHorizontalMetrics({n: (advance_widths[n], 0) for n in glyph_order})
    fb.setupHorizontalHeader(
        ascent=ASCENDER,
        descent=DESCENDER,
    )

    family = "Foundly Dot Matrix"
    ps_name = "FoundlyDotMatrix-Regular"

    fb.setupNameTable({
        "copyright": "Proprietary — internal Foundly brand asset, not for redistribution.",
        "familyName": family,
        "styleName": "Regular",
        "uniqueFontIdentifier": f"Foundly:{family}:2026",
        "fullName": f"{family} Regular",
        "version": "Version 1.000",
        "psName": ps_name,
        "licenseDescription": "Internal use only — Foundly brand asset.",
    })

    fb.setupOS2(
        sTypoAscender=ASCENDER,
        sTypoDescender=DESCENDER,
        sTypoLineGap=LINE_GAP,
        usWinAscent=ASCENDER,
        usWinDescent=abs(DESCENDER),
        sxHeight=X_HEIGHT,
        sCapHeight=CAP_HEIGHT,
        sFamilyClass=0x0000,  # No Classification — display/brand font, proportional
    )

    fb.setupPost(isFixedPitch=0)  # proportional, not monospace

    # ── Save TTF ──
    ttf_path = os.path.join(_here, "foundly-dot-matrix.ttf")
    fb.font.save(ttf_path)
    ttf_size = os.path.getsize(ttf_path)
    print(f"[OK] TTF written: {ttf_path} ({ttf_size:,} bytes)")

    # ── Save WOFF2 ──
    fb.font.flavor = "woff2"
    woff2_path = os.path.join(_here, "foundly-dot-matrix.woff2")
    fb.font.save(woff2_path)
    woff2_size = os.path.getsize(woff2_path)
    print(f"[OK] WOFF2 written: {woff2_path} ({woff2_size:,} bytes)")

    narrow = min((w for n, (w, _) in
                  [(n, (advance_widths[n], 0)) for n in glyph_order if n not in ('.notdef', 'space')]))
    wide = max((w for n, (w, _) in
                [(n, (advance_widths[n], 0)) for n in glyph_order if n not in ('.notdef', 'space')]))
    print(f"[OK] {len(ordered_chars)} glyphs + .notdef, proportional advance {narrow}..{wide}u, cap-height={CAP_HEIGHT}u")


if __name__ == "__main__":
    try:
        main()
    except ImportError as exc:
        print(f"Error: {exc}")
        print("Install dependencies: pip install fonttools brotli")
        sys.exit(1)
