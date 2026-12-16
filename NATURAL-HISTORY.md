# Natural history · before arrival

Use **World builder → Generate land → History and scenarios → Nature → Run natural history**. A trial follows one selected physical cell, its incoming water and outlet. The original survey stays available for comparison. New trials reset to day zero. Choose **Use for arrivals** at a stopped date to pass the landscape into founding.

## Three trials on the default rift

| Question | Controls | Inspect |
| --- | --- | --- |
| Does the same calendar give the same history? | Choose Branching reach and compare 0, 50 and 500 years. | 600 shared monthly accounts, then 5,400 more in the long run. The weather key depends on seed, physical cell, process and day. |
| Why is the old bank dry? | On the branching reach, set Channel shift day to 180. Start a new trial and run to 360. Repeat with 40% rain. | Cell 422 has a lower alternate outlet. In the default trial 6 mm eroded and settled by day 180. The route from 422 to 22 dries after the diversion to 23. Compare the last monthly passage with the unchanged map. A traveller relying on the old landing must wait one day to locate the new crossing or return according to the wave rule. |
| What grew back? | Set shift to zero and use Woodland. Compare a control with Fire day 31, running both to day 90. | The default wooded cell lost 655 units. At day 60 the surviving trees grew 16 units. Look for the first recovery cause, forest age and monthly animal movements separately. |

**Weather, species and events** contains the weather seed, rain, wind, temperature change, groundwater contribution, wet-season days, erosion, competition, habitat, predation and disturbance. Blank starting populations inherit from the habitat. Zero means absent. Only the named neighbouring source can supply new prey. Withdrawal and harvest describe external pressure. Neither creates a resident or begins the human calendar.

A scheduled fire requires wood. A channel change requires moving water, deposited sediment and an adjacent lower alternative. The missing seed source event deliberately fails. Inspect the reason at the committed date, then resume explicitly. No failed event can grant the missing input.

## How to read the accounts

- There are 360 days per trial year. A step covers one day, 30 days or 360 days. A target is an absolute day up to 360,000. Speed controls the number of steps per update. The day boundaries remain the same.
- Rain and inflow above 18,000 µm combined trigger four equal-time intervals within a day. Each interval accounts for opening water, rain, incoming flow, evaporation, withdrawal, runoff and closing storage. Excess water in a closed basin enters deep storage. One millimetre equals 1,000 micrometres.
- The starting survey provides climate, standing timber, prey, soil depth, finite mineral stock and annual discharge. Groundwater is a scaled local contribution derived from that discharge. These are illustrative cell-scale equations. They do not reroute an entire country's weather, rivers and food webs.
- Soil loss accumulates before rounding. Eroded material moves through suspended sediment, deposition and export. The supplied shift date triggers a constrained diversion test. It is an authored event, not a predicted historical date.
- Monthly wood, prey and predator accounts balance openings, growth, births, deaths, harvest, arrivals and departures. The passage test uses simulated minimum depth, peak current and obstruction at the old reach. Future months remain unknown. The earlier valley planner still supports separate prescribed observations.

## Recover a date

Set a writable checkpoint folder. **Pause and save** and the earlier of five years or 15 minutes of running time write a new .natural file. **Verify checkpoints** checks file integrity, source geography and deterministic replay. Only verified matching terrain can resume. The view compares the last matching date with the current run. A fresh process cannot infer how far an interrupted unsaved session advanced. Damaged files remain available for inspection.

**Resume selected** reconstructs the calendar, including the current partial month, from the accepted inputs. It checks the resulting state and phase history. To transfer the geography along with the trial, adopt it and use **Reuse → Natural**.

The executable checks are in [NatureChecks](tools/NatureChecks/Program.cs). The [history guide](HISTORY.md) covers the next steps.
