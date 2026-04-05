# QR Tag Design — Parameter Reference

Complete parameter inventory for the QR Tag Design tab of the Brand Config Tool.
These parameters control the layout and appearance of physical printed QR tags.

---

## Zone Distribution

Dual-range slider controlling vertical proportions:

| Zone | Range | Default | Notes |
|------|-------|---------|-------|
| Banner height | 5-50% | 15% | Top zone with brand elements |
| QR Code height | auto | 73% | Calculated: 100 - banner - name |
| Name height | 5-50% | 12% | Bottom zone with family member name |

**Constraint:** banner + name ≤ 80%

---

## Banner Zone Parameters

| Parameter | Type | Default | Range | Description |
|-----------|------|---------|-------|-------------|
| `heightPct` | slider | 15 | 5-50 | Banner zone height percentage |
| `colour` | select | lime | navy, lime, cream, white, grey, red, rewardGold | Background colour |
| `logoXPct` | slider | 5 | 0-100 | Logo horizontal position |
| `logoYPct` | slider | 50 | 0-100 | Logo vertical position |

### Logo (within Banner)

| Parameter | Type | Default | Range | Description |
|-----------|------|---------|-------|-------------|
| `sizePct` | slider | 12 | 5-30 | Logo size as percentage of banner |
| `strokeWidth` | slider | 4 | 1-6 (step 0.5) | Checkmark stroke width |
| `colour` | select | auto | auto, named colours | Logo colour (auto = derived from QR bg) |

### Title (within Banner)

| Parameter | Type | Default | Range | Description |
|-----------|------|---------|-------|-------------|
| `text` | text | FoundIt.app | — | Brand name text |
| `font` | select | Fraunces, serif | Fraunces, DM Sans | Title font family |
| `sizePct` | slider | 7 | 2-12 | Font size percentage |
| `letterSpacingPct` | slider | 0.2 | -0.2 to 0.2 | Letter spacing (UI value ÷ 10) |
| `bold` | checkbox | true | — | Bold weight |
| `colour` | select | navy | named colours | Title colour |
| `titleXPct` | slider | 50 | 0-100 | Horizontal position |
| `titleYPct` | slider | 50 | 0-100 | Vertical position |

### Tagline (within Banner)

| Parameter | Type | Default | Range | Description |
|-----------|------|---------|-------|-------------|
| `text` | text | Lost · Found · Returned | — | Tagline text |
| `sizePct` | slider | 3 | 1-6 (step 0.5) | Font size percentage |
| `colour` | select | navy | named colours | Tagline colour |
| `taglineXPct` | slider | 50 | 0-100 | Horizontal position |
| `taglineYPct` | slider | 35 | 0-100 | Vertical position |

---

## QR Code Zone Parameters

| Parameter | Type | Default | Range | Description |
|-----------|------|---------|-------|-------------|
| `backgroundColour` | select | navy | named colours | QR area background |
| `qrSizePct` | slider | 55 | 30-80 | QR code size within zone |
| `showCentreLogo` | checkbox | true | — | Show logo overlay in QR centre |
| `centreLogoSizePct` | slider | 15 | 5-25 | Centre logo size |
| `centreLogoBorderRadiusPct` | slider | 5 | 0-50 | Centre logo corner radius |
| `qrXPct` | slider | 50 | 0-100 | QR horizontal position |
| `qrYPct` | slider | 50 | 0-100 | QR vertical position |
| `aspectRatio` | slider | 1.0 | 0.3-3.0 (step 0.01) | QR area aspect ratio |

### Aspect Ratio Presets

| Preset | Value |
|--------|-------|
| 1:2 | 0.5 |
| 2:3 | 0.67 |
| 3:4 | 0.75 |
| 1:1 | 1.0 |
| 4:3 | 1.33 |
| 3:2 | 1.5 |
| 16:9 | 1.78 |
| 2:1 | 2.0 |

---

## Name Zone Parameters

| Parameter | Type | Default | Range | Description |
|-----------|------|---------|-------|-------------|
| `firstName` | text | Emma | — | First name (preview) |
| `surname` | text | Johnson | — | Surname (preview) |
| `showSurname` | checkbox | true | — | Display surname |
| `surnameBelow` | checkbox | false | — | Stack surname below (vs inline) |
| `font` | select | DM Sans, sans-serif | DM Sans, Fraunces | Name font family |
| `sizePct` | slider | 5 | 3-10 (step 0.5) | Font size percentage |
| `bold` | checkbox | false | — | Bold weight |
| `colour` | select | white | named colours | Name text colour |
| `backgroundColour` | select | navy | named colours | Name zone background |
| `nameXPct` | slider | 50 | 0-100 | Horizontal position |
| `heightPct` | slider | 12 | 5-50 | Name zone height (via dual-range) |

---

## Shape Definitions

8 shapes (4 with name + 4 without name), each can override any global parameter:

| Key | Label | With Name | Default Overrides |
|-----|-------|-----------|-------------------|
| `square` | Square | yes | none |
| `rectangleLandscape` | Landscape | yes | `qrArea.aspectRatio: 1.33`, `name.heightPct: 15` |
| `rectanglePortrait` | Portrait | yes | `qrArea.aspectRatio: 0.75` |
| `circle` | Circle | yes | `name.heightPct: 10` |
| `squareNoName` | Square | no | none |
| `rectangleLandscapeNoName` | Landscape | no | `qrArea.aspectRatio: 1.8` |
| `rectanglePortraitNoName` | Portrait | no | `qrArea.aspectRatio: 0.55` |
| `circleNoName` | Circle | no | none |

### Shape Override System

- **Global editing:** Changes apply to all shapes
- **Shape-specific editing:** Click a shape preview to edit overrides for that shape only
- **Override indicators:** Red dots appear next to overridden parameters; badge shows count
- **Clear overrides:** Button to reset a shape back to global values

---

## Wireframe Mode

Toggle to show zone boundaries and labels instead of rendered content.
Displays dashed borders and zone abbreviations for layout debugging.

---

## Config Structure

The `qrTag` config is stored as part of the Brand Config Tool's overall config:

```json
{
  "qrTag": {
    "banner": { "heightPct": 15, "colour": "lime", ... },
    "logo": { "sizePct": 12, "strokeWidth": 4, ... },
    "title": { "text": "FoundIt.app", "font": "Fraunces, serif", ... },
    "tagline": { "text": "Lost · Found · Returned", ... },
    "qrArea": { "backgroundColour": "navy", "qrSizePct": 55, ... },
    "name": { "font": "DM Sans, sans-serif", "sizePct": 5, ... },
    "shapes": {
      "square": {},
      "rectangleLandscape": { "qrArea": { "aspectRatio": 1.33 } },
      ...
    }
  }
}
```

Config persists via localStorage key `'foundit-brand-config'` and is
exported/published as JSON.
