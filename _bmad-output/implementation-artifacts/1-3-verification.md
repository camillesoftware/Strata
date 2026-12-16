# Story 1.3 · Crossing and survey scale verification

15 December 2026 · [Story](1-3-distinguish-an-apparent-land-bridge-from-a-walking-route.md) · [Run guide](../../CROSSINGS.md) · [Examples](../strata-crossing-examples-1.3.zip)

**Ready for story review.** The scripted checks cover acceptance criteria A–E. Epic 1 remains open. No people were recruited and no comprehension result has been inferred. [The study sheet](crossing-playtest.md) records the outstanding four-of-five measure. The live access checks in [1.1](1-1-verification.md) and the second-PC transfer in [1.2](1-2-verification.md) also remain open.

## A–C · Evidence and identity

- At −126.75°, coarse samples 140506 and 141226 at −7.75° and −8.25° read 16 m and 52 m. At 1,440 px, columns 212–213 on rows 391–392 read −178/142 m and 14/−26 m. The two dry cells touch diagonally. The query uses the active planet and terrain rules. It never adds an edge to the walking graph.
- In `1/5062/-8/-126.75`, the search from 29000 to 51000 exhausted 31,799 reachable cells. Reverse search exhausted 28,528. The illustrative barrier at 32200 is sea at −6 m. A blocked endpoint and two disconnected walkable endpoints have distinct results.
- The 11220 → 6474 path has 54 legal steps totalling 1,375 minutes. The walk crosses a window cut on 7639 → 7240 in 30 minutes. The original rift's separate single-edge costs were 33 minutes on 6021 → 6421 and zero (blocked) on 14537 → 14538.
- The package round trip preserved the route and the full source bytes. Staging a centre left the survey unchanged. Generating at −8°, −126.25° produced `1/5062/-8/-126.25`. The first package still opened. Switching to Discovery cleared the route, samples, map texture, comparison, inlets and edge details.

## D and E · Borders and water

The headless Godot check used 1× → 2× → 4× and 1× → 8× → 4×, clicking the target from a neighbouring cell each time. It checked both poles, the longitude seam, the barrier and the last cell of the large region. Near the date line, consecutive cells 14099 and 14100 on the 200 × 140 grid read 179.995503° and −179.995503°. Cell numbering never wraps across a row.

In the strait survey, 70 drainage links cross column 40 eastward carrying 97,256 thousand m³/year. Another 77 cross westward carrying 107,379. The 25 × 20 km window starting at column 28, row 13 has 498 km² of land and 2 km² of sea or lake. Runoff 39,158 plus 11,227 incoming from 16 links equals 50,385 outgoing and sinks, all in thousand m³/year. The largest inlet 8427 → 8028 carries 5,724. The sea-bounded island mask contains eight cells. The overlapping rectangle example counts 650 distinct cells.

These are linked subregions of one authoritative projection and drainage solve. A boundary crossing outside the saved grid stays unknown. Independent geographic projections have no inferred adjacency. Bounds are inspection and route filters. The stored grid remains whole.

## Physical scale and timing

Windows PC, Intel Core i9-13900KF, 32 logical processors, .NET 10.0.2 Release, Godot 4.8 .NET headless. Each size ran in a separate process with seed 5062 at −8°, −126.75°. Each process retained its source during verification. Peak values are process working sets measured through reload. Times are individual observations.

| Area | Generate | Save | Reload | Peak bytes | Package bytes | Sites / corridors |
|---|---:|---:|---:|---:|---:|---:|
| 28,000 km² | 242.92 ms | 32.45 ms | 160.92 ms | 85,344,256 | 2,621,865 | 16 / 25 |
| 240,000 km² | 676.52 ms | 94.24 ms | 404.66 ms | 360,173,568 | 22,668,453 | 28 / 50 |

| Windows | Adjoining cell pairs | Rock changes | Cross-window drains | Walking steps across cuts | Unknown outer outlets |
|---:|---:|---:|---:|---:|---:|
| 56 | 2,180 | 40 | 1,024 | 56 | 139 |
| 480 | 20,600 | 281 | 9,979 | 232 | 386 |

Both sizes retained all 35 arrays, identities, site records, route paths and costs. All subregion budgets balanced. Whole-survey annual input and output were 2,410,162 and 14,157,002 thousand m³ respectively. These physical runs contain no historical population simulation.

**Authoring latency.** Five fresh Release processes generated the default rift in 318, 331, 349, 348 and 330 ms, median 331 ms. Median publication was 69 ms and median whole-process time 449 ms. All hashes matched the archived fixture. A hundred loaded local searches had p95 3.77 ms. A hundred headless inspector updates had p95 0.1513 ms and p95 to the next process frame of 6.9350 ms. Screen presentation latency still requires a visible client.

## Reproduce

Run `node --test` for the 98 browser and JS logic cases and `tools/check-native.ps1` with the editor directory configured per [the build guide](../../SURVEY.md). The latter passed 12 Node cases, exclusive publication, crossing checks, both scale processes, and the Godot survey, transfer and crossing checks. SDK builds reported no warnings or errors.

The [examples ZIP](../strata-crossing-examples-1.3.zip) contains three Selection packages and no executables. All were independently extracted, compared byte for byte and reopened. ZIP SHA-256 is `B4BD7329DC70AA6A2556B3AB11C27233B16399DFE75CFE7B185DB1C7E6EE016A`. The 400 × 200 payload matches the original JS digest `5b127b1cd9387755ba6bd6a2768254bf9731351d9738d1bef8ca396899934444`.
