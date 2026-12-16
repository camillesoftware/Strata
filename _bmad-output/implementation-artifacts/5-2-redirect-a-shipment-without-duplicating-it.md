---
baseline_commit: NO_VCS
---

# Story 5.2 · Redirect a shipment without duplicating it

Status: review

## Story

As a carrier's authorized dispatcher, I want to move between delegation and direct orders so that I can intervene once and hand work back.

**Starts from** · 05.1  
**Requirements** · FR2, FR14, FR22, FR24, FR31, FR36, FR37, FR45, FR46, FR55, NFR3, NFR4, NFR5, UX-DR4, UX-DR6, UX-DR7, UX-DR8, UX-DR10, AR3, AR4, AR5

## Acceptance Criteria

- **A.** **Given** the same harvest and ore-for-food route run twice on Automatic, **when** I set only one household's reserve to 30 days under Policy, **then** the untouched runs need no prompts and match **and** the proposed sale or refusal explains usable stock, protected days and the next review without changing other households.
- **B.** **Given** a matched irrigation diversion in a separate copy, **when** I inspect the lost passage days, **then** the comparison links water reaching farms and downstream users to harvest, stock and delayed freight **and** the carrier compares lighter load, storage, wait, reroute and cancellation using offers, wages, food, time, tolls and losses.
- **C.** **Given** a debt request in Assisted, **when** I reload pending approvals and test Wait, Decline and Delegate at expiry, **then** Wait holds the decision, Decline closes it and Delegate authorizes one permitted decision **and** paused time costs nothing, changed prerequisites refresh the quote and a late duplicate cannot commit.
- **D.** **Given** one moving lot with a known custodian, **when** I take Direct routing control, redirect, save, reopen and return to Automatic, **then** the same carrier, cargo, paid costs, title, debt and surviving obligations continue once **and** obsolete destinations cannot execute and the one final disposition produces no duplicate payment.
- **E.** **Given** each ordered pair of distinct modes across task, person, household, institution and region, **when** I preview, cancel and then commit a permitted transfer at its recorded boundary, **then** all 12 directions work per scope, preserving selection and showing the next owner and time **and** mixed selections retain exceptions by default and current work finishes or incurs its stated cancellation cost exactly once.
- **F.** **Given** a stale revision, denied actor or stranded load, **when** I try to commit the previous order, **then** the current controller retains responsibility and no new goods appear **and** a safe reason is shown and balances expose any creditor loss, including under barter, credit and controlled prices.
- **G.** **Given** a shipment paid on dispatch crossing a scenario boundary, **when** I delay delivery past the monthly close, **then** external trade, title, custody, payment, debt and eventual receipt each have dated counterparts **and** a failed delivery leaves a loss or claim instead of a replacement lot.
- **H.** **Given** overlapping regional and household policies, **when** I expand a mixed selection, preserve narrower exceptions, change one eligible task and hand it back, **then** the review names excluded rows, inherited rules, displaced orders and the effective time **and** the receipt restores the prior selection and speed on explicit resume unless another stop remains.

## Tasks / Subtasks

- [x] A. The untouched runs need no prompts and match.
- [x] B. The comparison links water reaching farms and downstream users to harvest, stock and delayed freight.
- [x] C. Wait holds the decision, Decline closes it and Delegate authorizes one permitted decision.
- [x] D. The same carrier, cargo, paid costs, title, debt and surviving obligations continue once.
- [x] E. All 12 directions work per scope, preserving selection and showing the next owner and time.
- [x] F. The current controller retains responsibility and no new goods appear.
- [x] G. External trade, title, custody, payment, debt and eventual receipt each have dated counterparts.
- [x] H. The review names excluded rows, inherited rules, displaced orders and the effective time.
- [x] Exercise the player-facing workflow, verify replay or provenance and report unmet conditions.

## Dev Notes

Use independent .NET simulation code, a keyboard-operable Godot client and reproducible offline checks. Preserve existing sources and saved worlds. Derive outcomes from the prior phase and distinguish declared scenario inputs from recorded observations.

### References

[Backlog](../planning-artifacts/epics.md) · [Architecture](../game-architecture.md) · [Project context](../project-context.md) · [Experience](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>)

## Dev Agent Record

### Agent Model Used

Codex

### Verification and completion notes

Exercised 60 ordered control transfers, interruptions, policy inheritance, approval expiry and 12 monthly closes under three payment modes.

[Player guide](../../SETTLEMENT-TRIALS.md) · [Verification and remaining work](history-verification.md)

### File list

- [Simulation](../../src/Strata.Simulation/Settlements/)
- [Client](../../clients/godot/SettlementView.cs) and [chapter handoffs](../../clients/godot/HistoryView.cs)
- [Executable checks](../../tools/SettlementChecks/Program.cs) and [Godot journey](../../clients/godot/HistoryChecks.cs)
- [Shared contracts](../../src/Strata.Contracts/HistoryInputs.cs) and [native test script](../../tools/check-native.ps1)

### Change Log

- 2026-12-15 · Prepared from the Epic 5 acceptance criteria.
- 2026-12-15 · Implemented the native workflow and executed automated checks. Submitted for review.
