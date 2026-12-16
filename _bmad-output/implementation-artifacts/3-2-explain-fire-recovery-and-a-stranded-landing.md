---
baseline_commit: NO_VCS
---

# Story 3.2 · Explain fire recovery and a stranded landing

Status: review

## Story

As a naturalist, I want dated causes for landscape change so that I can separate movement from destruction.

**Starts from** · 03.1  
**Requirements** · FR12, FR22, FR23, FR25, FR42, FR58, NFR3, NFR4, UX-DR3, UX-DR4, UX-DR7, AR3

## Acceptance Criteria

- **A.** **Given** a matched unburned run, **when** I start a fire in a copy and vary competition, habitat and predation, **then** monthly totals reconcile growth, births, deaths, harvest and migration **and** an absent species cannot return without a source.
- **B.** **Given** a marked landing, **when** I advance a channel-shift fixture and repeat a season with less rain, **then** dated erosion and deposition explain the dry landing and former bank **and** monthly route checks use the simulated observations and the old map remains available.
- **C.** **Given** a scheduled event with an invalid prerequisite, **when** I reach its date, **then** the event records failure without inventing inputs **and** the timeline shows its scope and no successful effect.

## Tasks / Subtasks

- [x] A. Monthly totals reconcile growth, births, deaths, harvest and migration.
- [x] B. Dated erosion and deposition explain the dry landing and former bank.
- [x] C. The event records failure without inventing inputs.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Verified a river shift on day 180, a dated fire with regrowth and a failed introduction at day 17. Unobserved future months remain uncertain.

[Player guide](../../NATURAL-HISTORY.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/History/)
- [Client](../../clients/godot/NatureView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/NatureChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 3 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
