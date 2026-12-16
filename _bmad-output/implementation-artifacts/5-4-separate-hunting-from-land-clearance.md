---
baseline_commit: NO_VCS
---

# Story 5.4 · Separate hunting from land clearance

Status: review

## Story

As a land manager, I want a controlled comparison so that I can identify what caused recovery or loss.

**Starts from** · 05.1  
**Requirements** · FR23, FR25, FR35, FR43, NFR3, NFR11, UX-DR8, UX-DR15, AR3

## Acceptance Criteria

- **A.** **Given** the same weather and habitat, **when** I run hunting only, clearing only, both and neither, then stop interventions, **then** the four histories report timber, fertility, cover and population change by birth, death and movement **and** a non-recovering case identifies missing conditions or marks the cause unknown.
- **B.** **Given** an old field with its label hidden, **when** I ask an observer to identify it, **then** the record captures cited physical evidence **and** incorrect answers remain in the result.

## Tasks / Subtasks

- [x] A. The four histories report timber, fertility, cover and population change by birth, death and movement.
- [x] B. The record captures cited physical evidence.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

**16 December 2026** · The concealed field exercise now records the observer's selected evidence and keeps incorrect predictions. Automated submissions passed. Recognition by actual observers remains unmeasured. [Verification](epic-verification-2026-12-16.md)

### Agent Model Used

Codex

### Verification and completion notes

Compared four matched hunting and clearing treatments. A blind record retains deliberately incorrect answers. Independent human field recognition remains open.

[Player guide](../../SETTLEMENT-TRIALS.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Settlements/)
- [Client](../../clients/godot/SettlementView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/SettlementChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 5 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Outstanding acceptance evidence remains listed above.
