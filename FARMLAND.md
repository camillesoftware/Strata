# Strata · Fields at village scale

The small plots beside homes are kitchen gardens. The village plan spans 144 × 72 m, just over one hectare. A farm household can work strips several times larger than that entire plan. The farm view estimates the dimensions of those holdings from the [food simulation](FARMING.md). Kitchen gardens receive no extra cereal yield.

## What feeds a family

At Heatherwood in year 26, Quian and Feria live in a 60 m² home. Together they need 24 rations for the year. At the village's average output, about 9,176 m² would supply that amount, roughly 153 house footprints. Their household manages a young orchard on survey cell 42929. It covers an estimated 15,000 m² and yielded just six rations in its planting year. The household can draw other food from the village market. A holding's manager and the people who eat its harvest can differ.

| Heatherwood example | Residents | Worked ha | Resting ha | Field harvest | Annual demand | Worked ha needed |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Year 26 | 56 | 45.00 | 0 | 1,177 | 588 | 22.48 |
| Hamlets year 185 | 206 | 88.29 | 0 | 2,309 | 2,244 | 85.80 |
| Farms year 185 | 110 | 78.59 | 16.05 | 1,353 | 1,188 | 69.01 |

These are three independent examples. The Hamlets save predates the field ledger. It records annual production, farmer counts and pressure on land. Its mixed strips are estimates, with unknown crop, location, tenure and fallow history. A zero for resting land there means none recorded. The other two examples preserve each holding's crop, survey cell, labour, household and annual harvest. On resting land the household is the last recorded manager.

## How the estimates work

The historical data gives a survey square of one square kilometre for each holding. Within that square the worked area is an estimate. Property boundaries, exact shapes and positions within the square are unknown. The area model in [village-farmland.js](tools/village-farmland.js) is a read-only interpretation. It never advances the clock, writes a save or creates food.

1. Each full annual worker share represents 1.5 ha for grains, beans or mixed cultivation, 0.75 ha for labour-intensive fruit, or 3 ha for grazing. These are game design assumptions. A cereal worker producing three rations a month feeds three adult equivalents over a year on 1.5 ha. That sets the reference scale of 0.5 ha per adult before spoilage and reserves.
2. A holding gets the assigned workers multiplied by the market's land share, capped at two full shares. This follows the production limit in [farming.js](farming.js). The area of each strip rounds to the nearest square metre. Fallow and untended orchards have no current workers or yield. Their former dimensions are approximated using two workers at the current land share. A failed harvest leaves the sown ground visible.
3. The market counts annual food separately from imports and exports. Field harvest includes dairy, excludes fish and forage, and sums recorded yields. Older farmer-only markets divide annual output proportionally over anonymous strips with one or two workers. Where an older account mixes wild and cultivated foods without a breakdown, the field estimate is unavailable.
4. Demand equals twelve times the market's monthly rations. [Livelihood](livelihood.js) gives children under six a weight of 0.45 and ages six through twelve a weight of 0.70. Everyone else counts as one. The market rounds up once per month for the whole town. Households receive an integer share of the annual requirement by weight, with spare rations assigned to the largest fractions. The household totals therefore match the market.
5. Area needed for local self-supply equals annual demand remaining after fish and forage, multiplied by worked area and divided by field harvest. The result rounds up to a whole square metre. A zero harvest with unmet demand gives an unknown estimate. The number assumes this year's average yield could be repeated. Additional land, labour, seed and suitable soil might be unavailable. Trade, store losses, reserve targets and resting land are excluded from the requirement.

## Weather check

In two runs of Cedarfield year 27, 53.07 ha were worked and annual demand was 660 rations. With normal weather the village produced 1,368 rations. A 90% local drought event reduced output to 136, and 412 rations arrived by trade. At those two yields the area required for local self-supply rose from 25.60 ha to 257.53 ha. Actual field sizes stayed the same.

Run `node --test tools/village-farmland.test.js farming.test.js` to reproduce the comparison, check the food accounts, and verify the three examples without editing their source histories.
