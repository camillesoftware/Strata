---
baseline_commit: NO_VCS
---

# Story 7.3 · Fork, interrupt and resume a history

Status: review

## Story

As a creator, I want to test one changed cause so that I can trust the difference between siblings.

**Starts from** · 07.1 and 07.2  
**Requirements** · FR7, FR17, FR31, FR44, FR45, FR46, FR55, NFR3, NFR4, NFR5, NFR10, UX-DR6, UX-DR7, UX-DR8, UX-DR10, UX-DR15, UX-DR16, AR3, AR4, AR7

## Acceptance Criteria

- **A.** **Given** two clean restarts, **when** I vary workers, zoom, inspection and time compression and run one past the reference horizon, **then** their shared prefix agrees by tick, identity and effect **and** unexpected divergence stops comparison at its first tick while preserving both copies.
- **B.** **Given** an edit that predates a checkpoint, **when** I change one causal rule, **then** the review names the first affected tick and chooses an earlier compatible checkpoint or offers regeneration **and** a labelled child replays accepted external inputs only and retains parent and sibling hashes.
- **C.** **Given** a handover during transit and one unresolved approval, **when** I interrupt, recover and submit an old approval again, **then** the surviving controller and request resume once with previously paid costs **and** the obsolete request is refused, one shipment is credited once and the last verified position is shown.
- **D.** **Given** a single-save challenge, **when** I attempt a restricted restore and then create a separate clean experiment, **then** the in-run restriction holds while the clean experiment remains available **and** swapping comparison sides cannot change the writable branch.
- **E.** **Given** two pinned histories, **when** I compare the last common date and then switch to mismatched units or populations, **then** the table shows B − A only where the basis agrees and offers a named row for each plotted value **and** swapping, sorting and filtering retain branch identity without rerolling any event.

## Tasks / Subtasks

- [x] A. Their shared prefix agrees by tick, identity and effect.
- [x] B. The review names the first affected tick and chooses an earlier compatible checkpoint or offers regeneration.
- [x] C. The surviving controller and request resume once with previously paid costs.
- [x] D. The in-run restriction holds while the clean experiment remains available.
- [x] E. The table shows B − A only where the basis agrees and offers a named row for each plotted value.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Tested handover, pending approval, interruption, single delivery, replay divergence and a day-three sibling. Branch time is bounded by this trial's market year.

[Player guide](../../BRANCHES.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Branches/)
- [Client](../../clients/godot/BranchesView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/BranchChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 7 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
