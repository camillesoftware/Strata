# Strata · Design notes for later work

## World and history

The current territory survey covers 400 × 200 km. Inside it, the country simulation targets roughly 28,000 km². Keep that as a smaller test case. The larger goal is a UK-sized playable map. Preserve a quick development run alongside longer, resumable local generation.

### One valley inside a large map

Three tools serve different intentions. Search finds an existing match and leaves the world unchanged. Local regeneration lets the creator choose a location and ask the generator to fit the requested features together. Direct editing lets the creator shape terrain by hand. After either edit the generator should recalculate affected physical systems, including downstream effects outside the selection.

In World builder, a creator can request a flat area and a mineral deposit roughly 5 km away, upstream on the same river. The generator should account for the surrounding rock, elevation, water supply and soil. A deposit can exist before anyone discovers it. Opening a mine, moving metal, feeding workers and founding a city each require separate decisions and resources.

Proposed comparison · Save this valley once and simulate different histories on it. If one grows into a city and another remains empty, trace the difference to settlement, food supplies, demand or transport. Either outcome is valid. No particular outcome needs to appear in a sample run.

Start different histories from the same saved landscape while varying weather, population traits, magical conditions or introduced events. Each history keeps its own later landscape changes. Save the playable present separately from the future simulated without the player. Residents and records know only what they could have learned by the current date.

### Independent scenario choices

Resource distribution, agricultural potential and magical conditions can be combined freely. A fertile, metal-rich region can exist with or without magic. The simulation must still explain a food surplus through production, consumption, spoilage and trade.

- **No magic.** Settlements, livelihoods, learning and political change must function with no magical creatures, abilities or relics.
- **Constant source.** A source supplies magic at a steady rate. Access, demand and control may still change over time.
- **Variable supply.** Creators can combine natural decline, habitat change and human exploitation. For a decline experiment, specify when it starts, how fast it proceeds and what population can remain. Scarcity and mortal lifetimes can then bring an age of powerful wizards to an end.

### Discovery, transmission and loss

Physical prerequisites determine whether a method can work. Individuals need knowledge, time and materials to attempt it. A discovery can spread through practice and teaching or emerge independently elsewhere. A community can lose the skill while retaining finished objects and records.

Distinguish a potter who knows a technique but lacks fuel from a village with a stocked kiln and nobody who knows the technique. The first can resume production when fuel arrives. The second needs teaching, reconstruction from evidence or independent discovery. The rules for learning from incomplete records remain open.

## What the world should remember

### Follow the water

Rivers change during a world's history. Depth, current and seasonal flow determine when travellers can ford a channel and when a loaded boat can pass. Floods, erosion and sediment deposits can shift the channel over time. Dams and irrigation works can alter these conditions downstream. An old landing beside a dry channel can help a player understand why a trading route moved.

The creator wants a small stream to be useful for navigation. A traveller can search downstream toward a confluence or coast, with a real possibility of encountering no one. The water cycle also helps explain where soils accumulate or wash away. Exposed rock cannot support an ordinary field. Water alone cannot turn a cliff into farmland.

### Before the first settlers

The creator controls the duration of natural history, initial biodiversity, climate variation and natural disasters. When a scenario includes magical creatures, their initial abundance is a separate choice. Local populations can change through migration, reproduction and habitat loss. A quick preset for testing and a longer preset for detailed worlds are proposed.

### Follow the forest

Climate, soil and water constrain vegetation. Plants compete and regrow. Fire, logging and farming change which species can thrive. Abandoned fields may pass through grassland and scrub before woodland returns. Soil exhaustion can delay recovery.

Animals reproduce, compete, migrate and prey on one another. Hunters draw from those populations. A fall in local game could reflect hunting pressure, seasonal migration or loss of habitat. The simulation should preserve enough evidence to tell those causes apart.

### Follow the goods

In the creator's example, steep mountain terrain offers little farmland. Where the local rock contains workable ore, a mining community could obtain food from a valley in exchange for metal. The valley's tools should have an origin. If the trade stopped years ago, old tools and a worn road could still tell the story.

The food constraint applies across a trading network. A mining settlement can support specialists through imported grain only if someone grew it, spared it and delivered it. Families can share work and resources. Schools and guilds need instructors, materials and enough food to support people while they train.

### Later history

Settlers build homes and their journeys establish paths that may outlive the settlement. Crop suitability and trade affect how many people can afford specialist training. Magical power can diminish as creatures grow scarce and powerful people die. Artifacts, ruins and surviving accounts may reveal why a place changed.

## Founders and institutions

An arrival can be an individual, a convoy of households or a population already established at the chosen start. Each group has its own date, source region, language, household ties, tools, stock, work experience and institutions. Founders bring knowledge through identified people or records. A catalogue of traditions alone cannot operate a kiln. An established town needs homes, food and a history of the plots and roads visible on arrival.

Compare two identical expeditions. Give one a practising potter and the other a written recipe in a language nobody there reads. Only the first can immediately demonstrate the process if clay, time and fuel are available. Allow either expedition to lose the craft or acquire it independently later.

## Candidate playtest from the creator's handoff

One valley, one shop, one relic, two runs. First learn how the relic reaches the shop. Restart at the same date and recover it before the original finder. The shop's inventory, the finder's actions and the evidence left behind should agree. This experiment remains a proposal.

The initial playable view is intended to be top-down 2D. Keep the simulation independent of presentation. Engine choice remains open.

## Design references to discuss

- [Dwarf Fortress](https://www.bay12games.com/dwarves/features.html) gives civilizations centuries of generated history. For Strata, the question is which events leave traces an ordinary resident can recognize.
- [Caves of Qud](https://cavesofqud.com/) gives players historical clues through objects and books. For Strata, the test is whether a clue can guide a different decision on a return visit.
