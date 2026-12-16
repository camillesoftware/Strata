---
stepsCompleted: [step-01-validate-prerequisites, step-02-design-epics, step-03-create-stories, step-04-final-validation]
project: Strata
updated: 2026-12-15
status: complete
implementation_status: backlog
inputDocuments:
  - '../game-architecture.md'
  - '../project-context.md'
  - 'implementation-readiness-report-2026-12-15.md'
  - 'world-generation.md'
  - 'briefs/brief-rpg game-2026-12-15/.decision-log.md'
  - 'briefs/brief-rpg game-2026-12-15/addendum.md'
  - 'briefs/brief-rpg game-2026-12-15/brief.md'
  - 'gdds/gdd-rpg game-2026-12-15/decision-log.md'
  - 'gdds/gdd-rpg game-2026-12-15/epics.md'
  - 'gdds/gdd-rpg game-2026-12-15/gdd.md'
  - 'ux-designs/ux-rpg game-2026-12-15/.decision-log.md'
  - 'ux-designs/ux-rpg game-2026-12-15/DESIGN.md'
  - 'ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md'
  - '../../docs/strata.md'
  - 'implementation-readiness-report-2026-12-15-post-ux.md'
  - '../worlds/5062-rift.json'
  - '../worlds/5062-basin.json'
---

# Strata · Epic breakdown

## Overview

Use this backlog for refinement and sprint planning. It preserves all nine epics, 31 parent IDs and exit conditions in the [original outline](<gdds/gdd-rpg game-2026-12-15/epics.md>). The [post-UX assessment](implementation-readiness-report-2026-12-15-post-ux.md) supplies the numbered requirements and current evidence. See the [GDD](<gdds/gdd-rpg game-2026-12-15/gdd.md>), [architecture](../game-architecture.md), [project context](../project-context.md), [DESIGN](<ux-designs/ux-rpg game-2026-12-15/DESIGN.md>) and [EXPERIENCE](<ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>) for governing rules.

**Start with the existing atlas.** Repeat the [crossing comparison](implementation-readiness-report-2026-12-15-post-ux.md#reproducible-crossing-for-013) before engine migration. The numerical example is available. Its presentation and the isolated survey save remain open. This is planned work. No story is marked delivered.

[Go to the epic list](#epic-list) · [Find a requirement](#fr-coverage-map)

[ASSUMPTION] Each numbered parent remains a planning unit. Its lettered checks are separable work within that parent. Keep the existing sequence, introduce data only as needed and test each behavior at its first usable stage. Preset values and performance budgets are trials. Authority, provenance, conservation, isolation and deterministic replay apply throughout.

**Taking work into a sprint.** Treat 01.2 as Epic 1, Story 2. Keep the leading zero when citing the outline. Estimate one lettered outcome at a time. A large parent such as 05.2 may span multiple sessions. Close it only when every outcome passes. Each cited requirement is part of acceptance, including its GDD bounds and applicable UX states. Record inputs, expected and observed results, and failed cases for every check.

The map and storage recur because new facts must survive each stage. Extend only the state needed by the current story. Validate early variants with isolated copies before the full history controls arrive. Use creator studies or scripted actors for resident decisions before E08.

## Requirements Inventory

### Functional Requirements

- **FR1** · Generate locally and let a resident enter the same world with limited knowledge. (GDD L15,21)
- **FR2** · Follow terrain, livelihoods and dated evidence through one changed outcome. (GDD L35-42)
- **FR3** · Apply scenario endings and death options without forcing a sandbox ending. (GDD L44)
- **FR4** · Offer Discovery, Selection and World builder with restrictions and editable preset copies. (GDD L48)
- **FR5** · Expose effective values and provenance at each scope. Reset to inheritance. (GDD L52)
- **FR6** · Validate fixed and seeded inputs, locks, trial variation and ordered schedules. (GDD L53)
- **FR7** · Preview impact, distinguish initial facts from upkeep, undo drafts and fork past edits. (GDD L54-55)
- **FR8** · Reopen original choices and resolved rules together. Explain incompatibilities. (GDD L56)
- **FR9** · Support four starters, irregular extents, separate land and water totals and external flows. (GDD L60-67)
- **FR10** · Vary continent geometry, relief, geology, soils and ore type, grade and quantity. (GDD L71)
- **FR11** · Vary seasonal climate, groundwater, erosion, deposition and extreme events. (GDD L72)
- **FR12** · Control species mix, habitat, competition, movement and succession. (GDD L73)
- **FR13** · Configure arrivals, demographics, relationships, migration and authority. (GDD L74)
- **FR14** · Set crop, herd, work, storage, transport, price, tax and credit rules independently. (GDD L75)
- **FR15** · Configure access, discovery, literacy, instruction and loss of methods. (GDD L76)
- **FR16** · Separate fantasy regime, sources, creatures, aptitude, extraction, decline and relic rules. (GDD L77)
- **FR17** · Choose time, detail by process and region, goals, schedules and checkpoint frequency. (GDD L78)
- **FR18** · Rank land by area and river distance. Show walking time separately. (GDD L82)
- **FR19** · Regenerate around locks or edit surveyed ground and review downstream changes. (GDD L84)
- **FR20** · Test the entire river route for selected months, vessel and crew. (GDD L86)
- **FR21** · Relate physical, human and scenario dates to one elapsed clock. (GDD L92)
- **FR22** · Reconcile catchments and route changes through floods, erosion and diversions. (GDD L96-97,103)
- **FR23** · Explain population changes and recovery after ecological disturbance. (GDD L98)
- **FR24** · Prevent overlapping travel and work. Review accounts and staffing on schedule. (GDD L99-100)
- **FR25** · Record cause, place, time, actors and remaining evidence for consequential changes. (GDD L101)
- **FR26** · Sample, specify or pin people and preview a group's viability. (GDD L107)
- **FR27** · Carry group origins, institutions, languages, goods, obligations and disputes. (GDD L111-116)
- **FR28** · Run Two banks on the specified calendar with explicit failed starts and retries. (GDD L118)
- **FR29** · Trace founding facts and reconcile migration without double residence or excess load. (GDD L120)
- **FR30** · Model bounded work, household customs, authority and institutional change. (GDD L122)
- **FR31** · Respect autonomous decisions, communal policy, sponsorship and authorized delegation. (GDD L124)
- **FR32** · Let camps, paths and shared stores emerge from use and funding. (GDD L128)
- **FR33** · Require functional buildings and retain dated physical remains. (GDD L130)
- **FR34** · Account for adult-day rations, surplus and work separately. Preserve legacy units. (GDD L134,138)
- **FR35** · Track food sources, seasons, rotation, ownership and plot exhaustion. (GDD L136)
- **FR36** · Balance stocks, title, custody, payments and debt under different trade rules. (GDD L140)
- **FR37** · Compare net route costs and explain shortages and creditor losses. (GDD L142)
- **FR38** · Spend real inputs in discovery and track translation, teaching and loss. (GDD L146)
- **FR39** · Apply proficiency bands, supervised practice, aptitude and documented achievement. (GDD L148)
- **FR40** · Check mastery prerequisites, retained skill and population-normalized census results. (GDD L150)
- **FR41** · Separate supply from access and trace relic ownership through changing magic regimes. (GDD L152)
- **FR42** · Schedule, cancel and revalidate events. Label external sources. (GDD L156)
- **FR43** · Compare matched histories with complete metrics, including empty outcomes. (GDD L160)
- **FR44** · Reproduce clean experiments while respecting in-run restore restrictions. (GDD L162)
- **FR45** · Inspect causes and compare two dated facts without altering state. (GDD L168)
- **FR46** · Support pointer and keyboard navigation, time steps, acceleration and stop conditions. (GDD L170)
- **FR47** · Preview local imports and protect private state across save and export types. (GDD L172)
- **FR48** · Create an ordinary resident with attributes, shared learning rules and relationships. (GDD L178)
- **FR49** · Preserve identity, custody, condition and carrying limits through item changes. (GDD L180)
- **FR50** · Quote costs, confirm significant actions and interrupt travel or waiting. (GDD L184)
- **FR51** · Use offline evidence filtered by observation, language, trust and source. (GDD L186)
- **FR52** · Resolve disputes through choices, bounded scoring, ties and lasting consequences. (GDD L188)
- **FR53** · Track competing leads, contradictions, independent reopening and funded rewards. (GDD L192)
- **FR54** · Change one delivery across two lives while preserving unrelated weather. (GDD L194-197)
- **FR55** · Separate terrain, clean present, reference and resumable branches. (GDD L201)
- **FR56** · Compare difficulty settings and warn only about known risks. (GDD L205)
- **FR57** · Preserve spatial identity from planet to interior and verify crossings locally. (GDD L209-215)
- **FR58** · Convey dated, seasonal evidence with distinguishable shapes and role-safe maps. (GDD L219)
- **FR59** · Provide local sound clues, text equivalents, volume, type, motion and input choices. (GDD L221)

### NonFunctional Requirements

- **NFR1** · Run on Windows offline with keyboard and mouse. Generate without graphics or model services. (GDD L21,225)
- **NFR2** · Preserve measured space and reusable land across games and views. (GDD L29,225)
- **NFR3** · Repeat ten seeds under changed presentation and worker counts without outcome drift. (GDD L78,162,254)
- **NFR4** · Preserve legacy units and require origins, balanced transfers and feasible journeys. (GDD L134,140,254,263)
- **NFR5** · Restore complete state with zero leakage from future or more privileged views. (GDD L186,201)
- **NFR6** · Complete every critical task without mouse, sound or colour dependence. (GDD L170,219,221)
- **NFR7** · Time five cold valleys below 30 s median and 100 loaded field previews at p95 ≤250 ms. (GDD L227,231)
- **NFR8** · Target 1080p at 60 fps and p95 ≤16.7 ms over ten minutes including district travel. (GDD L232)
- **NFR9** · Compare three matched seeds at both scales. Target ≤24 GB peak and ≤72 h for Long history. (GDD L233)
- **NFR10** · Checkpoint every five simulation years or 15 real minutes, whichever comes first, plus manual pause. Restore within 60 s on the smaller country after each of three interruptions. (GDD L234)
- **NFR11** · Compare ten matched weather and founder seeds at 25, 100 and 300 years. Include empty cohorts. (GDD L150,160)
- **NFR12** · Measure crossing and supplier comprehension separately at 4/5 each and intervention with explanation at 3/5 in a second group. (GDD L255-257)

### Additional Requirements

- **AR1** · After the existing atlas comparison, use a blank Windows Godot 4.8 .NET client. Build the .NET 10 simulation and CLI outside the client tree. No third-party starter. Keep Node and the original fixtures usable.
- **AR2** · Use typed, versioned rules and modifications with declared dependencies. Preserve identities, units and projections. Introduce state with its first consumer.
- **AR3** · Commit validated dated actions once. Order by tick, phase, stable subject and persisted sequence. Key draws by seed, process, subject and occurrence. Publish signals only after commit.
- **AR4** · Stage and verify versioned saves before publication. Preserve immutable sources and shared checkpoint dependencies. Keep writable progress and diagnostics separate from packaged content.
- **AR5** · Keep authority and knowledge checks ahead of projection. Release changes to asynchronous views only for the active context and revision.
- **AR6** · Stream by measured position across regional boundaries. Preserve obligations and unique custody under aggregation. Lower rendering cost independently of simulation.
- **AR7** · Record operational failures separately from world history. Bound retries, preserve damaged evidence, stop on integrity failures and identify the last verified state.
- **AR8** · Test offline Windows exports and clean-machine imports. Record actual hardware, settings, versions, seeds, failed attempts, timings, memory and disk growth.

### UX Design Requirements

- **UX-DR1** · Apply DESIGN theme tokens to Godot Control and custom drawing. Check 4.5∶1 text and 3∶1 meaningful edges on actual backgrounds.
- **UX-DR2** · Shell and Action preserve context and focus. Explain a disabled action. Repeated confirmation submits once.
- **UX-DR3** · Map and Legend link pointer, coordinates and keyboard list. Show scale, season, date, orientation, uncertainty, survey ID and point versus cell resolution.
- **UX-DR4** · Inspector and Ledger preserve selection and column units through sorting, filtering and causal navigation. Offer row details and paging.
- **UX-DR5** · Field and Review support Summary → Tune → Rules, exact inputs, search, changed-only review, lock explanations, preview revision and undo.
- **UX-DR6** · Mode shows effective owner, mixed scopes, pending time, displaced work, cancellation cost and receipt. Hand back in place.
- **UX-DR7** · Clock and Timeline distinguish live, viewed and proposed dates. Provide steps, stop reasons, checkpoints and missing intervals.
- **UX-DR8** · Trend and Comparison label A and B, expose a table and suppress invalid differences across mismatched dates, units or populations.
- **UX-DR9** · Journal and Prompt expose only permitted evidence. Preserve attribution, current binding, quoted time, load and known risks.
- **UX-DR10** · Notice and Dialog retain failure history and recovery actions. Focus the safe choice, limit to one dialog and restore focus.
- **UX-DR11** · Offer remaps with conflict handling, 100–200% type, density, contrast, reduced motion and text equivalents from first launch.
- **UX-DR12** · Test wide at ≥1280, paired at 940–1279 and single-column below 940 effective px. Check 32/40/48 px target minima by density, localized wrapping and assistive reading order.
- **UX-DR13** · Library and Transfer preview version, dependencies, contents, destination and dates. Distinguish a reusable package from private progress and an incompatible legacy file.
- **UX-DR14** · Keep the resident HUD legible across scene changes. Caption audible clues including a quiet landing. Separate ambience, music and effects.
- **UX-DR15** · Tools offers creator-only trace, validation and matched experiments. Suppress privileged facts in every resident projection including counts and help.
- **UX-DR16** · Respect all 14 surface states. On cold load, empty results, stale preview, interruption or denial keep a safe exit and the last valid context.

### FR Coverage Map

Each ID points to a parent story. The first two digits identify its epic. The detailed tests in §3 of the [readiness report](implementation-readiness-report-2026-12-15-post-ux.md#3-epic-coverage-validation) apply alongside the checks below. Coverage denotes assigned work.

| Requirement | Parent stories |
|---|---|
| FR1 | 01.1, 01.2, 07.1, 08.1, 09.1 |
| FR2 | 01.1, 01.3, 05.1, 05.2, 05.5, 06.1, 07.2, 08.1, 08.2 |
| FR3 | 04.3, 08.1, 08.2, 08.3 |
| FR4 | 01.1, 01.2, 09.1, 09.3 |
| FR5 | 01.1, 01.2, 04.1 |
| FR6 | 01.1, 01.2, 02.2, 04.1 |
| FR7 | 02.2, 07.3 |
| FR8 | 01.2, 03.3, 09.1, 09.3 |
| FR9 | 01.1, 01.2, 09.3 |
| FR10 | 01.1, 02.2 |
| FR11 | 01.1, 02.2, 03.1 |
| FR12 | 03.1, 03.2 |
| FR13 | 04.1, 04.2 |
| FR14 | 05.1, 05.2 |
| FR15 | 06.1, 06.2 |
| FR16 | 06.3 |
| FR17 | 03.1, 03.3, 07.3, 09.2, 09.3 |
| FR18 | 02.1 |
| FR19 | 02.2 |
| FR20 | 02.3 |
| FR21 | 03.1, 03.3, 04.1 |
| FR22 | 02.2, 02.3, 03.1, 03.2, 05.2 |
| FR23 | 03.1, 03.2, 05.4 |
| FR24 | 04.2, 05.1, 05.2, 06.2, 09.2 |
| FR25 | 02.2, 03.2, 05.4, 06.4, 07.2 |
| FR26 | 04.1 |
| FR27 | 04.1, 04.2, 04.3 |
| FR28 | 04.1 |
| FR29 | 04.2, 04.3 |
| FR30 | 04.1, 04.2, 04.3, 05.1, 06.4 |
| FR31 | 04.1, 05.1, 05.2, 06.4, 07.3, 08.3 |
| FR32 | 04.3, 05.3 |
| FR33 | 04.3, 05.3, 07.2 |
| FR34 | 05.1 |
| FR35 | 05.1, 05.4 |
| FR36 | 05.2 |
| FR37 | 05.2 |
| FR38 | 06.1 |
| FR39 | 06.1, 06.2 |
| FR40 | 06.2, 09.4 |
| FR41 | 06.3, 06.4, 08.2 |
| FR42 | 03.2, 06.3 |
| FR43 | 05.4, 06.2, 09.4 |
| FR44 | 07.1, 07.3, 08.2 |
| FR45 | 01.1, 01.3, 02.1, 02.2, 05.2, 05.5, 07.2, 07.3 |
| FR46 | 01.1, 01.3, 03.1, 05.2, 07.3, 09.2, 09.3 |
| FR47 | 01.2, 07.1, 09.1, 09.3 |
| FR48 | 08.1, 08.3 |
| FR49 | 05.3, 08.1, 08.2, 08.3 |
| FR50 | 08.1, 08.3, 09.2 |
| FR51 | 06.1, 07.2, 08.1, 08.3 |
| FR52 | 08.3 |
| FR53 | 07.2, 08.1, 08.2, 08.3 |
| FR54 | 08.1, 08.2 |
| FR55 | 01.2, 03.3, 05.2, 07.1, 07.3, 08.2, 09.1, 09.2, 09.3 |
| FR56 | 08.1, 08.3 |
| FR57 | 01.1, 01.3, 02.1, 02.3, 05.3, 07.2, 08.1 |
| FR58 | 01.1, 01.3, 03.2, 05.3, 05.5, 07.2, 08.1 |
| FR59 | 01.1, 08.1, 08.3 |
| NFR1 | 01.1, 08.1, 09.1, 09.3 |
| NFR2 | 01.1, 01.2, 01.3, 02.1, 02.3, 04.3, 05.3, 07.2, 09.1, 09.2 |
| NFR3 | 01.1, 02.1, 02.2, 03.1, 03.2, 03.3, 04.2, 05.2, 05.4, 06.3, 07.1, 07.3, 08.2, 09.2, 09.4 |
| NFR4 | 01.2, 02.2, 02.3, 03.2, 04.1, 04.2, 04.3, 05.1, 05.2, 05.3, 06.1, 06.3, 06.4, 07.3, 08.2, 09.2 |
| NFR5 | 01.2, 03.3, 05.2, 05.5, 06.1, 06.4, 07.1, 07.2, 07.3, 08.1, 08.2, 08.3, 09.1 |
| NFR6 | 01.1, 01.3, 05.5, 07.2, 08.1, 08.3 |
| NFR7 | 01.1, 09.3 |
| NFR8 | 08.1, 09.3 |
| NFR9 | 03.1, 09.3 |
| NFR10 | 01.2, 03.3, 07.3, 09.3 |
| NFR11 | 05.4, 06.2, 09.4 |
| NFR12 | 01.3, 08.3 |
| AR1 | 01.1, 08.1, 09.1 |
| AR2 | 01.1, 01.2, 01.3, 02.1, 02.2, 02.3, 04.1, 04.3, 05.3, 06.3 |
| AR3 | 02.2, 03.1, 03.2, 04.2, 05.1, 05.2, 05.4, 06.1, 06.3, 07.1, 07.3, 08.2, 09.2 |
| AR4 | 01.2, 02.2, 03.3, 05.2, 07.1, 07.3, 09.1, 09.3 |
| AR5 | 01.1, 01.3, 04.1, 05.2, 05.5, 06.1, 06.4, 07.2, 08.1, 08.2, 08.3 |
| AR6 | 03.1, 04.2, 08.1, 09.2 |
| AR7 | 01.2, 03.3, 07.3, 09.3 |
| AR8 | 01.1, 01.2, 06.2, 09.1, 09.3, 09.4 |
| UX-DR1 | 01.1, 08.1 |
| UX-DR2 | 01.1, 08.1 |
| UX-DR3 | 01.1, 01.3, 02.1, 02.3, 03.2, 04.3, 05.3, 05.5, 07.2, 08.1 |
| UX-DR4 | 01.1, 01.3, 02.1, 02.3, 03.2, 04.2, 04.3, 05.1, 05.2, 05.3, 06.1, 06.2, 06.4, 07.2 |
| UX-DR5 | 01.1, 01.2, 02.2, 02.3, 04.1, 05.1, 06.1, 06.3, 09.3 |
| UX-DR6 | 04.1, 04.2, 05.1, 05.2, 06.4, 07.3, 08.3, 09.2 |
| UX-DR7 | 03.1, 03.2, 03.3, 04.2, 05.2, 06.3, 07.1, 07.2, 07.3, 09.2, 09.3 |
| UX-DR8 | 01.3, 02.1, 02.2, 03.1, 05.2, 05.4, 06.2, 07.2, 07.3, 08.2, 09.4 |
| UX-DR9 | 07.2, 08.1, 08.2, 08.3 |
| UX-DR10 | 01.1, 01.2, 02.2, 04.1, 05.2, 06.3, 07.3, 08.3, 09.3 |
| UX-DR11 | 01.1, 01.3, 05.5, 08.1, 08.3 |
| UX-DR12 | 01.1, 08.1 |
| UX-DR13 | 01.2, 03.3, 07.1, 09.1, 09.3 |
| UX-DR14 | 08.1, 08.3 |
| UX-DR15 | 03.1, 05.4, 06.2, 07.2, 07.3, 08.2, 09.3, 09.4 |
| UX-DR16 | 01.1, 01.2, 03.3, 07.3, 08.1, 09.1, 09.2 |

## Epic List

Each epic builds on earlier results. Keep the shared map, clock, storage and role filtering consistent as each epic adds new facts. Use prescribed observations or in-memory copies where a later system would otherwise be required.

| Epic | Outcome | Starts from | Functional scope |
|---|---|---|---|
| [E01 · Generate and save land](#epic-1-generate-and-save-land) | Choose and reload uninhabited land, understand a disputed crossing and retain the original. | Existing atlas | FR1, FR2, FR4, FR5, FR6, FR8, FR9, FR10, FR11, FR45, FR46, FR47, FR55, FR57, FR58, FR59 |
| [E02 · Shape a working valley](#epic-2-shape-a-working-valley) | Find a workable site and compare a locked regeneration with a manual edit. | E01 | FR6, FR7, FR10, FR11, FR18, FR19, FR20, FR22, FR25, FR45, FR57 |
| [E03 · Run natural history](#epic-3-run-natural-history) | Read the history of a river and its habitats before settlement. | E02 | FR8, FR11, FR12, FR17, FR21, FR22, FR23, FR25, FR42, FR46, FR55, FR58 |
| [E04 · Introduce populations](#epic-4-introduce-populations) | Bring groups with distinct resources and knowledge into an existing landscape. | E03 | FR3, FR5, FR6, FR13, FR21, FR24, FR26, FR27, FR28, FR29, FR30, FR31, FR32, FR33 |
| [E05 · Sustain settlements and trade](#epic-5-sustain-settlements-and-trade) | Trace household survival and a shipment across a changed route. | E04 | FR2, FR14, FR22, FR23, FR24, FR25, FR30, FR31, FR32, FR33, FR34, FR35, FR36, FR37, FR43, FR45, FR46, FR49, FR55, FR57, FR58 |
| [E06 · Transmit knowledge and power](#epic-6-transmit-knowledge-and-power) | Explain who can teach a craft, support a school or preserve a relic. | E05 | FR2, FR15, FR16, FR24, FR25, FR30, FR31, FR38, FR39, FR40, FR41, FR42, FR43, FR51 |
| [E07 · Preserve evidence and futures](#epic-7-preserve-evidence-and-futures) | Inspect partial evidence and retry from an independent, verifiable present. | E06 | FR1, FR2, FR7, FR17, FR25, FR31, FR33, FR44, FR45, FR46, FR47, FR51, FR53, FR55, FR57, FR58 |
| [E08 · Play two lives](#epic-8-play-two-lives) | Use remembered evidence to change a delivery as an ordinary resident. | E07 | FR1, FR2, FR3, FR31, FR41, FR44, FR48, FR49, FR50, FR51, FR52, FR53, FR54, FR55, FR56, FR57, FR58, FR59 |
| [E09 · Scale and reuse the world](#epic-9-scale-and-reuse-the-world) | Reuse the same land in a different game and resume long experiments offline. | E08 | FR1, FR4, FR8, FR9, FR17, FR24, FR40, FR43, FR46, FR47, FR50, FR55 |

## Epic 1: Generate and save land

Choose and reload uninhabited land, understand a disputed crossing and retain the original. **Journey** · F1 · Lin saves an empty survey.

### Story 01.1: Inspect a reproducible planet

As a world builder, I want a one-action survey with optional precise edits so that I can explore before configuring a whole world.

**Starts from** · Existing Atlas and saved 5062 fixtures  
**Requirements** · FR1, FR2, FR4, FR5, FR6, FR9, FR10, FR11, FR45, FR46, FR57, FR58, FR59, NFR1, NFR2, NFR3, NFR6, NFR7, UX-DR1, UX-DR2, UX-DR3, UX-DR4, UX-DR5, UX-DR10, UX-DR11, UX-DR12, UX-DR16, AR1, AR2, AR5, AR8

**Acceptance criteria**

- **A.** **Given** the current prototype, **when** I inspect the contested location at −8°, −126.75° using the post-UX assessment before migration, **then** the record distinguishes global samples from local walking costs **and** any missing uncertainty cue is recorded and corrected before starting the port.
- **B.** **Given** that comparison passes, **when** I run a clean offline build of the independent generator and open its result in the blank-project client, **then** the two hosts read the same world identity without a scene dependency in generation **and** the original JavaScript baseline remains runnable.
- **C.** **Given** seed 5062, **when** I open rift and basin at equal scale, **then** the former shows cell 35790 with 28 sites and 52 corridors and the latter 43055 with 28 and 57 **and** runoff plus inflow matches 10,425,971 and 1,481,810 thousand m³/year respectively, with zero residents and constructed roads.
- **D.** **Given** an untouched default run, **when** I generate, pin one regional setting, change its parent and reset the pin, **then** the inspector shows unit, bounds, effective value and source on each change **and** undo restores the pending pin and a stale response cannot replace the current preview.
- **E.** **Given** a terrain preset, **when** I vary seed including zero, continent separation, latitude, sea level, relief, faults, rock, soil, ore grade and amount independently, **then** each change exposes its impact or a reason for no change **and** the map retains scale, uncertainty and unchanged locks across zoom paths.
- **F.** **Given** first launch, **when** I remap an action and use arrows, Enter, Escape, coordinate entry and the feature list at 200% type, **then** I can reproduce the same pin and comparison as click and Shift-click **and** focus, texture, legend and disabled reasons remain legible at both reflow boundaries without sound or colour.
- **G.** **Given** five cold Valley surveys and 100 post-load selections, **when** I record timings on documented hardware, **then** median and p95 meet NFR7 or the exit stays open **and** the report separates generation from rendering and disk access.
- **H.** **Given** widths of 939, 940, 1279 and 1280 effective px, **when** I traverse Options, map and inspector with keyboard and assistive output, **then** names, values, actions and reading order survive changes in density, scale and language **and** contrast, focus, remap conflicts, reduced motion and dialog exits satisfy UX-DR1, UX-DR10, UX-DR11 and UX-DR12.

### Story 01.2: Save a survey even when nobody can settle

As a creator, I want to keep a physical world independently of settlement eligibility so that an isolated start remains useful.

**Starts from** · 01.1  
**Requirements** · FR1, FR4, FR5, FR6, FR8, FR9, FR47, FR55, NFR2, NFR4, NFR5, NFR10, UX-DR5, UX-DR10, UX-DR13, UX-DR16, AR2, AR4, AR7, AR8

**Acceptance criteria**

- **A.** **Given** a restricted preset, **when** I open Discovery, Selection and World builder separately, **then** Discovery hides geographic results, Selection exposes permitted geography and World builder exposes permitted edits **and** a hidden fact is absent from summaries, accessibility text and filenames.
- **B.** **Given** two equal-priority edits and a lock, **when** I order the edits, try changing the lock and save a permitted seeded override, **then** ambiguous or locked changes are blocked before publication **and** reload retains the chosen order, declared range, seed, resolved values, units, boundaries and versions.
- **C.** **Given** seed 5062 setting 0 with valid physical data, **when** I save to a fresh path using the CLI and reopen in the atlas, **then** the CLI reports a successful physical save with a separate no-connected-start warning **and** the reopened survey has zero sites, corridors and inhabitants, unchanged rock, elevations and water, and no enabled settlement start.
- **D.** **Given** an existing verified file, **when** I request an occupied destination, interrupt a second write or supply corrupted physical input, **then** the error identifies the failed operation and offers a safe new location or recovery **and** both previous files remain byte-identical to their prior versions and incomplete data never appears as a completed save.
- **E.** **Given** an exported physical package, **when** I preview it on a second offline PC, **then** a compatible copy opens with the same identity, positions and routes **and** missing content or incompatible rules stop import before any mutation.

### Story 01.3: Distinguish an apparent land bridge from a walking route

As a traveller, I want local evidence before relying on a crossing so that I can explain where a route fails.

**Starts from** · 01.2 for persisted checks. The prototype comparison uses existing modules independently  
**Requirements** · FR2, FR45, FR46, FR57, FR58, NFR2, NFR6, NFR12, UX-DR3, UX-DR4, UX-DR8, UX-DR11, AR2, AR5

**Acceptance criteria**

- **A.** **Given** seed 5062 at longitude −126.75°, **when** I inspect latitudes −7.75° and −8.25° at widths 720 and 1,440, **then** coarse cells 140506 and 141226 read 16 and 52 m while fine columns 212–213 on rows 391–392 read −178/142 and 14/−26 m **and** the atlas and list mark global passage uncertain before commitment.
- **B.** **Given** the 1 km survey centered at −8°, −126.75°, **when** I check all legal walking edges from 29000 to 51000, **then** no local route connects them and cell 32200 is sea at −6 m **and** the separate 11220 → 6474 corridor has 54 legal steps totalling 1,375 minutes.
- **C.** **Given** the same selection, **when** I inspect, zoom twice, reload and explicitly request a new survey at longitude −126.25°, **then** inspection keeps 1/5062/-8/-126.75 and explicit recentering produces 1/5062/-8/-126.25 **and** the original remains loadable and no coarse sample grants travel.
- **D.** **Given** two adjacent survey edges, a pole and a longitude seam, **when** I approach identical coordinates by two zoom paths, **then** measured positions and known cross-edge links agree **and** unknown continuations remain labelled and no artificial outlet or shortcut appears.
- **E.** **Given** a 25 × 20 km Valley inspection window, an island group and irregular playable bounds, **when** I compare extents, **then** the inspector separates playable area, land and water and names incoming drainage **and** a narrow window retains upstream influences.

**E01 exit** · Keep both original fixtures intact. Save and reopen a 240,000 km² physical world, measure both target scales and audit shared drainage, geology and route edges. Record authoring latency under NFR7 and the first crossing comprehension results. A fixed 400 × 200 km window alone cannot close E01.

## Epic 2: Shape a working valley

Find a workable site and compare a locked regeneration with a manual edit. **Journey** · F2 · Arun shapes a valley.

### Story 02.1: Find a plain upstream of a landing

As a surveyor, I want to rank viable sites so that distance on the map cannot hide a ridge.

**Starts from** · E01  
**Requirements** · FR18, FR45, FR57, NFR2, NFR3, UX-DR3, UX-DR4, UX-DR8, AR2

**Acceptance criteria**

- **A.** **Given** a surveyed valley, **when** I search for a 1 km² plain with ore 5 ± 1 river km upstream and toggle the landing preference, **then** ranked matches show water distance, walking time and fit separately **and** the search creates neither settlements nor deposits.
- **B.** **Given** a separating ridge, **when** I require a connected site, **then** a failed search identifies the hard constraint and nearest feasible alternative where known **and** soft matches remain scored and the source hash stays unchanged.

### Story 02.2: Edit a watershed around a locked site

As a creator, I want to compare regeneration with hand editing so that I can see what changes downstream.

**Starts from** · 02.1  
**Requirements** · FR6, FR7, FR10, FR11, FR19, FR22, FR25, FR45, NFR3, NFR4, UX-DR5, UX-DR8, UX-DR10, AR2, AR3, AR4

**Acceptance criteria**

- **A.** **Given** a locked plain, **when** I regenerate its surroundings and independently edit a saddle with supported 100 m, 500 m and 2 km brushes, **then** each preview distinguishes surveyed from estimated detail and maps drainage, soil, floodplain, habitat and affected downstream uses **and** numeric entry reproduces the brush footprint and an unsupported radius is explained.
- **B.** **Given** a conflicting hard requirement, **when** I attempt to force water through a ridge or move the lock, **then** the conflict identifies cause, affected area and remedy **and** cancel and Ctrl+Z restore the earlier draft without publishing.
- **C.** **Given** two valid drafts, **when** I save both as separate variants and reopen them, **then** each retains its parent, first effect, edits and water balance **and** an initial deposit constraint never replenishes extracted stock without an explicit continuing intervention.

### Story 02.3: Verify a seasonal boat route

As a route planner, I want to check every reach so that a shallow month cannot be concealed by annual averages.

**Starts from** · 02.2 with prescribed monthly observations  
**Requirements** · FR20, FR22, FR57, NFR2, NFR4, UX-DR3, UX-DR4, UX-DR5, AR2

**Acceptance criteria**

- **A.** **Given** a 0.5 m draft plus 0.2 m clearance, **when** I compare January–March with all twelve months, **then** 0.70 m meets the depth requirement and 0.69 m fails with the first reach and month named **and** current and obstructions can separately block a deep route.
- **B.** **Given** an otherwise passable reach, **when** I remove the vessel or crew in the route inputs, **then** the assessment distinguishes physical suitability from available travel **and** missing observations produce uncertainty rather than a clearance claim.

**E02 exit** · Round-trip both variants. Reconcile inflows, storage changes and outflows for each catchment. Every failed constraint has a reason and a return path.

## Epic 3: Run natural history

Read the history of a river and its habitats before settlement. **Journey** · F2 and F4 · Read a changed river.

### Story 03.1: Compare natural histories on one clock

As a creator, I want to run matched environmental trials so that I can distinguish elapsed time from changed conditions.

**Starts from** · E02  
**Requirements** · FR11, FR12, FR17, FR21, FR22, FR23, FR46, NFR3, NFR9, UX-DR7, UX-DR8, UX-DR15, AR3, AR6

**Acceptance criteria**

- **A.** **Given** identical geography, species and weather seed, **when** I compare 0, 50 and 500 years with shared weather over common dates, **then** the trajectories agree through their shared interval **and** water, sediment, forest age, prey and predators are inspectable with no human activity.
- **B.** **Given** the same starting state, **when** I vary wind, rain, temperature, groundwater, erosion, season length and disturbance controls separately, **then** daily water and shorter flood intervals reconcile rain, inflow, storage, evaporation, extraction and runoff **and** wetlands, dry channels, lakes, sea outlets, closed basins and unresolved edges remain distinguishable.
- **C.** **Given** a running trial, **when** I pause, step a day, month or year, seek a target date and repeat at 1×, 4× and 16×, **then** the same committed date has the same facts **and** requested stops and failed validation halt at the earliest eligible boundary with a reason.

### Story 03.2: Explain fire recovery and a stranded landing

As a naturalist, I want dated causes for landscape change so that I can separate movement from destruction.

**Starts from** · 03.1  
**Requirements** · FR12, FR22, FR23, FR25, FR42, FR58, NFR3, NFR4, UX-DR3, UX-DR4, UX-DR7, AR3

**Acceptance criteria**

- **A.** **Given** a matched unburned run, **when** I start a fire in a copy and vary competition, habitat and predation, **then** monthly totals reconcile growth, births, deaths, harvest and migration **and** an absent species cannot return without a source.
- **B.** **Given** a marked landing, **when** I advance a channel-shift fixture and repeat a season with less rain, **then** dated erosion and deposition explain the dry landing and former bank **and** monthly route checks use the simulated observations and the old map remains available.
- **C.** **Given** a scheduled event with an invalid prerequisite, **when** I reach its date, **then** the event records failure without inventing inputs **and** the timeline shows its scope and no successful effect.

### Story 03.3: Resume before the first arrival

As a world builder, I want to preserve a natural checkpoint so that the next group receives the landscape I inspected.

**Starts from** · 03.1 and 03.2  
**Requirements** · FR8, FR17, FR21, FR55, NFR3, NFR5, NFR10, UX-DR7, UX-DR13, UX-DR16, AR4, AR7

**Acceptance criteria**

- **A.** **Given** changed soils, channels, populations and resources, **when** I save, reload and advance one matched season, **then** all quantities and dates agree with an uninterrupted run **and** the arrival input contains the evolved state and the human calendar has not started.
- **B.** **Given** a manual pause or an interrupted timed save, **when** I reopen the checkpoint list, **then** only fully verified copies are offered for resumption **and** the recovery view identifies the last durable date and any lost interval.

**E03 exit** · Explain a former landing and woodland recovery from dated causes. Repeat with identical inputs and verify equal outcomes and no pre-arrival human activity.

## Epic 4: Introduce populations

Bring groups with distinct resources and knowledge into an existing landscape. **Journey** · F2 · Populate Two banks.

### Story 04.1: Choose founders without fixing their future

As a creator, I want to mix sampled families with pinned exceptions so that I can test the effects of one practitioner.

**Starts from** · E03  
**Requirements** · FR5, FR6, FR13, FR21, FR26, FR27, FR28, FR30, FR31, NFR4, UX-DR5, UX-DR6, UX-DR10, AR2, AR5

**Acceptance criteria**

- **A.** **Given** Two banks with 50 natural years and 20 years of coastal prehistory, **when** I open scenario year 1, **then** human year 21 brings 12 forager households with 30 days of food **and** scenario year 6 brings 20 farming households with 90 days of food in human year 26 and the scenario ends at human year 120.
- **B.** **Given** a fully authored roster and a seeded sample, **when** I pin one potter and edit group, household and person settings, **then** the preview reconciles age, sex, health, kin, aptitudes, languages, stores, claims, obligations, institutions and route capacity **and** an inherited reset leaves other pins intact and warns about shortages.
- **C.** **Given** a hard occupied-port condition that failed in prehistory, **when** I retry with a new trial, **then** the failure and changed trial are recorded **and** without that constraint the same empty port is allowed.
- **D.** **Given** an authorized communal priority, **when** I let a household choose occupations automatically, **then** choices reflect needs, beliefs, skills, obligations and finite time **and** the explanation distinguishes expected benefits from actual access and a priority cannot confer ownership.

### Story 04.2: Move a group between regions exactly once

As a creator, I want to follow a travelling group so that everyone and everything has an origin.

**Starts from** · 04.1  
**Requirements** · FR13, FR24, FR27, FR29, FR30, NFR3, NFR4, UX-DR4, UX-DR6, UX-DR7, AR3, AR6

**Acceptance criteria**

- **A.** **Given** a named neighbour with a convoy, **when** I advance a wave through departure, transit and arrival, **then** source debits, births, deaths, food consumed by elapsed time and receiving totals reconcile **and** an external group instead declares its boundary endowment.
- **B.** **Given** a crossing that closes at the arrival tick, **when** I process the planned journey, **then** closure precedes entry and the chosen delay or return rule applies **and** no traveller occupies two regions and no one works a full day while travelling.
- **C.** **Given** a proposed overloaded or inconsistent group, **when** I validate its dates and load, **then** double residence, impossible parent ages at conception and excess cargo are rejected **and** unknown parentage stays unknown and carrying seed without a farmer raises a risk only.

### Story 04.3: Read a port's origins

As a historian, I want to distinguish declared facts from generated events so that I can judge whether an old claim is credible.

**Starts from** · 04.1 and 04.2  
**Requirements** · FR3, FR27, FR29, FR30, FR32, FR33, NFR2, NFR4, UX-DR3, UX-DR4, AR2

**Acceptance criteria**

- **A.** **Given** two ports with equivalent buildings, **when** I compare generated prehistory and an authored founding snapshot, **then** every visible plot, resident, store, debt and title has an origin or explicit unknown and a first reliable date **and** the snapshot invents no prior owners or journeys.
- **B.** **Given** a viable camp, **when** I place households and functional plots on the trial 2 m grid, **then** shelters, entrances and work areas respect access and family duties **and** possible routes remain distinct from travelled roads and extinction leaves inspectable traces.

**E04 exit** · Explain each resident's origin, dwelling or journey and starting property. Keep failed migrations, abandoned plots and legitimate empty outcomes inspectable.

## Epic 5: Sustain settlements and trade

Trace household survival and a shipment across a changed route. **Journey** · F3 and F4 · Control a shipment and trace a shortage.

### Story 05.1: Budget food and labour across seasons

As a household steward, I want to see what I can spare so that feeding a specialist has a real cost.

**Starts from** · E04  
**Requirements** · FR2, FR14, FR24, FR30, FR31, FR34, FR35, NFR4, UX-DR4, UX-DR5, UX-DR6, AR3

**Acceptance criteria**

- **A.** **Given** 80 adults and 20 children aged 6–12 for 30 days, **when** I budget 3,300 portions with 300 lost or reserved, **then** the ledger shows 2,820 required and 180 spare, enough for six additional adults **and** a seventh needs a source and changing a worker's occupation changes available work independently.
- **B.** **Given** the same workforce on a rocky slope, floodplain and dry pasture, **when** I compare crops, grazing, fish, gathering, hunting and timber, **then** bare rock yields no ordinary crop and trial orchards mature in four years **and** a break follows three cereal seasons and tenure, seed, fodder, tools, recovery and spoilage remain distinct.
- **C.** **Given** pooled supplies and separately retained wages, **when** I change a reserve, tax or loss rate, **then** the household explanation shows the binding rule, unavailable stock and unfilled work **and** under-six consumption uses 0.45 portions and legacy adult-months convert for comparison only, leaving the input intact.

### Story 05.2: Redirect a shipment without duplicating it

As a carrier's authorized dispatcher, I want to move between delegation and direct orders so that I can intervene once and hand work back.

**Starts from** · 05.1  
**Requirements** · FR2, FR14, FR22, FR24, FR31, FR36, FR37, FR45, FR46, FR55, NFR3, NFR4, NFR5, UX-DR4, UX-DR6, UX-DR7, UX-DR8, UX-DR10, AR3, AR4, AR5

**Acceptance criteria**

- **A.** **Given** the same harvest and ore-for-food route run twice on Automatic, **when** I set only one household's reserve to 30 days under Policy, **then** the untouched runs need no prompts and match **and** the proposed sale or refusal explains usable stock, protected days and the next review without changing other households.
- **B.** **Given** a matched irrigation diversion in a separate copy, **when** I inspect the lost passage days, **then** the comparison links water reaching farms and downstream users to harvest, stock and delayed freight **and** the carrier compares lighter load, storage, wait, reroute and cancellation using offers, wages, food, time, tolls and losses.
- **C.** **Given** a debt request in Assisted, **when** I reload pending approvals and test Wait, Decline and Delegate at expiry, **then** Wait holds the decision, Decline closes it and Delegate authorizes one permitted decision **and** paused time costs nothing, changed prerequisites refresh the quote and a late duplicate cannot commit.
- **D.** **Given** one moving lot with a known custodian, **when** I take Direct routing control, redirect, save, reopen and return to Automatic, **then** the same carrier, cargo, paid costs, title, debt and surviving obligations continue once **and** obsolete destinations cannot execute and the one final disposition produces no duplicate payment.
- **E.** **Given** each ordered pair of distinct modes across task, person, household, institution and region, **when** I preview, cancel and then commit a permitted transfer at its recorded boundary, **then** all 12 directions work per scope, preserving selection and showing the next owner and time **and** mixed selections retain exceptions by default and current work finishes or incurs its stated cancellation cost exactly once.
- **F.** **Given** a stale revision, denied actor or stranded load, **when** I try to commit the previous order, **then** the current controller retains responsibility and no new goods appear **and** a safe reason is shown and balances expose any creditor loss, including under barter, credit and controlled prices.
- **G.** **Given** a shipment paid on dispatch crossing a scenario boundary, **when** I delay delivery past the monthly close, **then** external trade, title, custody, payment, debt and eventual receipt each have dated counterparts **and** a failed delivery leaves a loss or claim instead of a replacement lot.
- **H.** **Given** overlapping regional and household policies, **when** I expand a mixed selection, preserve narrower exceptions, change one eligible task and hand it back, **then** the review names excluded rows, inherited rules, displaced orders and the effective time **and** the receipt restores the prior selection and speed on explicit resume unless another stop remains.

### Story 05.3: Trace a delivery to a real door

As a resident, I want to inspect the places that support a livelihood so that I can explain why a workshop closed.

**Starts from** · 05.1 and 05.2  
**Requirements** · FR32, FR33, FR49, FR57, FR58, NFR2, NFR4, UX-DR3, UX-DR4, AR2

**Acceptance criteria**

- **A.** **Given** a farmstead, street village and port with outlying holdings, **when** I follow a loaded worker from house to workshop and landing, **then** the route reaches a usable entrance and repeated movement creates a lane **and** shared storage identifies a keeper, purpose and budget.
- **B.** **Given** a potter requiring workspace, clay, fuel and a kiln, **when** I block access, repair, extend and then close the shop, **then** production stops when required access or equipment is lost **and** construction consumes labour and materials and dated foundations, floor heights, changed doors and salvage reconcile to the remaining stock.

### Story 05.4: Separate hunting from land clearance

As a land manager, I want a controlled comparison so that I can identify what caused recovery or loss.

**Starts from** · 05.1  
**Requirements** · FR23, FR25, FR35, FR43, NFR3, NFR11, UX-DR8, UX-DR15, AR3

**Acceptance criteria**

- **A.** **Given** the same weather and habitat, **when** I run hunting only, clearing only, both and neither, then stop interventions, **then** the four histories report timber, fertility, cover and population change by birth, death and movement **and** a non-recovering case identifies missing conditions or marks the cause unknown.
- **B.** **Given** an old field with its label hidden, **when** I ask an observer to identify it, **then** the record captures cited physical evidence **and** incorrect answers remain in the result.

### Story 05.5: Predict habitation from a stream

As a map reader, I want to judge the land before seeing settlement labels so that I can test my reasoning.

**Starts from** · 05.3  
**Requirements** · FR2, FR45, FR58, NFR5, NFR6, UX-DR3, UX-DR11, AR5

**Acceptance criteria**

- **A.** **Given** a settled reach and an empty valley, **when** I hide markers and follow each stream before recording a prediction, **then** map, list and accessible names conceal the answer **and** revealing the dated record shows the earliest habitation, present occupancy and means of support where known.
- **B.** **Given** a plausible but incorrect prediction, **when** I compare it to the history, **then** the explanation records what was inferred and what actually occurred **and** inspection never spawns a settlement.

**E05 exit** · Reconcile twelve monthly balances by good, settlement and cargo. Opening plus production, receipts and recoveries equals consumption, losses, departures and closing. Pair every payment with its recipient. Explain a specialist's food source. Keep stranded goods out of both destination inventories until delivered.

## Epic 6: Transmit knowledge and power

Explain who can teach a craft, support a school or preserve a relic. **Journey** · F4 · Explain lost knowledge and patronage.

### Story 06.1: Distinguish a recipe from a practitioner

As an apprentice, I want to learn how a craft survives so that I can judge the value of a surviving record.

**Starts from** · E05  
**Requirements** · FR2, FR15, FR38, FR39, FR51, NFR4, NFR5, UX-DR4, UX-DR5, AR3, AR5

**Acceptance criteria**

- **A.** **Given** two groups with equal clay, fuel and workspace, **when** one receives a potter and the other an unreadable recipe, **then** only demonstrated knowledge can guide immediate production **and** translation, mistranslation, imitation, import and independent discovery retain distinct evidence.
- **B.** **Given** a potter's death, **when** I compare a trained apprentice, a recipe alone and an untaught village, **then** each subsequent success identifies a practitioner or new discovery **and** failed trials consume reserved time and inputs, leaving knowledge only with witnesses and no automatic transfer from a certificate.
- **C.** **Given** an experimental method with permitted substitutes, **when** I deny a prerequisite, access or equipment, **then** the attempt explains the failed condition before use or records actual losses after work begins **and** secrecy and language limit who can repeat it.

### Story 06.2: Explain who qualifies as a master

As a teacher, I want to see training progress and scarcity so that I can distinguish an earned skill from a population target.

**Starts from** · 06.1  
**Requirements** · FR15, FR24, FR39, FR40, FR43, NFR11, UX-DR4, UX-DR8, UX-DR15, AR8

**Acceptance criteria**

- **A.** **Given** trial aptitude 1 and a relevant occupation, **when** I complete practice at 39, 40, 70 and 90, **then** 39 gains one point, 40 gains half with feedback, 70 requires four successful harder months and 90 needs documented original or teaching achievement **and** missing feedback blocks that gain and a copied credential adds zero.
- **B.** **Given** otherwise equal learners, **when** I vary aptitude from 0.75 to 1.25, practice quality and decay, **then** the ledger shows scaled gains and any configured loss, bounded to 0–100 **and** speciality and alternate routes retain their own cost and evidence.
- **C.** **Given** skill ≥90, **when** I check eligibility, **then** ten practice years, 36 months of instruction or equivalent verified experiments and a demonstrated result are independently required **and** a missing result prevents mastery and migration preserves earned skill.
- **D.** **Given** ten seeds with independently varied ore and agriculture, **when** I compare teacher places, food surplus, student time and method survival, **then** 30 annual censuses count each living master once per census, with under-300 villages targeting below 1/300 and cities ≥2,000 targeting 0.8–1.2% **and** intermediate sizes are separate, an empty band reports insufficient evidence and no one is erased to meet the target.

### Story 06.3: Schedule a change in magic or resources

As a scenario author, I want to vary supply and access separately so that I can compare worlds with different rules.

**Starts from** · 06.1 and 06.2  
**Requirements** · FR16, FR41, FR42, NFR3, NFR4, UX-DR5, UX-DR7, UX-DR10, AR2, AR3

**Acceptance criteria**

- **A.** **Given** the same livelihoods under Off, Constant and Variable, **when** I vary initial creatures, access, replenishment and extraction, **then** Off requires no magic and Constant can change access without changing source output **and** Variable can decline linearly from 100 to a floor of 4 over 250 years or disable decline independently of habitat and earned skill.
- **B.** **Given** separate trials for a new source, a plant carried by a traveller and a demographic shock, **when** I set scope, visibility, recurrence, severity, duration and cancellation, **then** the preview counts eligible subjects and the due event checks traveller, cargo, destination and prior cancellation **and** failed trips and cancelled events grant nothing and external supply requires a declared origin.

### Story 06.4: Trace a school's patron and a relic's custody

As a historian, I want to follow authority and resources so that I can explain a change in teaching or succession.

**Starts from** · 06.2 and 06.3  
**Requirements** · FR25, FR30, FR31, FR41, NFR4, NFR5, UX-DR4, UX-DR6, AR5

**Acceptance criteria**

- **A.** **Given** a family sponsoring a pupil or guild, **when** I check funds, site, upkeep, teacher, food, language and rights, **then** only supported places open and a resident can sponsor only within authority **and** a lost shipment triggers a recorded staffing review and missed lessons.
- **B.** **Given** a disputed succession, **when** alliances or a supply chain change, **then** support, obligations, legitimacy and authority explain changed access, including group splits or mergers **and** an unfunded promise cannot sustain an institution.
- **C.** **Given** a crafted relic, **when** I trace storage through abandonment, **then** maker, effect, cost, owner, custodian, location and last evidence remain linked **and** a gap in evidence cannot invent a later owner.

**E06 exit** · A newly sold glazed jar leads to a living maker or explained import. Ordinary livelihoods operate with magic off. Preserve divergent outcomes without forcing a common ruler, discovery, collapse or practitioner.

## Epic 7: Preserve evidence and futures

Inspect partial evidence and retry from an independent, verifiable present. **Journey** · F3–F6 · Preserve work and investigate two histories.

### Story 07.1: Freeze a clean playable present

As a creator, I want a reusable starting date so that each playthrough can begin independently.

**Starts from** · E06  
**Requirements** · FR1, FR44, FR47, FR55, NFR3, NFR5, UX-DR7, UX-DR13, AR3, AR4

**Acceptance criteria**

- **A.** **Given** an unfinished shipment, tenancy, dispute, altered stream and pending trip, **when** I freeze the present and compute a reference future separately, **then** the checkpoint retains occupancy, work, water, claims, reservations, contracts, pending actions, memories, sequence positions and knowledge **and** the original terrain, clean present, reference and each private playthrough stay independently identifiable.
- **B.** **Given** a player-facing export, **when** I inspect its manifest and reopen the package, **then** required playable state and compatibility data survive **and** author notes, hidden resource hints, sibling runs, diagnostics and future facts are absent.

### Story 07.2: Trace a claim to surviving evidence

As an investigator, I want to inspect a record at its own date so that I can distinguish a credible source from an inference.

**Starts from** · 07.1  
**Requirements** · FR2, FR25, FR33, FR45, FR51, FR53, FR57, FR58, NFR2, NFR5, NFR6, UX-DR3, UX-DR4, UX-DR7, UX-DR8, UX-DR9, UX-DR15, AR5

**Acceptance criteria**

- **A.** **Given** a ledger, damaged record and conflicting testimony, **when** I inspect two dates and follow causes, **then** each surviving fact links to its origin, place, actor and date **and** copied rumours share one source and destruction can leave an explicit unknown.
- **B.** **Given** a historical census sample and a live map, **when** I preview then inspect the selected date, **then** preview labels each basis separately and inspection synchronizes available dated facts **and** a gap never borrows today's occupant and Return to live restores selection without advancing.
- **C.** **Given** a sanctuary in two states, **when** I follow rooms, doors, storage and access from original function to collapse, **then** every blocked entrance identifies a dated change or unknown interval **and** resident search, maps, assistive names, journal and tooltips cannot reveal privileged evidence.

### Story 07.3: Fork, interrupt and resume a history

As a creator, I want to test one changed cause so that I can trust the difference between siblings.

**Starts from** · 07.1 and 07.2  
**Requirements** · FR7, FR17, FR31, FR44, FR45, FR46, FR55, NFR3, NFR4, NFR5, NFR10, UX-DR6, UX-DR7, UX-DR8, UX-DR10, UX-DR15, UX-DR16, AR3, AR4, AR7

**Acceptance criteria**

- **A.** **Given** two clean restarts, **when** I vary workers, zoom, inspection and time compression and run one past the reference horizon, **then** their shared prefix agrees by tick, identity and effect **and** unexpected divergence stops comparison at its first tick while preserving both copies.
- **B.** **Given** an edit that predates a checkpoint, **when** I change one causal rule, **then** the review names the first affected tick and chooses an earlier compatible checkpoint or offers regeneration **and** a labelled child replays accepted external inputs only and retains parent and sibling hashes.
- **C.** **Given** a handover during transit and one unresolved approval, **when** I interrupt, recover and submit an old approval again, **then** the surviving controller and request resume once with previously paid costs **and** the obsolete request is refused, one shipment is credited once and the last verified position is shown.
- **D.** **Given** a single-save challenge, **when** I attempt a restricted restore and then create a separate clean experiment, **then** the in-run restriction holds while the clean experiment remains available **and** swapping comparison sides cannot change the writable branch.
- **E.** **Given** two pinned histories, **when** I compare the last common date and then switch to mismatched units or populations, **then** the table shows B − A only where the basis agrees and offers a named row for each plotted value **and** swapping, sorting and filtering retain branch identity without rerolling any event.

**E07 exit** · Verify reference exclusion in every player projection and NPC belief. Preserve sibling snapshots and shared data. Resume an interrupted journey without reapplying a derived event or duplicating a credit.

## Epic 8: Play two lives

Use remembered evidence to change a delivery as an ordinary resident. **Journey** · F5 and F6 · Suri follows and then intercepts a delivery.

### Story 08.1: Discover the origin of a shop item

As a new resident, I want to follow local clues without a quest arrow so that I can explain an unfamiliar place.

**Starts from** · E07  
**Requirements** · FR1, FR2, FR3, FR48, FR49, FR50, FR51, FR53, FR54, FR56, FR57, FR58, FR59, NFR1, NFR5, NFR6, NFR8, UX-DR1, UX-DR2, UX-DR3, UX-DR9, UX-DR11, UX-DR12, UX-DR14, UX-DR16, AR1, AR5, AR6

**Acceptance criteria**

- **A.** **Given** the clean dawn of day 1, **when** I compare difficulty and choose a permitted role, age band and occupation, **then** the creator sees differences in information, costs, reserves, rivals and recovery **and** the resident begins with local observations and no clue to an undiscovered hazard.
- **B.** **Given** a walkable district, **when** I walk home → shop → old landing → sanctuary and consult a ledger and surviving foundation, **then** the clues have independent origins, accessible evidence dates and testimony shaped by language, trust and incentives **and** an offline session supplies every essential clue and a repeated account counts once.
- **C.** **Given** the same journey with sound muted and reduced motion, **when** I navigate by remapped keys at 200% text, **then** water, footsteps, work, weather and a quiet landing have equivalent captions without revealing hidden causes **and** focus survives scene changes and the map, prompt and journal remain usable without colour.
- **D.** **Given** one relic and a finder with an agreed buyer, **when** I let the day-3 attempt proceed unopposed, **then** the baseline records one recovery, journey, sale and shop receipt **and** a missed observation leaves the resident dependent on evidence rather than privileged history.
- **E.** **Given** a ten-minute district traversal at 1080p, **when** I cross a boundary and interact repeatedly, **then** the recording reports frame-time p95 and achieved rate against NFR8 **and** late visuals simplify while missing world state waits without spending game time.

### Story 08.2: Reach the sanctuary before the finder

As a returning player, I want to act on remembered evidence so that I can explain the changed delivery.

**Starts from** · 08.1  
**Requirements** · FR2, FR3, FR41, FR44, FR49, FR53, FR54, FR55, NFR3, NFR4, NFR5, UX-DR8, UX-DR9, UX-DR15, AR3, AR5

**Acceptance criteria**

- **A.** **Given** a completed observation branch, **when** I start again at dawn and reach the chamber first, **then** day-1 inventory, knowledge and journal start clean and the original item moves once **and** the finder responds to the empty chamber, the shop has no receipt from that finder and any later player sale is distinct.
- **B.** **Given** two matched playthroughs, **when** I inspect the post-run account and authorized creator comparison, **then** the player sees only learned facts while the creator can trace each changed transaction and verify independent day-4 weather in another watershed **and** the signed trade seal repeats the result with magic off.
- **C.** **Given** a rival who arrived first or an object destroyed before recovery, **when** I pursue the lead, **then** unknown, heard, investigated and resolved, contradicted or lost states follow actual evidence **and** an independent clue can reopen the lead and a reward requires discovery or a named funded payer.

### Story 08.3: Choose a response and explain its cost

As a resident, I want fair choices under the same rules as everyone else so that my decisions carry consequences.

**Starts from** · 08.1 and 08.2  
**Requirements** · FR3, FR31, FR48, FR49, FR50, FR51, FR52, FR53, FR56, FR59, NFR5, NFR6, NFR12, UX-DR6, UX-DR9, UX-DR10, UX-DR11, UX-DR14, AR5

**Acceptance criteria**

- **A.** **Given** a permitted household role, **when** I change work, negotiate a contract or delegate a shipment, **then** 0–100 attributes, occupation practice, obligations, kin, trust from −100 to 100 and group standing affect opportunities under the same rules as NPCs **and** a denied redirect reveals no secret and an unrestricted creator edit requires a labelled fork.
- **B.** **Given** strength 50 on a clear 5 km path, **when** I compare 16 kg, 17 kg and more than 20 kg, **then** the first trip takes 75 game minutes at 4 km/h, the second 100 minutes at 3 km/h and the third requires help, transport or another trip **and** time is quoted before commitment, reading pauses and interruption charges only elapsed time once.
- **C.** **Given** tracked equipment or unique goods, **when** I wear, repair, sell, give, steal, salvage or destroy them, **then** each action updates condition, custody and evidence for the original item **and** review shows significant transaction costs before confirmation and failed actions cannot mint replacements.
- **D.** **Given** a contested claim, **when** I try payment, negotiation, refusal, flight and abstract resolution separately, **then** contest score equals skill plus 5 per supporting witness capped at 15 plus 10 for a recognized claim minus fatigue from 0 to 20 **and** the higher score wins, ties keep possession and cost both time, and injury, debt, exclusion or detention persist without leaking private scores.
- **E.** **Given** an optional deadline, failed race or death, **when** I reach the ending, **then** success requires both recovery and explanation and death closes the resident's run by default **and** only authorized spectating, succession, restart or branching remain and the free sandbox has no mandatory end.
- **F.** **Given** five first-time players and five different replay participants, **when** I measure NFR12 without developer overlays, **then** at least four in the first group explain a crossing and separately at least four trace a supplier, with at least three in the second recovering the item and explaining the changed delivery without an arrow **and** the report records attempts, failures, first-clue time, failed approaches and alternative explanations.

**E08 exit** · Reconcile one original object, one controlled change and an unaffected event across clean runs. Verify one shop, two sanctuary states, three settlement layouts, two terrain palettes and four seasons, including accessible cues.

## Epic 9: Scale and reuse the world

Reuse the same land in a different game and resume long experiments offline. **Journey** · F7 · Lin reuses land and resumes a long experiment.

### Story 09.1: Use the same land in two games

As a world builder, I want portable worlds and scenarios so that a second game can start from the same physical facts.

**Starts from** · E08 for final acceptance  
**Requirements** · FR1, FR4, FR8, FR47, FR55, NFR1, NFR2, NFR5, UX-DR13, UX-DR16, AR1, AR4, AR8

**Acceptance criteria**

- **A.** **Given** one physical export, **when** I load it locally into the RPG and a settlement scenario with magic off, **then** geographic facts match while populations and rules are independent **and** no RPG calendar, plot, magic or presentation asset is required by the land.
- **B.** **Given** Physical, Natural, Civilized, Playable and Scenario packages, **when** I inspect dependencies and import each on a second offline PC, **then** only its advertised starting state, versions, modifications and permitted content transfer **and** private branch saves remain separate and the original and unchanged shared terrain survive two divergent edits.

### Story 09.2: Keep a traveller continuous across detail changes

As a player, I want independent simulation and graphics choices so that travelling across a boundary cannot change what I own.

**Starts from** · E08  
**Requirements** · FR17, FR24, FR46, FR50, FR55, NFR2, NFR3, NFR4, UX-DR6, UX-DR7, UX-DR16, AR3, AR6

**Acceptance criteria**

- **A.** **Given** a named carrier moving between detailed and grouped markets, **when** I open and close the view, lower graphics and switch playback speed, **then** one actor, one elapsed journey, one load and all obligations remain **and** a grouped record cannot invent a named witness, teacher or transaction.
- **B.** **Given** Maximum fidelity, Balanced, Lightweight and Custom, **when** I preview regional detail for people, animals, vegetation, markets, water and history, **then** effective intervals, memory, planning, decision frequency, reconsideration triggers and costs are inspectable **and** an outcome-changing approximation starts a labelled variant at its first effect and lower frame rate never silently changes the rules.

### Story 09.3: Recover a long offline run

As a creator, I want measured costs and dependable saves so that I can plan an unattended experiment.

**Starts from** · 09.1 and 09.2  
**Requirements** · FR4, FR8, FR9, FR17, FR46, FR47, FR55, NFR1, NFR7, NFR8, NFR9, NFR10, UX-DR5, UX-DR7, UX-DR10, UX-DR13, UX-DR15, AR4, AR7, AR8

**Acceptance criteria**

- **A.** **Given** Valley survey, Two banks, Long history and Age of magic, **when** I copy, rename, edit, compare, export, restore and reopen presets offline, **then** choices, bounds, seeds, named overrides, excluded edits, dates and dependencies survive **and** a missing version or content mismatch prevents activation and identifies a remedy.
- **B.** **Given** three matched seeds at 28,000 and 240,000 km², **when** I run equal density assumptions including the 500 natural, 300 human and separate 100 reference years of Long history, **then** the report separates generation, export, clean-machine import, continued play, population, time per decade, memory and disk growth **and** NFR7–9 record actual hardware and failures, including the 24 GB and 72-hour limits.
- **C.** **Given** a running simulation, **when** I reach each timed checkpoint threshold, pause manually and force three interruptions including one during save, **then** the earlier of five simulated years or 15 real minutes and each manual pause trigger a save **and** the smaller country returns to inspection in ≤60 seconds each time and damaged copies are retained without replaying paid work.
- **D.** **Given** a target date, shortage, selected event and failed validation, **when** I run without supervision and trigger each stop and a simultaneous case, **then** the earliest boundary is respected and all active reasons remain visible **and** a bounded retry cannot recommit work and failed integrity prevents further writes.

### Story 09.4: Compare long-run outcomes including empty worlds

As a researcher, I want matched independent trials so that I can separate an emergent result from a systematic failure.

**Starts from** · 09.1–3  
**Requirements** · FR40, FR43, NFR3, NFR11, UX-DR8, UX-DR15, AR8

**Acceptance criteria**

- **A.** **Given** ten matched founder and weather seeds, **when** I vary one parameter and compare years 25, 100 and 300, **then** results include population, hunger, mortality, migration, wealth concentration, specialist and mastery shares, trade dependence, habitat loss, method survival and compute time **and** each trial reports its inputs, sample size and empty outcomes separately from the three-seed scale test.
- **B.** **Given** repeated collapse, runaway stocks or universal convergence, **when** I follow the first unexpected divergence, **then** Tools identifies the earliest recorded cause or marks missing evidence **and** failed trials remain in the denominator and the system never edits the population to meet a target.

**E09 exit** · Verify the clean offline Windows export and both game modes. Report every target with its measured result. A missed budget keeps the milestone open and any change in simulation rules requires an explicit variant.
