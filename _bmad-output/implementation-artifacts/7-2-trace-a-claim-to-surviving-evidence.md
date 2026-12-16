---
baseline_commit: NO_VCS
---

# Story 7.2 · Trace a claim to surviving evidence

Status: review

## Story

.

## Tasks / Subtasks

- [x] A. Each surviving fact links to its origin, place, actor and date.
- [x] B. Preview labels each basis separately and inspection synchronizes available dated facts.
- [x] C. Every blocked entrance identifies a dated change or unknown interval.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Inspected dates, provenance, unknowns, damaged sources and the authored sanctuary. Restricted evidence stays outside resident views.

[Player guide](../../BRANCHES.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Branches/)
- [Client](../../clients/godot/BranchesView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/BranchChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 7 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
