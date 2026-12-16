---
baseline_commit: NO_VCS
---

# Story 1.1 · Inspect a reproducible planet

Status: in-progress

## Story

As a world builder, I want a one-action physical survey with optional edits so I can inspect a disputed crossing, verify the local evidence and keep a reproducible starting point.

## Acceptance Criteria

- **A.** **Given** the current prototype, **when** I inspect the contested location at −8°, −126.75° using the post-UX assessment before migration, **then** the record distinguishes global samples from local walking costs **and** any missing uncertainty cue is recorded and corrected before starting the port.
- **B.** **Given** that comparison passes, **when** I run a clean offline build of the independent generator and open its result in the blank-project client, **then** the two hosts read the same world identity without a scene dependency in generation **and** the original JavaScript baseline remains runnable.
- **C.** **Given** seed 5062, **when** I open rift and basin at equal scale, **then** the former shows cell 35790 with 28 sites and 52 corridors and the latter 43055 with 28 and 57 **and** runoff plus inflow matches 10,425,971 and 1,481,810 thousand m³/year respectively, with zero residents and constructed roads.
- **D.** **Given** an untouched default run, **when** I generate, pin one regional setting, change its parent and reset the pin, **then** the inspector shows unit, bounds, effective value and source on each change **and** undo restores the pending pin and a stale response cannot replace the current preview.
- **E.** **Given** a terrain preset, **when** I vary seed including zero, continent separation, latitude, sea level, relief, faults, rock, soil, ore grade and amount independently, **then** each change exposes its impact or a reason for no change **and** the map retains scale, uncertainty and unchanged locks across zoom paths.
- **F.** **Given** first launch, **when** I remap an action and use arrows, Enter, Escape, coordinate entry and the feature list at 200% type, **then** I can reproduce the same pin and comparison as click and Shift-click **and** focus, texture, legend and disabled reasons remain legible at both reflow boundaries without sound or colour.
- **G.** **Given** five cold Valley surveys and 100 post-load selections, **when** I record timings on documented hardware, **then** median and p95 meet NFR7 or the exit stays open **and** the report separates generation from rendering and disk access.
- **H.** **Given** widths of 939, 940, 1279 and 1280 effective px, **when** I traverse Options, map and inspector with keyboard and assistive output, **then** names, values, actions and reading order survive changes in density, scale and language **and** contrast, focus, remap conflicts, reduced motion and dialog exits satisfy UX-DR1, UX-DR10, UX-DR11 and UX-DR12.

## Tasks / Subtasks

- [x] A · Compare the disputed crossing before migration. Add deterministic tests for local reachability, one legal corridor, raw planetary samples, identity and recentering. Use the existing data modules. Provide a keyboard and pointer inspection surface, including explicit uncertainty before a local check.
- [x] A/C · Test a complete offline round trip including empty land and the archived pair. Add a compatible no-overwrite physical save path for the comparison. Preserve the original settlement-only preparation workflow.
- [x] F/H · Check visible layout, focus, map/list parity, labels, keyboard controls, scale changes, error recovery and text reflow in the prototype.
- [x] B/C · Once the comparison passes, initialize the independent .NET solution and blank client. Build offline and compare the same physical worlds in both hosts.
- [x] D/E · Implement scoped settings and terrain controls with source, preview, validation, lock, reset and undo. Test seed zero and unrelated defaults.
- [x] G · Record cold timings and 100 loaded previews to the rendered frame. See [measurements](1-1-verification.md).
- [ ] H · Complete live assistive output, focus, contrast and language checks on the target client.

## Dev Notes

Use the seed 5062 comparison in the readiness report. At −8°, −126.75° inspect 29000 → 51000 and 11220 → 6474. Keep four-neighbour planet sampling distinct from the eight-neighbour local walking graph. Compare 720 and 1440 samples and report lack of local evidence before checking. Never infer global reachability from one blocked edge. Test 54 legal steps totalling 1,375 minutes and one blocked local route. Survey IDs use the rounded geographic centre. Check that inspection preserves bytes.

### Project Structure Notes

Add a companion entry point beside the original atlas, sharing Planet, Watershed, Ecology and Territory in browser order and CommonJS. Keep index.html, prepare.js, v1 files and tests unchanged. The existing CLI only publishes a connected start. Test additive physical export with exclusive publication and a verified staged file. Use the original CLI as the regression control. Track the extra evidence against 01.2 and 01.3 without closing those parents prematurely. In sprint-status.yaml preserve keys, ordering and other statuses.

### Project Context Rules

No VCS baseline is available. Keep state and versions separate from presentation. Use node:test, hash fixtures, and rerun the full suite. Keep a blank Windows client under clients/godot and independent hosts under src. [Godot C# prerequisites](https://docs.godotengine.org/en/4.8/tutorials/scripting/c_sharp/c_sharp_basics.html) require the .NET-enabled editor and SDK 10 or later for the selected 4.8 client. No engine-specific type belongs in a survey. Offline use has no model dependency.

### References

- [E01 and requirement inventory](../planning-artifacts/epics.md#epic-1-generate-and-save-land) · [crossing evidence](../planning-artifacts/implementation-readiness-report-2026-12-15-post-ux.md#reproducible-crossing-for-013)
- [Project context](../project-context.md) · [architecture handoff](../game-architecture.md#implementation-handoff) · [comparison plan](../planning-artifacts/world-generation.md#earlier-crossing-check)
- [Design](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/DESIGN.md>) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>) · [GDD](<../planning-artifacts/gdds/gdd-rpg game-2026-12-15/gdd.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Debug Log References

See [survey verification](1-1-verification.md) for the pre-port comparison, timings, environment, limits and test commands. The native script preserves its two generated files and Godot log together in a unique temporary directory.

### Completion Notes List

Story analysis completed against the original fixtures, specification and implementation handoff.

- Added a separate browser atlas and physical writer. The original settlement preparation path, existing worlds and planning sources are unchanged.
- Built the independent generator and client cleanly. Matched both 5062 archives exactly. Corrected coordinate rounding and exponent formatting after additional tests failed near zero.
- Added draft rules, parent changes, local pins, lock, undo and stale result rejection. Verified all eight controls, using a fault-zone sample for fault sensitivity. Edited rules remain session-only.
- Passed 98 Node tests, seven cross-runtime cases, browser checks and the integrated headless Godot run. G/H remains open for rendered latency and live assistive output, including expanded translations and actual texture contrast. No player session or cross-machine transfer is claimed.

### File List

Story files relative to the project root. Build products and temporary verification files are excluded.

- `SURVEY.md`
- `survey.html`
- `survey-atlas.css`
- `survey-atlas.js`
- `crossing.js`
- `crossing.test.js`
- `save-survey.js`
- `save-survey.test.js`
- `Strata.slnx`
- `src/.gitignore`
- `src/Directory.Build.props`
- `src/Strata.Contracts/Strata.Contracts.csproj`
- `src/Strata.Contracts/Survey.cs`
- `src/Strata.Contracts/TerrainRules.cs`
- `src/Strata.Core/Geography.cs`
- `src/Strata.Core/Strata.Core.csproj`
- `src/Strata.Core/SurveyDraft.cs`
- `src/Strata.Diagnostics/Strata.Diagnostics.csproj`
- `src/Strata.Diagnostics/WaterBudget.cs`
- `src/Strata.Generator/Program.cs`
- `src/Strata.Generator/Strata.Generator.csproj`
- `src/Strata.Simulation/Strata.Simulation.csproj`
- `src/Strata.Simulation/Planet/Ecology.cs`
- `src/Strata.Simulation/Planet/Planet.cs`
- `src/Strata.Simulation/Planet/Territory.cs`
- `src/Strata.Simulation/Planet/Watershed.cs`
- `src/Strata.Storage/PhysicalFile.cs`
- `src/Strata.Storage/Strata.Storage.csproj`
- `clients/godot/.gitignore`
- `clients/godot/NuGet.Config`
- `clients/godot/project.godot`
- `clients/godot/Strata.csproj`
- `clients/godot/survey.tscn`
- `clients/godot/SurveyChecks.cs`
- `clients/godot/SurveyMap.cs`
- `clients/godot/SurveyView.cs`
- `tools/check-atlas.js`
- `tools/check-native.ps1`
- `tools/verify-surveys.js`
- `_bmad-output/implementation-artifacts/1-1-verification.md`
- `_bmad-output/implementation-artifacts/1-1-inspect-a-reproducible-planet.md`
- `_bmad-output/implementation-artifacts/sprint-status.yaml`

### Change Log

- 2026-12-15 · Created the additive comparison surface, tested physical publication, implemented the .NET generator and Godot survey client, measured the local run and recorded outstanding live checks. Status remains in progress.
