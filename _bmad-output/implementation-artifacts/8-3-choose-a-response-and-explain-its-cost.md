---
baseline_commit: NO_VCS
---

# Story 8.3 · Choose a response and explain its cost

Status: in-progress

## Story

As a resident, I want fair choices under the same rules as everyone else so that my decisions carry consequences.

**Starts from** · 08.1 and 08.2  
**Requirements** · FR3, FR31, FR48, FR49, FR50, FR51, FR52, FR53, FR56, FR59, NFR5, NFR6, NFR12, UX-DR6, UX-DR9, UX-DR10, UX-DR11, UX-DR14, AR5

## Acceptance Criteria

- **A.** **Given** a permitted household role, **when** I change work, negotiate a contract or delegate a shipment, **then** 0–100 attributes, occupation practice, obligations, kin, trust from −100 to 100 and group standing affect opportunities under the same rules as NPCs **and** a denied redirect reveals no secret and an unrestricted creator edit requires a labelled fork.
- **B.** **Given** strength 50 on a clear 5 km path, **when** I compare 16 kg, 17 kg and more than 20 kg, **then** the first trip takes 75 game minutes at 4 km/h, the second 100 minutes at 3 km/h and the third requires help, transport or another trip **and** time is quoted before commitment, reading pauses and interruption charges only elapsed time once.
- **C.** **Given** tracked equipment or unique goods, **when** I wear, repair, sell, give, steal, salvage or destroy them, **then** each action updates condition, custody and evidence for the original item **and** review shows significant transaction costs before confirmation and failed actions cannot mint replacements.
- **D.** **Given** a contested claim, **when** I try payment, negotiation, refusal, flight and abstract resolution separately, **then** contest score equals skill plus 5 per supporting witness capped at 15 plus 10 for a recognized claim minus fatigue from 0 to 20 **and** the higher score wins, ties keep possession and cost both time, and injury, debt, exclusion or detention persist without leaking private scores.
- **E.** **Given** an optional deadline, failed race or death, **when** I reach the ending, **then** success requires both recovery and explanation and death closes the resident's run by default **and** only authorized spectating, succession, restart or branching remain and the free sandbox has no mandatory end.
- **F.** **Given** five first-time players and five different replay participants, **when** I measure NFR12 without developer overlays, **then** at least four in the first group explain a crossing and separately at least four trace a supplier, with at least three in the second recovering the item and explaining the changed delivery without an arrow **and** the report records attempts, failures, first-clue time, failed approaches and alternative explanations.

## Tasks / Subtasks

- [x] A. 0–100 attributes, occupation practice, obligations, kin, trust from −100 to 100 and group standing affect opportunities under the same rules as NPCs.
- [x] B. The first trip takes 75 game minutes at 4 km/h, the second 100 minutes at 3 km/h and the third requires help, transport or another trip.
- [x] C. Each action updates condition, custody and evidence for the original item.
- [x] D. Contest score equals skill plus 5 per supporting witness capped at 15 plus 10 for a recognized claim minus fatigue from 0 to 20.
- [x] E. Success requires both recovery and explanation and death closes the resident's run by default.
- [ ] F. At least four in the first group explain a crossing and separately at least four trace a supplier, with at least three in the second recovering the item and explaining the changed delivery without an arrow.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Checked authority, trip costs, custody, contested claims and endings. Human crossing, supplier and intervention comprehension still require two independent groups.

[Player guide](../../LIVES.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Lives/)
- [Client](../../clients/godot/LivesView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/LifeChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 8 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Outstanding acceptance evidence remains listed above.
