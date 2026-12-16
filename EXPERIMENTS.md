# Matched histories and offline scale measurements

## Ten pairs for Story 09.4

In WorldBuilder open Experiments. Set the first founder and weather seeds, then choose two annual storage loss rates. Inspect year 25, 100 or 300 and select a pair. These trials use the selected community and its natural history. Each pair reuses the same initial cohorts and keyed weather, survival and recruitment draws. Only the storage loss percentage changes.

Reproduce the independent console fixture with `dotnet run --project tools/ExperimentChecks -c Release -- --report`. The fixture has 800 founders, 48 potters, 72,000 portions, water 130, soil 45 and forest 580. Ten districts each start with 80 residents. A loses 8% of grain annually, B loses 28%. The report prints each arm’s starting inputs, timing, annual measurements at each sample and first observed difference. Population below includes all 20 arms.

| Founder | Weather | A 25 | A 100 | A 300 | B 25 | B 100 | B 300 |
|---|---|---|---|---|---|---|---|
| 5062 | 9173 | 984 | 1067 | 972 | 309 | 43 | 6 |
| 5063 | 9174 | 1073 | 1135 | 1136 | 268 | 16 | 0 |
| 5064 | 9175 | 904 | 1047 | 890 | 218 | 28 | 0 |
| 5065 | 9176 | 1065 | 1120 | 1081 | 287 | 24 | 0 |
| 5066 | 9177 | 1039 | 1059 | 1044 | 237 | 31 | 0 |
| 5067 | 9178 | 1026 | 1108 | 1115 | 308 | 61 | 7 |
| 5068 | 9179 | 1039 | 1195 | 1155 | 260 | 35 | 0 |
| 5069 | 9180 | 1041 | 1160 | 1121 | 281 | 35 | 0 |
| 5070 | 9181 | 1051 | 1141 | 1002 | 262 | 15 | 0 |
| 5071 | 9182 | 1005 | 1207 | 1130 | 267 | 51 | 19 |

All ten high-loss arms had fewer than 20 people at year 300, including seven empty countries. In the first pair the first difference was year 1. With identical harvest and weather, A lost 37,429 portions and B lost 131,011. B had 1,063 unmet ration days while A had none. A first ran short in year 2. No arm failed validation in this comparison. Additional regression fixtures verified that 20 initially empty histories retain empty outcomes, 20 intentionally mismatched inputs stay in the failed count and a restored year 100 produces the same subsequent 200 readings.

Hunger counts unmet adult-day portions, mortality and outward migration count people in the sampled year. Wealth concentration measures the richest tenth of populated districts, rounded up, by stored wealth. Specialist and master shares use total living population. Pottery survives where practitioners remain. Trade dependence is the imported share of consumed food. Habitat loss compares standing forest to opening cover. Empty denominators display n/a. Annual shortages, deaths, exits and recruitment affect future cohorts. Fixed plots give diminishing returns beyond 100 workers. The model has one craft, external food sellers and no inward migration. It does not infer individual-level inequality, witness histories or cause of death. Cases with no recorded cause remain unresolved.

## Three-seed scale test for Story 09.3 B

Release .NET 10.0.2 on Windows NT 10.0.26300.0, Intel Core i9-13900KF, 24 physical cores, 32 logical processors, 68,546,863,104 bytes available to the runtime. One process per combination. Reproduce with `dotnet run --project tools/ExperimentChecks -c Release -- --scale 5062 28000` and substitute the seed and area from each row.

The simulator surveys a rift location, generates the entire 1 km grid, advances a representative stream cell for 500 years with NaturalRun, then combines the resulting water and forest with each district’s terrain. Every 20 × 20 km district with land starts with 100 residents, five potters and 90 days of food. Sea-only districts stay empty. The human simulation uses annual aggregate cohorts for 300 years with 8% storage loss, then a separate 100-year reference. It writes a temporary scratch checkpoint every five human years. The exported survey and clean present reopen on the same machine. An additional ten-year continuation is checked against an independent copy. The reference is stored separately and the original present is checked for changes.

| Seed | km² | Cell | Districts | Start | Y25 | Y100 | Y300 | Reference Y400 |
|---|---|---|---|---|---|---|---|---|
| 5062 | 28000 | 2 | 70 | 6800 | 9698 | 10128 | 9525 | 9746 |
| 5062 | 240000 | 94 | 600 | 46300 | 65382 | 65233 | 62592 | 63573 |
| 5063 | 28000 | 6 | 70 | 7000 | 7439 | 7407 | 7379 | 7740 |
| 5063 | 240000 | 26 | 600 | 55200 | 64754 | 58438 | 61178 | 62099 |
| 5064 | 28000 | 28 | 70 | 6800 | 8723 | 7832 | 7991 | 7998 |
| 5064 | 240000 | 13 | 600 | 50600 | 67916 | 62681 | 62551 | 62229 |

Stage times are milliseconds. The physical stage includes locating the rift. Human time includes scratch writes. Reference includes its save. Continued play measures ten simulated years after import without rendering.

| Seed | km² | Physical | Nature | Human | Export | Import | Reference | Continuation | ms per decade, nature / human / reference | Total seconds |
|---|---|---|---|---|---|---|---|---|---|---|
| 5062 | 28000 | 581.01 | 41.25 | 31.76 | 128.64 | 199.03 | 3.32 | 0.28 | 0.825 / 1.059 / 0.332 | 1.002 |
| 5062 | 240000 | 1022.69 | 27.64 | 102.44 | 256.80 | 472.78 | 45.08 | 2.20 | 0.553 / 3.415 / 4.508 | 1.955 |
| 5063 | 28000 | 540.08 | 25.26 | 29.86 | 30.81 | 177.52 | 3.97 | 0.23 | 0.505 / 0.995 / 0.397 | 0.824 |
| 5063 | 240000 | 951.71 | 28.43 | 116.09 | 120.54 | 408.35 | 23.98 | 2.18 | 0.569 / 3.870 / 2.398 | 1.672 |
| 5064 | 28000 | 558.45 | 33.55 | 32.51 | 29.71 | 282.49 | 3.44 | 0.30 | 0.671 / 1.084 / 0.344 | 0.958 |
| 5064 | 240000 | 945.19 | 26.07 | 123.10 | 103.76 | 483.72 | 25.08 | 2.56 | 0.521 / 4.103 / 2.508 | 1.733 |

Storage and memory are bytes. Scratch counts cumulative writes to a single reused temporary file. Peak is process working set, including original and reopened terrain.

| Seed | km² | Physical file | Added present | Added reference | Scratch writes | Peak |
|---|---|---|---|---|---|---|
| 5062 | 28000 | 2730233 | 11698 | 11674 | 704612 | 111124480 |
| 5062 | 240000 | 22868645 | 95694 | 95490 | 5759316 | 410853376 |
| 5063 | 28000 | 2701124 | 11382 | 11446 | 682852 | 105328640 |
| 5063 | 240000 | 22936491 | 96698 | 96906 | 5798448 | 394465280 |
| 5064 | 28000 | 2688773 | 11618 | 11658 | 699216 | 110215168 |
| 5064 | 240000 | 22754801 | 96134 | 96258 | 5788660 | 403484672 |

All six aggregate runs completed within 24 GB and 72 hours. The maximum observed peak was 410,853,376 bytes and maximum elapsed time was 1.955 seconds. These timings cover one natural cell per country and 70 or 600 human cohorts. Full distributed natural simulation, individual-level history and clean-machine import remain unmeasured. These experiments do not measure cold valley previews, ten-minute rendered frame time or forced recovery. Those require separate checks. The long-history milestone remains open.
