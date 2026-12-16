---
baseline_commit: NO_VCS
---

# Story 5.5 · Predict habitation from a stream

Status: review

## Story

As a map reader, I want to judge the land before seeing settlement labels so that I can test my reasoning.

**Starts from** · 05.3  
**Requirements** · FR2, FR45, FR58, NFR5, NFR6, UX-DR3, UX-DR11, AR5

## Acceptance Criteria

- **A.** **Given** a settled reach and an empty valley, **when** I hide markers and follow each stream before recording a prediction, **then** map, list and accessible names conceal the answer **and** revealing the dated record shows the earliest habitation, present occupancy and means of support where known.
- **B.** **Given** a plausible but incorrect prediction, **when** I compare it to the history, **then** the explanation records what was inferred and what actually occurred **and** inspection never spawns a settlement.

## Tasks / Subtasks

- [x] A. Map, list and accessible names conceal the answer.
- [x] B. The explanation records what was inferred and what actually occurred.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

**16 December 2026** · The two reaches conceal their outcomes in the map, list and accessibility text. The trial retains wrong interpretations alongside the dated record. The automated journey verified unchanged market state. [Verification](epic-verification-2026-12-16.md)

### Agent Model Used

Codex

### Verification and completion notes

Tested concealed reach histories and recorded predictions before reveal. The blind trials use authored cases separate from the adopted settlement.

[Player guide](../../SETTLEMENT-TRIALS.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Settlements/)
- [Client](../../clients/godot/SettlementView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/SettlementChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 5 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Outstanding acceptance evidence remains listed above.
