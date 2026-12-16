# Wizard vaults and relics

Open [Generations](generations.html) with realms enabled. Choose **Vaults** and pick an underground site. Select any room on the map or in the room menu. Names in the custody history link to people, including deceased makers. Town links open the surface settlement. A saved plan is part of the world's historical record. Its existence in this inspector does not give an NPC knowledge of it.

## What the map shows

- The stair begins beneath the maker's home, which can be in any ward. It stays in that building even after a new household moves in. Older plans retain their storehouse entrances. Gold identifies the reliquary. The mint dashed line shows the shortest intact route from the stair.
- A dashed wall marks a planned room that has yet to be cut. Rust marks a collapsed room. Other chambers can become inaccessible even when their own walls survive.
- The drawing uses a metre scale. Room dimensions, positions, passages, construction dates and collapses persist across years and reloads. The plan includes side chambers with named purposes. The simulation models their connectivity and condition, with no independent food or water production underground.

## Who builds and who pays

A wizard needs at least level 74, craft aptitude 50, a personal inclination to build and age 60 or younger to begin. Each wizard and settlement supports at most one project. At least three boards, a month of rations and a sound building above the entrance are needed to start. The wizard excavates up to three chambers per year, spending one board per chamber and giving up 9% of that year's work efficiency per chamber. If boards run out, construction pauses. If the wizard dies, moves away or retires before finishing, the partial excavation remains and no object is created.

Seven to ten rooms grow from one stair. Each addition connects to already planned rooms, with occasional alternative routes. The maker chooses a chamber far from the entrance and binds one mobile relic upon completion. These objects are separate from the permanent seals used to preserve grain.

## The chain of custody

1. The completed artifact waits in its reliquary. Exploration requires the maker's death and more than five years since completion.
2. Subsidence can block rooms after the maker dies. A local adult can investigate. Travel and craft talent, a connection to the maker and work as an archivist can help. An empty site has no resident explorers.
3. If there is no intact path, an expedition can spend two boards and some working time to reopen one chamber. A further expedition is needed for recovery.
4. Recovery transfers the object into the named explorer's possession. It follows the bearer when they move. For working-age bearers the strongest carried relic improves work efficiency by 8–22%, depending on the maker's power at completion.
5. At death, the living partner inherits first, followed by the eldest living child. If neither exists, the binding returns the relic to its original chamber. It can be recovered again. A child can inherit before being old enough to use the benefit.

The save keeps one object record per completed site in `s.vaults.artifacts`. Its `owner` is a person ID, or `null` while the relic is underground. The history records transfers with years, people and locations. Unfinished, abandoned and sealed sites remain in `s.vaults.sites`. Enabling realms on an older save starts excavation opportunities from that point forward.

Run `node --test vaults.test.js` for construction costs, interrupted projects, save replay, collapse and repair, inheritance, return and invalid custody checks.
