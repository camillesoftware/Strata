---
baseline_commit: NO_VCS
---

# Story 4.1 · Choose founders without fixing their future

Status: review

## Story

As a creator, I want to mix sampled families with pinned exceptions so that I can test the effects of one practitioner.

**Starts from** · E03  
**Requirements** · FR5, FR6, FR13, FR21, FR26, FR27, FR28, FR30, FR31, NFR4, UX-DR5, UX-DR6, UX-DR10, AR2, AR5

## Acceptance Criteria

- **A.** **Given** Two banks with 50 natural years and 20 years of coastal prehistory, **when** I open scenario year 1, **then** human year 21 brings 12 forager households with 30 days of food **and** scenario year 6 brings 20 farming households with 90 days of food in human year 26 and the scenario ends at human year 120.
- **B.** **Given** a fully authored roster and a seeded sample, **when** I pin one potter and edit group, household and person settings, **then** the preview reconciles age, sex, health, kin, aptitudes, languages, stores, claims, obligations, institutions and route capacity **and** an inherited reset leaves other pins intact and warns about shortages.
- **C.** **Given** a hard occupied-port condition that failed in prehistory, **when** I retry with a new trial, **then** the failure and changed trial are recorded **and** without that constraint the same empty port is allowed.
- **D.** **Given** an authorized communal priority, **when** I let a household choose occupations automatically, **then** choices reflect needs, beliefs, skills, obligations and finite time **and** the explanation distinguishes expected benefits from actual access and a priority cannot confer ownership.

## Tasks / Subtasks

- [x] A. Human year 21 brings 12 forager households with 30 days of food.
- [x] B. The preview reconciles age, sex, health, kin, aptitudes, languages, stores, claims, obligations, institutions and route capacity.
- [x] C. The failure and changed trial are recorded.
- [x] D. Choices reflect needs, beliefs, skills, obligations and finite time.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Verified the H21 opening, H26 wave, inherited skill exception, household overrides, trial retries and a valid empty port.

[Player guide](../../FOUNDERS.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Founders/)
- [Client](../../clients/godot/FoundersView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/FounderChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 4 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
