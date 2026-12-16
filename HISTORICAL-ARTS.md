# Strata · How the past survives

**Feasibility study · 15 December 2026** · [Open the offline workshop atlas](memory-atlas.html)

A toll clerk writes that six sacks were paid for under a split willow. A painting shows three sacks above a boat’s rim and a tower flying the guild flag. A chipped landing stone shows a similar tower. **Did the grain arrive?** A player can identify the likely collection point and a place to search next. None of these objects proves delivery. A receipt from the far bank would change that conclusion.

Build the first release around this sort of question. Give people reasons to record an event, give each account a physical home and let the player work out which sources agree. Start with registers and one illustrated page. Use the same visual vocabulary for painted panels and shallow reliefs. Reserve freestanding sculpture for subjects with a recognizable silhouette at map scale.

## What the study demonstrates

The [atlas](memory-atlas.html) is an independent, fictional comparison of one event in year 112. It uses authored passages and original vector drawings. The 27 combinations of three places, three making dates and three media are alternative commissions. They do not represent 27 independent surviving witnesses. Nothing is read from a save.

1. In year 116 compare Willow Ford and High Mill. The same school supplies their rounded frames, paired leaves and looping waves. Salt Quay uses a pointed frame, diamond cuts and stepped waves.
2. Pin a Willow Ford painting. Select year 158. An apprentice has brought a quay pattern book upriver. Only the border changes. High Mill still uses the older pattern. The pinned work retains its original appearance.
3. Select year 212. The mixed workshop still teaches the old river curves. The other workshops now use richer borders, each preserving its own shapes. Switch to stone. Even without the pigment, the frame and motifs give clues to the maker.
4. Read each account. The clerk’s words persist in a later copy. The patron added a tower to the painting. A separate song inspired the carving. The tower links two traditions, and either could have used it as a symbol.

This establishes a way to hold a style together and vary it selectively. The dates, transfers, damage and accounts are scripted for comparison. Whether players can *learn* the visual cues without labels requires a separate playtest.

## What already exists

| Existing evidence | Reuse | Missing work |
| --- | --- | --- |
| [Local archives](ARCHIVE.md) and [prototype](archive.js) | Resident writers, material access, finite shelves, loss and shipment copies | The JavaScript event index is local to its history. Map it to stable source references before native use. The prototype permits one generation of copying. |
| [Native dated claims](src/Strata.Simulation/Branches/Evidence.cs) and [branches](BRANCHES.md) | Different access by role and day, a damaged register, duplicated courier report with a shared origin and a signed receipt | The sanctuary is a small fixture. A book needs durable passages spanning many dates and sources. Its surviving contents must remain usable when the author log is omitted from a player package. |
| [Workshop trial](TEACHING.md) and [craft state](src/Strata.Simulation/Teaching/Workshop.cs) | Apprentice, teacher, patron, language, failed translation, resources and object custody | Introduce pattern learning, commissions, copying and restoration. A pottery recipe cannot by itself teach an artistic tradition. |
| [Building study](MEDIEVAL-BUILDINGS.md#reading-age) and [resident journal](LIVES.md) | Distinguish old fabric from later repairs, and evidence date from discovery date | Add shelf, wall, plinth and reused stone as addressable locations. Record each move or covered surface. |
| [Native district drawing](clients/godot/BankArt.cs) | Existing precedent for a small local drawing vocabulary | A dedicated art renderer must take only visible features. Keep the study’s HTML independent of the native runtime. |

The [architecture](_bmad-output/game-architecture.md) and [project rules](_bmad-output/project-context.md) place simulation state in C# and presentation in Godot. The native trial clocks are separate. Link their dates through an explicit world-calendar mapping before combining a founder year with a market day or workshop month.

## How a player would investigate from the world map

**Select a place → Surviving traces → Inspect → Compare → Journal.** No walking is required. A map mark can stand for a council shelf, an exposed stone, a painted hall, a foundation, a family heirloom or a known song. At regional zoom cluster publicly known traces by place. At settlement zoom attach them to a room or exterior face. Give the list exactly the same reach as the map. Reading and pinning pause the clock.

- **First view.** Show visible material, subject, apparent damage, known holder and the source of any date. A prominent flag can be recognized without reading its inscription. Unknown writing stays unreadable until translated. A trained reader can offer an estimate and explain which features it rests on.
- **Inspect.** Separate what the player sees, what the account claims and what the player infers. Provide a plain-language description with the same omissions as the image. Include keyboard navigation, scalable type, pattern labels, high contrast and a text equivalent to every significant visual difference.
- **Compare.** Pin a detail across towns or dates. Align the depicted date, making date, repair or copy date and discovery date. Offer a translucent historical location on the current map only when supported. Show a reach of river for an uncertain site. A later painting must never reveal an exact lost entrance from the simulation.
- **Follow up.** Look for an independent account, inspect a dated lintel, seek a translator, or search for the far bank receipt. On losing the original, a previously learned journal entry remains dated. A different resident starts from their own evidence.
- **Creator view.** A separate, clearly labelled view can compare actual events to commissions, losses, transmission routes and reasons for non-production. It can show styles active when works were made or the objects surviving at a selected date. Those two maps can differ dramatically.

### Which traces are worth generating?

| Form | A question it can answer | What can mislead | Cost and scope |
| --- | --- | --- | --- |
| Toll roll, letter, rent book | Who paid, witnessed or occupied a place? | Missing leaf, copying error, wrong calendar | First. Small structured entries and deterministic prose |
| Chronicle, biography, song | Which version did a community preserve? | Patron, compression, translation, shared source | Group entries by author and purpose. Songs reach places without scribes |
| Seal, coin, pot mark, boundary stone | How far did a symbol or institution travel? | Reuse or trade long after its maker died | Reuse one small mark in many materials |
| Illustrated page, wall painting, tapestry | What did people think a person or place looked like? | Symbolic scale, fashionable clothing, patron’s emblem | Modular scenes with a bounded vocabulary |
| Carved relief, effigy, statue | Whom did a public space commemorate? | Replacement inscription, moved pedestal, missing colour | Begin with a relief. Add a few front and side silhouettes for freestanding pieces |
| Blocked door, flood line, reused beam | What changed even when nobody wrote? | Rebuilding or a later flood | Use dated building changes and inspectable layers |

### Historical precedents

The Met’s [account of artists’ model books](https://blog.metmuseum.org/penandparchment/drawings-and-the-artistic-process/) describes reusable examples of figures, letters and ornament. In Strata a model book can be a valuable physical object that transmits one motif to a new workshop. The Getty’s [medieval scriptorium](https://www.getty.edu/art/exhibitions/scriptorium/index.html) distinguishes scribes and illuminators. That supports giving words and images different makers and sources. The Met’s [study of painted sculpture](https://www.metmuseum.org/essays/late-medieval-german-sculpture-polychromy-and-monochromy) describes carving and painting as separable work. Track pigment, inscription and support separately so a repaint or loss reveals layers. These are design precedents for fictional societies. The timing of changes in the atlas is invented.

## Keeping art coherent over centuries

**Let workshops remember how to make things.** Each workshop inherits an explicit, dated set of designs. Its apprentices share a family resemblance across media. A settlement can host several schools. An imported painting carries the style of its maker, even after the border moves twice.

| Layer | Keep stable | Allow to change |
| --- | --- | --- |
| Subject | Recognizable attributes available to this maker, such as a forked roof, a seal with three cuts or a bent prow | Pose, omitted details, symbolic scale, period dress and what the artist actually knew |
| Tradition | Figure proportions, face conventions, viewpoint, water and tree forms, border geometry, script family, allowed pigments | A documented teaching, migration, restoration, imported pattern or new material can introduce a trait |
| Workshop | Selection of patterns, line thickness, tools, usual materials, signature | A pupil may keep one device and change another when opening a shop |
| Commission | Chosen subject, authorized claims, patron, pose, local recipe, design version and resolved variations | Small spacing, texture and hand differences. Avoid changing identifying marks through random decoration |
| Physical object | Original design and dated modifications | Fading, breakage, reuse, transport, repair, overpainting and current access |

### Geography and time

1. Start with founding makers and teaching lineages. A material supply constrains what can be produced. It cannot by itself transmit a design.
2. Let apprentices, travelling masters, copied patterns and imported works move along real connections. A nearby village across an impassable ridge may share less with its neighbour than two distant ports. Require actual contact, opportunity to study and a maker who can reproduce the technique.
3. At a teaching or commission event, select from designs the maker knows. Retain the parent design when no change is justified. A new design stores its parent, changed features, teacher or source, place and adoption date. Allow overlapping generations, revival and competing patrons. Derive an era label afterwards from the work produced. Avoid a universal century switch.
4. For a first tuning experiment, let an apprentice inherit four of five visible features and try changing one after exposure. Compare against full inheritance and faster change. Measure style similarity among connected workshops, isolated places and successive generations. These are trial settings.
5. Show the creator two overlays. **Made here** groups completed works by workshop and date. **Survives here** follows the objects to their current holders. Use patterned outlines, small motif samples, date ranges and sample counts. Leave sparse areas unknown. A single traded cup cannot assign a culture to a whole valley.

### Rendering options

| Approach | Strength | Limitation | Recommendation |
| --- | --- | --- | --- |
| Hand-authored scene and motif library with deterministic composition | Cheap to replay, consistent, legible, easy to redact and recolour | Repetition and visible seams if the vocabulary is small | Default for books, painted panels, seals and friezes |
| Layered relief from the same shapes | Preserves outlines and allows a worn inscription or highlights | Limited depth and side views | Good fit for the current top-down map and inspector |
| Modular meshes with a few poses, bases and attachments | Useful for freestanding monuments seen from several angles | Requires mesh production, camera tests, level of detail and collision work | Defer until the camera or gameplay needs it |
| Artist-made or generative illustrations prepared during development | More variety for a few celebrated works | Requires visual review to preserve identity and avoid unintended clues | Optional versioned assets. Keep all essential evidence in the offline representation |
| Generate a fresh picture at every inspection | Flexible subject matter | Can change details across visits, introduce unearned information and require unavailable services | Exclude from the historical record |

For a first library draw one boat, a bridge, a granary, a workshop, two tree forms, several human poses, a handful of emblems and two distinct border families. Compose a crossing, a market and a dedication. Give the inspector a larger drawing and the map a small silhouette plus an optional emblem. If a scene is unsupported, show a defensible emblem or fragment with accessible prose. An uncertain face stays generic. A historical building appears as known to the maker, even when the present building has a different roof.

## Generating history without generating millions of pictures

**At the time of an event**, publish only what each witness or institution could observe. A clerk may write a toll entry because a fee is owed. A grieving household may commission a memorial. A later ruler may fund a chronicle using surviving documents. Run these decisions at the relevant event, archive season, patron decision or workshop completion. Most events leave no formal artwork.

**At production**, check literacy, language, access to sources, funds, labour, support material, space and time. Record who selected an account and why. Reserve resources once. A failed commission can leave an unfinished object. Preserve omissions and disagreements. A propagandist can make a false claim with a recorded motive. The account has no power to change the event.

**For books**, assemble a volume from dated entries. Each passage has a speaker, language, source family, subject, place as described, claim, qualification and surviving spans. A register emphasizes amounts and dates, a letter emphasizes relationships, and a chronicle selects events around a patron. Use deterministic sentence templates and frozen names as written. Generate headings and an index only from readable passages. A translation is another attributed account. A missing number is unknown, including in search results.

**For art**, create a small recipe at completion. Resolve composition, motifs and palette once. Keep a stable object ID, school revision, renderer revision, asset pack digest and resolved features. Use a separate cosmetic seed derived from stable world, commission and component identities. Exclude camera, time of inspection, current owner and branch name. A fork inherits the same earlier objects. New divergent commissions get distinct identities. Save actual choices alongside the seed so a new library cannot silently redesign the past.

**At inspection**, filter by branch, as-of date, access, condition, sight and literacy before the client receives anything. Render from this filtered record. Remove concealed text and features from thumbnails, accessible labels, search, comparison and exported player data. Do not send an intact hidden illustration and merely draw damage over it. A reader’s permitted view and an unreadable fragment need separate cache entries. Invalidate them after an access change, transfer or damage. Keep event links private and expose shared source relationships only as far as known.

| Durable record | Essential contents |
| --- | --- |
| Event in author history | World and branch, event ID, date, place, participants, causes |
| Account | Author, sources and shared roots per claim, date learned and recorded, wording, uncertainty, omissions |
| Work | Medium, maker, patron, subject as represented, making date, passage and illustration references, frozen design |
| Physical copy or installation | Unique item ID, source edition, copy date, carrier, owner, custodian, building or wall, dated damage and repairs |
| Observation | Observer, item, inspection date, allowed details, interpretation and journal entry |

A damaged original and intact copy have separate conditions. A moving object keeps its identity. A new edition gets a new identity and can have a new frontispiece. Repair adds a dated layer to the same item. A later celebration of year 112 may use clothes from year 212. The depiction date and the making date must remain separate even if one is unknown.

### Costs, compatibility and controls

An illustrative budget of 100,000 surviving works at 1 KiB per recipe is about 98 MiB before passages, provenance, indexes or compression. One 512 × 512 RGBA raster per work would take about 98 GiB uncompressed. A cache of 64 such rasters is 64 MiB before overhead. These are arithmetic comparisons. Measure real recipe sizes, peak memory and redraw time on the target before setting limits. Store the small records and shared versioned art library, then render only visible work.

Add a versioned optional collection to new packages with an explicit compatibility check. Older saves keep existing evidence. An empty collection means no generated objects are available. Creating retrospective works from an author history requires a labelled new branch and surviving sources. A player export must stand on its own without private logs. Preserve the previous package and fail cleanly if a required version is missing.

Offer **automatic** local commissions, **policy** budgets and collecting priorities, **assisted** review of costly or controversial proposals, and **direct** choices of patron, subject, workshop, placement and allowed source. Retain work already underway, costs and custody when switching. Expose material scarcity, copying, language loss, stylistic inheritance, patron influence and decay under advanced settings. Record changes that alter the past on a fork.

## Recommended implementation order

1. **A playable question on the map.** Use the existing sanctuary and freight fixture. Bind an accessible register, the courier report and its copy, and a dated delivery receipt to their locations. Show a gap after loss. Let a resident compare origins and date ranges from the atlas. A report of an empty store and a later delivery can both be true.
2. **One visual tradition that can travel.** Add an illustrated account and a landing relief. Have a workshop pass one motif by teaching or shipment. Preserve earlier work and separate style of origin from present location. Reuse the building study’s walls and dated alterations when those locations are available.
3. **History at scale.** Schedule commissions, copying, suppression, conservation and rediscovery. Measure rural and urban survival separately so wealthy institutions do not become the sole route to history. Include ordinary marks, oral accounts and everyday repair traces.

**Acceptance checks for native integration.** Compare uninterrupted, recovered and forked histories. A shared object must retain its design after reload, zoom, a style change or transport. An undelivered pattern must have no effect. A copy cannot multiply independent witnesses. Losing an original must leave a surviving copy intact. A damaged date must be absent from captions and search. An inaccessible future receipt must leave no trace in an earlier player view. A reader without the script can still describe a boat. Finally, hide school labels and ask players to group works by tradition, identify the imported motif and explain what remains unknown about the grain.
