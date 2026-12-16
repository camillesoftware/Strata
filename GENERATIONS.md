# Generations

[Open the generator](generations.html) or choose **Generations** in the atlas. All calculation runs locally. No server, AI subscription or network connection is needed. The browser works from the project folder. Node.js is optional for the command line.

## Choose a ruleset

New browser histories use [Realms](REALMS.md) with food budgets, apprenticeship, regional schools, kingdoms, archives and vaults. Open **edrin-hamlets-185.json** for the [new settlement plans](SETTLEMENTS.md). For a longer offline simulation with two independent futures, see [Campaigns](CAMPAIGN.md). Use `--realms` on a fresh `generate.js` run to match the browser. The examples and measurements below use the earlier founding economy. Older saves retain that ruleset until **Enable realms from next year** is selected.

## Inspect the earlier completed world

1. Select **Open save** and choose **edrin-generations-355.json** from this folder. This is a complete year-end checkpoint of about 43 MB.
2. In Birchbank's storehouse, select **Tors**. He worked as a farmer and woodcutter, formed a household with Valla in year 80, created a preservation seal in year 92 and died in year 115. The seal still protects grain. Visit his relatives or select his address to see the house today.
3. Select a green roof to see workshop staff and December production. Gold roofs identify homes. The store has a red roof. Paths retain their first and last recorded years and accumulated passages.
4. In **Country census**, choose **Great wizards** and move the slider. It changes the historical statistics, age pyramid and job counts. The village plan, accounts and map remain at the current date. The chronicle shows up to 100 matching entries ending at **Through year**. **Find anyone** searches names, last households and IDs, including deceased people.
5. Save before experimenting. **Keep reference** captures a separate in-memory copy. Advance, restart on the same country, or open another save. **Swap histories** switches the active branch. Comparison uses the last common year and plots the reference in dashed gold. Save each branch separately before closing the tab or changing countries.

## Evidence from one run

The included Edrin save starts from the same geographical survey as the founding demo. Its country contains 28,000 km² and 55 villages. The first 25 years use the founding rules. In year 26 the country admits additional migrant families and begins a new census with 1,671 people. The older fixed-population market demo has a different starting census.

| Measurement | Result |
| --- | ---: |
| Years simulated under the new rules | 26–355 |
| Births / deaths during these years | 32,792 / 30,064 |
| Population at year 355 | 4,399 |
| Female / male | 2,147 / 2,252 |
| Under 15 / ages 15–65 / 66+ | 1,243 / 2,990 / 166 |
| Farmers / other working-age residents | 2,612 / 378 |
| Occupied homes | 861 |
| Recorded reuses of homes | 1,855 |
| Maximum living great wizards | 101 |
| Last year with a great wizard | 194 |
| Mages / great wizards in year 355 | 67 / 0 |
| Surviving storehouse seals | 18 |
| Unmet food rations / tool requests / untreated cases in year 355 | 0 / 36 / 183 |

These are results of a fictional frontier model. The country is sparsely settled. Job and population distributions have not been calibrated against a historical census. The same run reproduced the complete saved state on this machine. A timed simulation of the 330 years took about 70 seconds in Node.js with the survey already prepared. Runtime and memory vary with population, event history and hardware.

### Continuing after year 355

An extended test exhausted the last accessible ore during year 473. Recovery supplied some metal for a few more decades. In the first trial, year 625 had 2,114 unmet tool requests. Allowing existing smithies to make stone sets on sites with suitable rock reduced the year-625 count to 404. That second trial ended with 4,275 residents in 55 villages, no missing rations in the final year and 302 untreated cases. These two runs diverge once workshops substitute materials. The later numbers describe the combined consequences of that change.

The extended test was run in memory. To reproduce the current rules from the included checkpoint, use `node generate.js 625 --from edrin-generations-355.json`. Add an unused output filename after 625 to keep a second save.

## Controlled experiment

[Try the plant experiment](generations.html?experiment=plant). Two copies of the same year-30 boreal country run through year 60. One receives the medicinal plant at Southgrove in year 31. Geography, weather and history seeds are held fixed. The new crop supports gathering, reduces herb inputs per batch and can spread with delivered remedies or herbs. Nearby settlements still need access, staff, materials, money and transport.

| Year 60 | With plant | Without plant |
| --- | ---: | ---: |
| Villages with plant | 56 | 0 |
| Population | 2,442 | 1,960 |
| Remedies made | 2,704 | 0 |
| Untreated cases that year | 71 | 1,836 |

Cases count monthly incidents. A person can appear more than once. This region initially lacks the native herb habitat used by the model. Other countries can already have established remedy production.

## Generate and branch

**Run history** targets a calendar year. **Pause** stops at a year boundary. The browser yields between years. Use the command line for unattended runs because browsers can throttle background tabs. Saves contain people, family records, career changes, physical plans, road use, pending cargo, future events, inventories, resources and annual census rows. The terrain is regenerated from the seed and coordinates on load. A later census row alone cannot restore a past state. Preserve checkpoints for branches.

Run from the project directory. Output paths are create-only. The optional checkpoint interval is measured from the starting save. The first example produces intermediate files named like `my-world.json.year-75.json`.

```powershell
node generate.js 325 my-world.json --every 50
node generate.js 425 my-continuation.json --from my-world.json
node generate.js 380 fallrest-branch.json --from edrin-generations-355.json --config edrin-branch.json
node prepare.js 5030 5 boreal.json
node generate.js 60 southgrove-year-60.json --land boreal.json --config southgrove.json
```

The Fallrest example introduces a local source, a countrywide crop loss and a medicinal plant. Leave out the output path for a reporting-only run. Use a saved Generations file with **Open save**. The two small configuration files are command-line inputs.

### Settings and events

| Setting | Default | Effect |
| --- | ---: | --- |
| history | 31 | Family composition, traits, careers and life events from year 26. Changing it requires a restart. |
| weather | 61 | Country and village rainfall draws. |
| decline | 250 | Years to move from 100% creature density to the configured floor at a constant annual rate. |
| floor | 4 | Minimum global density as a percentage of the starting population. |
| dues | 20 | Percent of village treasuries pooled annually and returned in proportion to residents. Zero disables this redistribution. |

Changes apply to future years. Raising the floor above the current density raises the global supply on the next step. The levy is an explicit cooperative economy assumption. No coins are created. Travelling households carry a share of village cash and up to two rations per moving resident.

The CLI configuration accepts a `settings` object and an `events` array. Each event has a future `year`, a `kind` and an optional village `site` such as `cell-4822`. Site IDs are in the saved markets. In the viewer, choose villages by name.

- `drought` reduces that year's crop yield by `strength` percent. Fishing and foraging are less sensitive to crop losses.
- `plague` applies a one-year fictional mortality shock of `strength` percent, optionally restricted by `sex` to `F` or `M`. This is a demographic game event with no transmission model.
- `crop` introduces the medicinal plant at one site. Seed-bearing deliveries can establish it at other occupied sites with gardens.
- `source` adds `strength` permanent local creature-density points up to a total of 100. It can support later exceptional practitioners.

## Simulation rules and limits

- Each year resolves life events, partnerships, migration, foster care where an adult is available, births, housing, maintenance and jobs. Then twelve monthly markets process deliveries, production, consumption and trade. Hunger and untreated illness affect subsequent mortality. Births depend on age, partners, spacing, crowding and shortage pressure. Known close relatives are excluded from pairing. The founding population's earlier ancestry is incomplete.
- Residents receive independent farm, craft, travel and magical aptitude draws. Work is assigned by local opportunity, aptitude and prior occupation. A worker's efficiency changes with experience and age. Children and older residents are counted separately. The single primary job model omits unpaid domestic work and secondary occupations. Village inventories and cash are communal.
- Workers need a physical workshop for processing trades. Construction consumes boards. Insufficient maintenance can close a workshop. Storage limits affect spoilage. Paths respect walls, gardens and existing lanes. The local plan has finite plots. Families may share an address when construction is too expensive or all plots are taken. Physical locations persist after residents die or move.
- Trade uses the [market rules](ECONOMY.md) with additional carriers and workshop capacity as villages grow. One food unit covers one adult for one month. Children consume less. Fishing and foraging become options on marginal land or in countries without accessible iron. Iron tools return to the recovery stream after 16 months. Four worn tools yield one ore-equivalent, requiring further processing. Countries missing iron or hardwood can use shorter-lived stone tools made from local stone and softwood. These return no metal. Stone availability is a site qualification, with no depletion model yet.
- When a country exhausts its last accessible mine, smiths can still use recovered iron. If iron runs out locally, smiths with suitable stone can use hardwood to make pairs of shorter-lived tools. A pair covers the same service interval as an iron tool. The market tracks stone sets through sales and shipping so that using them never returns metal. Open **Chronicle → World events** to find the first year after exhaustion.
- The magic supply is a density index. Training costs productive time. A declining local ceiling limits new levels while existing practitioners retain power. Level 12 counts as a mage and level 70 as a great wizard. A sufficiently gifted craftsperson can spend three boards and two tools to bind a unique preservation seal to a storehouse. A damaged store can lose the benefit. The original maker remains in the register after death.
- This version follows one connected country. It does not yet simulate foreign markets, city growth, political succession, individual magical creatures, mobile artifact ownership, dungeons or a playable future. The first 25 years still use the original geography-based randomness. Extreme scenarios can depopulate the country, and the current rules do not inject a rescue population. Full histories grow in memory and on disk with each generation.

Run `node --test *.test.js` to check the survey, settlement, village, market and multigeneration rules.
