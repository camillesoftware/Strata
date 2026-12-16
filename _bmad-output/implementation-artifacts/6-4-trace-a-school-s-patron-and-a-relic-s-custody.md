---
baseline_commit: NO_VCS
---

# Story 6.4 · Trace a school's patron and a relic's custody

Status: review

## Story

As a historian, I want to follow authority and resources so that I can explain a change in teaching or succession.

**Starts from** · 06.2 and 06.3  
**Requirements** · FR25, FR30, FR31, FR41, NFR4, NFR5, UX-DR4, UX-DR6, AR5

## Acceptance Criteria

- **A.** **Given** a family sponsoring a pupil or guild, **when** I check funds, site, upkeep, teacher, food, language and rights, **then** only supported places open and a resident can sponsor only within authority **and** a lost shipment triggers a recorded staffing review and missed lessons.
- **B.** **Given** a disputed succession, **when** alliances or a supply chain change, **then** support, obligations, legitimacy and authority explain changed access, including group splits or mergers **and** an unfunded promise cannot sustain an institution.
- **C.** **Given** a crafted relic, **when** I trace storage through abandonment, **then** maker, effect, cost, owner, custodian, location and last evidence remain linked **and** a gap in evidence cannot invent a later owner.

## Tasks / Subtasks

- [x] A. Only supported places open and a resident can sponsor only within authority.
- [x] B. Support, obligations, legitimacy and authority explain changed access, including group splits or mergers.
- [x] C. Maker, effect, cost, owner, custodian, location and last evidence remain linked.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Tested funded instruction, interrupted supply, competing claims and custody gaps. A stored item stays unavailable at other sites.

[Player guide](../../TEACHING.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Teaching/)
- [Client](../../clients/godot/TeachingView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/TeachingChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 6 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
