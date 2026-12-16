---
name: Strata
status: final
updated: 2026-12-15
sources:
  - '../../briefs/brief-rpg game-2026-12-15/brief.md'
  - '../../briefs/brief-rpg game-2026-12-15/addendum.md'
  - '../../gdds/gdd-rpg game-2026-12-15/gdd.md'
  - '../../gdds/gdd-rpg game-2026-12-15/epics.md'
  - '../../../game-architecture.md'
  - '../../../project-context.md'
  - '../../implementation-readiness-report-2026-12-15.md'
  - '../../world-generation.md'
  - '../../../../docs/strata.md'
  - '../../../../README.md'
  - '../../../../index.html'
  - '../../../../style.css'
  - '../../../../atlas.js'
  - '../../../../markets.html'
  - '../../../../markets.css'
  - '../../../../markets.js'
  - '../../../../generations.html'
  - '../../../../generations.css'
  - '../../../../register.js'
---

# Strata · Experience specification

[Navigation](#information-architecture) · [Create](#world-creation-and-progressive-disclosure) · [Change control](#control-and-handover) · [Simulation settings](#simulation-controls-and-evidence) · [History and saves](#time-history-and-branching) · [Resident play](#resident-play-and-evidence) · [Components](#component-patterns) · [Access](#accessibility-floor) · [Journeys](#key-flows) · [Acceptance](#acceptance-and-handoff)

## Foundation

Strata lets someone ask **why here, why now, and what if I changed one thing?** A creator can run a world unattended and then follow one missing shipment back to a flooded ford. A resident can discover that same loss through a conversation and a dated account. Each view must make the available evidence and the limits of the viewer's authority clear.

This is a target for the offline Windows PC client. Use the persistent Godot 4.8 .NET Control shell across atlas, district and interior. Native focus, input actions and theme inheritance apply. The standalone .NET simulation owns outcomes. The UI sends validated intentions, reads published snapshots and reports effects after commit. The CLI uses the same rules without a display. See [DESIGN.md](DESIGN.md) for appearance. These two contracts take precedence over illustrative layouts.

**Delivery boundary.** E01 ends with a reproducible physical survey that can be saved and reopened, including isolated land. Include first-launch access, quick start, scoped edits, inspection, evidence, review and safe file handling in that slice. Gate later tools by actual capabilities. The full creator and resident journeys below specify subsequent work. The readiness gaps remain open until demonstrated in a build.

**Reading the sources.** Use [project context](../../../project-context.md) and [architecture](../../../game-architecture.md) for production constraints, the [GDD](<../../gdds/gdd-rpg game-2026-12-15/gdd.md>) for world rules and the [readiness report](../../implementation-readiness-report-2026-12-15.md) for acceptance evidence. New interaction defaults are [assumptions](.decision-log.md). A final specification records decisions, without claiming implementation or playtest results.

## Information Architecture

| Surface | Entry and primary action | Exit or continuation | Flow |
|---|---|---|---|
| Library | Launch or Pause → Library. New world, continue exact branch, open a copy, organize by world → present → branch → checkpoint. Show last verified date and rules version. | Create, Run, Play or Transfer. Never advance on open. | F1, F6, F7 |
| Options | Available before creation and from Pause. Reading, focus, input, captions, density, graphics and audio. | Preview, apply or revert to last readable layout. Return to invoking control. | F1 |
| Create | New world or duplicate setup. Pick visibility, preset, seed and optional overrides. | Generate → Atlas or concealed progress for Discovery. Save setup separately. | F1, F2 |
| Atlas | Create, Run or a permitted location link. Planet → Region → Territory → Valley → District → Interior as available. | Select → Inspector. Pin for Compare. Pan within the saved survey. | F1–F4 |
| Inspector | Select map mark, row, name, claim or trace. Read summary → accounts, relationships, evidence or rules. | Follow a linked record, pin, open Control or return to original row. | F1–F6 |
| Rules | Create or a permitted setting's origin. Scope tree, search, dependencies, schedules and review. | Return to draft, generate or fork. | F1–F4 |
| Run | Prepared world or verified continuation. Time, stops, attention queue, current selection and checkpoint. | Pause, Control, History, save present or enter Play on a new branch. | F2–F4, F7 |
| Control | Mode by owner and task, individual request or bulk selection. | Review transfer, see receipt, resume from same context. | F3 |
| History | Dated event, census, trace or Run. Browse the past, causes and surviving evidence. | Return to live date, fork or Compare. | F3, F4 |
| Compare | Two pins, sibling runs or a post-run account. Align, inspect difference and trace. | Back to originating selection. Opening a branch for play is separate. | F1, F2, F4, F6, F7 |
| Play | Choose playable present and resident or continue private progress. Move, interact, manage inventory, travel or wait. | Journal or Pause → save, resume, Library or clean restart. | F5, F6 |
| Journal | Play or a known lead. Claims, people, places, promises and receipts. | Find a known location or return to the conversation or scene. | F5, F6 |
| Tools | Creator menu. Authorized trace, audit, validation and experiment runs. | Read-only report → History or Compare. Start changes via Rules. | F4, F7 |
| Transfer | Library or paused save menu. Inspect package type, compatibility, contents and destination. | Validate staged copy → Library or return without writing. | F1, F7 |

**Back** restores the last selection, filters, scroll, scale and focus within the same world, branch, date and permission set. Revalidate on any change of context. Drop forbidden pins, cached labels, counts and suggestions before drawing. Pause is a state of Run or Play. Its first choice is Resume and it never discards pending work.

## World creation and progressive disclosure

### One action or one exception

**New world** offers **Generate with defaults** immediately. [ASSUMPTION] Start with Valley survey and Selection. Assign a reproducible seed once per draft. A typed seed, including zero, survives reopening and failed validation. Randomize only on request. Save the effective rules, versions and survey boundary with the seed. A seed alone cannot reproduce an edited valley.

| Setup choice | Information before commitment | Safe outcome |
|---|---|---|
| Discovery | Show allowed setup and progress. Conceal terrain, ranking and outcomes in previews, summaries, file names and accessibility output. | Accept the unseen result, including empty or isolated land. Reveal only at the chosen role's allowed stage. |
| Selection | Review geography, seasonal suitability and uncertainty. Compare candidates at equal scale. | Select a site, keep the whole survey without settlement, or explicitly generate another survey. |
| World builder | Expose permitted terrain tools, dependencies, founders and history schedules. | Validate a draft against its parent. Show the earliest affected stage before committing. |

Each preset shows locks, duration, resources, estimated cost and changed fields. Offer copy, rename, compare, edit, export and restore. Explain an unavailable choice at its entry. A quick run obeys the same restrictions as the full editor.

| Preset | What the first screen must make clear |
|---|---|
| Valley survey | A 25 × 20 km inspection window within a drainage survey, an initial seasonal cycle and no inhabitants. |
| Two banks | 28,000 km², three groups, 50 natural years, 20 human years before 100 scenario years, magic off. |
| Long history | About 240,000 km², 500 natural and 300 human years, a separate 100-year reference future and checkpoint costs. |
| Age of magic | Reuse geography. Set starting creature abundance independently of source strength. Optional decline with editable onset, pace and floor, illustrated by 4% supply after 250 years. |

Report playable extent, land and water separately. Support irregular boundaries and island groups. Expose inflows and trade beyond a small window. Share a seed, goals or locks independently and flag which edits are missing from a reproducible package.

1. **Summary** shows the purpose, effective value, unit, source and exception count for each family. Search by term, unit, actor, place or alias from here. A result opens its exact field and scope, including a locked field with a reason. Only index visible information.
2. **Tune** exposes common values, related measures, before/after and a local preview. Pin a single exception. Closing the advanced view retains it and shows its effect in Summary.
3. **Rules** exposes the full applicable catalogue, ownership, inheritance, constraints, sampling, dependencies, schedules and trial variation. Show all current overrides, conflicts, changed-only and reset-to-inherited. Save as a named preset with its parent and version. Preview differences before replacing a preset.
4. **Review** lists changed fields, inherited effects, exceptions, unaffected locks, affected map extent, cost estimate and earliest effect. Group bulk actions by eligible, unchanged and blocked. Require an explicit choice to limit the operation to eligible rows. Revalidate together before committing. Preserve the draft on failure.

### Setting contract

**Starting fact or continuing rule?** “Place ore here at creation” constrains the starting deposit. Extraction can exhaust it. “Maintain this quantity” is available only as a separately authorized intervention. Show its source, cadence, cost, end condition and history label. Never silently replenish a pinned starting fact. Show every scheduled change on the same time axis and preview its order relative to competing events.

Resolve applicable values from engine defaults → game rules and units → world preset → region → civilization → settlement → household → individual. Show group and site matches in the same explanation. Order overlapping peers explicitly. Block ambiguous ties and conflicts with a lock. A task exception is local to the named task. Never extend a person-level preference into a region-wide permission.

Each editor states **who or where · which process · when · units and bounds · inherited value and source · proposed value · downstream effects**. Support fixed, seeded range or distribution where allowed, pinned exceptions, lock, per-trial variation, and restoration of inheritance. Distinguish an explicit zero, an unset override and a sampled value. Changing units only changes presentation. Keep exact values behind rounded labels.

[ASSUMPTION] A household inherits 20 reserve days. Pin 30 for one household. Raise the settlement default to 25. Show “30 days · household override · 25 inherited”. Reset previews 25. Undo restores the pending 30. These values are a worked example. In live play a permitted reserve policy takes effect going forward. Changing an inherited historical rule uses a fork.

**Validation.** For a hard constraint show the failed condition, measured value, first failing place and time, nearest feasible alternative if known and a jump to repair. Keep the original until the creator accepts. Soft preferences rank alternatives with reasons and allow a poor outcome. Separate “No feasible location” from “Not surveyed”. Preview jobs carry the draft revision. Ignore late results, including after reset.

### Geographic workbench

- Show center, scale, resolution, unit, survey identity and evidence date. Keep point geology distinct from the eroded survey cell. Zoom changes presentation. **New survey here** previews a different boundary and identity. Never replace the current hydrology on a pan.
- Offer point, coordinate, list, path and area selection. For a brush show footprint and affected cells, with 100 m, 500 m and 2 km choices only where detail supports them. Provide numeric center and radius and list-based edits. Preview upstream and downstream changes before recomputation.
- A constraint such as “1 km² plain, ore 5 ± 1 river km upstream” follows the channel. Report walking time separately. For a boat with 0.5 m draft and 0.2 m clearance, check 0.7 m depth in each of three chosen months, then current and obstructions. Show the first failing reach and month. Check vessel and crew separately.
- A candidate is a possible site. A possible corridor is separate from a used road. Report local verified passage, blocked passage or uncertainty for a given load, season and direction. A coarse sample cannot prove end-to-end access. Offer to inspect either side of a contested crossing. Allow regional water travel only with a viable route, craft and crew.
- Save the whole physical survey, including its original recommendation if one exists. Label any chosen start separately. Keep terrain export distinct from scenario, populated present and private progress.

## Control and handover

Choose **who may act** before **how they decide**. The resident may direct their own movement, negotiate a contract, sponsor a pupil or delegate an authorized delivery. Other households retain their own occupations, rights and commitments. A creator can set communal priorities or explicitly fork an intervention. A mode change never grants ownership, knowledge, access to Tools or a free physical action.

### One control per decision

Opening Control on a moving shipment puts its current carrier, cargo, origin, destination and next decision together above the four choices. A single row can read **Birchbank → Fallrest · Routing · Policy from household · 30 food days protected**. Open the source to edit the household policy, or choose **This shipment only** to keep the exception local. The same view shows which other decisions remain delegated.

The Control view groups rows by region, institution, household, person and task. Each row shows owner, decision, effective mode and source, exception count, current commitment, next decision time and last reason. Selecting an entity opens its filtered rows. Multi-select shows **Mixed** with counts, preserves narrower overrides by default and previews each replacement. Global defaults cover eligible decisions only.

| Mode | Next decision | Controls and visible evidence |
|---|---|---|
| Fully automatic · Automatic | The authorized actor chooses and executes without a prompt. The run can continue unattended. | Expose priorities, memory, planning horizon, review frequency and reconsideration triggers where the rules allow. Inspect the chosen action, rejected alternatives and binding constraints afterward. |
| Policy-based · Policy | The actor chooses how to meet the player's ranked goals within hard limits. | Set scope, measures, floor or cap, priorities, effective dates and fallback. Preview the binding rule and what happens if nothing qualifies. Record a refusal or defer until a named trigger. |
| Assisted | The actor proposes alternatives. Only a valid approval authorizes the proposed action. | Compare cost, time, uncertainty and consequences. Approve once, amend and revalidate, decline, or delegate this decision. Show due date and explicit expiry behavior before enabling. |
| Direct | The player specifies permitted target, quantity, sequence and timing. | Preview feasibility, competing obligations, time and cost. Commit once. If no order is ready, show what waits and which other processes continue. No invented resources or bypass of travel. |

**Explain autonomy.** In a permitted trace, distinguish what the actor believed from what happened. Show known options, rejected choices, expected cost, benefit, urgency and risk, and the decisive need, relationship or promise. Reconsider on new evidence, failed obligations or urgent needs. A distant summary cannot invent a witness or teacher.

**A complete policy.** “Keep 30 food days for this household. Sell surplus to the best reachable buyer after freight. Review at harvest or if a route closes.” Show the household's daily need, usable stock after commitments, reserved quantity, tradable remainder and rejected bids. If the forecast breaches the floor, display the blocking calculation and next review. A hard reserve wins over revenue. A soft target can be missed with a recorded reason.

**Assisted timing.** [ASSUMPTION] Default to Wait with a stop at the decision boundary. Decline closes the proposal on expiry. Delegate returns this one decision to an identified authorized policy or automatic actor. Show the fallback before the run starts. A proposal has a stable identity, due simulation time, status and owner. A paused clock or offline reload consumes no decision time. At expiry resolve once, reject a late acceptance and link to the outcome. If a prerequisite expired during Wait, refresh eligibility before any action.

### Transfer between any two modes

Use the same path for all twelve directed changes. Switching a task never requires going through an intermediate mode, changing screens, reselecting a person or restarting time.

1. **Select** the scope or take over a task from its Inspector. Hold at the next safe decision boundary and show the actual paused date. Preserve camera, open record, queue, previous speed and other scopes. Recheck actor, role, branch, task revision and available knowledge.
2. **Review** old → new mode, effective time, retained policies, displaced orders, pending proposals and in-flight work. List owner, cargo, reservations, payments, debt, time spent and cancellation cost. Offer **Finish current step** or **Cancel at shown cost** where legal. A noninterruptible step names its next safe boundary. Back withdraws the draft.
3. **Commit once** at the recorded boundary. Invalidate superseded future commands and approvals. Settle the chosen disposition of current work once. Carry outstanding commitments forward with their original identities. Transfer decision authority without resetting the simulation. Save the resolved handover with the branch. If the snapshot changed, leave the current owner in place and offer refreshed review.
4. **Return** to the same selection. A receipt states who decides next, when, which orders ended and what remains due. Explicit Resume restores previous speed unless another stop is active. **Hand back** suggests the preceding authorized mode and its saved policy, with the same review. Undo applies only before commit.

| Transition condition | Required behavior |
|---|---|
| Enter Automatic or Policy | Show first eligible review, retained obligations and policy validity. Reject missing required policy values. Never rerun a paid dispatch. |
| Enter Assisted | Show the next undecided commitment and expiry choice. Do not ask for approval of a completed action. |
| Leave Assisted | Mark a superseded request closed. A stale shortcut or reopened save cannot approve it a second time. |
| Enter or leave Direct | Keep physical progress. Show residual orders to retire or finish. An old queued destination cannot silently resume. |
| Access lapses, actor dies or scope becomes invalid | Stop affected orders, preserve obligations, show the permitted reason and lawful successor if known. Recheck any proposed reassignment. |
| An intervention exceeds the role | Give a safe denial with a permitted alternative. Only an authorized creator can leave play and start a labelled alternate history. |

**Trace example.** A carrier reaches a ford on its closure tick. Apply the closure before starting the crossing. The delayed shipment retains one carrier and one lot. A new route changes future travel and ration costs. Interest, ownership and already settled payments survive. Reopening before handback shows the same remaining journey. A receipt reconciles one delivery or explicit loss and at most one settlement of each obligation.

## Simulation controls and evidence

These are discoverable families in Rules and Inspector. Each row gives a way to **set conditions**, **decide within them** and **explain a result**. Offer the four modes for genuine delegable decisions. Physical laws, elapsed history and involuntary outcomes remain inspectable. Creator edits to those facts use generation or a fork. Never invent a Direct action for a natural process.

| Family and scope | Configure or schedule | Decision and evidence in context |
|---|---|---|
| Planet, region and boundary | Seed, continents and separation, latitude, extent, sea level, relief, faults, bedrock, soil depth, deposit type, grade and amount. Anchor preserved areas. | Rank sites, regenerate selected ground, inspect changed cells and affected drainage. Show external inflows, exits and unknown continuation at the edge. |
| Climate, water and terrain change | Wind, rain, seasonal temperatures, storms, drought, runoff, groundwater, evaporation, erosion, sediment and flood frequency. | Allocate extraction or diversion where authorized. Trace daily storage, shorter flood steps, former channels, wetland, dry reach, outlet or closed basin. |
| Ecology and resources | Natural years, habitat, species, growth, competition, predation, migration, disturbances, fire and succession. | Set harvesting limits or protect a site. Inspect monthly births, losses, migration, disturbance and seasonal recovery by habitat. |
| Arrival and population | Local prehistory, neighbour or external origin, arrival waves, route, capacity, delay or return. Pin households, age, sex, kin, dependants, health, aptitude, fertility, mortality and migration parameters. | Choose feasible parties and destinations. Preview census, balance, languages, likely shortages and failed arrivals. Record retries. Reject double residence or transport overload. |
| Founding property and relations | Food days, water, seed, animals, tools, goods, coin, credit, debt, titles, script, beliefs, methods, claims, rivalries, treaties and prior contact. | Preview owner, condition, load and endowment. Debit neighbours once. Label external sources and earliest reliable date of an authored snapshot. Seed without a farmer is a risk. |
| Household, livelihood and rule | Pooling or wages, inheritance, duties, succession, rights, legitimacy, support, authority, customs, institutions, faith, tax, levies and outside obligations. | Set communal priorities or negotiate paid work. Inspect competing duties, one worker's daily time, autonomous occupation, annual staffing, council decisions and beneficiaries. |
| Settlement and buildings | Site form, holdings, districts, street or port, construction budgets, shared storage, tenancy, materials, upkeep, decay and path use. | Site or repair a workshop. Trace keeper and funding, usable door, loaded route, work space, fuel, customer, rebuild, salvage and dated foundations. |
| Farms, herds and food | Plot tenure, crop tolerance, rotation, yield, orchard maturity, soil exhaustion, livestock, diet, labour, reserves, storage and spoilage. | Allocate work or ration stock. Compare plots, failed harvests and households. Show adult-day equivalents, losses, seasonal work left and days covered. |
| Production and exchange | Recipes, capacity, labour, prices, barter, currency, credit terms, controls, contracts, tolls and payment timing. | Choose a job, buyer or order. Follow material through workshop, stock, title, debt, payer and recipient. Reconcile monthly accounts and unpaid claims. |
| Movement and logistics | Load, travel budgets, route preference, transport type, vessel limits, crew and access. | Compare wait, lighten, store, reroute and cancel with wages, provisions, delay, losses and tolls. Distinguish title transfer, dispatch and delivery. Inspect stranded stock. |
| Knowledge, archives and experimentation | Discoverability, prerequisites, substitutes, cost, literacy, language, translation, secrecy, imitation, guild access, records and decay. | Reserve equipment, materials and time. Show a failed experiment's cost, what witnesses learned, surviving copies and who can actually read them. |
| Skills, schools and mastery | Aptitude, practice, difficulty, feedback, teacher capacity, tuition, food, sponsorship, instruction, specialities and skill loss. | Choose apprenticeship, experiment or work. Show next qualifying practice, why progress stopped, demonstrations, years and cohort denominator. A copied credential cannot grant mastery. |
| Magic, creatures and relics | Off, Constant or Variable. Set local sources, regeneration, habitat, extraction, decline, floor, creature pressure, aptitude and access separately. | Choose permitted use or conservation. Trace available supply separately from learned ability, maker, effect, cost, vault, custody and last evidence. Off removes magic dependencies. |
| Events and scenarios | Trigger, date, prerequisite, location, population, duration, recurrence, intensity, visibility, order and cancellation. | Preview eligibility. On the due date recheck traveller, item and destination. Record actual success, failure, cancellation or explicit outside intervention. |
| Time, agents and detail | Season length, years, pace, goals, named people, distant activity, planning and memory budgets, review triggers, checkpoint interval and stop rules. | Inspect the effective process and regional detail, expected cost and current bottleneck. Changing an outcome-bearing approximation creates a labelled variant. |

### Fidelity is a separate choice

Offer **Maximum fidelity**, **Balanced**, **Lightweight** and **Custom**. For each process and region, list the effective update interval, population represented individually or in groups, planning depth, memory horizon, preserved named people and expected compute, storage and time costs. Show the actual differences from the current preset and mark unknown estimates as unmeasured. Allow a detailed school and watershed within a lighter surrounding region. Flag a rule-changing approximation before confirmation. Never silently reduce fidelity to meet a frame budget. Changing camera distance, rendering settings, playback speed or who chooses an identical action must not alter its result.

### Worked readouts

**Food.** In a 30-day trial, 80 adults and 20 children at 0.7 adult equivalents need 2,820 adult-days. From 3,300 subtract 300 unavailable to loss or reserve and 2,820 needed. Show **180 available · 6 additional adults for 30 days** beside the separate labour constraint. Expand to split reserves from loss. Legacy adult-months carry the original unit and an explicit comparison conversion. Never silently rescale a save.

**Accounts.** Show opening + production + receipts + recoveries against consumption + losses + departures + closing. Expand any nonzero discrepancy to dated entries. A reservation constrains availability and remains in physical stock until disposition. Track lots in transit separately. A deficit never creates replacement goods.

**Teaching.** Show the current proficiency band, qualifying practice, feedback or harder work and original or teaching achievement above 89. At 90 or higher, show each remaining mastery gate including ten practice years, 36 months of instruction or equivalent experiments, and a demonstrated result. Report unique masters by census band with sample size. Use “Insufficient evidence” for an empty cohort. Balance targets never remove an individual.

## Time, history and branching

### Run and inspect

- **Time basis.** Show natural elapsed years, human year from first arrival and scenario date together on demand. Keep the calendar basis on every chart, event and schedule. Two banks has 50 natural years and 20 years of human prehistory. Scenario years 1 and 6 correspond to human years 21 and 26. Preview the 12 forager households with 30 days of food and 20 farming households with 90 days respectively. Mark the end at human year 120.
- **Transport.** Pause or resume, step a day, month or year, run at 1×, 4× or 16×, or run to a date. Show requested pace, actual advancement and the last completed boundary. Day steps respect shorter events. Stop at the first selected shortage, event, date, manual pause or required decision. Stop on failed validation regardless of preferences. Explain simultaneous stops together. Acknowledging one cannot dismiss another.
- **Historical inspection.** Opening History pauses at a consistent boundary. Keep **Live** and **Viewing** dates separate using {components.timeline}. Scrub, type a date or jump to an event. Preview a census sample in place with its own date. **Inspect this date** synchronizes map, accounts, occupants, claims and plots to the available historical snapshot. Where only aggregates survive, show the gap. Never backfill from live values. Exit via **Return to live** without advancing.
- **Why did this change?** Select a delta → dated event → affected place, people and objects → preceding causes → surviving trace. Follow consequences forward only to the authorized horizon. Distinguish recorded cause, observed association, testimony and missing evidence. Search current and former names, households or permitted identifiers. Keep the original event pinned through a chain of links.
- **Two pins.** Choose two dates, sites or runs. Default to the last common date on the same calendar. Synchronize map scale, units, season, metric and cohort. Label A and B and calculate B − A only on a common basis. Permit independent dates explicitly. Different surveys support side-by-side observation. Suppress causal deltas for unmatched inputs or incomparable populations. Identify missing, new and abandoned places. Swap changes comparison order only.

### Follow a missing delivery

Start with the village account. Select a good to filter producers, shipments and routes together. Open an overdue order and follow its consignment to the dispatch record, carrier and attempted crossing. Pin that date. Follow the obstruction to the last recorded water change. Return through the account with the good, village and date intact. If a receipt is missing, link only through surviving records and label any inferred connection.

An authorized creator can audit this entire chain. A resident who can read only the shop ledger sees the gap and can ask about it. The resident's map, navigation history, row counts, captions and search results cannot identify the carrier until there is a known link.

### Choose what changes

| Intention | Result |
|---|---|
| Inspect, zoom, sort, change graphics or open a trace | Read-only. No time charge, change to random draws, discovery or new branch. |
| Act as a resident or delegate within granted authority | Dated action on this playthrough. Charge incurred effort even if the outcome fails. |
| Restart an investigation | New private branch from the clean playable present. Reset resident knowledge, journal and inventory to that present. Keep other runs. |
| Try a creator intervention, edit an earlier rule or change consequential detail | Label an alternate history. Show first affected time, required replay, parent and proposed differences before accepting. |
| Compare outcomes | Read-only paired views. A creator can audit a separately simulated no-player reference. Play and its post-run account never query that future. |

**Fork here** starts with a named source, inspected date, edit, effective date and protected parent. Find the earliest affected point, including prehistory. Show the latest compatible checkpoint **before** that effect, replay interval and expected work. If none qualifies, offer regeneration from compatible inputs. Never splice a past edit into today's totals. Allow cancellation before publishing the child.

Validate a new child independently. Retain ancestry, input choices and resolved rules, seeds, calendar, edits, schedule, permissions and versions. Compare the common prefix up to the edit. Stop on unexpected divergence at the first differing tick, show authorized evidence and keep both records. After the intended change, trace the first changed transaction and downstream effects. A sibling has its own clock and can continue past the reference horizon.

### Save, recover and reuse

**Save** names the kind, branch, date and destination. Pause at a consistent boundary. Stage, validate and publish atomically to a new location. Mark success only after verification. Preserve the prior copy on failure. Restore pending approvals, actor decisions, work, occupancy, construction, cargo, contracts, payments, water changes, memories, knowledge and scheduled events. Reopen paused with the actual recovered date and any lost interval.

Keep the physical survey, clean playable present, separate no-player reference and private branches distinct in Library. A single-save challenge can restrict restores within that run. Explain limits before starting. Keep clean experimental copies separate. Treat JavaScript exports as legacy inputs with explicit format and unit checks. If unsupported, show why and leave the original untouched.

| Portable choice | Preview before writing or importing |
|---|---|
| Physical world | Survey identity, boundary, layers, units and permitted physical data. No population. |
| Natural world | Physical basis plus dated environmental history and natural state. |
| Civilized world | Dated society, settlements, economy, institutions and required dependencies. |
| Playable world | Clean present, starting conditions and required role-specific material. |
| Scenario | Referenced world requirements, starting rules, permitted setup, restrictions and objectives. |

Private continuation uses **Save branch**. Keep it outside shareable packages. Exclude sibling branches, privileged reference, personal notes and diagnostics. Apply disclosure rules to summaries, thumbnails and player exports, including hidden resources. Show required content, versions, size, affected dates, available hardware measurements, conflicts and destination before a local import. Check integrity and compatibility in isolation, then open the verified copy. Never patch the source in place.

## Resident play and evidence

**Start.** Offer only permitted household roles, age bands and previous occupations. Compare difficulty by available information, travel costs, reserves, rival activity and recovery choices. Begin with a visible local clue before combining regional evidence and conflicting accounts. The initial investigation targets a 20–40 minute session.

**Character and inventory.** Show one resident, occupation, strength, dexterity, endurance, reasoning, social aptitude and optional affinity with the applicable training rules. Link relationships to known trust, promises, kin and standing. Group stock by quantity or unique identity. Inspect owner, custodian, location, condition, origin, wear and transfer history where known. Repair, gifts, theft, salvage, trade and destruction leave appropriate evidence.

**Travel.** Quote route, time, burden and known hazards before departure. A clear 5 km at 4 km/h takes 75 game minutes before modifiers. Trial capacity is 10 kg + 0.2 kg per strength point. Above 80% show the quarter reduction in walking speed. Over capacity offer help, transport or multiple trips. Allow interruption of travel and waiting at a valid boundary. Charge elapsed effort once. Reading pauses time. In active play the trial pace is ten game minutes per real minute.

**Conversation and disputes.** Show speaker, language, reason for disclosure if known and a record of the exchange. Offline clues must be sufficient. Pay, negotiate, refuse, flee or attempt an abstract contest. Preview known stakes and time. The creator audit can break down the trial score into relevant skill, supporting witnesses at +5 each capped at +15, recognized claim +10 and fatigue deduction from 0 to 20. The higher score settles the immediate dispute. Preserve possession on a tie and charge both parties time. Report injury, debt, exclusion or detention as applicable. Never reveal private rival scores.

**Claims.** Unknown → heard → investigated → resolved, contradicted or lost. Suppress unknown leads from the list. Track when each claim was learned, when it concerned, how it travelled and whether sources are independent. Copied testimony counts once. A new independent clue can reopen a lead. A competitor can act first and a destroyed object can still leave an explanation. Show a named funded party for a promised reward, or discovery as the outcome. No automatic quest arrow.

**End states.** Report scenario date, success or failure against stated conditions. The investigation requires both recovering the object and explaining the changed delivery. Death closes the resident run by default. Offer only allowed spectating, succession, restart or branching options with the new knowledge boundary. An empty settlement can still be investigated through remains. Open-ended history has no compulsory final era.

## HUD & Diegetic UI

The atlas, clock, ledgers, review and prompts are non-diegetic. The physical river, worn track, altered entrance, shop stock and surviving foundation belong to the world. A text description conveys the same observable change. A resident can read a document only when access, language and condition permit.

1. **Always visible** — role, world or place, branch when applicable, live date, pause or run status, active task and mode. During inspection keep both dates visible. A blocked action or required decision stays until resolved.
2. **At the point of action** — selected subject, verb, current binding, time, capacity and known risk. In creator views add scale, active layer, current scope and reason. Drop the prompt when the target leaves range. Retain its receipt.
3. **On request** — provenance, prior owners, traces, distributions and performance. Collapse idle hints or repeated minor notices into a retrievable list. Never hide a clue, caption, unresolved stop or focused item.

## Voice and Tone

Name the affected subject, say what changed and give the next useful action. Use exact units and dates. Distinguish a field report from inference. Choose verbs that reveal the cost of commitment.

| Situation | Example |
|---|---|
| Inheritance | “30 days from Birchbank. Reset to the regional value of 25 days.” |
| Uncertain travel | “The map shows a gap here. Inspect the banks before planning a crossing.” |
| Assisted expiry | “No reply by day 8. The household declined the loan.” |
| History | “Viewing year 35. Your branch is paused in year 65.” |
| Missing evidence | “No receipt survives. The shopkeeper remembers a delivery.” |
| Interrupted write | “This copy is incomplete. Open the verified save from year 60.” |

## Component Patterns

Each name matches [DESIGN.md](DESIGN.md#components). Use its theme tokens for every instance.

| Component | Behavior |
|---|---|
| Shell | Keep context across scene swaps. Announce the new subject once and restore a valid focus anchor. Never expose a previous role's cached data. |
| Action | Activate once on release or keyboard confirmation. Block duplicate submissions. Explain unavailability in focusable text. |
| Map | Select a feature by pointer, coordinate or equivalent list row. Synchronize Inspector without advancing. Recenter within the survey or choose a new survey explicitly. |
| Legend | Give each layer a named key, date, units, resolution and uncertainties. Toggle overlays without losing selection. Include Relief, Plates, Bedrock, Rivers, Rainfall, Habitats, Resources, Sites & paths and History where available. |
| Inspector | Start with the selected fact and evidence date. Expand causes or related entities in place. Pin before following another link. |
| Ledger | Sort by typed value, filter and choose columns. Pin identity and units. Keep focus on the same record after refresh. Provide paging and a detail view for every row in {components.ledger}. |
| Trend | Scrub with arrows or type a date. Provide a data table, extremes and missing intervals. Changing a sample leaves the live clock untouched. |
| Field | Show value, unit, source, bounds and inline errors. Support exact entry beside any slider. Keep the last valid preview while editing. |
| Mode | In {components.mode} distinguish effective, requested and mixed. Moving focus previews a choice. Only reviewed activation changes who decides. |
| Review | Group changes by scope and time. Jump to each conflict and preserve other entries. Confirm one validated revision or return to editing. |
| Clock | Keep {components.clock} reachable during long jobs. Announce paused, advancing, stopping and stopped states only when they change. |
| Timeline | Navigate events and checkpoints by keyboard. Ask for a date where dragging is imprecise. Keep inspected and live cursors distinct. |
| Comparison | Pin A and B explicitly. Swap, synchronize, clear or open a source. Clear removes a reference from this view only. |
| Journal | Group claims by lead and source. Link to permitted evidence. Return to the previous claim after inspection. |
| Prompt | In {components.prompt} show current binding and subject. Cycle nearby eligible targets. Selection alone spends nothing. |
| Notice | Queue by urgency. Combine repeats with count and first and last date. Link to cause or recovery. Keep a history of dismissed messages. |
| Dialog | One decision at a time. Focus the safe choice, contain traversal, repeat scope and cost, return focus on close. Escape backs out of a draft. |

## State Patterns

All surfaces support an initial focus target, in-progress status, ready state and a recoverable exit. Ordinary use works offline. Never require a network connection to obtain a clue, validate a local save or resume.

| Surface | Cold, empty or pending | Blocked, stale or failed |
|---|---|---|
| Library, Transfer | Scan local headers. Empty library offers Create and Import. Show verification stage. | Unreadable, incompatible, denied or full disk → explain the specific failure and offer another source or destination. Keep originals. |
| Options | Load safe readable defaults before the first scene. Preview using a real label, quantity and focus ring. | Binding collision offers swap or cancel. Restore previous readable settings after an invalid display change. |
| Create, Rules | Show effective defaults, missing inputs and pending revision. Empty selection remains a valid survey case. | Jump to the first invalid field. Keep all entries and show conflicting scopes. A cancelled generation leaves the draft. |
| Atlas, Inspector | While sampling keep the previous view dated and read-only. Empty ground offers coordinates, layers and Save. | Mark gaps unknown. Failed detail loading keeps the parent view and offers retry. Denied knowledge leaves no suggestive placeholder. |
| Run, Control | Report phase, elapsed work, next checkpoint and pending count. Empty queue says who decides next. | If stale, revalidate. If a required actor or dependency disappears, stop that work and explain available remedies. |
| History, Compare, Tools | Offer a first pin, missing side, available interval or initial experiment. Show progress without changing the current run. | Mark inaccessible dates and incompatible bases. Keep partial results separate from verified comparisons. |
| Play, Journal | Start from permitted knowledge. With no leads, offer local observation. Keep a stable reading view during transitions. | If scenery is late use a simpler representation. If world data is missing, wait without charging time. Explain unavailable interactions using known facts only. |

**Recovery order.** Minor visual fault → simplify. Recoverable dependency → bounded retry with progress and cancel. Serious inconsistency → pause at the last consistent state. Critical integrity failure → stop writes, retain damaged evidence and offer a verified checkpoint. Explain work at risk and the last durable date before leaving. Never report a pending operation as saved.

## Interaction Primitives

Inspect and pin are independent of commit. Preview a proposed action, reserve through the simulation only when authorized, then report accepted, delayed, refused or completed. Confirm significant transactions, abandonment, irreversible costs, broad overrides and forks with a consequence-specific verb. Routine navigation and valid low-cost steps take a single action. No hold, double-click, precision drag or timed response is required.

## Input Schemes

| Context | Pointer | Keyboard equivalent |
|---|---|---|
| All surfaces | Select, focus, activate, Back | Tab and Shift+Tab traverse groups, arrows move within groups, Enter opens or confirms, Escape returns one level. |
| Atlas | Drag to pan, wheel to zoom, click to inspect, Shift-click to compare | Focus map, arrows move, Shift takes larger steps, +/− zoom. Enter opens detail. Pin via visible Compare action. Type coordinates or use the list. |
| Edit | Choose, brush, type, preview | Exact numeric and list entry, explicit Apply, Ctrl+Z undoes pending changes. Text editing owns its native shortcuts first. |
| Run and History | Clock, date field, event or scrubber | Space pauses or resumes outside text and focused controls. Use labelled step and speed actions or type the date. |
| Play | Select destination, highlighted person, object or doorway | [ASSUMPTION] WASD movement, Tab cycles targets in scene, E interacts, J opens Journal, I opens inventory. Escape pauses at scene root. |

All game actions including Tools, pause and comparison are remappable. Distinguish scene navigation from panel focus. Provide a visible way to leave the scene for keyboard navigation. Update key labels and localized prompts immediately after rebinding. Report conflicts within the active context, offer reset per action and retain a reachable exit. Keyboard and mouse are the PC baseline. No controller, touch or motion prerequisite.

## Accessibility Floor

- Reach every operation by keyboard alone, including a locked field's explanation, selecting a crossing, redirecting cargo and restoring a save. Provide skip links across dense groups. Keep {colors.focus} visible above sticky rows and at both scroll extremes.
- Supply names, roles, states, values, units and relationships in reading order. For custom drawing provide an equivalent structured list with coordinates, direction, distances, obstacles and actions. Announce the active row and sort direction. Batch live updates and allow pausing announcements. Verify assistive technology output in the client.
- Offer text scaling from 100% to 200%, density, increased contrast, patterned overlays and a persistent key. Preserve distinctions without hue. Pair audio with readable captions including source and known direction. Test a muted session through the sanctuary.
- Support reduced motion, instant camera changes, adjustable reading pace and pausing. Provide toggles or discrete steps for continuous actions. Keep decisions available without a real-time countdown. Avoid flashing and automatic camera jumps to alerts.
- Offer separate ambience, music and effects controls. Caption speech and important non-speech changes including water, footsteps, work, weather and the absence of expected sound. A caption reports what is perceptible, never a hidden cause.
- Localize full sentences and action names. Allow expansion, fallback glyphs and bidirectional text. Preserve the map's geographic orientation. Format quantities with {typography.numeric} and localized separators while keeping seeds and identifiers exact.

## Responsive & Platform

Use the effective widths in [Layout & Spacing](DESIGN.md#layout--spacing) after scaling. At 1280 px and above retain simultaneous map and Inspector. At 940–1279 stack compared views, keeping scale and selection linked. Below 940 use a single reading flow with previous and next subject controls. Keep the live date, inspection label and stop action accessible. Reflow rows into named groups or a keyboard-scrollable table with identity and units retained. Preserve focus through every change. Use {spacing.gutter} between independent panes.

## Game Feel & Juice

Acknowledge input immediately with focus or pressed state. While a job runs, show its stage. Change the world display only after a committed result. A route selection outlines the affected reach and names it in the list. A stopped crossing ends movement at the bank and reports time already spent. A quiet landing keeps its environmental evidence even when audio is muted. No shake, time dilation or haptic cue carries required information. Reduce decorative drawing before compromising input, captions or time integrity.

## Inspiration & Anti-patterns

Carry forward the atlas's map-to-inspector link, the economy's good → producer → shipment trail and Generations' resident search and paired histories. Make the distinction between census sample and live map explicit. A settings change that altered the prototype in place now has a preview and a protected parent where required. Use the brief's references for meaningful distance, deep history and object clues. Avoid omniscient quest markers, compulsory management for an ordinary resident and automatic restarts that hide an inhospitable world.

## Key Flows

[ASSUMPTION] The names and additional situations are illustrative. The stage names and success conditions follow the GDD.

### F1 · Lin saves an empty survey · E01

1. At first launch Lin opens Options from Library by keyboard. She enlarges text, reduces motion, remaps an action and checks the key without relying on colour.
2. In Create she tries Discovery. The summary keeps geography hidden. She chooses Selection for a separate survey, pins one unlocked field, checks inheritance, undoes the edit and generates with defaults.
3. In Atlas she opens seed 5062 from the list. Inspector shows 1,428 mm annual rain at the volcanic rift site and 296 mm at the sandy sedimentary basin site. She pins the two 400 × 200 km surveys at equal scale in Compare.
4. **Climax.** Lin explains a blocked crossing from local ground. She opens the separate isolated example, saves a physical survey and reopens it from Library. It has no people or constructed roads.
5. **Failure.** An apparent connection changes with planet resolution. Atlas marks it uncertain and offers a local check before Lin relies on it.

### F2 · Creator loop · Arun shapes a valley · E02–E04

1. In World builder, Arun copies Valley survey. He searches for a 1 km² plain with ore 5 ± 1 river km upstream. Inspector separates walking time from river distance.
2. He locks the plain, previews local regeneration and compares a hand-edited saddle. He checks the downstream floodplain and the first reach that fails his boat's clearance over three selected months.
3. In Run he compares 0, 50 and 500 natural years with matched weather over shared years. He follows a dry landing back to a channel shift in History.
4. **Climax.** Using Two banks on the saved geography, he pins one potter in Rules and samples the remaining households. The census reconciles prehistory with foragers arriving in human year 21 and farmers in year 26.
5. **Failure.** A ridge divides the catchments. Arun reviews alternative sites or discards the edit. The locked plain stays intact.

### F3 · Mara takes over a shipment · E05, E07

1. In Control, Mara finds an ore shipment travelling under Automatic. She switches its routing task to Policy, sets a maximum detour cost and leaves other trade delegated.
2. A ford closes as the carrier arrives. The crossing stops before entry. Mara switches to Assisted. The proposal compares waiting with a longer route, including food, wages and time already spent.
3. She declines the proposal, takes Direct control and selects a viable crossing. Inspector shows the existing cargo, custodian, reservation and remaining obligations before she commits.
4. **Climax.** After saving and reopening, she hands routing back to Automatic. The receipt identifies the same shipment. History later shows one delivery and one payment.
5. **Failure.** If the alternative closes before acceptance, Control explains the changed condition and refreshes the choices. The carrier keeps the load.

### F4 · Creator loop · Arun investigates a closed school · E05–E07

1. Run stops on a food shortage. Arun pins the last funded teaching month and the first missed lesson in History.
2. From the school he follows the teacher's upkeep to household stocks, a delayed grain cargo and a shallow reach downstream of an irrigation diversion. He checks which apprentices still know the glaze and who can read the surviving recipe.
3. He forks at the earliest affected point, changes only the diversion schedule in Rules and runs to the same date with matched inputs.
4. **Climax.** Compare connects farm yield, passage days, grain received and lessons funded. Arun checks whether a later jar came from a trained maker, old stock or an import. He saves and reopens both histories from Library.
5. **Failure.** A missing teaching record leaves a gap. Arun records the uncertainty and looks for independent evidence before attributing the craft's loss.

### F5 · Resident loop · Suri follows the relic · E07–E08

1. **Present.** Suri opens Play at dawn on day 1. The test begins with one relic in an abandoned sanctuary and a finder who intends to visit on day 3 and sell it to a trader. The UI reveals those facts only as Suri learns them.
2. She hears a claim, examines a ledger and visits a surviving foundation. Journal keeps the two clues distinct and dates the testimony. She pauses to read, checks travel time and follows the old access route.
3. **Observe.** She lets the finder attempt the journey. She asks the trader about the delivery and inspects the shop's stock.
4. **Climax.** Suri can explain where the single relic came from and how it reached the shop. She identifies a route to try on her next visit.
5. **Failure.** A repeated rumour points to the same witness. Journal leaves the claim open for another source.

### F6 · Resident loop · Suri changes the delivery · E08

1. **Intervene.** Suri restarts from the clean present. She checks her day-1 inventory and fresh Journal, then follows the route she remembers without a quest arrow.
2. She reaches the chamber first and takes the relic. The finder can still travel and must respond to the empty chamber.
3. **Climax.** The shop receives nothing from that finder. Suri can explain the missed delivery. Any later sale she makes has its own transaction.
4. **Compare.** After the run Suri sees only permitted evidence. A creator verifies custody across both histories and checks that the unrelated day-4 weather event in another watershed still occurred. Repeat with a signed trade seal when magic is off.
5. **Failure.** If the finder wins the race, Suri can investigate the sale, retain this branch and try again from the clean present.

### F7 · Lin reuses land and resumes a long experiment · E09

1. In Transfer, Lin previews a land-only export. She imports it locally for the RPG and a settlement scenario with magic off. Compare shows matching initial physical facts and separate populations.
2. In Tools she prepares matched trials. She keeps three-seed scale measurements separate from the ten-seed balance comparison at years 25, 100 and 300.
3. She starts Long history in Run with a target date and validation stops. An interruption occurs while a shipment is travelling.
4. **Climax.** Lin opens the last verified checkpoint from Library, checks the cargo and resumes. Compare shows one delivery against the uninterrupted trial. Empty histories remain in the results.
5. **Failure.** Transfer lists missing content or incompatible rules before import. A damaged checkpoint offers an earlier verified copy with the lost interval shown. Original files remain available.

## Acceptance and handoff

### Readiness journeys

These checks extend the named flows. Requirement numbers refer to the existing report. A flow maps to a requirement when it provides a place to exercise that rule. Simulation correctness and accessibility still require independent evidence.

| Journey | Reproducible observation |
|---|---|
| Start immediately or specify one value | F1. Generate in one action. Repeat with a single inherited field pinned. Preview, undo, reset, reopen and verify the resolved value, lock and source by keyboard. |
| Inspect and save an isolated survey | F1. Seed 5062, setting 0. Accept empty land. Save and verify on a second PC. Interrupt a second write. Earlier files remain byte-identical. The legacy preparation CLI's refusal to write this case is an open gap. |
| Compare or change geography | F1–F2. Return to the same coordinates through two zoom paths, including seams and poles. Compare local links 6021 → 6421 (33 minutes) and 14537 → 14538 (blocked) as separate samples. Keep the disputed 720/1,440 planet connection unresolved until locally checked. Compare a valley diversion against baseline. |
| Run, intervene and resume | F3–F4. Repeat identical unattended harvest and shipment runs without prompts. Apply the 30-day reserve and explain a changed or refused sale. Test a debt request under each expiry policy with a reload while pending. Redirect cargo, reload and hand back. Confirm one owner, one disposition, no duplicate payment, stale order rejected and parent untouched. |
| Investigate without privileged information | F5–F6. Walk home → working shop → old landing. Explain sanctuary use and collapse. Check testimony, receipts and dated traces. Try denied actions and inspect search, labels, tooltips, assistive output, exports and comparison for leaks. A creator fork leaves siblings intact. |
| Access the interface and measure response | F1, F3, F5, F7. Repeat with keyboard only, 200% type, narrow reflow, no colour, muted audio and reduced motion. Change worker count and visual settings offline. Compare committed outcomes for identical inputs. |

### Coverage index

| Flow | Functional requirements | Quality requirements |
|---|---|---|
| F1 | FR4–9, FR17, FR45–47, FR57–59 | NFR1–2, NFR6–7 |
| F2 | FR2, FR9–23, FR26–29, FR42, FR57 | NFR2–4 |
| F3 | FR24, FR30–31, FR34–37, FR46, FR55 | NFR3–5 |
| F4 | FR2, FR22–25, FR30–43, FR45, FR55 | NFR3–5, NFR11 |
| F5 | FR1–3, FR25, FR48–54, FR56–59 | NFR5–6, NFR8, NFR12 |
| F6 | FR1–3, FR41, FR44, FR48–56 | NFR3, NFR5, NFR12 |
| F7 | FR1, FR8–9, FR17, FR42–47, FR55 | NFR1–5, NFR9–11 |

### Measurement targets

These are unmeasured targets. Start with an eight-core Windows PC, 32 GB RAM and SSD. Record actual CPU, graphics, memory, build, preset and settings. Time generation, transfer, import and resumed play separately.

- **Authoring and play.** Five cold valley surveys, median under 30 seconds. After load, 100 field previews, 95th percentile at most 250 ms. At 1080p target 60 frames/s with 95th percentile frame time at most 16.7 ms across ten minutes of movement, interaction and a district crossing.
- **Scale and recovery.** Compare 28,000 and 240,000 km² at matched density for three seeds. Track population, elapsed time per decade, peak memory and save growth. Long history trial budget is 24 GB peak and 72 hours. Checkpoint at least every five simulated years or 15 real minutes, whichever comes first, and on manual pause. Interrupt three times. Restore the smaller country to inspection within 60 seconds.
- **Balance.** In Tools vary one parameter with ten matched weather and founder seeds. Include empty runs at years 25, 100 and 300. Compare hunger, mortality, migration, wealth concentration, specialist shares, trade reliance, habitat loss, surviving methods and compute time. Keep mastery bands and insufficient samples visible.
- **Comprehension.** Record crossing and supplier explanations separately. Target at least four of five correct for each. In a second group, at least three of five must recover the object without a quest arrow and explain the missed delivery. Record attempts, failures, first-clue time, unsuccessful approaches and alternative explanations.
