---
baseline_commit: NO_VCS
---

# Story 9.4 · Compare long-run outcomes including empty worlds

Status: review

## Story

As a researcher, I want matched independent trials so that I can separate an emergent result from a systematic failure.

**Starts from** · 09.1–3  
**Requirements** · FR40, FR43, NFR3, NFR11, UX-DR8, UX-DR15, AR8

## Acceptance Criteria

- **A.** **Given** ten matched founder and weather seeds, **when** I vary one parameter and compare years 25, 100 and 300, **then** results include population, hunger, mortality, migration, wealth concentration, specialist and mastery shares, trade dependence, habitat loss, method survival and compute time **and** each trial reports its inputs, sample size and empty outcomes separately from the three-seed scale test.
- **B.** **Given** repeated collapse, runaway stocks or universal convergence, **when** I follow the first unexpected divergence, **then** Tools identifies the earliest recorded cause or marks missing evidence **and** failed trials remain in the denominator and the system never edits the population to meet a target.

## Tasks / Subtasks

- [x] A. Results include population, hunger, mortality, migration, wealth concentration, specialist and mastery shares, trade dependence, habitat loss, method survival and compute time.
- [x] B. Tools identifies the earliest recorded cause or marks missing evidence.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Compared ten matched pairs at years 25, 100 and 300, including empty and failed runs. The ordinary paired sample had seven empty arms out of twenty by year 300.

[Player guide](../../EXPERIMENTS.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Experiments/)
- [Client](../../clients/godot/ExperimentsView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/ExperimentChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 9 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
