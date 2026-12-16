---
baseline_commit: NO_VCS
---

# Story 2.1 · Find a plain upstream of a landing

Status: done

## Story

As a surveyor, I want to rank viable sites so that distance on the map cannot hide a ridge.

**Starts from** · E01  
**Requirements** · FR18, FR45, FR57, NFR2, NFR3, UX-DR3, UX-DR4, UX-DR8, AR2

## Acceptance Criteria

- **A.** **Given** a surveyed valley, **when** I search for a 1 km² plain with ore 5 ± 1 river km upstream and toggle the landing preference, **then** ranked matches show water distance, walking time and fit separately **and** the search creates neither settlements nor deposits.
- **B.** **Given** a separating ridge, **when** I require a connected site, **then** a failed search identifies the hard constraint and nearest feasible alternative where known **and** soft matches remain scored and the source hash stays unchanged.

## Tasks / Subtasks

- [x] A · Trace ore along the channel and report minutes and landing fit independently. Expose a read-only ranking in World builder.
- [x] B · Verify separation, hard failures, soft results, alternatives and unchanged survey bytes.
- [x] Verify the headless client journey, regressions and the Epic 2 exit conditions.

### Review Findings

- [x] [Review][Patch] Recalculate the selected walking mask on a variant before searching [PlainSearchView.cs:98]

## Dev Notes

Use the one kilometre physical cells and real local walking graph. Never substitute geometric distance for channel distance or a travel result. Surface assumptions about what qualifies as a bank and a landing.

### Project Structure Notes

Keep the simulation in src/Strata.Simulation, transfer in src/Strata.Storage, presentation in clients/godot and executable checks in tools. This work extends the native survey without migrating browser files.

### Project Context Rules

Use the existing .NET 10 and Godot 4.8 .NET projects. Keep Discovery concealed. Use new paths for every saved copy. Reconcile both variants and retain an actionable reason for each rejected constraint. Check keyboard and text access separately from map colouring.

### References

- [Epic 2](../planning-artifacts/epics.md#epic-2-shape-a-working-valley) · [GDD](<../planning-artifacts/gdds/gdd-rpg game-2026-12-15/gdd.md>) · [World generation](../planning-artifacts/world-generation.md)
- [Architecture](../game-architecture.md) · [Context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Debug Log References

[Executed checks, results and review](2-verification.md) · [Player walkthrough](../../VALLEY.md)

### Completion Notes List

- Ranked existing metal sources and dry plains by directed water distance, independent walking time and optional landing fit. The parent remains unchanged.
- Verified the pinned ridge, the nearest feasible alternative and the transfer of walking limits to draft geography.

### File List

- `src/Strata.Simulation/Planet/Footprint.cs`
- `clients/godot/SurveyAreas.cs`
- `src/Strata.Simulation/Valley/PlainSearch.cs`
- `clients/godot/PlainSearchView.cs`
- `tools/PlainChecks/Program.cs`
- `tools/PlainChecks/PlainChecks.csproj`
- `clients/godot/ValleyView.cs`
- `clients/godot/ValleyChecks.cs`
- `clients/godot/SurveyView.cs`
- `clients/godot/SurveyRoutes.cs`
- `tools/check-native.ps1`
- `VALLEY.md`
- `_bmad-output/implementation-artifacts/2-verification.md`
- `_bmad-output/implementation-artifacts/2-1-find-a-plain-upstream-of-a-landing.md`
- `_bmad-output/implementation-artifacts/sprint-status.yaml`

### Change Log

- 2026-12-15 · Prepared the story from Epic 2.
- 2026-12-15 · Implemented and tested the story, addressed the independent review and verified the native client.
- 2026-12-15 · Closed after regression and Epic 2 exit checks passed.
