---
baseline_commit: NO_VCS
---

# Story 6.3 · Schedule a change in magic or resources

Status: review

## Story

As a scenario author, I want to vary supply and access separately so that I can compare worlds with different rules.

**Starts from** · 06.1 and 06.2  
**Requirements** · FR16, FR41, FR42, NFR3, NFR4, UX-DR5, UX-DR7, UX-DR10, AR2, AR3

## Acceptance Criteria

- **A.** **Given** the same livelihoods under Off, Constant and Variable, **when** I vary initial creatures, access, replenishment and extraction, **then** Off requires no magic and Constant can change access without changing source output **and** Variable can decline linearly from 100 to a floor of 4 over 250 years or disable decline independently of habitat and earned skill.
- **B.** **Given** separate trials for a new source, a plant carried by a traveller and a demographic shock, **when** I set scope, visibility, recurrence, severity, duration and cancellation, **then** the preview counts eligible subjects and the due event checks traveller, cargo, destination and prior cancellation **and** failed trips and cancelled events grant nothing and external supply requires a declared origin.

## Tasks / Subtasks

- [x] A. Off requires no magic and Constant can change access without changing source output.
- [x] B. The preview counts eligible subjects and the due event checks traveller, cargo, destination and prior cancellation.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Tested Off, Constant and Variable supplies, changing access, the decline floor, event conditions, cancellation and missing transport.

[Player guide](../../TEACHING.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Teaching/)
- [Client](../../clients/godot/TeachingView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/TeachingChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 6 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
