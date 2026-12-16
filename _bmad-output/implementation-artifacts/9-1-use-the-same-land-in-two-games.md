---
baseline_commit: NO_VCS
---

# Story 9.1 · Use the same land in two games

Status: in-progress

## Story

As a world builder, I want portable worlds and scenarios so that a second game can start from the same physical facts.

**Starts from** · E08 for final acceptance  
**Requirements** · FR1, FR4, FR8, FR47, FR55, NFR1, NFR2, NFR5, UX-DR13, UX-DR16, AR1, AR4, AR8

## Acceptance Criteria

- **A.** **Given** one physical export, **when** I load it locally into the RPG and a settlement scenario with magic off, **then** geographic facts match while populations and rules are independent **and** no RPG calendar, plot, magic or presentation asset is required by the land.
- **B.** **Given** Physical, Natural, Civilized, Playable and Scenario packages, **when** I inspect dependencies and import each on a second offline PC, **then** only its advertised starting state, versions, modifications and permitted content transfer **and** private branch saves remain separate and the original and unchanged shared terrain survive two divergent edits.

## Tasks / Subtasks

- [x] A. Geographic facts match while populations and rules are independent.
- [ ] B. Only its advertised starting state, versions, modifications and permitted content transfer.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Verified five portable layer types and two independent local uses of one physical recipe. A second offline computer is still required for final transfer evidence.

[Player guide](../../HISTORY.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Reuse/)
- [Client](../../clients/godot/ReuseView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/ReuseChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 9 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Outstanding acceptance evidence remains listed above.
