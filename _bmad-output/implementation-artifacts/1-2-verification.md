# Story 1.2 · Physical package verification

15 December 2026 · [Story](1-2-save-a-survey-even-when-nobody-can-settle.md) · [Run guide](../../SURVEY-PACKAGES.md) · [Offline bundle](../strata-offline-check-1.2.zip)

**Local result.** All automated checks passed. The second offline PC is outstanding. The two processes and extracted copy ran on the same Windows machine. The story remains in progress.

## What was checked

| Criterion | Observed result |
|---|---|
| A · Visibility | A delayed result could not restore the map after switching to Discovery. The headless client cleared terrain, comparisons, site choices, previous path, summary and facts. Concealed preview, errors and output names excluded tested geographic identifiers. Opening a Discovery copy in World builder kept it concealed. Selection preserved geography without exposing the rule editor. |
| B · Setup | Ordered seeded rules, field units, zero overrides, locks and a protected shoreline survived reload. Rejected repeated order, missing seed, inverted range, edits to protected coast and changes to a locked region. Verified the protected preset cannot be removed from an imported setup. |
| C · Empty land | CLI generated 5062 setting 0 and the native atlas opened it with zero sites or corridors and disabled site selection. No residents or settlement start are created. The portable payload matched the entire JavaScript survey. The separate no-start warning did not change success. |
| D · Recovery | Injected interruption after flush, existing path and a racing publisher preserved two prior hashes, a competing winner and stage cleanup. A cancelled preview and a damaged file left the loaded survey, comparison and draft intact. No crash or power failure was induced. |
| E · Transfer | Three packages opened using only the extracted reader and the installed .NET runtime. Each regenerated physical payload matched its expected SHA-256 including coordinates, geology, water and paths. Rejected truncation, extra bytes, bad checksum, unsupported rules, missing base content and inconsistent dimensions. The last three checks recomputed the outer checksum. |

The [example recipe](../../tools/example-survey-rules.json) produced world soil depth 105%, draws of 27% and 120% in ascending order, effective locked depth 120%, protected coastline and a separate zero ore-grade pin. The exact recipe was exported and reopened.

## Reproduction

- `node --test` passed 98 tests. Both archived surveys passed the original JS verifier.
- `tools/check-native.ps1` passed 11 additional Node cases, the compiled publication checks, both Godot smoke paths and both builds. Godot reported `STRATA_SMOKE_OK` and `STRATA_TRANSFER_OK` with no visible window. A test initially expected the old path after changing modes. The corrected test checks that switching clears it and supplies the path again.
- `tools/prepare-transfer.ps1` built the example kit in a fresh directory. After compression and independent extraction, `verify-offline.ps1` reproduced all three results. The ZIP contains the framework-dependent verifier, the .NET assemblies and example packages. No user saves or absolute source paths are required.

### Extracted kit · local measurements

Windows 10.0.26300.0 as reported by the verifier, i9-13900KF, 32 logical processors, .NET 10, Release build. Times include launching the CLI, reading, verification and deterministic regeneration. One run per extracted package, in sequence. No rendering.

| Survey | Suggested cell | Sites | Corridors | Bytes | Import ms |
|---|---:|---:|---:|---:|---:|
| Rift | 35790 | 28 | 52 | 7,698,210 | 664 |
| Basin | 43055 | 28 | 57 | 7,760,817 | 549 |
| Ocean | None | 0 | 0 | 6,793,121 | 352 |

Bundle size is 2,340,641 bytes. SHA-256 is `03BDED7B85A49F658C39557926DAFAC1C285FE3601926E4C094CD4B8EBCFE46E`.

### Outstanding evidence

On a separate offline Windows PC with the .NET 10 runtime, extract the bundle, run the included verifier and record host, runtime, results and timings. The [verification script](../../tools/verify-offline.ps1) includes the reference digests. Do not infer independent hardware compatibility from this local run. The live accessibility and rendered latency checks from [1.1](1-1-verification.md) remain separate.
