# Local archives

## Read from the village map

In [Generations](generations.html#plans), select a village and choose **Village records** below its plan. **Next village with records** skips empty shelves. In the starting year, Heatherwood has no surviving entries. Hillwick has two. Select **Locate** on an entry to return to the repository on the village plan. **Read in this building** narrows the reader to that shelf. These controls are available in Realms histories.

**Received by year** filters today's surviving holdings by when they reached this village. An entry written in year 26 and copied to a second village in year 28 first appears there in year 28. **Present year** clears the cutoff. The building, condition and links to personal profiles describe the current world. Destroyed originals stay absent even if the cutoff predates their loss.

The reader uses fixed wording for public events recorded on the shelf. A copy identifies its original writer, the receiving scribe, the carrier and the shipment. Entries under 25% condition show a fragment with catalogue information. Their subject and participants are omitted. This uses the existing copying threshold as a reading rule. The creator's separate chronicle retains full events. Opening a page consumes no time and changes no save data.

Each settlement can preserve a small part of the public history it witnessed. The full chronicle remains available to the world designer. In a realm save, `Archive.local(state, siteId)` returns the surviving physical records at one settlement, newest acquisitions first. An author can die and the document can still survive. An original may perish while another town keeps its copy.

## Compare illustrations of one account

Open **Generations → Open save**, choose **edrin-hamlets-185.json**, then **Archives → Cedarfield**. The first entry records the succession in Longridge in year 182. Cedarfield received a transcript in year 185. Both carry paired leaves, while the copy has a pointed frame and the original a round arch. **Compare account** switches between the surviving original, its other readable copies and the local entry alone. These are different objects carrying one account.

Choose **Manuscript**, **Painted panel** or **Stone relief**. Select **Illustrate entry** in the list below to change the subject. Reduce **Received by year** to 184 and the Cedarfield transcript drops out. At 159 the remaining fragments in this village have no illustrations. A fragment cannot be matched to another shelf through this view. A readable transcript can survive even if the original is lost.

The images are modern, symbolic interpretations. Only the written account, physical medium, attribution and delivery come from the simulation. The [historical arts study](HISTORICAL-ARTS.md) informed the three invented regional styles. This first version groups the 400-column survey into 64 km squares. Reed, Tide and Hearth each have a distinctive frame and palette. Line ornament changes in staggered 48-year periods. A transcript inherits its source's motif and uses its receiving region's frame and copying year. Regions, motifs and periods are visual conventions. Artist training and commissions remain future work.

The gallery reads filtered holdings and leaves the save unchanged. It excludes lost, illegible and later copies from comparisons, infers no new artwork inventory and uses no online service. Switching media or reopening an unchanged history preserves the design.

## Who writes

The register opens when the society system is enabled. Earlier events are never backfilled. A writer must be an adult resident who remained in that settlement during the year. Archivists are the main scribes. Stewardship and merchant experience contribute some literacy. Carriers can keep simple marks, and trained residents can retain writing ability after changing jobs. A long untreated illness interrupts the work.

Writers prioritize public coronations, successions, charters, changes of allegiance and settlement growth or decline. A public building opening, craft mastery or the adoption of a medicinal plant may also be recorded. Skilled scribes occasionally register a union. The event list is deliberately narrow. It excludes hidden vaults, custody transfers, magical sources, private inheritances, future plans and scheduled events. Recording a fact never gives everyone in town knowledge of it.

## Materials and loss

A functioning council hall can hold 36 entries, a guildhall 22 and a storehouse 10. The chosen building must be occupied, open and above 30% condition. Each writer can enter one to four records annually, depending on skill. A skilled writer with access to cloth and an institutional hall can keep a cloth-bound register. Otherwise a writer needs access to boards or softwood for tablets. The model treats existing stock and recently used material as evidence of available scraps. It makes no extra inventory withdrawal.

Each document has its own condition. Stone buildings, trained staff and access to binding materials slow wear. In a vacant, ruined or closed building the records lose 14 points per year. When a shelf is full, an important or better-preserved entry can displace a less valuable one. Losing a document never deletes the underlying event.

## Copies and provenance

The model samples actual December arrivals. A transcript can travel only on an existing shipment from a settlement with the surviving original and a local writer. A named carrier delivers it, and a qualified writer at the destination must have a free entry that year. Only important, legible originals from earlier years qualify for copying. Copies cannot relay more copies.

| Field | Meaning |
| --- | --- |
| `event` | Index into the same branch's `life.log` |
| `year`, `site` | Original event year and settlement |
| `written`, `author` | Year of first recording and the writer's permanent ID |
| `held`, `building` | Current settlement and physical repository |
| `medium`, `condition` | Current format and remaining integrity out of 100 |
| `copied`, `copiedBy`, `from` | Copy year, receiving writer and source village, or null for originals |
| `carrier`, `shipment` | Courier and shipment IDs, or null for originals |

The full event index is a designer reference. Player-facing dialogue should expose only what the record could contain. The reader generates short passages. Rumours, testimony, translation and individual beliefs remain outside this browser archive.

Run `node --test archive.test.js` to verify local witnesses, loss, provenance, bounded storage, hidden history and deterministic replay.
