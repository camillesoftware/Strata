---
baseline_commit: NO_VCS
---

# Story 7.1 · Freeze a clean playable present

Status: review

## Story

As a creator, I want a reusable starting date so that each playthrough can begin independently.

**Starts from** · E06  
**Requirements** · FR1, FR44, FR47, FR55, NFR3, NFR5, UX-DR7, UX-DR13, AR3, AR4

## Acceptance Criteria

- **A.** **Given** an unfinished shipment, tenancy, dispute, altered stream and pending trip, **when** I freeze the present and compute a reference future separately, **then** the checkpoint retains occupancy, work, water, claims, reservations, contracts, pending actions, memories, sequence positions and knowledge **and** the original terrain, clean present, reference and each private playthrough stay independently identifiable.
- **B.** **Given** a player-facing export, **when** I inspect its manifest and reopen the package, **then** required playable state and compatibility data survive **and** author notes, hidden resource hints, sibling runs, diagnostics and future facts are absent.

## Tasks / Subtasks

- [x] A. The checkpoint retains occupancy, work, water, claims, reservations, contracts, pending actions, memories, sequence positions and knowledge.
- [x] B. Required playable state and compatibility data survive.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Verified frozen state and a separate player projection. Founder roster and workshop losses reconcile before the resident census is exported.

[Player guide](../../BRANCHES.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Branches/)
- [Client](../../clients/godot/BranchesView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/BranchChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 7 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
