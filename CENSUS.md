# Read a year-end census

Run from the project directory with Node.js. The report reads the checkpoint without advancing it, changing the file or regenerating terrain.

```powershell
node census.js edrin-realms-185.json 28000
node census.js edrin-generations-355.json
node --test census.test.js
```

Supply the surveyed country area in km² to calculate density. Omitting it leaves density unavailable. The series field named `density` describes magical creatures, so this report never uses it for human density.

Both the browser and CommonJS expose `Census.analyse(state, areaKm2)`. The function returns unrounded numbers. Fields ending in `Pct` are percentages. A missing observation or zero denominator yields `null`, displayed as `n/a`.

## Interpretation

- Age and sex come from current residents. The median averages the middle ages when the population is even. Dependency counts residents aged 0–14 and 66+ per 100 aged 15–65. This measure uses age even when an older ruler still works.
- A household consists of all residents sharing an address within one settlement. The size table lists each size followed by its household count. Homes with seven or more residents are flagged against the model's six-person housing assumption. Actual floor area is unknown. The supervision check counts under-16s without anyone aged at least 16 at their address.
- Worker shares use assigned primary occupations, including temporarily absent workers. Production covers farming, resource gathering, crafts and carpentry. Services cover transport, merchants and civic offices. Farmers are part of production. Unrecognized occupations count toward workers but neither category.
- Urban share counts all residents of chartered towns and cities, including farmers. A settlement's charter says little about its density. Private coin concentration measures the richest tenth of residents, including children in the population and prorating the boundary purse if necessary. It excludes public cash, houses, land and other assets.
- Birth and death rates use up to ten consecutive years ending at the checkpoint. Each interval contributes the later year's events and the mean of its two endpoint populations as estimated person-years. One census alone cannot support either rate.
- Purchasing participation counts residents at markets recording any annual spending. The food gap counts residents where annual rations consumed exceeded local production. Prior stocks can cover a gap. Neither measure identifies the imported share of a person's diet.
- Annual shortfalls count missing adult-ration equivalents, untreated monthly cases and unfilled tool requests. Food demand is rations eaten plus missing rations. The checkpoint lacks comparable total annual demand for treatment and tools, so those shortfalls are counts only. One resident can contribute several incidents.

The report describes the simulation's internal distributions. No external demographic benchmarks are assumed.
