---
baseline_commit: NO_VCS
---

# Story 5.3 · Trace a delivery to a real door

Status: review

## Story

As a resident, I want to inspect the places that support a livelihood so that I can explain why a workshop closed.

**Starts from** · 05.1 and 05.2  
**Requirements** · FR32, FR33, FR49, FR57, FR58, NFR2, NFR4, UX-DR3, UX-DR4, AR2

## Acceptance Criteria

- **A.** **Given** a farmstead, street village and port with outlying holdings, **when** I follow a loaded worker from house to workshop and landing, **then** the route reaches a usable entrance and repeated movement creates a lane **and** shared storage identifies a keeper, purpose and budget.
- **B.** **Given** a potter requiring workspace, clay, fuel and a kiln, **when** I block access, repair, extend and then close the shop, **then** production stops when required access or equipment is lost **and** construction consumes labour and materials and dated foundations, floor heights, changed doors and salvage reconcile to the remaining stock.

## Tasks / Subtasks

- [x] A. The route reaches a usable entrance and repeated movement creates a lane.
- [x] B. Production stops when required access or equipment is lost.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Checked entrances and repeated travel on three layouts. The pottery trial charges materials and time for construction, access changes, repairs and salvage.

[Player guide](../../SETTLEMENT-TRIALS.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Settlements/)
- [Client](../../clients/godot/SettlementView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/SettlementChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 5 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
