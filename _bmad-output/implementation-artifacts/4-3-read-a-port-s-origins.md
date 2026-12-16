---
baseline_commit: NO_VCS
---

# Story 4.3 · Read a port's origins

Status: review

## Story

As a historian, I want to distinguish declared facts from generated events so that I can judge whether an old claim is credible.

**Starts from** · 04.1 and 04.2  
**Requirements** · FR3, FR27, FR29, FR30, FR32, FR33, NFR2, NFR4, UX-DR3, UX-DR4, AR2

## Acceptance Criteria

- **A.** **Given** two ports with equivalent buildings, **when** I compare generated prehistory and an authored founding snapshot, **then** every visible plot, resident, store, debt and title has an origin or explicit unknown and a first reliable date **and** the snapshot invents no prior owners or journeys.
- **B.** **Given** a viable camp, **when** I place households and functional plots on the trial 2 m grid, **then** shelters, entrances and work areas respect access and family duties **and** possible routes remain distinct from travelled roads and extinction leaves inspectable traces.

## Tasks / Subtasks

- [x] A. Every visible plot, resident, store, debt and title has an origin or explicit unknown and a first reliable date.
- [x] B. Shelters, entrances and work areas respect access and family duties.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Inspected authored and simulated port origins, household work, access, 2 m plots and abandonment traces.

[Player guide](../../FOUNDERS.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Founders/)
- [Client](../../clients/godot/FoundersView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/FounderChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 4 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
