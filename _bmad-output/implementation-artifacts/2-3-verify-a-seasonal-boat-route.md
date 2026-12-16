---
baseline_commit: NO_VCS
---

# Story 2.3 · Verify a seasonal boat route

Status: done

## Story

As a route planner, I want to check every reach so that a shallow month cannot be concealed by annual averages.

**Starts from** · 02.2 with prescribed monthly observations  
**Requirements** · FR20, FR22, FR57, NFR2, NFR4, UX-DR3, UX-DR4, UX-DR5, AR2

## Acceptance Criteria

- **A.** **Given** a 0.5 m draft plus 0.2 m clearance, **when** I compare January–March with all twelve months, **then** 0.70 m meets the depth requirement and 0.69 m fails with the first reach and month named **and** current and obstructions can separately block a deep route.
- **B.** **Given** an otherwise passable reach, **when** I remove the vessel or crew in the route inputs, **then** the assessment distinguishes physical suitability from available travel **and** missing observations produce uncertainty rather than a clearance claim.

## Tasks / Subtasks

- [x] A · Show editable monthly reach evidence, first failure, exact depth and independent current and obstruction limits.
- [x] B · Keep missing evidence, crew and vessel readiness distinct. Test corrections and rerun from the client.
- [x] Verify the headless client journey, regressions and the Epic 2 exit conditions.

### Review Findings

- [x] [Review][Patch] Restore custom observations after a cancelled preview [ValleyView.cs:267]
- [x] [Review][Patch] Keep the previous readings on a failed trace [BoatView.cs:158]

## Dev Notes

Use prescribed reach observations with explicit units until natural history supplies time series. Annual runoff alone cannot establish depth. Show an actionable return to the failing observation.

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

- Implemented prescribed and custom monthly reach inputs with decimal limits and separate vessel and crew readiness.
- Verified the January equality case and April failure, first issue navigation, missing evidence, undo and recovery from a rejected trace. Applied observations survive cancelled previews within the session.

### File List

- `src/Strata.Simulation/Valley/BoatRoute.cs`
- `clients/godot/BoatView.cs`
- `tools/BoatChecks/Program.cs`
- `tools/BoatChecks/BoatChecks.csproj`
- `clients/godot/ValleyView.cs`
- `clients/godot/ValleyChecks.cs`
- `clients/godot/SurveyView.cs`
- `clients/godot/SurveyRoutes.cs`
- `tools/check-native.ps1`
- `VALLEY.md`
- `_bmad-output/implementation-artifacts/2-verification.md`
- `_bmad-output/implementation-artifacts/2-3-verify-a-seasonal-boat-route.md`
- `_bmad-output/implementation-artifacts/sprint-status.yaml`

### Change Log

- 2026-12-15 · Prepared the story from Epic 2.
- 2026-12-15 · Implemented and tested the story, addressed the independent review and verified the native client.
- 2026-12-15 · Closed after regression and Epic 2 exit checks passed.
