---
baseline_commit: NO_VCS
---

# Story 9.2 · Keep a traveller continuous across detail changes

Status: review

## Story

As a player, I want independent simulation and graphics choices so that travelling across a boundary cannot change what I own.

**Starts from** · E08  
**Requirements** · FR17, FR24, FR46, FR50, FR55, NFR2, NFR3, NFR4, UX-DR6, UX-DR7, UX-DR16, AR3, AR6

## Acceptance Criteria

- **A.** **Given** a named carrier moving between detailed and grouped markets, **when** I open and close the view, lower graphics and switch playback speed, **then** one actor, one elapsed journey, one load and all obligations remain **and** a grouped record cannot invent a named witness, teacher or transaction.
- **B.** **Given** Maximum fidelity, Balanced, Lightweight and Custom, **when** I preview regional detail for people, animals, vegetation, markets, water and history, **then** effective intervals, memory, planning, decision frequency, reconsideration triggers and costs are inspectable **and** an outcome-changing approximation starts a labelled variant at its first effect and lower frame rate never silently changes the rules.

## Tasks / Subtasks

- [x] A. One actor, one elapsed journey, one load and all obligations remain.
- [x] B. Effective intervals, memory, planning, decision frequency, reconsideration triggers and costs are inspectable.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Verified identity and custody under regional detail changes. Changed review frequencies are explicit variants. Rendering choices do not create economic actions.

[Player guide](../../DETAIL.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Detail/)
- [Client](../../clients/godot/DetailView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/DetailChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 9 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
