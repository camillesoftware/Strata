# Strata

Strata is a world simulator and RPG prototype. Generate terrain, follow households through generations, and explore the villages their decisions shaped.

## Get started

- **Browser** — Download and extract the source or clone this repository. Open **index.html** in a browser. The atlas runs offline with no build step.
- **Windows x64** — Download [Strata Farmsteads](https://github.com/camillesoftware/Strata/releases/download/strata-2026-12-16/Strata-Farmsteads-Windows-x64.zip), extract the whole archive, and open `Windows\Strata.exe` inside the extracted folder. Choose **Random village**, enter seed **1**, then select **Generate**. Follow the Gray family at address 14 from year 1 to year 6. See the [farm valleys guide](FARM-VALLEYS.md) or [browse all Windows builds](https://github.com/camillesoftware/Strata/releases).
- **Development** — The C# simulation lives in [src](src), the Godot client in [clients/godot](clients/godot), and the checks and export scripts in [tools](tools). See [setup and checks](SURVEY.md#native-survey-client) for .NET 10 and Godot 4.8 .NET.

![Aldermead in year 160](releases/Strata-Farmsteads/Aldermead-160.png)

## Simulate generations

Open [Generations](generations.html), select **Open save**, choose **edrin-farms-185.json** and click **Farmland**. Compare crops, household holdings, failed harvests and trade. See the [farming guide](FARMING.md) and [Deerridge preview](farmland.png).

Open **[Generations](generations.html#plans)** and select **Compare plans** to browse different settlements. Choose **Open save → edrin-hamlets-185.json** to inspect the growing country. See [settlement layouts and historical sources](SETTLEMENTS.md) and the [six-plan preview](settlement-plans.png).

Under **Food & training**, expand **Compare settlements and find masters**. Select a name to follow a household, a teacher or a workshop. New browser histories use the [Realms rules](REALMS.md). For an unattended run, use the [resumable campaign runner](CAMPAIGN.md).

### Earlier baseline

Open [Generations](generations.html) to run a local history from year 26. Select **Open save** and choose **edrin-generations-355.json** for a completed 330-year example. In Birchbank, select **Tors** under the storehouse to see who made its preservation seal. Try **Find anyone** to follow related households or use **Through year** in the chronicle to read earlier records.

[Try the medicinal plant experiment](generations.html?experiment=plant) to compare two histories with identical starting conditions. Use **Swap histories** to explore each outcome. [Generation rules, settings, measurements and CLI](GENERATIONS.md) explain how to run, save and branch your own experiments. The earlier founding and fixed-population market scenarios remain available below.

## Inspect a country's economy

Open **[markets.html](markets.html)** for Edrin, or use **Economy** from a territory in the atlas to try its geography. This is a separate scenario that starts with the year-25 history and adds settlers to previously empty locations. The original timeline and terrain remain available.

The viewer opens in year 27, month 12. Select a village or a row in the inventory to see that good's production, stock and trade. **Village plan** shows where the worker lives. For example, choose **Fallrest** and **Remedies** to find Leas in household Ochre-4. Use **Trades → All producers of selected good** to find other apothecaries. Try **Iron mines closed** or **No trade** to compare outcomes in the same month.

See [Economy rules and saves](ECONOMY.md) for assumptions, units, scenario comparisons and headless replay. The [month-24 example](edrin-market-24.json) includes cargo in transit.

## Follow the first settlers

Choose **First settlers demo** on seed **5062**. The atlas opens the Edrin rift in year 25. Move the slider to year 1, then follow Westbank through years 5 and 6. Select a settlement to see its residents and food ledger. Click a chronicle entry below the map to inspect that year. **Save year** downloads the people, settlements and events up to the displayed year. The original terrain stays separate.

For another area, select a point on the map, open **Territory** and choose **History**. History is available where the survey found connected starting sites. **Sites & paths** shows the original opportunities. **History** shows only places already founded and journeys already made.

### Inspect a village and its roads

Select **Westbank** in **History**, then choose **Village plan**. Scrub between years 1, 5, 6 and 25. Click a building or foundation for the household, dimensions and dates. Click a lane for its first and last years of use. The arrow keys cycle through buildings with the map focused. Press Escape to return to the territory. Bookmarks retain the plan view.

The village grid covers 144 × 72 m with 2 m cells. Every founding household gets a home. Some larger farm holdings have a separate barn. The first settlers can build these structures within the founding year without an explicit material charge. Door locations, gardens and paths persist. The local routing model avoids buildings and garden fences and favors existing alignments. Field and water labels mark exits toward the corresponding survey cells. Distances beyond the local plan remain at the regional scale.

Neighboring settlements use surveyed corridors for migrations and visits. The simulation estimates visit counts from adult population and walking time. Repeated use makes travel faster. A disused alignment fades but remains in the save with a small travel advantage. A road represents sustained traffic, without engineered paving. There is no automatic date at which all tracks disappear. Local traffic is estimated from household size and destination. Later occupants can repair old plots. Decay rates and traffic thresholds are adjustable game assumptions.

The [year-25 village save](edrin-villages-25.json) pairs with [edrin-rift.json](edrin-rift.json). The runner also reads the [original year-25 save](edrin-year-25.json) and reconstructs buildings and journeys from recorded events. To inspect the example or continue to year 30 in Node, run the following commands. The second command creates a new file.

```powershell
node history-run.js edrin-rift.json 25
node history-run.js edrin-rift.json 30 year-30.json edrin-villages-25.json
```

### Rules and limits

- Up to four groups arrive in successive years at connected sites near different edges. Each has two to eleven founding households, 90 days of food per person and a livelihood preference. The first entry camps and livelihood mix are scenario assumptions.
- Groups compare their camp with unoccupied sites one walking corridor away. They weigh local food, accessible construction materials, water distance, flooding and two score points per travel day. They have no knowledge of hidden deposits. Travel consumes one ration per person per day, assuming eight hours of walking.
- Annual harvests use working-age residents, terrain potential, establishment time and weather. Food spoils, people eat, and each settlement can store roughly one year of rations. Births, illness and hunger change the population. After repeated shortfalls, a group can move along an available corridor. Abandoned places keep their founding record.
- The atlas is a developer timeline. The current year and its events can be saved without later outcomes. The headless runner supports up to 50 years for short experiments. Only founding couples have children. Marriage between descendants, trade, building interiors, land changes, individual knowledge and playable interventions remain open. Do not extrapolate this population model across centuries.

## Compare two territories

1. Start with seed **5062**. Choose **Explore the rift valley** below the planet map. The atlas selects the suggested starting site in Edrin. The included [edrin-rift.json](edrin-rift.json) contains this territory.
2. Try **Rivers**, **Rainfall**, **Habitats**, **Resources** and **Sites & paths**. Click a candidate dot or choose a site in the menu. The cards below the map show its water, climate, soil, ground profile and nearest walking link. The gold dot marks the current selection. The star in the menu identifies the suggested start.
3. Choose **Jump to… → Sedimentary basin**. This keeps the same seed and scale while moving to a different part of the planet.
4. Return to **Planet** to pick any location. Click the map or use the arrow keys. Shift increases the step size. Enter opens the outlined area. At territory scale, Enter centers the view on the selection.

Bookmark the page to restore the current seed, level, layer, center and selection on this computer. Enter a whole seed from 0 to 4294967295 and press Enter to reproduce a planet. **New planet** chooses another seed.

**Save starting world** downloads the entire physical territory, including its recommended start, even when you inspect another site. **Export geology** downloads only the original, finer geological grid. The two files serve different purposes.

## Generation

`planet.js` is independent of the display. Each seed defines continental cores on a sphere, a set of plates and a second, older set of boundaries. The generator uses relative rotation at plate contacts to classify margins and synthesizes uplift, depressions, volcanic belts and remnants of old ranges. It estimates surface rock from cover, deformation and local variation. Planet names label the nearest modeled continental core. Land can join or break apart around a core.

All three views query the same geographic function. Switching scale samples it more densely. A territory can straddle a seam or a pole. The planet view stretches toward the poles, so the scale bar refers to the center. Local views preserve distance from the center.

| View | Approximate footprint | Sample spacing at center |
| --- | --- | --- |
| Planet | 40,030 × 20,015 km | 27.8 km |
| Region | 3,600 × 1,800 km | 2.5 km |
| Territory | 400 × 200 km | 278 m |

The geological grid contains 1440 × 720 cells in rows from the upper left. The geology inspector samples the exact point. The territory survey uses 400 × 200 cells of 1 km² each. Its inspector shows the corresponding cell after erosion. Coastal boundaries and rock exposures can differ at those two scales.

## Physical starting state

The territory model is a game approximation. It represents conditions before settlement. A candidate is a possible place to live. The dashed links represent walking opportunities. No buildings, roads, inhabitants, ownership or history have been generated.

- `watershed.js` samples an extra 64 km around every edge. Prevailing winds pick up moisture and lose it over high ground, with an additional 1,200 km of coarse upwind sampling. A limited pass cuts outlets, routes runoff, erodes channels, deposits silt and recomputes drainage. Lakes fill to their spill elevations. Water leaving the buffer is lost. Elevations at or below zero are treated as sea.
- `ecology.js` estimates soils, food production potential, wildlife habitat, groundwater, springs, flooding and deposits. The scores support comparison and require game balancing. A cave flag marks favorable limestone, without cave geometry.
- `territory.js` searches dry cells with fresh water within 2 km, then checks the contiguous 4 km neighborhood for food and materials. It retains up to 28 candidates at least 32 km apart. A walking-time search links neighboring candidates where terrain permits. Deep river crossings, cliffs, sea and lakes can isolate sites. There are no boats, constructed crossings or movement schedules.
- **Ready for history** means the survey found at least two viable sites with a walking connection. The best ranked connected candidate becomes the suggested start. Isolated and inhospitable maps remain inspectable. No minimum population or long-term viability has been proven.

Choose the territory before starting history. Re-centering creates a new simulation boundary and identity. The underlying geology is shared, but water, weather and downstream effects can change with the boundary. Use the saved snapshot throughout a history run. See [the data guide](HISTORY_INPUT.md) for units and how to load it.

## Headless checks

With Node.js installed, run these commands in the project folder.

```powershell
node survey.js 5062
node --test planet.test.js territory.test.js settlement.test.js village.test.js economy.test.js generations.test.js
node prepare.js --verify edrin-rift.json
node prepare.js 5062 9 basin.json
node prepare.js 5062 -16.33250803 -139.69979153 second-rift.json
```

The survey lists geology examples from the atlas in 1 km samples. The preparation tool accepts a seed and either a setting ID (5 for a rift valley, 9 for a sedimentary basin) or a latitude and longitude. It writes a new file only when a connected start exists. It never overwrites an existing file. Exit code 2 indicates no connected start. Verify prints a checksum and checks the physical and travel data.
