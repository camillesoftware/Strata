# Regional detail and unattended history

Use **History and scenarios → Experiments → Regional detail and recovery** in the World builder.

## Follow a carrier

Open a market copy. Inspect it in detailed or grouped mode. Compact graphics changes the text shown for the lot. Playback batches one, four or sixteen days at a time and checks each day. Travel time is measured from dispatch until receipt or recorded loss, even when the current trial starts mid-journey. The grouped record references the same shipment and can report only its recorded carrier, custody, costs, debt and receipts.

Preview Maximum fidelity, Balanced, Lightweight or six custom review intervals of 1–30 days. Preview lists the baseline number of reviews per 30 days, retention, planning horizon and reasons to reconsider earlier. Enter a new name to try a change. The first affected day is the next daily scheduling decision. Switch between the parent and child to compare results.

| Preset | People | Animals | Vegetation | Markets | Water | History |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Maximum fidelity | 1 | 1 | 1 | 1 | 1 | 1 |
| Balanced | 1 | 3 | 7 | 2 | 1 | 7 |
| Lightweight | 7 | 14 | 30 | 7 | 7 | 30 |

The regional experiment uses a simplified grazing and regrowth calculation. Between reviews it keeps the previous rates. Population, cargo, downstream water and receipt counts are sampled from the opening or current state. The market remains responsible for payments and transfers. The displayed planning horizon describes each regional review. This experiment does not replace terrain generation, individual biographies or the full food web.

## Continue a country

Choose a target through year 400. Optional stops include shortage, a departure, a death, spoilage or a decline in districts retaining a method. A year is the smallest simulation step. A stop reports all applicable reasons in that year. With 500 natural years and compatible land the runner uses 20 km square districts. Other openings use the adopted regional population and resources. Both use 8% annual storage loss.

Each completed five years or 15 elapsed minutes since the last publication, whichever comes first, triggers a checkpoint. Manual pause and a valid stop save immediately. Each publication receives a new numbered file. On a storage failure retry the same snapshot once. A validation failure blocks further writes on that run. A periodic checkpoint continues automatically during live simulation. Save before leaving the active experiment or changing terrain.

For recovery, first open the matching terrain. **Recover selected file** reads the exact path. **Inspect latest verified checkpoint** searches the chosen folder across runs on this terrain, using file modification time. An invalid or unreadable file stays in place. Incomplete staging files are ignored. If you moved files or have several histories, inspect the chosen path, date and conditions before continuing. Recovery leaves the clock stopped. Choose a target after the recovered date, then **Resume with conditions**. The continuation uses a fresh series of names so a damaged or later file remains untouched.

The [16 December verification](tools/ScaleChecks/LONG-HISTORY.md) covers fresh processes after three forced exits, six long histories with one environmental reading per inhabited district, and an [offline transfer kit](releases/Strata-History-Transfer-2026-12-16.zip).

## Measured check

Run `dotnet run --project tools/DetailChecks -c Release`. Windows 10.0.26300, Intel family 6 model 183, 32 logical processors, SDK 10.0.102. Seed 5062 used a 200 × 140 km survey, 500 natural years and 70 districts. Reed made one delivery. Lightweight took 22 regional evaluations compared with 186 at maximum fidelity through market day 32.

| Interruption | Restored boundary | Read and validate |
| --- | --- | ---: |
| Discard unsaved years after the five-year threshold | Year 5 | 15.053 ms |
| Discard unsaved years after an injected 15-minute clock advance | Year 6 | 9.732 ms |
| Interrupt the next save before publication | Year 7 manual pause | 6.639 ms |

All three timings were below 60 seconds for restoring an explicitly selected local file through availability of its annual reading. The test simulates interruptions within the console process. It excludes OS or application restart, file selection and Godot rendering. It verifies the resumed year-30 state against uninterrupted simulation, retained damaged bytes, refusal of a second retry, four independent stops and a simultaneous stop with failed validation. The fixture folder held 99,487 bytes including the seven-byte corrupt sample.
