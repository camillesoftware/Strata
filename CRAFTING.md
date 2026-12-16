# Artisan workshops

In the expanded society simulation, a workshop can fit a durable piece of equipment into its building. When an artisan leaves or dies, a successor can put that same object to work or mend it. The original maker stays in the record.

## How a commission works

At the start of the year each functioning shop considers one commission. Its best available artisan by skill and craft aptitude leads the work. Local food reserves, supplies, the presence of potential users and the maker's preferences influence which design they choose. A missing fixture calls for a new design. A damaged fixture first calls for a repair.

| Trade | Possible designs | Finishing material |
| --- | --- | --- |
| Sawyer | Raised grain bins or a cutting bench | Cloth |
| Weaver | Winnowing screens or a treadle loom | Softwood |
| Stoneworker | Stone querns or a grinding bench | Cloth |
| Toolsmith | Iron-shod plough or a bench vise | Softwood |
| Smelter | Casting table or a moulding bench | Softwood |
| Charcoal burner | Drying racks or a kiln hearth | Softwood |
| Apothecary | Botanical cabinet or a dispensing chest | Softwood |

Grain bins increase the amount of food protected from excess spoilage. The screens, querns and plough improve farmers' productivity. Drying racks benefit woodcutters, and botanical cabinets benefit gatherers. The remaining designs improve the host trade's efficiency. An efficiency bonus affects the existing production formula. A workshop can still lack inputs, have a full store or lose a worker to illness.

The lead artisan must complete a normal production batch at the right building. The market needs enough output to leave at least half its reserve target or two units, whichever is higher. A finishing material costs one extra unit. The shop leaves at least two softwood units or one cloth unit in stock. If a commission cannot be supplied during the year, the workshop reconsiders it next year.

## Material accounting

For example, a sawyer processing four softwood units normally makes six boards. Fitting grain bins diverts one batch of three boards and one further unit of cloth. The store gains three boards. The four softwood units were already charged in normal production. The fixture records two softwood units and one cloth as its ingredients.

The simulation assigns each month's deliveries to users in arrival order and records the dispatch number and supplying village for those ingredients. The remaining ingredients come from the village's pooled stock. This is a one-step trace. Goods already in storage lose their earlier shipping history, and the record does not reconstruct the ingredients of an incoming iron bar or cloth.

Only net goods enter the market ledger. The worker's production record keeps the diverted count in `fitted`. This also keeps iron locked in fixtures out of the ordinary tool recovery queue. A smith's substitute stone pairs are never diverted. A dedicated stoneworker can build using their own regular output.

## Use, repairs and replacement

- New fixtures enter service the following year. The building must be staffed and in working condition. Work bonuses require residents in the relevant trade.
- Quality depends on learned skill, craft aptitude, workshop condition and a repeatable draw specific to the maker and year. Quality affects the strength of the benefit and wear in service.
- Active fixtures lose four to nine condition points a year. Idle fixtures lose three. Service stops at 20 or below.
- From condition 21 through 55 a workshop may spend another batch and finishing material to repair its fixture. A successful repair adds 22 to 42 points, capped at 100. Each fixture can be mended twice.
- Once the object becomes unusable, the workshop may replace it. The old ID remains in the chronicle. Its materials are not refunded.

The current register is `s.craft.sites[marketId]`, with at most one fixture per workshop building. Each item links the building, maker, installation year, condition, quality, benefit, materials and last repair. The chronicle keeps earlier commissions, repairs and replacements as `fitted`, `mended` and `replaced` events. The national `fixtures` census field counts all installations to date, including replacements.

Run `node --test crafting.test.js` to check accounting, upkeep, succession, scarcity and replay.
