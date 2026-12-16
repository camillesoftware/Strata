# Strata · Verification across all nine epics

16 December 2026, Bangkok · [Sprint status](sprint-status.yaml) · [Earlier measurements](history-verification.md) · [Acceptance criteria](../planning-artifacts/epics.md)

## What to open

Extract [Villages for Windows x64](https://github.com/camillesoftware/Strata/releases/download/strata-2026-12-16/Strata-Villages-Windows-x64.zip) and open Windows/Strata.exe. The default is stationary world inspection. **Villages · Edrin** opens [Heatherwood](../../releases/Strata-Villages/Heatherwood.png). Choose Year 185 and **Next building with records** for the [council register](../../releases/Strata-Villages/Repository.png). The two examples are independent runs on the same seed. They do not follow the player's live planet. The optional resident setup uses `.\Strata.exe -- --resident`.

The release contains 209 files, 76,317,701 compressed bytes. All extracted files matched their source SHA-256 hashes. The extracted executable completed the same headless history journey as the [staged build](../../releases/Strata-Villages/export-smoke.log). Existing releases, user saves and running sessions were left in place.

## Evidence by epic

| Epic | Result and scope |
| --- | --- |
| 1 · Land | The earlier five cold processes took a median 1,157 ms to prepare terrain. In this pass 100 loaded inspections measured 12.091 ms p95 through the rendered frame. Keyboard and layout tests passed. [Live assistive checks remain open](1-1-verification.md). Three survey imports passed locally, including the ocean with no possible settlement. |
| 2 · Valley | Plain, locked watershed, seasonal boating and native valley journeys passed. The three previously accepted stories stay closed. |
| 3 · Nature | The monthly inspector reconstructs the vegetation through the selected date. In [100 paired cells](../../BOTANY.md), reducing rainfall to 15% changed the leading plant in 70 cases after ten years. The separate botany suite passed 857 assertions for 180 profiles, including seven crop regressions. |
| 4 · Founders | 26 assertions passed. The sample grew from 48 people at human year 21 to 108 at year 26. The existing standing wood calculation drives the handoff. The new vegetation readout is observational. |
| 5 · Settlement | 443 assertions passed, including 60 changes of control. [Concealed field and water studies](../../SETTLEMENT-TRIALS.md) collect physical citations, predictions and actual outcomes without changing the market. The automated client retained a wrong answer. No human recognition score is inferred. |
| 6 · Knowledge | [Annual admissions](../../TEACHING.md) brought pooled city master prevalence from the reproduced 0.704% control to 0.931%. Independent seeds gave 0.952% in cities and 0.304% in villages. Settlements of 275 and 299 exceeded 1/300 individually. These are controlled school samples. |
| 7 · History | The 32-day fork first diverged on day 3 with one receipt. The native viewer offers surviving records from both Edrin examples. The [browser archive](../../ARCHIVE.md) also offers regional and period-based illustrations. Paintings and reliefs interpret written evidence and add no historical facts or inventory. |
| 8 · Lives | 890 logic assertions covered 48 paired scenarios. The exported client passed the 200% muted keyboard route with reduced motion and high contrast. The [rendered trial](../../releases/Strata-Villages/render.log) met the 60 fps and 16.7 ms limits over 600 seconds with 89.93 fps and 11.25 ms p95. It used an automated offscreen 1080p development build before final viewer and keyboard adjustments. [Human study instructions and scoring](../../LIVES.md) remain separate. |
| 9 · Scale | All five layers and three physical surveys passed local import after extraction. [Six regional histories](../../tools/ScaleChecks/LONG-HISTORY.md) used 1,727 local natural histories across three seeds and two sizes. Three actual writer interruptions, including one during publication, recovered in 429.9–440.5 ms with matching continuation. Peak working set was 370,917,376 bytes in the aggregate generation experiment. Individual simulation at national scale remains unverified. |

The independent stopwatch trial wrote exactly one year-1 checkpoint after 900.194 real seconds without advancing the simulation. Reopening preserved the state. The five-year and manual pause triggers were exercised separately.

## What remains open

Of 31 stories, 3 are accepted, 23 await review and 5 remain in progress. Epic 2 retains its prior acceptance. Review indicates implementation and local evidence. It does not certify human usability or full-scale release readiness.

- 1.1 needs live assistive output, contrast and language checks across the layout thresholds.
- 1.2 and 9.1 need independent offline imports on another PC.
- 8.3 needs five first-time players and five different replay participants. First attempts must meet the separate crossing, supplier and recovery targets.
- 9.3 needs an independent import and evidence for the intended full-scale workload. The measured model uses regional groups.

## Reproduce the checks

Run `node --test *.test.js` with the root filenames expanded and `node --test tools/score-playtest.test.js`. All 102 root checks and both scorer tests passed. The scorer fixtures are synthetic. Set GODOT_DIR to the Windows Godot 4.8 .NET editor directory and run `tools/check-native.ps1`. Both builds reported zero warnings and errors. The 12 parity tests, archive regeneration check, simulation suites, both scale sizes and all five headless client journeys passed. For the ten-minute rendered trial use the resident guide above.

The separate [world kit](../../releases/Strata-World-Transfer-2026-12-16.zip) includes verify-offline.ps1 and requires .NET 10. The [history kit](../../releases/Strata-History-Transfer-2026-12-16.zip) has its own [transfer instructions](../../tools/ScaleChecks/TRANSFER.md). Each was extracted to a clean folder on the original computer. For independent verification preserve the folder structure, run on a separate offline Windows PC and retain its host, digest, timing and failure report.

| ZIP | SHA-256 |
| --- | --- |
| Villages | `44CFBA5DE6AC1D2CBA44C331E783EBBFBCBA2303E88111243ABA57876C623A35` |
| World transfer | `71DE46DF29EC4EF04895B0847553D806C3F530CC8E7B204AE7257C6F4C2A88F7` |
| History transfer | `3559CE1222A544176720FBDB5A79877827B1AAAD231922040B8662FECCC52E3A` |
