---
baseline_commit: NO_VCS
---

# Story 9.3 · Recover a long offline run

Status: in-progress

## Story

As a creator, I want measured costs and dependable saves so that I can plan an unattended experiment.

**Starts from** · 09.1 and 09.2  
**Requirements** · FR4, FR8, FR9, FR17, FR46, FR47, FR55, NFR1, NFR7, NFR8, NFR9, NFR10, UX-DR5, UX-DR7, UX-DR10, UX-DR13, UX-DR15, AR4, AR7, AR8

## Acceptance Criteria

- **A.** **Given** Valley survey, Two banks, Long history and Age of magic, **when** I copy, rename, edit, compare, export, restore and reopen presets offline, **then** choices, bounds, seeds, named overrides, excluded edits, dates and dependencies survive **and** a missing version or content mismatch prevents activation and identifies a remedy.
- **B.** **Given** three matched seeds at 28,000 and 240,000 km², **when** I run equal density assumptions including the 500 natural, 300 human and separate 100 reference years of Long history, **then** the report separates generation, export, clean-machine import, continued play, population, time per decade, memory and disk growth **and** NFR7–9 record actual hardware and failures, including the 24 GB and 72-hour limits.
- **C.** **Given** a running simulation, **when** I reach each timed checkpoint threshold, pause manually and force three interruptions including one during save, **then** the earlier of five simulated years or 15 real minutes and each manual pause trigger a save **and** the smaller country returns to inspection in ≤60 seconds each time and damaged copies are retained without replaying paid work.
- **D.** **Given** a target date, shortage, selected event and failed validation, **when** I run without supervision and trigger each stop and a simultaneous case, **then** the earliest boundary is respected and all active reasons remain visible **and** a bounded retry cannot recommit work and failed integrity prevents further writes.

## Tasks / Subtasks

- [x] A. Choices, bounds, seeds, named overrides, excluded edits, dates and dependencies survive.
- [ ] B. The report separates generation, export, clean-machine import, continued play, population, time per decade, memory and disk growth.
- [x] C. The earlier of five simulated years or 15 real minutes and each manual pause trigger a save.
- [x] D. The earliest boundary is respected and all active reasons remain visible.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

**16 December 2026** · The real 900.194-second run wrote one year-1 checkpoint and reopened it identically. Three forced interruptions resumed correctly, including an unfinished publication. Independent PC and full individual scale results remain outstanding. [Verification](epic-verification-2026-12-16.md)

### Agent Model Used

Codex

### Verification and completion notes

Exercised presets, timed checkpoints and simultaneous stops. Three seeds at both extents used aggregate geography and human cohorts. The full-detail budget and second-machine result remain open.

[Player guide](../../DETAIL.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Detail/)
- [Client](../../clients/godot/DetailView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/DetailChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 9 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Outstanding acceptance evidence remains listed above.
