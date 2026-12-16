# Realms

Open [Generations](generations.html), choose **Open save** and load **edrin-hamlets-185.json** for the current [settlement layouts](SETTLEMENTS.md). In year 26 the census expands to 1,712 people across 55 settlements. A traveller introduces a medicinal crop to Fallrest in year 38. All subsequent cultivation, market orders, careers, marriages, deaths and successions come from the simulation.

## Inspect the economy

The [farming example](FARMING.md) in **edrin-farms-185.json** includes soil-dependent harvests and named food shipments. In earlier Realms saves, advance one year to see the first fields. The detailed food accounts begin with the first year of farming.

In the earlier **edrin-realms-185.json** save, **Larkgrove** has 64 residents, one sponsored learner and a master farmer named Perdar. **Ironhaven** has 63 residents and five funded places. One goes to a toolsmith. **Fallrest** has 192 residents and 27 places. Open **Local specialists** there to compare seed selection with medicinal cultivation. In **Deerridge**, inspect the smithy and follow Orsten, a master toolsmith. The settlement’s bench vise dates to year 156.

1. Under **Food & training**, open **Compare settlements and find masters**. The table sorts settlements by prior weighted non-food sales. Choose a settlement to see its plan, stores, occupation budget, teachers and parish.
2. Follow a name to see a resident’s household, skills, education, mentor, wages, possessions and public roles. **Follow workday** illustrates a representative day. [Workday routes](DAY.md) use current homes, workshops and roads. The market operates monthly.
3. In **Country census**, chart **Food producers**, **Funded places**, **Places used** or **Masters**. The slider shows past census totals. The detailed panels show the year of the open save.
4. In **Chronicle**, select **Whole country** and **Training & qualifications**. The full log is available to the world builder. The [surviving archives](ARCHIVE.md) contain only locally recorded facts. An archive can lose records.
5. Inspect a [workshop](CRAFTING.md) for its maker, suppliers and repairs. Inspect [vaults](VAULTS.md) for their founders, contents and later owners. The Kingdoms panel lists current and dissolved realms, rulers, transfers of power and territories.

## What pays for a specialist?

Every year the settlement counts residents and available workers after births, deaths and moves. Children under six use 0.45 adult monthly rations, those aged six through twelve use 0.7, everyone else uses one. Whole settlements round up. The plan allows 13.5 months of provisions, part of recent export commitments, a conservative allowance for imports the market can afford and a limited draw on stores. It forecasts yield from terrain, cultivated area and last year's production per food worker.

Food workers take priority. Other people can staff workshops, carry goods, trade, teach and govern when the remaining labour allows. Vacancies can persist. Someone holding a crown may have to work in the fields. A settlement can keep more farmers than the forecast requires when demand for other jobs is weak. Harvest failure affects the next hiring round. Already paid tuition is spent even when a harvest fails. Food and coin balances are pooled at the settlement level, so this model cannot yet describe unequal access to grain within one village.

Training receives one potential place per five workers freed by the food plan. A second source is the value of non-food shipments. Each commodity receives credit in proportion to how much was actually made locally that year, up to the amount sold. Tools, iron, ore, remedies and cloth receive full weight. Other non-food goods receive a quarter. The score carries 65% of the previous year and takes 35% of current earnings. Every 200 points adds one potential place for the following year. This estimates sustained local sales. It does not calculate individual business profits or track each exported unit back to its producer.

Training cannot exceed half the spare labour or one place per 50 public coins. Less than a month of stores, or more than a month of unmet demand last year, suspends sponsorship. Training uses actual stock and transfers actual money to teachers. A practical lesson costs one ration plus three coins for food production or seven for other trades, with possible travel charges and trade materials. Schools and mastery trials compete for the same places. Family members can still pass on everyday food skills informally. The annual limits, prices and weights are game parameters.

In a controlled comparison, two settlements with 60 working adults, the same land, stocks and treasury and no previous trade history had seven base places. Selling 200 locally made tools at 20 coins each created seven extra places. Making the tools without selling them, or selling only imported tools, added none.

## Expertise and mastery

[Skills](SKILLS.md) record successful work and sponsored months separately. Seed selection improves farm yields. A specialist in medicinal plants needs the crop and a local apothecary tradition or herb trade at the time of specialisation. Farmers also require a craft aptitude of at least 80 for that path. [Schools](SCHOOLS.md) handle longer courses. A shrine can serve several villages. A teacher can die or move away, leaving pupils without instruction.

For mastery a producer needs a skilled examiner, prior instruction, at least seven productive years measured in months and two successful trials. Each attempt takes at least five rations, 18 coins, tools or boards and applicable materials. The candidate gives up 20% of working efficiency and needs six months of successful production that year. Failed attempts consume resources.

Sponsorship pools all residents by settlement status, including children. The annual admission calculation limits attempts plus living masters to one per 410 village residents, 210 market-town residents or 100 city residents, rounded down. The village margin allows for changes in population. These are upper limits on new admissions. Migration, deaths and loss of a charter can change rates without stripping anyone of a title. A single small village can have a master while many neighbours have none. Mastery is currently limited to production trades.

[Apprenticeship in medieval London](https://academic.oup.com/book/47563/chapter-abstract/422631391) informed the use of lengthy practical training. [University College’s history](https://www.univ.ox.ac.uk/about/history/) illustrates how limited funding could support very few scholars. [Russell’s study of the medieval English clergy](https://www.cambridge.org/core/journals/traditio/article/abs/clerical-population-of-medieval-england/1603BC8BCB8A6E340856136309761011) discusses the difficulties of counting clergy. The specific thresholds here are design choices for a sparse fantasy frontier. A city is a charter and trading centre in this simulation. It can have as few as 164 residents at promotion. These places are much smaller than large historical cities.

## Run locally

Use Node.js from the project folder. Save names must be new.

```powershell
node generate.js 185 my-edrin.json --realms --config edrin-realms.json
node census.js my-edrin.json 28000
node generate.js 210 later.json --from my-edrin.json
node --test --test-reporter=spec *.test.js
```

Omit the configuration file to run without the introduced plant. Use **Keep reference** and open a second save to compare. To explore a different country, launch Generations from its atlas view or use `--land` with a survey file. The [census guide](CENSUS.md) defines the statistics.

For longer experiments run `node campaign.js campaign.json my-world`. The [campaign runner](CAMPAIGN.md) checkpoints the shared history and generates two separate futures. It can run without an assistant session. It needs an awake computer, sufficient memory and disk and a local filesystem supporting hard links. Keep rules and inputs unchanged when resuming. The original [founding economy](GENERATIONS.md) remains available through old saves and new command-line runs without `--realms`.
