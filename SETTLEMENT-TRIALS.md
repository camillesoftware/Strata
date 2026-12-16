# Mill to Ridge

Start a market trial in WorldBuilder. The adopted community supplies population, food, water, soil and potters. The trial estimates a 30-day surplus using adult-equivalent residents, local farm work and only grain **received at Ridge**. Use **Adopt market for crafts** to hand over a copy. Changes to the trial after adoption stay local.

## Reproduce a journey

1. Start a new market. **Advance freight** by 2 days. Mill has received ore from Ridge and Reed holds one grain lot. Inspect transfers and events.
2. Under **Control and approvals**, choose Task and Direct. Preview, then commit. Under dispatch, redirect to Quay. Save a fresh copy and keep the ID. Reopen it on the same community.
3. Transfer the task back to Automatic. Resume and advance to day 60. Check one payment, one Quay receipt and no Ridge grain. Use month 1 and month 2 to inspect custody and balances.
4. Restart with 18 diverted units. Compare the water and route offers. For a delayed delivery choose Direct before dispatch, order Wait, then advance to day 30. Reed still holds the grain. Block the passage and inspect the cargo before recording a failure.
5. Restart with Credit. Set Task to Assisted and choose an expiry policy. Step once and save. Reopen, step twice and observe the hold, refusal or single delegation. Wait blocks further steps until approval. A new diversion or expiry selection replaces an open quote.
6. On a fresh default trade set Household to Policy and apply a 30-day reserve. The Mill has 285 grain after harvest against 300 protected, so the sale fails. Changing the Region preserves this exception unless explicitly included.

A handoff commits at the current day boundary and pauses accelerated playback. Individual steps remain available. Change the scope to review inherited policy. A leg cancelled at takeover costs three coins once and strands the lot. The scope chain covers the Mill lot, dispatcher, household, institution and region. Ridge is an excluded external buyer. This bounded trial has one live shipment. The ore consideration is settled from a Ridge depot at dispatch. Quoted risks and resale values are estimates. The ledger records actual costs, delivery, debts and failures.

## Other inspections

- The worked household starts with 80 adults and 20 children. Compare retained wages with pooled wages. The four-season comparison repeats six crews where labour permits, with fixed annual seed and fodder inputs. Each year represents one cereal season.
- Try three loaded carries on the same workshop layout, then block, repair, extend, fire and close. The opening shop, timber budget and store are trial endowments. Restarting a layout starts a fresh workshop.
- The habitat comparison runs four histories under matching rainfall. Compare hunting, clearing, both and neither for four years, then observe eight years after intervention ends. Follow the annual population changes through births, deaths and migration. The recovery note reports missing cover or depleted soil where relevant.
- Local files under the Godot user directory use new IDs and checksummed order replay. They contain the market, workshop and pending freight decisions. Separate budget drafts, field observations and uncommitted previews are session-only.

## Follow a stream or inspect a site

1. Open **History and scenarios → Settlements → New market trial**. In **Inspect a trial**, choose **Habitat and stream**. The sketches are separate training cases. Following them changes neither the adopted settlement nor the freight clock.
2. Choose **Reach 1**, **Reach 2** or **Site 3**. Read the question and the first numbered point. Choose **Trace next point** twice. The sketch, text route and point picker use the same visited points. Only the two reaches follow water.
3. Select **Cite a point**, choose a prediction and explain what the feature suggests in up to 400 characters. **Record and reveal** compares that interpretation with the year 8 record. A reach with no known habitation has no assumed livelihood.
4. Use **Clear answer and try again** to make another prediction. **Review observations** retains earlier answers, including mistakes, exact citations and the dated record. Switching cases clears the visible response. New or reopened market trials clear the session log. Copy observations into the study record before leaving.

For a human recognition study, keep the training histories concealed until each prediction is committed. Record the anonymous trial ID, seed, case, first attempt, cited point, reasoning and outcome. Count incorrect answers. Keep retries separate from first attempts.

## Verification

Run `dotnet run --project tools/SettlementChecks -c Release`. On 16 December 2026, 443 assertions passed, including 60 ordered control changes, three payment systems, annual balances, resumed delivery, construction and habitat flows. Seeds 5062 and 5063 gave identical physical clues at each step and opposite reach histories. The headless Godot history journey exercised all three cases, including a rejected blank attempt, the cited point, a retained wrong prediction and unchanged market data. Check for `FIELD_SURVEY` and `STRATA_HISTORY_OK` in the history log. Human recognition, keyboard traversal and screen-reader output remain unmeasured.
