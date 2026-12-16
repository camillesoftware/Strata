---
baseline_commit: NO_VCS
---

# Story 4.2 · Move a group between regions exactly once

Status: review

## Story

As a creator, I want to follow a travelling group so that everyone and everything has an origin.

**Starts from** · 04.1  
**Requirements** · FR13, FR24, FR27, FR29, FR30, NFR3, NFR4, UX-DR4, UX-DR6, UX-DR7, AR3, AR6

## Acceptance Criteria

- **A.** **Given** a named neighbour with a convoy, **when** I advance a wave through departure, transit and arrival, **then** source debits, births, deaths, food consumed by elapsed time and receiving totals reconcile **and** an external group instead declares its boundary endowment.
- **B.** **Given** a crossing that closes at the arrival tick, **when** I process the planned journey, **then** closure precedes entry and the chosen delay or return rule applies **and** no traveller occupies two regions and no one works a full day while travelling.
- **C.** **Given** a proposed overloaded or inconsistent group, **when** I validate its dates and load, **then** double residence, impossible parent ages at conception and excess cargo are rejected **and** unknown parentage stays unknown and carrying seed without a farmer raises a risk only.

## Tasks / Subtasks

- [x] A. Source debits, births, deaths, food consumed by elapsed time and receiving totals reconcile.
- [x] B. Closure precedes entry and the chosen delay or return rule applies.
- [x] C. Double residence, impossible parent ages at conception and excess cargo are rejected.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Exercised origin and destination accounting, closures, capacity, kin and elapsed meals. A shifted reach now affects crossing availability.

[Player guide](../../FOUNDERS.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Founders/)
- [Client](../../clients/godot/FoundersView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/FounderChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 4 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
