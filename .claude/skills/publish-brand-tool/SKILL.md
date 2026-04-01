---
name: publish-brand-tool
description: Publish the brand config tool from the source directory to the published folder that Anya uses. Handles version bumping, creates a versioned archive copy and a stable "latest" copy, updates the changelog, and commits. Use when Carl says "publish the brand tool", "push the brand config to Anya", "release the config tool", or any variation of publishing/deploying the brand config tool.
---

# Publish Brand Config Tool

## Purpose

Copy the brand config tool from the development source to the published folder where Anya can safely use it via auto-sync. Each publish creates a versioned snapshot, updates a stable filename, and logs what changed.

## Paths

- **Source:** `src/Tools/Brand Config Tool/brand-config-tool.html`
- **Version file:** `src/Tools/Brand Config Tool/VERSION`
- **Published folder:** `Brand/Published Brand Config Tool/`
- **Stable filename:** `Brand/Published Brand Config Tool/brand-config-tool-latest.html`
- **History folder:** `Brand/Published Brand Config Tool/history/`
- **Changelog:** `Brand/Published Brand Config Tool/CHANGELOG.md`

## Process

### Step 1: Read Current Version

Read `src/Tools/Brand Config Tool/VERSION`. If the file does not exist, create it with content `1`. Store the current version number.

### Step 2: Check for Changes

Compare the source file against `Brand/Published Brand Config Tool/brand-config-tool-latest.html`. If the latest file exists and the content is identical to the source, warn the user:

> "The source file is identical to the currently published version. There are no changes to publish."

Ask if they want to proceed anyway. If they say no, stop here.

### Step 3: Get Description

If the user provided a description as an argument (e.g., `/publish-brand-tool Added wireframe toggle`), use that. Otherwise, ask:

> "What changed in this version? (Brief description for the changelog)"

Wait for their response before continuing.

### Step 4: Bump Version

Increment the version number by 1. This is the new version number for this publish.

### Step 5: Copy Files

1. Ensure the history folder exists: `Brand/Published Brand Config Tool/history/` (create with `mkdir -p` if needed)
2. Copy `src/Tools/Brand Config Tool/brand-config-tool.html` to `Brand/Published Brand Config Tool/history/brand-config-tool-v{NEW_VERSION}.html`
3. Copy `src/Tools/Brand Config Tool/brand-config-tool.html` to `Brand/Published Brand Config Tool/brand-config-tool-latest.html`

The versioned archive goes in `history/` so Anya only sees `brand-config-tool-latest.html` in the main folder.

### Step 6: Update VERSION File

Write the new version number to `src/Tools/Brand Config Tool/VERSION`.

### Step 7: Update Changelog

Read `Brand/Published Brand Config Tool/CHANGELOG.md` if it exists. Prepend a new entry at the top (after the title heading) so the newest version is always first:

```markdown
## v{NEW_VERSION} -- {YYYY-MM-DD}
{description from Step 3}
```

If the changelog does not exist, create it:

```markdown
# Brand Config Tool -- Updates

## v{NEW_VERSION} -- {YYYY-MM-DD}
{description}
```

### Step 8: Commit

Stage and commit these files with the message:

```
Publish brand-config-tool v{NEW_VERSION}
```

Files to stage:
- `Brand/Published Brand Config Tool/history/brand-config-tool-v{NEW_VERSION}.html`
- `Brand/Published Brand Config Tool/brand-config-tool-latest.html`
- `Brand/Published Brand Config Tool/CHANGELOG.md`
- `src/Tools/Brand Config Tool/VERSION`

Do NOT push. The auto-sync script or Carl will handle that.

### Step 9: Summary

Print a brief summary:

```
Published brand-config-tool v{NEW_VERSION}
  Versioned copy: brand-config-tool-v{NEW_VERSION}.html
  Latest copy:    brand-config-tool-latest.html
  Changelog:      Updated
  Committed:      Yes

Anya will receive this on the next auto-sync.
```

## Important Notes

- Never modify or rename the existing `brand-config-tool v1 - play only.html` -- it is a legacy file
- The stable filename `brand-config-tool-latest.html` is what Anya bookmarks -- always overwrite it
- Keep the changelog in plain language that Anya can understand -- no technical jargon
- Do not push to remote -- let auto-sync or Carl handle that
