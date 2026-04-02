---
name: fi:sync-specs
description: Compare Obsidian specs against actual code and flag drift. Use when asked to sync, check, or validate specs against the codebase.
---

# Sync Specs with Code

## Vault Path
`Technical Design Documentation/Obsidian/FoundIt/`

## Process

### Step 1: Determine Scope
If the user specifies a feature (e.g., "Items", "Tags"), sync only that spec pair (Design + Feature). Otherwise, sync all specs.

### Step 2: For Each Spec in Scope

#### Read the Spec
Read the spec file from `Specs/Design/` or `Specs/Features/`.

#### Read the Code
For the matching feature area, read:
- Entity classes: `src/FoundIt.Shared/Models/Entities/`
- API controllers: `src/FoundIt.Api/Controllers/` or `src/FoundIt.Api/Endpoints/`
- Services: `src/FoundIt.Api/Services/`
- DB configurations: `src/FoundIt.Api/Data/Configurations/`
- Enums: `src/FoundIt.Shared/Models/Enums/`

#### Compare and Flag Drift

**Data Model drift** (Design specs):
- Fields in code but not in spec
- Fields in spec but not in code (removed or renamed)
- Type mismatches (e.g., spec says `string`, code says `int`)
- Relationship changes (new FKs, removed joins)

**API drift** (Design specs):
- Endpoints in code but not in spec
- Endpoints in spec but not in code
- Changed request/response shapes
- New query parameters or route changes

**Business rule drift** (Feature specs):
- Status enum values changed
- Validation rules changed in code
- New edge cases handled in code but not documented

### Step 3: Add Callouts
For each discrepancy, add an inline `> [!review]` callout at the relevant section:

```markdown
> [!review] Claude: Drift — {description}
> Code has {what code shows}. Spec says {what spec says}.
> File: `{source file path}`
```

### Step 4: Check for Missing Specs
Look for entity classes or controllers that have NO matching spec file. Report these as:

```markdown
> [!todo] Claude: Missing spec for {EntityName}
> Entity exists in code at `{path}` but has no Design or Feature spec.
```

Add these to INDEX.md if appropriate.

### Step 5: Update Review Dashboard
For every callout added (drift reviews, missing spec todos), add rows to `Specs/Review Dashboard.md` linking to the affected spec.

### Step 6: Report
Print a drift summary:
- Total specs checked
- Specs with drift (count and names)
- Missing specs
- Total issues found
