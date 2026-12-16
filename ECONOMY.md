# Country markets

This page covers the original fixed-population comparison. [Generations](GENERATIONS.md) extends the monthly market with changing households, workplaces, seasonal shortages, material recovery and long-term history.

Open [the viewer](markets.html) directly in a modern browser. It runs offline. The demonstration covers economic months 1–120, beginning in year 26. **Play** advances one month at a time. The slider replays from the same opening conditions when you go backward. Changing the scenario reruns the entire selected period.

## What the map means

A country expands over connected, walkable 1 km cells around a settlement with an established road, up to 28,000 km². Islands can be smaller. The surrounding land remains visible for context. Every market has a site, households and walking corridors. The selected village has a white ring. Gold routes carry the selected good this month. Light gold highlights shipments involving the selected village. Green dots identify villages with the relevant profession, including workshops that have paused production. Orange indicates unfilled consumption.

Edrin inherits Stonebrook and Fallrest, their residents, the old plots at Westbank and the surviving road network. To test a country market now, the scenario adds immigrant households to additional suitable sites at least 17 km apart. This is an explicit starting assumption. The original history still has four occupied villages over its larger territory. The country scenario contains 55 villages and 1,162 people. Village names, family sizes, ages and personal names use separate deterministic draws.

The left map switches to a village plan. Select a roof to see that household and its jobs. Crafts are attached to residents. The home location identifies the worker, without implying a separate workshop building has been constructed.

## One month

1. Deliver last month's shipments. Assign or renew job roles annually. A worker can hold one job at a time. The working age range is 15–65. Skills are assigned by local resource access and an initial distribution of apprenticeships. Residents unable to work because of untreated illness miss production.
2. Gather resources and process inputs. The surveyed crop potential, weather, season, hunger, repairs and tools affect food output. Finite iron ore reserves are debited by cell. Forest stocks regrow up to a local cap. Herb and wool production use habitat and grazing access as renewable flows. Workshops pause if required inputs run out or their store is full.
3. Consume goods, record unmet needs and apply spoilage. One food unit is 30 person-days. Replacement of clothing, tools and roof boards is staggered across residents and households. Illness, remedies and their effects are abstract game rules.
4. Reprice goods using local stocks, reserve targets and available coin. Prioritize shortages and seek affordable surplus from other villages. A village shares its inventory and treasury. There are no personal wages, debt or taxes. Coins transfer on dispatch. Freight is included in the seller's receipt.
5. Carriers have 28 travel days per month, including the return journey. Each trip carries 12 units, possibly mixed goods, along the least-time available path. The transport model treats cargo units as comparable loads. Road wear changes travel time at year end. Goods on the road are absent from both local inventories until next month's delivery.

**In** means deliveries received. **Out** means dispatches this month. **Used** combines household consumption and workshop inputs. **Price** is the village quote, before freight. **Caravans** lists consignments. Several consignments may share a trip. The last two selectors can show all workers or outbound shipments of the selected good nationwide.

| Goods | Production |
| --- | --- |
| Food | Farmers cultivate local fields. |
| Hardwood and softwood | Forest climate determines which type is locally available. |
| Iron ore | Miners draw from mapped iron deposits. |
| Charcoal | Charcoal burners use two softwood units per three charcoal. |
| Iron bars | Smelters use two ore and one charcoal per two bars. |
| Tools | Toolsmiths use one iron bar and one hardwood per three tools. |
| Boards | Sawyers use two softwood per three boards. |
| Herbs and remedies | Gatherers supply herbs. Apothecaries use two herbs and one charcoal per four remedies. |
| Wool and cloth | Shepherds supply wool. Weavers use two wool per two cloth. |

## Compare and resume

Run from the project directory with Node.js. The first three commands compare the same economic month. The last resumes the included file through year 35, month 12, writing to a new path.

```powershell
node market-run.js 24 base
node market-run.js 24 minesClosed
node market-run.js 24 isolate
node market-run.js 120 base continued-market.json edrin-market-24.json
```

**Save economy** exports the current state, including jobs, stocks, treasuries, resource reserves, roads, buildings, traffic, the monthly ledger and paid cargo. The command-line runner regenerates the matching physical world, validates the country identity and applies the selected scenario from the next month. The browser replays a scenario from its start. It does not import files.

| At month 24 in Edrin | Open trade | Mines closed | No trade |
| --- | ---: | ---: | ---: |
| Unfilled tool orders for use | 0 | 58 | 58 |
| Missing monthly food units | 0 | 0 | 472 |
| Untreated illnesses | 0 | 0 | 202 |

These are monthly outcomes from the included seed, not guaranteed national averages. Population is held constant during this economic experiment. People age into and out of work. New births, deaths and migration belong to the separate founding simulation and do not feed back from the economic scenario yet. Deposits are known to local producers. Craft yields, costs, forest categories and starter reserves are gameplay assumptions.
