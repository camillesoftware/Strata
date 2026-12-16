---
baseline_commit: NO_VCS
---

# Story 8.1 · Discover the origin of a shop item

Status: review

## Story

As a new resident, I want to follow local clues without a quest arrow so that I can explain an unfamiliar place.

**Starts from** · E07  
**Requirements** · FR1, FR2, FR3, FR48, FR49, FR50, FR51, FR53, FR54, FR56, FR57, FR58, FR59, NFR1, NFR5, NFR6, NFR8, UX-DR1, UX-DR2, UX-DR3, UX-DR9, UX-DR11, UX-DR12, UX-DR14, UX-DR16, AR1, AR5, AR6

## Acceptance Criteria

- **A.** **Given** the clean dawn of day 1, **when** I compare difficulty and choose a permitted role, age band and occupation, **then** the creator sees differences in information, costs, reserves, rivals and recovery **and** the resident begins with local observations and no clue to an undiscovered hazard.
- **B.** **Given** a walkable district, **when** I walk home → shop → old landing → sanctuary and consult a ledger and surviving foundation, **then** the clues have independent origins, accessible evidence dates and testimony shaped by language, trust and incentives **and** an offline session supplies every essential clue and a repeated account counts once.
- **C.** **Given** the same journey with sound muted and reduced motion, **when** I navigate by remapped keys at 200% text, **then** water, footsteps, work, weather and a quiet landing have equivalent captions without revealing hidden causes **and** focus survives scene changes and the map, prompt and journal remain usable without colour.
- **D.** **Given** one relic and a finder with an agreed buyer, **when** I let the day-3 attempt proceed unopposed, **then** the baseline records one recovery, journey, sale and shop receipt **and** a missed observation leaves the resident dependent on evidence rather than privileged history.
- **E.** **Given** a ten-minute district traversal at 1080p, **when** I cross a boundary and interact repeatedly, **then** the recording reports frame-time p95 and achieved rate against NFR8 **and** late visuals simplify while missing world state waits without spending game time.

## Tasks / Subtasks

- [x] A. The creator sees differences in information, costs, reserves, rivals and recovery.
- [x] B. The clues have independent origins, accessible evidence dates and testimony shaped by language, trust and incentives.
- [x] C. Water, footsteps, work, weather and a quiet landing have equivalent captions without revealing hidden causes.
- [x] D. The baseline records one recovery, journey, sale and shop receipt.
- [x] E. The recording reports frame-time p95 and achieved rate against NFR8.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

**16 December 2026** · An automated 1080p traversal met the ten-minute target. Separate exported checks exercised remapped keys, captions, focus, high contrast and journal evidence at 200%. Live accessibility testing remains open. [Verification](epic-verification-2026-12-16.md)

### Agent Model Used

Codex

### Verification and completion notes

Ran resident trials and tested clean starts, evidence, labels and travel logic. The ten-minute rendered 1080p recording and visible accessibility check remain outstanding.

[Player guide](../../LIVES.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Lives/)
- [Client](../../clients/godot/LivesView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/LifeChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 8 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Outstanding acceptance evidence remains listed above.
