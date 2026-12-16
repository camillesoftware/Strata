---
baseline_commit: NO_VCS
---

# Story 6.2 · Explain who qualifies as a master

Status: review

## Story

As a teacher, I want to see training progress and scarcity so that I can distinguish an earned skill from a population target.

**Starts from** · 06.1  
**Requirements** · FR15, FR24, FR39, FR40, FR43, NFR11, UX-DR4, UX-DR8, UX-DR15, AR8

## Acceptance Criteria

- **A.** **Given** trial aptitude 1 and a relevant occupation, **when** I complete practice at 39, 40, 70 and 90, **then** 39 gains one point, 40 gains half with feedback, 70 requires four successful harder months and 90 needs documented original or teaching achievement **and** missing feedback blocks that gain and a copied credential adds zero.
- **B.** **Given** otherwise equal learners, **when** I vary aptitude from 0.75 to 1.25, practice quality and decay, **then** the ledger shows scaled gains and any configured loss, bounded to 0–100 **and** speciality and alternate routes retain their own cost and evidence.
- **C.** **Given** skill ≥90, **when** I check eligibility, **then** ten practice years, 36 months of instruction or equivalent verified experiments and a demonstrated result are independently required **and** a missing result prevents mastery and migration preserves earned skill.
- **D.** **Given** ten seeds with independently varied ore and agriculture, **when** I compare teacher places, food surplus, student time and method survival, **then** 30 annual censuses count each living master once per census, with under-300 villages targeting below 1/300 and cities ≥2,000 targeting 0.8–1.2% **and** intermediate sizes are separate, an empty band reports insufficient evidence and no one is erased to meet the target.

## Tasks / Subtasks

- [x] A. 39 gains one point, 40 gains half with feedback, 70 requires four successful harder months and 90 needs documented original or teaching achievement.
- [x] B. The ledger shows scaled gains and any configured loss, bounded to 0–100.
- [x] C. Ten practice years, 36 months of instruction or equivalent verified experiments and a demonstrated result are independently required.
- [x] D. 30 annual censuses count each living master once per census, with under-300 villages targeting below 1/300 and cities ≥2,000 targeting 0.8–1.2%.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

**16 December 2026** · The annual intake model met both pooled targets on the initial and independent seeds. Sizes 275 and 299 exceeded the small-village bound individually. The earlier single-cohort control is retained. [Verification](epic-verification-2026-12-16.md)

### Agent Model Used

Codex

### Verification and completion notes

Measured the practice thresholds and 30 annual censuses. The city rate was 0.704%, below the 0.8–1.2% target. No quota or forced new master was applied.

[Player guide](../../TEACHING.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Teaching/)
- [Client](../../clients/godot/TeachingView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/TeachingChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 6 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Outstanding acceptance evidence remains listed above.
