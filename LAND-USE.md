# Strata · Where a village farms

Land-use study · 16 December 2026 · Edrin Explorer, seed 5062

[Inspect all 56 settlements in the offline survey](land-use-study.html) · [Reproduce the audit](tools/study-land-use.js) · [Current area estimates](FARMLAND.md)

**Start with a patch of land and ask what people can sustain there.** A productive village can have a marsh beside its houses, fields across a stream, an orchard on a sunny shoulder, grazing on rough slopes and woodland between them. A dry village might farm a narrow band below an upstream diversion while leaving most of its immediate surroundings empty. A wet village can grow grain far from a river.

The first change I recommend is to preserve the recorded locations when zooming in. For new worlds, resolve smaller areas within those locations, then let households choose among them. Existing histories cannot tell us precisely where a hedge, ditch or field edge stood.

## What Edrin actually does

I checked the original survey against **all 160 annual observations, years 26–185**, including empty sites. Each active holding counts once per year it has workers, including failed harvests. These are repeated observations in one simulated history, with no claim about the frequency of real-world land uses.

| Measure | Finding |
|---|---:|
| Survey cells excluding sea and lakes, including channels and springs | 62,020 |
| Cells in the 56 sites' accessible catchments | 2,724 |
| Catchment cells with at least one eligible use | 2,537 |
| Different cells ever worked | 1,788 |
| Annual observations of worked holdings | 149,587 |
| Outside the village centre cell | 143,146 (95.7%) |
| More than 2 km from the village centre | 93,598 (62.6%) |
| Mean distance to village centre | 2.34 km |
| At least three grid steps from mapped fresh water | 74,102 (49.5%) |
| Largest estimated worked area in one 100 ha cell in one year | 6 ha |

Distance to a village is straight-line distance between cell centres. Water distance counts four-direction steps over the survey grid. Neither gives a measured walk, pipe length or actual irrigation access. The same village can have farms near and far. No two active holdings shared a cell in the same year here. The area estimates depend on assigned labour and land share, so the remaining hectares cannot be assigned a particular use from the ledger.

**The presentation compresses the geography.** [VillageFields.cs](clients/godot/VillageFields.cs) sorts plots by cell ID and subdivides rectangles around the districts. This preserves relative sizes in a diagram but moves the patches. [The regional farming rules](farming.js) already choose among [reachable cells within 4 km](territory.js), weighing productivity, distance, fertility, previous work and trees. Weather affects output. Previous crops, fallow, tenure and orchard maturity carry forward. Gardens by the door are a separate scale.

**The terrain also limits variation.** Even across the entire Edrin survey, no land cell reaches the model's steep grain limit or shallow wheat limit. Drawing more irregular boundaries alone would hide this limitation.

| Survey property | Whole land survey | Around all sites | Current consequence |
|---|---:|---:|---|
| Slope | 0–8% | 0–7% | The 12% grain and bean, 19% fruit and 32% general caps never bind. Slope still influences yield. |
| Rootable soil proxy | 70–207 cm | 73–178 cm | The 48 cm wheat and 65 cm fruit minima never bind. |
| Baseline rain | 907–2,816 mm/year | 928–2,408 mm/year | Even before buffering, all cells clear the 400-point lower moisture screen. Excess rainfall can exclude wheat. |
| Flood score | 0–93 | 0–93 | A score over 68 excludes annual crops and fruit. Fruit drops out above 35. Scores are game indices, not annual probabilities. |

[Ecology](ecology.js) derives slope from the largest rise or fall to neighbours, rounded to percent over kilometre distances. This smooths small banks and gullies. A 5% slope means 5 m of rise over 100 horizontal metres. The existing stone score estimates a lithology and sediment resource. It cannot tell us what fraction of the plough layer is stones. The farm ledger has no field-scale shadow map. The current Dairy category gives food from pasture without distinguishing livestock species.

### Three places to compare in the survey

- **Heatherwood, year 26.** The 16 holdings cover an estimated 45 ha across 16 different square kilometres. Only one lies in the central cell. Select **42929**. The young orchard is 2.24 km from the centre, on a 3% grade with 133 cm of volcanic soil, 1,612 mm of baseline rain, no recorded flood risk and three grid steps to fresh water. Its estimated 1.5 ha produced six rations. This is a credible candidate for rain-fed trees. The survey cannot establish flowering conditions or a reliable dry-season supply.
- **Mosshill.** Only 26 of 49 cells pass the fruit screen. Twelve support none of the eight modelled uses. Switch from flood risk to orchard suitability. In year 26 the village works two dairy holdings and one bean holding.
- **Larkfield.** Of 48 cells, 44 can support fruit and none pass the wheat test. Its six year-26 holdings grow beans. Compare **Goldgrove**, where 40 of 49 cells pass the wheat test. An eligible use can still lose out to other crops, existing trees or a shortage of workers.

### Controlled checks outside the map's range

The [audit](tools/study-land-use.js) also calls the actual eligibility function with synthetic inputs. The reference patch has loam, 110 cm soil, 2% grade, a 24°C summer, 1,000 mm/year rain, one fresh-water step, aquifer score 20, pasture 55, food 65 and zero flood risk. Tests deliberately hold related factors fixed to isolate a rule. They measure eligibility, not yield or farmer choices.

| Change to reference | Eligible uses |
|---|---|
| None, or raise slope to 9% | All eight |
| 15% slope | Fruit, dairy |
| 25% slope | Dairy |
| 30 cm soil | Barley, oats, rye, millet, beans, dairy |
| Flood score 50 | All except fruit |
| 320 mm/year, one step from water | All eight |
| 320 mm/year, four steps from water | Millet, dairy |
| 1,000 mm/year, four steps from water | All eight |

The dry pair exposes a problem. The formula adds annual rain, 1.5 times aquifer score and 110 divided by one plus water distance. Moving from four steps to one changes 372 points to 405, passing most crops' 400-point check. A river **below a cliff** gives the same bonus as an available canal. Conversely a dry plot could be supplied from farther upstream. Dairy stays eligible because the test fixes pasture and dairy has no independent drinking-water check. No real water has been delivered by this calculation.

## Where each use belongs

[FAO's land evaluation method](https://www.fao.org/4/T0715e/t0715e06.htm) evaluates a particular use with particular tools and management. Suitability for grazing, ploughing, tree roots and moving a cart can differ on the same ground. The following are design recommendations informed by that approach. All numeric settings proposed for Strata should remain configurable by crop, animal, technology and region.

| Use | Seek | What can change the decision |
|---|---|---|
| Wheat and other tilled grain | Sunny, sufficiently deep, workable ground with gentle continuous grades, stored water and a harvest route | Short slopes can be cultivated. Long exposed slopes with erodible soil, intense storms or poor traction cost more. Route strips along contours where helpful. Leave rock outcrops, wet hollows and grassed drainage lines intact. |
| Barley, rye, oats, millet and beans | Reuse the distinct heat, moisture, season and root profiles. Keep rotations on the same parcel. | Test alternatives when wheat struggles. Shallow ground may still support a different crop. A drought-tolerant plant still needs moisture at establishment. A wet meadow is not automatically suitable for oats. |
| Kitchen and market gardens | Convenient water, manure, frequent visits, shelter and sun near homes or reliable paths | Hand watering and stone picking work at small scales. Track household labour and water volumes before expanding to whole fields. |
| Orchard | Deep, aerated, well-drained soil with reliable establishment water, useful sun, moderate exposure and a long tenure horizon | A gentle shoulder above a frost hollow can outperform flat valley soil. Avoid waterlogging and wind-scoured crests. Check cultivar heat, chilling, bloom frost and pollen compatibility. Young trees need protection from browsing. |
| Hay meadow | Productive grass and herbs, seasonal moisture, a firm cutting window, room to dry hay and cart access to storage | A low meadow may flood in winter and still make hay. Flooding at cutting time can destroy that harvest. Reserve hay before permitting aftermath grazing. |
| Cattle pasture | Grass and legumes within a viable daily route to safe water, shade and milking or night shelter | Wet banks can be trampled. Steep climbs, heat and a distant drinker reduce use. Keep winter fodder and daily milk transport in the decision. |
| Sheep pasture | Accessible short swards and herbs, including some rougher ground, with adequate water, shelter and herding | Track available bites, seasonal regrowth and pressure on the same grasses cattle eat. Wool and milk require different labour and access. |
| Goats and browse | Reachable shrubs, leafy twigs, herbs and woodland edges, including broken ground unsuitable for a plough | Count edible browse and escape routes. Bare cliffs have no feed. Protect orchard bark, seedlings and hedges. Continued browsing can change succession. |
| Woodland, marsh, common or fallow | Timber, fuel, food, flood storage, erosion protection, future regeneration or simply low returns to conversion | Leave an explicit option to keep the current cover. Commons can have seasonal rights and rules. An unused or rested field need not be vacant land. |

### Water has three different jobs

1. **Rain-fed growth.** Track the root zone through the season. Start with stored moisture. Add infiltrating rain, usable capillary rise and delivered irrigation. Subtract actual evapotranspiration and deep drainage. Partition runoff before infiltration and account for water leaving the patch. Limit storage by effective root depth, soil texture and coarse fragments. Track days with saturated roots separately. Compute crop stress from unmet demand during each growth stage. Avoid deducting the same loss twice. See [FAO on effective rainfall](https://www.fao.org/4/s2022e/s2022e08.htm).
2. **Irrigation.** Trace a real route from an intake, well, pond or spring. Test source level, gradient, obstacles, seasonal flow, storage, rights, lift technology, labour and losses. Debit the source and affect downstream supply. A river next door below the field can fail. A longer downhill channel can work. [FAO on supply and elevation](https://www.fao.org/4/U5835E/u5835e03.htm) explains the distinction.
3. **Drinking and access.** A herd needs a safe way down to water or a serviced trough. An irrigation ditch behind a fence and a flooded bank may be unusable. Evaluate the actual round trip, with grade, crossings, heat and return to shelter. Drinking-water demand must compete with other withdrawals.

[FAO crop water figures](https://www.fao.org/4/s2022e/s2022e07.htm) give an indicative **450–650 mm across the growing period** for barley, oats and wheat. This is a crop water requirement under favourable production conditions. Annual rainfall by itself cannot establish whether it is met. [FAO's stage-specific guidance](https://www.fao.org/4/t7202e/t7202e05.htm) identifies flowering as especially sensitive in wheat.

**Worked design example.** Assume a 3 ha grain parcel lacks 100 mm of water during the season. One millimetre over one hectare equals 10 m³, so the deficit is 3,000 m³. At an illustrative 60% delivery efficiency it takes 5,000 m³ at the intake. A supply of 2,500 m³ could close that deficit on 1.5 ha, or partially supply more. The farmer can choose a smaller irrigated area, accept a yield penalty, switch crops or rest the land. The same spring might sustain a small garden without sustaining this field.

### Sun, stone and landform

- Derive slope, slope length, curvature, drainage convergence and aspect on the local surface. Estimate direct sun by season using latitude, horizon, terrain, tree crowns and buildings. Track diffuse light separately. Edrin is near 16° south. Do not hard-code a globally preferred compass direction. Shade can reduce plant production while moderating evaporation and cattle heat stress.
- Separate exposed bedrock, removable stones, coarse fragments within soil, depth to a restrictive layer and the availability of construction stone. Exclude exposed rock from sown hectares. Charge for clearance where possible and let stones accumulate in walls or piles. Hard clay when dry and sticky clay when wet need different work windows. Include salinity, nutrient depletion, acidity and drainage where data support them.
- Use **percent grade** and assess erosion together with rainfall intensity, cover and soil. Contour strips and maintained terraces can change runoff and workable slope. They cost land, construction and upkeep. A failed terrace can concentrate damage downslope. See [FAO erosion control practices](https://www.fao.org/4/t1765e/t1765e0l.htm).
- For one temperate orchard calibration, [Penn State](https://extension.psu.edu/beginning-grower-planning-and-planting-an-orchard) favours an upper position on a gentle 4–8% grade with good cold-air drainage. [Minnesota's apple guidance](https://extension.umn.edu/garden-and-home/yard-and-garden/gardening-in-minnesota/growing-apples) calls for full sun and compatible pollination. [Fruit climate guidance](https://extension.umn.edu/agriculture/specialty-crops/commercial-fruit-production/climate-risks-and-resiliency-practices-for-fruit-crops) describes winter chilling and dormancy. Apply those tests to suitable species. A generic Fruit entry in a warm region cannot establish that a particular apple variety will bear.

### Grazing is a seasonal feed budget

Model grass, legumes, other herbs and accessible woody browse separately. For each season and forage pool, count edible dry matter above a protective residual, add regrowth once and deduct cutting, spoilage and prior consumption. Limit use by safe access, water, diet and quality. Match this supply to the animals' intake by size, age and production. Deduct the actual bites from the shared stock.

For example, a hypothetical meadow with 1,200 kg of **usable** dry matter and a group needing 60 kg/day can provide at most 20 group-days before regrowth. Taking 600 kg as hay leaves ten group-days. Goats might also eat adjacent browse. The same grass cannot feed both groups in full. Insufficient feed should force movement, purchased feed, lower output or a smaller herd. Repeated heavy use should affect cover, soil compaction and erosion.

- [New Mexico State's rangeland guide](https://pubs.nmsu.edu/_circulars/CR709/index.html) gives a useful dry-range sensitivity test. In its example cattle capacity falls by half in the 1–2 mile band from water (roughly 1.6–3.2 km). It warns that slope and distance penalties can overlap. Use locally calibrated route effort and water reliability. Do not multiply two penalties for the same difficult walk.
- [NC State's co-grazing notes](https://ucanr.edu/sites/default/files/2020-12/341676.pdf) describe goats' use of brush alongside cattle. [Oregon State](https://extension.oregonstate.edu/catalog/em-9302-introduction-pasture-grazing-management-western-oregon) covers pasture management and grazing duration. [University of Minnesota](https://extension.umn.edu/agriculture/farm-operations-and-systems/agroforestry/silvopasture) explains when trees, forage and livestock can share ground. Use those mechanisms to create open woodland pasture, browsed edges and rested meadows.

## How to generate a believable village landscape

### 1 · Honour the recorded landscape

Use the holding's original cell as its location in Explorer. At regional scale display a marker and estimated hectares. On close inspection, identify any inferred geometry as a reconstruction. A save without cell records should retain a diagram labelled as an estimate. Never move a historical holding to a better place or recalculate its recorded harvest when the user moves the camera or goes backward in time.

For new simulations, pilot a **20 m local grid** where settlement or water use warrants detail. A kilometre cell contains 2,500 such patches, each 0.04 ha. A 3 ha field occupies 75 patches. Allow fractional edge area for holdings like 1.5 ha. Use finer edges for buildings, paths and streams. Generate coherent surfaces across cell seams using a world seed and physical coordinates. Constrain outlets, ridges, channels, total area and water by their parent survey. Do not scatter independent random obstacles merely to break up a rectangle. Use genuinely varied regional relief and climate in new test worlds too.

### 2 · Decide what is feasible, then what is worth doing

1. Reserve houses, paths, channels, exposed rock, existing improvements and protected land. Keep a separate rights calendar for ownership, communal use and seasonal access.
2. For each use, distinguish **impossible now**, **possible with an improvement** and **viable now**. Missing measurements stay uncertain. A waterlogged depression may be excellent wildlife habitat and a bad orchard. An inaccessible bench may need a bridge.
3. Evaluate expected food, fodder, useful products and a poor-year outcome against labour peaks, seed, hauling, clearing, water, erosion, risk, the time until fruiting and the value of the existing cover. Include transport to barns, manure from stables and the cost of daily visits. A family can prefer several separated plots to hedge against flood or drought.
4. Group compatible connected patches along contours, paths, soil boundaries and drains. Fit strips to the available plough turning space. Stop when labour, water or useful area runs out, or preserving the next patch is worth more. Keep permanent boundaries stable during rotation. Permit shared stubble grazing after harvest and protect newly planted trees.
5. Record the decision and alternatives. A drought during flowering can lower this year's yield without moving a sown field. Repeated failure, a new canal, inheritance, abandonment or a changed river course can alter later land use. Derive visual change from these events.

[Historic England's Crafton example](https://historicengland.org.uk/listing/the-list/list-entry/1409200) documents one tradition of strips grouped in larger common fields. Give cultures different rights, inheritance and field arrangements. Even a regular strip landscape can follow irregular terrain. Avoid imposing a single historical pattern across the planet.

### 3 · Connect existing systems and show the reasons

- Reuse the [180 plant profiles](BOTANY.md) for crop differences, succession and forage candidates. Add explicit feed compatibility and forage units before linking those outputs to herds. Preserve current crop rotations, orchard ages and market food accounts.
- Use [valley water balances](VALLEY.md), [changing channels and vegetation](NATURAL-HISTORY.md) and [travel constraints](CROSSINGS.md) as inputs. Annual equilibrium flow alone cannot prove water is present in a critical month. Check units when moving between annual thousands of cubic metres and local seasonal cubic metres. These systems and the Explorer ledger currently have different levels of detail.
- In automatic mode, show the chosen use and the main constraint on the runner-up. In policy mode allow priorities such as preserving woodland or protecting dry-season water. In assisted mode compare costs and expected outputs. In direct mode let the player place an intended boundary and see excluded hectares and required works before committing. Every mode should use the same water, soil and labour accounts.
- On click, show current use, worked versus available area, seasonal water sources, soil and light limits, travel time, rights, harvest and previous use. Explain the best alternative in plain language, for example “The river lies 8 m below this field. The upper canal can supply 1.5 ha.” Mark hypothetical figures clearly. Use text and symbols alongside colours.

### 4 · Validate before replacing the current rules

These are proposed acceptance trials for the next implementation. Only the recorded audit and synthetic eligibility checks above have been run for this study.

| Paired trial with everything else fixed | Result to look for |
|---|---|
| Same annual rain, once during grain flowering and once after harvest | The first parcel suffers less stress when it needs water. |
| Same dry field, nearby river below it versus higher intake with a maintained channel | Only the second gains gravity irrigation. A lift can change the first outcome at a cost. Withdrawals balance downstream. |
| Deep sunny bench, steep stony face and shaded hollow within one kilometre | Grain follows workable patches. Rocks and drainage paths remain visible. No hectare is counted twice. |
| Frost-prone valley bottom versus sunny sheltered shoulder | A compatible orchard can prefer the shoulder. A climate without bloom frost removes that particular advantage. |
| Grass flat, shrub slope and bare rock, then close the only drinker | Cattle favour grass, goats use more browse, neither feeds on bare rock. Loss of water changes reachable forage. |
| Cut hay, then admit grazers, then repeat after a drought | Only remaining feed plus regrowth is available. Winter food stocks reflect what was actually stored. |
| No labour, poor returns or protected forest beside the settlement | Empty spaces persist despite proximity to houses. |
| Replay a year, zoom repeatedly and load an old history | Parcel identity and food totals remain stable. Unrecorded boundaries remain labelled as inferred. |

## Reproduction

Run from the project root with Node. The first command checks all 8,960 site-years and prints the summary. The second writes a standalone offline copy to a **new** filename. The third runs the audit, farm and viewer-account tests.

```powershell
node tools/study-land-use.js
node tools/study-land-use.js --html my-land-survey.html
node --test tools/study-land-use.test.js tools/village-farmland.test.js farming.test.js
```

The tool reads [Edrin's terrain](edrin-rift.json) and the [annual archive](clients/godot/edrin_timeline.bin). It checks catchment membership, eligibility of every worked crop, annual worked area and harvest. It does not regenerate history, write saves or change the game. The map shows the recorded holding type, estimated area, workforce and harvest over time. Its background layers and suitability checks use fixed survey conditions, so the rain layer does not animate with yearly weather.
