---
project: Strata
date: 2026-12-15
status: complete
stepsCompleted: [step-01-document-discovery, step-02-gdd-analysis, step-03-epic-coverage-validation, step-04-ux-alignment, step-05-epic-quality-review, step-06-final-assessment]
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
  - '../../index.html'
  - '../../markets.html'
  - '../../generations.html'
  - '../../prepare.js'
---

# Implementation Readiness Assessment Report

**Strata · 15 December 2026 · Post-UX reassessment**

**Decision — Needs work.** Continue the physical survey checks. All 90 prototype tests pass. The isolated survey still fails to save, and the atlas needs to explain a verified break in a supposed land connection. [Read the findings and next steps](#6-readiness-decision).

## 1. Document discovery

The [earlier assessment](implementation-readiness-report-2026-12-15.md) remains the baseline for requirement IDs and story findings. This report records the reassessment separately. Inventory times are local on 15 December 2026.

| Source | Bytes | Modified |
|---|---:|---|
| [../game-architecture.md](<../game-architecture.md>) | 61770 | 12:47 |
| [../project-context.md](<../project-context.md>) | 6363 | 12:52 |
| [implementation-readiness-report-2026-12-15.md](<implementation-readiness-report-2026-12-15.md>) | 87864 | 13:10 |
| [world-generation.md](<world-generation.md>) | 11245 | 11:31 |
| [brief-rpg game-2026-12-15/.decision-log.md](<briefs/brief-rpg game-2026-12-15/.decision-log.md>) | 7897 | 11:27 |
| [brief-rpg game-2026-12-15/addendum.md](<briefs/brief-rpg game-2026-12-15/addendum.md>) | 7656 | 11:27 |
| [brief-rpg game-2026-12-15/brief.md](<briefs/brief-rpg game-2026-12-15/brief.md>) | 6876 | 11:27 |
| [gdd-rpg game-2026-12-15/decision-log.md](<gdds/gdd-rpg game-2026-12-15/decision-log.md>) | 2924 | 11:31 |
| [gdd-rpg game-2026-12-15/epics.md](<gdds/gdd-rpg game-2026-12-15/epics.md>) | 10356 | 11:32 |
| [gdd-rpg game-2026-12-15/gdd.md](<gdds/gdd-rpg game-2026-12-15/gdd.md>) | 35658 | 11:32 |
| [ux-rpg game-2026-12-15/.decision-log.md](<ux-designs/ux-rpg game-2026-12-15/.decision-log.md>) | 4501 | 13:50 |
| [ux-rpg game-2026-12-15/DESIGN.md](<ux-designs/ux-rpg game-2026-12-15/DESIGN.md>) | 16206 | 13:44 |
| [ux-rpg game-2026-12-15/EXPERIENCE.md](<ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>) | 60251 | 13:50 |
| [docs/strata.md](<../../docs/strata.md>) | 4590 | 11:31 |

One GDD and one companion epic plan sit together. The architecture and project context sit one directory above planning. DESIGN and EXPERIENCE are complementary contracts. No conflicting sharded copies or standalone story files were found. The repository also contains the [Atlas](../../index.html), [Economy](../../markets.html) and [Generations](../../generations.html) prototype pages, JavaScript runners and fixtures. No Godot project or C# production project was found. Existing saves are inputs only.

## 2. GDD analysis

[Jump to coverage](#3-epic-coverage-validation) · [UX alignment](#4-ux-alignment) · [Story review](#5-epic-quality) · [Decision and next work](#6-readiness-decision)

The GDD is version 1.0. It defines the simulation and the first playable investigation in prose. The register below preserves the earlier report's 59 functional and 12 non-functional identifiers. Each entry uses the cited GDD lines, with table cells separated by dots. Expand either register for the full requirements.

### Functional requirements

<details>
<summary>59 functional requirements</summary>

#### FR1 · Local world, creator and resident perspectives (L15,21)

> Create a world locally, let its inhabitants make a history, then enter it as one of them.
>
> Strata is a **local world simulator** for different games. Its first game is a single-player, top-down 2D PC RPG. World builders can study causes with full information. A resident sees the same world through imperfect evidence. The distinctive test is whether learning the history of a place changes a player's decisions on a second run.

#### FR2 · Land, livelihoods, evidence and intervention loops (L35-42)

> P1 · Read the land · Follow a stream, cross a pass or search for a former shoreline · A player predicts a viable route or explains a barrier from the terrain.
>
> P2 · Account for livelihoods · Spend a household's last surplus on seed, an apprentice or a shipment · A specialist's food, time, tools and teachers have sources.
>
> P3 · Trace knowledge · Trust a rumour, inspect a register or find a practitioner · Evidence has a date, origin and limits. Some truths can be lost.
>
> P4 · Change a future · Act on remembered events at a cost · The intervention changes the relevant outcome. Unrelated events remain reproducible.
>
> **Creator loop.** Set conditions → generate → inspect a surprising result → trace its causes → fork one variable → compare. The reward is a reusable place or a falsifiable explanation. A dry valley can be a successful result.
>
> **Resident loop.** Hear a claim → consult a map or witness → travel, work or trade → spend time and resources → inspect what changed. Earn money, relationships, access and understanding. A new clue or a consequence prompts the next choice. Replaying preserves player knowledge while the resident starts fresh.

#### FR3 · End conditions, death, continuity and scenarios (L44)

> **End state.** The sandbox has no required winner or final era. Optional scenarios define a date, success condition and failure condition. For the first investigation, success means recovering the object and explaining the changed delivery. Losing the race still offers clues. Death closes that resident's run by default. Spectating, succession, restarting or branching are configurable. An extinct settlement stays visible through its remains. Simulation can continue beyond the reference horizon.

#### FR4 · Creation modes, scenario restrictions and preset management (L48)

> Discovery generates unseen land and history, including isolated starts. Selection permits geographic review before choosing a region. World builder exposes all controls, including local edits. A creator can publish a local scenario for any of the three modes and restrict what players see or change. A preset is a starting point. Every proposed preset can be copied, renamed, compared, exported, restored and edited.

#### FR5 · Scoped inheritance, provenance and reset (L52)

> 1. Choose the game rules and physical units. Apply a world preset, then regional overrides, then specific group or site settings. A more specific value wins within its scope. The editor shows the effective value, its origin and a reset-to-inherited action.

#### FR6 · Fixed and sampled values, locks, trials and ordered changes (L53)

> 2. Each adjustable field supports a fixed value or a seeded range where meaningful. A creator can lock a value, vary it across trials or schedule an event to change it. Show units, allowed bounds, affected regions, earliest changed year and dependencies. Equal-priority conflicting edits require an explicit order. A locked value cannot silently change.

#### FR7 · Initial constraints, maintenance, previews, rollback and forks (L54-55)

> 3. Distinguish starting facts from ongoing rules. A deposit or a navigable reach may be required at year zero. Keeping it navigable for centuries would require physical maintenance or an explicitly labelled scenario intervention.
>
> 4. Preview the consequences before committing. Reject a hard contradiction with the reason, nearest feasible alternative and affected area. Soft preferences show degree of fit. Undo or discard restores the previous world. Editing a past condition creates a new branch from the earliest affected point.

#### FR8 · Resolved configuration, sources and compatibility checks (L56)

> 5. Save resolved settings, original choices, rule versions, calendar, seeds, edits and overrides together. A shared local scenario contains data and references to required content. Missing rules or content produce an actionable compatibility report before simulation starts.

#### FR9 · Four editable presets, playable area and boundary inputs (L60-67)

> Starter preset · Editable starting values · Main use
>
> Valley survey · 25 × 20 km inspection window inside a full drainage survey, no inhabitants, initial seasonal cycle · Rapid site selection and terrain checks
>
> Two banks · 28,000 km² country, 50 natural years, 3 founding groups, 20 years of human prehistory plus 100 scenario years, magic off · Compare arrivals, food, travel and learning
>
> Long history · Approximately 240,000 km² of playable terrain, 500 natural years, 300 human years and a separate 100-year reference future · Local unattended generation with checkpoints
>
> Age of magic · Copy any geography, enable creatures and abundant power, optional decline over 250 years toward 4% residual supply · Test exceptional individuals, relics and changing institutions
>
> The map size measures playable territory. Show actual land and water areas separately. The existing 400 × 200 km survey and smaller country remain comparison cases. Allow arbitrary connected shapes and island groups. A narrow view must include incoming drainage and trade from beyond its edges.

#### FR10 · Terrain and deposit controls (L71)

> Planet and terrain · Seed, continent count and separation, latitude, sea level, relief, rock, faults, soil depth, ore type, grade and quantity · Report connected landmasses at the chosen scale. Bare bedrock has no ordinary crop yield.

#### FR11 · Climate and water controls (L72)

> Water and climate · Prevailing wind, rainfall, seasonal temperature, runoff, groundwater, erosion, sediment, flood frequency, drought and exceptional events · Water enters, leaves or remains stored. Upstream edits can affect other regions.

#### FR12 · Ecology controls (L73)

> Ecology · Natural years, initial species mix, habitat limits, growth, predation, competition, migration, fire and succession · Reproduction, deaths, harvests and migration explain changes. An absent species needs a source to return.

#### FR13 · Population controls (L74)

> People · Independent arrivals, origin, language, household structure, age and sex distributions, health, aptitude, fertility, mortality, migration, inheritance and authority · Counts reconcile to named or grouped residents. No one is present before arrival or birth.

#### FR14 · Production controls (L75)

> Production · Crop tolerances, rotation, yield, flock size, labour, reserves, losses, transport, prices, taxes and credit · Each output consumes work and inputs. Every transfer has two sides.

#### FR15 · Learning controls (L76)

> Learning · Starting methods, discoverability, experiment costs, teacher capacity, literacy, teaching languages, guild access and skill loss · A document, a reader and a practitioner are separate facts.

#### FR16 · Fantasy controls (L77)

> Fantasy · Off, constant sources, local sources, creatures, regeneration, extraction, decline timing, floor, magical aptitude and relic persistence · Ordinary worlds can run without magical dependencies. A source's output differs from access to it.

#### FR17 · Time, detail and variant controls (L78)

> Time and detail · Season length, years to simulate, checkpoint interval, named residents, distant activity, simulation pace, optional goals and event schedules · View distance and presentation speed cannot change outcomes. Any rule-changing approximation defines a labelled variant.

#### FR18 · Ranked search by area, river distance and walking time (L82)

> Search leaves geography untouched. Specify a flat 1 km² patch, ore 5 ± 1 km upstream measured along the river, and an optional safe landing. Rank candidates by the chosen criteria. Show both water distance and walking time. A dry ridge between two nearby points can invalidate the request.

#### FR19 · Anchored regeneration, direct editing and impact preview (L84)

> Local regeneration holds selected anchors while changing unlocked surroundings. Direct editing lets a creator shape a ridge, river bank or rock exposure. Offer 100 m, 500 m and 2 km brushes as trial scales where survey detail permits. Distinguish estimated terrain from surveyed detail. Preview shifted drainage, floodplain, soil, habitat and affected existing settlements. Never pass a river through a ridge merely to satisfy an endpoint.

#### FR20 · Navigation by reach, month, boat and crew (L86)

> Test boat access with a chosen draft, safe clearance, flow limit, obstacles and months of use. For the valley trial use 0.5 m draft plus 0.2 m clearance along the full route for three named months. Show the first failing reach and month. Seasonal or all-year passage is optional. A passable river alone supplies neither a boat nor a crew.

#### FR21 · Natural, human and scenario calendars (L92)

> The physical clock starts before settlement. Human year 1 begins when the first human group is present, including any established population with a generated past. A scenario can display another calendar. A traveller taking three days still consumes food for three days during accelerated time.

#### FR22 · Geology, water balance, changing terrain and downstream effects (L96-97,103)

> Planet and geology · At creation or an explicit geological change · Continental separation, uplift, rock and drainage constrain routes, soil and deposits.
>
> Weather and water · Daily, with shorter steps during a flood that could close a crossing · Account for rain, upstream inflow, evaporation, storage, extraction and runoff. Mark wetlands, seasonally dry channels, outlets and closed basins.
>
> A field's soil can build up or wash away. Deposits can be buried or exposed. Tree cover, fires and forage change animal movement. A diversion can increase farm output and close a downstream ferry. The extra crops can support a school even as the ferry settlement loses its income. Measure both effects. A river may join another stream, reach the sea, drain into a lake or disappear in a dry basin. Crossing the edge of a survey is an unresolved continuation unless the wider map establishes the outlet.

#### FR23 · Ecological dynamics and disturbances (L98)

> Ecology and land use · Monthly growth and migration, seasonal harvest, disturbances when they occur · Logging changes cover and timber stocks. Competition, food, predation, births, deaths, fire and migration explain local abundance.

#### FR24 · Household time, journeys, trade and institutional reviews (L99-100)

> Households and travel · Daily work and consumption, journeys paid by elapsed time · A worker away on a caravan cannot tend the same field that day. Record interruptions and remaining cargo.
>
> Trade, training and institutions · At shipment and delivery, monthly accounts, annual staffing review · Surplus and training capacity support specialist jobs. Check food and authority again when conditions change.

#### FR25 · Historical cause and surviving trace (L101)

> Historical evidence · At each consequential change · Preserve the cause, place, date, actors and surviving trace of a change. A later witness may know only part of it.

#### FR26 · Sample, specify or pin founders and preview viability (L107)

> A creator may specify everything, sample everything or pin exceptions. Start with a group, then override households and individuals. Preview a census, resource balance, arrival route, language coverage and likely shortages before committing. A dangerous but physically possible start is allowed.

#### FR27 · Group origins, rosters, resources, knowledge, institutions and relations (L111-116)

> Origin and movement · Local prehistory, named neighbouring society or outside arrival. Set dates, waves, route, destination preferences, transport capacity, delays and return conditions.
>
> Population · Exact roster or sampled households. Set size, age bands, sex distribution, kinship, dependants, prior experience, health, languages, aptitude distributions and inheritance rules.
>
> Material base · Days of food, water, seed lots, livestock, tools, goods, land claims, coin, credit and debts. Choose condition, owner and transport.
>
> Knowledge · Practitioners by skill, apprentices, oral traditions, scripts, readable and unreadable records, known routes, beliefs, disputed claims and rediscovery opportunities.
>
> Institutions · Family obligations, communal stores, property, guilds, schools, faiths, legal customs, political succession, obligations to outsiders and starting disputes.
>
> Relationship to place · Known resources, rights of access, migration pressures, preferences, rivals, agreements, prior contact and willingness to trade.

#### FR28 · Two banks arrivals, failed constraints and recorded retries (L118)

> **Example arrivals in Two banks.** Run 50 natural years. Generate a coastal community's 20 founding years before the scenario opens. Scenario year 1 is human year 21. The scenario runs through human year 120. At opening, 12 foraging households enter the upper valley with 30 days of portable food. In scenario year 6 (human year 26), 20 farming households arrive with seed, animals and a 90-day reserve. The community may have moved or vanished before either wave. The creator can require an occupied port at opening as a hard initial constraint. If the prehistory fails it, show the failure and offer a new trial. A new trial is recorded.

#### FR29 · Founding snapshots, source debits, boundaries and capacity (L120)

> An established society needs a prehistory or an explicit founding snapshot. In the latter case, imported facts such as a built mill, unpaid debts or a hereditary claim carry a declared origin and an earliest reliable date. Unknown earlier owners remain unknown. Travellers from a simulated neighbour leave its roster and stores exactly once. External groups declare their initial endowment at the boundary. Reject a party assigned to two places or a convoy overloaded with goods. Permit a party with no trained farmer to carry seed.

#### FR30 · Labour, authority, institutions and social change (L122)

> Members cooperate within households, pool or retain income according to custom and allocate limited working hours. Physical strength and magical ability can create leverage. Authority also depends on wealth, supporters, obligations, legitimacy and the means to keep promises. An influential patron can found a school only with a site, a teacher, upkeep and food. A change of leadership can alter access. Family ties, guild membership and language affect who receives instruction. A society may split, merge, negotiate or migrate.

#### FR31 · Communal priorities, autonomous occupations and bounded delegation (L124)

> The creator can set communal priorities and let households choose occupations. A resident can negotiate a contract, sponsor a pupil or delegate a shipment within their means and authority. An unrestricted editor intervention creates an explicitly marked alternate history.

#### FR32 · Camps, paths, site forms and shared stores (L128)

> A candidate site has resources and possible paths. First settlers choose camp locations and build shelters. Repeated movement establishes lanes between doors, work sites, water and neighbours. Use the prototype's 2 m planning squares for the first district test. A site can be a lone farm, scattered holdings, a street, a green or a port with outlying hamlets. Shared storage requires a reason, a budget and a keeper.

#### FR33 · Usable buildings, lifecycle, routes and persistent remains (L130)

> Buildings need usable entrances, space for their function, materials, ownership and maintenance. A potter needs clay access, fuel, a kiln, workspace and a route to customers. Test the route with a loaded worker. Extensions consume labour and materials. Repair, change of use, fire, collapse, rebuilding and salvage leave dated traces. A ruin may obstruct a former doorway. A demolished workshop cannot keep producing. Preserve foundations, floor elevations, paths, entrances and buried remains where they can affect later use.

#### FR34 · Rations, legacy units, surplus and labour (L134,138)

> One trial ration feeds one adult for one day. In the existing monthly prototype food is measured in adult-month portions. For comparison only, convert one adult-month into that month's number of adult-day portions. Do not reinterpret old saves. Children under six consume 0.45 adult portions a day, ages 6–12 consume 0.7 and older residents consume one in the reference preset.
>
> **Worked example.** Over 30 days, 80 adults and 20 children aged 6–12 need 2,820 adult-day portions. With 3,300 available and 300 lost or reserved for seed, only 180 remain. That supports six additional adults for the month if there are no other claims. A seventh requires imports, existing reserves or a reduction elsewhere. Existing adult specialists are already included in the 80. The labour budget is separate. Reassigning a farmer can reduce next season's supply.

#### FR35 · Food sources, rotation, plot state and tenure (L136)

> A household can plant crops suited to local soil, grow an orchard, gather wild foods, fish, keep livestock, hunt or earn imports. Annual crops require seed, work and a season. The comparison preset gives orchards four years to full output and requires a break after three cereal seasons. Exposed rock yields no ordinary crop. Food, fodder, seed and spoilage are distinct uses. Exhaustion and recovery persist by plot and tenure.

#### FR36 · Stock, title, payments, obligations and exchange settings (L140)

> For each food or good, opening stock plus production, receipts and recoveries must equal consumption, losses, departures and closing stock. Goods on the road belong to one cargo. A sale can transfer title before delivery. Every payment has a payer and recipient. Debts and taxes record both parties. A failed delivery cannot mint a replacement. Optional currency, barter, contracts, tolls, price controls, crop-specific spoilage and dietary needs have independent settings.

#### FR37 · Prices, route alternatives, trade failure and losses (L142)

> Local prices respond to actual offers, scarcity, transport costs and alternatives. A carrier compares expected receipts against purchase, wages, food, tolls, losses and time. A closed river can prompt lighter loads, storage, a land route or cancellation. A metal-rich town can import food only from a source with produce to spare. Exporting all the ore may prevent local experimentation. Inspect shortages, abandoned inventory and creditor losses, including when trade fails.

#### FR38 · Discovery, experimentation, translation and loss (L146)

> **Discovery.** Define physical requirements for each method, possible substitutes, usable workspaces, relevant skills and observable results. An experiment reserves materials, work time and equipment. Failure records what was consumed and what someone learned. A success belongs first to its witnesses. Permit independent discovery, mistranslation, incomplete instructions, secrecy, imitation and eventual loss. A potter's surviving jar can inspire a trial. A recipe in an unreadable script requires translation before it can guide work.

#### FR39 · Proficiency, practice, access and achievement (L148)

> **Proficiency.** Skill ranges from 0 to 100 per occupation. In the trial curve, each completed relevant work month adds one point below 40. From 40 to 69 the base is half a point with feedback or a supervised project. From 70 to 89 it takes four successful months with increasingly demanding work per point. Aptitude scales those gains from 0.75 to 1.25. Above 89 require a documented original or teaching achievement per point. Set access, practice quality, decay, field specialities, costs and alternative routes per profession. A copied certificate grants no skill.

#### FR40 · Mastery criteria, cohort measurement and retained skill (L150)

> **Mastery.** Start eligibility at 90, with at least ten years of relevant practice, 36 months of instruction or equivalent independently validated experiments, and a demonstrated result. Materials and teachers are scarce. Measure the share of living masters among all residents against the creator's targets of less than 1 in 300 in small villages and about 1 in 100 in larger cities. For the first balance test, pool villages below 300 residents and cities of at least 2,000 over 30 annual censuses. Target 0.8–1.2% for the city band. Report intermediate settlements separately. Count each master once per census. If a band is empty, report insufficient evidence. A visiting or migrating expert keeps their skills. Adjust training costs and opportunities if the ratios drift. Never erase an expert to meet a statistical target.

#### FR41 · Magic regimes, decline, access and relic history (L152)

> **Magic.** Off removes magical dependencies, sources and abilities. Constant fixes source output while access can change. Variable allows local sources, replenishment, use, extraction, habitat effects and scheduled changes independently. Trial decline begins at an adjustable date and linearly reduces natural supply from 100 to 4 over 250 years. The residual 4 sets a floor on that supply. Living creature counts still depend on the habitat. Training uses available supply, aptitude and time. Existing practitioners keep earned ability unless the chosen rules specify decay. Their deaths can end exceptional power. Wealth, alliances and institutions may outlive them. A creator can disable decline entirely. Record who creates a relic, what it does, its costs, custody, storage and last known evidence.

#### FR42 · Scheduled events, eligibility, cancellation and external sources (L156)

> Use the same causality rules in free simulation, private experiments and goal-driven play. Scenario events can create a local magical source, introduce a medicinal plant through a traveller or apply a fictional demographic shock to a selected population. Set dates, prerequisites, location, duration, recurrence, severity, visibility and cancellation rules. Preview the eligible population and likely dependencies. On the due date, check that the traveller, item and destination still exist. If the trip fails, record why. Only explicit external interventions introduce resources without a local source.

#### FR43 · Matched experiments and diagnostics (L160)

> Compare 10 matched weather and founder seeds at 25, 100 and 300 years. Report hunger, mortality, migration, wealth concentration, specialist shares, trade dependence, habitat loss, method survival and time spent computing. Include empty worlds in the results. Repeated identical collapses, runaway inventories or universal technological convergence require causal investigation. A genuine famine, an uninhabited region or a stable magical society can be correct.

#### FR44 · Restarts, experimental copies and single-save challenges (L162)

> Restarting is a learning tool. Restoring the same checkpoint with unchanged choices reproduces the same relevant results. Inspection, zoom, cosmetic variety and saving cannot reroll a harvest or create stock. Optional single-save challenges limit restores within a run while keeping clean experimental copies separate.

#### FR45 · Map inspection, causal tracing and comparison (L168)

> Choose a preset, describe a place, compare candidates, inspect a cell and save a reusable world. The map shows the active scale, layer, date and uncertainty. Selecting a river highlights its catchment and downstream dependencies. Selecting a household traces its suppliers. Each explanation can be followed back to a physical fact or an explicitly authored starting condition. Pin two dates or histories to compare them.

#### FR46 · Pointer, keyboard, playback and unattended stops (L170)

> On PC, drag to pan, scroll to zoom, click to inspect and Shift-click to compare. Arrow keys move focus, Enter opens detail and Escape backs out. Ctrl+Z reverses a pending edit. A keyboard-accessible list mirrors selectable places. Space pauses, and controls allow one day, one month, one year or a target date. Offer 1×, 4× and 16× playback. Fast generation can run unattended and stop on a date, shortage, chosen event or failed validation.

#### FR47 · Local saves, export scope, import preview and sharing (L172)

> Save local scenarios, land only, a playable present or a private branch. Preview file contents and affected dates before importing. Keep author notes, concealed resources and the future out of ordinary player exports. Local sharing in the first release needs no public gallery. Creators can share goals, locked parameters or a seed alone. Reproducing an edited world requires its settings and edits as well as its seed.

#### FR48 · Roles, attributes, relationships and shared progression (L178)

> Control one ordinary resident at a time. Choose a household role, age band and prior occupation within the scenario. Physical strength, dexterity, endurance, reasoning, social aptitude and optional affinity for magic each use 0–100 values. They affect work capacity and learning. Occupations change with opportunity. Use the same proficiency curve, obligations and finite time for residents and the player. Relationships track trust from −100 to 100, promises, kinship and standing with named groups.

#### FR49 · Item identity, custody, load limits and wear (L180)

> Items have a quantity or a unique identity, owner, custodian, location, condition and origin. A trial adult can carry 10 kg plus 0.2 kg per strength point. A load above 80% slows walking by a quarter. Larger loads need multiple trips, a helper or transport. Equipment wears through use. Repair, sale, theft, gift, salvage and destruction move or change the original item and any evidence. Rarity follows supply and history.

#### FR50 · Movement, interaction costs, confirmation and interruption (L184)

> Walk with remappable movement keys or select a destination. Interact with a highlighted person, object or doorway, inspect the cost in time and confirm significant transactions. At 4 km/h a clear 5 km footpath takes 75 game minutes before slope, burden or interruptions. A normal minute of active play represents ten game minutes in the trial preset. Pause while reading. Waiting and fast travel advance the same world clock and can be interrupted by a closure, a missed meeting or changed conditions.

#### FR51 · Dialogue, evidence, knowledge boundaries and offline clues (L186)

> Ask about people, places, goods and events. A reply depends on witnessed events, received claims, language, incentives and trust. Record when and how the speaker learned a claim. A copied rumour shares its original source. A witness to last year's ferry cannot certify today's crossing. Keep world truth, surviving evidence, NPC beliefs and the player's journal distinct. Every essential clue works offline with deterministic text. Optional generated dialogue can express known facts only.

#### FR52 · Conflict options, scoring and outcomes (L188)

> Conflict can be settled through payment, negotiation, refusal, flight or an abstract contest. For an unresolved claim in the first trial, score each party by relevant skill (0–100), plus 5 per supporting witness up to 15, plus 10 for a locally recognized claim, minus fatigue (0–20). The higher score wins the immediate dispute. A tie retains current possession and costs both parties time. Outcomes can include injury, debt, exclusion or detention. Combat-specific controls and party tactics are outside the first playable experiment. Magic respects the same training and access constraints for both sides.

#### FR53 · Journal transitions, rewards and competing actors (L192)

> The world can advance while the player ignores a lead. A journal entry progresses from unknown to heard, investigated and resolved, contradicted or lost. A later independent clue can reopen it. A reward comes from a named party with resources or from the discovery itself. An NPC can arrive first. A destroyed object can leave a recoverable explanation. Optional mysteries may remain uncertain.

#### FR54 · Baseline, intervention, independent weather and seal variant (L194-197)

> 1. **Present.** At dawn on day 1 one relic rests in an abandoned sanctuary. A ledger and a surviving foundation offer distinct clues. A trader has agreed to buy the relic from a finder who intends to visit on day 3. Another watershed has a weather event on day 4.
>
> 2. **Observe.** Let the finder attempt the trip. In the controlled baseline verify access, recovery, a journey and sale. The shop receives exactly one relic. The player learns its origin through records and testimony.
>
> 3. **Intervene.** Restart with the same inventory and journal as day 1. Reach the chamber first. The finder can still travel but must respond to an empty chamber. The shop receives nothing from that finder. If the player sells the relic later, record this separate transaction.
>
> 4. **Compare.** The unrelated weather event remains unless there is a real causal path to it. The player can inspect a spoiler-safe account after the run. A developer can inspect both histories in full. A no-magic variant uses one signed trade seal instead of a relic.

#### FR55 · Terrain, present, reference, branches and resumable state (L201)

> Preserve the original terrain, a clean playable present, a separately computed no-player future and one branch per playthrough. Save in-transit cargo, unfinished contracts, occupancy, ongoing construction, water changes, knowledge, memories and pending events at the present. A future event has no standing as a current fact. Continue a live branch beyond the reference date if desired. Reopening a saved branch retains discoveries made there. A clean restart resets the journal and resident knowledge. Record the reason for every changed transaction in the controlled test.

#### FR56 · Difficulty, learning sequence and risk warnings (L205)

> Start with visible local clues, then combine regional evidence and conflicting testimony. Difficulty presets adjust information access, travel costs, reserves, rival activity and recovery options. They do not insert mandatory outcomes. In creator mode, show which settings differ between presets. In play, give a warning grounded in the resident's knowledge before committing to a known risky journey.

#### FR57 · Five spatial scales, survey authority and connections (L209-215)

> Planet and region · Distinct landmasses, geological belts and broad climates · Return to the same coordinates through two zoom paths.
>
> Territory · Catchments, crossings, productive land and isolation · A passable route and a blocked route are distinguishable.
>
> Valley · Supply, time and seasonal constraints · Compare an upstream diversion against the baseline.
>
> District · Work, housing, tenancy and the persistence of roads · Walk from a home to a working shop and an old landing.
>
> Interior · Construction, occupation, alteration and abandonment · Trace the sanctuary's original function and a later collapse.
>
> Planet-scale coastlines are provisional. Use local surveyed ground for actual crossings. A camera change cannot redraw the saved basin. Mark the boundary explicitly when proposing a new survey. Test poles, map seams, isolated islands and inaccessible sites. Offer regional connections by water only when a viable craft, route and crew exist.

#### FR58 · Visual evidence, route conventions, hidden information and art scope (L219)

> A top-down 2D survey gives way to streets, plots and interiors. Keep scale bars, seasons, dates, upstream arrows and evidence dates visible on demand. Pair colour with texture and shape. Use solid lines for observed roads, broken lines for uncertain routes and dated annotations for old courses. The player map hides undiscovered ore and developer scores. The first art budget covers two terrain palettes, four seasonal states, three settlement layouts, one shop, one sanctuary with two historical states and one traceable object.

#### FR59 · Sound cues, equivalent text and player settings (L221)

> Use running water, footsteps, distant work and weather as local clues. A quiet landing after a diversion should sound different. Provide text equivalents, independent ambience, music and effect levels, adjustable type, remapping, pause, reduced motion and a colour-independent map key. No essential clue requires hearing or distinguishing two colours.

</details>

### Non-functional requirements

<details>
<summary>12 quality and measurement requirements</summary>

#### NFR1 · Local PC, offline input and generation independence (L21,225)

> Strata is a **local world simulator** for different games. Its first game is a single-player, top-down 2D PC RPG. World builders can study causes with full information. A resident sees the same world through imperfect evidence. The distinctive test is whether learning the history of a place changes a player's decisions on a second run.
>
> PC first, offline, keyboard and mouse. Steam is the intended destination. Keep generation independent of graphics and local model availability. Future first-person exploration should retain the same distances, heights, openings and object locations. Engine choice belongs to architecture.

#### NFR2 · Reusability and spatial fidelity (L29,225)

> The first deliverable is physical land usable by a second game without inheriting the RPG's calendar, magic or plot. The second is a living history with records of its causes. The third lets a player change one chain of events. The [game brief](<briefs/brief-rpg game-2026-12-15/brief.md>) sets out the creative direction.
>
> PC first, offline, keyboard and mouse. Steam is the intended destination. Keep generation independent of graphics and local model availability. Future first-person exploration should retain the same distances, heights, openings and object locations. Engine choice belongs to architecture.

#### NFR3 · Presentation independence and deterministic replay (L78,162,254)

> Time and detail · Season length, years to simulate, checkpoint interval, named residents, distant activity, simulation pace, optional goals and event schedules · View distance and presentation speed cannot change outcomes. Any rule-changing approximation defines a labelled variant.
>
> Restarting is a learning tool. Restoring the same checkpoint with unchanged choices reproduces the same relevant results. Inspection, zoom, cosmetic variety and saving cannot reroll a harvest or create stock. Optional single-save challenges limit restores within a run while keeping clean experimental copies separate.
>
> - Reproduce terrain, arrivals and observable reference events from identical inputs across ten seeds. No duplicated unique items, unexplained inventory differences or future facts in the present.

#### NFR4 · Legacy units, origin, conservation, feasibility and isolation (L134,140,254,263)

> One trial ration feeds one adult for one day. In the existing monthly prototype food is measured in adult-month portions. For comparison only, convert one adult-month into that month's number of adult-day portions. Do not reinterpret old saves. Children under six consume 0.45 adult portions a day, ages 6–12 consume 0.7 and older residents consume one in the reference preset.
>
> For each food or good, opening stock plus production, receipts and recoveries must equal consumption, losses, departures and closing stock. Goods on the road belong to one cargo. A sale can transfer title before delivery. Every payment has a payer and recipient. Debts and taxes record both parties. A failed delivery cannot mint a replacement. Optional currency, barter, contracts, tolls, price controls, crop-specific spoilage and dietary needs have independent settings.
>
> - Reproduce terrain, arrivals and observable reference events from identical inputs across ten seeds. No duplicated unique items, unexplained inventory differences or future facts in the present.
>
> **A1 · Reference hardware.** Verify with measurements before setting minimum specifications. The fast and long presets are design targets. All authored starting values are editable defaults. The non-negotiable rules for a coherent history are explicit origins, conserved transfers, physical feasibility, reproducibility and no leakage of future information.

#### NFR5 · Information boundaries and save fidelity (L186,201)

> Ask about people, places, goods and events. A reply depends on witnessed events, received claims, language, incentives and trust. Record when and how the speaker learned a claim. A copied rumour shares its original source. A witness to last year's ferry cannot certify today's crossing. Keep world truth, surviving evidence, NPC beliefs and the player's journal distinct. Every essential clue works offline with deterministic text. Optional generated dialogue can express known facts only.
>
> Preserve the original terrain, a clean playable present, a separately computed no-player future and one branch per playthrough. Save in-transit cargo, unfinished contracts, occupancy, ongoing construction, water changes, knowledge, memories and pending events at the present. A future event has no standing as a current fact. Continue a live branch beyond the reference date if desired. Reopening a saved branch retains discoveries made there. A clean restart resets the journal and resident knowledge. Record the reason for every changed transaction in the controlled test.

#### NFR6 · Keyboard access, sensory alternatives and readability (L170,219,221)

> On PC, drag to pan, scroll to zoom, click to inspect and Shift-click to compare. Arrow keys move focus, Enter opens detail and Escape backs out. Ctrl+Z reverses a pending edit. A keyboard-accessible list mirrors selectable places. Space pauses, and controls allow one day, one month, one year or a target date. Offer 1×, 4× and 16× playback. Fast generation can run unattended and stop on a date, shortage, chosen event or failed validation.
>
> A top-down 2D survey gives way to streets, plots and interiors. Keep scale bars, seasons, dates, upstream arrows and evidence dates visible on demand. Pair colour with texture and shape. Use solid lines for observed roads, broken lines for uncertain routes and dated annotations for old courses. The player map hides undiscovered ore and developer scores. The first art budget covers two terrain palettes, four seasonal states, three settlement layouts, one shop, one sanctuary with two historical states and one traceable object.
>
> Use running water, footsteps, distant work and weather as local clues. A quiet landing after a diversion should sound different. Provide text equivalents, independent ambience, music and effect levels, adjustable type, remapping, pause, reduced motion and a colour-independent map key. No essential clue requires hearing or distinguishing two colours.

#### NFR7 · Reference environment and authoring latency (L227,231)

> [ASSUMPTION: A1] Planning reference for the first measurement is an eight-core Windows PC with 32 GB RAM and SSD storage. Record the actual processor, graphics hardware, memory, build and settings for each measurement. These targets are unmeasured.
>
> Fast authoring · Median under 30 seconds for five cold valley surveys. Preview a selected field within 250 ms at the 95th percentile over 100 selections after loading.

#### NFR8 · Frame-time target and workload (L232)

> Resident view · 1080p at 60 frames/s, 95th percentile frame time at most 16.7 ms during ten minutes of walking, interacting and crossing a district boundary.

#### NFR9 · Scale, growth, time and memory (L233)

> Scale trial · Compare 28,000 and 240,000 km² with the same population-density assumptions. Record population, elapsed time per decade, peak memory and save growth for three seeds. Trial budget of 24 GB peak memory and 72 hours for the Long history preset.

#### NFR10 · Checkpoint frequency and interruption recovery (L234)

> Recovery · Save at least every five simulated years or 15 real minutes, whichever comes first, and on manual pause. Test three forced interruptions. Restore to inspectable state within 60 seconds for the smaller country.

#### NFR11 · Balance and longitudinal measurement (L150,160)

> **Mastery.** Start eligibility at 90, with at least ten years of relevant practice, 36 months of instruction or equivalent independently validated experiments, and a demonstrated result. Materials and teachers are scarce. Measure the share of living masters among all residents against the creator's targets of less than 1 in 300 in small villages and about 1 in 100 in larger cities. For the first balance test, pool villages below 300 residents and cities of at least 2,000 over 30 annual censuses. Target 0.8–1.2% for the city band. Report intermediate settlements separately. Count each master once per census. If a band is empty, report insufficient evidence. A visiting or migrating expert keeps their skills. Adjust training costs and opportunities if the ratios drift. Never erase an expert to meet a statistical target.
>
> Compare 10 matched weather and founder seeds at 25, 100 and 300 years. Report hunger, mortality, migration, wealth concentration, specialist shares, trade dependence, habitat loss, method survival and time spent computing. Include empty worlds in the results. Repeated identical collapses, runaway inventories or universal technological convergence require causal investigation. A genuine famine, an uninhabited region or a stable magical society can be correct.

#### NFR12 · Comprehension, intervention and reporting (L255-257)

> - Four of five first-time players identify the reliable crossing or explain why it is blocked without a developer overlay. Four of five can trace a shop item to a supplier.
>
> - In a separate five-person replay test, at least three intervene successfully without a quest arrow and explain the missed delivery. Record time to first clue, failed approaches and alternative explanations.
>
> - Each test reports the number of attempts and failures. A small playtest guides iteration and cannot establish market demand.

</details>

### Additional requirements and completeness

The brief and addendum support both fast experiments and multi-day generation, independent control over the land and inhabitants, and local reuse. Keep the survey reusable without the RPG. The GDD's scope and rollout at lines 23–29, 238–250 and 261–263 distinguish proposals from measured results. PC single-player is the first target. Public hosting, multiplayer, a full first-person client and a mandatory live model are outside it.

Use the architecture and project context for the .NET 10 simulation, CLI and Windows Godot 4.8 .NET client. The four control modes and detail presets refine FR31 and FR17. Do not inflate the denominator with additional UX screens. The GDD specifies enough observable outcomes to write tests. Individual stories still need to bind each relevant rule to an example, a failure and a measurement.

## 3. Epic coverage validation

The [epic plan](<gdds/gdd-rpg game-2026-12-15/epics.md>) contains nine epics, 31 parent stories and nine exit checks. It has no numbered requirement map. I compared each requirement with the actual story verbs and exits, retaining the earlier report's scale. “Covered” means the core outcome has a direct check. “Partial” means a related behavior is assigned but some conditions remain untested. “Missing” means the plan has no direct check. A proposed assignment below does not change the existing plan.

**5 covered (8.5%), 47 partial (79.7%), 7 missing (11.9%).** In total, 52 of 59 have at least one connection (88.1%). Independently rounded figures describe planning coverage only. No conflicting extra requirement surfaced. Checks on ancestry, the 5062 examples and matched seeds support existing requirements.

### Coverage matrix

The first three columns preserve baseline identifiers and story references. The last column shows the check to keep or add. Proposed owners for gaps appear below.

| ID | Requirement | Existing story or exit | Assessment | Acceptance focus |
|---|---|---|---|---|
| FR1 | Local world, creator and resident perspectives | 01.2, 07.2, 08.1–3, 09.1 | Covered | Creation, evidence and local play have linked proofs. |
| FR2 | Land, livelihoods, evidence and intervention loops | 01.3, 05.1–5, 06.1, 07.2, 08.1–3 | Covered | All four player loops have observable outcomes. |
| FR3 | End conditions, death, continuity and scenarios | 04 exit, 07.3, 08.1–2 | Partial | Add optional objectives, death policy, spectator and successor transitions. |
| FR4 | Creation modes, scenario restrictions and preset management | 01.2, 09.3 | Partial | Test hidden starts, restricted changes and preset copy, compare, export, rename and restore. |
| FR5 | Scoped inheritance, provenance and reset | — | **Missing** | E01 needs an effective value, its source and a reset at each scope. |
| FR6 | Fixed and sampled values, locks, trials and ordered changes | 02.2, 02 exit, 04.1 | Partial | Test seeded ranges, units, trial variation, schedule order, lock conflicts and affected dates. |
| FR7 | Initial constraints, maintenance, previews, rollback and forks | 01.3, 02.2, 02 exit | Partial | Distinguish starting constraints from maintenance. Check soft fit and earliest fork. |
| FR8 | Resolved configuration, sources and compatibility checks | 01.2, 09.3 | Partial | Round-trip choices, resolved values, content, calendar, edits and rule versions. |
| FR9 | Four editable presets, playable area and boundary inputs | 01 exit, 03.1, 04.1, 06.3, 09.3 | Partial | Exercise every preset, land and water totals, islands and off-map trade. |
| FR10 | Terrain and deposit controls | 01.1, 01 exit | Partial | Prove each terrain parameter changes its intended field, including ore grade and quantity. |
| FR11 | Climate and water controls | 02.3, 03.1–2, 05.2 | Partial | Test climate controls independently, including wind and groundwater. |
| FR12 | Ecology controls | 03.1–3, 05.4 | Partial | Vary species parameters and require a source for recolonisation. |
| FR13 | Population controls | 04.1–3, 04 exit | Partial | Test demographic distributions, inheritance and authority controls. |
| FR14 | Production controls | 05.1–2, 05 exit | Partial | Vary losses, taxes, credit, rotation and reserves independently. |
| FR15 | Learning controls | 06.1–2 | Partial | Cover literacy, access, experiment costs, teaching limits and skill decay controls. |
| FR16 | Fantasy controls | 06.3–4 | Partial | Add independent regeneration, decline, extraction and creature controls. |
| FR17 | Time, detail and variant controls | 07.3, 09.2–3, 09 exit | Partial | Vary clock, checkpoint, goals and named detail without unintended drift. |
| FR18 | Ranked search by area, river distance and walking time | 02.1 | Partial | Rank competing sites with walking times and river distances. Make the landing optional. |
| FR19 | Anchored regeneration, direct editing and impact preview | 02.2, 02 exit | Partial | Exercise brush scales, surveyed limits and downstream settlement impacts. |
| FR20 | Navigation by reach, month, boat and crew | 02.3 | Partial | Separate draft from clearance, identify the first failed reach and month, require craft and crew. |
| FR21 | Natural, human and scenario calendars | 03 exit, 04.1, 09.2 | Partial | Prove calendar mapping and consumption across accelerated time. |
| FR22 | Geology, water balance, changing terrain and downstream effects | 01.1–3, 02 exit, 03.1–2, 05.2 | Partial | Add outlet classifications, flood crossing substeps and linked school versus ferry effects. |
| FR23 | Ecological dynamics and disturbances | 03.1–3, 05.4 | Covered | Matched disturbances, migration, recovery and carried state. |
| FR24 | Household time, journeys, trade and institutional reviews | 05.1–2, 06.2–4, 09.2 | Partial | Check work cannot overlap travel and reassess institutional staffing after a shock. |
| FR25 | Historical cause and surviving trace | 03 exit, 07.2 | Covered | Events and traces connect alterations to history and incomplete evidence. |
| FR26 | Sample, specify or pin founders and preview viability | 04.1 | Partial | Add one pinned person within sampled households and a preflight shortage preview. |
| FR27 | Group origins, rosters, resources, knowledge, institutions and relations | 04.1–3 | Partial | Test obligations, language, prior contact, return conditions, debts and disputed claims. |
| FR28 | Two banks arrivals, failed constraints and recorded retries | 04.1, 04 exit | Partial | Verify dates, reserves, port constraint failure and recorded retry. |
| FR29 | Founding snapshots, source debits, boundaries and capacity | 04.2–3, 04 exit | Partial | Check overloaded convoy rejection, external endowment, unknown provenance and untrained seed carriers. |
| FR30 | Labour, authority, institutions and social change | 04.1, 06.3–4 | Partial | Cover pooling, finite hours, language access, splitting and merging. |
| FR31 | Communal priorities, autonomous occupations and bounded delegation | — | **Missing** | E04–06 and E08 need explicit authority, occupation choice, sponsorship, shipment delegation and editor branch checks. |
| FR32 | Camps, paths, site forms and shared stores | 04.3, 05.3 | Partial | Test camps, shelter and justified communal stores with upkeep and keeper. |
| FR33 | Usable buildings, lifecycle, routes and persistent remains | 05.3, 07.2 | Partial | Test loaded access, repairs, extensions, blocked production, reuse and material costs. |
| FR34 | Rations, legacy units, surplus and labour | 05.1, 05 exit | Partial | Prove legacy conversion, exact ration fixture and separate lost labour. |
| FR35 | Food sources, rotation, plot state and tenure | 05.1, 05.4 | Partial | Cover fishing, gathering, orchard delay, rotation, seed, fodder and spoilage. |
| FR36 | Stock, title, payments, obligations and exchange settings | 05.2, 05 exit, 07 exit | Partial | Reconcile title versus custody, counterparties, payment defaults and independent trading options. |
| FR37 | Prices, route alternatives, trade failure and losses | 05.2 | Partial | Make offer, price, alternatives, failed delivery and creditor losses inspectable. |
| FR38 | Discovery, experimentation, translation and loss | 06.1–2 | Partial | Trace consumed inputs, initial witnesses, substitutions, secrecy and mistranslation. |
| FR39 | Proficiency, practice, access and achievement | — | **Missing** | E06 needs proficiency transition tests, capped growth, feedback, decay and invalid credentials. |
| FR40 | Mastery criteria, cohort measurement and retained skill | 06.2, 09.4 | Partial | Tie eligibility to evidence and apply census bands, empty cohorts and migration rules. |
| FR41 | Magic regimes, decline, access and relic history | 06.3–4 | Partial | Verify the floor, retained ability, cessation of decline and relic costs. |
| FR42 | Scheduled events, eligibility, cancellation and external sources | 06.3 | Partial | Recheck scheduled prerequisites, cancelled or recurring events and explicit external sources. |
| FR43 | Matched experiments and diagnostics | 09.4 | Partial | Include every named measure, matched weather and founder seeds, compute time and convergence diagnostics. |
| FR44 | Restarts, experimental copies and single-save challenges | 07.3, 08 exit | Partial | Test restricted restores and separate clean experiments. |
| FR45 | Map inspection, causal tracing and comparison | 01.1, 02.2, 05.2, 07.2 | Partial | Require causal navigation, pinned dates and display of uncertainty. |
| FR46 | Pointer, keyboard, playback and unattended stops | 09 value, 09.2 | Partial | Unattended intent only. Add key bindings, step controls, playback and all automatic stops. |
| FR47 | Local saves, export scope, import preview and sharing | 01.2, 07 exit, 09.1, 09.3 | Partial | Add import preview, permitted export kinds, privacy filters and edited-world reconstruction. |
| FR48 | Roles, attributes, relationships and shared progression | 08.3 | Partial | Add role choice, attribute effects, occupation changes, obligations and trust tracking. |
| FR49 | Item identity, custody, load limits and wear | 05.3, 08.2–3, 08 exit | Partial | Test load threshold, equipment wear, repair and complete custody changes. |
| FR50 | Movement, interaction costs, confirmation and interruption | 08.1–3, 09.2 | Partial | Test time preview, confirmation, walking costs, pauses and interrupted fast travel. |
| FR51 | Dialogue, evidence, knowledge boundaries and offline clues | 07.2, 07 exit, 08.1 | Partial | Trace copied claims, biases and language. Require offline clues and constrain optional dialogue. |
| FR52 | Conflict options, scoring and outcomes | — | **Missing** | E08 needs resolution choices, scoring boundaries, tie behavior and consequences. |
| FR53 | Journal transitions, rewards and competing actors | — | **Missing** | E08 needs lead transitions, reopening, funded rewards and destroyed evidence. |
| FR54 | Baseline, intervention, independent weather and seal variant | 07.1–3, 08.1–3, 08 exit | Covered | Two runs, changed custody, unrelated event and seal control. |
| FR55 | Terrain, present, reference, branches and resumable state | 01.2, 07.1–3, 08 exit | Partial | Verify every pending state, journal retention versus reset and reasons for changed transactions. |
| FR56 | Difficulty, learning sequence and risk warnings | — | **Missing** | E08 needs difficulty differences and risk warnings limited to known facts. |
| FR57 | Five spatial scales, survey authority and connections | 01.1–3, 05.2–3, 07.2, 08.1 | Partial | Add pole and seam cases, two zoom paths, district walk to landing and transport prerequisites. |
| FR58 | Visual evidence, route conventions, hidden information and art scope | 01.1, 05.3, 07 exit, 08.1 | Partial | Define player map filters, visual grammar, seasonal states and art counts. |
| FR59 | Sound cues, equivalent text and player settings | — | **Missing** | E08 needs audio cues and equivalents, volume settings, remapping, type and reduced motion. |

### Missing assignments resolved for refinement

Use these as acceptance additions under the named parents. They leave all existing story numbers intact. The first two affect the foundation of the simulation. The other five gate their respective features.

| Priority | ID and proposed owners | Risk and concrete acceptance addition |
|---|---|---|
| Critical | FR5 · 01.1–2 | Hidden defaults make a result irreproducible. Pin one regional value, change its parent, inspect effective source, reset and undo. Reject a peer conflict until explicitly ordered. Persist both declared and resolved values. |
| Critical | FR31 · 04.1, 05.2, 06.4, 07.3, 08.3 | A mode switch could grant authority or duplicate work. Trace autonomous occupation, reserve policy, funded pupil and an authorized shipment through handover and reload. Deny an unauthorized redirect without revealing hidden data. Fork unrestricted changes. |
| High | FR39 · 06.1–2 | Test 39→40, supervised work at 40, harder work at 70, documented achievement above 89, decay and the 100 cap. A copied certificate grants zero skill. Check aptitude and teaching time separately. |
| High | FR52 · 08.3 | Exercise pay, negotiate, refuse, flee and abstract contest. Apply the witness cap and fatigue bounds. A tie retains possession and charges both parties time. Check visible consequences and private score filtering. |
| High | FR53 · 08.1–2 | Trace a copied rumour, independent clue reopening a lost lead, destroyed item and a rival arriving first. Require a funded reward or an explicit discovery outcome. |
| High | FR56 · 08.1, 08.3 | Compare difficulty changes before starting. Known journey risk triggers a warning. An undiscovered threat cannot leak through text, focus or sound. Either route may fail. |
| High | FR59 · 01.1, 08.1, 08.3 | Check text size, remapping and patterned keys from first launch. Repeat the landing investigation muted with captions, reduced motion and separate audio levels. A quiet bank must convey equivalent evidence. |

No epic needs renumbering. Treat this report as a proposed acceptance supplement until the stories themselves carry the checks.

## 4. UX alignment

**Closed at specification level.** The earlier missing-document warning is obsolete. [DESIGN](<ux-designs/ux-rpg game-2026-12-15/DESIGN.md>) and [EXPERIENCE](<ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md>) are final. Their 17 matching components, 14 surfaces and seven journeys supply interaction and visual criteria. The journey index includes every FR and NFR. A journey that links a requirement still needs a specific acceptance example. F5, for instance, includes FR52 in its range yet can finish without a contested claim.

### From experience to implementation

| UX evidence | Alignment and remaining proof |
|---|---|
| F1 · Create and Atlas, EXPERIENCE L62–109 | Supports GDD L48–86. Separate visibility, edit permission and delegation. Show Summary, Tune and Rules over the same resolved settings. Compare zero and unset. Reset a pin while its parent changes. Check keyboard selection and stale preview rejection. |
| F2 · World builder | GDD L82–103 and architecture L341 agree on measured geography. Label candidate, verified and blocked links at each scale. Keep world coordinates stable on zoom and survey IDs scoped. Test a 0.5 m draft plus 0.2 m clearance, current, obstruction, season, vessel and crew independently. |
| F3 · Control, EXPERIENCE L110–152 | Architecture L316–337 and L604 require one owner and one validated transition. Exercise all 12 directed mode changes by task, person, household, institution and region. A changed controller has no new rights. Preserve committed work, paid costs, promises, reservations and pending actions. |
| F4 · History and Compare, EXPERIENCE L187–232 | Architecture L249–257, L416–418 and L575 support dated reconstruction. Separate a census preview from a historical snapshot. Show unavailable intervals. Fork before the earliest effect or regenerate. Apply only accepted external inputs after the restored position. Stop at the first unexpected divergence. |
| F5–F6 · Play and Journal | GDD L178–205 requires evidence, custody and the two-run test. Filter before rendering every map, search count, caption, tooltip, accessibility label, journal and export. Check copied testimony, an empty chamber, zero finder delivery after interception, separate later sale and unchanged day-4 weather. Repeat with a signed seal. |
| F7 · Transfer and Tools | Architecture L253–257 and L347 support immutable imports and separate private progress. Verify package type, dates, dependencies, format and authorized contents. Restore a branch without changing the clean present. Exclude the no-player future from every ordinary player view. |

### Decisions for story authors

1. **Start and authority.** Use one-action generation with automatic decisions. Treat Valley survey with Selection, Wait on a newly enabled assisted decision and manual resume after a reviewed handover as proposed UX defaults. Scenario restrictions win. Discovery cannot leak geography in progress indicators, metadata or assistive output.
2. **Detail and scope.** Architecture L221–239 permits Maximum fidelity, Balanced, Lightweight and Custom independently of control mode and graphics. Apply an override to a named process and region. Carry one identified shipment through a grouped market. Forbid reconstructing named witnesses from a count. Label an outcome-changing approximation as a branch. Do not silently reduce world detail on slower hardware.
3. **Timing.** Revalidate at the recorded boundary. When a ford closes on arrival, closure precedes admission. For Assisted, persist request ID, due tick, owner and policy. Test Wait, Decline and Delegate separately before, on and after expiry, including reload and a late duplicate approval. Pause consumes no simulation time. A changed task revision forces fresh review.
4. **Visibility.** Historical inspection is read-only. Reopening a branch retains knowledge. Restarting creates a fresh resident from the clean present. The creator's paired diagnostic view must be inaccessible in the resident's post-run account. Only compare compatible dates, units and populations.
5. **Accessibility.** The dark atlas and denser control views extend the current prototype. Check 100% and 200% text, 940 and 1280 effective-pixel boundaries, keyboard-only lists and remapped prompts, reduced motion and a complete muted clue session. Use measured 4.5∶1 text and 3∶1 control thresholds on rendered terrain and seasonal imagery. Token arithmetic alone cannot demonstrate focus, reading order or assistive output.

**Warning.** The architecture supports filtered snapshots and a persistent shell. There is no production client here to demonstrate accessible custom maps, reflow, input latency or an upper bound for rebuilding a distant date. Instrument field previews and historical reconstruction separately. Do not apply the 250 ms field target to a replay of centuries.

## 5. Epic quality

**Structure.** All nine epics give the creator or resident a visible outcome. Their declared dependencies run forward in delivery order, with each relying on earlier work only. No explicit cycle or infrastructure-only epic was found. The 31 parent descriptions have examples and exits, but lack individual Given/When/Then criteria, failure coverage and numbered FR links. Keep the parents and split the larger proofs below. Treat each proposed check as work under its existing ID.

**Critical sequencing risk.** E01 cannot depend on E07 persistence or E09 scale tooling. Record survey identity, units, versions and safe publication at 01.2. Measure both sizes during E01. E02 needs an independent monthly test input before the E03 weather model. Start saving causes with the first edit, before E07 supplies the full inspection experience.

**Major integration risk.** This is an existing JavaScript prototype with a new production runtime planned. Architecture L133–158 calls for a blank Godot .NET client with an independent simulation and generator. No third-party starter is selected. Preserve the prototype as the comparison baseline. After the crossing check, include setup and reproducible Windows builds in 01.1, gated by displaying the same survey and exporting it without the editor. Add data only as each result needs it. Keep conversion opt-in and non-destructive. Never reinterpret legacy adult-months as adult-days.

**Minor documentation risk.** Use stable parent identifiers in evidence filenames. Record units, build, seed, actual settings and failed cases. Distinguish a proposed route from a used road and an inspection date from a running clock in every result.

### Parent-by-parent review

Each first story starts from the previous epic's output or from the existing prototype for 01.1. The middle column gives the earliest usable input. “Split” indicates distinct observable outcomes that should be estimated separately.

| Parent | Prior input | Value, scope and failure check |
|---|---|---|
| 01.1 | Prototype | Split one-action survey from linked inspection. Match both archived territories and reject stale preview results. |
| 01.2 | 01.1 | Split creation visibility, inheritance and durable survey. Accept zero sites. Interrupt another write and reopen the last valid copy. |
| 01.3 | 01.2 | Keep the confirmed and blocked local checks together. Compare scales, change center explicitly and verify the old ID. |
| 02.1 | E01 | Rank river distance separately from walk time. Reject ridge-separated sites without changing land. |
| 02.2 | 02.1 | Split anchored generation from manual edits. Compare impacts, reject locked conflicts and round-trip both variants. |
| 02.3 | 02.2 | Use prescribed monthly observations here. Report the first failed reach, current and obstacle. Recheck with E03 weather later. |
| 03.1 | E02 | Compare matched 0, 50 and 500-year states. Report the first imbalance or seed drift. |
| 03.2 | 03.1 | Split wildfire recovery, channel change and rainfall sensitivity. Explain migration separately from death. |
| 03.3 | 03.1–2 | Open a natural checkpoint with changed soil and resources. Validate its arrival inputs now. E04 consumes them. |
| 04.1 | E03 | Split founding editor from timed arrivals. Sample all but one potter. Record failed occupied-port trials. |
| 04.2 | 04.1 | Check one departure and one arrival or recorded delay. Refuse duplicate residents and overloaded goods. |
| 04.3 | 04.1–2 | Compare declared and simulated origins. Preserve unknown owners. Place plots before E05 traffic. |
| 05.1 | E04 | Split land yield, household labour and consumption. Use the 2,820 ration example. Reject cultivation on bare rock. |
| 05.2 | 05.1 | Split baseline shipment, diverted river and handover. Use a local scenario copy now, full branch audit in E07. Reconcile twelve months including stranded stock. |
| 05.3 | 05.1–2 | Split layouts and usage from closure and salvage. Verify loaded access and no production after demolition. |
| 05.4 | 05.1 | Separate the four matched ecological treatments from the old-field reading exercise. Include a failed recovery. |
| 05.5 | 05.3 | Hide markers before predicting occupancy. Include the empty valley and record reasons even for a wrong answer. |
| 06.1 | E05 | Split practitioner versus unreadable text from post-death transmission. A failed trial consumes inputs. |
| 06.2 | 06.1 | Split teaching capacity from the proficiency curve and cohort measurements. Test an empty band and a visiting expert. |
| 06.3 | 06.1–2 | Separate supply regimes from scheduled shocks. Check a missing traveller and no magic dependencies. |
| 06.4 | 06.2–3 | Split patronage, succession and custody. Check that a lost food supply can close teaching places. |
| 07.1 | E06 | Freeze the present and build an independent reference. Include unfinished work and queued approvals. |
| 07.2 | 07.1 | Separate provenance from building reconstruction. Verify an absent record and a blocked historic doorway. |
| 07.3 | 07.1–2 | Separate restart equality, beyond-horizon play and interruption. Stop at first divergence and preserve siblings. |
| 08.1 | E07 | Split navigation, accessible clues and observation. Check one delivery, no future leakage and a muted route. |
| 08.2 | 08.1 | Retain the controlled two-run proof. Repeat with the seal. A later player sale has a separate identity. |
| 08.3 | 08.1–2 | Split ordinary choices, disputes and measured playtests. Include the losing route and tie. |
| 09.1 | E08 for exit | Reuse land in two games. No compulsory magic, shared population or altered source. |
| 09.2 | E08 for exit | Cross a detail boundary with changed visibility. Require one traveller, elapsed cost and unchanged custody. |
| 09.3 | 09.1–2 | Separate clean-machine import, speed, storage and recovery. Reject missing rules before opening or writing. |
| 09.4 | 09.1–3 | Run the ten-seed cohort separately. Include empty outcomes and explain repeated failures. |

### Quality ownership and budgets

| Quality IDs | First proof and later verification |
|---|---|
| NFR1–2 | E01 offline editor-independent build and spatial identity. E05 measured openings. E09 import into a second game and a clean Windows environment. |
| NFR3–5 | E01 equal inputs and protected physical saves. E03 natural restore. E05 conserved transfers. E07 exact replay, filtered views and sibling isolation. E08 clean restart. Repeat with different worker counts, zoom and playback. |
| NFR6–7 | 01.1 keyboard and scale checks, repeated in 08.1. On a documented eight-core Windows reference with 32 GB and SSD, median below 30 s across five cold valleys, p95 at most 250 ms over 100 field selections. |
| NFR8 | 08.1 and 09.3. Ten minutes at 1080p including interaction and a district boundary, 60 fps target and p95 at most 16.7 ms. |
| NFR9–10 | Start E01 measurements at 28,000 and 240,000 km². In 09.3 compare three seeds at matched density, memory, save growth and time per decade. Long history trial budget 24 GB and 72 h. Save every five simulated years or 15 real minutes, whichever comes first, and on manual pause. Three interruptions, smaller-country recovery within 60 s. |
| NFR11 | 06.2 and 09.4. Ten matched seeds at years 25, 100 and 300 including empty runs. Track every GDD L160 measure and separate mastery bands. |
| NFR12 | 01.3 and 08.3. At least four of five explain the crossing and four of five trace the supplier. In a separate five-person group at least three intervene without an arrow and explain the missed delivery. Report attempts, failures, time to first clue and alternatives. |

These budgets remain proposed until measured on the target runtime. A passing JavaScript regression suite cannot close them.

## 6. Readiness decision

**NEEDS WORK for full production. Proceed with the E01 physical survey checks and story refinement.** Assessed by Codex on 15 December 2026. Preserve the nine epics and 31 parent IDs. The dedicated UX gap has closed and the crossing now has a reproducible location. The original plan still lacks seven direct assignments. The runtime and playtest evidence needed for production remains outstanding.

### What ran in this assessment

The current Windows x64 host reported Node.js v24.13.0, an Intel Core i9-13900KF, 32 logical processors and approximately 64 GiB RAM. No GPU or storage performance was measured. The CLI work below used the existing JavaScript prototype. No installation, migration or new game build was involved.

| Check | Observed result | Decision |
|---|---|---|
| `node --test --test-reporter=spec` | 90 passed, 0 failed, 0 skipped in 47.84 s. | Prototype regression baseline passes. Suite duration is unrelated to the generation target. |
| `node prepare.js --verify` on both [rift](../worlds/5062-rift.json) and [basin](../worlds/5062-basin.json) | Suggested cells 35790 and 43055. Both had 28 sites, with 52 and 57 corridors respectively. SHA-256 digests matched the earlier baseline. | Retain both fixtures. They cover 400 × 200 km windows, insufficient for the larger playable target. |
| `node prepare.js 5062 0` with a unique temporary filename | Validated zero sites, zero corridors, exit 2, no file. | **Reproduced blocker for 01.2.** The write in [prepare.js](../../prepare.js) depends on settlement suitability. Separate physical validity from eligibility for history. |
| Existing rift examples | Local step 6021 → 6421 cost 33 minutes. Step 14537 → 14538 was blocked. | These are two edges. The separate experiment below checks end-to-end reachability. |

### Reproducible crossing for 01.3

This is a new reproducible example of the reported resolution problem. The earlier report did not record its original coordinates, so identity with that earlier example cannot be established.

1. Use [Planet.grid](../../planet.js) with seed 5062 at level 0. Sample pixel centers, interpret height above zero as land, join shared edges and wrap longitude. At width 720 the adjacent zero-based cells 140506 and 141226 at longitude −126.75°, latitudes −7.75° and −8.25°, are both land at 16 m and 52 m.
2. At width 1,440 the same footprint spans columns 212–213 and rows 390–393. The two middle rows have west/east heights of **−178 / 142 m** and **14 / −26 m**. The dry pixels meet diagonally. A full connected-component check places the northern and southern dry samples in distinct landmasses of 30,821 and 57,084 pixels. Neither global view authorizes walking.
3. Build a separate 1 km survey in memory centered on **−8°, −126.75°**. Use [Territory.step](../../territory.js) for each of the eight neighbouring offsets, following only positive costs. The two projected dry cells 29000 and 51000 occupy disconnected walking components of 31,799 and 28,528 reachable cells respectively. On the direct line, cell 32200 is sea at −6 m. **No walking route connects these points inside this survey.** A route outside it or transport by water is a separate question.
4. In the same survey the candidate corridor 11220 → 6474 spans 55 cells. All 54 steps were legal and summed to **1,375 minutes**, equal to the recorded cost. This is a traversable corridor before settlement.
5. Serializing and loading preserved identical bytes and identity `1/5062/-8/-126.75`. The SHA-256 digest was `5b127b1cd9387755ba6bd6a2768254bf9731351d9738d1bef8ca396899934444`. Shifting the center to longitude −126.25° produced `1/5062/-8/-126.25`. Neither survey was written over a fixture.

**Still open.** The numerical evidence supplies a blocked pair and a positive control. A visual check must establish that the atlas signals uncertainty before selection, explains both outcomes through the map and keyboard list, and keeps inspection separate from creating a new survey. Follow the [world generation stop condition](world-generation.md#earlier-crossing-check) before migrating the engine or extending the simulation.

### Eight outstanding findings across three categories

| # | Category | Severity and point of decision | Closure evidence |
|---|---|---|---|
| 1 | Planning | Critical · before configuration work | Bind FR5 to 01.1–2 with inherited, locked, reset, undo and reopened cases. |
| 2 | Planning | Critical · before delegated decisions | Bind FR31 to the named parents in §3. Prove authority, all transitions, expiry and one settlement through reload. |
| 3 | Planning | Major · before the affected stories | Assign the other five missing checks and split the combined proofs in §5. Add a failure criterion to each parent. |
| 4 | Survey | Critical · 01.2 | Save physically valid isolated land to a new file. Reload and interrupt a later write without damage. |
| 5 | Survey | Major · before migration | Show the disputed connection, confirmed corridor and blocked pair from the example above. Record actual player explanations and survey identity. |
| 6 | Survey | Critical · E01 exit | Measure both sizes, reopen the 240,000 km² physical world and check seams, poles and neighbouring hydrology. |
| 7 | Runtime validation | Major · staged E01–E09 | Show a clean independent generator build, versioned cross-PC transfer, exact replay and recovery with pending work. Preserve legacy unit semantics and all original files. |
| 8 | Runtime validation | Major · before release | Measure client response, accessible input, muted clues, comprehension, intervention, performance and scale against §5. |

### Recommended sequence

1. **Complete the crossing presentation check first.** Use the new fixture coordinates with the current prototype. Record failures even if the display cannot yet explain the result. Keep the migration hold in place until the comparison is clear.
2. **Refine 01.1–01.3 around the observed failures.** In 01.1 compare the same sites at equal scale and reset one override. In 01.2 separate physical saving from the start warning. In 01.3 test explicit recentering, accessible uncertainty and both outcomes. Use the seven proposed assignments from §3 when refining later parents.
3. **Then open the physical implementation slice.** Keep the generator independent of rendering. Add versioned save and interruption checks before introducing inhabitants. Require the larger round trip and edge comparisons before declaring E01 complete.

**Assessment boundary.** This is a planning assessment with read-only prototype verification. It adds acceptance proposals without revising existing source documents or implementing features. The post-UX suffix preserves the earlier same-day report.
