---
project_name: 'rpg game'
user_name: 'Admin'
date: '2026-12-15'
sections_completed: ['technology_stack', 'engine_rules', 'performance_rules', 'organization_rules', 'testing_rules', 'platform_rules', 'anti_patterns']
existing_patterns_found: 9
status: 'complete'
rule_count: 19
optimized_for_llm: true
---

# Project Context for AI Agents

Strata is a reusable world simulator. The first game is a single-player 2D RPG. Use the [approved architecture](game-architecture.md) for technical decisions and the [epics](<planning-artifacts/gdds/gdd-rpg game-2026-12-15/epics.md>) for acceptance criteria.

## Technology Stack & Versions

| Scope | What to use |
| --- | --- |
| Current prototype | Open [index.html](../index.html) offline. Shared JavaScript modules support browser scripts and CommonJS. Node.js 24.13.0 runs the generators and 16 root-level `*.test.js` files using `node:test`. No package install or bundler is required. |
| Approved target | Standalone C# simulation and command-line generator on .NET 10. A separate Godot 4.8 .NET client targets Windows PC. The machine reported SDK 10.0.102 and runtime 10.0.2. |
| Migration status | At discovery, the repository has no `Strata.slnx`, C# projects or `project.godot`. The empty .NET project structure was built in a temporary directory only. Preserve the working JavaScript tools, tests and saves for comparison. |

**Current milestone.** [E01](game-architecture.md#implementation-handoff) covers physical land before settlement. [prepare.js](../prepare.js) currently exits with code 2 and writes no file when no connected start exists (seed 5062, setting 0). E01 requires valid isolated land to remain saveable. Check physical validity separately from suitability for settlement.

## Critical Implementation Rules

### Engine-Specific Rules

- Keep authoritative state in the C# simulation. Scenes and autoloads may hold views and client services. Unloading a scene must never erase a resident or advance time.
- Resolve child nodes in [`_Ready()`](https://docs.godotengine.org/en/4.8/classes/class_node.html#class-node-private-method-ready). It normally runs once. Pair [subscriptions](https://docs.godotengine.org/en/4.8/tutorials/scripting/c_sharp/c_sharp_signals.html) to long-lived services with cleanup in `_ExitTree()` and handle re-entry explicitly. Apply worker results to the [active scene tree](https://docs.godotengine.org/en/4.8/tutorials/performance/thread_safe_apis.html) on the main thread.
- Send validated commands to the simulation. Use Godot signals for presentation after a change commits. Filter snapshots by role before they reach the UI.

### Performance Rules

- Target 1080p at 60 FPS with p95 frame time at or below 16.7 ms over ten minutes including a district crossing. Target a median under 30 seconds for five cold valley surveys.
- Bound the visual cache and prefetch along routes. Profile before pooling. A slower machine may lower visual detail without changing world rules.
- Measure generation and continued play separately. The 24 GB peak and 72-hour long-history budgets are [unverified targets](game-architecture.md#technical-requirements-and-measurement).

### Code Organization Rules

- Preserve the prototype’s browser script order and CommonJS exports. Keep shared C# projects under `src/`, game-specific rules under `games/`, editable definitions under `content/` and presentation under `clients/godot/`.
- Use PascalCase for C# files, types and methods, camelCase for locals, and snake_case for scenes and data files. Pair commands such as `DivertWater` with completed facts such as `RiverCourseChanged`.

### Testing Rules

- Run the relevant `node:test` suites. Verify both seed-5062 surveys when changing terrain or persistence. Preserve the original fixtures.
- Compare uninterrupted, restored and branched runs. Vary zoom, playback speed and worker count. Check that unrelated events stay reproducible and a shipment is credited once.
- Include empty terrain, blocked crossings and damaged checkpoints. Record the seed, rules, build, hardware and failed cases.

Run the focused baseline from the repository root.

```powershell
node prepare.js --verify _bmad-output/worlds/5062-rift.json
node prepare.js --verify _bmad-output/worlds/5062-basin.json
node --test planet.test.js territory.test.js campaign.test.js
```

### Platform & Build Rules

- Keep the Windows generator build independent of Godot. Use matching .NET export templates for the client. Test the exported game offline on a clean PC. [GoPeak and Context7](game-architecture.md#ai-tooling) are optional development tools.
- Use remappable actions, text equivalents for essential sounds and a colour-independent map key. Essential play must work without model services or editor tools.

### Critical Don't-Miss Rules

- Keep terrain, the clean present, the reference future and player branches separate. Validate imports before publishing them. Never overwrite original saves during migration.
- Scope cell IDs to their survey. [Planet](../planet.js) uses kilometres for distances, metres for elevations and degrees for angles. Check crossings against saved local ground. Recentring creates a new survey.
- Persist pending work, reservations, random sequence positions and event order. Replay only accepted external inputs after the checkpoint. Recomputing an event and then applying the recorded result again can duplicate cargo.
- Resolve simultaneous actions in stable order. A ford closing at the arrival tick closes before a new crossing starts. Keep cosmetic randomness independent of simulation draws.
- Allow automatic, policy, assisted and direct control per task. Preserve commitments through handovers. A rule change that affects history needs a labelled branch.
- Separate truth, evidence, beliefs and journals. A resident cannot learn a future fact through a tooltip, dialogue or copied rumour.

## Usage Guidelines

**Coding agents.** Read this guide before changing game code. Check the relevant story and [consistency rules](game-architecture.md#consistency-rules). Preserve existing saves and record any gap between the prototype and intended behaviour.

**Maintainers.** Update the guide when a toolchain, rule or migration milestone changes. Review quarterly and retire obsolete instructions. Keep detailed rationale in the architecture.

Last updated 2026-12-15.
