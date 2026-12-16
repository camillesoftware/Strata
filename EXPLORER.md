# Strata · Edrin Explorer

Choose **Random village** to generate and inspect a new agricultural landscape. See [Farm valleys](FARM-VALLEYS.md) for seed examples and the separate local timeline. **Back to Edrin** returns to the recorded survey.

Open **Windows/Strata.exe**. The camera starts above Heatherwood in year 26, paused. The right panel shows the first home. Use **Planet** to see where the settlement lies in the world.

## Follow a place through time

1. Press **House**. Check the date of construction and the people living here. Select the hearth or bed to read about it.
2. Drag the year slider from 26 to 185. The original timber building remains in place. The family occupying the address changes. The plan adapts to the roster. The date of construction stays at 26.
3. Press **Village**, choose **Reverse** and watch the settlement shrink. Pause and move one year at a time with **−1** and **+1**. A later building selected before rewinding will disappear before construction. Leave the selection alone and it returns when you advance to a year in which it exists.
4. Press **Fields** and click a strip. Compare the household responsible, harvest and estimated area across years. Field geometry can change. **Focus selection** recentres the camera.

## Controls

| Action | Mouse | Keyboard while the map has focus |
| --- | --- | --- |
| Pan | Drag with left, middle or right button | W A S D or arrows, Shift for faster movement |
| Zoom | Wheel over the point of interest, or use − and + | − and +, including the keypad |
| Inspect | Click a marker, label, land cell, field, garden, building, room or furnishing | Enter selects at the crosshair |
| Go closer | Double-click an element or choose Focus selection | Shift + Enter at the crosshair |
| Return to planet | Planet | Home |
| Change year | Slider or −1 and +1 | [ and ] |
| Play or pause | Play, Reverse, Pause at 1, 2 or 5 years per second | Space toggles forward play and pause |
| Make more room | Hide info | Escape pauses playback first, then toggles details on the focused map |

Click the map to restore keyboard focus after using a menu. Choose a settlement from the top bar to travel there. **Planet**, **Region**, **Fields**, **Village** and **House** are shortcuts on one continuous map. House opens the selected occupied home or the first available one in the settlement. **Auto roofs** reveals rooms at close zoom. **Hide roofs** opens all homes. **Show roofs** keeps the exteriors visible. Use **World atlas** to return to terrain layers, generation and the workshop. **Explore Edrin** returns to the playback map.

## What the timeline represents

These 160 annual observations come from one deterministic run of the Edrin Generations simulation, seed 5062, centred at −16.33250803°, −139.69979153°. The map covers the planet with detailed settlement history in the highlighted 400 × 200 km survey. Elsewhere, picking uses planetary samples. Outside the survey the detailed control for inspecting a new region is **World atlas → Survey this region**. A custom world or workshop save has its own history and does not replace this recording.

The history spans 56 settlement sites including abandoned places. It begins with 1,712 residents in year 26 and ends with 4,798 in year 185. Heatherwood grows from 56 residents to 158. Other year-185 examples in the settlement archive are independent simulations. Differences in the populations are expected.

Seeking reads a stored annual state. It never charges production again, changes an existing save or overwrites a branch. Playback stops at the ends of the recording. The map holds its position when the date changes. Buildings are followed by plot ID, field holdings by their survey cell and gardens by their recorded bounds within a district. An item missing from an earlier year cannot supply later residents or documents. The inspector falls back to a broader view if a feature does not exist. Rooms and furniture illustrate the recorded household. Field areas are estimated from labour and crop type and drawn within the recorded square kilometres. Boundaries and connecting tracks are reconstructed. The older archive still uses the compact diagram. See [Farmland](FARMLAND.md).

## Reproduction in the source project

- `node --test tools/village-timeline.test.js` decodes every annual observation, checks food and population totals, rejects damaged indexes and inspects chronology.
- `node tools/export-village-timeline.js --verify` repeats the underlying simulation and compares each uncompressed annual page. Each year is an independent gzip member in `clients/godot/edrin_timeline.bin`. The client keeps a rolling cache of five decoded years.
- A standalone native run with `--headless -- --explorer-test` checks selection, camera, chronology and concealment. The complete Windows build check also runs the journey. Use `-- --atlas` to launch at the old planet view.
