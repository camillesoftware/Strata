---
title: Strata · World simulation and first RPG
game_type: simulation
platforms: [PC]
created: 2026-12-15
updated: 2026-12-15
status: complete
version: "1.0"
---

# Strata

## Executive summary

Create a world locally, let its inhabitants make a history, then enter it as one of them.

## The design promise

A traveller sees a row of stone steps descending into a dry field. A freight ledger mentions iron. Downstream, a smith still owns tools made with ore from the hills. Was this once a landing? Follow the old bank, date the last shipment and look for a diversion upstream. On a second visit to the same starting year, the traveller might negotiate water rights or arrange an overland delivery before the river falls. Either choice has costs and can fail.

Strata is a **local world simulator** for different games. Its first game is a single-player, top-down 2D PC RPG. World builders can study causes with full information. A resident sees the same world through imperfect evidence. The distinctive test is whether learning the history of a place changes a player's decisions on a second run.

**Status.** This is a design specification. See the [prototype and comparison plan](../../world-generation.md) for existing evidence and the [decision log](decision-log.md) for the scope of this version. The UK-sized map, editable watersheds, dynamic ecology, configurable founders and playable interventions described here are targets. All numerical defaults below are adjustable trial values unless identified as a rule or measured baseline.

### Audience and goals

World builders run controlled experiments locally, from a quick valley to a multi-day history. Players of simulation RPGs investigate a livelihood or mystery in 20–40 minute sessions and return to the same world over many sessions. The initial audience is comfortable reading a map. Test comprehension with newcomers as well as experienced players.

The first deliverable is physical land usable by a second game without inheriting the RPG's calendar, magic or plot. The second is a living history with records of its causes. The third lets a player change one chain of events. The [game brief](<../../briefs/brief-rpg game-2026-12-15/brief.md>) sets out the creative direction.

## Core gameplay

| Pillar | Decision it governs | Evidence of success |
| --- | --- | --- |
| P1 · Read the land | Follow a stream, cross a pass or search for a former shoreline | A player predicts a viable route or explains a barrier from the terrain. |
| P2 · Account for livelihoods | Spend a household's last surplus on seed, an apprentice or a shipment | A specialist's food, time, tools and teachers have sources. |
| P3 · Trace knowledge | Trust a rumour, inspect a register or find a practitioner | Evidence has a date, origin and limits. Some truths can be lost. |
| P4 · Change a future | Act on remembered events at a cost | The intervention changes the relevant outcome. Unrelated events remain reproducible. |

**Creator loop.** Set conditions → generate → inspect a surprising result → trace its causes → fork one variable → compare. The reward is a reusable place or a falsifiable explanation. A dry valley can be a successful result.

**Resident loop.** Hear a claim → consult a map or witness → travel, work or trade → spend time and resources → inspect what changed. Earn money, relationships, access and understanding. A new clue or a consequence prompts the next choice. Replaying preserves player knowledge while the resident starts fresh.

**End state.** The sandbox has no required winner or final era. Optional scenarios define a date, success condition and failure condition. For the first investigation, success means recovering the object and explaining the changed delivery. Losing the race still offers clues. Death closes that resident's run by default. Spectating, succession, restarting or branching are configurable. An extinct settlement stays visible through its remains. Simulation can continue beyond the reference horizon.

## World creation and configuration

Discovery generates unseen land and history, including isolated starts. Selection permits geographic review before choosing a region. World builder exposes all controls, including local edits. A creator can publish a local scenario for any of the three modes and restrict what players see or change. A preset is a starting point. Every proposed preset can be copied, renamed, compared, exported, restored and edited.

### How choices combine

1. Choose the game rules and physical units. Apply a world preset, then regional overrides, then specific group or site settings. A more specific value wins within its scope. The editor shows the effective value, its origin and a reset-to-inherited action.
2. Each adjustable field supports a fixed value or a seeded range where meaningful. A creator can lock a value, vary it across trials or schedule an event to change it. Show units, allowed bounds, affected regions, earliest changed year and dependencies. Equal-priority conflicting edits require an explicit order. A locked value cannot silently change.
3. Distinguish starting facts from ongoing rules. A deposit or a navigable reach may be required at year zero. Keeping it navigable for centuries would require physical maintenance or an explicitly labelled scenario intervention.
4. Preview the consequences before committing. Reject a hard contradiction with the reason, nearest feasible alternative and affected area. Soft preferences show degree of fit. Undo or discard restores the previous world. Editing a past condition creates a new branch from the earliest affected point.
5. Save resolved settings, original choices, rule versions, calendar, seeds, edits and overrides together. A shared local scenario contains data and references to required content. Missing rules or content produce an actionable compatibility report before simulation starts.

### Presets and controls

| Starter preset | Editable starting values | Main use |
| --- | --- | --- |
| Valley survey | 25 × 20 km inspection window inside a full drainage survey, no inhabitants, initial seasonal cycle | Rapid site selection and terrain checks |
| Two banks | 28,000 km² country, 50 natural years, 3 founding groups, 20 years of human prehistory plus 100 scenario years, magic off | Compare arrivals, food, travel and learning |
| Long history | Approximately 240,000 km² of playable terrain, 500 natural years, 300 human years and a separate 100-year reference future | Local unattended generation with checkpoints |
| Age of magic | Copy any geography, enable creatures and abundant power, optional decline over 250 years toward 4% residual supply | Test exceptional individuals, relics and changing institutions |

The map size measures playable territory. Show actual land and water areas separately. The existing 400 × 200 km survey and smaller country remain comparison cases. Allow arbitrary connected shapes and island groups. A narrow view must include incoming drainage and trade from beyond its edges.

| Control family | Adjustable values | Meaningful limits |
| --- | --- | --- |
| Planet and terrain | Seed, continent count and separation, latitude, sea level, relief, rock, faults, soil depth, ore type, grade and quantity | Report connected landmasses at the chosen scale. Bare bedrock has no ordinary crop yield. |
| Water and climate | Prevailing wind, rainfall, seasonal temperature, runoff, groundwater, erosion, sediment, flood frequency, drought and exceptional events | Water enters, leaves or remains stored. Upstream edits can affect other regions. |
| Ecology | Natural years, initial species mix, habitat limits, growth, predation, competition, migration, fire and succession | Reproduction, deaths, harvests and migration explain changes. An absent species needs a source to return. |
| People | Independent arrivals, origin, language, household structure, age and sex distributions, health, aptitude, fertility, mortality, migration, inheritance and authority | Counts reconcile to named or grouped residents. No one is present before arrival or birth. |
| Production | Crop tolerances, rotation, yield, flock size, labour, reserves, losses, transport, prices, taxes and credit | Each output consumes work and inputs. Every transfer has two sides. |
| Learning | Starting methods, discoverability, experiment costs, teacher capacity, literacy, teaching languages, guild access and skill loss | A document, a reader and a practitioner are separate facts. |
| Fantasy | Off, constant sources, local sources, creatures, regeneration, extraction, decline timing, floor, magical aptitude and relic persistence | Ordinary worlds can run without magical dependencies. A source's output differs from access to it. |
| Time and detail | Season length, years to simulate, checkpoint interval, named residents, distant activity, simulation pace, optional goals and event schedules | View distance and presentation speed cannot change outcomes. Any rule-changing approximation defines a labelled variant. |

### Creation tools and editing

Search leaves geography untouched. Specify a flat 1 km² patch, ore 5 ± 1 km upstream measured along the river, and an optional safe landing. Rank candidates by the chosen criteria. Show both water distance and walking time. A dry ridge between two nearby points can invalidate the request.

Local regeneration holds selected anchors while changing unlocked surroundings. Direct editing lets a creator shape a ridge, river bank or rock exposure. Offer 100 m, 500 m and 2 km brushes as trial scales where survey detail permits. Distinguish estimated terrain from surveyed detail. Preview shifted drainage, floodplain, soil, habitat and affected existing settlements. Never pass a river through a ridge merely to satisfy an endpoint.

Test boat access with a chosen draft, safe clearance, flow limit, obstacles and months of use. For the valley trial use 0.5 m draft plus 0.2 m clearance along the full route for three named months. Show the first failing reach and month. Seasonal or all-year passage is optional. A passable river alone supplies neither a boat nor a crew.

## Simulation Specific Design

### Core simulation systems

The physical clock starts before settlement. Human year 1 begins when the first human group is present, including any established population with a generated past. A scenario can display another calendar. A traveller taking three days still consumes food for three days during accelerated time.

| Process | Trial pace | Required consequence |
| --- | --- | --- |
| Planet and geology | At creation or an explicit geological change | Continental separation, uplift, rock and drainage constrain routes, soil and deposits. |
| Weather and water | Daily, with shorter steps during a flood that could close a crossing | Account for rain, upstream inflow, evaporation, storage, extraction and runoff. Mark wetlands, seasonally dry channels, outlets and closed basins. |
| Ecology and land use | Monthly growth and migration, seasonal harvest, disturbances when they occur | Logging changes cover and timber stocks. Competition, food, predation, births, deaths, fire and migration explain local abundance. |
| Households and travel | Daily work and consumption, journeys paid by elapsed time | A worker away on a caravan cannot tend the same field that day. Record interruptions and remaining cargo. |
| Trade, training and institutions | At shipment and delivery, monthly accounts, annual staffing review | Surplus and training capacity support specialist jobs. Check food and authority again when conditions change. |
| Historical evidence | At each consequential change | Preserve the cause, place, date, actors and surviving trace of a change. A later witness may know only part of it. |

A field's soil can build up or wash away. Deposits can be buried or exposed. Tree cover, fires and forage change animal movement. A diversion can increase farm output and close a downstream ferry. The extra crops can support a school even as the ferry settlement loses its income. Measure both effects. A river may join another stream, reach the sea, drain into a lake or disappear in a dry basin. Crossing the edge of a survey is an unresolved continuation unless the wider map establishes the outlet.

### Management mechanics and founding populations

A creator may specify everything, sample everything or pin exceptions. Start with a group, then override households and individuals. Preview a census, resource balance, arrival route, language coverage and likely shortages before committing. A dangerous but physically possible start is allowed.

| Setting | Choices per group |
| --- | --- |
| Origin and movement | Local prehistory, named neighbouring society or outside arrival. Set dates, waves, route, destination preferences, transport capacity, delays and return conditions. |
| Population | Exact roster or sampled households. Set size, age bands, sex distribution, kinship, dependants, prior experience, health, languages, aptitude distributions and inheritance rules. |
| Material base | Days of food, water, seed lots, livestock, tools, goods, land claims, coin, credit and debts. Choose condition, owner and transport. |
| Knowledge | Practitioners by skill, apprentices, oral traditions, scripts, readable and unreadable records, known routes, beliefs, disputed claims and rediscovery opportunities. |
| Institutions | Family obligations, communal stores, property, guilds, schools, faiths, legal customs, political succession, obligations to outsiders and starting disputes. |
| Relationship to place | Known resources, rights of access, migration pressures, preferences, rivals, agreements, prior contact and willingness to trade. |

**Example arrivals in Two banks.** Run 50 natural years. Generate a coastal community's 20 founding years before the scenario opens. Scenario year 1 is human year 21. The scenario runs through human year 120. At opening, 12 foraging households enter the upper valley with 30 days of portable food. In scenario year 6 (human year 26), 20 farming households arrive with seed, animals and a 90-day reserve. The community may have moved or vanished before either wave. The creator can require an occupied port at opening as a hard initial constraint. If the prehistory fails it, show the failure and offer a new trial. A new trial is recorded.

An established society needs a prehistory or an explicit founding snapshot. In the latter case, imported facts such as a built mill, unpaid debts or a hereditary claim carry a declared origin and an earliest reliable date. Unknown earlier owners remain unknown. Travellers from a simulated neighbour leave its roster and stores exactly once. External groups declare their initial endowment at the boundary. Reject a party assigned to two places or a convoy overloaded with goods. Permit a party with no trained farmer to carry seed.

Members cooperate within households, pool or retain income according to custom and allocate limited working hours. Physical strength and magical ability can create leverage. Authority also depends on wealth, supporters, obligations, legitimacy and the means to keep promises. An influential patron can found a school only with a site, a teacher, upkeep and food. A change of leadership can alter access. Family ties, guild membership and language affect who receives instruction. A society may split, merge, negotiate or migrate.

The creator can set communal priorities and let households choose occupations. A resident can negotiate a contract, sponsor a pupil or delegate a shipment within their means and authority. An unrestricted editor intervention creates an explicitly marked alternate history.

### Building and construction

A candidate site has resources and possible paths. First settlers choose camp locations and build shelters. Repeated movement establishes lanes between doors, work sites, water and neighbours. Use the prototype's 2 m planning squares for the first district test. A site can be a lone farm, scattered holdings, a street, a green or a port with outlying hamlets. Shared storage requires a reason, a budget and a keeper.

Buildings need usable entrances, space for their function, materials, ownership and maintenance. A potter needs clay access, fuel, a kiln, workspace and a route to customers. Test the route with a loaded worker. Extensions consume labour and materials. Repair, change of use, fire, collapse, rebuilding and salvage leave dated traces. A ruin may obstruct a former doorway. A demolished workshop cannot keep producing. Preserve foundations, floor elevations, paths, entrances and buried remains where they can affect later use.

### Economic and resource loops

One trial ration feeds one adult for one day. In the existing monthly prototype food is measured in adult-month portions. For comparison only, convert one adult-month into that month's number of adult-day portions. Do not reinterpret old saves. Children under six consume 0.45 adult portions a day, ages 6–12 consume 0.7 and older residents consume one in the reference preset.

A household can plant crops suited to local soil, grow an orchard, gather wild foods, fish, keep livestock, hunt or earn imports. Annual crops require seed, work and a season. The comparison preset gives orchards four years to full output and requires a break after three cereal seasons. Exposed rock yields no ordinary crop. Food, fodder, seed and spoilage are distinct uses. Exhaustion and recovery persist by plot and tenure.

**Worked example.** Over 30 days, 80 adults and 20 children aged 6–12 need 2,820 adult-day portions. With 3,300 available and 300 lost or reserved for seed, only 180 remain. That supports six additional adults for the month if there are no other claims. A seventh requires imports, existing reserves or a reduction elsewhere. Existing adult specialists are already included in the 80. The labour budget is separate. Reassigning a farmer can reduce next season's supply.

For each food or good, opening stock plus production, receipts and recoveries must equal consumption, losses, departures and closing stock. Goods on the road belong to one cargo. A sale can transfer title before delivery. Every payment has a payer and recipient. Debts and taxes record both parties. A failed delivery cannot mint a replacement. Optional currency, barter, contracts, tolls, price controls, crop-specific spoilage and dietary needs have independent settings.

Local prices respond to actual offers, scarcity, transport costs and alternatives. A carrier compares expected receipts against purchase, wages, food, tolls, losses and time. A closed river can prompt lighter loads, storage, a land route or cancellation. A metal-rich town can import food only from a source with produce to spare. Exporting all the ore may prevent local experimentation. Inspect shortages, abandoned inventory and creditor losses, including when trade fails.

### Progression and unlocks

**Discovery.** Define physical requirements for each method, possible substitutes, usable workspaces, relevant skills and observable results. An experiment reserves materials, work time and equipment. Failure records what was consumed and what someone learned. A success belongs first to its witnesses. Permit independent discovery, mistranslation, incomplete instructions, secrecy, imitation and eventual loss. A potter's surviving jar can inspire a trial. A recipe in an unreadable script requires translation before it can guide work.

**Proficiency.** Skill ranges from 0 to 100 per occupation. In the trial curve, each completed relevant work month adds one point below 40. From 40 to 69 the base is half a point with feedback or a supervised project. From 70 to 89 it takes four successful months with increasingly demanding work per point. Aptitude scales those gains from 0.75 to 1.25. Above 89 require a documented original or teaching achievement per point. Set access, practice quality, decay, field specialities, costs and alternative routes per profession. A copied certificate grants no skill.

**Mastery.** Start eligibility at 90, with at least ten years of relevant practice, 36 months of instruction or equivalent independently validated experiments, and a demonstrated result. Materials and teachers are scarce. Measure the share of living masters among all residents against the creator's targets of less than 1 in 300 in small villages and about 1 in 100 in larger cities. For the first balance test, pool villages below 300 residents and cities of at least 2,000 over 30 annual censuses. Target 0.8–1.2% for the city band. Report intermediate settlements separately. Count each master once per census. If a band is empty, report insufficient evidence. A visiting or migrating expert keeps their skills. Adjust training costs and opportunities if the ratios drift. Never erase an expert to meet a statistical target.

**Magic.** Off removes magical dependencies, sources and abilities. Constant fixes source output while access can change. Variable allows local sources, replenishment, use, extraction, habitat effects and scheduled changes independently. Trial decline begins at an adjustable date and linearly reduces natural supply from 100 to 4 over 250 years. The residual 4 sets a floor on that supply. Living creature counts still depend on the habitat. Training uses available supply, aptitude and time. Existing practitioners keep earned ability unless the chosen rules specify decay. Their deaths can end exceptional power. Wealth, alliances and institutions may outlive them. A creator can disable decline entirely. Record who creates a relic, what it does, its costs, custody, storage and last known evidence.

### Sandbox versus scenario

Use the same causality rules in free simulation, private experiments and goal-driven play. Scenario events can create a local magical source, introduce a medicinal plant through a traveller or apply a fictional demographic shock to a selected population. Set dates, prerequisites, location, duration, recurrence, severity, visibility and cancellation rules. Preview the eligible population and likely dependencies. On the due date, check that the traveller, item and destination still exist. If the trip fails, record why. Only explicit external interventions introduce resources without a local source.

### Long histories and limits on emergence

Compare 10 matched weather and founder seeds at 25, 100 and 300 years. Report hunger, mortality, migration, wealth concentration, specialist shares, trade dependence, habitat loss, method survival and time spent computing. Include empty worlds in the results. Repeated identical collapses, runaway inventories or universal technological convergence require causal investigation. A genuine famine, an uninhabited region or a stable magical society can be correct.

Restarting is a learning tool. Restoring the same checkpoint with unchanged choices reproduces the same relevant results. Inspection, zoom, cosmetic variety and saving cannot reroll a harvest or create stock. Optional single-save challenges limit restores within a run while keeping clean experimental copies separate.

## Game mechanics and controls

### World builder and sharing

Choose a preset, describe a place, compare candidates, inspect a cell and save a reusable world. The map shows the active scale, layer, date and uncertainty. Selecting a river highlights its catchment and downstream dependencies. Selecting a household traces its suppliers. Each explanation can be followed back to a physical fact or an explicitly authored starting condition. Pin two dates or histories to compare them.

On PC, drag to pan, scroll to zoom, click to inspect and Shift-click to compare. Arrow keys move focus, Enter opens detail and Escape backs out. Ctrl+Z reverses a pending edit. A keyboard-accessible list mirrors selectable places. Space pauses, and controls allow one day, one month, one year or a target date. Offer 1×, 4× and 16× playback. Fast generation can run unattended and stop on a date, shortage, chosen event or failed validation.

Save local scenarios, land only, a playable present or a private branch. Preview file contents and affected dates before importing. Keep author notes, concealed resources and the future out of ordinary player exports. Local sharing in the first release needs no public gallery. Creators can share goals, locked parameters or a seed alone. Reproducing an edited world requires its settings and edits as well as its seed.

## RPG specific design

### Character, inventory and progression

Control one ordinary resident at a time. Choose a household role, age band and prior occupation within the scenario. Physical strength, dexterity, endurance, reasoning, social aptitude and optional affinity for magic each use 0–100 values. They affect work capacity and learning. Occupations change with opportunity. Use the same proficiency curve, obligations and finite time for residents and the player. Relationships track trust from −100 to 100, promises, kinship and standing with named groups.

Items have a quantity or a unique identity, owner, custodian, location, condition and origin. A trial adult can carry 10 kg plus 0.2 kg per strength point. A load above 80% slows walking by a quarter. Larger loads need multiple trips, a helper or transport. Equipment wears through use. Repair, sale, theft, gift, salvage and destruction move or change the original item and any evidence. Rarity follows supply and history.

### World, dialogue and conflict

Walk with remappable movement keys or select a destination. Interact with a highlighted person, object or doorway, inspect the cost in time and confirm significant transactions. At 4 km/h a clear 5 km footpath takes 75 game minutes before slope, burden or interruptions. A normal minute of active play represents ten game minutes in the trial preset. Pause while reading. Waiting and fast travel advance the same world clock and can be interrupted by a closure, a missed meeting or changed conditions.

Ask about people, places, goods and events. A reply depends on witnessed events, received claims, language, incentives and trust. Record when and how the speaker learned a claim. A copied rumour shares its original source. A witness to last year's ferry cannot certify today's crossing. Keep world truth, surviving evidence, NPC beliefs and the player's journal distinct. Every essential clue works offline with deterministic text. Optional generated dialogue can express known facts only.

Conflict can be settled through payment, negotiation, refusal, flight or an abstract contest. For an unresolved claim in the first trial, score each party by relevant skill (0–100), plus 5 per supporting witness up to 15, plus 10 for a locally recognized claim, minus fatigue (0–20). The higher score wins the immediate dispute. A tie retains current possession and costs both parties time. Outcomes can include injury, debt, exclusion or detention. Combat-specific controls and party tactics are outside the first playable experiment. Magic respects the same training and access constraints for both sides.

### Quest states and the two-run test

The world can advance while the player ignores a lead. A journal entry progresses from unknown to heard, investigated and resolved, contradicted or lost. A later independent clue can reopen it. A reward comes from a named party with resources or from the discovery itself. An NPC can arrive first. A destroyed object can leave a recoverable explanation. Optional mysteries may remain uncertain.

1. **Present.** At dawn on day 1 one relic rests in an abandoned sanctuary. A ledger and a surviving foundation offer distinct clues. A trader has agreed to buy the relic from a finder who intends to visit on day 3. Another watershed has a weather event on day 4.
2. **Observe.** Let the finder attempt the trip. In the controlled baseline verify access, recovery, a journey and sale. The shop receives exactly one relic. The player learns its origin through records and testimony.
3. **Intervene.** Restart with the same inventory and journal as day 1. Reach the chamber first. The finder can still travel but must respond to an empty chamber. The shop receives nothing from that finder. If the player sells the relic later, record this separate transaction.
4. **Compare.** The unrelated weather event remains unless there is a real causal path to it. The player can inspect a spoiler-safe account after the run. A developer can inspect both histories in full. A no-magic variant uses one signed trade seal instead of a relic.

### Save model

Preserve the original terrain, a clean playable present, a separately computed no-player future and one branch per playthrough. Save in-transit cargo, unfinished contracts, occupancy, ongoing construction, water changes, knowledge, memories and pending events at the present. A future event has no standing as a current fact. Continue a live branch beyond the reference date if desired. Reopening a saved branch retains discoveries made there. A clean restart resets the journal and resident knowledge. Record the reason for every changed transaction in the controlled test.

## Progression, balance and level design

Start with visible local clues, then combine regional evidence and conflicting testimony. Difficulty presets adjust information access, travel costs, reserves, rival activity and recovery options. They do not insert mandatory outcomes. In creator mode, show which settings differ between presets. In play, give a warning grounded in the resident's knowledge before committing to a known risky journey.

| Scale | What the player can learn | First proof |
| --- | --- | --- |
| Planet and region | Distinct landmasses, geological belts and broad climates | Return to the same coordinates through two zoom paths. |
| Territory | Catchments, crossings, productive land and isolation | A passable route and a blocked route are distinguishable. |
| Valley | Supply, time and seasonal constraints | Compare an upstream diversion against the baseline. |
| District | Work, housing, tenancy and the persistence of roads | Walk from a home to a working shop and an old landing. |
| Interior | Construction, occupation, alteration and abandonment | Trace the sanctuary's original function and a later collapse. |

Planet-scale coastlines are provisional. Use local surveyed ground for actual crossings. A camera change cannot redraw the saved basin. Mark the boundary explicitly when proposing a new survey. Test poles, map seams, isolated islands and inaccessible sites. Offer regional connections by water only when a viable craft, route and crew exist.

## Art and audio direction

A top-down 2D survey gives way to streets, plots and interiors. Keep scale bars, seasons, dates, upstream arrows and evidence dates visible on demand. Pair colour with texture and shape. Use solid lines for observed roads, broken lines for uncertain routes and dated annotations for old courses. The player map hides undiscovered ore and developer scores. The first art budget covers two terrain palettes, four seasonal states, three settlement layouts, one shop, one sanctuary with two historical states and one traceable object.

Use running water, footsteps, distant work and weather as local clues. A quiet landing after a diversion should sound different. Provide text equivalents, independent ambience, music and effect levels, adjustable type, remapping, pause, reduced motion and a colour-independent map key. No essential clue requires hearing or distinguishing two colours.

## Technical specifications and test budgets

PC first, offline, keyboard and mouse. Steam is the intended destination. Keep generation independent of graphics and local model availability. Future first-person exploration should retain the same distances, heights, openings and object locations. Engine choice belongs to architecture.

[ASSUMPTION: A1] Planning reference for the first measurement is an eight-core Windows PC with 32 GB RAM and SSD storage. Record the actual processor, graphics hardware, memory, build and settings for each measurement. These targets are unmeasured.

| Workload | Proposed target and measurement |
| --- | --- |
| Fast authoring | Median under 30 seconds for five cold valley surveys. Preview a selected field within 250 ms at the 95th percentile over 100 selections after loading. |
| Resident view | 1080p at 60 frames/s, 95th percentile frame time at most 16.7 ms during ten minutes of walking, interacting and crossing a district boundary. |
| Scale trial | Compare 28,000 and 240,000 km² with the same population-density assumptions. Record population, elapsed time per decade, peak memory and save growth for three seeds. Trial budget of 24 GB peak memory and 72 hours for the Long history preset. |
| Recovery | Save at least every five simulated years or 15 real minutes, whichever comes first, and on manual pause. Test three forced interruptions. Restore to inspectable state within 60 seconds for the smaller country. |

## Development epics

Deliver the [nine epics](epics.md) in order. Run scale measurements as early as E01 and repeat them as each process is added. The last epic measures the complete combination.

| ID | Epic | Pillars | First visible result |
| --- | --- | --- | --- |
| E01 | Generate and save land | P1 | Reloadable physical map |
| E02 | Shape a working valley | P1 | Verified upstream site |
| E03 | Run natural history | P1, P2 | A landscape with a past |
| E04 | Introduce populations | P2, P3 | Distinct founding groups |
| E05 | Sustain settlements and trade | P1, P2 | A traceable shipment |
| E06 | Transmit knowledge and power | P2, P3 | A craft lost or passed on |
| E07 | Preserve evidence and futures | P3, P4 | Clean present and independent reference |
| E08 | Play two lives | P1–P4 | One changed delivery |
| E09 | Scale and reuse the world | P1–P4 | Second game mode on saved land |

## Success metrics

- Reproduce terrain, arrivals and observable reference events from identical inputs across ten seeds. No duplicated unique items, unexplained inventory differences or future facts in the present.
- Four of five first-time players identify the reliable crossing or explain why it is blocked without a developer overlay. Four of five can trace a shop item to a supplier.
- In a separate five-person replay test, at least three intervene successfully without a quest arrow and explain the missed delivery. Record time to first clue, failed approaches and alternative explanations.
- Each test reports the number of attempts and failures. A small playtest guides iteration and cannot establish market demand.

## Out of scope and assumptions index

The first world deliverable ends at a saved, inspectable physical survey. Later epics retain the ecological, societal and RPG commitments. The first playable release targets local single-player use. Public hosting, multiplayer, a full first-person client, excavation everywhere and a hand-authored campaign are deferred possibilities. The design does not require a live language model, a universal technological era or an inevitable magical decline.

**A1 · Reference hardware.** Verify with measurements before setting minimum specifications. The fast and long presets are design targets. All authored starting values are editable defaults. The non-negotiable rules for a coherent history are explicit origins, conserved transfers, physical feasibility, reproducibility and no leakage of future information.
