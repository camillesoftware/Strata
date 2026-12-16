---
baseline_commit: NO_VCS
---

# Story 6.1 · Distinguish a recipe from a practitioner

Status: review

## Story

.

## Tasks / Subtasks

- [x] A. Only demonstrated knowledge can guide immediate production.
- [x] B. Each subsequent success identifies a practitioner or new discovery.
- [x] C. The attempt explains the failed condition before use or records actual losses after work begins.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Verified independent teaching, unreadable text, import and discovery paths. A failed attempt and an earned sale have distinct costs and origin.

[Player guide](../../TEACHING.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Teaching/)
- [Client](../../clients/godot/TeachingView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/TeachingChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 6 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
