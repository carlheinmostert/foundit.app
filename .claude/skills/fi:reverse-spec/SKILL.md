---
name: fi:reverse-spec
description: Reverse-engineer code into Obsidian spec files. Use when specs are missing or lost and need to be reconstructed from the actual codebase. Accepts a feature area or entity name as argument.
---

# Reverse-Engineer Code into Specs

## Vault Path
`Technical Design Documentation/Obsidian/FoundIt/`

## Process

### Step 1: Identify the Feature Area
From the user's request, determine which feature area to reverse-engineer (e.g., "Items", "Tags", "Authentication", "Print Templates"). This can be an entity name, a controller name, or a feature description.

### Step 2: Read All Relevant Code
Thoroughly read:
- **Entity classes**: `src/FoundIt.Shared/Models/Entities/` — all entities related to the feature
- **Enums**: `src/FoundIt.Shared/Models/Enums/` — status types, flags
- **DTOs/Requests**: `src/FoundIt.Shared/Models/` — request/response models
- **Controllers**: `src/FoundIt.Api/Controllers/` or `src/FoundIt.Api/Endpoints/`
- **Services**: `src/FoundIt.Api/Services/` — business logic, validation, state transitions
- **DB Configurations**: `src/FoundIt.Api/Data/Configurations/` — relationships, constraints, indexes
- **Blazor components**: `src/FoundIt.Web/Components/` — UI pages and shared components
- **Git log**: recent commits touching these files for context on recent changes

### Step 3: Generate Design Spec
Create `Specs/Design/{Feature Name}.md` following the Design format:

- **Technical Approach**: infer the architectural pattern from the code (state machine, CRUD, event-driven, etc.)
- **Data Model**: list all fields from the entity class with types, nullability, defaults, constraints. List relationships from DB config and navigation properties.
- **API Contracts**: extract all endpoints from the controller — HTTP method, path, query params, request body, response codes. Include authorization requirements.
- **Component Structure**: list the controller, service, DTOs, and Blazor components involved.
- **Key Decisions and Reasoning**: infer "why" from code patterns (e.g., cursor pagination implies large datasets, soft delete implies audit trail). Mark inferred decisions with a question callout if uncertain.
- **Known Tech Debt**: look for TODO comments, deprecated attributes, unused fields, inconsistencies.

### Step 4: Generate Feature Spec
Create `Specs/Features/{Feature Name}.md` following the Feature format:

- **What It Does**: describe the feature from the user's perspective, inferred from UI components and API shape.
- **Who Uses It and When**: infer personas from authorization checks and component placement.
- **Business Rules and Logic**: extract from service layer — validation rules, state transitions, constraints.
- **Inputs, Outputs, and Validation**: from request DTOs and validation attributes.
- **Edge Cases and Error States**: from try/catch blocks, guard clauses, error responses.
- **Dependencies**: from entity relationships and service injections.
- **Gaps and Conflicts**: flag anything that looks incomplete, inconsistent, or undocumented.

### Step 5: Flag Uncertainties
For anything that can't be determined from code alone, add:

```markdown
> [!question] Claude: Intent unclear — {what}
> Code does {what code does} but the reason isn't clear from the implementation alone.
> Was this intentional or a side effect of {context}?
```

### Step 6: Add Wikilinks
Link to all related specs using `[[Spec Name|display text]]`.

### Step 7: Generate Diagrams
Following the `fi:domain-diagram` skill conventions:
- Create a **context diagram** SVG showing the entities and relationships discovered for this feature. Save to `Technical Design Documentation/Obsidian/FoundIt/Diagrams/{feature-name}-context.svg`. Embed in the Design spec at the top of the Data Model section.
- If the feature has a status enum with state transitions, create a **state machine diagram**. Save to `Diagrams/{entity-name}-states.svg`. Embed in the relevant section.
- If the feature involves a multi-step process (e.g. order flow, activation), create a **sequence diagram**. Save to `Diagrams/{process-name}-sequence.svg`. Embed in the relevant section.

### Step 8: Update Review Dashboard
For every `> [!question]`, `> [!review]`, and `> [!todo]` callout added to the specs, add a corresponding row to `Specs/Review Dashboard.md`. Each row links back to the source spec:

- **Questions table**: `| [[Design/{Feature Name}]] | {question title} | Open |`
- **Reviews table**: `| [[Design/{Feature Name}]] | {issue title} | Open |`
- **To Do table**: `| [[Design/{Feature Name}]] | {action title} | Open |`

### Step 9: Update INDEX.md
Add both new specs to the feature matrix in `Specs/INDEX.md`.

### Step 9: Report
Print:
- Files created (with paths)
- Entity classes covered
- API endpoints documented
- Count of uncertainty questions raised
- Suggested next step (e.g., "Review the `> [!question]` callouts to fill in business intent")
