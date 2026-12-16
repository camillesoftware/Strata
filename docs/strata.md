# Strata · Game Designer handoff

The creator is building a world simulator for reuse across games and modes. The first intended game is a fantasy PC RPG where a person can live an ordinary life, learn what happened here and use that knowledge in a second playthrough to change what happens next.

## Current priority

The creator has delegated remaining design decisions. Prefer the most configurable coherent option and deep interacting systems. Choose editable defaults, preserve existing saves and document reasons. Proceed without routine multiple-choice prompts. Presets let a creator specify a few constraints or a complete scenario.

Use the [Game Design Document](<../_bmad-output/planning-artifacts/gdds/gdd-rpg game-2026-12-15/gdd.md>) for design intent and [development epics](<../_bmad-output/planning-artifacts/gdds/gdd-rpg game-2026-12-15/epics.md>) for the sequence and acceptance checks. These describe target behaviour. Start with E01, a reusable physical map. No in-game event, society or magical era is guaranteed.

World builder offers three planned tools for local geography. Search preserves the terrain. Local regeneration and direct editing recalculate the physical consequences, including downstream changes.

Dynamic rivers are part of the design. Seasonal flow, flooding, erosion, sediment and human interventions can change river courses, crossings and trade during history. Keep each timeline's changes separate from its original terrain.

Dynamic ecosystems include competition, predation, reproduction, migration, wildfire, forest succession and soil depletion. Hunting and land use change future food supplies.

Before settlement the creator can configure the duration of natural history, initial biodiversity, climate variation and natural disasters. Magic is optional. A constant source and combinations of natural decline, environmental change and exploitation are scenario choices. An age of magic ending is one test case. Never assume a universal decline or a fixed order of eras. Material conditions can vary independently. Metal and food surplus may give people the means to pursue science.

The creator chose automatic discovery, territory selection before history and advanced world building. Settlement is emergent. Following a stream may reveal habitation or uninterrupted wilderness. The generator should support local requests, such as an ore deposit roughly 5 km upstream from a plain, while the simulation determines whether a city develops. See the [game brief](<../_bmad-output/planning-artifacts/briefs/brief-rpg game-2026-12-15/brief.md>) for the vision.

Use the existing JavaScript prototype as evidence. Keep graphics independent of world facts. The game engine is open. The initial playable view is intended to be top-down 2D.

Generate a planet with multiple distinct continents. Zoom into regional geology, then territory-scale drainage, erosion, climate, soils and resources. Use geological variety where it changes play. Aim for a UK-sized playable map. The prototype's roughly 28,000 km² country remains a smaller test case. Separate selection of the land from running history.

## Later work

The creator chose hybrid technology development. Physical prerequisites constrain what is possible. Individuals discover, practise and teach methods. Knowledge can spread, disappear locally or arise independently elsewhere. Configure each founding group's origin, date, households, social structures, knowledge, practitioners and material resources. Established societies can coexist with new arrivals and mobile groups.

The same physical world can support different weather, people, histories and configurable events. Local generation can take hours or days, with a quick test path and restartable saves. Preserve a clean playable present, a separate no-player reference future and independent playthroughs. Future knowledge must stay out of present-day evidence.

Settlers build homes before traffic establishes durable roads. Land limits crops and surplus. Surplus and trade pay for uncommon specialists. Declining creature supply and mortal lifetimes can end an age of exceptional magic. Ruins and artifacts should retain evidence of earlier use.

## Where to look

- Start with README.md, HISTORY_INPUT.md, index.html, survey.js and prepare.js for physical generation.
- CAMPAIGN.md, REALMS.md, SETTLEMENTS.md and FARMING.md cover existing downstream experiments. Preserve existing saves.
- Use the Game Designer's WG menu entry to resume the world-generation plan. Subsequent user decisions take precedence over this handoff.
