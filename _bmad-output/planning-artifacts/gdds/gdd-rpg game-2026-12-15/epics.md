# Strata · Development epics

These are planned outcomes. Check the prototype before replacing working behaviour. Each exit check requires the settings, seed, observations and any failed cases. A later epic can be explored early without declaring an earlier one complete.

## E01 · Generate and save land

**Value.** A world builder can select and preserve conditions for another game. Start with the existing [two-territory baseline](../../world-generation.md).

- **01.1** Generate several continents, pick a region and inspect geological variety, altitude, water, soil, habitats and resources. Show the scale and whether a crossing is certain.
- **01.2** Choose Discovery, Selection or World builder. Save the physical survey before adding people. Reopen it and compare its identity, positions, elevations, rock, water and candidate routes.
- **01.3** Inspect the disputed crossing at two resolutions. Trace one confirmed crossing and one blocked route on local terrain. Recentring proposes a new survey without mutating the old one.

**Exit.** Reproduce both example territories from seed 5062. Count no constructed roads or people in either. An isolated region can still be saved as physical land. If the current preparation tool refuses an uninhabitable start, record that as a gap. Measure initial timing and memory at both country sizes. Save and reload one UK-sized physical world. Trace drainage, geological boundaries and crossings across adjacent survey edges. The smaller baseline alone cannot close E01.

## E02 · Shape a working valley

**Depends on E01.** A creator can ask for a place and see why it works.

- **02.1** Search for a 1 km² plain, ore 5 ± 1 river km upstream and a landing. Keep the source unchanged. Show a failed match when a ridge separates two nearby sites.
- **02.2** Lock the plain, regenerate a compatible watershed and compare against a separate hand-edited saddle. Preview downstream effects and undo each change.
- **02.3** Require 0.7 m minimum water depth along the route for three chosen months. Repeat with a full year. Report current, obstructions and dates separately.

**Exit.** Save and reload both accepted variants. Reconcile water entering, stored and leaving each catchment. No locked fact changes without an explicit override. A failed request offers an explanation and alternatives.

## E03 · Run natural history

**Depends on E02.** A creator can compare states before human arrival.

- **03.1** Start with identical geography and species. Compare 0, 50 and 500 years of natural history under the same overlapping weather. Track water, sediment, forest age, prey and predators.
- **03.2** Introduce a wildfire in a copy. Trace habitat loss, movement and recovery. In a second fixture mark a suitable landing site on the survey. Follow erosion and deposition until the river changes course and leaves the marked site dry. Check the former bank remains legible. Repeat a season with lower rainfall. Distinguish migration from mortality.
- **03.3** Save the pre-settlement state. Carry soil exhaustion, living populations, changed channels and remaining resources forward without resetting them on arrival.

**Exit.** Explain a changed landing and a recovering patch of woodland from dated events in controlled fixtures. No human activity precedes the earliest human presence. Equal inputs reproduce the same natural history.

## E04 · Introduce populations

**Depends on E03.** Different cultures can meet at different stages of development.

- **04.1** Run Two banks with a coastal community, foragers and later farmers. Compare a sampled roster with a fully specified set of families, ages, skills, supplies, languages and institutions.
- **04.2** Make one group move from another inhabited region. Reconcile departures, births, deaths, cargo and arrivals across both regions. Test a missed migration when a crossing closes.
- **04.3** Compare a port with simulated prehistory against a declared existing port. Label assumed prior facts. Place households and functional plots before traffic produces roads.

**Exit.** Explain every resident's origin, home or current journey and claim to starting possessions. Each known biological parent must have been born before the child and meet the chosen age constraints at conception. Record uncertain parentage as unknown. Reject contradictory dates and double residence. Empty starts, migration failure and extinction are legitimate.

## E05 · Sustain settlements and trade

**Depends on E04.** A player can infer trade and food security from a settlement.

- **05.1** Compare a rocky slope, floodplain and dry pasture with the same workforce. Follow crops, grazing, timber, hunting, plot ownership, tools and household consumption through seasonal changes.
- **05.2** Deliver ore to a plain and return with food. In a fork, divert river water for irrigation. Measure water reaching farms and downstream users, harvest, days of passage, wages, delayed cargo, losses and alternative routes.
- **05.3** Inspect a farmstead, street village and port. Follow deliveries to a real door, watch a path gain traffic, then inspect remains after a workshop closes. Check salvage against material stocks.
- **05.4** Compare hunting alone, clearing alone, both and neither under matched weather. Stop both activities and trace timber stocks, soil fertility and vegetation recovery. Explain population change through deaths, births and migration. Ask players to identify an old field from the evidence left behind.
- **05.5** Hide settlement markers. Ask players to follow a stream and predict habitation before revealing the settlement history. Include an empty valley and record what made a prediction reasonable even when it proved wrong.

**Exit.** Close twelve monthly balances for each settlement and all cargo in transit. No crop grows on bare rock. A stranded load never reaches two markets. Explain the food source of a full-time specialist.

## E06 · Transmit knowledge and power

**Depends on E05.** Individuals and institutions can preserve or lose a craft, status or power.

- **06.1** Give two arriving groups the same clay, fuel and workspace. Send a practitioner with one and only an unreadable recipe with the other. Separately, compare an apprentice, a surviving recipe and an untaught village after a potter dies. Follow translation, trials, imports or independent discovery. Record unsuccessful experiments too.
- **06.2** Vary accessible ore and agricultural potential independently. Compare surplus, teaching places, student time, repeatable discoveries and loss of methods across ten seeds. Measure mastery by settlement size.
- **06.3** Run magic off, constant and variable. Compare local access, patronage, training and succession. Introduce a source, a medicinal plant or a demographic shock in separate branches.
- **06.4** Follow one family funding a school or guild, and a contested succession where alliances or a broken supply chain change influence. Trace a relic from creation to storage and later abandonment.

**Exit.** Find a living maker or an explained import for a newly sold glazed jar. A no-magic society must be able to run every ordinary livelihood. No universal collapse, discovery, spellcaster or ruler is required.

## E07 · Preserve evidence and futures

**Depends on E06.** The player can trust evidence across independent histories.

- **07.1** Freeze a playable present with an unfinished shipment, a tenancy, a dispute, a changed stream and a pending trip. Compute a no-player future on a separate copy.
- **07.2** Inspect a ledger, rumour, damaged record, building alteration and conflicting testimony. Confirm each source has a causal history. A destroyed record can leave a gap. Verify that the sanctuary's original rooms, doors, storage and access routes supported its documented use. Match each obstructed route to a dated alteration or collapse.
- **07.3** Restart twice without intervening. Compare outcomes through the horizon, then run one copy beyond it. Interrupt and resume during transit.

**Exit.** No future fact appears in present evidence, map or NPC knowledge. Inspection and time compression leave results unchanged. One shipment is credited once. A changed branch leaves all sibling snapshots intact.

## E08 · Play two lives

**Depends on E07.** The player uses acquired knowledge to change an event.

- **08.1** Explore one walkable district, a shop and a sanctuary. Find two independent clues. Observe the day-3 attempt and eventual sale without intervention.
- **08.2** Restart, reach the relic first and observe the finder's response. Inspect the shop, the resident's holdings and the unrelated day-4 event. Repeat with the mundane trade seal.
- **08.3** Try observation, trade and interference under the same travel, carrying, money and evidence rules. Run the five-person comprehension and replay tests defined in the GDD.

**Exit.** One original object exists with consistent custody and the changed delivery is explainable. The independent event still occurs. The second playthrough can start clean and contains no invisible advancement from the first.

## E09 · Scale and reuse the world

**Depends on E08 for final acceptance.** A creator can use the world in different games and leave long generation running locally.

- **09.1** Use the same saved physical land for the RPG and a settlement management scenario without magic. Verify matching initial physical facts, separate populations and no compulsory RPG content.
- **09.2** Compare full and distant activity over shared distances. Open and close the view during a journey. A traveller appears exactly once with the right elapsed time and cargo.
- **09.3** Measure three seeds at both target scales, checkpoint recovery, performance and disk use. Save a custom preset and reopen it offline. Report missing content or a rule version mismatch before loading.
- **09.4** Run the distinct ten-seed long-history balance comparison at years 25, 100 and 300. Compare population, mastery, commerce, ecological pressure and knowledge retention. Include empty outcomes and investigate repeated failures.

**Exit.** Meet the stated GDD targets or document the measured shortfall and keep the milestone open. A fast or reduced-detail approximation must be identified in the scenario. No silent changes to world rules are permitted.
