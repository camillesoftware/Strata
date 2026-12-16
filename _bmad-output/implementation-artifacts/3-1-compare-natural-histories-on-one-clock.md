---
baseline_commit: NO_VCS
---

# Story 3.1 · Compare natural histories on one clock

Status: review

## Story

As a creator, I want to run matched environmental trials so that I can distinguish elapsed time from changed conditions.

**Starts from** · E02  
**Requirements** · FR11, FR12, FR17, FR21, FR22, FR23, FR46, NFR3, NFR9, UX-DR7, UX-DR8, UX-DR15, AR3, AR6

## Acceptance Criteria

- **A.** **Given** identical geography, species and weather seed, **when** I compare 0, 50 and 500 years with shared weather over common dates, **then** the trajectories agree through their shared interval **and** water, sediment, forest age, prey and predators are inspectable with no human activity.
- **B.** **Given** the same starting state, **when** I vary wind, rain, temperature, groundwater, erosion, season length and disturbance controls separately, **then** daily water and shorter flood intervals reconcile rain, inflow, storage, evaporation, extraction and runoff **and** wetlands, dry channels, lakes, sea outlets, closed basins and unresolved edges remain distinguishable.
- **C.** **Given** a running trial, **when** I pause, step a day, month or year, seek a target date and repeat at 1×, 4× and 16×, **then** the same committed date has the same facts **and** requested stops and failed validation halt at the earliest eligible boundary with a reason.

## Tasks / Subtasks

- [x] A. The trajectories agree through their shared interval.
- [x] B. Daily water and shorter flood intervals reconcile rain, inflow, storage, evaporation, extraction and runoff.
- [x] C. The same committed date has the same facts.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Compared 0, 50 and 500 years. The first 600 months matched at 1×, 4× and 16×. Water and sediment accounts balance at the sampled reach.

[Player guide](../../NATURAL-HISTORY.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/History/)
- [Client](../../clients/godot/NatureView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/NatureChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 3 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
