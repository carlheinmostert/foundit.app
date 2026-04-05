# FoundIt Categories — Icon Subject Manifest

This reference lists all L1 and L2 categories in the FoundIt system, along with
the current icon concept and suggested visual approach for each.

Source: `src/FoundIt.Api/Data/SeedData.cs`

---

## L1 Categories (10 total — these have icons in CategoryIcons.cs)

| # | Category | Current Icon Concept | L2 Subcategories |
|---|----------|---------------------|------------------|
| 1 | Clothing | T-shirt silhouette (v-neck with sleeves) | School Uniform, Casual Wear, Sportswear, Outerwear, Swimwear |
| 2 | Bags | Backpack with straps and handle | Backpack, Lunch Bag, Sports Bag, Travel Bag |
| 3 | Electronics | Laptop with stand/line below | Laptop, Tablet, Phone, Headphones, Smartwatch |
| 4 | School Supplies | Pencil (angled, with edit dot) | Pencil Case, Calculator, Stationery Set |
| 5 | Sports Equipment | Racket/paddle with ball | Cricket Bat, Soccer Boots, Tennis Racket, Hockey Stick, Skateboard |
| 6 | Drinkware | Mug with handle and steam lines | Water Bottle, Flask, Sippy Cup |
| 7 | Lunchware | Lunch box with lid line and latches | Lunch Box, Food Container |
| 8 | Accessories | Watch face (double circle + hands) | Watch, Sunglasses, Jewellery, Keys, Wallet |
| 9 | Musical Instruments | Musical notes (beamed eighth notes) | Guitar, Violin, Recorder, Keyboard |
| 10 | My Stuff | 3D hexagonal box / cube | *(none — catch-all category)* |

## Special Icons (always include in every generation)

These icons MUST be included in every icon generation session alongside the L1 categories.
They are not optional — the system requires them. They live IN the `Icons` dictionary,
not as separate fields — they go through the same `GetIcon()` code path as every other icon.

| Dictionary Key | Concept | Usage |
|----------------|---------|-------|
| **"All"** | "All categories" filter — four squares in a 2x2 grid. Appears as the first option in the category filter bar. Must read as "everything". | `GetIcon("All")` — CategorySelector first filter button. |
| **DefaultIcon** | Fallback for unknown/unrecognised categories. Circle with plus sign. | `GetIcon()` returns this when category name doesn't match any dictionary entry. This is the only icon that is NOT in the dictionary — it's a `private const string` used as the fallback. |

## Known Issue

The dictionary contains both `"Sports"` and `"Sports Equipment"` keys pointing to the
same SVG. This is a legacy migration artifact. When regenerating icons, ask the user
whether to keep both or consolidate to `"Sports Equipment"` only.

---

## Icon Design Guidelines per Category

### Clothing
- T-shirt is universally recognisable at small sizes
- The v-neck neckline + short sleeves reads clearly at 18px
- Avoid detail — no buttons, patterns, or pockets

### Bags
- Backpack straps are the key differentiator from a generic rectangle
- Two curved lines at top for straps, one for handle
- Keep the body simple — rounded rectangle

### Electronics
- Laptop screen (rectangle) on a base (line)
- The stand line below separates it from a generic rectangle
- At 18px, detail inside the screen is lost — keep it empty

### School Supplies
- Single pencil at ~45° angle works best at small sizes
- The current icon uses an edit/pen tool metaphor (point + body)
- Alternative: pencil + ruler crossed

### Sports Equipment
- Current icon is a racket with ball (circle + handle + cross lines)
- Works well because the circle + line is distinctive at small size
- Alternative: simple ball (but less distinctive)

### Drinkware
- Mug shape with handle is more recognisable than a bottle at small sizes
- Steam lines above give life and prevent confusion with a bucket
- Alternative: water bottle silhouette (taller, thinner)

### Lunchware
- Rectangular box with lid line across middle
- Latch lines (vertical from top edge) add detail
- Keep it boxy — it needs to read differently from Bags

### Accessories
- Watch face (concentric circles) is the most iconic accessory
- Hour/minute hands give it recognition at tiny sizes
- Alternative: sunglasses (two circles + bridge)

### Musical Instruments
- Beamed eighth notes (♫) are the most universally musical symbol
- Current SVG uses a music note with two circles (note heads)
- Alternative: guitar silhouette (but harder to read at 18px)

### My Stuff
- 3D hexagonal box gives "container for anything" feel
- The isometric projection (polyline + vertical line) works at all sizes
- Keep it generic — this is the catch-all

---

## L2 Subcategory Icons (future extension)

L2 subcategories currently do NOT have dedicated icons — they appear as text chips
in the CategorySelector. If the user wants L2 icons:

- Each L2 icon must be visually related to its L1 parent
- L2 icons should have more detail/specificity than L1
- The L2 set for a given L1 should feel cohesive as a sub-family
- Start with the most populated L1 (Clothing has 5 L2s, Sports Equipment has 5 L2s)
