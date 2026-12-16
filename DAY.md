# A day in the village

Open [Generations](generations.html), choose a village and district, then select a resident in **A day in…**. The slider moves through a representative workday. Select a timetable row to jump directly into a short walk. Select the resident's name to open their portrait.

- Mint shows all their recorded lanes on the current plan. Gold identifies the walk selected on the timetable. A dot indicates a doorway or an interpolated point along a lane.
- An outdoor task or a trip to another district is marked **Off plan**. The plan changes automatically at the destination gate. The inspector draws no shortcut through an unmapped area, wall or garden.
- The schedule uses the current home, job, workplace, illness flags, appointments and active mentor relationships. It treats a paused workshop differently from one producing goods and keeps sick residents home. A loaded carrier uses the first road gate of their recorded dispatch when available.
- Farmers can prepare at a barn and return supplies to a granary. Craftspeople work at their workshop or home. Carriers load at a guildhall, granary or barn when one is available, otherwise on the village lane. Older plans retain their storehouse stops.

To follow a particular living person, use **Find anyone** in the people section and choose **Follow workday** on their portrait. The inspector opens at their current home district. An apprentice's timetable identifies the mentor and the morning lesson.

## Interpretation

This is an illustrative schedule. December's ledger records production and shipments by month. The inspector does not know which exact historical day a worker travelled or made an item. It estimates walking times at 60 metres per minute on settlement lanes, rounds short walks to whole minutes, and allows 15 minutes per kilometre between district cells. It does not simulate the rest of a caravan route.

The inspector is read-only. Selecting a resident or changing the time never advances history, consumes goods, teaches skills or creates additional foot traffic. Missing recorded connections produce a visible gap. Older saves can use this view even without districts or apprenticeships.

Run `node --test day.test.js` for routes, time continuity, shared lessons, sick days, carrier gates, inaccessible lanes and legacy saves.
