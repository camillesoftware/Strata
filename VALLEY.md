# Shape a working valley

In the [native survey client](SURVEY.md), choose **World builder** and **Generate land**. The **Valley workshop** appears under the local map. The following route uses the default 400 × 200 km rift at seed 5062. Other surveys have different cells.

## Find a plain

Choose **Find a plain → Rank plains**. The first result is cell **38531**. Metal ore at **37327** is 5 river km upstream. The walk takes 164 minutes. Choose **Inspect plain** to select it. Try **Prefer low bank** and rank again to see cell **53531** rise to first place.

- A plain occupies one dry, walkable 1 km² cell, drains directly to an adjacent channel and stands above it. Slope must be at most 3% and flood score at most 60. Metal ore needs remaining stock and a stream or river at the deposit or its immediate outlet.
- Channel length counts diagonals as √2 km. Walking time uses the separate local crossing graph. Walking limits also constrain which banks and channels enter the search. A failed hard requirement can suggest a different site or a different river distance. Inspect the suggestion before changing the requirement.
- The top ten distinct plains are sorted by fit. Start at 100, subtract 10 per km of distance error, 15 for an allowed blocked walk and 20 for missing a preferred landing. A low bank rises at most 8 m, with slope at most 2% and flood score at most 40. Check boat passage separately.

## Compare two alternatives

Return to **38531** on the parent, then choose **Shape a watershed → Lock parent selection**. A and B share this anchor. The parent map and its walking routes always show the original. Search and boat checks follow the active version shown in the workshop.

| Step | Draft A | Draft B |
| --- | --- | --- |
| Choose an edit | Regenerate ring | Shape ground |
| Set the inputs | Seed 42 in Value | Cell 37339, radius 500 m, value −40 m |
| Preview change | Inspect the 2–6 km ring and the locked centre | Inspect the saddle and its drainage |
| Keep edit | Save new variant before switching to B | Compare both versions at the same cell, then save B separately |

The brush is a disc centred on a cell. A 20 × 20 sample grid estimates the fraction of each square it covers. That fraction scales the height change, rounded to whole metres. A −40 m stroke with a 500 m radius lowers this cell's **mean** by 32 m. The survey remains at 1 km resolution. The 100 m, 500 m and 2,000 m brushes do not add measured subcell detail. Use a larger value if the mean would round to zero. The coast, survey edge and lock are protected.

Select **Drainage**, **Soil**, **Floodplain**, **Habitat** or **Downstream uses**. Highlighted cells differ from the parent. **Next change**, numeric entry and the arrow keys give access to the same evidence. Shift moves ten cells. Compare the parent, selected draft and sibling in text. Uses include water supply, fish, farming, grazing, movement and candidate site catchments. No settlement has been founded.

**Require drainage** checks a hard outlet condition. For example, requiring 37339 to drain to 37340 meets an uphill ridge. Try lowering the saddle or choosing the natural outlet. **Cancel preview** discards a trial. **Undo** or Ctrl+Z outside text entry cancels a preview or removes the last kept edit in this draft. To choose a new anchor, save the versions you need, undo all edits in both slots and choose **Release unused lock**.

## Stock, water and files

**Initial stock limit** caps a known deposit. **Extract stock** subtracts units. Only **Maintain stock floor** can replenish extracted units during later edits. Set the floor to zero to end the intervention. Each variant supports up to 128 edits.

Water is in thousands of cubic metres per year. At each known outlet, incoming water plus local runoff equals outgoing water plus the change in storage. Storage change is zero for this equilibrium survey. A lake's spill elevation does not supply a time series. The boundary retains its surveyed inflows and exits.

Choose a writable **Save folder** in **Saved surveys**. Use **Save new variant** in the workshop for each draft. The regular **Save new copy** saves the parent survey. Each new `.valley` file embeds the parent and records the anchor, ordered edits and first effect at creation, before the first day. The reader reproduces the terrain and checks its digest and every catchment's balance digest before offering to open it.

In World builder use **Saved surveys → Verify file → Open verified copy** to reopen a variant as A. Opening replaces both in-memory drafts. Save both first. A cancelled or failed import leaves the current survey intact. Discovery and Selection cannot open a variant.

## Check a seasonal boat route

**Boat route → Example route** loads prescribed monthly observations. On the original rift it follows **70 → 471 → 472 → 473**. With 0.50 m draft and 0.20 m clearance, January at 0.70 m passes. **All year** reveals April at reach 2, where 0.69 m fails. **Show first issue** opens the exact row. Change the depth to 0.70 m and **Apply row**. Then try a current above 1.20 m/s, an obstruction, a missing reading, or no crew.

Custom routes start with unknown readings. Enter the upstream channel cell and reach count, then **Trace by cell**. Enter months in voyage order. Each month checks every reach from upstream to downstream. A known block and missing evidence are reported separately. A physically suitable route still requires a vessel and crew.

Readings are session-only planning inputs. Applying a different route replaces them. A failed trace or cancelled terrain preview preserves applied observations. Saving a valley does not store monthly readings or advance time.

See the [Epic 2 checks](<_bmad-output/implementation-artifacts/2-verification.md>) for reproducible evidence.
