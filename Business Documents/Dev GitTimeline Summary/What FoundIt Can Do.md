# What FoundIt Can Do

> A plain-language guide to every feature in the system, told through the eyes of the people who use it.
>
> **Last updated:** 13 April 2026

---

**Contents**

- [The People Who Use FoundIt](#the-people-who-use-foundit)
- [The Parent](#the-parent)
- [The Finder](#the-finder)
- [The Admin](#the-admin)
- [How the Pieces Fit Together](#how-the-pieces-fit-together)

---

## The People Who Use FoundIt

FoundIt has three distinct roles — each sees a completely different experience tailored to what they need to do:

| Role | Who they are | What they care about |
|------|-------------|---------------------|
| **Parent** | A registered user (usually a parent) who tracks belongings | Registering items, printing QR tags, getting notified when something is found |
| **Finder** | Anyone who scans a QR tag on a found item | Reporting where they found something — quickly and without signing up |
| **Admin** | Carl or Anya, managing the platform | Product catalogue, pricing, order fulfilment, pre-printed tag distribution |

---

## The Parent

The parent is FoundIt's primary customer. Everything below is what they can do today.

### Getting Started

- **Sign up and log in** — standard email/password authentication.
- **Set up their profile** — display name, phone number, and shipping address for print orders.
- **Connect WhatsApp** — enter their number, receive a 6-digit verification code, confirm. Once verified they can opt in to WhatsApp alerts when someone scans one of their tags.

### Managing the Household

- **Create family members** — add children or household members by name, with a chosen avatar icon and relationship label.
- **Assign items to family members** — so "Ella's lunchbox" and "Mom's keys" are clearly separated on the dashboard.
- **Filter the dashboard by person** — quickly see just one family member's items.

### Registering Items

- **Add a new item** — give it a name, pick a category (two-level hierarchy: e.g. "Clothing" → "School Uniform"), write a description, assign to a family member, optionally upload photos.
- **A QR tag is created automatically** — every new item gets a unique 7-character code (like `ABCDEFG`) that becomes the scannable QR tag. No extra steps needed.
- **Edit any time** — all fields auto-save as you type. No save button.

### Printing QR Tags (Self-Print — Free)

The parent can print tags at home using their own printer. This costs one print credit per tag. There are two paper options, each suited to a different situation:

**Plain A4 paper** — the simplest option. The system tiles multiple QR tag stickers onto a standard A4 page. The parent prints, then cuts them out with scissors or a craft knife. Best for parents who want to get started immediately with no special supplies.

**Pre-cut sticker sheets** — for parents who buy off-the-shelf label sheets (like Avery-style peel-and-stick sheets from a stationery shop). The parent tells the system the sheet's layout (how many rows and columns, the label size, margins), and the QR tags are positioned to align with the pre-cut labels. After printing, each sticker peels off ready to stick — no cutting needed.

The self-print flow:

1. **Open the item** → tap "Print"
2. **Choose the paper type** — plain A4 or pre-cut sticker sheet
3. **Pick a tag design** — from the available self-print variants in the catalogue
4. **Configure the layout** — for sticker sheets: rows, columns, margins to match the physical sheet; for plain A4: how many copies to tile
5. **Print** — the browser's print dialog opens. The on-screen preview shows watermarked "PREVIEW" overlays to prevent screenshotting; the actual printed output is clean.
6. **Confirm or refund** — after printing, a strip appears asking "Did it print correctly?" If not, the credit is refunded instantly.

### Ordering Professional Prints (Paid)

For parents who want durable, professionally printed tags (waterproof vinyl stickers, custom die-cuts), there's a 5-step ordering flow:

1. **Designs** — browse the tag design catalogue and pick a variant and size for the item
2. **Products** — choose which physical products the design will be printed on (e.g. "12-pack waterproof sticker sheet", "24-pack pre-cut stickers") and set quantities
3. **Order** — review the line items and total, then add to cart
4. **Delivery** — confirm or enter a shipping address
5. **Checkout** — review the cart and pay via PayFast (South Africa's standard payment gateway)

After payment, the order appears in their order history. The admin team prints and ships it (see the Admin section below).

### Buying Print Credits

- **Browse credit packs** — e.g. "10-Print Pack" for R49, "25-Print Pack" for R99
- **Buy instantly** via PayFast, or add to cart alongside a print order
- **Balance visible in the header** — always shows how many prints they have left

### When Something Goes Missing

- **Mark an item as Lost** — the item gets a red "Lost" badge. The parent can write a custom message that finders will see (e.g. "Please help — this is Ella's school bag") and optionally offer a reward.
- **Get notified** — when anyone scans that tag, the parent receives:
  - An in-app notification (visible on the activity timeline)
  - A WhatsApp message (if opted in) with the location the finder reported
- **View the activity timeline** — every scan and finder report is logged with timestamp and location details.
- **Mark as Found** — once recovered, close the loop. The item goes back to normal status.

### Claiming a Pre-Printed Tag

If the parent received a physical tag (e.g. from a school handout), they can:
- **Scan the QR code** or visit the claim URL
- **Link it to a new item** — the tag is "claimed" and becomes theirs

---

## The Finder

The finder is someone who finds a tagged item and scans the QR code with their phone. They do **not** need to sign up or log in. The entire experience is two pages.

### Page 1: What They See

When they scan the QR code, their phone opens a simple page showing:

- **The item's category icon** (e.g. a lunchbox, backpack, keys)
- **The item name** and owner's display name (if the owner chose to share it)
- **If the item is marked Lost:** a red urgency banner, the owner's custom message, and the reward amount (if offered)
- **If the item is just Active (not lost):** a softer banner explaining the owner may not know it's missing
- A big **"I Found This"** button

### Page 2: The Report

After tapping "I Found This":

- **Location** (required) — a text field asking "Where exactly is this item right now?"
- **Their name** (optional) — in case the owner wants to say thank you
- **Contact details** (optional) — email or phone, collapsed by default to keep it simple
- **Photo** (optional) — take a picture of where the item is
- **GPS location** (optional) — share precise coordinates

After submitting, they see a **thank-you page** confirming the owner has been notified.

**Key design principle:** the finder experience is fast, no-signup, mobile-first, and asks for the minimum information needed — just the location. Everything else is optional.

---

## The Admin

Admins manage the platform's product catalogue, process orders, and distribute pre-printed tags. All admin pages include a context description at the top explaining what the page is for.

### Product Catalogue

The catalogue is the engine behind what parents see when they order prints:

- **Categories** — the two-level item taxonomy (e.g. "Electronics" → "Tablets"). Each category has an icon and can have sub-categories.
- **Tag Variants** — the visual designs for QR tags. Each variant defines the layout zones (banner area, QR code area, name strip), colours, aspect ratio, and whether it's available for self-print or premium-only. Edited with a live preview.
- **Print Products** — the physical products sold (e.g. "Waterproof Vinyl Sticker Sheet", "Pre-cut Sticker Pack"). Each has a name, description, and image.
- **Print Templates** — the physical dimensions (e.g. 35×35mm, 50×50mm, A4 sheet). Defines width, height, rows, columns, and spacing for sticker sheets.
- **Product Categories** — maps which products are available for which item categories (not all products suit all item types).
- **Pricing Matrix** — a grid of {product × template} → price. This is how "Vinyl Sheet in 50×50mm = R12.50" is configured.
- **Credit Bundles** — the print credit packs parents can buy (name, number of credits, price).

### Order Fulfilment

When a parent places a paid print order:

1. The order appears in the **Fulfilment** pipeline as "Submitted"
2. Admin moves it to **Processing** (printing the tags)
3. Then to **Shipped** (adds tracking number, dispatches via courier)
4. Finally **Delivered** (confirmed receipt)

Admins can also mark orders as refunded or cancelled, and adjust shipping details.

### Pre-Print Batch Distribution

For bulk distribution (e.g. partnering with a school):

1. **Create a batch** — give it a name (e.g. "Lincoln Primary Q2 2026"), set the quantity (e.g. 500 tags), and choose a tag variant design
2. **The system generates unique codes** — 500 unclaimed tags with unique 7-character IDs
3. **Print the batch** — two options:
   - **Self-print** — a dedicated print page renders all QR codes in a printable layout, ready to print in-house on a sticker printer
   - **Download print media** — export the batch artwork as production-ready files that can be sent to a professional print house for high-volume, high-quality printing (e.g. waterproof vinyl sheets, custom die-cuts)
4. **Distribute physically** — hand out the printed tags at the school or event
5. **Monitor claims** — watch as parents scan and claim their tags, linking them to items

---

## How the Pieces Fit Together

```
┌─────────────────────────────────────────────────────────┐
│                     PARENT (App)                         │
│                                                         │
│  Register Items → Print Tags → Track & Get Notified     │
│       │                │              ▲                  │
│       │          ┌─────┴─────┐        │                  │
│       │          │           │        │                  │
│       │     Self-Print    Order    WhatsApp              │
│       │     (free)       Prints    Alert                 │
│       │                  (paid)       │                  │
└───────┼──────────────────────┼────────┼──────────────────┘
        │                      │        │
        ▼                      ▼        │
┌──────────────┐    ┌──────────────┐    │
│  QR Tag on   │    │    ADMIN     │    │
│  Physical    │    │              │    │
│  Item        │    │  Fulfilment  │    │
│              │    │  Catalogue   │    │
│              │    │  Pre-Print   │    │
│              │    │  Batches     │    │
└──────┬───────┘    └──────────────┘    │
       │                                │
       ▼                                │
┌──────────────┐                        │
│   FINDER     │                        │
│              │                        │
│  Scans Tag → Reports Location ────────┘
│  (no signup)                          
└──────────────┘
```

### The Core Loop

1. **Parent registers an item** and prints a QR tag (self-print or ordered)
2. **Tag goes on the physical item** (lunchbox, jacket, keys)
3. **Item gets lost** — parent marks it as Lost in the app
4. **Someone finds it** and scans the QR code with their phone
5. **Finder reports the location** (and optionally their contact details)
6. **Parent gets notified** via WhatsApp and in-app — with the exact location
7. **Parent recovers the item** and marks it as Found

### What Makes It Work

- **No app needed for finders** — they just scan and see a web page. Zero friction.
- **Privacy by design** — the finder never sees the parent's phone number or address. The parent controls what's visible (name, reward amount).
- **Two printing paths** — self-print is free (just costs a credit), professional prints are available for parents who want durability.
- **Household-aware** — one account covers the whole family, with items grouped by person.
- **South African first** — PayFast for payments, WhatsApp for notifications, ZAR pricing.
