---
name: publish-brand-tool
description: Publish the brand config tool from the source directory to the published folder that Anya uses. Handles version bumping, updates the in-tool version history, archives a versioned snapshot to history, and overwrites the stable published file. Use when Carl says "publish the brand tool", "push the brand config to Anya", "release the config tool", or any variation of publishing/deploying the brand config tool.
---

# Publish Brand Config Tool

## Purpose

Publish the brand config tool so Anya gets the latest functionality. The filename stays the same (`brand-config-tool.html`) so her localStorage config is never disrupted. She sees what changed on the Version tab inside the tool.

## Paths

- **Source:** `src/Tools/Brand Config Tool/brand-config-tool.html`
- **Version file:** `src/Tools/Brand Config Tool/VERSION`
- **Published file:** `Brand/Published Brand Config Tool/brand-config-tool.html` (stable name, always overwritten)
- **History folder:** `Brand/Published Brand Config Tool/history/`

## Process

### Step 1: Read Current Version

Read `src/Tools/Brand Config Tool/VERSION`. If the file does not exist, create it with content `1`. Store the current version number.

### Step 2: Check for Changes

Compare the source file against `Brand/Published Brand Config Tool/brand-config-tool.html`. If they are identical, warn the user:

> "The source file is identical to the currently published version. There are no changes to publish."

Ask if they want to proceed anyway. If they say no, stop here.

### Step 3: Get Description

If the user provided a description as an argument (e.g., `/publish-brand-tool Added wireframe toggle`), use that. Otherwise, ask:

> "What changed in this version? (Brief description for the changelog)"

The description can be a single line or multiple bullet points. Wait for their response before continuing.

### Step 4: Bump Version

Increment the version number by 1. This is the new version number for this publish.

### Step 5: Update VERSION_HISTORY in the Source

In `src/Tools/Brand Config Tool/brand-config-tool.html`, find the `VERSION_HISTORY` JavaScript array. Add a new entry at the TOP of the array (index 0) with:

```javascript
{
    version: {NEW_VERSION},
    date: '{YYYY-MM-DD}',
    changes: ['{description line 1}', '{description line 2}', ...]
}
```

If the description has multiple bullet points or lines, split them into separate array entries. If it's a single description, use a single-element array.

### Step 6: Archive Current Published File

1. Ensure the history folder exists: `Brand/Published Brand Config Tool/history/` (create with `mkdir -p` if needed)
2. If `Brand/Published Brand Config Tool/brand-config-tool.html` exists, copy it to `Brand/Published Brand Config Tool/history/brand-config-tool-v{CURRENT_VERSION}.html` (the OLD version number, before the bump)

This keeps a snapshot of every published version for rollback.

### Step 7: Publish

Copy `src/Tools/Brand Config Tool/brand-config-tool.html` to `Brand/Published Brand Config Tool/brand-config-tool.html` (overwrite).

### Step 8: Update VERSION File

Write the new version number to `src/Tools/Brand Config Tool/VERSION`.

### Step 9: Commit

Stage and commit these files with the message:

```
Publish brand-config-tool v{NEW_VERSION}
```

Files to stage:
- `src/Tools/Brand Config Tool/brand-config-tool.html` (VERSION_HISTORY was updated)
- `src/Tools/Brand Config Tool/VERSION`
- `Brand/Published Brand Config Tool/brand-config-tool.html`
- `Brand/Published Brand Config Tool/history/brand-config-tool-v{OLD_VERSION}.html` (if archived)

Do NOT push. The auto-sync script or Carl will handle that.

### Step 10: Summary

Print a brief summary:

```
Published brand-config-tool v{NEW_VERSION}
  Published:    brand-config-tool.html (overwritten)
  Archived:     history/brand-config-tool-v{OLD_VERSION}.html
  Version tab:  Updated in source
  Committed:    Yes

Anya will receive this on the next auto-sync.
Her config is preserved via localStorage (filename unchanged).
```

## Important Notes

- The published filename is ALWAYS `brand-config-tool.html` -- never versioned. This keeps localStorage stable across publishes.
- Never modify or rename the existing `brand-config-tool v1 - play only.html` -- it is a legacy file
- The VERSION_HISTORY array in the HTML source is the in-tool changelog that Anya sees on the Version tab -- always keep it in sync
- Keep descriptions in plain language that Anya can understand -- no technical jargon
- Do not push to remote -- let auto-sync or Carl handle that
