---
name: fi:sync-gitsummary-timeline
description: Generate a visual timeline of daily git activity summaries and maintain a functional overview document. Reads git log from last run date to today, writes narrative Summary markdown per day grouped by theme, maintains an index.html vertical timeline viewer, and updates "What FoundIt Can Do.md" when new features land. Use when asked to update the git timeline, sync summaries, or generate git history reports.
---

# Sync Git Summary Timeline

## Output Folder
`Business Documents/Dev GitTimeline Summary/`

```
Business Documents/Dev GitTimeline Summary/
├── index.html                          # Vertical timeline viewer
├── What FoundIt Can Do.md              # Functional overview for Anya (by role)
├── summaries/
│   └── Summary YYYY-MM-DD.md           # One per day with commits
└── .last-run                           # ISO date of last run
```

## Process

### Step 1 — Determine Date Range
1. Read `Business Documents/Dev GitTimeline Summary/.last-run`
2. If the file exists, the start date is the date inside it (exclusive — start from the day after)
3. If the file does not exist, ask the user for a start date, or default to 30 days ago
4. End date is always today (the current date from the system)

### Step 2 — Fetch Git Log
Run:
```bash
git log --format="%H|%ad|%s" --date=short --after="{start-date}T00:00:00" --before="{end-date}T23:59:59" --reverse
```
Group the output by the date column (YYYY-MM-DD). If no commits are found, report "No new commits since {start-date}" and stop.

### Step 3 — Generate Per-Day Summary
For each day that has commits:

1. Read the commit details using `git show --stat {hash}` for each commit to understand what files changed
2. For significant or unclear commits, read the full commit message with `git show --format="%B" -s {hash}`
3. Write `Business Documents/Dev GitTimeline Summary/summaries/Summary YYYY-MM-DD.md`

**Theme categories** (skip any that have no commits for the day):

| Theme | Description |
|-------|-------------|
| Backend & API | Services, controllers, endpoints, entities, data model, migrations |
| UI & UX | Frontend components, Blazor pages, styling, layout, user flows |
| Infrastructure & CI/CD | Docker, deploy pipelines, GitHub Actions, server config |
| Testing | Unit tests, integration tests, test infrastructure |
| Documentation | Docs, specs, strategy docs, design docs |
| Integrations | External APIs, WhatsApp, payment gateways, webhooks |
| Refactoring | Code cleanup, deduplication, deprecation, renames |
| Brand & Design | BMS assets, QR tag design, icons, logos, brand tokens |

**Summary markdown format:**

```markdown
# Summary — YYYY-MM-DD

> {One-sentence overall characterisation of the day's work.}

## {Theme Name}
- {Narrative bullet describing what changed functionally — not just restating
  the commit message. Group related commits into a single bullet.}
- {Another bullet if needed.}

## {Next Theme}
- ...

---

## Commits
| Hash | Message |
|------|---------|
| `abc1234` | The commit message |
```

**Rules for the narrative:**
- Describe **what changed functionally** from a product/engineering perspective
- Group related commits under one bullet (e.g., three tag-related commits become one narrative)
- Use plain language a non-developer stakeholder could follow
- Omit empty theme sections
- The Commits table at the bottom provides the raw reference
- If a commit is a merge commit that duplicates another commit's content, skip it in the narrative (but include it in the Commits table)

### Step 4 — Generate index.html
Regenerate `Business Documents/Dev GitTimeline Summary/index.html` from scratch by reading all `Summary *.md` files in the summaries folder. The index is a self-contained HTML file with no external dependencies except Google Fonts.

**Visual design** — vertical timeline adapted from the PrintFlowNav component:

#### Layout
- Cream background (#f5f0e8) full page
- Vertical timeline line: 2px wide, positioned at `left: 28px`, running the full height
- Each day is an entry: date circle on the timeline, content card to the right
- Most recent day at the top

#### Date Circles (adapted from `.flow-step-num`)
- 28px diameter, `border-radius: 50%`, centered on the timeline line
- **Most recent day (active)**: navy border (#0d1f3c), lime background (#7fff4f), navy text, `box-shadow: 0 0 0 3px rgba(13,31,60,0.15)`, map pin SVG above the circle
- **Past days (completed)**: lime border + lime background, navy checkmark SVG inside
- Font: `ui-monospace, 'Cascadia Code', monospace` for day numbers

#### Connector Lines (adapted from `.flow-connector`)
- 2px wide vertical segments between circles
- Completed segments: lime (#7fff4f)
- Most recent to edge: grey (#d0cdc8)

#### Content Cards
- White background, `border-radius: 12px`, `box-shadow: 0 1px 3px rgba(0,0,0,0.08)`
- **Date heading**: formatted as "Saturday, 12 April 2026" in Fraunces font
- **One-line summary**: the blockquote from the markdown file
- **Theme pills**: small rounded badges for each theme present, lime background (#7fff4f) with navy text (#0d1f3c)
- **Expand/collapse button**: toggles the full rendered summary content inline
- When expanded, render the markdown sections as HTML (headings, bullets, commit table)

#### Fonts
- Headings: `Fraunces` (via Google Fonts)
- Body: `DM Sans` (via Google Fonts)
- Monospace elements: `ui-monospace, 'Cascadia Code', monospace`

#### Responsive
- Already vertical, cards stack naturally
- On screens < 600px, reduce card margins and font sizes slightly

#### JavaScript
- `toggleDetail(dateId)` function to expand/collapse each day's full content
- On page load, auto-expand the most recent day

#### Header
- Title: "FoundIt — Dev Timeline" in Fraunces
- Subtitle: "Daily development summaries" in DM Sans
- Last updated badge showing the most recent summary date

### Step 5 — Update "What FoundIt Can Do"
If any of the new summaries describe **new user-facing features, removed features, or changed workflows**, update `Business Documents/Dev GitTimeline Summary/What FoundIt Can Do.md`.

This document is written for Anya (non-technical co-founder). It describes every feature the system supports today, organised by role:

- **The Parent** — registering items, printing tags, managing family, getting notified
- **The Finder** — scanning a QR tag, reporting a found item (no signup)
- **The Admin** — catalogue management, order fulfilment, pre-print batch distribution

**Rules for this document:**
- Plain language — no code references, no technical jargon
- Describe what each role **can do**, not how it's implemented
- User journeys are told as numbered steps a person would follow
- Keep it succinct — one screen per role section, not exhaustive
- Update the "Last updated" date in the header
- If a feature was removed, delete it. If a feature changed, rewrite the description. Don't leave stale content.
- Only update sections affected by the new commits — don't rewrite the whole document each time

### Step 6 — Update .last-run
Write the current date (YYYY-MM-DD) to `Business Documents/Dev GitTimeline Summary/.last-run`.

### Step 7 — Report
Print:
- Date range processed
- Number of days with commits
- Number of summary files created or updated
- Whether "What FoundIt Can Do" was updated (and what changed)
- Path to `index.html`
- Open the viewer in the system browser: `open "Business Documents/Dev GitTimeline Summary/index.html"`
