---
baseline_commit: NO_VCS
---

# Story 3.3 · Resume before the first arrival

Status: review

## Story

As a world builder, I want to preserve a natural checkpoint so that the next group receives the landscape I inspected.

**Starts from** · 03.1 and 03.2  
**Requirements** · FR8, FR17, FR21, FR55, NFR3, NFR5, NFR10, UX-DR7, UX-DR13, UX-DR16, AR4, AR7

## Acceptance Criteria

- **A.** **Given** changed soils, channels, populations and resources, **when** I save, reload and advance one matched season, **then** all quantities and dates agree with an uninterrupted run **and** the arrival input contains the evolved state and the human calendar has not started.
- **B.** **Given** a manual pause or an interrupted timed save, **when** I reopen the checkpoint list, **then** only fully verified copies are offered for resumption **and** the recovery view identifies the last durable date and any lost interval.

## Tasks / Subtasks

- [x] A. All quantities and dates agree with an uninterrupted run.
- [x] B. Only fully verified copies are offered for resumption.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Compared an uninterrupted season with a checkpoint inside a month. Rejected damaged and interrupted copies. The founder handoff carries the exact date, new outlet, soil and populations.

[Player guide](../../NATURAL-HISTORY.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/History/)
- [Client](../../clients/godot/NatureView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/NatureChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 3 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
