# Strata · Save and reopen physical land

**Story 1.3 update.** [The crossing guide](CROSSINGS.md) covers two additional physical version 2 layouts, 200 × 140 and 600 × 400 km. The same package container supports them in the current native client. The original version 1 examples below remain compatible.

A **.strata** package keeps the exact physical grid and its setup together. Land without any possible settlement is valid. This format is for one 400 × 200 km physical survey and its rules. It contains no active campaign, private history, reference future or branch.

## In the native client

1. Choose the creation view before generating or importing. **Selection** is the default. **Discovery** conceals results and masks the input path. **World builder** adds terrain controls. Changing views clears the displayed land and comparisons. Save a copy first if you want to keep the current result.
2. Choose a preset. **Protected shoreline** fixes sea level and continent separation. A package with that restriction keeps it on import. A different verified source can replace the current setup.
3. Choose **Generate land**. In World builder, change rules under **Terrain rules** and generate again. The save action becomes available when the map and applied draft agree. Typing in a proposed-value box takes effect only after pressing the corresponding rule action.
4. Open **Saved surveys**, enter an existing writable folder and choose **Save new copy**. The generated name contains a random identifier. Save always creates a new file. A visible survey without a connected start reports that condition separately.
5. Enter a path to a .strata package or canonical original .json and choose **Verify file**. Review the version, contents, date when available and effective view. **Keep current** or Escape cancels. **Open verified copy** replaces the draft. The original remains intact. For a damaged copy, keep it for diagnosis and try the last verified file.

The effective view is the more restrictive of the saved limit and local choice. A Selection export cannot regain World builder access on import. Reopening a builder package in Selection makes its rules read-only. To edit those rules, choose World builder and verify the original builder package again. A new generation in Selection uses its current preset. The input view controls the game interface. A person with direct access to the package bytes can inspect the underlying data. Checksums detect damage and do not authenticate the author.

### Reproduce a seeded regional rule

Choose **World builder → Terrain rules → Soil depth → Seeded ranges**. Add order 2 with bounds 120–140% and seed 7. Then add order 1 with bounds 25–35% and seed 0. The inspector lists both draws, sorted by order. The largest order supplies the active value. Duplicate orders fail without changing the draft.

A range includes both endpoints. Each draw starts its own random sequence from its declared unsigned seed. A fixed regional pin replaces the list. **Inherit world** removes the local overrides. **Undo rule** restores the previous state in this editing session. **Lock** fixes the regional result while the world default can still change. Unlock a personal lock to edit again. Imported presets keep their protected fields. The file retains applied values, provenance and ordered draws. Undo history, uncommitted text, map pins and keyboard preferences are local to the session.

## From a terminal

Run from the project root with the .NET 10 SDK. Choose fresh destination names. The [browser atlas and legacy tools](SURVEY.md) still use canonical v1 physical JSON.

```powershell
dotnet build Strata.slnx -c Release
$cli = 'src/Strata.Generator/bin/Release/net10.0/Strata.Generator.dll'
dotnet $cli 5062 0 ocean.json
dotnet $cli --pack Selection ocean.json ocean.strata
dotnet $cli --inspect Selection ocean.strata
dotnet $cli --pack Discovery ocean.json survey.strata
dotnet $cli --inspect WorldBuilder survey.strata
dotnet $cli --pack WorldBuilder _bmad-output/worlds/5062-rift.json custom.strata tools/example-survey-rules.json
dotnet $cli --inspect WorldBuilder custom.strata
```

The discovery example prints neutral package details. CLI destinations are user-supplied. Choose a neutral file name for concealed land. A command returns zero for a successful physical save regardless of settlement suitability. A failure returns a nonzero code. To verify raw JSON use `--verify`. To check a package use `--inspect`.

The optional [recipe](tools/example-survey-rules.json) is accepted only for WorldBuilder. `World` and `Pin` need a whole-number `value`, `Range` needs `min`, `max`, `seed` and positive `order`, and `Lock` needs only the field. Use the declared [terrain fields and bounds](src/Strata.Contracts/TerrainRules.cs). Up to 32 ordered ranges per field are supported. Use a fresh source to change an immutable preset.

## Transfer and verification

The [offline check bundle](_bmad-output/strata-offline-check-1.2.zip) contains three example packages, a verification script and the framework-dependent command-line reader. Use Windows with the .NET 10 runtime installed. No Godot, network or source tree is needed to verify these examples.

Extract the bundle and run the following in its folder under the machine's normal PowerShell policy.

```powershell
.\verify-offline.ps1
```

The check reports host, region identities, counts, package sizes and elapsed times. It compares the SHA-256 of every regenerated physical component, including positions and paths, with the original JavaScript output. It also checks the package itself is unchanged. For machines that disallow local scripts, the equivalent direct reads are available individually.

```powershell
dotnet .\bin\Strata.Generator.dll --inspect Selection .\surveys\rift.strata
dotnet .\bin\Strata.Generator.dll --inspect Selection .\surveys\basin.strata
dotnet .\bin\Strata.Generator.dll --inspect Selection .\surveys\ocean.strata
```

Compare the `sha256`, `id`, `sites`, `corridors` and `start` fields with [the expected results](tools/verify-offline.ps1). For a fresh kit, build Release and run `tools/prepare-transfer.ps1`. For integration tests set the .NET Godot editor directory as described in [the run guide](SURVEY.md) and run `tools/check-native.ps1`.

## Compatibility boundary

The fixed container starts with eight ASCII bytes `STRATA01` and a little-endian 32-bit header length. The canonical UTF-8 JSON manifest is limited to 128 KiB. It records the allowed view, created UTC date, independent versions, built-in content, geographic centre, projection, units, extent, buffer, field definitions, resolved settings, physical identity, payload size and SHA-256. The physical component is limited to 32 MiB. The final 32 bytes are the SHA-256 of everything preceding them. There are no nested file paths to extract.

The reader stages the file in memory, checks both digests, validates the setup, regenerates the region offline and compares the complete canonical manifest and terrain bytes before opening. A mismatch stops import. A new save is written beside its destination, flushed and checked before an exclusive move. An interrupted stage is never offered as a complete package.

See [the verification record](_bmad-output/implementation-artifacts/1-2-verification.md) for completed checks and limitations.
