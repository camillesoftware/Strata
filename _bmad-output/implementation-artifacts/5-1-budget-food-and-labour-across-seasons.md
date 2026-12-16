---
baseline_commit: NO_VCS
---

# Story 5.1 · Budget food and labour across seasons

Status: review

## Story

As a household steward, I want to see what I can spare so that feeding a specialist has a real cost.

**Starts from** · E04  
**Requirements** · FR2, FR14, FR24, FR30, FR31, FR34, FR35, NFR4, UX-DR4, UX-DR5, UX-DR6, AR3

## Acceptance Criteria

- **A.** **Given** 80 adults and 20 children aged 6–12 for 30 days, **when** I budget 3,300 portions with 300 lost or reserved, **then** the ledger shows 2,820 required and 180 spare, enough for six additional adults **and** a seventh needs a source and changing a worker's occupation changes available work independently.
- **B.** **Given** the same workforce on a rocky slope, floodplain and dry pasture, **when** I compare crops, grazing, fish, gathering, hunting and timber, **then** bare rock yields no ordinary crop and trial orchards mature in four years **and** a break follows three cereal seasons and tenure, seed, fodder, tools, recovery and spoilage remain distinct.
- **C.** **Given** pooled supplies and separately retained wages, **when** I change a reserve, tax or loss rate, **then** the household explanation shows the binding rule, unavailable stock and unfilled work **and** under-six consumption uses 0.45 portions and legacy adult-months convert for comparison only, leaving the input intact.

## Tasks / Subtasks

- [x] A. The ledger shows 2,820 required and 180 spare, enough for six additional adults.
- [x] B. Bare rock yields no ordinary crop and trial orchards mature in four years.
- [x] C. The household explanation shows the binding rule, unavailable stock and unfilled work.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Reconciled 2,820 portions of demand, 180 spare, six additional adults and the seventh adult's shortage. Compared seasonal work, tenure, losses and wage pooling.

[Player guide](../../SETTLEMENT-TRIALS.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Settlements/)
- [Client](../../clients/godot/SettlementView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/SettlementChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 5 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
