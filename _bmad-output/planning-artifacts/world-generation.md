---
project: Strata
module: gds
agent: gds-agent-game-designer
milestone: WG-01
status: baseline-verified
date: 2026-12-15
---

# Strata · Generate the physical world

**First player decision.** In Selection mode, where would I want to live, and what would be difficult there? In Discovery mode, where should I walk to find people? World builder lets the creator vary conditions and test both questions. The same simulation should support all three modes and future games.

**Scope.** Start from a planet seed, choose a region, inspect its geology, then survey local water, climate, terrain, soils and resources. Save a physical territory that can support different histories. A candidate site is empty ground. A walking corridor is only a possibility until people actually travel there.

## WG-01 · Verified with the existing generator

Open the [atlas](../../index.html) at seed 5062. Compare **Explore the rift valley** with **Jump to… → Sedimentary basin**. Inspect **Sites & paths**, **Rivers**, **Rainfall** and **Resources** before switching to history.

| Observed on 15 December 2026 | [Rift](../../index.html#5062/2/7/-16.33250803/-139.69979153/0.47625/0.4475) | [Sedimentary basin](../../index.html#5062/2/7/-28.91899411/52.13955291/0.63875/0.5375) |
| --- | --- | --- |
| Suggested square | 35790 | 43055 |
| Annual rainfall there | 1,428 mm | 296 mm |
| Soil there | Volcanic | Sandy |
| Local food potential out of 100 | 88 | 11 |
| Suggested opportunity | Minerals | Fishing |
| Candidate sites / possible routes | 28 / 52 | 28 / 57 |
| Saved terrain | [Rift JSON](../worlds/5062-rift.json) | [Basin JSON](../worlds/5062-basin.json) |

Both snapshots cover 400 × 200 km. A later history can select a connected country of approximately 28,000 km² inside a survey. The scores describe the land. They cannot guarantee survival. No history was advanced for this comparison.

**Evidence.** Both files passed the existing loader and runoff checks. The rift matched the bundled edrin-rift.json byte for byte. Both atlas links opened at the intended cells. All 14 planet and territory tests passed, including the 40-seed survey and an open-sea case.

## WG-02 · Shape a valley on a UK-sized map

**Design target.** Keep the large map procedurally generated while allowing the creator to specify local geography before history runs. The current snapshots demonstrate the smaller baseline only.

**Proposed test.** Mark a plain and request an upstream mineral deposit roughly 5 km away. Inspect the ground and trace the river downstream from the deposit area. It must reach the plain and continue to a plausible outlet. Two points close together on opposite sides of a watershed would fail this request. Check that the rock supports the deposit and that the plain has space above the frequently flooded banks. Verify seasonal depth and obstacles separately if a game requires river freight.

**Decision D · Three tools.** When a ridge separates the deposit from the plain, the creator chooses how to proceed.

| Tool | Mining valley example | Proposed check |
| --- | --- | --- |
| Search | Find another valley where the river already connects both places. | Confirm the saved terrain is unchanged. Report when no match exists. |
| Local regeneration | Keep the chosen plain and ask the generator to reshape the surrounding watershed. | Trace the new river past the deposit toward the plain and check the affected neighbouring drainage. |
| Direct editing | Lower a saddle in the ridge by hand. | Recalculate flow from the resulting slopes and show whether the river actually changes course. |

After either kind of edit, update affected water flow, erosion, soils and habitats wherever the consequences reach. A downstream change can extend beyond the selected area. The city, mine and trade route still depend on the simulation.

### Dynamic rivers · Decision C

Simulate river width, depth, flow direction, current and seasonal variation. Reassess flooding, crossings and boat passage as conditions change. Over longer periods, track erosion, sediment deposition and channel movement. Dams, irrigation and diversions can affect downstream water and sediment. Preserve the original landscape so two histories can diverge independently.

**Proposed test, pending implementation.** Start two histories from the same valley with identical weather and a working ore route. In one, divert water to upstream farms during the dry season. Compare water reaching the farms, flow at the shallowest downstream reach, days a loaded boat can pass and ore actually delivered. If a boat can no longer pass, check whether traders wait, lighten loads or take a land route. Verify that the original survey and the other history remain unchanged.

**Design default.** World builder accepts seasonal or year-round opening passage for a specified boat. The river can subsequently change. The [GDD](<gdds/gdd-rpg game-2026-12-15/gdd.md>) supplies a trial draft, clearance and duration.

### Configurable natural history · Decision C

Before human settlement, expose duration, initial biodiversity, climate variation, natural disasters and, where relevant, magical creature abundance.

**Proposed test, pending implementation.** Start from one uninhabited valley. Compare the initial state with the same valley after a short interval and after a longer interval. Keep the weather and disturbance sequence identical over the shared years. Introduce a wildfire in a separate copy to isolate its effects. Compare forest age, wildlife distribution, soil and available food on arrival day. Check that no human structures or activity appear before settlers enter.

### Scenario comparisons · Decision D

There is no required age of magic. Creators can turn magic off, choose a steady source or combine natural decline, human exploitation and environmental effects. Only a scenario using long-term decline needs a schedule.

**Proposed experiments, pending implementation.** Keep a common starting valley and founding population. Use matching weather sequences across each comparison, then repeat with other seeds.

1. Hold resources fixed. Compare no magic, a constant source and declining supply. Check that mundane production and institutions can operate without magic. In the other runs, distinguish the supply available from who gains access to it. Trace any loss of exceptional power to its causes.
2. Keep magic off. Compare plentiful and scarce accessible ore, each with high and low agricultural potential. Measure actual food surplus, time available for specialist work, experiments people could afford and discoveries that survived their inventors. Trace the effect of imports where local supplies are scarce.

A failed harvest, exported ore or an invention lost with its inventor can explain why apparently favourable conditions led to little progress. Each comparison asks what happened and why. No test requires a scientific revolution or an end to magic.

### Dynamic ecosystems · Decision C

**Proposed test, pending implementation.** Save a wooded valley before settlement. Replay the same weather with no clearing or hunting, with hunting alone, with clearing for farms alone and with both. Track forest age, timber removed, soil fertility, prey and predator populations, migration and food delivered to households. Separate animals that leave from animals that die. Check that each cleared patch loses its former tree cover and that harvested timber enters stocks only once.

Later, stop hunting and abandon the fields. Compare recovery across the runs. A seed source, neighbouring habitat and depleted soil may matter for decades. Record whether a player can distinguish an old field from an untouched clearing using visible evidence.

### Knowledge transmission · Decision C

**Proposed test for the later human simulation.** Start with a potter who can reliably produce a distinctive glaze. In one history an apprentice learns to reproduce it. In another, the potter dies before teaching anyone and leaves no instructions. Keep the kiln, materials and old jars available in both histories.

After the potter dies, trace the next locally produced glazed jar to a capable maker. An imported jar or an old jar sold from stock does not count. In the second history, any return of the craft should have a traceable explanation such as a visiting teacher or a new discovery.

### Founding groups · Decision D

Allow separate arrival dates, origins, households, age and sex distributions, resources, practical knowledge, languages and institutions. Combine an existing coastal settlement, mobile foragers and later farmers in one valley. Let the creator pin an individual practitioner and generate the rest of the roster. Record departures, transport losses and arrival conditions. Verify teaching and trade across the groups without synchronizing their knowledge.

### Settlement check

**Proposed player test.** Hide settlement markers. Starting beside a small stream, ask a traveller where they expect to find people and why. First inspect the river's course, banks and usable land. Then compare the prediction with a separately simulated settlement history. Record the first evidence of habitation, whether anyone still lives there and what sustains them. Keep an empty stretch as evidence when a valley proves uninhabitable.

**Decision B.** Settlement is emergent. Even a favourable valley can remain empty. Discovery preserves uninhabited starts. The local geography request creates neither a mine nor a city.

### Earlier crossing check

Can a player trust a crossing seen from the planet map? Sampling seed 5062 at widths of 720 and 1,440 showed several independent large landmasses at both resolutions. One apparent connection changed at the finer scale. The comparison used above-sea-level samples joined along edges, with longitude wrapping. It does not establish whether the link is passable.

**Proposed decision.** Use the planet map for orientation. Use the saved local terrain and its walking graph for actual travel. Before adding more simulation systems, identify one disputed crossing and check whether the atlas makes that distinction clear. A player should be able to tell that a connection is uncertain before committing to the area.

**Stop condition.** One confirmed route and one blocked route whose outcomes can be explained from the local map. Keep the same save identity when inspecting an area. Recentring creates a different survey. Defer any engine migration, historical expansion or new economic features during this check.

## Continue with BMAD

In Codex, open this workspace and invoke `$gds-agent-game-designer` with `WG`. The [project handoff](../../docs/strata.md) loads through the [designer customization](../../_bmad/custom/gds-agent-game-designer.toml). Apply the delegated preference for deep configuration. The [development epics](<gdds/gdd-rpg game-2026-12-15/epics.md>) give the sequence, beginning with E01. Separate tested observations from design intentions.

Run these checks from the workspace root.

```powershell
node prepare.js --verify _bmad-output/worlds/5062-rift.json
node prepare.js --verify _bmad-output/worlds/5062-basin.json
node --test planet.test.js territory.test.js
```
