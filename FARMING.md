# Farmland and food

Open [Generations](generations.html) and select **Open save**. Choose **edrin-farms-185.json**, then **Farmland**. The selector lists each settlement, its leading food and its total annual output. The second menu switches between land use, soil, rain and flood risk. [Preview Deerridge](farmland.png).

## Places to inspect in year 185

| Settlement | What to look for |
| --- | --- |
| Deerridge | The orchard in square 3688 dates from year 26. Select Uan to see his family and skills. His field link returns to the orchard. The household link opens its home. |
| Birchbank | Farmers produced 683 rations of millet out of 1,107 total food rations. The settlement shipped 98 rations. |
| Mosswater | Oats and beans supplied 726 and 722 rations. Both grew on farms near orchards and dairy pasture. |
| Northmead | Barley supplied 733 rations and wheat supplied 396. |
| Larkwell | A population of 42 produced 717 rations and sent out 239. |
| Heatherfield | The settlement received 425 rations and still fell short by 286. Compare its land per worker with Larkwell. |

## Land and households

A holding represents worked strips or pasture within a surveyed square kilometre. The 144 × 72 m settlement plan covers only part of the central square. The diamond marks the village. Each community draws from reachable land within 4 km and inside the country. The map does not resolve exact property boundaries or every individual tree.

Each year the village ranks suitable land by productivity, distance, previous cultivation and fertility. Soil, depth, slope, summer temperature, rainfall, groundwater, proximity to fresh water and flooding affect the choices. Select unworked ground to see its potential. The figures are rations per worker per month under normal conditions. Crowding, orchard age and fertility determine the base for a worked plot. Weather, skills, seasonal output, illness, hunger, tools and maintenance affect the actual harvest.

A returning farming household gets first claim to its holding. The record tracks the household responsible for the work and changes of tenure. Other workers can help. This is a use right. There is no individual land market or separate rent account. Empty holdings recover fertility. Cereal runs deplete soil, beans can restore it, and three consecutive cereal years force a break. A village needs two months of food and at least seven active holdings to plant its first orchard. It may establish one per year. Trees take four years to reach full output.

Archaeological evidence for [early medieval Ireland](https://researchrepository.ucd.ie/rest/bitstreams/44621/retrieve#page=63) identifies oats and barley as principal cereals. The same study discusses [fallow land and pasture](https://researchrepository.ucd.ie/rest/bitstreams/44621/retrieve#page=8). Edrin is warmer. Its crop mix, rotation rules, orchard age, worker limits and yields are gameplay assumptions. Adjust the crop parameters in [farming.js](farming.js).

## Food accounts

Each row balances opening stores plus harvest and deliveries against meals, spoilage, shipments and closing stores. Opening figures follow annual moves and training payments. Unclassified supplies, including stores brought into the system from older saves, appear as provisions. The market draws proportionally from available foods, with integer rounding. Loads retain their contents in transit and arrive the following month.

Foods share a ration unit and market price. A village can survive on a narrow range of foods. Diet quality, crop-specific prices, individual herds and seasonal seed inventories remain outside the model. Dairy represents grazing for food. The existing wool industry and medicinal plant event remain separate. The next staffing forecast combines normal output on the worked land with observed production, imports, reserves and demand.

## Reproduce the run

Use a fresh output name. A new browser history has Realms enabled. With the command-line generator, include the Realms flag. The earlier settlement years and standalone Markets simulation retain their existing rules. Earlier Realms saves start recording fields when advanced a year.

```powershell
node generate.js 185 my-farms.json --realms --config edrin-realms.json
node --test farming.test.js
```

The drought test branches the same year-26 state. In year 27 with the default seeds, Cedarfield produced 1,368 rations and imported none. With a 90% local drought event it produced 136 and received 412. Stores and deliveries covered demand in that experiment. A longer shortage can exhaust both.
