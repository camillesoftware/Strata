# Story 1.1 · Survey verification

**15 December 2026 · In progress.** [Story and remaining criteria](1-1-inspect-a-reproducible-planet.md) · [Run guide](../../SURVEY.md) · [Original crossing brief](../planning-artifacts/implementation-readiness-report-2026-12-15-post-ux.md#reproducible-crossing-for-013)

## A · Before the port

The earlier atlas sampled a coastline without a local walking verdict. The additive [survey atlas](../../survey.html) now shows an uncertain dashed connection until the player checks the local grid. The prototype checks preceded the native implementation. The original atlas, settlement-only preparation tool, documents and saves are intact.

For survey `1/5062/-8/-126.75`, the 720-wide sample has two dry heights of 16 and 52 m. The 1440-wide footprint gives −4, 359, −178, 142, 14, −26, −61 and −277 m in row order. Land touches diagonally. Those shared-edge tests cannot establish walking access.

| Local query | Evidence and interpretation |
|---|---|
| 29000 → 51000 and reverse | Exhausting legal eight-neighbour steps reached 31,799 cells from the first endpoint and 28,528 from the second. Cell 32200 at −6 m illustrates the sea barrier. The search establishes disconnection inside this boundary. |
| 11220 → 6474 | All 54 steps legal, total 1,375 minutes. The route matches the stored travel time. It represents a possible corridor. |
| Move centre to −8°, −126.25° | New identity. Inspection left the original bytes intact. |

No player comprehension session was conducted. Keep the human explanation check open for 01.3.

## B and C · Hosts and preservation

Windows build 26100, Intel Core i9-13900KF, 32 logical processors visible, up to eight parallel sweeps. Node 24.13.0, SDK 10.0.102, .NET 10, Godot 4.8 stable .NET 6b1d9928d. A fresh directory containing just source and project files built both hosts with an empty package cache, local package sources and zero warnings or errors. The standalone solution excludes the client. Godot uses its four bundled packages. A temporary editor copy was used for validation.

| Seed 5062 | Suggested cell | Sites | Corridors | Annual input = output, thousand m³ |
|---|---:|---:|---:|---:|
| Rift | 35790 | 28 | 52 | 10,425,971 |
| Basin | 43055 | 28 | 57 | 1,481,810 |
| Ocean | None | 0 | 0 | 0 |

Both archived areas reopened at 1× and 1 km per cell with zero residents and zero built roads. The client also opened newly generated copies from the CLI. The native v1 reader accepts canonical physical output only. It verifies against regeneration before display. Browser downloads matched the archived bytes. On Windows the new JavaScript CLI links a verified stage to a fresh destination. Injected interruption, a competing writer and occupied paths left existing files intact. The native generator uses exclusive publication after flushing and checking its staged bytes. The interruption injection covered the JS writer only.

| Check | Result |
|---|---|
| `node --test` | 98 passed, including eight new crossing and publication tests |
| `node --test tools/verify-surveys.js` after Release build | Seven passed. Both archives, isolated ocean, seed zero, tiny coordinates, a midpoint, the date line and small exponents matched JavaScript bytes. |
| `node tools/check-atlas.js` | Headless Chrome passed keyboard and pointer checks, accessibility tree ordering, labels, focus return, zoom, 200% reflow, contrast option, remapping, download, reimport and bad-file recovery. |
| `tools/check-native.ps1` | Independent CLI output read by headless Godot. Both fixture summaries, map selection, layout, controls, stale response rejection, pin, lock and rule effects passed. |
| Prior files | All 602 baseline paths matched their recorded SHA-256 values. That baseline includes the completed UX pair. |

## D and E · Design assumptions in this slice

- Seed 5062 and the archived rift centre provide a repeatable first run. Changing a location preset keeps the seed. A world value applies to the current physical survey unless pinned at region scope. A locked field retains its effective value. Unlocking preserves the pin. Undo restores the preceding rule state.
- Preview bounds are initial design choices. Separation scales the coastal field from 50–150%, sea level spans −500 to 500 m, relief 25–200%, and fault strength, sedimentary cover, soil depth, ore grade and deposit size 0–200%. Grade changes mineral eligibility. Deposit size scales finite stock. These are simplified gameplay parameters, pending calibration.
- Tested each field independently. The original rift showed no change from fault strength. The same seed's fault zone, setting 10, showed a measurable response. A zero override remains distinct from inheritance. The effect summary compares eight measured fields on matching geography. Moving the centre clears cross-survey comparisons.
- A single generation worker publishes only the latest request. The map keeps its zoom. Nonstandard terrain has a separate preview identity. A v1 file cannot encode the rule hierarchy. Edited setups and remaps are session-only in this slice. Persisting them with versioned metadata belongs to 01.2.

## F through H · Timing and access

**16 December follow-up** · [Render log](../../releases/Strata-Villages/render.log). With an offscreen 1920 × 1080 OpenGL window on an RTX 4090 and i9-13900KF, 100 loaded selections through Godot FramePostDraw measured 11.070 ms median and 12.091 ms p95 against 250 ms. This measures the rendered application frame. Display scanout and assistive speech remain unmeasured. Keep the accessibility exit open.

Five separate Release CLI processes generated setting 5 using seed 5062. Fresh destinations, ordinary OS cache and background load. Timings in milliseconds. Preparing includes water validation. Publication includes serialization, staging, flush, readback and publication. Whole process includes startup. No rendering occurred.

| Run | Prepare | Publish | Whole process |
|---|---:|---:|---:|
| 1 | 994 | 251 | 1428 |
| 2 | 1455 | 225 | 1815 |
| 3 | 1286 | 252 | 1650 |
| 4 | 1157 | 245 | 1572 |
| 5 | 871 | 260 | 1287 |
| Median | 1157 | 251 | 1572 |

All five hashes matched the archived rift. Generation was below the 30 s median target here. In the integrated headless client check, 100 loaded selections had a median of 0.0740 ms and p95 of 0.1017 ms for inspector updates. Time through the next process frame had p95 of 6.9184 ms. These are local CPU and event-loop measurements. The 250 ms player-visible latency criterion still needs a displayed frame.

The client checked actual control sizes at 939, 940, 1279 and 1280 effective pixels with 100% and 200% text. It also checked visible target names and minimum height, Options focus return, a reserved key conflict, remapped comparison, arrows, coordinate entry, site selection, click and Shift-click equivalence. The browser check covered additional narrow widths down to 390 px. The decorative download arrow was removed from the accessible name.

**Remaining exit checks.** With a visible Windows client and assistive output, check spoken reading order and changes, texture contrast, focus, expanded translations, density choices, rendered latency and player explanations. No window was opened for these checks. The larger physical extent, exported clean-PC run, edited setup persistence and history systems remain outside this proof. Keep the story in progress until the relevant accessibility and rendering evidence exists.
