---
title: 'Game Architecture'
project: 'rpg game'
date: '2026-12-15'
author: 'Admin'
version: '1.0'
stepsCompleted: [1, 2, 3, 4, 5, 6, 7, 8, 9]
status: 'complete'
engine: 'Godot 4.8 .NET'
platform: 'Windows PC'
simulation: 'C# / .NET 10'

# Source Documents
gdd: '_bmad-output/planning-artifacts/gdds/gdd-rpg game-2026-12-15/gdd.md'
epics: '_bmad-output/planning-artifacts/gdds/gdd-rpg game-2026-12-15/epics.md'
brief: '_bmad-output/planning-artifacts/briefs/brief-rpg game-2026-12-15/brief.md'
---

# Game Architecture

## Executive Summary

Strata’s design pairs a standalone C# simulation with an offline generator and a Godot 4.8 .NET client for Windows PC. Players can import a world created on another computer, explore independent histories and choose how much to automate, from a whole civilization down to one shipment. The first milestone is a reloadable physical survey that other games can reuse, verified against the existing JavaScript prototype.

## Document Status

**Complete · Version 1.0 · 15 December 2026**  
All 9 GDS architecture steps are complete. The modular design covers 11 core systems, 12 decisions, five shared standards and nine implementation patterns. Implementation starts with [Epic 1](#implementation-handoff).

---

## Project Context

### Game overview

Strata is an offline world simulator for multiple games. The first game is a top-down 2D RPG. A resident investigates physical evidence, learns how a place changed and can alter a later outcome on a second run. A world builder can inspect the causes in full.

The first deliverable is a saved physical survey that another game can use independently of the RPG’s calendar, plot, population and optional magic. Keep the simulation independent of rendering. Preserve positions, elevations, entrances and distances for possible future 3D exploration.

### Technical scope

Target single-player PC play with keyboard and mouse, Windows as the measurement platform and Steam as the intended destination. Creation and play work offline. Generation can run without graphics. Essential clues work without a language model. No multiplayer service is required. Overall complexity is very high.

### Core systems

| System | Complexity | Design reference |
| --- | --- | --- |
| Planet, regional geology, survey identity and crossings | High | E01 |
| Search, locked regeneration, direct edits and watershed effects | Very high | E02 |
| Climate, hydrology, erosion and living ecosystems | Very high | E03 |
| Configurable arrivals, households, kinship, inheritance and migration | High | E04 |
| Construction, settlement growth, roads and persistent remains | High | E05 |
| Labour, agriculture, ownership, freight and balanced accounts | Very high | E05 |
| Discovery, teaching, mastery and loss of knowledge | Very high | E06 |
| Institutions, authority and optional magic | High | E06 |
| Historical evidence, checkpoints and independent futures | Very high | E07 |
| Resident movement, dialogue, NPC decisions and interventions | High | E08 |
| Reuse, portable worlds, streaming and long-running simulation | Very high | E01, E07, E09 |

### Local generation and portable worlds

Support both local creation and generation on a separate, more powerful computer. A creator can generate centuries of history without graphics, validate a chosen starting date and export a compressed package. A player can import it offline and continue from that date without replaying earlier centuries. File transfer is sufficient. Hosting, a gallery and Workshop integration are optional future work.

| Export | Starting state |
| --- | --- |
| Physical world | Saved survey with terrain, rock, water, climate and resources |
| Natural world | Physical world plus pre-settlement ecological and landscape changes |
| Civilized world | Populations, settlements, institutions, trade and history to date |
| Playable world | Clean resident starting state, evidence and pending activity |
| Scenario | Starting world plus rules, permitted edits, objectives and visibility restrictions |

Preserve the imported original. Give each playthrough its own writable history. Keep a no-player reference future separate from ordinary player exports. Exclude private notes and restrict player views to discovered facts. A package must preserve the state needed to continue, including cargo in transit, unfinished work, water changes and pending events. Include seeds, settings, edits, rule versions, content requirements and measured hardware guidance where available. Validate integrity and compatibility before loading and explain any missing requirements.

**Transfer test.** Export one playable present on the creator machine and import it on a different PC. Check the starting date, inventory, evidence and unfinished shipment. Compare an uninterrupted control run with a resumed run under identical choices. Intervene in a separate copy and verify the shipment changes exactly once while an unrelated weather event, the original package and the control history remain intact.

### Technical requirements and measurement

The existing JavaScript prototype provides two verified seed-5062 surveys of 400 × 200 km each. Both pass the loader and runoff checks. All 14 planet and territory tests passed on 2026-12-15. The approximately 28,000 km² country is the smaller comparison case. The 240,000 km² playable world remains a target. E01 requires a large physical save and reload, evidence across survey edges and confirmation of one passable and one blocked route on local terrain.

The GDD proposes an eight-core Windows PC, 32 GB RAM and an SSD for initial measurements. This is an unverified reference configuration. Record actual hardware, build, seed and settings. Measure generation separately from import, memory in play and continued simulation on the receiving PC. Player minimum specifications remain open.

| Workload | Proposed budget or check |
| --- | --- |
| Valley authoring | Median under 30 seconds across five cold surveys. Field preview p95 at most 250 ms over 100 selections after loading. |
| Resident view | 1080p at 60 FPS, p95 frame time at most 16.7 ms over ten minutes including a district crossing. |
| Scale | Three seeds at both country sizes with matched density. Record population, time per decade, peak memory and save growth. Trial Long history limits are 24 GB peak and 72 hours. |
| Recovery | Checkpoint every five simulated years or 15 real minutes, whichever comes first, and on manual pause. Test three interruptions. Restore the smaller country to an inspectable state within 60 seconds. |
| Distribution | Measure package size, import time, peak memory, regional loading and ongoing simulation speed independently of generation. Establish player budgets from measurements. |

### Complexity drivers

- Use a consistent location from planet to interior. Resolve crossings from saved local ground. Follow downstream consequences beyond the edited area.
- Run physical, ecological and social processes at different intervals on a common clock. Preserve observable outcomes across zoom, acceleration, saving, inspection and changes in loaded regions.
- Track origins and conserve water, goods, labour, payments and unique objects. A diversion can raise farm output, close a ferry and change who can afford a teacher.
- Keep world facts, surviving evidence, NPC beliefs and the resident journal distinct. Restore a clean present independently of previous playthroughs and the reference future.
- Resolve editable defaults, local overrides, locked facts and scheduled changes explicitly. Label any approximation that changes outcomes as a separate rules variant.

### Technical risks and architectural direction

Centuries of records can exceed memory and storage budgets. Compress history while preserving evidence and its origins. Stream regional detail and verify that distant journeys retain elapsed time and cargo. Parallel scheduling can change event order. Compare repeat runs across machines and verify that unrelated events remain stable. A workstation-generated world may still be costly to advance on a player’s PC.

Game clients present and inspect the world. The simulation advances nature, society and time. Persistence preserves terrain, configuration, events and independent histories. Preserve existing saves and use the prototype as a comparison before any migration.

### Reusing one world across games

Strata’s primary product is the reusable world simulation. The first top-down 2D RPG is one application. A settlement game can start from the same land with its own population. A future 3D or VR client can explore the same dated history as the RPG when both support the same rules and spatial detail.

**What changes when a game loads a world?**

| Change | What the game reuses | What the game creates |
| --- | --- | --- |
| Replace tiles with 3D models or a VR view | The same world, date, history and physical state | Visual assets, controls and interaction feedback |
| Add a goal or change the player’s role | A compatible starting state and its past | A scenario and an independent playthrough |
| Change rules from today onward | The original history through the chosen date | A branch that records when the new rules take effect |
| Change an earlier cause, such as removing magic from a society founded by mages | Unaffected land and any compatible earlier checkpoint | A new history computed from the earliest affected point |

Keep world data, game rules, scenarios, presentation assets and modifications separately identifiable and versioned. Record the source world, starting date and applied modifications for each branch. Explain incompatible combinations before starting. Keep an imported original available for other games.

**Physical detail.** Use stable place and object identities, real units and a shared coordinate reference including elevation. Record the surveyed resolution and which details are known. As buildings and interiors enter the simulation, preserve dimensions, floors, openings, stairs, materials, item locations and dated alterations. A client may add decorative detail. Only the shared world determines whether a passage exists, a door is locked or an object can be recovered. If an older survey lacks required detail, offer an explicit refinement in a separate copy or explain the limitation.

**Acceptance checks.** For E09, load the same saved land in the RPG and a settlement game. Compare terrain, water and crossing coordinates, then change one settlement and verify the other game and original survey remain untouched. For a future spatial client, open the same sanctuary at the same date in tile and 3D views. Verify that both show the same blocked doorway, accessible stairs and single recoverable object. Recover it, save and switch views. The object must remain in the same person’s custody.

The first milestone remains a reloadable physical survey. Detailed interiors, 3D rendering, headset controls and VR performance testing belong to later work.

## Engine & Framework

### Selected engine

Use [Godot 4.8 .NET for Windows](https://godotengine.org/download/windows/) for the first 2D client and an independent C# library targeting .NET 10 for the simulation. Both the standalone generator and the client call the same library. A creator can run generation on a machine without the editor or a display. A future client can read the documented world format without loading a Godot scene. To continue a live history it also needs a compatible simulation runtime.

### Project initialization

Start with a blank Godot .NET project for the client when implementation begins. The [2D C# starter reviewed](https://github.com/Neroshi/game-base-2D-csharp) includes menus and a node-based save system. Strata needs saves that work with no scene loaded. Keep the separate simulation library and console generator outside the Godot project tree. Reference the library from both applications. Keep existing JavaScript tools, fixtures and saves available throughout migration.

**Version check on 2026-12-15.** The [Godot 4.8 C# requirements](https://docs.godotengine.org/en/4.8/tutorials/scripting/c_sharp/c_sharp_basics.html) specify .NET 10 or later. Target `net10.0` for its long-term support and compatibility with the selected editor. [Microsoft’s support table](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) listed runtime 10.0.16 as the current .NET 10 patch. The development machine reported SDK 10.0.102 and runtime 10.0.2. Record the actual SDK and runtime for each benchmark. Use a current serviced patch for release validation and matching Godot 4.8 .NET export templates. Verify a Windows export on a clean player machine before release.

### Engine-provided architecture

| Concern | Godot client | Shared world |
| --- | --- | --- |
| Rendering | Start with the Compatibility renderer, tile layers, sprites and UI controls. Profile on the player PC. | Supply measured terrain, object identities and visibility appropriate to the viewer. |
| Physics | Use 2D queries for selection and local feedback. | Resolve passability, occupancy, elapsed time and the consequences of travel. |
| Audio | Mix weather, footsteps and work sounds through separate buses. | Supply dated events with accessible text equivalents. |
| Input | Map remappable actions to player requests. | Validate actions against current resources, knowledge and permissions. |
| Scenes | Load the atlas, district and interior views as needed. | Keep time, residents and in-transit goods independent of scene lifetime. |
| Build | Use [Windows export](https://docs.godotengine.org/en/4.8/tutorials/export/exporting_for_windows.html) for the client. | Build and test the C# library and generator independently using the .NET SDK. |

### Integration and migration

The twelve decisions below define scheduling, randomness, spatial resolution, storage, recovery and client access. Before replacing any working prototype feature, compare its saved state and observable results with the replacement. Record the exact package schema and rules versions in the first exported format and its test fixtures. Preserve the original JavaScript saves during conversion.

**First integration check.** Load the same seed-5062 survey through the console and the 2D client. Compare world identity, water balance, routes and crossing costs with the JavaScript baseline. Once history is available, apply identical dated actions in both hosts. Compare resulting world facts while changing only the frame rate, zoom and active scenes. Opening or closing a view must never advance the clock or consume simulation randomness.

## Development Environment

### Prerequisites

Use PowerShell and Node.js for the existing prototype checks. The verified baseline used Node.js 24.13.0. Use the .NET 10 SDK for the independent solution. When adding the client, use the Windows x64 edition of Godot 4.8 with .NET support and matching .NET export templates. The generator must build without the editor. Keep world packages, user saves and local credentials outside the source tree.

### AI tooling

Include GoPeak and Context7 as optional developer tools. Neither participates in world generation, tests of game rules, player builds or world packages. These setup notes were checked against the upstream instructions on 2026-12-15. Installation and live integration tests are pending.

#### GoPeak for editor inspection

[GoPeak](https://github.com/HaD0Yun/Doyunha-Gopeak#quick-start) can inspect scenes, launch the project and capture debug output. Its published requirements include Godot 4.x, Bun 1.3.3 or newer and an MCP client. Compatibility with the 4.8 .NET editor on Windows is unverified.

1. Install Bun and download the [GoPeak v2.4.1 release](https://github.com/HaD0Yun/Doyunha-Gopeak/releases/tag/v2.4.1) archive and accompanying SHA-256 file. In PowerShell, run `Get-FileHash -Algorithm SHA256 -LiteralPath .\gopeak-2.4.1.tgz` from the download directory. Compare the digest with the published checksum before proceeding.
2. From that directory run `bun add -g (Resolve-Path -LiteralPath .\gopeak-2.4.1.tgz).Path`. Register a local MCP server named `godot` with command `gopeak` and no arguments. Set its environment variables `GODOT_PATH` to the absolute path of the Godot 4.8 .NET executable and `GOPEAK_TOOL_PROFILE` to `compact`.
3. Use a disposable C# project first. Inspect its scene tree, run it, retrieve a known debug message and stop it. Verify the results against the editor and check for unexpected file changes. If these checks fail, leave the integration disabled and continue with the editor and .NET CLI.

#### Context7 for documentation

The [Context7 setup CLI](https://github.com/upstash/context7#installation) requires Node.js 22.13 or newer. Node.js 24.13.0 was detected locally. Run `npx ctx7 setup`, select MCP mode for the development client and complete authorization. Keep credentials in the developer environment. Verify the connection by requesting the Godot 4.8 C# prerequisites and comparing the result with the versioned official documentation linked above. Use public library names and versions for queries. Keep private world data local.

### Setup commands

Run the [prototype checks](#evidence-and-limits) first. At the start of C# implementation, run the following PowerShell block once from the repository root. It creates a solution, five libraries and a console host. It stops if the solution or a target module already exists. For an existing checkout with the solution already initialized, use only `dotnet build Strata.slnx --configuration Release`.

```powershell
$ErrorActionPreference = 'Stop'
function Invoke-StrataDotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) { throw "dotnet failed with exit code $LASTEXITCODE" }
}
$modules = 'Contracts','Core','Simulation','Storage','Diagnostics','Generator'
if ((Test-Path 'Strata.slnx') -or (Test-Path 'Strata.sln')) { throw 'Open the existing solution instead.' }
foreach ($module in $modules) {
    if (Test-Path "src/Strata.$module") { throw "Existing module: $module" }
}
Invoke-StrataDotnet new sln --name Strata --format slnx
foreach ($module in $modules) {
    $name = "Strata.$module"
    $template = if ($module -eq 'Generator') { 'console' } else { 'classlib' }
    Invoke-StrataDotnet new $template --name $name --output "src/$name" --framework net10.0 --no-restore
    Invoke-StrataDotnet sln Strata.slnx add "src/$name/$name.csproj"
}
$references = [ordered]@{
    Core        = @('Contracts')
    Simulation  = @('Contracts','Core')
    Storage     = @('Contracts','Core')
    Diagnostics = @('Contracts','Core')
    Generator   = @('Contracts','Core','Simulation','Storage','Diagnostics')
}
foreach ($source in $references.Keys) {
    foreach ($target in $references[$source]) {
        Invoke-StrataDotnet add "src/Strata.$source/Strata.$source.csproj" reference "src/Strata.$target/Strata.$target.csproj"
    }
}
Invoke-StrataDotnet build Strata.slnx --configuration Release
```

The six empty projects built successfully in a temporary directory using SDK 10.0.102 with external package sources disabled. This verifies the initial dependency structure only. No simulation logic, editor integration or game content is generated by these commands.

When the first graphical view is needed, create a blank Godot .NET project in `clients/godot` with the Compatibility renderer. Add a C# script to generate the client project. Reference the shared assemblies from the client, keeping Godot dependencies out of the standalone solution. Load the same survey in both hosts before implementing editing. Activate the optional tools only after their setup checks succeed.

## Architectural Decisions

### Standing direction for all systems

Support the deepest coherent simulation and let the player delegate as much of it as they like. A fully automatic run needs no setup beyond choosing to start. An expert can inspect and change individual settings without having to configure unrelated systems. The same rules apply to both. Simulation detail, player control and graphical quality are independent choices.

For every new system, define what happens automatically, what can be overridden, who has authority, when a change takes effect, how to restore automatic control and how the result can be explained. Keep the controls available even when a preset hides them initially. Prefer meaningful interactions and measurable consequences over adding settings that have no observable effect.

### Decision 1 — Configurable hybrid simulation

**Confirmed on 2026-12-15.** Creators can choose simulation detail by system and region. This lets one world track individual residents and shipments while modelling forests and animal populations in groups. The choice belongs to the world’s rules and remains independent of the client, camera and hardware.

| Preset | Intended use |
| --- | --- |
| Maximum fidelity | Use the finest supported detail throughout the world. Measure the cost before promising a playable scale. |
| Balanced | Track residents and important transactions individually while grouping selected environmental processes. |
| Lightweight | Use more grouped processes to reduce work while preserving the facts required by the chosen game. |
| Custom | Set detail independently for people, animals, vegetation, markets, water and historical records, with regional overrides. |

Save the resolved settings and rule versions with each history. On import, preserve them. A slower PC can lower drawing detail without altering the world. If a proposed simulation change could affect outcomes, explain its effects and offer a labelled branch from the first affected date. Keep the original available. A game requiring a named witness cannot infer that person’s past from a population count alone.

At a regional boundary, account for each transfer once. Preserve any identity, obligation and custody needed for play. For example, a named carrier entering a region with aggregated markets still owns or carries the same cargo until a recorded transfer occurs.

**Acceptance check for E07 and E09.** Replay one shipment with identical inputs and settings while keeping the map open, closing it and following the carrier across a regional boundary. Compare arrival time, custody, balances and an unrelated weather event. Repeat after saving in transit and resuming on another machine. Require identical outcomes within the same rules. Exercise an explicit change of simulation detail in a separate branch and verify the original remains unchanged.

### Decision 2 — Hybrid modular storage

**Confirmed on 2026-12-15.** Keep world components separately addressable on disk and bundle a selected starting state into one portable file for distribution. This lets a creator share a world once and players start independent games without copying every unchanged region.

| Component | Storage rule |
| --- | --- |
| Physical survey | Preserve a shared original. Index terrain by region so a client can read a selected area independently. |
| Natural and human history | Retain dated checkpoints and archives. Keep the starting present separate from the no-player reference future. |
| Rules, scenarios and modifications | Record the source world, versions, settings, dependencies and effective dates. |
| Player timelines | Each branch points to its starting checkpoint and saves only new or changed records and regions. Keep shared data while any retained history depends on it. |

**Recovery.** Preserve the prototype’s checks for configuration, rules and checkpoint integrity. Write new data first and publish the checkpoint only when all its components are complete. If a save is interrupted, recover the most recent complete checkpoint. Restore pending work, events and cargo together so resuming cannot apply a delivery twice.

**Portable export.** Include a manifest listing the selected state, required components, versions, sizes and checksums. Bundle all world data needed to start that state without access to the creator’s folders. Declare any separately required game content. For an ordinary player export, omit sibling runs, private author notes and the reference future. Validate dependencies and integrity before making an imported world available.

**Acceptance check for E01, E07 and E09.** Import an exported world offline on a second PC and start two branches. Change one region in the first branch. Verify the second branch and the original retain their previous values and that unchanged terrain is stored once. Interrupt the next save, restore the last complete checkpoint and finish a pending shipment exactly once. Record export size, incremental disk usage, import time and recovery time.

### Decision 3 — Seamless regional streaming

**Confirmed on 2026-12-15.** Load the visible world in regions so a traveller can cross boundaries without a routine loading screen. Keep memory use within a configurable budget. Continuous movement is a performance target to verify on player hardware.

**Presentation.** Prioritize the current location, load neighbouring regions in the background and prefetch along the intended route. Show nearby objects and interiors in detail, simplify distant terrain and settlements, and release unused graphics outside the visible area. Each client can choose its own visual detail and cache budget.

**Simulation.** The world retains ownership of residents, inventory, pending journeys and persistent changes. Unloading a scene releases its graphics while the simulation continues at the configured fidelity. When a view returns, rebuild it from current world state. Changing the camera, cache budget or loading order must leave outcomes unchanged.

**Slow loads.** Use simpler visuals while detailed assets arrive. If essential world data is unavailable, wait at the last consistent simulation time before resolving the affected action. Never invent a crossing, skip a scheduled event or charge a traveller extra game time for disk latency.

**Acceptance check for E08 and E09.** Take a loaded carrier across a district boundary, change a shop’s inventory, leave and return. Repeat with a reduced cache and deliberately delayed reads. Compare arrival time, cargo, shop stocks and resident identities against the same journey with all relevant data already loaded. Require one carrier and one transfer. Record peak memory, visible stalls and p95 frame time against the GDD’s 1080p walking target.

### Decision 4 — One world clock with multiple update intervals

**Confirmed on 2026-12-15.** Combine scheduled events with periodic updates. A traveller can react to a flood within minutes while a forest grows over seasons. Both processes share one timeline that starts before settlement. Human and scenario calendars display dates relative to their own starting points.

| Process | Configurable starting cadence |
| --- | --- |
| Movement and interactions | Short steps during active movement, with dated departures, arrivals and interruptions |
| Weather and water | Daily, with shorter steps when a flood could change passage |
| Households, trade and work | Daily consumption and labour, with transfers when they occur |
| Ecology, agriculture and institutions | Monthly growth and accounts, seasonal harvests and annual reviews |
| Geological change | At creation and when an enabled process or scheduled event requires it |

**Advancing time.** Run to a date, a selected event or a manual pause. Fast-forward can skip idle intervals only up to the next required update or interruption. Charge food, labour and travel by elapsed world time. Continue a live branch beyond the reference horizon without reading future events from the reference run.

**Reproducibility.** Save the active intervals, world time, pending events and ordering information. Resolve simultaneous changes in a stable order defined by the rules. For example, apply a crossing closure before admitting a new traveller at that instant. Base shorter flood steps on water conditions. Playback speed, camera position and machine speed cannot affect that decision. Treat changes to intervals that alter outcomes as a labelled rules variant.

**Acceptance check for E05 and E07.** Send a loaded carrier toward a ford. Schedule a flood that closes it exactly when the carrier would enter. Run at normal speed, fast-forward and resume from a checkpoint just before closure. Require the same interruption, food consumption, cargo custody and eventual delivery or cancellation in all three runs. Confirm an unrelated weather event still occurs at its original time.

### Decision summary

The version column identifies the implementation target. Saved data and game rules have independent versions recorded in each package.

| Category | Decision | Version | Affected epics | Rationale |
| --- | --- | --- | --- | --- |
| 1. Simulation detail | Configurable individual and grouped processes | .NET 10 | E01–E09 | Spend computation where detail matters. |
| 2. Storage | Shared originals, incremental branches, portable exports | .NET 10 | E01, E07, E09 | Reuse a world without copying every region. |
| 3. Loading | Regional streaming with a bounded visual cache | Godot 4.8 .NET + .NET 10 | E01, E08–E09 | Explore across boundaries on different hardware. |
| 4. Time | One clock, variable intervals and scheduled events | .NET 10 | E03–E09 | Preserve causes across centuries and moment-to-moment play. |
| 5. Residents | Needs, beliefs, goals and interruptible plans | .NET 10 | E04–E08 | Explain why the same opportunity leads to different choices. |
| 6. Control | Automatic defaults, policies and direct orders | .NET 10 | E01–E09 | Let players intervene selectively and hand control back. |
| 7. World state | Isolated simulation per branch with reproducible actions | .NET 10 | E01–E09 | Keep a headless run and a playable run comparable. |
| 8. Space | Shared measured geometry and explicit survey detail | .NET 10 | E01–E03, E05, E08 | Keep routes consistent across games and viewpoints. |
| 9. Game variations | Versioned rules and modifications with declared dependencies | .NET 10 | E01, E06–E09 | Protect existing histories when a different game changes a cause. |
| 10. Interface | Separate creator, observer and resident views | Godot 4.8 .NET + .NET 10 | E01–E02, E07–E08 | Give creators explanations while protecting discoveries in play. |
| 11. Sound and dialogue | Evidence-driven cues and offline dialogue | Godot 4.8 .NET + .NET 10 | E07–E08 | Preserve essential clues across devices and accessibility settings. |
| 12. Distribution | Local operation and offline packages | .NET 10 | E01, E07, E09 | Allow separate creation and play machines without a server. |

### Decision 5 — Resident choices and planning

Residents consider needs, personality, experience, relationships, culture, obligations and long-term ambitions. A resident first identifies options they know about, rejects those they believe impossible, then ranks the remainder by expected benefit, cost, risk and urgency. Record the main factors behind a consequential choice. A belief can be wrong. Check actual access, time and resources when the action is attempted.

Use routines for familiar work and more detailed planning for goals involving several steps. Reconsider a plan when new evidence arrives, a commitment fails or a need becomes urgent. Expose goal priorities, memory retention, planning depth, reconsideration triggers and decision frequency through rules. A remote household can follow a policy without inventing named witnesses or teachers.

**Example.** A smith may want to experiment with an alloy but have only three days of food. A patron’s offer can make the experiment affordable. The trial consumes fuel and work even if it fails. Record who witnessed it and what they learned. A later pupil needs access to a teacher or usable evidence.

### Decision 6 — Automatic, assisted and direct control

Start in automatic mode. Let a player switch one task, person, household, institution or region at a time, within the chosen game’s permissions. A creator can also define the available controls when publishing a scenario.

| Control | What the player specifies | Example |
| --- | --- | --- |
| Automatic | Nothing beyond the chosen world or preset | A household chooses how to obtain food. |
| Policy | Goals, limits or priorities | Retain thirty days of grain before selling any. |
| Assisted | Which choices need approval and what happens if no answer arrives | Suggest routes and ask before accepting debt. |
| Direct | A specific action, its target and timing | Hire a named carrier for one trip. |

Use world defaults, then regional rules, then applicable group, site, household and individual overrides. Show the effective value and its source. Where scopes overlap without a clear priority, require an explicit order before committing. Support fixed values, seeded ranges, locks, scheduled changes, preview, undo of pending edits and reset to inherited values. Flag infeasible orders with the blocking condition and available alternatives.

An automatic run must be able to continue unattended. Assisted decisions use the selected wait, decline or delegate policy. A handover takes effect at a recorded point in world time. Finish or explicitly cancel existing commitments under their normal costs. Return outstanding work and reservations to the next controller exactly once. Taking control never restores spent time or duplicates stock.

In resident play, direct control grants no new knowledge, assets or authority. A creator can intervene beyond these limits in a marked branch. A one-time action in play stays part of that playthrough. Editing a historical condition creates a new branch at the earliest affected date.

### Decision 7 — State, causality and reproducibility

Give each running branch its own C# simulation state. Keep stable identities for places, people, items and events independent of Godot nodes. The generator, player, automated agents and editor submit dated actions through the same validation path with their respective permissions. Apply a transfer’s debits and credits together. Clients read snapshots filtered for their role.

Use reproducible random draws keyed by the world seed, process, stable subject identity and occurrence. Preserve the same random inputs for unchanged causes across sibling branches. Keep display randomness separate. Resolve competing claims in a defined order with a stable tie-breaker. Save pending actions, reservations and random sequence positions at checkpoints. Commit parallel work in the same order regardless of worker completion time.

### Decision 8 — Space and physical detail

Use a world identifier with geographic coordinates for global placement and documented local projections in metres for surveys. Record elevation, resolution, reference origin and links across neighbouring edges. Keep local cell identifiers scoped to their survey. Separate floors, passages and underground spaces by elevation and explicit connections. Derive the views of a doorway from its measured opening and state.

Use the physical survey for travel decisions. The broad atlas can mark uncertain crossings. Loading a finer view cannot silently change drainage, create a route or move an object. Refinement that changes existing facts requires an explicit branch. Keep generation and later landscape changes distinct.

### Decision 9 — Rules, scenarios and compatibility

Keep the world format independent of game and engine assets. Record compatible format and rule versions, modification order, starting date, units, seeds, resolved choices and required content. Preview conflicting edits and missing dependencies before import. A graphics-only change can reuse the same history. A changed historical rule needs a compatible checkpoint before its first effect. Preserve the source when converting legacy data, including the prototype’s adult-month food units.

**Import sequence.** Read the manifest into a staging area. Check format support, required content, roles, declared sizes, region identities and checksums before publishing a new world. Accept only package data within the selected import location. Reject executable entries, conflicting paths, missing references and writes outside that location. A failed import leaves the existing library unchanged. Never grant a creator role based solely on an imported command or enable a developer command from package content.

### Decision 10 — Interface and scene structure

Use a persistent Godot 4.8 client shell with replaceable atlas, district and interior scenes. Use [Control nodes](https://docs.godotengine.org/en/4.8/classes/class_control.html) for menus, settings and inspectors. Show a quick start first, then expandable controls, inherited values, explanations and comparisons. Support keyboard navigation, remapping, adjustable type, reduced motion and map symbols that work without colour.

The creator can trace causes and compare branches. An observer sees only what the scenario permits. A resident sees dated evidence, beliefs and personal observations. Apply visibility rules before returning data to a view, including tooltips, notifications, comparisons and the journal.

### Decision 11 — Audio, testimony and optional language models

Use separate Godot 4.8 [audio buses](https://docs.godotengine.org/en/4.8/tutorials/audio/audio_buses.html) for ambience, music and effects. Offer text equivalents for meaningful sounds. Generate every essential clue from local rules and dated evidence. Track who learned a claim, from whom and when. Copies of the same rumour share a source.

An optional language model may rephrase permitted facts. Keep essential clues available in their original form. A model cannot add knowledge, authorize a transaction or decide an outcome. If generated text cannot be validated, use the offline wording. A negotiation becomes binding only when the simulation accepts its terms.

### Decision 12 — Distribution and connectivity

Run the generator and game offline. Transfer a selected world state as a package. Import a clean copy and keep player progress separate. Record the cost of generating a history independently from the cost of continuing it. Future network play, cloud sync and public hosting require separate decisions. No account, live service or model is needed to open a compatible package.

### Acceptance checks for automation and control

1. Run a seeded settlement without prompts through a harvest and shipment. Repeat with the same inputs and compare dated results.
2. Keep the same world, set only a grain reserve and leave all unrelated choices automatic. Explain any changed sale from the reserve and account for the stock.
3. Take control of one shipment in transit, change its destination, save, reload and return it to automatic control. Require one carrier, one cargo, one final disposition and no duplicate payment.
4. Try an order outside a resident’s authority. Verify that it fails without disclosing hidden facts. Repeat as an explicit creator intervention and confirm the original branch remains unchanged.
5. Repeat with model services unavailable and a different graphical detail setting. Compare essential clues, actions and world outcomes. Vary the number of simulation workers and verify the same result.

## Cross-cutting Concerns

These five standards apply to every simulation system, the command-line generator and all game clients. Each host presents the same underlying outcome in a form suitable for its audience.

### Error handling and recovery

Return a structured outcome for expected failures. Include a stable reason code, affected action, permitted explanation and possible next steps. For example, a carrier refused passage at a closed ford can wait or reroute. This is a valid world outcome. Catch unexpected exceptions at the boundary that can safely recover or stop the operation.

| Severity | Default response | Example |
| --- | --- | --- |
| Minor | Continue with a visible fallback and record a warning. | Display a placeholder for a missing decorative texture. |
| Recoverable | Retry within a configured limit or offer a verified alternative. | Retry a failed region read before admitting a traveller. |
| Serious | Pause the affected branch at its last consistent state. Preserve evidence for inspection. | Reject a transfer that credits the same cargo twice. |
| Critical | Stop safely and offer the latest verified checkpoint. Preserve the damaged copy for diagnosis. | A checkpoint fails its integrity check. |

Configure notification detail, retry limits and unattended recovery. Never retry a committed action as a new action. When safe recovery is unavailable, stop the affected run with a reason and recovery instructions. Integrity checks remain mandatory. The JavaScript campaign tests passed for identical resumed histories and rejection of invalid futures and damaged checkpoints. Repeat these checks in the C# implementation.

### Logging and historical inspection

Write structured JSON Lines to rotating local files and concise progress messages to the console. Record errors, handled warnings, start and stop milestones, checkpoint results and recovery decisions. Enable debug calculations and development-only traces by subsystem. Allow configurable retention, compression and filters. Buffer routine output, bound queue size and count discarded low-priority messages. Logging must never consume simulation randomness or control event ordering.

Example diagnostic record

```json
{"level":"WARN","system":"storage","branch":"trial-2","tick":840,"action":"read-region-19","code":"REGION_READ_RETRY","attempt":2}
```

Preserve historical causes and evidence in world storage independently of diagnostic settings. For example, deleting old debug logs must leave enough evidence to explain why the grain shipment was delayed. Filter player messages and reports by role. Keep diagnostics out of ordinary world exports.

### Configuration management

Use versioned data files for editable rules and presets. Keep presentation preferences and platform budgets separate from simulation rules. Protect consistency requirements such as single custody of a unique item. Give each adjustable field a type, unit where applicable, bounds, default, scope and validation rules.

Inherit from engine defaults through game rules, world preset, region, civilization, settlement, household and individual where applicable. Resolve overlapping scopes explicitly as defined in Decision 6. Show the effective value and its origin. Support fixed values, seeded distributions, locks, scheduled changes, named presets, preview, comparison, undo and reset to inherited settings. Save the original choices, resolved settings and rule versions.

For example, a settlement can retain 30 days of grain while an eligible household overrides its own target to 45. If the settlement rule is locked, explain the conflict before committing. Changing audio volume never creates a world branch.

### Events and signals

Represent requests as typed commands and completed facts as immutable events named in the past tense, such as `CrossingClosed` and `ShipmentDelayed`. Record event identity, branch, world time, location, actors, cause references and relevant effects. Validate changes and commit their events together. Keep simulation consequences in the deterministic scheduler. Send role-filtered notifications to UI and audio asynchronously after the commit. A listener cannot change a completed transaction.

For example, heavy rain can cause a flood that closes a bridge. A delayed delivery may cause a shortage, a price rise and migration. Record each link only when the simulation establishes it. Replay from a verified checkpoint with the recorded inputs and rules. Suppress duplicate deliveries by action identity. Compare the resulting events with the original history.

**Replay order.** Store time as integer simulation ticks with a versioned tick duration. Convert to scenario dates only for display. At a shared tick, resolve prerequisites such as crossing closures before new travel admissions. Within each phase order work by a stable subject identity and persisted sequence number. Restore the checkpoint’s last committed position and pending work, then replay accepted external inputs after that position. Recompute derived facts and compare their identities and effects with the recorded history. Feeding those facts back as commands would duplicate transfers. If results diverge, stop the comparison at the first differing tick and preserve both histories for inspection.

### Debugging and inspection

Expose permitted inspectors through a remappable Tools menu. Creators can inspect world state, population, geography, historical timelines and causal links, audit balances, compare branches and run controlled multi-seed experiments. Provide a validation dashboard and performance measurements for generation, saving, loading and continued play. Make validation available to unattended runs through the command line.

Restrict unrestricted commands, fault injection and raw state inspection to explicit development builds. Keep normal resident views within the scenario’s knowledge rules. Inspection is read-only. Record creator interventions in labelled branches.

For example, follow a shortage from a shop ledger to a delayed shipment and a flooded crossing. Compare the same week in a branch with a different route. Verify that opening the inspector leaves world state and future random draws unchanged.

## Project Structure

### Organization pattern

Group C# code by responsibility and organize simulation features by domain. This keeps the shared world usable by a standalone generator, several games and independent graphical clients. Keep related Godot scenes, scripts and local resources together. Store shared art, audio and animations under the client’s assets directory.

### Directory structure

The tree describes the target layout. Strata denotes the current repository root. Add directories as features are implemented. Keep the existing JavaScript prototype, browser entry points, test files and saves at their current paths while validating replacements.

```text
Strata/
├── src/
│   ├── Strata.Core/
│   │   ├── Time/
│   │   ├── Events/
│   │   ├── Configuration/
│   │   ├── Randomness/
│   │   └── Validation/
│   ├── Strata.Simulation/
│   │   ├── Planet/
│   │   ├── Geology/
│   │   ├── Terrain/
│   │   ├── Hydrology/
│   │   ├── Climate/
│   │   ├── Ecology/
│   │   ├── Population/
│   │   ├── Intelligence/
│   │   ├── Settlements/
│   │   ├── Agriculture/
│   │   ├── Economy/
│   │   ├── Transportation/
│   │   ├── Knowledge/
│   │   ├── Politics/
│   │   ├── Culture/
│   │   ├── Magic/
│   │   └── History/
│   ├── Strata.Storage/
│   │   ├── Regions/
│   │   ├── Checkpoints/
│   │   ├── Timelines/
│   │   ├── Packages/
│   │   └── Migration/
│   ├── Strata.Contracts/
│   ├── Strata.Generator/
│   └── Strata.Diagnostics/
├── games/
│   ├── RPG/
│   └── Settlement/
├── clients/
│   └── godot/
│       ├── project.godot
│       ├── world_builder/
│       ├── atlas/
│       ├── exploration/
│       ├── interface/
│       ├── streaming/
│       └── assets/
│           ├── art/
│           ├── audio/
│           └── animations/
├── content/
│   ├── rules/
│   ├── presets/
│   ├── species/
│   ├── resources/
│   ├── professions/
│   ├── scenarios/
│   └── modifications/
├── tests/
│   ├── Unit/
│   ├── Integration/
│   ├── Determinism/
│   ├── Performance/
│   └── Compatibility/
├── tools/
└── docs/
```

### System locations and epic mapping

| Scope | Location | Responsibility |
| --- | --- | --- |
| All epics | `src/Strata.Contracts`, `src/Strata.Core` | Define shared IDs, commands, events and read models in Contracts. Core implements the clock, scheduling, rule resolution, randomness and validation. |
| E01–E02 | `src/Strata.Simulation` under Planet, Geology, Terrain and Hydrology | Generate surveys, evaluate edits, trace drainage and establish physical routes. |
| E03 | Climate, Hydrology and Ecology | Advance weather, water, sediment, habitats and populations before and after settlement. |
| E04–E05 | Population, Intelligence, Settlements, Agriculture, Economy and Transportation | Track arrivals, plans, buildings, work, stocks, payments and journeys. |
| E06 | Knowledge, Politics, Culture and Magic | Track proficiency, teaching, institutional power, language and optional abilities. |
| E07 | History and `src/Strata.Storage` | History records causes and surviving evidence. Storage owns regional data, checkpoints, branches, package transfer and migrations. |
| E08–E09 | `games/RPG`, `games/Settlement` | Interpret player roles, game-specific commands, goals and victory conditions. Verify reuse with independent games. |
| Authoring and play | `clients/godot` | Present the editor, atlas, walking views, interface, audio and visual streaming. |
| Generation and measurement | `src/Strata.Generator`, `src/Strata.Diagnostics` | Run unattended simulations, inspect outcomes, compare histories, audit balances and profile costs. |
| Authoring data | `content` | Store editable definitions, scenarios and versioned modifications independent of client assets. |
| Verification | `tests`, `tools`, `docs` | Place module tests under the relevant test category. Keep repeatable comparison utilities in tools and human-readable specifications in docs. |

### Naming conventions

| Element | Convention | Example |
| --- | --- | --- |
| C# types and files | PascalCase, filename matches the main type | `RiverSimulation.cs` |
| Methods, properties and constants | PascalCase | `CalculateWaterFlow()`, `WaterDepth`, `MaxDepth` |
| Local variables and parameters | camelCase | `waterDepth` |
| Commands and events | Imperative commands, past-tense facts | `DivertWater`, `RiverCourseChanged` |
| Godot scenes, resource names and folders | snake_case | `world_builder.tscn` |
| Assets and animation clips | Descriptive snake_case with numbered variants | `oak_tree_ancient_01.png`, `carrier_walk_north` |
| Data files | snake_case | `temperate_climate.json` |

### Architectural boundaries

- Contracts are engine-independent. Core may depend on Contracts. Simulation uses Core and Contracts and can run without Godot, storage devices or a particular game.
- Game modules express permissions, objectives and rules through the shared simulation interface. The physical survey can be loaded without RPG content or magic.
- Storage translates between versioned data and simulation snapshots. Hosts coordinate loading and saving. Keep mutable saves, caches and diagnostic logs outside packaged assets.
- Views issue validated commands and read permitted projections. Presentation, streaming and diagnostics never mutate world state directly. Future 3D and VR clients can implement the same contracts.
- Keep adjustable definitions in content files wherever practical. Validate them before use. Give each simulation module dedicated tests and preserve the existing examples as comparison cases during migration.

## Implementation Patterns

The following examples illustrate proposed C# contracts. Each runs in its stated scope. Simulation mutations occur inside a validated action on one branch. A failed action leaves its previous state intact.

### Standard patterns

| Concern | Implementation | Example |
| --- | --- | --- |
| Communication | Inject required services into a system. Commit facts with the change, then notify observers. Use Godot signals within the client. | A flood closes a crossing. The scheduler revisits affected journeys even when the map is closed. |
| Entity creation | A configurable builder resolves inherited choices. The factory validates the result and assigns stable identities based on the creation context. | A founding household keeps its specified teacher and generates only unspecified members. |
| State transitions | The owning domain controls legal transitions, checks preconditions and records costs. | A dispatched shipment may be delayed. A delivered shipment cannot be dispatched again under the same identity. |
| Data access | Inject repositories for versioned snapshots. Scope reads to a world, branch, time and permitted role. | Both hosts can retrieve the same terrain without loading a scene. |

```csharp
// Within the simulation transaction, stage the change and its fact together.
crossing.Close();
events.Record(new CrossingClosed(crossingId, date));

// The factory receives resolved choices and a scoped random seed.
var household = factory.CreateHousehold(settings, seed);

// The shipment validates the transition before applying it.
shipment.TransitionTo(ShipmentState.Delayed);

// This repository is bound to the current world and branch.
var terrain = regions.LoadSnapshot(regionId, date);
```

### Patterns specific to Strata

#### Independent timelines

Storage freezes a complete present, including scheduled work, reservations and random sequence positions. Each fork references that checkpoint and writes only its own changes. Keep the no-player future outside all playable views. An edit predating the checkpoint needs an earlier compatible checkpoint or regeneration. Editing one branch cannot invalidate a sibling.

```csharp
var future = history.Fork(present, "reference");
var playthrough = history.Fork(present, "player");
```

#### Causal history

The responsible system records a consequential fact with established causes or a declared starting origin. History keeps these links. Evidence and testimony carry separate sources, dates and visibility. A copied rumour remains one source. Destroying a record can remove the resident’s access to a fact without erasing the event from the creator’s history.

```csharp
history.Record(new HarvestFailed(fieldId),
    causes: [droughtId, soilExhaustionId]);
```

#### Configurable simulation fidelity

Resolve detail by process and region before running. Validate identities, totals and reserved quantities at boundaries. When grouping a population, retain individuals required by commitments or evidence. Reject unsupported conversions that would invent a personal history. Apply a change affecting outcomes only on a labelled branch. A client reducing graphical detail never alters these settings.

```csharp
// Configure a proposed rules variant before validation.
settings.Population = Fidelity.Individual;
settings.Wildlife = Fidelity.Grouped;
settings.Hydrology = Fidelity.Detailed;
```

#### Dynamic delegation

The controller requests a handover at a recorded world time. Check authority, transfer responsibility for existing work exactly once and invalidate obsolete orders from the previous controller. Keep paid costs, cargo, debts and promises. If an assisted decision expires, apply its configured fallback. Record who made each choice.

```csharp
control.Assign(farmId, ControlMode.Automatic);
control.Assign(guildId, ControlMode.Policy);
control.Assign(merchantId, ControlMode.Direct);
```

#### Independent world representation

The simulation supplies an immutable, role-filtered district view. A client turns the same positions, measurements and identities into tiles or geometry. Interactions return as commands and are revalidated against the current world. If a doorway has collapsed since a view was loaded, refuse passage and refresh the permitted view. Unloading a district never removes its residents from history.

```csharp
var district = residentView.GetDistrict(districtId);
tileRenderer.Display(district);
```

### Consistency rules

| Rule | Required verification |
| --- | --- |
| Persistent identities survive save, migration and transfer. | Compare identities after a round trip. Check for duplicate residents and unique items. |
| Every resource transfer balances. | Reconcile opening stock, sources, destinations, losses, cargo and closing stock. |
| Consequential events have origins. | Trace a changed delivery to its cause and distinguish a witness from a copied report. |
| Identical inputs reproduce results. | Compare uninterrupted and restored runs across host, speed, view and worker count. |
| Branches remain independent. | Hash the original and a sibling before and after modifying one branch. |
| Clients cannot mutate authoritative state directly. | Check project references and verify inspection leaves state unchanged. |
| Adjustable systems support automation and overrides. | Test unattended operation, one locked override and a mid-task handover. |
| Essential play works offline. | Run the investigation with network and model services unavailable. |
| Compatibility is explicit. | Load legacy fixtures or explain incompatibility without modifying the original. |

## Architecture Validation

**Passed on 2026-12-15.** The design is ready to guide implementation. This review covers the architecture document. Each epic retains its own acceptance checks.

### Validation summary

| Check | Result | Evidence |
| --- | --- | --- |
| Decision compatibility | Pass | The shared C# library can serve both hosts. Godot owns presentation. Storage, replay and simulation ownership are explicit. |
| GDD coverage | Pass | All 11 core systems have assigned responsibilities. The design records budgets for authoring, continued play, large worlds and recovery. |
| Pattern completeness | Pass | Four standard patterns and five Strata-specific patterns cover creation, communication, state changes, data access and game-specific behaviour. Five shared standards address failures, logs, configuration, events and inspection. |
| Epic mapping | Pass | All nine epics map to locations in the project structure. The 31 stories retain their acceptance criteria in the source epics. |
| Document completeness | Pass | All 12 decisions have a rationale, implementation target and affected epics. The project layout, naming rules, examples and three source references were checked. |

### Issues resolved

Added the executive summary and version information, replaced the outdated list of open decisions, and made package import and replay ordering explicit. The installed .NET runtime and the current servicing patch are recorded separately so that benchmarks can identify the runtime used.

### Evidence and limits

Both seed-5062 physical surveys passed the JavaScript loader and runoff checks. All 16 tests in the planet, territory and campaign suites passed, including recovery after interruption. Reproduce these checks from the repository root.

```powershell
node prepare.js --verify _bmad-output/worlds/5062-rift.json
node prepare.js --verify _bmad-output/worlds/5062-basin.json
node --test planet.test.js territory.test.js campaign.test.js
```

The C# and Godot implementation still needs independent verification. Open measurements include the 240,000 km² save and reload, memory and runtime over centuries, population scale, deterministic replay across machines and streaming under load. Detailed 3D and VR performance require future clients. Record failures and measured shortfalls alongside successful runs.

## Implementation handoff

Start with [E01 · Generate and save land](<planning-artifacts/gdds/gdd-rpg game-2026-12-15/epics.md#e01--generate-and-save-land>). The [GDD](<planning-artifacts/gdds/gdd-rpg game-2026-12-15/gdd.md>) defines the intended behaviour. The [physical-world comparison](planning-artifacts/world-generation.md) identifies the two seed-5062 surveys and the unresolved crossing. Preserve existing saves and use the current prototype for the first comparison.

| Story | First work | Evidence to retain |
| --- | --- | --- |
| 01.1 · Inspect land | Load the [rift](worlds/5062-rift.json) and [basin](worlds/5062-basin.json). Compare geology, climate, water, sites and route candidates at the same scale. | World IDs, suggested cells 35790 and 43055, runoff totals and route counts. Confirm no residents or constructed roads. |
| 01.2 · Save and reload | Exercise Discovery, Selection and World builder. Include an isolated survey and check whether preparation rejects an empty start. | Compare coordinates, elevations, rock, water, routes and identity before and after reload. Record any rejection as a gap. |
| 01.3 · Verify crossings | Inspect the disputed crossing at two resolutions. Confirm one passable route and one blocked route on local ground. | Document uncertainty, the local reason for each result and unchanged survey identity while inspecting. Recentring must produce a separate survey. |

**E01 exit criteria.** Also measure timing and memory at 28,000 and 240,000 km², save and reload a world at the larger size, and check water, geology and crossings across adjoining survey edges. Record hardware, build, settings, seeds, observations and failures. Keep the epic open until the larger case passes.

Use the existing nine epics and 31 stories as the implementation backlog. Preserve their sequence and acceptance checks when refining individual stories. The architecture defines the shared boundaries for each implementation.
