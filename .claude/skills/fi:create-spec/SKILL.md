---
name: fi:create-spec
description: Create a new Obsidian spec file (Design, Feature, or Planned). Use when asked to create, write, or generate a new spec. Accepts topic name and spec type as arguments.
---

# Create a Spec

## Vault Path
`Technical Design Documentation/Obsidian/FoundIt/`

## Process

### Step 1: Determine Parameters
From the user's request or arguments, determine:
- **Topic name** (e.g., "Tag Variants", "Brand Config")
- **Spec type**: Design, Feature, or Planned
- **GitHub issue number** (optional, mainly for Planned specs)

If not provided, ask the user.

### Step 2: Research
Read relevant source material:
- Entity classes, API controllers, services for the topic
- Related existing specs (via topic keywords)
- GitHub issue if referenced

### Step 3: Generate the Spec

**Design spec** — save to `Specs/Design/{Topic Name}.md`:
```markdown
# {Topic Name} — Design

## Technical Approach
{Architecture pattern, key decisions}

## Data Model
- **EntityName**: field list with types, constraints, nullability
- **Relationships**: wikilinks to related specs

## API Contracts
- **METHOD /v1/path** — description. Returns {status code}.

## Component Structure
- **Controller**: endpoints and authorization
- **Service**: business logic
- **DTOs**: data transfer objects
- **Blazor components**: UI components

## Key Decisions and Reasoning
1. Decision and why

## Known Tech Debt
1. What's incomplete or needs revisiting
```

**Feature spec** — save to `Specs/Features/{Topic Name}.md`:
```markdown
# {Topic Name}

## What It Does
{Plain-language description}

## Who Uses It and When
- **Persona** does what and when

## Business Rules and Logic
- Rule with context

## Inputs, Outputs, and Validation
- **Action**: inputs, constraints, outputs

## Edge Cases and Error States
- Edge case and handling

## Dependencies
- [[Related Feature]] — why

## Gaps and Conflicts
- ⚠️ **Issue title** — description with references
```

**Planned spec** — save to `Specs/Planned/{Topic Name}.md`:
```markdown
# {Topic Name}

**GitHub Issue**: #{number} — {title}
**Phase**: {N} — {phase name}
**Status**: Planned

## What It's Meant to Do
{Short description}

## Acceptance Criteria (from issue)
- Criterion

## How It Relates to Existing Features
- [[Related Feature]] — context

## Open Questions
- Question
```

### Step 4: Add Wikilinks
Link to all related specs using `[[Spec Name|display text]]` format.

### Step 5: Update INDEX.md
Add the new spec to the appropriate table in `Specs/INDEX.md` with status and links.

### Step 6: Flag Unknowns
For anything unclear from the code or context, add:
```markdown
> [!question] Claude: {What's unclear}
> {Why it matters and what's needed to resolve}
```

### Step 7: Generate Context Diagram
Create a context diagram SVG showing the key entities and relationships for this feature. Follow the `fi:domain-diagram` skill conventions:
- Save to `Technical Design Documentation/Obsidian/FoundIt/Diagrams/{topic-name}-context.svg`
- Include only the 2-8 most relevant entities
- Embed in the Design spec with `![[Diagrams/{topic-name}-context.svg]]` at the top of the Data Model section
- If the feature has a state machine (status enum with transitions), also generate a state diagram

### Step 8: Update Review Dashboard
For every `> [!question]` or `> [!review]` callout added, add a row to `Specs/Review Dashboard.md` linking to the new spec.

### Step 9: Report
Print the file path and a summary of what was generated.
