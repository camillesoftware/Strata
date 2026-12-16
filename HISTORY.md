# Strata · From a valley to a playable life

The native Windows client now includes the history and resident workflows. The browser prototype and its saves remain separate. For the portable build, extract the entire Windows folder and launch **Strata.exe** beside its data folder and pack. No editor or connection is needed to play.

1. Select **World builder** under **Creation view** and choose **Generate land**. The default rift works for every chapter. Use **Play · one resident** for a fresh local investigation. For a custom history open **History and scenarios** above the atlas.
2. In **Nature**, expand **Run natural history**, choose the source and edit controls. A new trial starts at day zero. Run to a date, then choose **Use for arrivals**. If you skip this step, the default handoff uses 50 natural years on a wooded cell when available.
3. Choose **Founders**. Try pinning one potter in the first foraging household. Adopt a preview to carry its actual food and skills into **Settlements**. The second wave is due in scenario year 6.
4. In **Settlements**, advance two days and adopt the active market while its lot is moving. In **Teaching**, attempt a jar and decide where to store it. Only a jar with documented sanctuary custody can be recovered there.
5. In **Branches**, freeze a present. Keep a reference separate. Try a change on a fork, inspect the dated evidence and choose the active branch for play. **Play · one resident** opens a clean local life using the chosen starting facts.
6. Use **Reuse** for starting packages. **Experiments** compares regional detail, timed country recovery and ten paired cohorts. These trials stay separate from the adopted market.

An adopted result replaces the later in-memory drafts. Before changing the source, export any work you need. Reading a trial, ranking land or comparing two branches does not advance the resident clock. A terrain preview hides access to later chapters until you keep or cancel it.

| Where to look | What the workflow covers |
| --- | --- |
| [Survey](SURVEY.md), [packages](SURVEY-PACKAGES.md), [crossings](CROSSINGS.md), [valley](VALLEY.md) | Existing land, access, project boundaries and physical variants |
| [Natural history](NATURAL-HISTORY.md) | Natural dates, river shifts, fire, water and population accounts, checkpoint recovery |
| [Founders](FOUNDERS.md) | Household exceptions, prehistory, arrival and transit |
| [Settlement trials](SETTLEMENT-TRIALS.md) | Household budgets, freight, authority, buildings and observation trials |
| [Teaching](TEACHING.md) | Skill, work, sponsorship, supply rules and object custody |
| [Branches](BRANCHES.md) | Freeze, investigate, export, replay and fork |
| [Resident play](LIVES.md) | Controls and a spoiler-separated replay procedure |
| [Regional detail](DETAIL.md), [experiments](EXPERIMENTS.md) | Freight continuity, recovery, collapse, uncertainty and measured scale |
| [Verification](<_bmad-output/implementation-artifacts/history-verification.md>) | Current evidence, known limits and remaining player tests |

## Moving a world

Choose a layer, choose a destination folder and select **Export new world**. Use the resulting path under **Open .world file** on another matching installation. On a new installation generate a scratch survey in World builder to access **Reuse**, then **Inspect world**. Only **Use verified world** replaces the current session.

| Layer | What comes with it |
| --- | --- |
| Physical | Survey recipe, optional ordered valley edits, extent and digest. Resident and settlement starts regenerate the same measured ground. |
| Natural | Physical recipe plus the controls, state, committed natural day and replay digest. |
| Civilized | Natural history, founding settings and date, market, workshop and freight orders. Teaching and private branch histories stay separate. |
| Playable | A sanitized present for a resident start. The settlement game requires Physical or Civilized. |
| Scenario | A named copy of Valley survey, Two banks, Long history or Age of magic. The original preset remains available. |

All layers require the matching built-in content and deterministic rules. The compact file replays its geography on import. A version, content or terrain mismatch blocks activation. A new .world file never replaces the source. Existing .strata, .valley, .natural, branch and browser files retain their own readers.

**Compare copy** shows the original and edited names, seeds, years, rain and magic. **Restore preset** returns to the defaults. Preset sizes are target sizes for planning. A scenario applies its natural duration to the actual selected geography. Human and reference horizons describe the later experiment. Use the scale checks for matched 28,000 and 240,000 km² timing runs. Settlement imports keep magic off. A resident life retained from inside the district lasts for the current session. Export a present or private branch separately to preserve its starting history.

## Offline development

Use the existing SDK, editor and local NuGet sources described in [SURVEY.md](SURVEY.md). The full check is `tools/check-native.ps1`. The standalone check projects live under `tools`. The [Windows export script](tools/export-windows.ps1) takes the path to the matching Windows x86-64 .NET release template in `-Template`. Use `-RuntimePackages` to point at a local directory containing the SDK's matching Microsoft.NETCore.App, WindowsDesktop.App and AspNetCore.App win-x64 runtime packages. The script creates an isolated solution, runs the headless editor, and launches the exported build headlessly for verification. The output is a new directory named in the final log.
