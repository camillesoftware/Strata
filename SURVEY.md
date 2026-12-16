# Strata · Physical survey

**Story 1.2 update.** [Save and reopen customized surveys](SURVEY-PACKAGES.md) in the native client. Choose **World builder** to edit rules. The original v1 workflow below still applies to unedited JSON. Use **Save new copy** for a .strata package that retains an edited setup.

Open [survey.html](survey.html) offline to inspect a crossing. The [original atlas](index.html) and existing campaign tools remain available. The [visual specification](<_bmad-output/planning-artifacts/ux-designs/ux-rpg game-2026-12-15/DESIGN.md>) and [interaction specification](<_bmad-output/planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>) describe the larger game.

## Check a route in the browser

1. Leave **Western strait** selected. The dashed line joins two endpoints. Read the two sample grids beneath the map, then choose **Check local route** or focus the map and press **R**.
2. Choose **Inspect barrier**. Cell 32200 is 6 m below sea level. The exhaustive local walking search rules out a path between the endpoints inside this survey. No conclusion follows about routes beyond its edge.
3. Choose **Inland** in the route list. Check the route and expand **Walking directions**. Each row reports the actual step cost.
4. Use arrows, Shift with arrows, Enter for cell entry and Escape to fit. Click to inspect or Shift-click to set B. **Use selection** sets either endpoint from the keyboard. Options change text, density, contrast and the check key for this session.
5. **Save land** downloads the current physical file. **Open survey** reads a local v1 file. **New survey** proposes the selected cell as a new centre. Save first to retain the current land. Zoom keeps the original identity.

## Generate v1 land without the editor

Use Node 24 or the .NET 10 SDK from the project root. Pick a new output path for each generation. The JS writer requires a filesystem supporting hard links. Both accept isolated land. The original `prepare.js` still requires a connected start.

```powershell
node save-survey.js 5062 0 ocean.json
node save-survey.js --verify ocean.json
dotnet build Strata.slnx -c Release
$generator = 'src/Strata.Generator/bin/Release/net10.0/Strata.Generator.dll'
dotnet $generator 5062 5 valley.json
dotnet $generator 5062 -8 -126.75 strait.json
dotnet $generator --verify valley.json
```

The seed is an unsigned 32-bit integer. Supply a setting index from 0 through 10, or latitude then longitude in degrees. Examples 0, 5 and 9 select ocean, rift and basin. The native reader verifies a canonical v1 physical file by regenerating it from its header and comparing all bytes. A reformatted file, edited preview or historical save will fail this check. Keep the source and use its original reader.

## Native survey client

Set `GODOT_DIR` to the extracted Windows Godot 4.8 stable .NET folder containing the console executable and `GodotSharp`. The client uses the bundled local packages. The simulation and generator build separately. The following check runs without a visible window.

```powershell
node --test
.\tools\check-native.ps1
```

The script builds both projects, checks parity with JavaScript, writes two new physical surveys into a unique temporary directory and opens them in headless Godot. It prints the evidence location. With Chrome and Playwright already available to Node, `node tools/check-atlas.js` also checks the browser companion.

For an interactive session, open `clients/godot/project.godot` in the .NET editor after building. **Generate land** uses seed 5062 and the rift coordinates by default. **Saved surveys** opens a canonical local JSON path without replacing the draft. On the map use **C** or Shift-click to pin a comparison. Change the binding in Options. A square marks the pin and a circle marks the selection.

Under **Terrain rules**, select **Sea level**, type 50 and choose **Pin region**. Set the world value to 25. The region stays at 50 m. **Inherit world** reveals 25 m and **Undo rule** restores 50 m. A lock retains the regional value through parent edits. Unlock leaves a pin in place. Choose **Generate land** to compute a new preview. Edited terrain stays in memory. The v1 writer refuses edited previews. No residents, elapsed history or roads are created.

See the [verification record](_bmad-output/implementation-artifacts/1-1-verification.md) for measurements and open checks.
