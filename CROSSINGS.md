# Strata · Check a crossing

The [example surveys](_bmad-output/strata-crossing-examples-1.3.zip) contain the same planet and centre at three different extents. Extract the files before opening them. Use the current native client from [the run guide](SURVEY.md) for the full inspector. The [browser atlas](survey.html) still runs the original 400 × 200 comparison offline.

## Start at the strait

1. In **Selection**, choose **Western strait**, seed **5062**, and **Survey · 400 × 200 km**. Choose **Generate land**. Alternatively, use **Saved surveys → Verify file** and open `strait-400x200.strata`.
2. Expand **Planet samples**. Each row names a sample, its column and row, coordinates and height. The two resolutions cover the same area. At 720 pixels the dry samples share an edge. At 1,440 the dry cells touch only diagonally. Neither view confirms a walk.
3. Choose **Strait · 29000 → 51000**. The dashed line joins endpoints. Select **Check route** to search the local walking graph. **Inspect barrier** takes you to sea cell 32200. A barrier on a straight line alone cannot rule out a detour. The search exhausts all reachable ground inside these bounds.
4. Choose **Corridor · 11220 → 6474**. Check again, then use **Next step** and **Previous step**. The solid route follows 54 legal steps, taking 1,375 minutes. This is walking potential on physical land. No road is built and no traveller moves.
5. Choose any cell with the pointer, map arrows or **Cell number**. Set either endpoint with **Use selection**, or enter its number directly. Enter in an endpoint checks the route. Changing either endpoint or the active bounds clears the previous verdict.

For a separate direct-edge comparison, open the original rift JSON. Cells 6021 → 6421 take 33 minutes. The river at 14538 blocks the direct 14537 → 14538 step. These numbers are specific to that survey.

## Inspect boundaries

**Inspect bounds** changes the cells available to the walking search. Outside cells are striped. The displayed area separates land from sea and lakes. Streams and rivers occupy terrain cells. The inspector reports water crossing the boundary, with the largest inlet listed first. A source beyond the measured survey has no known upstream cell ID.

- **Valley at selection** centres a 25 × 20 km rectangle, clamped at the survey edge. Choose cell **9240** in the default strait for the measured 500 km² example. The largest incoming link is 8427 → 8028. **Inspect inlet** selects its receiving cell.
- **Island group** includes four-neighbour components completely bounded by known sea. A coast that continues beyond the measured area remains unclassified.
- **Custom shape** accepts up to 64 rectangles. Enter zero-based column, row, width and height. Join rectangles with a slash. The example `28,13,25,20 / 28,13,40,10` covers 650 km² after removing overlap. Separated rectangles stay disconnected unless legal steps link them.
- **Full survey** returns to all measured cells. Inspection bounds, routes, zoom and pins are session views. A saved package preserves the full physical grid and applied terrain settings.

Zoom preserves identity. **Use as new centre** only stages coordinates. Edit the latitude or longitude and choose **Generate land** to create another survey. Save your current survey first if you need to return to it.

## Generate and verify regional packages

The 400 × 200 km case retains the original physical version and identity. Country and large maps use physical version 2 inside the same package container. Each has a continuous one-kilometre grid with a 64 km upstream buffer. Only compare shared links within one coordinate system. Separately recentered surveys do not automatically connect.

```powershell
dotnet build Strata.slnx -c Release
$cli = 'src/Strata.Generator/bin/Release/net10.0/Strata.Generator.dll'
dotnet $cli --region Selection 5062 -8 -126.75 200x140 country.strata
dotnet $cli --region Selection 5062 -8 -126.75 600x400 large.strata
dotnet $cli --inspect Selection large.strata
```

Choose a fresh destination for each run. Use the current reader for physical version 2. The earlier 1.2 verification kit covers its three original v1 examples. See [package rules](SURVEY-PACKAGES.md), [measured results](_bmad-output/implementation-artifacts/1-3-verification.md) and [the playtest sheet](_bmad-output/implementation-artifacts/crossing-playtest.md).
