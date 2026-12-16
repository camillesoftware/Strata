---
name: Strata
status: final
updated: 2026-12-15
sources:
  - '../../briefs/brief-rpg game-2026-12-15/brief.md'
  - '../../briefs/brief-rpg game-2026-12-15/addendum.md'
  - '../../gdds/gdd-rpg game-2026-12-15/gdd.md'
  - '../../gdds/gdd-rpg game-2026-12-15/epics.md'
  - '../../../game-architecture.md'
  - '../../../project-context.md'
  - '../../implementation-readiness-report-2026-12-15.md'
  - '../../world-generation.md'
  - '../../../../docs/strata.md'
  - '../../../../README.md'
  - '../../../../index.html'
  - '../../../../style.css'
  - '../../../../atlas.js'
  - '../../../../markets.html'
  - '../../../../markets.css'
  - '../../../../markets.js'
  - '../../../../generations.html'
  - '../../../../generations.css'
  - '../../../../register.js'
description: A dark survey atlas for tracing places, people and alternate histories across a living world.
colors:
  base: '#0C131B'
  panel: '#131E28'
  control: '#1A2733'
  hover: '#273A47'
  selected: '#28413F'
  divider: '#283744'
  edge: '#8199A8'
  ink: '#ECF2F5'
  muted: '#AFC2CE'
  accent: '#7EE3C7'
  focus: '#FFFFFF'
  pin: '#FFD072'
  water: '#86CEFF'
  branch: '#D9BEFF'
  danger: '#FFAA96'
  rift-low: '#586747'
  rift-high: '#A79582'
  basin-low: '#7D704D'
  basin-high: '#C2AE81'
typography:
  place: { fontFamily: 'Georgia, serif', fontSize: 32px, fontWeight: '400', lineHeight: '1.2' }
  heading: { fontFamily: 'Segoe UI, Arial, sans-serif', fontSize: 20px, fontWeight: '600', lineHeight: '1.3' }
  body: { fontFamily: 'Segoe UI, Arial, sans-serif', fontSize: 16px, fontWeight: '400', lineHeight: '1.5' }
  label: { fontFamily: 'Segoe UI, Arial, sans-serif', fontSize: 14px, fontWeight: '600', lineHeight: '1.4' }
  numeric: { fontFamily: 'Consolas, monospace', fontSize: 16px, fontWeight: '400', lineHeight: '1.4' }
rounded:
  sm: 4px
  md: 8px
  lg: 14px
spacing:
  unit: 4px
  gap: 8px
  inset: 12px
  gutter: 16px
  margin: 24px
  compact: 32px
  target: 40px
  generous: 48px
components:
  shell: { background: '{colors.base}', foreground: '{colors.ink}', gap: '{spacing.gutter}' }
  action: { background: '{colors.accent}', foreground: '{colors.base}', radius: '{rounded.md}', minHeight: '{spacing.target}' }
  map: { casing: '{colors.base}', selection: '{colors.pin}', hydrography: '{colors.water}' }
  legend: { background: '{colors.panel}', gap: '{spacing.gap}', fontSize: '{typography.label.fontSize}' }
  inspector: { background: '{colors.panel}', radius: '{rounded.lg}', padding: '{spacing.gutter}' }
  ledger: { rowHeightMin: '{spacing.target}', divider: '{colors.divider}', fontFamily: '{typography.numeric.fontFamily}' }
  trend: { baseline: '{colors.accent}', comparison: '{colors.branch}', axis: '{colors.edge}' }
  field: { background: '{colors.control}', edge: '{colors.edge}', radius: '{rounded.md}' }
  mode: { background: '{colors.selected}', foreground: '{colors.accent}', focus: '{colors.focus}' }
  review: { previous: '{colors.muted}', proposed: '{colors.ink}', pending: '{colors.pin}' }
  clock: { background: '{colors.panel}', fontFamily: '{typography.numeric.fontFamily}', paused: '{colors.pin}' }
  timeline: { current: '{colors.accent}', inspected: '{colors.pin}', fork: '{colors.branch}' }
  comparison: { first: '{colors.accent}', second: '{colors.branch}', gap: '{spacing.gutter}' }
  journal: { heading: '{colors.ink}', attribution: '{colors.muted}', date: '{colors.pin}' }
  prompt: { background: '{colors.base}', foreground: '{colors.ink}', keyRadius: '{rounded.sm}' }
  notice: { background: '{colors.panel}', caution: '{colors.pin}', blocked: '{colors.danger}' }
  dialog: { background: '{colors.panel}', edge: '{colors.edge}', radius: '{rounded.lg}', padding: '{spacing.margin}' }
---

# Strata · Visual specification

## Brand & Style

**A place comes first.** Give a river room to run across the map. Let the eye follow it from a bend to a landing, then to a dated account of the last boat. Repeat the name, identifying mark and date in the map label, inspector and ledger so the connection survives a change of scale. The atlas speaks with a surveyor’s precision. Leave gaps in the record visible.

Keep the angular mint mountain mark, dark plotting surface, line icons and serif place names of the [prototype atlas](../../../../index.html). The [economy ledger](../../../../markets.html) and [Generations](../../../../generations.html) supply the vocabulary for linked records. Each view should have one clear title, a subject and a way to read the evidence.

Use one shared Godot 4.8 .NET `Theme` for the persistent `Control` shell on Windows. Apply these roles to inherited fonts, style boxes, separation and focus styles. Pass the same swatches and stroke conventions to drawn maps and charts. Treat px as logical units at 100%. This is a target for the client. [ASSUMPTION] The added semantic colors, terrain ramps, type sizes and responsive geometry extend [the existing CSS](../../../../style.css). Behavior belongs to [EXPERIENCE.md](EXPERIENCE.md). These two specifications take precedence over illustrative material.

## Colors

| Tokens | Meaning and pairing |
| --- | --- |
| `base`, `panel`, `control` | Page and map-label backing, reading surface and inset control. Use `ink` for facts and `muted` for context, units and provenance. |
| `divider`, `edge` | Reserve the faint divider for decoration between already aligned rows. Use the stronger edge on inputs, actionable outlines and chart axes. |
| `hover`, `selected`, `accent` | Hover lifts the fill. Selection adds a mint bar and check on deep green. Mint also marks links and the primary action. Underline inline links. |
| `focus`, `base` | A 2 px white ring separated from the target by a 2 px dark band. Include a dark outer keyline over scenery. Keep all three visible inside clips. |
| `pin`, `danger` | Gold locates a pin, date or decision needing attention. Add a named symbol in each context. Coral plus a barred mark identifies a block or loss. |
| `water`, `branch` | Blue river lines with direction marks. Lilac fork marks and comparison series with a letter and distinct geometry. |
| `rift-low` → `rift-high`, `basin-low` → `basin-high` | Moss to exposed rock and ochre to pale sediment. Reserve these two ramps for shaded terrain. Label elevations and contour intervals in metres. |

**Contrast budget.** Require at least 4.5∶1 for reading and 3∶1 for essential boundaries, symbols and focus against adjacent colors. Relative luminance ratios from the opaque tokens, rounded down to one decimal, give 14.9∶1 for ink on panel, 12.1∶1 for base on accent and 18.6∶1 for focus on its dark band. Across base, panel, control, hover and selected, the minima are 5.9∶1 for muted text and 3.6∶1 for edge. Use dark text on mint. Never fade a disabled label or lay text directly on terrain.

For increased contrast, substitute base for dark fills and ink for muted and edge. Keep checks, shapes, underlines and the two-tone focus ring. Inspect the rendered result with textures and all seasonal variants in greyscale.

## Typography

Use `{typography.place}` once for a world, town or named location. Set the wordmark and section titles in `{typography.heading}`. Use sentence case and `{typography.body}` for dialogue, captions, warnings and descriptions. Reserve `{typography.label}` for short controls and metadata. `{typography.numeric}` keeps time, signed changes, quantities and seeds steady. Align numbers at the decimal separator, keep units beside values or in persistent column headings, and keep identifiers ungrouped.

Resolve local fonts offline with a script-appropriate system fallback. Retain the full glyph height including combining marks. At 100–200% text size, wrap labels and expand rows before sacrificing content. Use tabular figures or aligned digit columns when the fallback has proportional numerals. Allow long names to occupy multiple lines. Keep signs and uncertainty indicators with their values.

## Layout & Spacing

Use multiples of `{spacing.unit}`. Separate related controls by `{spacing.gap}`, inset groups by `{spacing.inset}` and divide panes by `{spacing.gutter}`. Full layouts have an outer `{spacing.margin}`. Measure effective width after scaling. Minimum target dimensions are `{spacing.target}` square, `{spacing.compact}` in compact density or `{spacing.generous}` in generous density. Expand to fit both content and focus clearance.

| Effective width | Composition |
| --- | --- |
| ≥1280 px | Shared header, context strip, then flexible map and 320–400 px inspector. Keep the legend beneath the plot and align evidence rows below both columns. Give paired plots equal width and scale. |
| 940–1279 px | Map and 288 px inspector, wrapping controls. Move the ledger below. Stack paired plots at equal width. |
| <940 px | One column with inset outer margins. Order context, active subject, evidence and actions. Keep branch, inspected date and live clock distinguishable on separate lines. Reformat wide rows as labeled groups. |

**Composition by activity.** At launch, place the wordmark above the world list with the selected world’s extent and date alongside. During creation, keep the preview beside the active group of settings. Give Summary one value per row, Tune room for units and ranges, and Rules an aligned column for source and scope. Pause and options keep the same identity strip. During resident play, reserve the center for the top-down scene, a narrow upper strip for place and time, and separate lower rows for captions and prompts. In inventory, pair carried amounts and capacity with the selected item’s owner, condition and origin.

## Elevation & Depth

Terrain, roofs, tracks and surviving foundations belong to the scene. Render survey marks on a separate annotation layer. Place the shell, inspector and resident HUD on opaque reading surfaces above it. Anchor prompts beside their subject with a short leader when space permits. Keep captions clear of decisions and doorways. A single review dialog occupies the front plane with a continuous edge and dark surrounding field. Keep its world and date inside the frame. Use tonal steps and borders throughout, with no blur behind text.

## Shapes

Use `{rounded.lg}` on pane silhouettes, `{rounded.md}` on controls and `{rounded.sm}` on keycaps. Keep ledger cells and map extents square. Draw simple 2 px strokes on a 20 px icon grid. Use a circle for a site, a square for a built place, an open diamond for a candidate and a crossbar at a verified obstruction. Draw the selected point with a gold outer reticle so its underlying shape survives. Reserve the white ring for keyboard focus.

## Components

The first column matches the behavior table in [EXPERIENCE.md](EXPERIENCE.md). Each lowercase name resolves under `components` above.

| Component | Anatomy and visible states |
| --- | --- |
| Shell | Mountain mark and title at the leading edge. Group role, world, branch and time in reading order. Label the active section with a rule beneath the text. Keep pending counts beside their scope. |
| Action | One filled primary verb per decision group. Secondary verbs have a control fill and edge. Hover lifts secondary fills and underlines primary text. Press adds an inset dark line. Unavailable actions keep a readable label, lock and reason. |
| Map | Frame the saved extent with a double rule. Label scale, orientation, date, season, survey and layer. Put opaque backing under names and use dark casings around light paths. Keep proposed extents hatched and labeled. |
| Legend | Pair each actual line, texture or symbol with its meaning and unit. Include the range and sample resolution. Place the same symbols beside equivalent list entries. |
| Inspector | Subject name and dated location lead. Follow with key measures, evidence and origin. Indent each causal link once, then use a vertical rule for longer chains. Mark missing records in words. |
| Ledger | Fixed header and identity column, right-aligned measures and a sort arrow with direction label. A leading check and mint rule mark selection. Distinguish zero, unknown and unavailable in text. |
| Trend | Label axes and endpoints with dates and units. Use a continuous line with circles for A and a dashed line with squares for B. Break lines across missing intervals. Show the inspected sample and value in a labeled marker. |
| Field | Label above value, unit beside it, bounds and effective source below. Pair ranges with exact numeric boxes. Show a lock for inherited restrictions, a gold pencil for edits and a barred mark plus message for errors. |
| Mode | Show the current mode in full beside actor and task. Use four equal-weight choices with a check on the active one. Outline the requested mode separately with a clock and pending date. Use a split mark and counts for mixed scopes. |
| Review | Align scope, previous value, proposed value and first affected date. Prefix changes with explicit verbs or signed amounts. Separate commitments retained, costs and conflicts into labeled rows. |
| Clock | Keep live date, run state and speed adjacent. Use paired bars and “Paused” or a triangle and “Running”. A stop condition has a flag and text. Give the simulation date stable digit widths. |
| Timeline | Use a solid vertical cursor for the present, hollow diamond for the inspected date, labeled squares for checkpoints and a Y junction for a fork. Offset coincident labels into separate rows. Hatch unavailable intervals. |
| Comparison | Repeat A and B, branch names, dates and scale above each side. Align corresponding measures and show a signed B − A column where comparable. Label differences in basis alongside the affected rows. |
| Journal | Lead with claim and status. Place source, date learned and observation date beneath. Group copies under a shared source marker. Place contradictory accounts on separate lines with equal weight. |
| Prompt | Match an outlined target in the scene to a keycap, verb and subject on a dark strip. Give time, burden and known risk their own line. Keep the current binding legible when labels wrap. |
| Notice | Pair a short heading with subject, consequence and next step. Use a triangle for caution and a barred mark for failure. Show progress as a named stage with counts when known. Give sound captions a source and direction where known. |
| Dialog | Repeat context above the question. Place consequences and dates before the action row. Separate cancel and commit with a gutter. Show the initial focus ring independently of primary fill. |

### Cartographic evidence

Use a solid stroke for an observed road, broken strokes with an uncertainty label for an unverified connection, and a dated thin double trace for a former channel. Distinguish proposed paths with hollow waypoints. Label upstream arrows explicitly. Pair a confirmed crossing with a span symbol, a blocked one with a transverse bar and an unverified one with a question mark. A broad coastline alone supports only the unverified symbol. Keep the key and the corresponding list legible with all hue removed.

Draw four seasonal states through canopy, field texture and water edges, retaining the same survey key. Only depict changes supported by the visible state. Across the three initial settlement layouts, keep street edges, entrances and plot boundaries recognizable. In the shop and both historical states of the sanctuary, give the traceable item a consistent silhouette and distinguish remaining foundations from standing walls with cut stone hatching. Keep the same silhouette in the inventory record. Restrict labels and symbols to the current role’s evidence.

## Do's and Don'ts

- Do keep the same unit, date and symbol beside a fact wherever it appears.
- Do distinguish a selected point, keyboard focus and a pending change when all three coincide.
- Do keep dense views readable by aligning repeated values and moving secondary material below.
- Don’t use a glow, animation, hue or ambient sound as the only clue.
- Don’t mark undiscovered deposits, future outcomes or hidden scores in resident views, even as faint placeholders.
- Don’t collapse the present, inspected date and proposed branch into one unlabeled cursor.
