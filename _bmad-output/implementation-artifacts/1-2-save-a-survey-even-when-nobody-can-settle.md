---
baseline_commit: NO_VCS
---

# Story 1.2 · Save a survey even when nobody can settle

Status: in-progress

## Story

As a creator I want to preserve the physical world with its rules even when it cannot support a settlement, so that I can reopen or transfer the same land.

## Acceptance Criteria

- **A.** **Given** a restricted preset, **when** I open Discovery, Selection and World builder separately, **then** Discovery hides geographic results, Selection exposes permitted geography and World builder exposes permitted edits **and** a hidden fact is absent from summaries, accessibility text and filenames.
- **B.** **Given** two equal-priority edits and a lock, **when** I order the edits, try changing the lock and save a permitted seeded override, **then** ambiguous or locked changes are blocked before publication **and** reload retains the chosen order, declared range, seed, resolved values, units, boundaries and versions.
- **C.** **Given** seed 5062 setting 0 with valid physical data, **when** I save to a fresh path using the CLI and reopen in the atlas, **then** the CLI reports a successful physical save with a separate no-connected-start warning **and** the reopened survey has zero sites, corridors and inhabitants, unchanged rock, elevations and water, and no enabled settlement start.
- **D.** **Given** an existing verified file, **when** I request an occupied destination, interrupt a second write or supply corrupted physical input, **then** the error identifies the failed operation and offers a safe new location or recovery **and** both previous files remain byte-identical to their prior versions and incomplete data never appears as a completed save.
- **E.** **Given** an exported physical package, **when** I preview it on a second offline PC, **then** a compatible copy opens with the same identity, positions and routes **and** missing content or incompatible rules stop import before any mutation.

## Tasks / Subtasks

- [x] A · Enforce the local visibility choice and the saved ceiling. Scrub prior terrain, pins, messages and assistive text. Verify concealed and read-only sessions.
- [x] B · Save versioned field ownership, constraints, ordered seeded overrides and resolved values. Reject conflicting order or prohibited edits, including after reload.
- [x] C · Generate seed 5062 setting 0 through the native CLI. Reopen its physical data in the atlas and keep the empty start warning separate from success.
- [x] D · Stage a verified new file. Test interruption, occupied targets, corrupt inputs and retained prior context.
- [x] E · Verify self-contained offline transfer, missing and incompatible content, identities, coordinates and routes in separate local processes.
- [ ] E · Repeat on a second offline PC and record the machine and comparison results.

## Dev Notes

Use the working physical path from [1.1](1-1-inspect-a-reproducible-planet.md) and its [verification record](1-1-verification.md). The original JS preparation tool deliberately declines an isolated start. Preserve it, the v1 contract, and the archived worlds. Keep the visible Windows checks of 1.1 open. Its generator and headless client provide the starting point for these independent checks.

### Project Structure Notes

Keep the setup in Contracts and Core, physical evaluation in Simulation and the manifest, verification and exclusive publication in Storage. The Generator and Godot hosts share the same contract. Reject unknown rules, invalid grid data and incomplete imports before changing the loaded document. Keep the last valid survey available on failure. Restrict visibility at the data boundary and prevent a stale request or theme refresh from restoring hidden results. Check the neutral filename, keyboard targets, live text, errors and comparisons. Only publish a complete physical package. Preserve the independent v1 route for existing users.

### Project Context Rules

Target .NET 10 and the separate offline Godot 4.8 .NET project. Use the project’s existing build and Node checks. Compare both 5062 fixtures and isolated land, test an explicit seed of zero and run failures under unique temporary paths. Never mutate a source to demonstrate recovery. An additional process on the same host is only a rehearsal for cross-PC transfer.

### References

- [Requirements and source mapping](../planning-artifacts/epics.md#story-012-save-a-survey-even-when-nobody-can-settle) · [project context](../project-context.md) · [architecture](../game-architecture.md#local-generation-and-portable-worlds)
- [Creation and handoff](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/EXPERIENCE.md#world-creation-and-progressive-disclosure>) · [visual contract](<../planning-artifacts/ux-designs/ux-rpg game-2026-12-15/DESIGN.md>) · [GDD](<../planning-artifacts/gdds/gdd-rpg game-2026-12-15/gdd.md>)
- .NET API references for [duplicate-property handling](https://learn.microsoft.com/en-us/dotnet/api/system.text.json.jsonserializeroptions.allowduplicateproperties?view=net-10.0) and [file publication](https://learn.microsoft.com/en-us/dotnet/api/system.io.file.move?view=net-10.0).

## Dev Agent Record

### Agent Model Used

Codex

### Debug Log References

See [verification results and offline measurements](1-2-verification.md). The integrated check writes logs to a new temporary directory per run. The offline bundle and verification script contain the reference cases for the second machine.

### Completion Notes List

- Added a separate package format with canonical physical data, versioned setup and checksums. Original v1 workflows retain their prior meaning.
- Selection is the default. A local view can reduce the saved visibility. Discovery hides results at the application boundary. Packages are readable data, without encryption. The protected shoreline preset is an initial restricted example.
- Explicit positive order resolves competing regional draws with the highest order active. The recipe and native UI use the same validated draft. Scope is the current physical region. Edits use integer units. Undo history remains local.
- All local checks passed. The extracted transfer kit ran independently of the repository on this PC. A second offline PC has not been tested.

### File List

- `_bmad-output/implementation-artifacts/1-2-save-a-survey-even-when-nobody-can-settle.md`
- `_bmad-output/implementation-artifacts/1-2-verification.md`
- `_bmad-output/implementation-artifacts/sprint-status.yaml`
- `_bmad-output/strata-offline-check-1.2.zip`
- `SURVEY.md`
- `SURVEY-PACKAGES.md`
- `src/Strata.Contracts/SurveyPlan.cs`
- `src/Strata.Core/SurveyDraft.cs`
- `src/Strata.Core/SurveyRules.cs`
- `src/Strata.Storage/PhysicalFile.cs`
- `src/Strata.Storage/SurveyPackage.cs`
- `src/Strata.Generator/Program.cs`
- `src/Strata.Generator/PackageCommands.cs`
- `clients/godot/SurveyView.cs`
- `clients/godot/SurveyMap.cs`
- `clients/godot/SurveyTransfers.cs`
- `clients/godot/TransferChecks.cs`
- `tools/PublicationChecks/.gitignore`
- `tools/PublicationChecks/Program.cs`
- `tools/PublicationChecks/PublicationChecks.csproj`
- `tools/check-native.ps1`
- `tools/prepare-transfer.ps1`
- `tools/verify-offline.ps1`
- `tools/verify-packages.js`
- `tools/example-survey-rules.json`

### Change Log

- 2026-12-15 · Implemented physical package save, verified preview, recovery, visibility and rule persistence. Added deterministic publication tests and a portable check bundle. Awaiting independent hardware evidence for criterion E.
