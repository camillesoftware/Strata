---
baseline_commit: NO_VCS
---

# Story 1.3 · Distinguish an apparent land bridge from a walking route

Status: review

## Story

As a traveller, I want local evidence before relying on a crossing so that I can explain where a route fails.

## Acceptance Criteria

- **A.** **Given** seed 5062 at longitude −126.75°, **when** I inspect latitudes −7.75° and −8.25° at widths 720 and 1,440, **then** coarse cells 140506 and 141226 read 16 and 52 m while fine columns 212–213 on rows 391–392 read −178/142 and 14/−26 m **and** the atlas and list mark global passage uncertain before commitment.
- **B.** **Given** the 1 km survey centered at −8°, −126.75°, **when** I check all legal walking edges from 29000 to 51000, **then** no local route connects them and cell 32200 is sea at −6 m **and** the separate 11220 → 6474 corridor has 54 legal steps totalling 1,375 minutes.
- **C.** **Given** the same selection, **when** I inspect, zoom twice, reload and explicitly request a new survey at longitude −126.25°, **then** inspection keeps 1/5062/-8/-126.75 and explicit recentering produces 1/5062/-8/-126.25 **and** the original remains loadable and no coarse sample grants travel.
- **D.** **Given** two adjacent survey edges, a pole and a longitude seam, **when** I approach identical coordinates by two zoom paths, **then** measured positions and known cross-edge links agree **and** unknown continuations remain labelled and no artificial outlet or shortcut appears.
- **E.** **Given** a 25 × 20 km Valley inspection window, an island group and irregular playable bounds, **when** I compare extents, **then** the inspector separates playable area, land and water and names incoming drainage **and** a narrow window retains upstream influences.

## Tasks / Subtasks

- [x] A · Read exact planet sample footprints from the active rules and list their positions and heights. Show persistent global uncertainty in visible and assistive views.
- [x] B · Inspect endpoints from the map, keyboard and route list. Use the shared local cost graph, expose the first direct obstruction and verify every step and cost of the legal corridor.
- [x] C · Preserve identity through inspection, zoom and package reload. Scope evidence to its saved survey. Make recentering explicit and keep the source untouched.
- [x] D · Check shared edges, external unknowns, a pole and the date line. Test map navigation along two paths, known legal links, blocked diagonals, position and drainage continuity.
- [x] E · Measure the 25 × 20 km window, irregular boundaries and island groups on an intact parent catchment. List incoming flow sources and split land, water and playable totals.
- [x] Epic evidence · Test the 28,000 and 240,000 km² physical scales, save and reopen the large case. Record performance and unresolved player checks separately.

## Dev Notes

Start from [the existing local comparison](../../crossing.js) and [v1 evidence](1-1-verification.md). The 720 and 1440 views share a geographic footprint. Only a common dry edge is a sample link. The local map uses eight directions and forbids corner cutting. A barrier illustrates the direct line. Only an exhausted search establishes disconnection inside the given survey. Keep the 6021 → 6421 and 14537 → 14538 examples separate from the strait.

### Project Structure Notes

Keep all graph and area queries inside the independent simulation. Reuse Territory.Step, the deterministic flood frontier and the projected cell positions. Compute incoming drainage across a mask in the authoritative parent. Do not invent a link to a different survey or rerun a watershed after zooming. Preserve the fixed v1 identifiers and old package reader. Store different scale identities explicitly. Use the Godot atlas for presentation and retain the JS atlas and saves as controls.

### Project Context Rules

Use the existing .NET 10 SDK and Godot 4.8 .NET editor in headless mode. Apply [1.2 visibility and integrity rules](1-2-verification.md) before exposing evidence. Keep Discovery free of route evidence, including cached controls. Check text, scale, focus and keyboard access. Run JS regression, both original fixture comparisons, native transfer and crossing checks. Performance and first-time player comprehension are separate exit checks. Never infer comprehension from a scripted trace.

### References

- [Epic 1](../planning-artifacts/epics.md#epic-1-generate-and-save-land) · [crossing comparison](../planning-artifacts/implementation-readiness-report-2026-12-15-post-ux.md#reproducible-crossing-for-013) · [GDD](<../planning-artifacts/gdds/gdd-rpg game-2026-12-15/gdd.md>)
- [Handoff](../game-architecture.md#implementation-handoff) · [context](../project-context.md) · [world generation](../planning-artifacts/world-generation.md#earlier-crossing-check)
- [Visual specification](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/DESIGN.md>) · [acceptance journeys](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md#acceptance-and-handoff>)

## Dev Agent Record

### Agent Model Used

Codex

### Debug Log References

See [crossing verification](1-3-verification.md) for acceptance evidence and timing, [the operator guide](../../CROSSINGS.md) for reproduction and [the playtest sheet](crossing-playtest.md) for the open human study.

### Completion Notes List

- Added planet sample evidence, explicit local search using the same eight-neighbour step costs as the simulation, named inlets, playable masks and a map/list inspector. All evidence is conditional on visibility and scoped to the current survey.
- Added two physical v2 sizes in the existing package container. The default survey and existing files retain their v1 bytes. Compared adjacent windows in one authoritative region and labelled continuations beyond known ground.
- Passed A–E in automated checks, including both poles, the date line, explicit recentering and large-world reload. The full native suite, all 98 JS tests and the original fixtures passed. The new shape type was renamed CellWindow to resolve a conflict with Godot.Window.
- Assumptions include four-neighbour island grouping, a 64-rectangle union for user-defined inspection bounds and counting sea and lake cells as water area. These view filters do not change the saved grid. No human comprehension or live rendering result is claimed. Epic 1 remains in progress.

### File List

- `_bmad-output/implementation-artifacts/1-3-distinguish-an-apparent-land-bridge-from-a-walking-route.md`
- `_bmad-output/implementation-artifacts/1-3-verification.md`
- `_bmad-output/implementation-artifacts/crossing-playtest.md`
- `_bmad-output/implementation-artifacts/sprint-status.yaml`
- `_bmad-output/strata-crossing-examples-1.3.zip`
- `CROSSINGS.md`
- `SURVEY-PACKAGES.md`
- `src/Strata.Contracts/Survey.cs`
- `src/Strata.Core/Geography.cs`
- `src/Strata.Diagnostics/WaterBudget.cs`
- `src/Strata.Generator/Program.cs`
- `src/Strata.Generator/PackageCommands.cs`
- `src/Strata.Storage/SurveyPackage.cs`
- `src/Strata.Simulation/Planet/Crossing.cs`
- `src/Strata.Simulation/Planet/Footprint.cs`
- `src/Strata.Simulation/Planet/Watershed.cs`
- `src/Strata.Simulation/Planet/Ecology.cs`
- `src/Strata.Simulation/Planet/Territory.cs`
- `clients/godot/SurveyView.cs`
- `clients/godot/SurveyMap.cs`
- `clients/godot/SurveyTransfers.cs`
- `clients/godot/SurveyAreas.cs`
- `clients/godot/SurveyRoutes.cs`
- `clients/godot/CrossingChecks.cs`
- `tools/check-native.ps1`
- `tools/verify-packages.js`
- `tools/CrossingChecks/.gitignore`
- `tools/CrossingChecks/Program.cs`
- `tools/CrossingChecks/CrossingChecks.csproj`
- `tools/ScaleChecks/.gitignore`
- `tools/ScaleChecks/Program.cs`
- `tools/ScaleChecks/ScaleChecks.csproj`

### Change Log

- 2026-12-15 · Implemented and verified the crossing inspector, area queries, two new scales and sample packages. Prepared for story review.
