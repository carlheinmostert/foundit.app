---
name: fi:design-models
description: Create and maintain the unified Design Models viewer — interactive domain models, deployment architecture, CI/CD pipelines, state machines, sequence diagrams, and more. All diagram types live in one HTML viewer with tab-based navigation. Also produces embeddable context SVGs for specs.
---

# Design Models

## Purpose
This skill covers **all design diagrams** for the FoundIt project. The primary artefact is a **unified interactive HTML viewer** that hosts multiple diagram types (domain model, deployment, CI/CD, etc.) switchable via top-level tabs. It also produces small embeddable context SVGs for Obsidian specs.

## Primary Viewer
- **File**: `Technical Design Documentation/DomainModel/design-models.html`
- **Format**: Single self-contained HTML file with embedded CSS, SVG, and JavaScript
- **Access**: Open in any browser — no build step or server needed
- **Tab structure**: Top-level diagram type selector → each tab shows a different canvas

## Diagram Types

### 1. Domain Model (interactive — tab in unified viewer)
Full domain model with all entities, relationships, click-to-focus, tooltips, story walkthroughs.
- **Viewer tab**: "Domain Model"
- **When to use**: Visualising the entire domain, onboarding, design reviews
- **Who maintains it**: Updated whenever entities or relationships change

### 1b. Deployment Architecture (interactive — tab in unified viewer)
Docker Compose topology on Hetzner VPS. Shows containers, external services, clients, and connections with protocols/ports.
- **Viewer tab**: "Deployment"
- **When to use**: Infrastructure discussions, DevOps planning, production readiness reviews

### 1c. CI/CD Pipeline (interactive — tab in unified viewer)
GitHub Actions pipeline stages from push to deploy. Shows build, test, Docker, deploy, and health check stages.
- **Viewer tab**: "CI/CD"
- **When to use**: Automation planning, pipeline design, deployment workflow discussions

### 2. Context (embeddable)
Small, focused diagram showing 2-8 entities and their relationships for a specific feature. Embedded directly in Obsidian spec files.
- **Format**: Static SVG (no JavaScript)
- **Location**: `Technical Design Documentation/Obsidian/FoundIt/Diagrams/{feature-name}-context.svg`
- **Obsidian embed**: `![[Diagrams/{feature-name}-context.svg]]`
- **When to use**: Every Design spec should have one. Shows only the entities relevant to that feature and how they connect.

### 3. State Machine
States as nodes, transitions as labelled arrows. For entities with status enums and defined lifecycle transitions.
- **Format**: Static SVG
- **Location**: `Technical Design Documentation/Obsidian/FoundIt/Diagrams/{entity-name}-states.svg`
- **Obsidian embed**: `![[Diagrams/{entity-name}-states.svg]]`
- **When to use**: Any entity with a status enum (Item, Order, PrintOrder, Tag). Embedded in the Design or Feature spec where the lifecycle is discussed.

### 4. Sequence
Actors/services across the top, time flows down. Shows the message flow for a multi-step process.
- **Format**: Static SVG
- **Location**: `Technical Design Documentation/Obsidian/FoundIt/Diagrams/{process-name}-sequence.svg`
- **Obsidian embed**: `![[Diagrams/{process-name}-sequence.svg]]`
- **When to use**: Multi-step processes involving multiple services or actors (e.g. print order fulfillment, tag activation, payment flow). Embedded in specs or Planned docs.

### 5. Deployment / Infrastructure
Docker containers, databases, APIs, frontends, and how they connect. Shows ports, protocols, and runtime topology.
- **Format**: Static SVG
- **Location**: `Technical Design Documentation/Obsidian/FoundIt/Diagrams/{name}-deployment.svg`
- **Obsidian embed**: `![[Diagrams/{name}-deployment.svg]]`
- **When to use**: Documenting the runtime environment, DevOps, CI/CD pipeline context. E.g. Postgres:5433, API:5100, Web:5022, Finder:5269.

### 6. Component
Internal structure of a service or application. Shows controllers, services, repositories, Blazor components and their dependency relationships.
- **Format**: Static SVG
- **Location**: `Technical Design Documentation/Obsidian/FoundIt/Diagrams/{app-name}-components.svg`
- **Obsidian embed**: `![[Diagrams/{app-name}-components.svg]]`
- **When to use**: Understanding how a specific application is structured internally. E.g. FoundIt.Api layer diagram, FoundIt.Web component tree.

---

## Shared Visual Style

All diagrams use the FoundIt brand palette and typography for consistency.

### Colours
| Token | Hex | Use |
|-------|-----|-----|
| Navy | #0d1f3c | Backgrounds, text, QR zone |
| Lime | #7fff4f | Core zone entities, active states, highlights |
| Cream | #f5f0e8 | Light backgrounds |
| White | #ffffff | Entity card backgrounds |
| Grey | #8a8f9a | Secondary text, labels, inactive states |
| Gold | #FFC700 | Catalogue zone entities, changed badges |
| Red | #ff5555 | Alerts, new badges, error states |
| Teal | #4fc1c1 | Identity zone entities |
| Blue | #7ca3d4 | Commerce zone entities |
| Magenta | #e07bff | Print zone entities |

### Fonts
- **Headings/entity names**: Fraunces, serif (weight 700)
- **Body/fields/labels**: DM Sans, sans-serif (weight 400-600)
- **Font sizes**: Entity name 13px, fields 10px, type annotations 9px, relationship labels 9px, multiplicity 11px bold

### Entity Card Style (all diagram types)
```
┌─────────────────────────┐  ← 3px top border in zone colour
│ 🏷 EntityName    NEW    │  ← header with icon, name, optional badge
├─────────────────────────┤  ← 1px #eee divider
│ PK Id                   │  ← fields with PK/FK markers
│ FK ParentId             │
│ Name  string            │  ← field name + type in grey
│ Status  enum values     │
└─────────────────────────┘  ← white background, 12px border-radius, drop shadow
```

### Zone Colours for Entity Borders
Same as the interactive model — Identity (teal), Core (lime), Catalogue (gold), Commerce (blue), Print (magenta).

### Connector Style
- Solid lines, stroke #3a5070, width 1.5px
- Orthogonal paths only (horizontal + vertical, no diagonals)
- **Line crossings must have jump arcs** — semicircular arc (`A 6 6 0 0 1 x y`) at each crossing point
- Self-references use dashed lines (`stroke-dasharray: 4 3`)
- Multiplicity labels: 11px bold white
- Role labels: 9px grey italic

### Channel Routing (mandatory for all diagram types)
When multiple orthogonal connections share the same routing corridor (vertical or horizontal segment), they MUST be spread into individual channels to prevent overlapping:

- **Channel spacing**: 14px between parallel channels
- **Algorithm**: Group connections by corridor (identified by rounding the midpoint x or y to nearest 100px). Within each group, spread channel positions symmetrically around the corridor midpoint.
- **Implementation**: The `buildOrthogonalPath(p1, p2, fromSide, toSide, channelPos)` function accepts an optional 5th parameter `channelPos` that overrides the default midpoint for the shared segment.
- Both `drawRelationships` (domain model) and `drawDeployConnections` (deployment) implement this pre-computation.

### Obstacle Avoidance
- Connectors must NEVER route through or under a node/entity block
- Maintain minimum 190px horizontal gap between node columns to allow clean routing channels
- When a connection must cross multiple columns, use waypoints to route around intermediate nodes (see `buildDeployWaypointPath` for deployment, `getWaypointPath` for domain model)
- Canvas and node spacing must be wide enough that the midpoint between columns falls in clear space, not inside any node

### SVG Coordinate System (deployment diagram)
- The deployment SVG must NOT use a `viewBox` attribute — this causes coordinate mismatch with CSS-positioned nodes
- SVG is `position: absolute; width: 100%; height: 100%` of the canvas, so SVG pixel coordinates match CSS pixel coordinates 1:1
- The domain model SVG DOES use a viewBox because its entities are also SVG elements (not CSS-positioned divs)

### Connection Drawing Timing
- Connections for hidden tabs must NOT be drawn on page load (offsetHeight returns 0 for display:none elements)
- Draw connections only when the tab becomes visible, with a 50ms setTimeout to allow browser layout
- The `window.addEventListener('load')` handler only draws domain model relationships (the default visible tab)

### Connection Points (mandatory)
Connections MUST NOT terminate at the same pixel as another connection. To enforce this:

- Define **at least 10 evenly-spaced connection points** on each side (top, right, bottom, left) of every entity
- Each connection endpoint uses a **unique** connection point — no two connections may share a termination point
- In JavaScript, use a `getConnectionPoint(entityId, side, pointIndex)` function that computes pixel coordinates from the entity's position, width, height, and the point index (0–9)
- Point spacing = `entityDimension / (numPoints + 1)`, offset from the entity edge
- Track used points per entity-side to prevent collisions
- When adding a new relationship, pick the next available point on the relevant side

```javascript
// Example: 10 points on the right side of an entity at (left, top) with width w, height h
function getConnectionPoint(entityId, side, index, totalPoints = 10) {
    const el = document.getElementById(entityId);
    const x = parseInt(el.style.left);
    const y = parseInt(el.style.top);
    const w = el.offsetWidth;
    const h = el.offsetHeight;
    const spacing = (side === 'top' || side === 'bottom') ? w / (totalPoints + 1) : h / (totalPoints + 1);
    const offset = spacing * (index + 1);
    switch (side) {
        case 'top':    return { x: x + offset, y: y };
        case 'bottom': return { x: x + offset, y: y + h };
        case 'left':   return { x: x, y: y + offset };
        case 'right':  return { x: x + w, y: y + offset };
    }
}
```

### State Machine Style
- States as rounded rectangles: fill navy, text white, 8px border-radius
- Transitions as arrows with labels
- Start state: small filled circle (lime)
- Terminal state: double circle (grey)

### Sequence Diagram Style
- Actors/services as entity cards (reuse card style)
- Lifelines as dashed vertical lines (#3a5070)
- Messages as horizontal arrows with labels
- Activation bars as thin navy rectangles on lifelines
- Return messages as dashed arrows

---

## Interactive Domain Model — Specific Conventions

### Canvas
- Size: 2100 x 1600
- SVG viewBox: `viewBox="0 0 2100 1600"`
- Minimum 30% spacing between entities

### Entity HTML Structure
```html
<div class="entity {zone}" id="{entityId}" style="left:{x}px; top:{y}px; width:{w}px;" onclick="focusEntity(this.id)">
    <div class="tooltip">
        <strong>EntityName</strong> — Short description.
    </div>
    <div class="entity-header">
        <div class="entity-icon">{emoji}</div>
        <div class="entity-name">EntityName <span class="new-badge">NEW</span></div>
    </div>
    <div class="entity-body">
        <div class="entity-field"><span class="field-key">PK</span> Id</div>
        <div class="entity-field"><span class="field-fk">FK</span> ForeignKeyId</div>
        <div class="entity-field">FieldName <span class="type">type</span></div>
    </div>
</div>
```

### Badges
- `<span class="new-badge">NEW</span>` — red, for new entities
- `<span class="changed-badge">CHG</span>` — gold, for modified entities
- `<span class="planned-badge">PLANNED</span>` — grey dashed, for entities in spec but not yet implemented

### Methods Section
Below entity attributes, a methods section shows UML-style operations mapped from API controllers to the entity they act on. Each method has a `title` attribute with a short spec description shown as a tooltip on hover.

```html
<div class="entity-methods">
    <div class="entity-method" title="Short spec of what this operation does">MethodName()</div>
</div>
```

CSS:
```css
.entity-methods {
    border-top: 1px dashed #ddd;
    padding: 4px 14px 8px;
    margin-top: 0;
}
.entity-method {
    font-size: 9px;
    color: #7ca3d4;
    padding: 1px 0;
    cursor: help;
}
.entity-method:hover {
    color: var(--lime3);
}
```

Guidelines:
- Methods come from API controllers/endpoints — map each endpoint to the entity it primarily operates on
- Method names use PascalCase with parentheses: `MarkAsLost()`, `Upload()`, `List()`
- Tooltip text is a one-line spec: what the operation does, key business rules, constraints
- Not every entity needs methods (e.g. planned/unimplemented entities have none)

### SVG Relationship Structure
```html
<g class="rel" data-from="{entityId}" data-to="{entityId}" onclick="focusRel(this)">
    <path d="M x1 y1 L x2 y2 L x3 y3"/>
    <text x="" y="" class="role">label</text>
    <text x="" y="" class="mult">1</text>
    <text x="" y="" class="mult">*</text>
</g>
```

### JavaScript Requirements
- Every entity ID in `allEntityIds` array
- Story tabs: `<button>` in `storySelector` div
- Story data in `stories` object with chevrons and steps
- Steps list entity IDs — only those entities and their mutual relationships are shown

### Interaction Behaviours (do not break)
- Hover entity → tooltip
- Click entity → highlight connections, dim rest
- Click relationship → highlight connected entities
- Click canvas → reset
- Story tab → step-by-step mode
- Click same element again → toggle off

---

## Context Diagram — SVG Structure

Context diagrams are standalone SVGs that can be embedded in Obsidian. They reuse the entity card style but are simpler (no JavaScript, no interaction).

```svg
<svg xmlns="http://www.w3.org/2000/svg" width="{w}" height="{h}" viewBox="0 0 {w} {h}">
    <style>
        .entity-card { fill: white; stroke: #e0e0e0; stroke-width: 1; rx: 12; }
        .entity-border-core { stroke: #7fff4f; stroke-width: 3; }
        .entity-border-catalogue { stroke: #FFC700; stroke-width: 3; }
        .entity-border-print { stroke: #e07bff; stroke-width: 3; }
        .entity-border-commerce { stroke: #7ca3d4; stroke-width: 3; }
        .entity-border-identity { stroke: #4fc1c1; stroke-width: 3; }
        .entity-name { font-family: 'Fraunces', serif; font-size: 13px; font-weight: 700; fill: #0d1f3c; }
        .entity-field { font-family: 'DM Sans', sans-serif; font-size: 10px; fill: #555; }
        .field-type { font-size: 9px; fill: #8a8f9a; }
        .rel-line { stroke: #3a5070; stroke-width: 1.5; fill: none; }
        .rel-label { font-family: 'DM Sans', sans-serif; font-size: 9px; fill: #8a8f9a; font-style: italic; }
        .mult-label { font-family: 'DM Sans', sans-serif; font-size: 11px; font-weight: 700; fill: #0d1f3c; }
    </style>

    <!-- Entity cards as groups of rect + text -->
    <!-- Relationship lines as paths -->
    <!-- Multiplicity and role labels as text -->
</svg>
```

### Sizing Context Diagrams
- 2-3 entities: ~600 x 300
- 4-5 entities: ~800 x 400
- 6-8 entities: ~1000 x 500
- Maintain 40px minimum gap between entity cards

---

## Checklist When Creating/Updating Any Diagram

1. Use the correct diagram type for the purpose
2. Follow the shared visual style (colours, fonts, card style)
3. Save to the correct location
4. For context diagrams: embed in the relevant spec with `![[Diagrams/filename.svg]]`
5. For interactive diagrams: update `allEntityIds` and stories
6. Orthogonal paths only, jump arcs at crossings
7. No entities overlapping — minimum 30% spacing
8. Verify all entity IDs match between HTML/SVG elements
9. Test interactions (interactive diagrams only)
10. Verify no connector overlaps — channel algorithm assigns unique positions
11. Verify no connector routes through a node — check column spacing
12. Verify jump arcs at all line crossings

## Where Business Logic Lives
- **Entity definitions**: `src/FoundIt.Shared/Models/Entities/`
- **Database config**: `src/FoundIt.Api/Data/Configurations/`
- **DbContext**: `src/FoundIt.Api/Data/AppDbContext.cs`
- **Enums**: `src/FoundIt.Shared/Models/Enums/`
- **Design docs**: `Technical Design Documentation/DESIGN.md`, `REQUIREMENTS.md`
- **Obsidian specs**: `Technical Design Documentation/Obsidian/FoundIt/Specs/`
