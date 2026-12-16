# Epic 2 verification · Shape a working valley

Run on 15 December 2026 with the existing .NET 10 projects, Node and Godot 4.8 .NET in headless mode. Follow the [player walkthrough](../../VALLEY.md) to repeat the journey. The [acceptance criteria](../planning-artifacts/epics.md#epic-2-shape-a-working-valley) use the physical survey before historical simulation.

## Reproduce

Run these commands from the project root with GODOT_DIR pointing to the extracted 4.8 .NET editor directory. The native script creates a unique temporary folder for each run. No existing game or survey save is a write target.

```powershell
node --test --test-reporter=spec
node prepare.js --verify _bmad-output/worlds/5062-rift.json
node prepare.js --verify _bmad-output/worlds/5062-basin.json
& .\tools\check-native.ps1
```

For a focused check, run `dotnet run --project tools/PlainChecks -c Release`, then repeat with `ValleyChecks` and `BoatChecks`. The client journey uses `--valley-smoke` and an empty temporary directory supplied by the script.

## What passed

| Story | Executed evidence |
| --- | --- |
| [2.1](2-1-find-a-plain-upstream-of-a-landing.md) A | Rift 1/5062/-16.33250803/-139.69979153 returned 74 distinct plains. At 38531 the first result had 5.000 river km, 164 minutes and fit 100. Preferring low banks put 53531 first with 5.414 river km, 116 minutes and fit 95.86. The before and after hashes agreed. |
| 2.1 B | The synthetic ridge blocked a required walk. A pinned site retained the failure and exposed a connected alternative. Soft ranking, bends, a broken channel and depletion were checked separately. A 25 × 20 mask retained its cells on an edited variant. |
| [2.2](2-2-edit-a-watershed-around-a-locked-site.md) A | Both drafts locked 38531. Seed 42 regeneration changed 46 drainage edges. A −40 m stroke at saddle 37339, radius 500 m, changed two edges. All three supported radii matched numeric footprint predictions. The client inspected six layers, rejected an unsupported radius and matched a pointer target against cell entry. |
| 2.2 B | Lock movement, a stroke on the anchor and an uphill requirement from 37339 to 37340 failed with remedies. A cancelled trial retained the sibling and custom observations. Undo restored the previous result identity. Ctrl+Z on a preview published no file. |
| 2.2 C | Each independently created file regenerated its own parent, plan, result and catchment ledger. A changed checksum, lower access and an occupied destination were rejected. Extracting all 806 units at 37327 followed by the original limit and regeneration left zero. An explicit continuing floor restored three units. Stock-only changes retained flow, drainage direction and soil. |
| [2.3](2-3-verify-a-seasonal-boat-route.md) A | The prescribed 70 → 471 → 472 → 473 trial passed January through March including 0.70 m. April, reach 2, failed at 0.69 m. Editing the row to 0.70 m cleared it. Separate checks covered speed, obstructions, voyage order and unknown continuations. |
| 2.3 B | Removing either travel input blocked travel without changing physical suitability. Missing readings produced uncertainty. A rejected trace retained the previous route and readings. |

### Catchment reconciliation

In both versions the independent cell budget and the grouped outlet ledger agreed on **10,425,971 thousand m³/year** across **17,714 outlet groups**, including sea sinks. For each group the checks summed the original incoming boundary water and local runoff, verified downstream membership at each link, and matched the terminal flow plus storage change. Annual storage change is fixed at zero for this static equilibrium. No monthly depth, time-dependent storage or erosion history was inferred.

### Review and regression

Three independent reviews yielded five distinct fixes, all recorded in the story checklists. The corrections preserve the selected footprint, restore custom observations after cancellation, keep a valid route after a rejected trace, distinguish an older saved snapshot from the current draft, and give the player a way to release an unused lock. No deferred Epic 2 findings. The review used saved pre-edit sources and new files because the workspace has no Git history.

An earlier check also caught 1,749 unrelated drainage changes on unchanged terrain. Matching the generator's neighbour order fixed equal-grade ties. The stock-only regression now guards against recurrence.

- 98 original tests and both archived survey checks passed. All 602 original baseline files matched their SHA-256 records.
- Both builds reported zero errors and warnings. The 12 cross-runtime checks, publication and crossing checks, all three valley executables and both scale checks passed.
- The Godot logs reached STRATA_SMOKE_OK, STRATA_TRANSFER_OK, STRATA_CROSSING_OK and STRATA_VALLEY_OK. The valley run included both imports, a save during undo, Discovery concealment and an attempted lower-access open.

### Limits and assumptions

The workshop is available in World builder. A and B are independent edits of one shared, locked parent. Ring regeneration varies inland ground by up to 20 m at a distance of 2–6 km. Subcell brush coverage is a 50 m sampling estimate applied to 1 km mean heights. Rain, regional geology, incoming water and external exit levels remain fixed. Habitat and production are potential uses on unpopulated terrain. The original site candidates provide the comparison catchments.

Boat observations are session inputs. The prescribed season is a test case. Variants store the physical plan and checksums, without monthly voyage notes. These automated checks do not establish first-time player comprehension, live screen-reader behaviour or physical transfer to another PC. The earlier Epic 1 human checks remain separately tracked.
