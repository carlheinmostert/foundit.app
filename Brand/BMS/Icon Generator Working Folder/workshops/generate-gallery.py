#!/usr/bin/env python3
"""
Generate an icon gallery HTML from an icons.json workshop file.

Usage:
    python3 generate-gallery.py <style-slug>

Example:
    python3 generate-gallery.py charcoal

Reads:  workshops/<style-slug>/icons.json
Writes: workshops/<style-slug>/<style-slug>-gallery.html
"""

import json, sys, os

if len(sys.argv) < 2:
    print("Usage: python3 generate-gallery.py <style-slug>")
    sys.exit(1)

slug = sys.argv[1]
script_dir = os.path.dirname(os.path.abspath(__file__))
workshop_dir = os.path.join(script_dir, slug)
json_path = os.path.join(workshop_dir, "icons.json")
html_path = os.path.join(workshop_dir, f"{slug}-gallery.html")

if not os.path.exists(json_path):
    print(f"Error: {json_path} not found")
    sys.exit(1)

with open(json_path, 'r') as f:
    data = json.load(f)

style = data.get("style", slug)
version = data.get("version", "?")
icons = data.get("icons", {})
default_icon = data.get("defaultIcon", "")

# Sample names for each icon
samples = {
    'Clothing': ("Emma's Clothing", "School Uniform · Casual Wear"),
    'Bags': ("Liam's Bags", "Backpack · Lunch Bag"),
    'Electronics': ("Sophie's Electronics", "Laptop · Tablet · Phone"),
    'School Supplies': ("Jake's School Supplies", "Pencil Case · Calculator"),
    'Sports': ("Mia's Sports", "Olympic Rings"),
    'Sports Equipment': ("Mia's Sports Equipment", "Cricket · Soccer · Tennis"),
    'Drinkware': ("Noah's Drinkware", "Water Bottle · Flask"),
    'Lunchware': ("Olivia's Lunchware", "Lunch Box · Food Container"),
    'Accessories': ("Ethan's Accessories", "Watch · Sunglasses · Keys"),
    'Musical Instruments': ("Ava's Musical Instruments", "Guitar · Violin · Recorder"),
    'My Stuff': ("Isla's My Stuff", "Catch-all"),
    'All': ("All Items", "Show everything"),
    'Default': ("Unknown Category", "Fallback icon"),
}

# Build cards
cards = ""
shown = set()
for name, svg in icons.items():
    # Skip Sports (duplicate of Sports Equipment)
    if name == 'Sports':
        continue
    title, subtitle = samples.get(name, (name, ""))
    shown.add(name)
    cards += f'''
  <div class="card">
    <h2>{name}</h2>
    <div class="icon-row">
      <div class="icon-main">{svg}</div>
      <div class="icon-text">
        <div class="font-sample">
          <div class="font-title">{title} <span class="css-tag">.card-title</span></div>
          <div class="font-subtitle">{subtitle} <span class="css-tag">.card-subtitle</span></div>
        </div>
      </div>
    </div>
    <div class="size-strip">
      <div class="size-item"><div class="size-box" style="width:44px;height:44px;">{svg}</div><span class="size-label">44px · Filter bar</span></div>
      <div class="size-item"><div class="size-box" style="width:80px;height:80px;">{svg}</div><span class="size-label">80px · Card icon</span></div>
      <div class="size-item"><div class="size-box" style="width:200px;height:200px;">{svg}</div><span class="size-label">200px · Hero/Detail</span></div>
    </div>
  </div>
'''

# Add Default icon card
if default_icon:
    title, subtitle = samples.get('Default', ("Default", "Fallback"))
    cards += f'''
  <div class="card">
    <h2>Default (Fallback)</h2>
    <div class="icon-row">
      <div class="icon-main">{default_icon}</div>
      <div class="icon-text">
        <div class="font-sample">
          <div class="font-title">{title} <span class="css-tag">.card-title</span></div>
          <div class="font-subtitle">{subtitle} <span class="css-tag">.card-subtitle</span></div>
        </div>
      </div>
    </div>
    <div class="size-strip">
      <div class="size-item"><div class="size-box" style="width:44px;height:44px;">{default_icon}</div><span class="size-label">44px · Filter bar</span></div>
      <div class="size-item"><div class="size-box" style="width:80px;height:80px;">{default_icon}</div><span class="size-label">80px · Card icon</span></div>
      <div class="size-item"><div class="size-box" style="width:200px;height:200px;">{default_icon}</div><span class="size-label">200px · Hero/Detail</span></div>
    </div>
  </div>
'''

icon_count = len([k for k in icons if k != 'Sports'])

html = f'''<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="UTF-8">
<meta name="viewport" content="width=device-width, initial-scale=1.0">
<title>FoundIt Icon Gallery — {style} v{version}</title>
<link href="https://fonts.googleapis.com/css2?family=Fraunces:ital,wght@0,400;0,600;0,700;1,400&family=DM+Sans:wght@300;400;500;600;700&family=Caveat:wght@400;700&family=Karla:wght@400;500&display=swap" rel="stylesheet">
<style>
  * {{ margin: 0; padding: 0; box-sizing: border-box; }}
  body {{ font-family: 'DM Sans', sans-serif; background: #EDEBE4; color: #1a1a1a; padding: 40px 24px; }}
  header {{ text-align: center; margin-bottom: 32px; }}
  header h1 {{ font-family: 'Fraunces', serif; font-weight: 700; font-size: 32px; margin-bottom: 8px; }}
  header p {{ font-size: 13px; color: #666; max-width: 640px; margin: 0 auto; line-height: 1.6; }}
  .badge {{ display: inline-block; background: #1a1a1a; color: #EDEBE4; font-size: 11px; font-weight: 600; letter-spacing: 0.05em; padding: 3px 10px; border-radius: 3px; margin-bottom: 12px; }}
  .info-box {{ max-width: 800px; margin: 0 auto 20px; padding: 20px 24px; background: #FDFCF8; border-radius: 4px; border: 1px solid #e8e5dd; }}
  .info-title {{ font-family: 'Fraunces', serif; font-size: 22px; font-weight: 700; color: #1a1a1a; margin-bottom: 4px; }}
  .info-desc {{ font-family: 'DM Sans', sans-serif; font-size: 13px; color: #666; line-height: 1.5; margin-bottom: 8px; }}
  .info-meta {{ font-family: 'DM Sans', sans-serif; font-size: 11px; color: #999; }}
  .css-map {{ display: flex; flex-wrap: wrap; gap: 12px; font-family: 'DM Sans', sans-serif; font-size: 12px; color: #666; line-height: 1.8; }}
  .grid {{ display: grid; grid-template-columns: repeat(auto-fill, minmax(520px, 1fr)); gap: 28px; max-width: 1200px; margin: 0 auto; }}
  .card {{ background: #FDFCF8; border-radius: 3px; box-shadow: 1px 1px 0px #ddd, 2px 2px 0 #e8e5dd, 0 4px 24px rgba(0,0,0,0.06); padding: 24px 20px 16px; transition: transform 0.25s, box-shadow 0.25s; }}
  .card:hover {{ transform: translateY(-4px) rotate(0.3deg); box-shadow: 1px 1px 0px #ccc, 4px 4px 0 #dedad2, 0 14px 36px rgba(0,0,0,0.1); }}
  .card h2 {{ font-family: 'Fraunces', serif; font-style: italic; font-weight: 400; font-size: 18px; margin-bottom: 14px; text-align: center; }}
  .icon-row {{ display: flex; align-items: center; gap: 20px; }}
  .icon-main {{ width: 160px; height: 160px; flex-shrink: 0; display: flex; align-items: center; justify-content: center; }}
  .icon-main svg {{ width: 160px; height: 160px; outline: 1px dashed rgba(180,170,160,0.5); }}
  .icon-text {{ flex: 1; min-width: 0; }}
  .size-strip {{ display: flex; align-items: flex-end; justify-content: center; gap: 24px; padding: 14px 0; border-top: 1px solid #e8e5dd; margin-top: 14px; }}
  .size-item {{ display: flex; flex-direction: column; align-items: center; gap: 6px; }}
  .size-box {{ display: flex; align-items: center; justify-content: center; outline: 1px dashed rgba(180,170,160,0.4); }}
  .size-box svg {{ width: 100%; height: 100%; }}
  .size-label {{ font-size: 10px; color: #999; letter-spacing: 0.03em; }}
  .font-sample {{ padding: 0; text-align: left; }}
  .font-title {{ font-family: 'Caveat', cursive; font-weight: 700; font-size: 26px; color: #2a2a2a; line-height: 1.2; }}
  .font-subtitle {{ font-family: 'Karla', sans-serif; font-weight: 400; font-size: 13px; color: #888; margin-top: 4px; }}
  .css-tag {{ display: inline-block; font-family: 'DM Sans', sans-serif; font-size: 9px; font-weight: 500; color: #fff; background: #0d1f3c; padding: 1px 6px; border-radius: 2px; vertical-align: middle; margin-left: 6px; opacity: 0.7; }}
</style>
</head>
<body>

<header>
  <span class="badge">{style.upper()} — v{version} WORKSHOP</span>
  <h1>Icon Gallery — {style.title()}</h1>
  <p>Source: icons.json · Sizes: 44px (filter bar), 80px (card), 200px (hero) · Workshop sandbox — not production</p>
</header>

<div class="info-box">
  <div class="info-title">{style.title()}</div>
  <div class="info-desc">Workshop gallery generated from icons.json. Edit icons.json to make changes. Use "publish" to push to CategoryIcons.cs.</div>
  <div class="info-meta">Per-icon tight viewBox · {icon_count} icons + Default</div>
</div>

<div class="info-box">
  <div style="font-size:12px;font-weight:600;color:#0d1f3c;margin-bottom:8px;text-transform:uppercase;letter-spacing:0.05em;">CSS Class Map</div>
  <div class="css-map">
    <div><span class="css-tag">.card-icon svg</span> Card icon</div>
    <div><span class="css-tag">.card-title</span> Category name</div>
    <div><span class="css-tag">.card-subtitle</span> Item name</div>
    <div><span class="css-tag">.category-icon-hero</span> Hero bg</div>
    <div><span class="css-tag">.category-icon-hero svg</span> Hero icon</div>
  </div>
</div>

<div class="grid">
{cards}
</div>

<footer style="text-align:center; margin-top:48px; padding:24px; color:#999; font-size:12px;">
  {style.title()} v{version} · Workshop · {icon_count} icons + Default · Generated from icons.json
</footer>

</body>
</html>'''

with open(html_path, 'w') as f:
    f.write(html)

print(f"Gallery written to {html_path}")
print(f"  {icon_count} icons + Default")
