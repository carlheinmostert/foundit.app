---
name: fi:update-spec
description: Update an Obsidian spec file based on current code state, review comments, or specific instructions. Use when asked to update, fix, or refresh a spec.
---

# Update a Spec

## Vault Path
`Technical Design Documentation/Obsidian/FoundIt/`

## Process

### Step 1: Identify the Spec
Find the spec file by name or path. If ambiguous, ask which type (Design, Feature, or Planned).

### Step 2: Read the Spec and Comments
Read the full spec. Note any existing callouts:
- `> [!todo]` — action items to apply
- `> [!review]` — issues to address
- `> [!question]` — questions that may now have answers

### Step 3: Read Current Code
Read the relevant source files to understand the current state:
- Entity classes: `src/FoundIt.Shared/Models/Entities/`
- API controllers and services: `src/FoundIt.Api/`
- DB configurations: `src/FoundIt.Api/Data/Configurations/`

### Step 4: Apply Updates
Update the spec content to match current code and address callouts:
- Update field lists to match entity classes
- Update API contracts to match controllers
- Update relationships to match DB config
- Apply any `> [!todo]` instructions, then remove the callout
- Resolve `> [!review]` issues, then remove the callout
- If a `> [!question]` now has an answer (from code or context), answer it and remove the callout

### Step 5: Preserve Format
Keep the exact section structure for the spec type:
- **Design**: Technical Approach, Data Model, API Contracts, Component Structure, Key Decisions, Known Tech Debt
- **Feature**: What It Does, Who Uses It, Business Rules, Inputs/Outputs, Edge Cases, Dependencies, Gaps
- **Planned**: Metadata, What It's Meant to Do, Acceptance Criteria, Related Features, Open Questions

### Step 6: Update Wikilinks
If entities or features have been renamed, update `[[wikilinks]]` throughout.

### Step 7: New Issues
If new issues are discovered during the update, add `> [!review]` or `> [!question]` callouts rather than guessing.

### Step 8: Update Review Dashboard
- For resolved callouts: mark the corresponding row in `Specs/Review Dashboard.md` as `Resolved` (or remove the row).
- For new callouts added in Step 7: add rows to the dashboard linking to this spec.

### Step 9: Report
Print a summary of what was changed and any new issues found.
