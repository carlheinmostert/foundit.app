# Icon Tool — Help

Welcome to the FoundIt Icon Tool. This tool helps you design, preview, and manage the icons used throughout the FoundIt app.

---

## Quick Start

Every command needs a **style name**. We currently have these styles:

| Style | Status | Published | Description |
|-------|--------|-----------|-------------|
| **charcoal** | ready | LIVE | Hand-drawn gestural sketch icons |
| **clean-outline** | ready | | Minimal line-art (original default) |
| **rounded-friendly** | draft | | Bubbly, playful icons (needs workshopping) |
| **bold-solid** | draft | | Filled shapes, strong silhouettes (needs workshopping) |

---

## What You Can Do

### Preview your icons
> "Show me the charcoal icons"
> "Refresh the charcoal gallery"
> "Open the charcoal workshop"

Opens the visual gallery showing all icons at the sizes they appear in the app (44px, 80px, 200px).

### Change an icon
> "Change the Sports Equipment icon in charcoal to a soccer ball"
> "Make the Clothing icon bigger in charcoal"
> "Tweak the All icon in charcoal — make it outlined instead of filled"

Edits happen in a safe workshop file. The live app is not affected until you publish.

### Publish to the app
> "Publish the charcoal icons"

Takes your workshop icons and pushes them to the production code. You'll need to rebuild and restart the app to see changes.

### Browse styles
> "List the available icon styles"
> "Describe the charcoal style"
> "Compare charcoal and clean-outline"

See what styles exist, their details, and how they differ.

### Workshop a style
> "Workshop the charcoal style"
> "Workshop the rounded-friendly style"

Iterate on a style's look using test icons — tweak stroke weight, corners, shading, etc.

### Add a new style
> "Add a new icon style called watercolour"
> "Create a retro pixel art style"

Describe a visual concept and a new style definition will be created with `draft` status. You can then workshop and refine it.

### Delete a style
> "Delete the rounded-friendly style"
> "Remove the bold-solid style"

Removes a style's reference file from the registry. You'll be asked to confirm before anything is deleted. Published/live styles will warn you before removal.

---

## Important Rules

1. **Always name the style.** "Refresh icons" won't work. Say "Refresh charcoal icons" instead.
2. **Workshop is safe.** Edits don't touch the live app until you explicitly say "publish".
3. **One style at a time.** Each style has its own workshop folder and icons.json file.

---

## How Icons Map to the App

Icons appear in 4 places:

| Where | Size | What you see |
|-------|------|-------------|
| **Filter bar** (dashboard top) | 44px | Small icon buttons for each category |
| **Item cards** (dashboard grid) | 80px | Icon + item name side by side |
| **Item detail** (click an item) | 200px | Large hero icon |
| **Finder page** (QR scan) | 200px+ | Hero icon when someone scans a tag |

The gallery preview shows each icon at these exact sizes so you can judge how they look in context.

---

## Files You Should Know About

| File | What it is |
|------|-----------|
| `Brand/Icon Generator Working Folder/workshops/charcoal/icons.json` | Your working copy of charcoal icons (safe to edit) |
| `Brand/Icon Generator Working Folder/workshops/charcoal/charcoal-gallery.html` | Visual preview (generated, don't edit directly) |
| `src/FoundIt.Shared/Helpers/CategoryIcons.cs` | Production code (only updated on "publish") |

---

## Need Help?

Just say "help with icons" or "icon help" at any time and this guide will open.
