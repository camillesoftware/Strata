# Starting a history from Strata

The example physical world is **edrin-rift.json**. Its ID is `1/5062/-16.33250803/-139.69979153`. It covers 80,000 km². The suggested start is `cell-35790`, a dry cell with a spring nearby and four walking connections. The site list and travel graph describe opportunities. All sites are unoccupied.

```js
const fs = require('node:fs');
const Territory = require('./territory.js');
const land = Territory.load(fs.readFileSync('edrin-rift.json', 'utf8'));
if (!land.start) throw new Error('Select a connected territory');
const site = land.sites.find(p => p.id === land.start);
const outgoing = land.routes.filter(r => r.from === site.id || r.to === site.id);
const location = Territory.position(land.center, site.cell);
console.log(location, outgoing.length, land.legend.water[land.data.water[site.source]]);
```

`load` checks the version, grid shape, flow balance and travel graph, then freezes the parsed snapshot. Keep changes in a separate per-run state keyed by world ID and cell. Copy finite stocks once for each independent timeline, for example with `Uint16Array.from(land.data.stock)`. Treat hidden resources as physical facts. Learning about them is a separate event. Save a clean playable state before computing a no-player future. Use an independent copy for each playthrough.

## Spatial data

The projection is azimuthal equidistant about `center` in degrees. Each field in `data` has 80,000 entries in rows from the northwest. Cell index is `400 * y + x`, with east and south positive. `Territory.position(center, i)` returns the geographic center of a cell. IDs are local to the territory. Include the world ID when storing them elsewhere. Categorical fields use zero-based indices into `legend`.

| Fields | Meaning |
| --- | --- |
| height, surface | Bed elevation after erosion and drainage surface in metres above sea level. Their difference is water depth on lake and sea cells. |
| cut, silt | Removed and deposited thicknesses in metres. Original elevation is height + cut − silt. |
| rock, setting, basement, cover | Exposed rock beneath silt, geological setting, basement rock and sedimentary thickness in metres. Use `require('./ecology.js').column(land.data, i)` for layers from the surface. Rock −1 is silt. A null bottom means no modeled lower boundary. |
| fracture, cave | Fracture index from 0 to 100 and a possible limestone cave flag. |
| temp, range, rain | Annual mean temperature and seasonal amplitude in tenths of °C, then annual rainfall in mm. Mean ± amplitude gives the two seasonal estimates. |
| runoff, inflow, flow | Locally generated, incoming from outside the map, and total routed water in thousands of m³ per year. Divide flow by 31,536 for mean m³/s. |
| down | Receiver cell. −1 terminates at sea, −2 leaves the territory. Add inflow only once. |
| water, fresh, coast | Water category, distance in 1 km cardinal steps to fresh water (254 capped, 255 unreachable), and adjacency to sea. |
| aquifer, flood, slope | Groundwater and flooding potential from 0 to 100, then steepest local grade as a percentage capped at 100. |
| soil, soilDepth, biome | Soil category, thickness in cm and habitat. |
| food, pasture, timber, game, fish, stone | Relative potential from 0 to 100. Annual yield, depletion, labor and regeneration rules belong to the history model. |
| mineral, stock | Deposit type and initial finite quantity in abstract game units. No extraction has occurred. |
| cost | Walking minutes per km. Zero means impassable. `Territory.step(data, i, j)` returns the cost between neighbors including diagonals. |

## Settlement and travel

Each site has a stable ID, a cell, its freshwater source cell and a dominant opportunity (`legend.sites[type]`). The catchment lists accessible ground and adjacent water cells within 4 km. Its figures sum the local potential indices. The ore count excludes clay. Support is a relative food score, not a count of people. The ranking adds bonuses for timber, mineral access and coast, with penalties for slope, flooding and water distance.

Each corridor links two IDs in either direction. Its ordered path includes both endpoints. The crossing list records traversed stream and river cells. Travel time is continuous walking minutes without rests, cargo, seasons or construction. A missing direct link does not rule out an indirect journey. The route graph contains neighboring connections, so a history simulator can choose routes and record later improvements or blockages.

The example file's SHA-256 is `0bd0400ede76df9b6f2a94e7a97c7e606cdebd6f688b293c7480faa9d94cee83`.
