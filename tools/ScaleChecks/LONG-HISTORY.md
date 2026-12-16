# Long history and recovery results

16 December 2026 · [Regional controls](../../DETAIL.md) · [Verified transfer kit](../../releases/Strata-History-Transfer-2026-12-16.zip)

## Procedure

Run [Export-Histories.ps1](Export-Histories.ps1) from a Windows checkout with .NET 10. It publishes the console tool and writes new `author` and `offline` directories under a unique folder. The first holds raw timings, every five-year checkpoint and the reference futures. The second holds the verification program, hashes, terrain and present-day files. The script also runs [Inspect-Histories.ps1](Inspect-Histories.ps1) from the offline directory. To repeat import on another machine use the [transfer guide](TRANSFER.md).

The measurements below use Windows NT 10.0.26300, Intel Core i9-13900KF, 32 logical processors, .NET 10.0.2 and 68,546,863,104 bytes available to the runtime. Four workers evolved the districts. Each generation and import started in a separate process. Measurements include ordinary system load and filesystem caching. They are single observations per configuration.

Generate each rift map on the 1 km grid. Divide it into 20 × 20 km districts, scanning each district north to south and west to east. Select the first stream or river cell. If none exists, select the first cell outside the sea and lakes. Each district with land runs its own 500-year daily natural history. Retain that district's final water and forest reading. A sea or lake district stays empty. Every district containing land starts with 100 people, five potters, two masters and 90 days of food. A quarter of starting forest comes from the local reading and the rest from the district mean. Water contributes to productivity. The benchmark uses the map seed for weather, 8% annual storage loss and one cohort per district.

The annual run saves sixty verified checkpoints per case, then exports the year-300 state. A separate author copy advances a further 100 years. The receiver loads the exported survey, verifies the year-300 checkpoint, simulates ten further years independently and compares its year-310 digest with the author’s digest. Each source file is hashed again. The original present remains unchanged.

## Population

| Seed | km² | Local histories | All districts | Start | Y25 | Y100 | Y300 | Imported Y310 | Reference Y400 |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 5062 | 28000 | 68 | 70 | 6800 | 9696 | 9973 | 9403 | 9644 | 9640 |
| 5062 | 240000 | 463 | 600 | 46300 | 65618 | 66400 | 63888 | 64403 | 64770 |
| 5063 | 28000 | 70 | 70 | 7000 | 7536 | 7550 | 7446 | 7542 | 7834 |
| 5063 | 240000 | 552 | 600 | 55200 | 60067 | 53755 | 57564 | 57280 | 58895 |
| 5064 | 28000 | 68 | 70 | 6800 | 8742 | 7919 | 8017 | 7867 | 8225 |
| 5064 | 240000 | 506 | 600 | 50600 | 67185 | 61520 | 61136 | 60313 | 60898 |

## Elapsed milliseconds

Physical includes finding the rift. Human includes scheduled saves, flushes and readback. Export covers the physical package and year-300 file. Reference covers the separate continuation and its save. Author total includes all those stages, without process launch. The last three columns report the receiver on the same computer after ZIP extraction. Import includes terrain regeneration and validation. The receiver total includes launch, import, ten years of continuation, hashing the continued state and process exit.

| Seed | km² | Physical | Nature | Human | Export | Reference | Author total | Import | Ten years | Receiver total |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 5062 | 28000 | 652.65 | 357.83 | 553.09 | 24.25 | 4.73 | 1596.79 | 297.27 | 5.14 | 383.34 |
| 5062 | 240000 | 918.71 | 1333.81 | 649.00 | 90.88 | 22.01 | 3017.57 | 834.36 | 8.26 | 923.55 |
| 5063 | 28000 | 501.28 | 320.09 | 570.12 | 34.51 | 6.38 | 1434.82 | 324.47 | 6.45 | 418.26 |
| 5063 | 240000 | 1213.89 | 1470.47 | 658.05 | 89.77 | 22.28 | 3459.83 | 810.11 | 7.87 | 895.14 |
| 5064 | 28000 | 601.12 | 312.89 | 542.43 | 31.83 | 4.79 | 1496.75 | 303.92 | 5.24 | 383.73 |
| 5064 | 240000 | 969.71 | 1538.27 | 656.48 | 95.53 | 23.64 | 3286.63 | 834.84 | 7.51 | 916.02 |

Per-decade timings average each stage across 50, 30 and 10 decades respectively. Stored bytes are exact file lengths. Peak working sets are per process in bytes.

| Seed | km² | Natural ms | Human ms | Reference ms | Physical bytes | Present bytes | 60 saves | Reference bytes | Author peak | Receiver peak |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 5062 | 28000 | 7.16 | 18.44 | 0.47 | 2730233 | 12256 | 738877 | 11766 | 121462784 | 70819840 |
| 5062 | 240000 | 26.68 | 21.63 | 2.20 | 22868645 | 96239 | 5795152 | 95598 | 358199296 | 259915776 |
| 5063 | 28000 | 6.40 | 19.00 | 0.64 | 2701124 | 11950 | 716940 | 11542 | 113741824 | 64663552 |
| 5063 | 240000 | 29.41 | 21.94 | 2.23 | 22936491 | 96155 | 5758120 | 95982 | 370917376 | 231596032 |
| 5064 | 28000 | 6.26 | 18.08 | 0.48 | 2688773 | 12194 | 733653 | 11758 | 116596736 | 69971968 |
| 5064 | 240000 | 30.77 | 21.88 | 2.36 | 22754801 | 96606 | 5820475 | 96354 | 363503616 | 255860736 |

## Verification and limits

All six generated histories and all six isolated imports passed. The greatest generator working set was 370,917,376 bytes and the longest generator time was 3.460 seconds, inside the 24 GB and 72-hour budgets for this workload. The six runs cover 1727 local natural histories. Individual biographies and every square kilometre evolving simultaneously are outside the measured model. The desktop trial uses the adopted natural history for its whole map. The distributed natural inputs are available in the benchmark through `LongHistory.CountryByDistrict`.

A first verification attempt wrapped the manifest array twice on Windows PowerShell 5. The resulting comparison falsely reported a mismatch. After correcting array handling, all six continuations agreed. Every one of the 23 files in the 11,916,644-byte ZIP matched the extracted copy. SHA-256 is `3559CE1222A544176720FBDB5A79877827B1AAAD231922040B8662FECCC52E3A`. A clean second PC, full individual scale, screen rendering and assistive output remain unmeasured by this check.

## Recovery after process exit

Run `dotnet run --project tools/DetailChecks -c Release -- --interruptions`. A dedicated writer process exits abruptly in each case. A new inspector process loads the physical survey, finds the newest valid checkpoint, checks the annual reading and continues to year 30. The reported time runs from inspector launch through exit, including the continuation. The comparison against a separate uninterrupted control is performed in the parent process.

| Last successful save | Forced interruption | Fresh-process elapsed ms |
| --- | --- | ---: |
| Year 5, five years | Two later years remained unsaved | 440.5 |
| Year 6, simulated clock reached 15 minutes | Two later years remained unsaved | 432.7 |
| Year 7, manual pause | Year-12 staging file flushed and verified, final name still unpublished | 429.9 |

All three continuations matched the uninterrupted country. The inspector ignored and retained the staging file until test cleanup. Timing includes command-line inspection on a 28,000 km² country. It excludes a computer restart and Godot rendering.

The ordinary DetailChecks run also exercises the instant before the 15-minute boundary, the exact threshold, the subsequent five-year boundary, explicit pause, simultaneous stop reasons, a single I/O retry, invalid readback, and continuation past a corrupted newer file. Run `dotnet run --project tools/DetailChecks -c Release -- --real-time` for an independent 15-minute measurement using the production stopwatch.

The real-time test completed on 16 December after **900.194 seconds** including readback. The runner advanced to year 1 and then polled with zero simulated years every 200 ms. The elapsed-time threshold produced exactly one checkpoint. The recovered year and serialized history matched. This run used an isolated Release publish while development continued. The timing logic was unchanged in the subsequent integrity and inspection updates.
