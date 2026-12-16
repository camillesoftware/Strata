# Strata · Farm valleys

Open **Random village** at the top of the Edrin Explorer. **New land** rolls a different valley. To revisit one, enter its seed (1–999999) and choose **Generate**. The executable also accepts `--village-seed 5`. **Back to Edrin** restores the previous camera and recorded date.

| Try | What to inspect |
|---|---|
| Seed 1 · Aldermead | Follow the Gray family at address 14 from year 1 to year 6. Compare the village at years 26, 80 and 160. |
| Seed 5 · Larkbank | Compare the houses following the uphill lane with the orchard next to the crossing and pockets of open ground. |
| Seed 9 · Harewick | In this dry valley (343 mm baseline rain) compare fields served by a ditch with rain-fed fields. Check unmet demand. |
| Seed 13 · Briarbridge | Compare the wetter climate (1,136 mm), cattle pasture, hay meadows and oats. |

Pan with a drag, WASD or arrows. Wheel to zoom around the pointer. Click to inspect, double-click to focus, or use Enter and Shift+Enter at the centre. Press Home to reframe the valley. **Fields** takes in the surrounding farms. **Village** frames the lanes. **House** opens a home at close zoom with Auto roofs. Click a furnishing to read about it. **Hide info** gives the map more room.

Each generated village opens in year 26. Rewind to year 1 to watch the land come into use, then play through year 160. The calculated history is repeatable for a given seed and version. Returning to an earlier year reads the stored result. No saves are written.

## Follow village life

**Village** frames the lanes and shows the current year's events. The register follows named residents through births, marriages, moves, migration and deaths. Children can leave to set up a household, inherit a home, or move away when space runs out. Some spouses arrive from outside the valley. The model checks parents and grandparents before pairing residents. These are fictional populations and tunable game rules.

**Village & families** in the inspector lists the surnames present this year. Select a name to highlight its homes in turquoise, see members by address and check the highest count reached by this date. Keep the name selected to see when it disappears. Rewinding before its first appearance hides the later records. Children inherit one parent's surname. A surname disappearing does not prove that every descendant has died.

**Click a house** for the current residents, ages, condition, build date and up to twelve recent events at this address. The selection stays on the same plot even when the building disappears. Gold outlines show construction or rebuilding this year. A growing family may enlarge its cottage. An empty cottage has a crossed roof and an untended garden. Empty buildings wait at least two years for repairs and reuse. After twelve vacant years the old structure is dismantled. An ageing occupied timber home may be rebuilt on the same plot.

**Work and food** affect the next generation. Residents aged 16–65 provide the labour budget. When it contracts, outer plots may revert to wild land. The farm tries to retain established orchards first. Recent harvests relative to village demand influence household formation, births and migration. There is no separate market or imported food account in this local simulation.

## Walk through a farmstead

Start with `Strata.exe -- --homestead 1 6 14` to open Aldermead at the Gray home. Drag the timeline back to year 1. The original 8 × 6 m hall and chicken coop are already there. Step forward to see the rear chamber and side bay appear. By year 6, seven people share 90 m² and a cow uses the byre behind the house. Click an addition to inspect it. Rewind while it is selected to see the ground before construction.

Use **Auto roofs** at close zoom for interiors or **Show roofs** for the outline of each building. **Focus selection** brings you back to the selected site. Choose a species under **Find livestock** to pause at an occupied shelter. Choose it again to visit the next one. Counts in this menu cover animals in yards only. A disabled species has no animals in yards this year.

Houses cluster along lanes at different angles and distances from the road. Each site reserves space for additions, pens and access. A young couple can share a family home. From the year after construction, four residents can trigger an 18 m² rear chamber. Six residents or two couples can trigger a further 24 m² side bay. A home gains at most one addition per year. Rooms remain when children move away, until the house is rebuilt or dismantled.

Cattle get the first available stalls, then sheep and goats use remaining space for up to half their numbers, rounded up. A byre holds up to four cattle, a fold or shed up to ten sheep or goats. Animals assigned to yards come from the grazing count and the remainder stay on pasture. Shelters can stand empty or change use. Chicken coops and rabbit hutches use household estimates. There is no individual breeding model or extra food credited for these animals.

The new placement and household rules can change the layout and history of a seed from earlier releases. Recorded Edrin and existing saves are unchanged.

## Reading the landscape

- The wider blue course is a river. Narrow channels show potential irrigation from an upstream weir. Water must reach the parcel with enough elevation and be available when plants need it. Land near a river can still rely on rain.
- Gold and brown rows mark cereals or resting land. Trees in rows mark orchards. Open grass, scrub and hay have different uses. Click to see the exact use, yield, soil, slope, seasonal water stress, accessible feed or herd capacity. A grazing plot may support zero animals for the full season.
- The seed controls the valley, bends, slopes, climate, rock, vegetation, lanes, plots and houses. The surveyed patches are sampled at intervals of 20 m or less. Grade, stones and wetness show local maxima. Root depth is a minimum. Sun is an exposure estimate from terrain and vegetation, not hours of astronomical sunlight.
- The model screens wheat, barley, millet, oats, beans and orchard crops separately. It reserves woodland and unworked ground. A labour budget limits managed hectares. Fields rotate and rest. Repeated water stress can trigger extra rest. Erosion reduces usable depth and motivates contour banks that reduce runoff at a cost in planted area. Young orchards take five seasons to reach full production.
- Four growth stages share precipitation and root storage. Each has a finite irrigation allowance distributed in upstream order. 60% of a diversion reaches the roots in this model. The inspector shows gross diversion and remaining shortage. The seasonal supply is an estimate based on catchment rain and channel width.
- Livestock use separate grass and browse preferences. Travel effort, usable dry matter and grazing duration determine whole animals supported for 150 days. Hay is reported separately in dry weight. These are game assumptions. Animals are capacity estimates rather than named individuals.

## Scope

These generated maps are local river valleys spanning 2.4 km on each side. The register models residents and housing within a fixed set of suitable lane frontages. A year is the smallest time step. There is no migration destination map, legal inheritance model or individual hunger calculation. The underlying equations are gameplay approximations. Re-entering a seed reproduces its history in the same version.

In **Edrin**, Explorer now places each holding in its recorded square kilometre and estimates its area from the original ledger. Within each square, the outline and farm roads are reconstructions. The older archive keeps its comparison diagram. The old saves and recorded food totals remain unchanged.

## Checks

Run the native client with `--headless -- --farm-test` for 128 seeds over 160 years. Tests check water totals and supply limits, plot geometry, settlement clearance, eligibility and repeatability. Use `--headless -- --explorer-test` to check Edrin navigation, inspection and playback. For rendered captures run `-- --farm-preview PATH` with a new empty directory. This checks village generation, field inspection, time navigation, house focus and return to Edrin. The checks also reconcile each year's population with the prior count, births, deaths and migration. They verify new housing, household changes, surname disappearance, family selection, rewind before construction and restoration of the selected address.
