# Strata · History and resident verification

See the [16 December follow-up](epic-verification-2026-12-16.md) for the new annual census, rendered trial, village archive, transfer and recovery evidence. The earlier baseline below remains available for comparison.

15 December 2026 · [Player guide](../../HISTORY.md) · [Planned acceptance criteria](../planning-artifacts/epics.md) · [Sprint tracking](sprint-status.yaml)

## Scope and current decision

All 25 stories in Epics 3–9 have implementation records and executable work. Stories marked **review** have automated evidence for their scoped workflow. Stories marked **in-progress** have outstanding evidence or targets. The remaining epics are open. This is a working vertical slice with a representative reach, authored district and regional experiments. It is not evidence of a world-wide individual simulation at full fidelity.

## What ran

The [portable Windows x64 build](https://github.com/camillesoftware/Strata/releases/download/strata-2026-12-16/Strata-Windows-x64-2026-12-15.zip) passed its headless journey from a new export directory on this computer. The final exported executable ran the manual pause during a timed write, restored a natural season, adopted a founder and market, checked the workshop, fork and resident restart, and opened the same civilized world for a settlement trial. Its log ended with STRATA_HISTORY_OK. All 202 archive entries were read back. The ZIP is 75,483,889 bytes.

SHA-256 · `B37E84B29326FE72686C0CEBA212EE3621982523109FFFFFC46CFB36802A8D96`

Run `node --test --test-reporter=spec` and `tools/check-native.ps1` from the project root. Set GODOT_DIR to the extracted Windows .NET editor as described in [SURVEY.md](../../SURVEY.md). Build the independent console tools with .NET 10. The script creates a new temporary location and runs the client headlessly. The developer workspace has no Git baseline. Original assets were checked against their SHA-256 records.

| Gate | Local result |
| --- | --- |
| Original project | All 98 JS tests passed and both 5062 surveys verified. The 602 original files matched the baseline. |
| Shared runtime | 12 parity checks passed. The simulation and Godot builds reported no errors or warnings. Publication, crossing, valley, boat and region-scale checks passed. |
| Client | STRATA_SMOKE_OK, STRATA_TRANSFER_OK, STRATA_CROSSING_OK, STRATA_VALLEY_OK and STRATA_HISTORY_OK. |
| Natural time | Shared prefix through year 50 and 6,000 monthly accounts at year 500. Same committed state at three speeds. Ten weather configurations included 1,011 days using shorter flood intervals. The unsaved interval in the day-203 to day-360 trial was 157 days. |
| Founding | 26 assertions. The sample had 48 residents at human year 21 and 108 at human year 26. This outcome depends on the local trial. |
| Stewardship | 396 assertions, including 60 directed handoffs across five scopes, monthly balances, credit expiry and resumed cargo. |
| Teaching | 30 annual censuses across ten paired seeds. City prevalence was 20,261 / 2,880,000 observations, about 0.704%. This misses the 0.8–1.2% planning target. See [measurement limits](../../TEACHING.md). |
| History | The fork diverged at day 3. One interrupted shipment produced one receipt. An adopted collapsed room and destroyed register reach the district. The workshop death test removes the instructor from the current roster. |
| Resident | 846 logic assertions including 48 paired layout, season, palette and magic combinations. The Godot journey uses movement, captions and restart. A logic test cannot measure first-time comprehension. |
| Reuse | Round-tripped Physical, Natural, Civilized, Playable and Scenario recipes, blocked mismatched content and rules, verified independent use of the terrain, and opened an adopted settlement in the other game. |
| Detail and recovery | [Regional checks](../../DETAIL.md) exercised delivery under different review settings and three simulated interruptions. Restore timers cover opening and validation. The 15-minute trigger used an injected clock. |
| Paired outcomes | Ten pairs at years 25, 100 and 300. Seven of twenty ordinary arms ended empty. Empty and rejected cohorts were also exercised directly. See [timings and hardware](../../EXPERIMENTS.md). |

During review the natural model was changed to carry fractional erosion forward. A shift preserves both outlets and delays a group relying on the former crossing. A manual pause now stops the clock even during a timed save. Starting a new trial clears the previous monthly account. The resident handoff carries relevant sanctions, room and register changes, custody and elapsed branch days. Where an aggregate demographic loss has no named record, the snapshot removes recorded potter losses first and then applies a stable reverse roster order. This is a modelling assumption. It does not establish a historical cause for a named death.

## Remaining release evidence

- **Displayed interaction and accessibility.** The original cold-start median passed locally. Actual visible field latency, keyboard focus and a live Windows screen reader still need a displayed session. [Epic 1 timings](1-1-verification.md) remain available.
- **Human trials.** The old-field and concealed-stream exercises have programmatic checks. Record real observers separately, including incorrect answers. In [the resident protocol](../../LIVES.md), five new players must be scored separately on crossing and supplier comprehension, with at least four correct in each task. A different group of five must attempt interception and explanation, with at least three successes. No participants were invented.
- **Rendering.** The ten-minute, 1920 × 1080 district trial with at least 60 fps and p95 ≤16.7 ms needs a visible session. Headless execution supplies no rendered frame-rate result.
- **Portability.** A fresh Windows output directory on this computer is not a second offline PC. Transfer of all five layers and a clean-machine return to inspection still need a separate device.
- **Scale.** Six local measurements used seeds 5062–5064 at 28,000 and 240,000 km², with a single natural reach per country and 70 or 600 annual cohorts. The 410,853,376-byte peak and 1.955-second maximum apply only to this aggregate experiment. The 24 GB and 72-hour full-fidelity targets remain unverified. Three file-level interruption trials do not time full restarts of a second machine.

No live player assessment, machine-to-machine import or visible window was used to complete this pass.
