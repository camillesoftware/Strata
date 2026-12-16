# Two banks

In World builder, choose a landscape, open **Two banks · founders**, then **Preview census**. The arrival calendar has 360 days per year. Natural years come from the selected land. Human years 1–20 precede scenario years 1–100. Preview year 1 for the 12 incoming forager households and year 6 for the 20 farming households. Choose year 5 day 359 to inspect the second convoy at departure. **Use this population** passes the current census to settlement planning. Quick edits apply to one selected wave per preview. Blank household food days inherit the group value.

## Full rules

The JSON editor shows the last loaded version 1 draft. Apply validates the complete document. Copy it to retain a scenario beyond this session. A port with source `Snapshot`, human year 21 and zero travel days declares a present with unknown prior owners. A generated port uses the selected cell's water, prey, woodland, household workers and annual seeded weather. Shortage can leave empty plots. Requiring occupation blocks adoption. New trials retain failure records.

For an exact one-person wave set `Homes` to 1 and `Authored` to true. Replace its `Pins` value with the following array. Slots start at one. An empty parent explicitly means unknown. A named parent must be in the same wave and at least 16 years older. In sampled mode omitted properties inherit or draw from stable per-slot samples.

```json
[{"Slot":1,"Claim":"kiln","People":[{"Slot":1,"Id":"Ren","Age":34,"Sex":"F","Health":80,"Parent":"","Aptitude":90,"Skill":"Pottery"}]}]
```

Set `Priority` to a calling with `CouncilConsent` true. Claims of `field` or `kiln` allow access only with physical inputs. Work points are estimates. Each household receives a 5 × 5 lot of 2 m squares with an open lane, shelter, door and yard. The placement trial assumes clear ground and counts coastal gathering journeys. It does not simulate construction or refine terrain below survey resolution.

## Accounting and limits

Each neighbour's sending inventory is its explicit outbound manifest plus a retained food reserve. External stock is declared at the boundary. Packed portions include travel meals, one per person per elapsed day. Cargo estimates use 1 kg per portion, 3 per seed lot, 50 per animal and 2 per tool. A closure triggers `Wait` for `ClosedDays` or a full return trip. A transit event with `Day`, `Id` and `BornTo` records birth before the day's meal. Omit `BornTo` for death. Arrival and source totals derive from a single custody record. Preview replay holds settled balances and occupations at founding values after arrival. Later economics run separately.

Run `dotnet run --project tools/FounderChecks -c Release`. The fixture verifies both waves, scope resets, kin validation, priority, traces, adverse starts, dated provenance, meals, custody, closure and return. It produced 48 opening residents and 108 in human year 26 in 26 passing assertions. Actual opening counts vary by landscape.
