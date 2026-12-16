# Strata · World Atlas

## Edrin Explorer · 16 December 2026

Open **releases/Strata-Edrin-Explorer/Windows/Strata.exe** to inspect the world from planetary scale to furnished houses and replay years 26–185. Use the [Explorer controls and timeline guide](EXPLORER.md). **World atlas** opens the earlier terrain and workshop tools. **Explore Edrin** returns to the same replay position.

## Homesteads edition · 16 December 2026

Open **releases/Strata-Homesteads/Windows/Strata.exe** and select **Villages · Edrin**. Three independent examples share seed 5062. Year 26 shows the founding settlement. At year 185, Hamlets preserves the earlier settlement example and Farms has detailed crop, tenancy and harvest accounts. Switching examples leaves the live survey and clock untouched.

**Hide roofs** exposes occupied homes across a district. Double-click a home or choose **See inside** to look closer. Click the hearth, table, bedding, storage, doorway or open floor. The arrows and Interior list provide the same inspection. **Escape** returns to the same district. The house footprint, door and residents come from the example. Room layouts and furnishings illustrate one possible use of the space. Extra bedding warnings compare that plan with the resident count.

**Fields** shows all districts and their estimated farmland at the same scale. Select a strip for area, annual output, labour and survey cell. **Find household** returns to the responsible home when known. **Show household field** opens its holding. Households with several plots can cycle between them. Food reaches residents through the shared market. The little vegetable beds in the village count separately as kitchen gardens.

The field layout is a compact area comparison. The original survey cell remains the geographic reference. **Year 185 · Hamlets** only supports estimated strips without household links. See [land and food assumptions](FARMLAND.md) for the area model and drought comparison.

## Villages edition · 16 December 2026

Open **releases/Strata-Villages/Windows/Strata.exe**. The planet opens in inspection mode. Choose **Villages · Edrin** to see Heatherwood in year 26. Click a roof or focus the plan and use the arrows, Home and End. The **Building** list offers the same selection. Check the construction year, material, dimensions, condition and occupants. A cross marks an empty or ruined site.

Choose **Year 185** to see Heatherwood's two districts. Select the book on the old centre's council hall, or choose **Next building with records** to search across settlements. Browse **Surviving records**. A copy can describe an event elsewhere. Compare the place, author, event year, copy date and condition. Missing text stays missing.

The two examples come from separate runs of Edrin Generations at seed 5062. They cover 56 settlements each. They are fixed illustrations of the building and archive simulation. They do not track edits to your planet or establish a single uninterrupted history. **Back to atlas** or Escape returns to the same survey without advancing time. Run `node tools/export-village-atlas.js --verify` to check the embedded copy against the generator.

For the separate resident investigation only, run `.\Strata.exe -- --resident` in the Windows folder. The normal launch keeps movement off.

Open **Strata.exe** in the World Atlas release to start with a whole-planet map. The gold ring is the inspected location. No character is created. Selecting, zooming and comparing do not spend simulation time. The earlier resident adventure remains in its own release.

## Inspect the planet

Choose **Relief**, **Rock** or **Fractures**. Click anywhere to see coordinates, elevation or ocean depth, the geological setting, surface and basement rock, sediment cover, fracture intensity, intrusion and mineral potential. The two extreme-point buttons select the highest and deepest samples. **Rift** selects dry rift terrain if present.

Use the wheel or +/− to zoom. Right-drag to pan. Arrow keys select a nearby sample and Shift skips ten. Shift-click a second point, or press C, to pin a comparison. The cyan square marks the pinned point. **Fit** restores the full map. Under **Reading options** adjust type or contrast.

## Inspect a region

Choose **Survey this region**. This calculates a 400 × 200 km watershed around the planet selection. Switch between **Planet** and **Region** to return to the last survey. The region stays in place when the planet selection changes. A new survey replaces the temporary regional preview.

- **Water** shows rivers, streams, lakes, springs and aquifers. **Find river** focuses the next river cell. **Downstream** follows the actual drainage connection until an outlet or survey boundary.
- **Biome**, **Rain** and **Food** show habitat, annual precipitation and food potential. Select the map for exact readings.
- **Deposits** distinguishes mineral types. **Find deposit** selects the next mapped deposit and reports its remaining units.
- White circles mark candidate sites. Click a circle or choose **Next site** for the suitability score, support estimate, local catchment and fresh water source. **Hide sites** to select cells under markers. These are candidates for future settlement.

## Build and keep a world

**World settings** lets you change the seed and eight physical parameters. **Generate preview** builds a new planet using the displayed values. Soil and ore settings affect regional analysis. The initial planet uses seed 5062 and selects the sample nearest the Edrin rift reference point.

Use **Workshop** for detailed rules, regional overrides, alternate survey sizes, valley editing, history and files. An empty workshop accepts the first regional preview. If you already have work open, **Review region for workshop** stages a separate preview. Opening it replaces the current in-memory work. **Keep current** leaves that work in place. Use **Saved surveys → Save new copy** for physical surveys. History and valley checkpoints use their existing separate controls.

## Scale and interpretation

The north-up rectangular planet uses 800 × 400 point samples spaced 0.45° apart. The land percentage weights rows by latitude. Global extremes are estimates from those samples. The regional watershed uses 1 km cells, resolves smaller terrain and calculates erosion, drainage, soils and ecosystems. A single planet sample cannot establish a local river or mineral deposit. A regional valley edit affects the local survey only, without redrawing global topography.

The headless Godot check verifies planet samples, selection, zoom, pins, map layers, a site, a river, regional handoff, preview cancellation and concealment. The exported sample images show the underlying map textures without live overlays or interface controls.
