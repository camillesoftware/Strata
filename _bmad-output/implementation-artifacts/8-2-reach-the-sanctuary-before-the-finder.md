---
baseline_commit: NO_VCS
---

# Story 8.2 · Reach the sanctuary before the finder

Status: review

## Story

As a returning player, I want to act on remembered evidence so that I can explain the changed delivery.

**Starts from** · 08.1  
**Requirements** · FR2, FR3, FR41, FR44, FR49, FR53, FR54, FR55, NFR3, NFR4, NFR5, UX-DR8, UX-DR9, UX-DR15, AR3, AR5

## Acceptance Criteria

- **A.** **Given** a completed observation branch, **when** I start again at dawn and reach the chamber first, **then** day-1 inventory, knowledge and journal start clean and the original item moves once **and** the finder responds to the empty chamber, the shop has no receipt from that finder and any later player sale is distinct.
- **B.** **Given** two matched playthroughs, **when** I inspect the post-run account and authorized creator comparison, **then** the player sees only learned facts while the creator can trace each changed transaction and verify independent day-4 weather in another watershed **and** the signed trade seal repeats the result with magic off.
- **C.** **Given** a rival who arrived first or an object destroyed before recovery, **when** I pursue the lead, **then** unknown, heard, investigated and resolved, contradicted or lost states follow actual evidence **and** an independent clue can reopen the lead and a reward requires discovery or a named funded payer.

## Tasks / Subtasks

- [x] A. Day-1 inventory, knowledge and journal start clean and the original item moves once.
- [x] B. The player sees only learned facts while the creator can trace each changed transaction and verify independent day-4 weather in another watershed.
- [x] C. Unknown, heard, investigated and resolved, contradicted or lost states follow actual evidence.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Compared paired clean lives, day-three custody and unrelated day-four weather in 48 matched combinations. Adopted access and collapse now reach the resident district.

[Player guide](../../LIVES.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Lives/)
- [Client](../../clients/godot/LivesView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/LifeChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 8 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
