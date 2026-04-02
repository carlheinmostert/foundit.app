---
name: fi:review
description: Review an Obsidian spec file and add inline review comments. Use when asked to review, critique, or check a spec for gaps, conflicts, or issues. Accepts a spec name or path as argument.
---

# Review a Spec

## Vault Path
`Technical Design Documentation/Obsidian/FoundIt/`

## Process

### Step 1: Identify the Spec
If the user provides a name (e.g., "Items"), find the matching file in `Specs/Design/`, `Specs/Features/`, or `Specs/Planned/`. If ambiguous, ask which type. If a full path is given, use it directly.

### Step 2: Read the Spec
Read the full spec file.

### Step 3: Cross-Reference
Based on the spec type, cross-reference against:
- **Design specs**: read the actual entity classes in `src/FoundIt.Shared/Models/Entities/`, API controllers, and service classes. Compare fields, endpoints, and relationships.
- **Feature specs**: read the matching Design spec (if it exists) and check for consistency in business rules, inputs/outputs, and edge cases.
- **Planned specs**: check the referenced GitHub issue (if any) and related specs via wikilinks.

Also read any specs referenced via `[[wikilinks]]` to check for cross-spec consistency.

### Step 4: Add Inline Comments
Insert callout blocks directly into the spec file at the relevant location. Use these types:

```markdown
> [!review] Claude: Title describing the issue
> Detailed explanation of the gap, conflict, or suggestion.

> [!question] Claude: Question title
> What needs clarification and why.
```

Place each callout immediately below the section or line it refers to.

### Step 5: Summarise
At the bottom of the spec, add a summary callout:

```markdown
> [!review] Claude: Review Summary — {date}
> - {count} issues found
> - {count} questions raised
> - Key concerns: {brief list}
```

### Step 6: Update Review Dashboard
For every callout added, add a row to `Specs/Review Dashboard.md` linking back to the spec:
- Questions → Questions table: `| [[{spec type}/{Spec Name}]] | {title} | Open |`
- Reviews → Reviews table: `| [[{spec type}/{Spec Name}]] | {title} | Open |`

### Step 7: Report
Print a brief summary to the user listing what was found.

## What to Look For
- Fields in spec that don't match code (renamed, added, removed)
- API endpoints that changed or are missing
- Business rules that contradict other specs
- Missing sections for the spec type (e.g., a Design spec without API Contracts)
- Stale wikilinks to renamed or deleted specs
- Undocumented relationships or dependencies
- Unclear or ambiguous requirements
- Missing or outdated context diagram — if the spec has no `![[Diagrams/...]]` embed, flag it. If the embedded diagram is stale (entities changed since it was drawn), flag it.
