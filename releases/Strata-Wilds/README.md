# The woods and mines of Skelwick

[Explore the six illustrated woodland stops](Woodlands.html) or [compare earlier forest and mine builds](Comparison.html).

In a packaged Windows copy, run **Open forest and mines.cmd** with the Windows folder beside it. This standalone visit starts in the woods outside Skelwick in year 100. Allow a moment for the valley to generate. All art runs locally.

For a source checkout, use Godot 4.8 .NET and the .NET 10 SDK. Set `GODOT_DIR` to the Godot installation folder containing `GodotSharp`. Run `dotnet build clients/godot/Strata.csproj` and then `godot --path clients/godot -- --wilds` from the repository root, using your Godot .NET executable for `godot`. Run `godot --headless --path clients/godot -- --wilds-smoke` for automated checks. The repository excludes the compiled Windows folder.

The seven texture pairs in `clients/godot/Surfaces` are from [Poly Haven under CC0](https://polyhaven.com/license). See the [first-person notes](../../FIRST-PERSON.md) for individual asset links.

| Key | Action |
| --- | --- |
| WASD, Shift, mouse drag | Walk, run, look around |
| F1 | Visit the next woodland or clearing |
| P | Show nearby plant names |
| F2 | Visit the next local mine |
| F3 | Visit the natural cave |
| F | Enter at a tunnel mouth or leave near the entrance |
| E | Load at the working face or unload near the entrance |
| Esc | Return outside from underground |
| 1 | Return to the market from outdoors |
| Tab | Close the standalone visit |

You start beneath beech and oak. Tap **F1** once for the pines, twice for the worked wood or three times for the clearing. Continue to the willows and the spruce stand. There are 18 stops in this valley. The lower banner names the two most common tree species sampled within 55 metres of the nearest woodland stop.

For the mine, press **F2** and **F**. Walk down the rails until you see the loading prompt. Press **E** to load the cart and turn back toward daylight. Walk back up the track and press **E** to unload. Press **F** to go outside. Use **F3** and **F** to explore the cave.

The iron mine produced 236 loads in this year's simulation. You can retrace those deliveries during this visit. Hauling progress resets when the visit closes. The city's annual stock, trade and reserves already account for the output.

Look up at the [crowns](Views/Crowns.png) and follow the [forest path](Views/Forest.png). In the [mine](Views/Mine.png), leave the rails to walk behind a [rock pillar](Views/Working.png), then return to the track for the [loaded cart](Views/Haul.png). The [natural cave](Views/Cave.png) has a separate entrance.
