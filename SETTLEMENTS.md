# How settlements take shape

To explore individual buildings, open the [medieval building atlas](medieval-buildings.html) or read the [research guide](MEDIEVAL-BUILDINGS.md). The examples distinguish residents, workers and visitors and show how older uses leave traces.

Open [Generations](generations.html#plans) and select **Compare plans**. The first page shows different layouts at the same scale. Click any plan to inspect it. Use **District** where available to visit a separate group of farms or a later urban extension.

The [six-plan preview](settlement-plans.png) shows year 26. Try Fallrest for two widely spaced homes, Oakbank for separate farmyards, Heatherhill for a street with long rear gardens, and Heatherwood for an open green.

To inspect the results of growth, use **Open save** and select **edrin-hamlets-185.json**. Southwick has three occupied homes including a longhouse with a barn. Northwater has an outlying northern hamlet. Brightstead built a granary. Heathergrove has 48 occupied homes in the original plan alone. Building records, residents and worn paths are selectable.

## What the archaeology tells us

These examples from medieval England and Ireland show the range of arrangements a game can draw on. Each excavation or survey records a particular local history. The examples give no universal frequency for each layout.

| Evidence | Design implication |
| --- | --- |
| [Hound Tor, Devon](https://historicengland.org.uk/listing/the-list/list-entry/1016255). The hamlet included four longhouses. A separate farmstead to its north-northwest had a longhouse, barn and corn drier. One hamlet longhouse later became a barn. | Keep a few buildings together and leave space for a separate holding, including a larger house and farm buildings. |
| [Low Buston, Northumberland](https://historicengland.org.uk/listing/the-list/list-entry/1006502). Earthworks show a sunken village street, rectangular house foundations about 8–9 metres long, and plots behind. | Line homes up with a lane and put gardens behind them. |
| [South Middleton, Northumberland](https://historicengland.org.uk/listing/the-list/list-entry/1017738). Two rows faced a green. Long garden plots lay behind the holdings, and traces of an earlier row survived. | Reserve common open ground and retain old plots when the settlement grows. |
| [Wharram Percy, Yorkshire](https://www.english-heritage.org.uk/visit/places/wharram-percy-deserted-medieval-village/history/). One phase had 30 occupied houses. The [site description](https://www.english-heritage.org.uk/visit/places/wharram-percy-deserted-medieval-village/history/description) reports about 40 peasant house foundations across the site, two manors and outbuildings. | Distinguish inhabited homes at a particular date from all surviving foundations. |
| [Newtown Jerpoint, County Kilkenny](https://www.archaeology.ie/sites/default/files/media/publications/irish-field-monuments.pdf#page=21). The Irish National Monuments Service illustrates streets and surviving plot boundaries in a deserted medieval town. | Preserve streets and boundaries after residents leave. |
| [Harmondsworth Barn](https://www.english-heritage.org.uk/visit/places/harmondsworth-barn/history/). Estate records distinguish a large barn, a much smaller tithe barn and grain storage after threshing. | Connect substantial storage to a farm, estate or economic purpose. A universal central warehouse was a modelling shortcut. |

## What the generator does

- Pioneer groups vary by livelihood. Growers bring 5–8 households, fishers 4–11, herders 4–9 and foragers 2–5. The later migration wave brings groups of 2–16 households. Food potential and available corridors influence the odds of a large group. The numbers are game assumptions.
- The founding pattern depends on the group, terrain, pasture and seed. The site’s water and field directions help orient rows or separate farms. The six starting forms are small hamlets, scattered farms, croft rows, clustered yards, village greens and cross lanes. A plan keeps its original designation after growth. Current population and occupied houses are counted separately.
- Houses face the local lane, common or yard. A garden can extend behind the house if the land is clear. Larger detached holdings can have a barn linked to a particular house plot. The model does not assign a social title such as lord to someone solely because their house is large.
- The lane network connects doors and exits to nearby branches. Journeys from homes to water and fields wear the intervening edges. Traffic opens regional links. A surveyed opportunity alone does not count as a constructed road. Later construction respects saved paths, old foundations, gardens and greens.
- Under Realms, a family that outgrows a farm group can occupy a vacancy, move to a market, or finance an outlying group on an adjacent suitable cell. Opening the site costs four boards and a new home costs five. The first group and its outlying hamlets share a market. Infill remains possible if expansion runs out of land. Towns can also build additional wards.
- Food remains a single settlement account. Protection against spoilage comes from household storage, the condition of homes and farm buildings, and later investments. An active market with surplus production, stored food and spare boards can spend six boards on a granary. A preservation seal attaches to a specific building. New wizard vaults use their maker’s house as their entrance.

All plans cover 144 × 72 metres on a two-metre grid. Distant fields and water are represented by exits. Adjacent hamlets appear as separate plans on the kilometre survey grid. Exact plot boundaries, founding distributions, storage amounts and expansion costs are design choices. The game does not yet simulate manorial land rights, tithe collection, or complete field systems.

## Reproduce the example

```powershell
node generate.js 185 my-hamlets.json --realms --config edrin-realms.json
node --test --test-reporter=spec *.test.js
```

In this run 54 of 55 market settlements were inhabited in year 185. Counting each inhabited core, ward and outlying hamlet separately gave 82 inhabited plans. Of those, 23 had one to four occupied homes, 17 had five to twelve and 42 had more than twelve. There were 14 barns and one granary. These are simulation results.

Pre-existing saves such as **edrin-realms-185.json** keep their original buildings and addresses. Use the new save or start a fresh history for the new plans. Keep the original simulation code with any unfinished campaign that needs to resume under its existing rules.
