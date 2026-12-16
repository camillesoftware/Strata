# Play two lives

**Villages edition** starts with the atlas. To use this guide, open the separate resident session with `.\Strata.exe -- --resident` from the Windows directory. It goes straight to resident setup. The **Play** button described below applies to builds with resident controls enabled.

Open a survey in World builder and choose **Play · one resident**. Select the household role, trade, age, conditions and district. **Start at dawn** clears the resident's observations and inventory. **Retain life and leave** keeps that playthrough in the current session. Resume it from the list or begin a clean second life. Changes to the source history can clear these session copies.

Use W, D, S and A for north, east, south and west while the map has focus. Click a neighbouring square or use the direction buttons for the same step. The ring marks your position. The legend quotes movement time. Choose a local action and review its time and coin cost before confirming. Reading pauses time. Journal entries separate the date of the evidence from the time it was learned.

Configure type, contrast and density in Options before entering. **Controls and recording** changes movement bindings and sound during play. Assign four distinct letters in clockwise order from north. Local effects default to muted and share one volume selector. Captions remain visible. The district has no moving camera or music track.

An adopted branch shows its starting day separately from the district's elapsed time. Entry and access to an intact register require an adopted permit. A collapsed wall blocks everyone, including the finder. Local inspection can reveal that obstruction or a missing register. An item already lost or held elsewhere leaves an empty shelf and no second delivery. Without a supplied item, the two-life trial uses an authored Bank Office seal. The same seal supports the magic-off fixture. A clean trial without a branch uses the original open-door rules.

## Reproducible checks for creators

Do not show this section to first-time participants.

Run `dotnet run --project tools/LifeChecks -c Release`. The native suite passed 846 assertions, including nine branch and custody regressions. The 48 matched pairs cover three street layouts, four seasons, two terrain palettes and a relic or signed seal. The checks exercise the logic using each setting. They do not grade the rendered appearance.

1. On the ordinary street, visit the striped shop, ask twice, then read. Repeating the same witness yields one account. Examine the old landing immediately west of the planks. Follow the dated journal evidence, enter the sanctuary and examine the room.
2. In A, examine again and leave. Walk home, wait three full days, return to the shop and read. Explain the route and finish. The journal can establish what happened even when the resident missed the sale. The recovery objective remains incomplete.
3. In B, replace the second room inspection with recovery. Repeat the remaining steps exactly. The finder reaches an empty shelf. The shop ledger lacks that delivery. Explaining the route after recovery meets both objectives. A later resident sale has a separate receipt.
4. Retain both runs. **Creator · compare last two** requires matching starting facts, settings and elapsed minute. Inspect the original item's custody and the day-4 north watershed rainfall. Change magic through the originating setup and repeat with a signed seal.

The district is a compact authored investigation. A 200 m square costs three ordinary minutes on foot. The 5 km load trial represents a circuit and returns to the same square. An interrupted trip charges the selected elapsed minutes and leaves the resident at the original square. The game uses action time. Delegation records an obligation and payment in the district. It does not dispatch freight in a separate settlement run. The journal explanation checks collected evidence, so human comprehension still requires direct observation. District replay uses ordered actions within the session. It is separate from persistent history packages.

## Rendered trial

In the Villages edition use `.\Strata.exe -- --resident` for the optional resident setup. The ordinary launch remains in the world atlas. The separate `-- --render-trial` switch runs a timed automated route on fresh land and exits.

On 16 December 2026 the development client rendered offscreen with the Windows OpenGL compatibility renderer, RTX 4090 and i9-13900KF. The ten-minute route recorded 53,957 rendered frames at 1920 × 1080, 89.93 fps and 11.25 ms p95, with 1,649 steps, 165 crossings and 494 interactions. The rate cap was 90 fps. The timed build preceded the final archive layout and keyboard refinements. The exported client separately passed the headless remapped keyboard check at 200% type with reduced motion, high contrast, no sound, door focus, movement and ambient captions, a dated ledger and foundation evidence. A live user assessment remains open.

**Pending.** Start a visible 1920 × 1080 play session. Open **Controls and recording**, then **Start or stop recording**. Traverse both banks, revisit the shop and enter and leave the sanctuary repeatedly for ten minutes. Record the report before leaving. Early stop, headless display, a resolution change, no boundary crossing or fewer than two interactions make the trial incomplete. The recorder measures wall-clock frame intervals. The targets are at least 60 fps and p95 at most 16.7 ms. Repeat muted at 200% text with remapped keys, checking focus, captions, contrast and both room states.

| Build and hardware | Duration | Resolution | Steps | Crossings | Interactions | fps | p95 ms | Result |
|---|---|---|---|---|---|---|---|---|
| Pending | | | | | | | | |

## Unassisted playtest record

**Pending.** Recruit five first-time players and five different returning participants. Hide creator tools. Use one row per attempt and retain failures. Ask each participant for their own account before revealing any explanation. Record time to first clue in real minutes. Mark outcomes independently. The first cohort needs at least four correct crossing explanations and four correct supplier accounts. The second needs three recoveries with a correct explanation of the changed delivery, without a quest arrow.

| Participant and cohort | Attempt | First clue time | Crossing | Supplier | Recovered | Explained change | Failed approaches | Alternative explanation |
|---|---|---|---|---|---|---|---|---|
| No participants yet | | | | | | | | |

### Scoring the observations

Use the [first-use crossing prompts](_bmad-output/implementation-artifacts/crossing-playtest.md). In the same first group, ask where the shop item came from and which evidence supports the answer. Score a correct account when it connects the original location, finder and delivery using local evidence. Ask the separate returning group to change the outcome and explain what happened to the expected delivery. Require a successful recovery and an accurate explanation of the missing delivery. Do not show the walkthrough.

Run `node tools/score-playtest.js observations.json` on an observer's private JSON array. Each object requires an anonymous uppercase `code`, `cohort` of `first` or `replay`, `task` of `crossing` and then `supplier` for first-time participants or `interception` for returning participants, and an integer `attempt` starting at 1 per task. Record `clueSeconds` as elapsed seconds or null if no clue was found. Include nonempty `explanation`, `failedApproaches` and `alternatives` notes, using “none” where appropriate. The observer judges the booleans `correct`, `assisted` and `developerOverlay`. For interception also record `recovered` and `questArrow`.

Keep attempts in order and retain failures. Only first attempts score. The tool rejects duplicates and overlapping cohorts. It reports incomplete studies separately and counts retries without upgrading a missed first attempt. The unit tests use synthetic inputs only.
