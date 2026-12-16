---
project: Strata
project_name: "rpg game"
date: "2026-12-15"
stepsCompleted: [step-01-document-discovery, step-02-gdd-analysis, step-03-epic-coverage-validation, step-04-ux-alignment, step-05-epic-quality-review, step-06-final-assessment]
inputDocuments:
  - "_bmad-output/planning-artifacts/briefs/brief-rpg game-2026-12-15/brief.md"
  - "_bmad-output/planning-artifacts/briefs/brief-rpg game-2026-12-15/addendum.md"
  - "_bmad-output/planning-artifacts/briefs/brief-rpg game-2026-12-15/.decision-log.md"
  - "_bmad-output/planning-artifacts/gdds/gdd-rpg game-2026-12-15/gdd.md"
  - "_bmad-output/planning-artifacts/gdds/gdd-rpg game-2026-12-15/decision-log.md"
  - "_bmad-output/planning-artifacts/gdds/gdd-rpg game-2026-12-15/epics.md"
  - _bmad-output/planning-artifacts/world-generation.md
  - _bmad-output/game-architecture.md
  - _bmad-output/project-context.md
  - docs/strata.md
prototypeSources: ["*.md", "*.js", "*.html", "*.css"]
status: complete
readiness: NEEDS WORK
assessor: Codex
---
# Implementation Readiness Assessment Report

**Date** 2026-12-15  
**Project** Strata (rpg game)

**NEEDS WORK for full production.** Begin by refining E01 and preserving the physical baseline. All 90 JavaScript tests passed. The command-line tool still refuses to save valid isolated terrain. The architecture specifies how to return control to automation. Add those rules to story acceptance.

[Decision and eight findings](#6-summary-and-recommendations) · [Prototype evidence](#prototype-evidence-collected-on-15-december-2026) · [All 31 stories](#all-31-stories) · [Control sequence](#recommended-control-sequence-for-acceptance) · [Coverage matrix](#coverage-matrix)

## Assessment scope

Review the design, architecture, epics and available UX guidance against the existing prototype. Give particular attention to simulation depth, configuration, full automation and granular player control. Preserve existing code and saves throughout the review.

## 1. Confirmed document inventory

All dates below are 15 December 2026, local time. Paths in the frontmatter are relative to the workspace root.

| Area | Files | Bytes | Modified |
|---|---|---:|---|
| Brief | brief.md, addendum.md, .decision-log.md | 6,876 / 7,656 / 7,897 | 11:27 |
| Design | gdd.md, decision-log.md | 35,658 / 2,924 | 11:32 / 11:31 |
| Generation | world-generation.md | 11,245 | 11:31 |
| Planning | epics.md | 10,356 | 11:32 |
| Architecture | game-architecture.md | 61,770 | 12:47 |
| Development rules | project-context.md | 6,363 | 12:52 |
| Overview | docs/strata.md | 4,590 | 11:31 |

No competing or split editions were found. The architecture and project context are at the top of `_bmad-output`. No standalone UX or story file was found. Check embedded material before judging coverage.

The prototype includes 15 root Markdown files, 37 JavaScript implementation files, 16 JavaScript test files, three HTML pages, three stylesheets and two PNGs. Twelve root JSON files and two world files are protected from modification.

## 2. GDD analysis

The [GDD](<gdds/gdd-rpg game-2026-12-15/gdd.md>) v1.0 has no native requirement numbers. This assessment assigns IDs to related clauses and keeps their source text below. Line references use the confirmed version. Table rows read left to right. Where a quality constraint also applies to a feature, both entries cite the same passage.

### Functional requirements

**Total FRs — 59**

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

### Non-functional requirements

**Total NFRs — 12**

#### NFR1 · Local PC, offline input and generation independence (L21,225)

> Strata is a **local world simulator** for different games. Its first game is a single-player, top-down 2D PC RPG. World builders can study causes with full information. A resident sees the same world through imperfect evidence. The distinctive test is whether learning the history of a place changes a player's decisions on a second run.
>
> PC first, offline, keyboard and mouse. Steam is the intended destination. Keep generation independent of graphics and local model availability. Future first-person exploration should retain the same distances, heights, openings and object locations. Engine choice belongs to architecture.

#### NFR2 · Reusability and spatial fidelity (L29,225)

> The first deliverable is physical land usable by a second game without inheriting the RPG's calendar, magic or plot. The second is a living history with records of its causes. The third lets a player change one chain of events. The game brief sets out the creative direction.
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

### Additional requirements

**Design example, audience, scope and provisional defaults (L19,23,27,29)**

> A traveller sees a row of stone steps descending into a dry field. A freight ledger mentions iron. Downstream, a smith still owns tools made with ore from the hills. Was this once a landing? Follow the old bank, date the last shipment and look for a diversion upstream. On a second visit to the same starting year, the traveller might negotiate water rights or arrange an overland delivery before the river falls. Either choice has costs and can fail.
>
> **Status.** This is a design specification. See the prototype and comparison plan for existing evidence and the decision log for the scope of this version. The UK-sized map, editable watersheds, dynamic ecology, configurable founders and playable interventions described here are targets. All numerical defaults below are adjustable trial values unless identified as a rule or measured baseline.
>
> World builders run controlled experiments locally, from a quick valley to a multi-day history. Players of simulation RPGs investigate a livelihood or mystery in 20–40 minute sessions and return to the same world over many sessions. The initial audience is comfortable reading a map. Test comprehension with newcomers as well as experienced players.
>
> The first deliverable is physical land usable by a second game without inheriting the RPG's calendar, magic or plot. The second is a living history with records of its causes. The third lets a player change one chain of events. The game brief sets out the creative direction.

**Delivery sequence and scope limits (L238–250,261–263)**

> Deliver the nine epics in order. Run scale measurements as early as E01 and repeat them as each process is added. The last epic measures the complete combination.
>
> ID · Epic · Pillars · First visible result
>
> E01 · Generate and save land · P1 · Reloadable physical map
>
> E02 · Shape a working valley · P1 · Verified upstream site
>
> E03 · Run natural history · P1, P2 · A landscape with a past
>
> E04 · Introduce populations · P2, P3 · Distinct founding groups
>
> E05 · Sustain settlements and trade · P1, P2 · A traceable shipment
>
> E06 · Transmit knowledge and power · P2, P3 · A craft lost or passed on
>
> E07 · Preserve evidence and futures · P3, P4 · Clean present and independent reference
>
> E08 · Play two lives · P1–P4 · One changed delivery
>
> E09 · Scale and reuse the world · P1–P4 · Second game mode on saved land
>
> The first world deliverable ends at a saved, inspectable physical survey. Later epics retain the ecological, societal and RPG commitments. The first playable release targets local single-player use. Public hosting, multiplayer, a full first-person client, excavation everywhere and a hand-authored campaign are deferred possibilities. The design does not require a live language model, a universal technological era or an inevitable magical decline.
>
> **A1 · Reference hardware.** Verify with measurements before setting minimum specifications. The fast and long presets are design targets. All authored starting values are editable defaults. The non-negotiable rules for a coherent history are explicit origins, conserved transfers, physical feasibility, reproducibility and no leakage of future information.

### GDD completeness assessment

The specification defines concrete experiments for editable geography, linked livelihoods, knowledge loss, intervention and replay. Its strongest distinction is between a historically plausible failure and an invalid simulation. A failed settlement can be valid. An unexplained transfer cannot.

For automation, FR4–8, FR26, FR31 and FR46 together allow an unattended run with local exceptions. The design leaves some observable behavior open. When an automated decision is pending and the player takes over, who owns the pending action, what stays reserved and when does automation resume? The creation rules define lock precedence more precisely than the rules for live delegation. A test should distinguish a resident acting within authority from a creator changing history.

Treat the numerical budgets as trials. No minimum hardware specification, minimum commercial demand or mandatory success rate for settlements follows from this document.

## 3. Epic coverage validation

[Development epics](<gdds/gdd-rpg game-2026-12-15/epics.md>) contains nine epics and 31 numbered stories. There is no numbered FR map. The following mapping is inferred from story text and exit checks. A reference such as 02.2 means E02 story 2. A broad epic goal is weaker evidence than a story check.

### Coverage statistics

Of 59 requirement groups, **52 have a traceable connection (88.1%)**. Five cover the core outcome (8.5%), 47 cover only part (79.7%) and seven have no direct assignment (11.9%). These figures describe planning specificity. They do not measure implementation progress. The groups differ in size and include detailed rules that can be accepted by reference to the GDD. No unrelated feature was found. Parent age checks, the 5062 comparison and matched experiments refine existing design goals.

### Coverage matrix

| ID | GDD requirement | Story or exit evidence | Status | Proof or remaining work |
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

### Missing requirements

#### Critical for configuration and control

#### FR5 · Scoped inheritance, provenance and reset

> 1. Choose the game rules and physical units. Apply a world preset, then regional overrides, then specific group or site settings. A more specific value wins within its scope. The editor shows the effective value, its origin and a reset-to-inherited action.

Without provenance a local edit can silently change a different region. E01 needs an effective value, its source and a reset at each scope.

#### FR31 · Communal priorities, autonomous occupations and bounded delegation

> The creator can set communal priorities and let households choose occupations. A resident can negotiate a contract, sponsor a pupil or delegate a shipment within their means and authority. An unrestricted editor intervention creates an explicitly marked alternate history.

An ambiguous handoff can spend the same hours or cargo twice. E04–06 and E08 need explicit authority, occupation choice, sponsorship, shipment delegation and editor branch checks.

#### High priority before the relevant gameplay milestone

#### FR39 · Proficiency, practice, access and achievement

> **Proficiency.** Skill ranges from 0 to 100 per occupation. In the trial curve, each completed relevant work month adds one point below 40. From 40 to 69 the base is half a point with feedback or a supervised project. From 70 to 89 it takes four successful months with increasingly demanding work per point. Aptitude scales those gains from 0.75 to 1.25. Above 89 require a documented original or teaching achievement per point. Set access, practice quality, decay, field specialities, costs and alternative routes per profession. A copied certificate grants no skill.

An unspecified curve makes training and mastery comparisons unreliable. E06 needs proficiency transition tests, capped growth, feedback, decay and invalid credentials.

#### FR52 · Conflict options, scoring and outcomes

> Conflict can be settled through payment, negotiation, refusal, flight or an abstract contest. For an unresolved claim in the first trial, score each party by relevant skill (0–100), plus 5 per supporting witness up to 15, plus 10 for a locally recognized claim, minus fatigue (0–20). The higher score wins the immediate dispute. A tie retains current possession and costs both parties time. Outcomes can include injury, debt, exclusion or detention. Combat-specific controls and party tactics are outside the first playable experiment. Magic respects the same training and access constraints for both sides.

A contested claim has no repeatable result. E08 needs resolution choices, scoring boundaries, tie behavior and consequences.

#### FR53 · Journal transitions, rewards and competing actors

> The world can advance while the player ignores a lead. A journal entry progresses from unknown to heard, investigated and resolved, contradicted or lost. A later independent clue can reopen it. A reward comes from a named party with resources or from the discovery itself. An NPC can arrive first. A destroyed object can leave a recoverable explanation. Optional mysteries may remain uncertain.

A failed investigation can strand the player or create an unfunded reward. E08 needs lead transitions, reopening, funded rewards and destroyed evidence.

#### FR56 · Difficulty, learning sequence and risk warnings

> Start with visible local clues, then combine regional evidence and conflicting testimony. Difficulty presets adjust information access, travel costs, reserves, rival activity and recovery options. They do not insert mandatory outcomes. In creator mode, show which settings differ between presets. In play, give a warning grounded in the resident's knowledge before committing to a known risky journey.

Warnings could reveal hidden facts or force a particular solution. E08 needs difficulty differences and risk warnings limited to known facts.

#### FR59 · Sound cues, equivalent text and player settings

> Use running water, footsteps, distant work and weather as local clues. A quiet landing after a diversion should sound different. Provide text equivalents, independent ambience, music and effect levels, adjustable type, remapping, pause, reduced motion and a colour-independent map key. No essential clue requires hearing or distinguishing two colours.

Players could lose essential information or access to controls. E08 needs audio cues and equivalents, volume settings, remapping, type and reduced motion.

### Priority for partially covered requirements

Address FR4–9, FR17, FR45–47 and the physical portion of FR57 before closing E01. Define which fields exist for land now and add later controls with their system. Before E04–05, prove a sampled population with manual exceptions retains its resource constraints. Before E07–08, check pending work and private data across saves and exports. Every other partial row names the missing proof for its owning stories.

## 4. UX alignment assessment

### UX document status

**Warning — no separate UX specification found.** The brief, GDD L164–221, [architecture](../game-architecture.md) L316–373, project context and prototype contain substantial interaction guidance. The three HTML screens are existing examples. A dedicated file is optional if the stories carry the missing flows.

### Alignment issues

The architecture resolves the live control question raised in section 2. Its decisions 6–7 and dynamic delegation pattern specify the authority check, world time, treatment of existing commitments and invalidation of stale orders. The gap in FR5 and FR31 is assignment to the backlog. Keep the four levels of task control independent from the three world creation modes and the choice of simulation detail.

| Journey | Existing evidence | What to verify in the relevant story |
|---|---|---|
| Start immediately or specify one value | Architecture L221–223, 318–329, 406–408. The atlas has a seed, territory layers and site list in `index.html` L32–77. | 01.1–2 should allow one-action generation, expand one inherited field, show its source, pin it, undo and restore inheritance. Repeat with only the keyboard. Reopening a preset must retain its restrictions. |
| Inspect and save an isolated survey | `atlas.js` L92–122, 457–467 separates history availability from the physical download. `prepare.js` L12–16, 35–39 couples file creation to settlement readiness. | 01.2 should display a successful land save and a separate explanation of why settlement cannot begin. Require parity between generator and client. |
| Compare or change geography | GDD L82–86, 168–170 and architecture L341–343 require local truth, explicit uncertainty and immutable inspection. | 01.3 and 02.1–3 should show survey boundaries, failed reaches and downstream consequences before committing. Recentring must preserve the original. |
| Run, intervene and resume | `generations.html` L15–60 and `register.js` L386–424 provide run, pause, future settings, scheduling and reference controls. Architecture L367–373 adds acceptance checks. | Attach the sequence below to 04.1, 05.2, 07.3 and 08.3. The existing controls alone do not demonstrate task-level delegation. |
| Investigate without privileged information | Architecture L335, 355–361 filters role snapshots and supports deterministic dialogue and text alternatives. | 07.2 and 08.1–3 should test a denied action, comparison, journal, notifications, map, tooltip and dialogue for hidden facts. Keep the creator view separate. |
| Access the interface and measure response | Architecture L84–85, 353–359 aligns with GDD L219–234. The atlas has a focusable map and keyboard handler. | 01.1 should measure preview p95 ≤250 ms across 100 loaded selections. 08.1 should test text scaling, remapping, reduced motion, colour-independent navigation and muted clues during a district crossing. Measure 1080p p95 ≤16.7 ms over ten minutes. |

### Recommended control sequence for acceptance

1. Run a harvest and shipment twice from the same seed without prompts. Compare dates, stocks and payments.
2. Set only a household reserve of 30 days. Display its source and show why the household changes or refuses a sale. Leave other decisions automatic.
3. Ask for approval before debt. Exercise wait, decline and delegate on expiry, then reload while a decision is pending. Check that fallback fires once.
4. Take over a shipment in transit, redirect it, save, reload and hand it back. Invalidate the prior order. Retain elapsed time, costs and obligations. Require one carrier, one cargo, one disposition and at most one payment.
5. Try the same action without authority. Show a permitted explanation. A creator override forks history. Compare the source and sibling branches before and after. Repeat offline with different worker counts and visual settings.

### Warnings

The current evidence does not establish player comprehension. Use the GDD's separate five-person tests and measure the keyboard-only path. Give failures and cancellations the same attention as successful actions. The original brief leaves mode visibility open. Use the architecture's role restrictions for every surface.

## 5. Epic quality review

### Severity and dependency findings

**Critical for unrestricted production.** The storage acceptance check in architecture L257 spans E01, E07 and E09. Requiring its shipment recovery clause in E01 would depend on E05 freight. Architecture L516 also lists storage under E07 while 01.2 and 03.3 already need persistence. Assign a versioned physical snapshot and atomic publication to 01.2, natural state to 03.3, cargo to 05.2, full checkpoint replay to 07.3 and complete cross-machine recovery to 09.3. Repeat the physical export on a second PC in E01. This interpretation removes the forward dependency while preserving the check. Similarly assign the control and configuration proofs in section 4 to stories before committing to a full backlog.

**Major.** The epic sequence itself is acyclic. Three story boundaries need explicit staging to avoid pulling a later system forward. In 02.3 use prescribed monthly observations before E03 advances water. In 03.3 verify the arrival input before E04 consumes it. In 04.3 place plots before E05 turns traffic into roads. Capture causes as soon as changes occur in E02–06 so E07 can expose evidence without inventing it. The architecture defines a blank Godot project and independent .NET solution, with no external starter to clone. No project files were found. Include initial builds, both host references and JavaScript fixture comparison in 01.1 after the existing crossing investigation and before editing.

**Minor.** All 31 stories describe outcomes in prose. None has a formal Given/When/Then block or FR IDs. Several acceptance criteria exist only in the epic exit or GDD. Preserve the original IDs and link checks when refining. The older `docs/strata.md` leaves engine choice open. Follow the later architecture and project context for the agreed .NET 10 simulation and Godot 4.8 .NET client. The current prototype remains the migration baseline.

### Per-epic checks

Independence means usable with earlier outputs. Data timing is a proposed point of introduction, since no target data model has been implemented. All nine epics deliver creator or resident value. Each has partial acceptance criteria and inferred traceability in section 3. Sizing reflects the number of independently verifiable outcomes, without assuming a team velocity.

| Epic and value | Independence and forward risk | First data needed | Size and acceptance gap |
|---|---|---|---|
| E01 inspect reusable land | Standalone with physical portion of storage check | Survey, version, region ID, settings | Split. Prove isolated save, comparison and scale. |
| E02 find a viable valley | E01 and seasonal fixture | Edit set, locks, catchment observations | Split. Add first failed reach and undo. |
| E03 compare natural pasts | E02 and arrival interface | Ecology, weather, dated change and checkpoint | Split. Defer human consumer assertion to E04. |
| E04 compare founders | E03 and reserved plots | Groups, obligations, holdings and origins | Split. Defer road growth to E05. |
| E05 explain a shipment | E04 and earlier processes | Work, title, cargo, reservations and delegation | Split. Test interruption and failed payment. |
| E06 explain lost or sustained skill | E05 | Methods, skill, authority and optional sources | Split. Define curve, cohorts and events. |
| E07 trust evidence across futures | E06 and earlier cause records | Evidence, knowledge, complete reference and branch | Split. Check private exports and pending decisions. |
| E08 change a delivery | E07 | Resident journal, interaction and dispute state | Split. Add control parity, accessibility and playtest outcomes. |
| E09 reuse and measure a world | E08 for final acceptance, early metrics from E01 | Separate game settings and benchmark records | Split. Separate recovery from scale and compatibility. |

### All 31 stories

The prerequisites below are inferred within the declared epic sequence. **Split** marks 18 stories with independently testable outcomes. **Stage** marks the three dependencies described above. **Focus** marks ten stories with a coherent outcome that needs a clearer check.

| ID | Needs | Action | Completion check or refinement |
|---|---|---|---|
| 01.1 | Existing JS | Split | Compare both territories first. Then build the independent generator and blank client for the same visible inspection. Display scale and uncertainty. Reject an incompatible fixture without altering it. |
| 01.2 | 01.1 | Split | Separate creation modes from persistence. Add empty terrain, unchanged originals, incompatible imports and restore after a failed write. |
| 01.3 | 01.1–2 | Focus | Pin coordinates for the same disputed crossing at both resolutions. Distinguish blocked edge from disconnected destination. Record old and new survey IDs. |
| 02.1 | E01 | Focus | Add a ranked second match, walking time, optional landing and no-match reason. |
| 02.2 | 02.1 | Split | Separate anchored regeneration from manual editing. Require conflict preview, undo and unchanged original in each. |
| 02.3 | 02.1–2 | Stage | Use a prescribed seasonal depth and current series now. Test first failing month and obstruction. Recheck against evolving water in E03. |
| 03.1 | E02 | Split | Verify identical overlapping weather first, then water, ecology and long runs. Define metrics for all durations. |
| 03.2 | 03.1 | Split | Separate wildfire and migration from channel movement and lower rainfall. Use a dated former bank and matched controls. |
| 03.3 | 03.1–2 | Stage | Round-trip natural state without residents. Test the settlement transition again in 04.1. |
| 04.1 | E03 | Split | Separate calendar and roster validation from waves. Pin one practitioner and verify all remaining sampling and shortages. |
| 04.2 | 04.1 | Focus | Debit a neighbour once. Reject an overloaded party and account for interrupted cargo and people. |
| 04.3 | 04.1 | Stage | Compare imported and generated facts, allocate plots and record unknowns. Verify traffic-derived lanes in 05.3. |
| 05.1 | E04 | Split | Separate crop and pasture accounting from timber and hunting. Add the 2,820-portion calculation and plot exhaustion across seasons. |
| 05.2 | 05.1 | Split | Prove the round trip first, then diversion, closure timing and control handover. Reconcile wages, cargo and water in every fork. |
| 05.3 | 05.1–2 | Split | Separate settlement layouts and door access from traffic, closure and salvage. Assert production stops once the workshop is unusable. |
| 05.4 | 05.1, 03.2 | Split | Separate the four matched ecology runs from the old-field player test. Record causes and recognition failures. |
| 05.5 | 05.3 | Focus | Use a masked creator survey including an empty valley. Log predictions and reasons without needing the RPG. |
| 06.1 | E05 | Split | Separate arrival differences from death and transmission. Account for failed trials, translation, imports and costs. |
| 06.2 | 06.1 | Split | Define proficiency and eligibility before comparing ten seeds. Require pooled mastery metrics and explicit empty cohorts. |
| 06.3 | E05, 06.1 | Split | Test the three magic regimes separately from each injected event. Check missing prerequisites, cancellation and residual supply. |
| 06.4 | 06.1–3 | Split | Separate school funding, contested succession and relic custody. Preserve dates and explain loss of access. |
| 07.1 | E06 | Focus | Compare a clean present with an independent reference. Carry all outstanding work and reject incomplete checkpoints. |
| 07.2 | 07.1 | Split | Separate source and witness provenance from the sanctuary layout. Validate blocked doors from geometry and dated changes before playable navigation. |
| 07.3 | 07.1 | Focus | Compare uninterrupted and restored branches at the same tick. Test in-transit control changes, damaged saves and continuation beyond the horizon. |
| 08.1 | E07 | Split | Separate district navigation and accessible clues from the day-3 baseline. Check a spoken clue offline and with sound disabled. |
| 08.2 | 08.1 | Focus | Verify a clean journal, one item, empty chamber, distinct later sale, day-4 weather and seal variant. |
| 08.3 | 08.1–2 | Split | Separate action parity and denial tests from two independent five-person studies. Apply the GDD thresholds and record failed attempts. |
| 09.1 | E01, E08 | Focus | Compare the physical starting facts of two games, then mutate one and verify sibling and source hashes. |
| 09.2 | E05, E07, E08 | Focus | Keep the rules fixed while varying cache and view. Test a changed fidelity rule in a labelled branch separately. |
| 09.3 | E01–E08 | Split | Separate scale measurements, interruption recovery and offline preset compatibility. Check three interruptions and rejected imports. |
| 09.4 | E03–E06, E08 for exit | Focus | Distinguish ten matched seeds from the three performance seeds. Include empty outcomes and explain repeated collapses. |

### Non-functional acceptance ownership

| Requirements | Assign to | Required evidence |
|---|---|---|
| NFR1–2 | 01.1–2, 09.1 | Headless generation and independent client on the same survey, separate games and offline operation. |
| NFR3–5 | 01.2, 05.2, 07.1–3, 08.2, 09.2 | Original and sibling hashes, retained units, replay over ten seeds, unchanged unrelated events, balanced transfers and role-filtered evidence. |
| NFR6–8 | 01.1, 08.1, 08.3 | Keyboard and accessible alternatives, five cold surveys, 100 selections and ten-minute district trace. |
| NFR9–10 | 01 exit, 07.3, 09.3 | Early physical measurements, then three matched seeds at both scales and three interruptions. Record actual hardware, build, memory, time, save growth and recovery. |
| NFR11–12 | 05.5, 06.2, 08.3, 09.4 | Cohort denominators and empty bands, ten-seed history runs, 4/5 for crossing and supplier separately, 3/5 on a separate replay test. |

### Prototype evidence collected on 15 December 2026

Node.js v24.13.0 ran all 16 root test files with `node --test`. **90 passed, 0 failed, 0 skipped** in 44.1 s. These include campaign interruption, damaged checkpoints, legacy food stocks, unique custody, terrain, village paths and in-transit delivery. The test duration is not a generation benchmark. Campaign tests use disposable temporary directories.

Both saved surveys passed `node prepare.js --verify` and regenerated byte-for-byte with `Territory.build` from the stored seed and centre. They are v1 physical surveys containing candidate sites and corridors, with no resident or constructed-road state.

| Seed 5062 file | Suggested cell | Sites / corridors | Balanced inflow plus runoff (thousand m³/year) | SHA-256 |
|---|---:|---:|---:|---|
| [Rift](../worlds/5062-rift.json) | 35790 | 28 / 52 | 10,425,971 | `0bd0400ede76df9b6f2a94e7a97c7e606cdebd6f688b293c7480faa9d94cee83` |
| [Basin](../worlds/5062-basin.json) | 43055 | 28 / 57 | 1,481,810 | `70f5ff0dfa868bfb979c2a0db0900d13bacfeb6584170c04cf49177e1cd8abcd` |

- **Isolated terrain.** Running `node prepare.js 5062 0` with a new temporary output path produced zero sites, zero corridors, exit 2 and no file. The land passes validation. `territory.js` L180–182 reports readiness separately, then `prepare.js` L12–16 and 35–39 suppresses the write. The existing open-sea test checks the absence of settlers. It does not check that a physical file is written.
- **Crossing samples.** On the rift corridor from cell-4822 to cell-17610, `Territory.step` returns 33 minutes from 6021 to stream cell 6421. Entry from 14537 to river cell 14538 returns zero, meaning blocked. Its annual flow of 930,997 exceeds the 850,000 cutoff in `ecology.js` L107. A blocked edge does not prove that every alternative route fails. The 720 versus 1,440 atlas discrepancy in [world-generation.md](world-generation.md) still needs its exact location and a visual check.
- **Scale.** `watershed.js` L6 fixes a 400 × 200 grid. `territory.js` L126–129 requires that shape and 1 km cells. Each fixture covers an 80,000 km² survey window. The smaller 28,000 km² playable country is a subset. Neither proves the 240,000 km² target or adjacent survey consistency. Preserve v1 compatibility when introducing larger surveys.
- **Limits.** Source inspection and Node execution provide no measured client performance, keyboard usability, cross-PC parity or playtest results. The existing unattended campaign and yearly controls are valuable comparison cases. They do not establish the four live control modes in the target engine.

## 6. Summary and recommendations

### Overall readiness status

**NEEDS WORK** for full production. Proceed with E01 evidence gathering and story refinement. The approved design and architecture support this work. The assessment leaves the existing design, backlog, code and saves intact.

**Assessor** — Codex, GDS implementation readiness review, 15 December 2026.

### Critical issues requiring immediate action

The **eight findings in three categories** below consolidate the detailed gaps. Matrix rows and story refinements support these findings.

| ID | Category | Priority | Finding and closure condition |
|---|---|---|---|
| 1 | Backlog | Critical | Storage checks span several milestones. Assign physical persistence to 01.2 and each recovery check to the first epic with the relevant state. |
| 2 | Backlog | Major | Seven requirement groups have no direct story and 47 have partial coverage. Record owners, negative cases and GDD references. Resolve the three staging boundaries in section 5. |
| 3 | Backlog | Major | The blank client and migration comparison are absent from 01.1. Require independent builds and the seed-5062 comparison before replacing any prototype behavior. |
| 4 | Control and UX | Critical | Control rules exist in architecture but lack story acceptance. Attach automatic generation and scoped reset to E01, then schedule the handover sequence in section 4. |
| 5 | Control and UX | Major | No separate UX document was located. Embed flows for visibility, failed actions, accessibility and pending decisions in acceptance criteria or recover the earlier UX artifact. |
| 6 | Physical land | Critical for 01.2 | The preparation tool rejects a valid empty world. Require a physical save that reopens with zero inhabitants, no invented roads and a separate settlement warning. |
| 7 | Physical land | Major | The disputed crossing lacks a reproducible comparison at both resolutions. Record its coordinates, local reasons, uncertainty display and unchanged survey ID. |
| 8 | Physical land | Major | The fixed-size prototype cannot establish the larger target. Measure both scales, round-trip the larger world and audit seams before E01 closes. |

### Recommended next steps

1. **Refine the first three stories in place.** Preserve the nine epic IDs, 31 parent stories, sequence and existing exits. Link the applicable requirements and architecture checks. Give each subtask one visible result.
2. **Complete the physical comparison first.** Use the proposed examples below alongside the existing E01 checks. Record seed, setting, build, hardware, observations, failures and original hashes. Respect the world-generation plan's hold on engine migration during the disputed crossing check.
3. **Measure the target implementation.** After the comparison, build the independent generator and client against the same survey. Measure both sizes before closing E01. Offer maximum, balanced, lightweight and custom detail as each system arrives. Keep the simulation rules fixed when varying visual settings and worker counts. Label any variant that changes outcomes.

| Story | Given | When | Then |
|---|---|---|---|
| 01.1 | Both archived surveys and a fresh automatic start | Generate unattended, inspect each survey and expand one setting | Reproduce the baseline. One override shows its source, can be reset and leaves unrelated defaults alone. No resident or constructed road is created. |
| 01.2 | A valid isolated 5062 setting 0 survey and a separate existing save | Save to a new location, reload it and interrupt a second save | The land remains inspectable with no connected start. The existing save and last complete copy remain byte-identical. No population is invented. |
| 01.3 | A marked disputed location and the two local examples in section 5 | Inspect at widths 720 and 1,440, then recenter explicitly | Both views disclose uncertainty. Local costs decide movement. Inspection retains the ID. Recentring creates a separate survey. |

### Final note

SHA-256 checks before and after prototype execution matched for all 88 root files and both saved world fixtures, including the 14 JSON files. This report is the only project artifact created by the assessment.

**Suggested message for the previous session**

> I found Strata’s nine epics and 31 stories in the GDD folder’s epics.md. Did you save separate UX files such as DESIGN.md, EXPERIENCE.md, screen flows or a more detailed story breakdown elsewhere? Please share exact paths if they exist. If the GDD and architecture were the only UX sources, please confirm that. No files need to be regenerated or changed.
