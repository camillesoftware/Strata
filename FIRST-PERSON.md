# Skelwick and Highscar at street level

### Forests, caves and mines

[Open the standalone Skelwick visit](releases/Strata-Wilds/Open%20forest%20and%20mines.cmd) or use the updated Godot street view. [Controls and screenshots](releases/Strata-Wilds/README.md)

Outdoors, **F1** cycles through the valley's woods and clearings, **P** identifies plants, **F2** cycles through deposits and **F3** visits the cave. Orange marks on the local compass show mines and blue marks show caves. **F** enters a tunnel and leaves near its mouth. **Esc** returns outside. **E** loads a cart at a working seam and unloads it near the entrance.

The [woodland field guide](releases/Strata-Wilds/Woodlands.html) follows the first six stops in Skelwick. Woodland composition uses local species populations, up to twelve years of rainfall and temperature, slope, drainage and estimated fertility. Proximity to homes, hamlets and paths and recent timber production influence how much fallen wood remains. The named stands are generated for the selected year. Individual trees and cut stumps are visual samples and do not modify the timber ledger.

Woodlands use the valley's tree distribution and leave space for roads, fields and houses. Trees compete with surrounding stems within 12 metres. Larger neighbours suppress smaller trees and displace crowns into open space. Young trees grow in groups under gaps. The tallest trees reach roughly 40 metres. The standalone visit uses year 100 with a manual day and rain cycle. Climate-enabled worlds also change the canopy with the seasons. [Compare the three design cycles and read the research notes](releases/Strata-Wilds/Comparison.html).

For a reproducible check, run the built Godot project with `--headless -- --wilds-smoke`. For screenshots use `-- --wilds-preview <folder>` with a graphical display.

### Interiors and stairs

Run **Open Interiors.cmd** in `releases/Skelwick` to start inside a two-storey workshop. Press **U** or click **Upstairs** to walk up one floor. Press **L** or click **Downstairs** to descend. The character walks to the landing and follows the flight. Use **Esc**, drag to look or walk manually to interrupt. To use the stairs yourself, approach from a landing and walk toward the steps. You can reverse partway or slide along a handrail while moving diagonally.

The survey fits stairs before placing furniture. It keeps a clear route across the room to each landing. A building needs enough room for both landings and a usable run of steps before it can gain another floor. A new survey may therefore have fewer upper floors than an older build. Previous launchers keep their original interiors.

The street and room views share one window plan for each building. Stair flights need a solid side wall on both floors. The planner shifts or narrows openings around structural posts, partitions and large furnishings. It keeps the first metre in front of the glass clear of bulky objects. Low stools and benches can fit under a sill. When you visit another household at the same entrance, its furniture fits around the existing windows.

### Cart roads and cultivated ground

Use **Open Fields.cmd** in `releases/Skelwick` to start on a farm lane in year 100. Press **C** outdoors to visit successive entrances, **Tab** for the map or **R** for the climate history. The country tour alternates between wooden rails, dry stone walls and open earth margins when those types are present.

The walkable survey uses approximately 3.7 m for cart lanes, 4.2 m for rural tracks, 5.6 m for streets and 8.1 m for main roads. These are gameplay dimensions. Alleys, pedestrian shortcuts and paths to individual doors can stay narrower. Wheel marks show where traffic wears the track. This build checks static clearance and has no player-controlled cart.

The map and street view share surveyed field boundaries. The survey reserves 2.56 m of ground beside existing roads before fitting fields. Short service lanes can branch from another farm’s approach, bend along a boundary or take a longer detour. They keep about 70 cm of verge beside neighbouring parcels. A lane ends at a 5.1 m opening with bare ground for loading. In the 3D view fences and walls block walking except through the opening. Earth edges remain walkable.

Stonier-looking boundaries are more common on steep, dry ground. The survey uses grade and wetness as proxies. It leaves a plot uncultivated if its bounded route search cannot connect it. The annual harvest ledger still uses valley-scale production estimates independently of the walkable survey.

## Skelwick • Year 100

Run **Open Skelwick.cmd** in the Skelwick Windows folder. It opens inside the market shop in Ward 391, facing the horseshoe tapestry. The first launch builds a separate cached country. The mouse stays free. Drag to look and use WASD, arrows or the screen pad to walk.

* Click a work or use **G** to inspect it. The selector lists venues. Left and right arrows browse the works. **Enter** visits the selected piece. **Esc** closes the guide.
* **K** visits the next site. **F** leaves or enters a building. Look for signs on street frontages, commemorative pieces on burial-ground walls and the other works on the ground floor.
* Use **Tab** to return to the map. The collection belongs to Skelwick in year 100. It disappears in other cities and years. Experimental budgets in the browser ledger leave the game unchanged.

The guide shows the original local illustrations. Wood figures use shaped reliefs with extruded sides, jugs use turned profiles, and chests use a textured front and wood sides. Other works use textured surfaces. These are approximate reconstructions. Objects load with their host rooms. The player can inspect them and read manuscript excerpts.

For a source build, launch the Godot client with `-- --skelwick "<path to releases/Skelwick>"`. Use `-- --skelwick-preview "<path to releases/Skelwick>" "<capture directory>"` to check all 100 views. The client verifies the object IDs, venue, ward, year and image hashes against the collection. Keep the works, collection and collection.json beside the Windows subfolder.

## Highscar

Extract the Windows package and double-click **Open Highscar.cmd**. The launcher reads the included 1,000-year country from the World folder. Running `Strata.exe -- --fps` directly creates or resumes a separate copy for seed 7 under the current Godot user directory. You arrive outside a market shop in Highscar in year 100.

**Walk with WASD, the arrows or the on-screen pad. Drag to look around.** The pointer stays visible and free. Switching away clears held movement keys and cancels a drag. The first-person view keeps the selected census year fixed while people move through the streets.

**Playing over RustDesk?** Click **W** in the bottom-right pad for one step or hold it to walk. Release to stop. Drag on the street to turn. The pad lights up when Strata receives a held direction. If keyboard movement fails, try **Map 1:1** in [RustDesk’s keyboard menu](https://github.com/rustdesk/rustdesk/wiki/FAQ#keyboard-translation-modes). Text-only movement events give individual steps.

![Market street in Highscar in year 100](releases/Strata-Hearths/Market.png)

Open [the before and after gallery](releases/Strata-Hearths/Compare.html) locally. Drag the divider across the street. The bridge view uses year 210. Rain compares the earlier evening with the new wet evening.

## Walk into a home

Click **Visit home** or press **0** to go inside. For a particular address, click the building and choose **Enter**. Use the on-screen movement pad or WASD. Walk up the stairs from the low end and come back down from the upper landing. Walk out through the front door or choose **Exit**. You can visit intact civic buildings too. Cemeteries and camps are open yards. Damaged shells stay closed.

![A weaver at the loom in Highscar](releases/Strata-Hearths/Workshop.png)

Behind a shared street entrance, choose **Next home** to see another household. They share an exterior footprint. Each has its own family, furnishings and property history. The active interior fits inside the narrowest part of the plot. Entering replaces the exterior with an open doorway and fitted room shell. Rear extensions are exterior details. The first-person view does not model every room inside a city block simultaneously.

![Upstairs floor and stair opening](releases/Strata-Hearths/Upstairs.png)

Open **Deeds** to see the most recent events. Select it again for older records and once more to close. The journal shows the current master builder and material sources for the last work. The clock runs through work, meals and rest within a fixed census year. Household members have names, ages, jobs and shifts. Their activities and the moving sample of street pedestrians illustrate a day. Their animations do not alter the annual ledgers.

![A house changing hands over generations](releases/Strata-Hearths/Deeds.png)

See [World creation and shared workers](WORLD-BUILD.md) for checkpoints, distributed generation and exports for other games.

## Controls

| Input | Action |
| --- | --- |
| Left or right drag | Look around. Release anywhere and drag again to keep turning. |
| Left click | Inspect a building. Click empty ground to dismiss. |
| E or Inspect | Inspect a nearby entrance or close its information |
| Locate on map | Return to the map with the inspected entrance selected as the start of a walk |
| W A S D | Walk forward, left, back and right |
| On-screen W A S D | Click to step or hold to walk. Sliding off the button stops movement. |
| Shift | Run while moving |
| Arrow keys | Move forward or back and turn |
| Page Up and Page Down | Look up and down |
| 0 or Visit home | Enter a sample home, preferring one with stairs and a workshop |
| U or Upstairs | Walk up one floor |
| L or Downstairs | Walk down one floor |
| F or Enter / Exit | Enter the inspected building or leave the interior |
| N or Next home | Cycle addresses at a shared entrance |
| J or Deeds | Page through property history |
| 1 | Go to a market shop |
| 2 | Visit a place of worship |
| 3 | Visit a bridge or the riverside |
| 4 | Return to your original entrance |
| 5 | Visit the largest cemetery when the settlement has one |
| 6 | Look down a row of houses built to the street edge |
| 7 | Face a garden gate on the street |
| 8 | Visit a street with more irregular workmanship |
| 9 | Visit a street with more uniform workmanship |
| T or Dusk / Day | Switch between daylight and evening lanterns |
| R or Rain / Clear | Toggle showers, mist and wet surfaces |
| H | Hide or restore the entire interface |
| Space | Cancel movement, dragging and inspection |
| Escape | Close the journal, leave a home, close inspection or return to the map |
| Tab or Map | Return to the screen you opened 3D from |

![Inspecting the shop at Highscar market](releases/Strata-Hearths/Inspect.png)

If a settlement lacks a shop or place of worship, its shortcut uses a central building. A nearby institution displays its type, condition and founding year. The upper-right map faces north. Its arrow shows your heading. A selected walk appears in gold.

## Visit a different place or time

1. Run **Open Exploration.cmd** in `releases/Skelwick`. Press **Tab** or click **Map** to see your position and facing direction.
2. Click a point on the city or Walking map, then choose **3D view** in the top bar. Drag to pan without moving the marker. On the country overview, a click opens the nearest town first.
3. To compare the same spot across time, move the year slider or select a day and hour in Climate. Choose **3D view** without clicking a new point. Each town remembers your position and direction for this session. If a building, tree or other obstacle blocks the spot, you land on nearby clear ground. Inside a surviving building you can return to the same floor.
4. To follow a route, click two entrances on the Walking map or choose **Across town**, then **Start at A**. For a specific address, choose **City**, click an occupied district, select a household, then use **Walk from this home** and **Start at A**.

The world atlas, workshop and Edrin screens open the current Millennium settlement with **3D view**. These screens and independent village diagrams use separate maps. Choose a point on a Millennium city map for precise placement.

Try **3** in year 100, before Highscar has a bridge. Return in year 210 when the city has two crossings. Choose **3** again to walk across the first one.

![Highscar bridge in year 210](releases/Strata-Hearths/Bridge.png)

## Where the street meets the house

In Highscar, choose year 210 and press **6**. Walk along the paving and look at the thresholds. In the centre, the survey fills both sides of the main streets first. A house can narrow or widen towards the rear while its front stays on the street. Short stretches of wall close gaps between aligned properties where they leave paths clear.

![Houses on the paving in Highscar in year 210](releases/Strata-Hearths/Street.png)

At a T-junction, the kerb opens on the side where the lane enters. At a crossroads, each kerb ends at the edge of the intersecting street. Overlapping approaches share one opening and a continuous cobblestone pattern. The walking network still determines which routes connect.

![A multiway junction in Highscar in year 210](releases/Strata-Hearths/Junction.png)

Press **7** and walk through the gate. Here the stone wall follows the street and the garden lies between it and the house. These shortcuts stay in place when the settlement has no matching property. Shops can have paved forecourts, public buildings retain gathering space and outlying homes can stand back from the road. At cramped junctions or on difficult ground, the 3D survey may move a house off the planned line to fit it safely.

![A walled front garden in Highscar in year 210](releases/Strata-Hearths/Garden.png)

The design draws on English examples. [Oxford’s medieval core appraisal, theme 20](https://www.oxford.gov.uk/downloads/file/1751/oxford-central-city-and-university-conservation-area-character-zone-2---medieval-and-commercial-core) describes a building line along the pavement with occasional walls and forecourts. [Wallingford’s plot survey](https://www.southoxon.gov.uk/wp-content/uploads/sites/2/2020/11/Wallingford-Conservation-Area-Appraisal-Part-4.pdf#page=10) traces long plots with narrow fronts on main streets. [Archaeology on Corve Street in Ludlow](https://historicengland.org.uk/listing/heritage-gateway/results/record/2f000900-da89-446c-af1a-55ae6fb05a9d/MSA12307) gives an example of an irregular medieval building line. Strata uses its own assumptions about how often gardens occur and how density affects them.

## How neighbourhoods acquire a look

In Highscar in year 210, press **8**, then **9**. Walk a few doors along each street. Compare the roof ridges, colour of the woodwork and spacing between the windows. Click a house to see its main finish and dimensions. The shortcuts choose examples from the current settlement. In a small village they may lead to the same row or have no matching street.

![An irregular row in Highscar](releases/Strata-Hearths/Handbuilt.png)

![A more regular row in Highscar](releases/Strata-Hearths/Regular.png)

Nearby homes draw on overlapping local patterns. Roofing colours change over roughly 118 metres, wall finishes over 83 metres and window spacing over 46 metres. The plot still limits the size and outline. Individual houses have smaller variations in colour, wall lean, roof position, door carpentry and glazing. Separate decisions for each window give it some freedom within its bay. A street keeps its appearance as you move away and return.

District use and occupation influence spending. The property register supplies the last work date, condition, materials and crew skill. Richer, more recently rebuilt homes allow smaller deviations in workmanship. Local workshops pass skills between successive masters. Timber and stone reach towns using spare freight capacity.

![Mixed stands along Highscar’s river](releases/Strata-Hearths/River.png)

Broad and upright crowns, conifers and weeping trees form local groups. Weeping forms occur near the river. Each tree varies in lean, trunk width, branching and leaf colour. Grass, reeds, garden shrubs and flowers vary in smaller patches. These are visual plants in the street scene. They do not add timber to the simulation.

## Parcels and storeys

Click a house to compare its street frontage, rear width, depth and number of storeys. Depth measures the main building. The street survey fits each address between nearby land claims, road edges and the river. It samples possible depths and lets the rear corners follow separate boundaries. Some households have room for a small, single-storey rear wing. The district sets demand for floors, while the narrowest span and ground conditions limit height. These are visual rules for the survey. The population comes from the census. Address histories are reconstructed from the recorded construction phases and annual ledgers.

![Houses on the river road seen from above in year 210](releases/Strata-Hearths/Roofs.png)

Open shops can set up stalls on suitable frontages of one or two storeys. Taller shops and those without enough pavement space trade through a ground-floor hatch. Burial grounds have a stone boundary, gate and central aisle. The stall clearance includes barrels and awning supports.

![Highscar cemetery gate](releases/Strata-Hearths/Cemetery.png)

## The market after dark

Close the inspection panel to reveal the lighting and weather buttons. Try **Dusk** followed by **Rain**. Press **H** for a clear view. These settings affect the view only. The simulation keeps its selected year and weather history.

![Rain at the Highscar market](releases/Strata-Hearths/Rain.png)

## What the 3D view uses

The survey reads the valley elevation, river course and width, the selected year's road and bridge network, public building histories and household entrances. Building fronts face their street connections. Where several properties share a junction, the renderer looks for space beside the original gate. It uses 1.55 metres per map unit for this first interpretation.

Terrain and buildings load in neighbourhoods around the viewer. Nearby buildings gain joinery, shutters, window boxes, drying laundry, lanterns and signs. An institution’s age affects the plaster tint. Open shops display goods, while closed and damaged shops lose the stall. More distant blocks use simpler geometry. Up to four nearby public entrances cast lantern light. The rain effect does not model roof shelter or drainage. The skiff, clothing and displayed goods are decorative.

Seven 1,024-pixel diffuse and normal map pairs ship inside the Windows client. The game works offline. Source images come from [Poly Haven under CC0](https://polyhaven.com/license) and cover [plaster](https://polyhaven.com/a/medieval_wall_01), [stonework](https://polyhaven.com/a/castle_wall_slates), [wood](https://polyhaven.com/a/rough_wood), [roofs](https://polyhaven.com/a/roof_07), [paving](https://polyhaven.com/a/cobblestone_floor_001), [ground](https://polyhaven.com/a/grass_ground) and [paths](https://polyhaven.com/a/grass_path_2).

The renderer generates stylized exteriors. Several households can share a roof. A small sample of walkers travels along routes from homes to destinations. Their movement illustrates the network and does not advance the economic simulation. The collision model covers building footprints, market counters, trunks and river access. Small decorations and pedestrians do not block movement. The minimap uses the walking survey, so a short frontage may differ slightly from the actual 3D threshold.

## Verification

The Godot user arguments `--fps-preview <empty-folder>` run three street surveys, check movement and barriers, and verify the bridge crossing in year 210. Graphical runs also save screenshots. The seed 7 checks cover all 223 mapped entrances in year 100, 1,279 in year 210 and 8,389 in year 360. They check street alignment, gate clearance and garden wall collisions. The count describes generated lots. Only the neighbourhood around the camera is drawn in detail.
