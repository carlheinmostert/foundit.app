#!/usr/bin/env python3
"""
Generate pure vector SVG files for a logo variant.

Usage:
    python3 generate-svgs.py <variant-slug> [output-dir]

Reads:  workshops/<slug>/qr-config.json
Writes: 5 SVG files to output-dir (defaults to workshops/<slug>/published/)
"""

import json, sys, os, math

# ── QR Code Generator (segno library or fallback) ──
try:
    import segno
    HAS_SEGNO = True
except ImportError:
    HAS_SEGNO = False

if len(sys.argv) < 2:
    print("Usage: python3 generate-svgs.py <variant-slug> [output-dir]")
    sys.exit(1)

slug = sys.argv[1]
script_dir = os.path.dirname(os.path.abspath(__file__))
config_path = os.path.join(script_dir, "workshops", slug, "qr-config.json")

with open(config_path) as f:
    CONFIG = json.load(f)

C = CONFIG["colors"]
output_dir = sys.argv[2] if len(sys.argv) > 2 else os.path.join(script_dir, "workshops", slug, "published")
os.makedirs(output_dir, exist_ok=True)

# ── Dot-matrix font ──
CHAR_W, CHAR_H, CHAR_GAP = 5, 7, 1
DOT_FONT = {
    'F': [0b11111,0b10000,0b10000,0b11110,0b10000,0b10000,0b10000],
    'O': [0b01110,0b10001,0b10001,0b10001,0b10001,0b10001,0b01110],
    'U': [0b10001,0b10001,0b10001,0b10001,0b10001,0b10001,0b01110],
    'N': [0b10001,0b11001,0b10101,0b10011,0b10001,0b10001,0b10001],
    'D': [0b11100,0b10010,0b10001,0b10001,0b10001,0b10010,0b11100],
    'T': [0b11111,0b00100,0b00100,0b00100,0b00100,0b00100,0b00100],
    'H': [0b10001,0b10001,0b10001,0b11111,0b10001,0b10001,0b10001],
    'A': [0b01110,0b10001,0b10001,0b11111,0b10001,0b10001,0b10001],
    'B': [0b11110,0b10001,0b10001,0b11110,0b10001,0b10001,0b11110],
    'P': [0b11110,0b10001,0b10001,0b11110,0b10000,0b10000,0b10000],
    'L': [0b10000,0b10000,0b10000,0b10000,0b10000,0b10000,0b11111],
    'S': [0b01111,0b10000,0b10000,0b01110,0b00001,0b00001,0b11110],
    'R': [0b11110,0b10001,0b10001,0b11110,0b10100,0b10010,0b10001],
    'E': [0b11111,0b10000,0b10000,0b11110,0b10000,0b10000,0b11111],
    'I': [0b01110,0b00100,0b00100,0b00100,0b00100,0b00100,0b01110],
    'W': [0b10001,0b10001,0b10001,0b10101,0b10101,0b11011,0b10001],
    'Y': [0b10001,0b10001,0b01010,0b00100,0b00100,0b00100,0b00100],
    '.': [0b00000,0b00000,0b00000,0b00000,0b00000,0b01100,0b01100],
    ' ': [0b00000,0b00000,0b00000,0b00000,0b00000,0b00000,0b00000],
    '|': [0b00000,0b00000,0b01100,0b01100,0b00000,0b00000,0b00000],
}

TAG_RATIO = 0.6375
TAG_RATIO_SMALL = TAG_RATIO * 0.7

# ── QR Code generation ──
def generate_qr_matrix(url):
    """Generate QR code matrix. Returns (module_count, is_dark_fn)"""
    if HAS_SEGNO:
        qr = segno.make(url, error='H')
        matrix = qr.matrix
        mc = len(matrix)
        return mc, lambda r, c: bool(matrix[r][c])
    else:
        # Fallback: use subprocess to extract from the viewer's QR library via a tiny JS snippet
        # Since we don't have node, use segno. If not available, error out.
        print("Error: 'segno' Python package required. Install with: pip3 install segno")
        sys.exit(1)

# ── SVG Builder Functions (identical logic to viewer.html) ──

def svg_dot_text(text, dot_size, color, h_pad=None):
    total_cols = len(text) * (CHAR_W + CHAR_GAP) - CHAR_GAP
    px = h_pad if h_pad is not None else 1
    py = 1
    w = (total_cols + px * 2) * dot_size
    h = (CHAR_H + py * 2) * dot_size
    dr = dot_size * 0.4
    circles = []
    for ci, ch in enumerate(text):
        g = DOT_FONT.get(ch)
        if not g:
            continue
        x_off = (px + ci * (CHAR_W + CHAR_GAP)) * dot_size
        for r in range(CHAR_H):
            bits = g[r]
            for c in range(CHAR_W):
                if (bits >> (CHAR_W - 1 - c)) & 1:
                    cx = x_off + (c + 0.5) * dot_size
                    cy = (py + r + 0.5) * dot_size
                    circles.append(f'<circle cx="{cx:.2f}" cy="{cy:.2f}" r="{dr:.2f}" fill="{color}"/>')
    return {"svg": "".join(circles), "width": w, "height": h}


def svg_ring_check(cx, cy, size, dot_r):
    motif = CONFIG["motif"]
    logo_r = size / 2 - dot_r
    gap = dot_r * motif["ringGapMultiplier"]
    n = max(8, round(2 * math.pi * logo_r / gap))
    els = []
    for i in range(n):
        a = (i / n) * math.pi * 2 - math.pi / 2
        rx = cx + math.cos(a) * logo_r
        ry = cy + math.sin(a) * logo_r
        els.append(f'<circle cx="{rx:.2f}" cy="{ry:.2f}" r="{dot_r:.2f}" fill="{C["ring"]}"/>')

    s = logo_r * motif["checkmarkScale"]
    p1 = (cx - s * 0.55, cy + s * 0.1)
    p2 = (cx - s * 0.05, cy + s * 0.5)
    p3 = (cx + s * 0.65, cy - s * 0.5)
    cdr = max(dot_r * motif["checkmarkDotMultiplier"], dot_r + 0.5)
    sp = cdr * motif["checkmarkSpacing"]
    len1 = math.sqrt((p2[0] - p1[0]) ** 2 + (p2[1] - p1[1]) ** 2)
    len2 = math.sqrt((p3[0] - p2[0]) ** 2 + (p3[1] - p2[1]) ** 2)
    total_len = len1 + len2
    cnt = max(4, round(total_len / sp))
    for i in range(cnt + 1):
        d = i / cnt * total_len
        if d <= len1:
            t = d / len1
            px = p1[0] + (p2[0] - p1[0]) * t
            py = p1[1] + (p2[1] - p1[1]) * t
        else:
            t = (d - len1) / len2
            px = p2[0] + (p3[0] - p2[0]) * t
            py = p2[1] + (p3[1] - p2[1]) * t
        els.append(f'<circle cx="{px:.2f}" cy="{py:.2f}" r="{cdr:.2f}" fill="{C["tick"]}"/>')
    return "".join(els)


def svg_qr(mc, is_dark, size_px):
    qr_cfg = CONFIG["qr"]
    motif = CONFIG["motif"]
    margin = qr_cfg["margin"]
    tm = mc + margin * 2
    cs = size_px / tm
    r = max(cs * qr_cfg["moduleCornerRadius"], 0.5)
    cx = size_px / 2
    cy = size_px / 2
    ms = size_px * motif["sizeRatio"]
    mdr = ms * motif["dotRadiusRatio"]
    cr = ms / 2 + mdr * 3
    rects = []
    for row in range(mc):
        for col in range(mc):
            if is_dark(row, col):
                mx = (col + margin) * cs + cs / 2
                my = (row + margin) * cs + cs / 2
                dist = math.sqrt((mx - cx) ** 2 + (my - cy) ** 2)
                if dist < cr:
                    continue
                x = (col + margin) * cs
                y = (row + margin) * cs
                rects.append(f'<rect x="{x:.2f}" y="{y:.2f}" width="{cs:.2f}" height="{cs:.2f}" rx="{r:.2f}" ry="{r:.2f}" fill="{C["module"]}"/>')
    motif_svg = svg_ring_check(cx, cy, ms, mdr)
    return {"svg": "".join(rects) + motif_svg, "width": size_px, "height": size_px}


def wrap_svg(content, width, height):
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {width:.2f} {height:.2f}" width="{width:.2f}" height="{height:.2f}">{content}</svg>'


def write_svg(filename, content, width, height):
    filepath = os.path.join(output_dir, filename)
    with open(filepath, 'w') as f:
        f.write(wrap_svg(content, width, height))
    print(f"  {filename} ({width:.0f}x{height:.0f})")


# ── Generate QR ──
url = CONFIG["urls"][0]
mc, is_dark = generate_qr_matrix(url)

# 1. Standalone (400px)
px = 400
nds = px * 0.0104
gap_pull = nds * 3
qr_svg = svg_qr(mc, is_dark, px)
name_svg = svg_dot_text(CONFIG["text"]["brandName"], nds, C["module"])
tag_svg = svg_dot_text(CONFIG["text"]["tagline"], nds * TAG_RATIO, C["tagline"])
total_w = max(qr_svg["width"], name_svg["width"], tag_svg["width"])
name_y = qr_svg["height"] - gap_pull
tag_y = name_y + name_svg["height"]
total_h = tag_y + tag_svg["height"]
content = f'<g transform="translate({(total_w - qr_svg["width"]) / 2:.2f},0)">{qr_svg["svg"]}</g>'
content += f'<g transform="translate({(total_w - name_svg["width"]) / 2:.2f},{name_y:.2f})">{name_svg["svg"]}</g>'
content += f'<g transform="translate({(total_w - tag_svg["width"]) / 2:.2f},{tag_y:.2f})">{tag_svg["svg"]}</g>'
write_svg("logo.svg", content, total_w, total_h)

# 2. Inline (80px height)
h = 80
char_block = CHAR_H + 2
total_scale = char_block * (1 + TAG_RATIO_SMALL)
name_dot = h / total_scale
tag_dot = name_dot * TAG_RATIO_SMALL
qr_px = h
gap = max(3, h * 0.06)
qr_svg = svg_qr(mc, is_dark, qr_px)
name_svg = svg_dot_text(CONFIG["text"]["brandName"], name_dot, C["module"], 0)
tag_svg = svg_dot_text(CONFIG["text"]["tagline"], tag_dot, C["tagline"], 0)
text_w = max(name_svg["width"], tag_svg["width"])
text_h = name_svg["height"] + tag_svg["height"]
total_w = qr_svg["width"] + gap + text_w
total_h = max(qr_svg["height"], text_h)
text_y = (total_h - text_h) / 2
content = f'<g transform="translate(0,{(total_h - qr_svg["height"]) / 2:.2f})">{qr_svg["svg"]}</g>'
content += f'<g transform="translate({qr_svg["width"] + gap:.2f},{text_y:.2f})">{name_svg["svg"]}</g>'
content += f'<g transform="translate({qr_svg["width"] + gap:.2f},{text_y + name_svg["height"]:.2f})">{tag_svg["svg"]}</g>'
write_svg("logo-inline.svg", content, total_w, total_h)

# 3. Powered By (80px height)
h = 80
pb_text = CONFIG.get("poweredBy", {}).get("text", "POWERED BY")
PB_RATIO = TAG_RATIO_SMALL * 0.7
total_scale = char_block * (PB_RATIO + 1 + TAG_RATIO_SMALL)
name_dot = h / total_scale
tag_dot = name_dot * TAG_RATIO_SMALL
pb_dot = name_dot * PB_RATIO
qr_px = h
gap = max(3, h * 0.06)
qr_svg = svg_qr(mc, is_dark, qr_px)
pb_svg = svg_dot_text(pb_text, pb_dot, C["tagline"], 0)
name_svg = svg_dot_text(CONFIG["text"]["brandName"], name_dot, C["module"], 0)
tag_svg = svg_dot_text(CONFIG["text"]["tagline"], tag_dot, C["tagline"], 0)
text_w = max(pb_svg["width"], name_svg["width"], tag_svg["width"])
text_h = pb_svg["height"] + name_svg["height"] + tag_svg["height"]
total_w = qr_svg["width"] + gap + text_w
total_h = max(qr_svg["height"], text_h)
text_y = (total_h - text_h) / 2
content = f'<g transform="translate(0,{(total_h - qr_svg["height"]) / 2:.2f})">{qr_svg["svg"]}</g>'
content += f'<g transform="translate({qr_svg["width"] + gap:.2f},{text_y:.2f})">{pb_svg["svg"]}</g>'
content += f'<g transform="translate({qr_svg["width"] + gap:.2f},{text_y + pb_svg["height"]:.2f})">{name_svg["svg"]}</g>'
content += f'<g transform="translate({qr_svg["width"] + gap:.2f},{text_y + pb_svg["height"] + name_svg["height"]:.2f})">{tag_svg["svg"]}</g>'
write_svg("logo-powered-by.svg", content, total_w, total_h)

# 4. Text Only (80px height)
h = 80
total_scale = char_block * (1 + TAG_RATIO_SMALL)
name_dot = h / total_scale
tag_dot = name_dot * TAG_RATIO_SMALL
name_svg = svg_dot_text(CONFIG["text"]["brandName"], name_dot, C["module"], 0)
tag_svg = svg_dot_text(CONFIG["text"]["tagline"], tag_dot, C["tagline"], 0)
total_w = max(name_svg["width"], tag_svg["width"])
total_h = name_svg["height"] + tag_svg["height"]
content = f'<g transform="translate({(total_w - name_svg["width"]) / 2:.2f},0)">{name_svg["svg"]}</g>'
content += f'<g transform="translate({(total_w - tag_svg["width"]) / 2:.2f},{name_svg["height"]:.2f})">{tag_svg["svg"]}</g>'
write_svg("logo-textonly.svg", content, total_w, total_h)

# 5. Motif (200px)
px = 200
ms = px * 0.9
mdr = ms * CONFIG["motif"]["dotRadiusRatio"]
motif = svg_ring_check(px / 2, px / 2, ms, mdr)
write_svg("logo-motif.svg", motif, px, px)

print(f"\nAll 5 SVGs written to: {output_dir}")
