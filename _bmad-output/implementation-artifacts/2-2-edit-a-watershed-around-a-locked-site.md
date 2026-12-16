---
baseline_commit: NO_VCS
---

# Story 2.2 · Edit a watershed around a locked site

Status: done

## Story

As a creator, I want to compare regeneration with hand editing so that I can see what changes downstream.

**Starts from** · 02.1  
**Requirements** · FR6, FR7, FR10, FR11, FR19, FR22, FR25, FR45, NFR3, NFR4, UX-DR5, UX-DR8, UX-DR10, AR2, AR3, AR4

## Acceptance Criteria

- **A.** **Given** a locked plain, **when** I regenerate its surroundings and independently edit a saddle with supported 100 m, 500 m and 2 km brushes, **then** each preview distinguishes surveyed from estimated detail and maps drainage, soil, floodplain, habitat and affected downstream uses **and** numeric entry reproduces the brush footprint and an unsupported radius is explained.
- **B.** **Given** a conflicting hard requirement, **when** I attempt to force water through a ridge or move the lock, **then** the conflict identifies cause, affected area and remedy **and** cancel and Ctrl+Z restore the earlier draft without publishing.
- **C.** **Given** two valid drafts, **when** I save both as separate variants and reopen them, **then** each retains its parent, first effect, edits and water balance **and** an initial deposit constraint never replenishes extracted stock without an explicit continuing intervention.

## Tasks / Subtasks

- [x] A · Derive independent edits, label subcell estimates and compare consequences on a navigable map and in text.
- [x] B · Explain locked, out-of-range and uphill conflicts. Exercise rollback without publishing.
- [x] C · Validate both variant packages on reopen and test stock semantics, shared parent identity and catchment balances.
- [x] Verify the headless client journey, regressions and the Epic 2 exit conditions.

### Review Findings

- [x] [Review][Patch] Report when publication saved an earlier revision of the draft [ValleyView.cs:250]
- [x] [Review][Patch] Give a usable recovery path for a shared anchor [ValleyEditor.cs:16]

## Dev Notes

Hold the physical parent immutable. Rebuild derived fields with the original terrain rules, preserve catchment boundary inputs and separate initial stock from recurring intervention. Distinguish the static water budget from future historical simulation.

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

- Built two independent drafts, a shared lock, numeric and pointer editing, catchment accounting and six comparison layers. Estimated subcell coverage changes mean elevation.
- Verified a seed 42 ring and a hand edit at 37339 through separate files. The unchanged parent and replayed results retain their hashes. Each of the 17,714 outlet groups balances.
- Corrected equal-grade drainage ordering and provided an explicit release for an unused lock. A concurrent save identifies its snapshot when newer edits exist.

### File List

- `src/Strata.Simulation/Valley/ValleyEditor.cs`
- `src/Strata.Contracts/Valley.cs`
- `src/Strata.Simulation/Valley/ValleyWater.cs`
- `src/Strata.Storage/ValleyFile.cs`
- `clients/godot/SurveyMap.cs`
- `clients/godot/SurveyTransfers.cs`
- `src/Strata.Simulation/Planet/Ecology.cs`
- `src/Strata.Simulation/Planet/Territory.cs`
- `src/Strata.Storage/SurveyPackage.cs`
- `tools/ValleyChecks/Program.cs`
- `tools/ValleyChecks/ValleyChecks.csproj`
- `clients/godot/ValleyView.cs`
- `clients/godot/ValleyChecks.cs`
- `clients/godot/SurveyView.cs`
- `clients/godot/SurveyRoutes.cs`
- `tools/check-native.ps1`
- `VALLEY.md`
- `_bmad-output/implementation-artifacts/2-verification.md`
- `_bmad-output/implementation-artifacts/2-2-edit-a-watershed-around-a-locked-site.md`
- `_bmad-output/implementation-artifacts/sprint-status.yaml`

### Change Log

- 2026-12-15 · Prepared the story from Epic 2.
- 2026-12-15 · Implemented and tested the story, addressed the independent review and verified the native client.
- 2026-12-15 · Closed after regression and Epic 2 exit checks passed.
