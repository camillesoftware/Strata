# Offline history campaigns

A campaign runs on your own computer in Node.js. It simulates a shared past, saves the present, then advances each future independently from that checkpoint. No browser, server or live assistant session is needed.

## Try it in PowerShell

From the project folder, start with a bounded run.

```powershell
node campaign.js campaign.json my-world --steps 10
```

The supplied Edrin example advances from the end of year 25 to the end of year 35, then pauses. Repeat the command to advance ten more years. To finish all remaining stages, run the following command and leave the process running.

```powershell
node campaign.js campaign.json my-world
```

The computer needs to stay awake. Checkpoints are written every 25 simulated years in this example. A step is one calendar year of one branch, including its twelve monthly markets. The budget counts across stage boundaries. The example requires 500 steps from scratch, comprising 300 past years and two 100-year futures. Runtime depends on the size of the world and its history.

The output directory contains three ordinary saves once complete. Open any of them with **Open save** in [Generations](generations.html).

| File | Meaning |
| --- | --- |
| `present-325.json` | The shared starting world, before the branching event. |
| `reference-425.json` | The reference history with no new intervention. |
| `alternate-425.json` | A separate future with a new local magical source in Fallrest in year 326. |

Select **Keep reference** in the viewer before opening the second future to compare the runs. The present save contains no inputs or results from either future. The campaign folder itself contains the plan and both outcomes. Only distribute the present file to players who should not know future events.

## Configuration

Copy [campaign.json](campaign.json) to experiment with your own settings. Choose a separate output folder for each plan.

- Omit both `land` and `from` to use the bundled Edrin survey. Use `"land": "region.json"` to use a survey from `prepare.js`. Use `"from": "present-325.json"` to continue a compatible Generations save. Input paths are relative to the configuration file. A compressed interim checkpoint is also a valid `from` input.
- `settings` supplies the [Generations rules](GENERATIONS.md) before households are generated. The campaign enables the society layer. Imported saves keep their existing people and historical settings unless changed explicitly. The history seed is fixed once generation has started.
- `present` is an absolute year, at least 26. An imported save can start on or before that date. `interval` defaults to 25 years measured from the beginning of each stage.
- Top-level `events` occur after the starting year and through the present. Events already queued in an imported save remain part of that world and pass to both futures.
- `reference` is required. `alternate` is optional. Each future takes a target `year` strictly after the present and can have its own `settings` and `events`. Future events must fall after the present and through that branch's target year. Site IDs must exist in the chosen country.

## Resuming safely

Run the same command with the same output folder. You can change or omit `--steps`. A completed campaign verifies the final checkpoints and exits. Repeated commands do not rerun completed years or apply an event twice.

- Use a new or empty directory on a local filesystem supporting hard links, such as NTFS. Use one writer per output folder.
- The runner locks the campaign identity in `job.json`, including its configuration, source data fingerprint and simulation code fingerprint. Keep the input files and engine unchanged for resumption. To change rules or settings, start a new folder from a compatible checkpoint.
- Interim saves use gzip compression and end in `.json.gz`. Each final save is uncompressed. Checkpoints are complete copies. Disk usage grows with the number of checkpoints and the history length. A larger interval reduces disk use but increases the work lost if interrupted.
- The runner flushes each temporary file before linking it into place under a new name. It never replaces an existing checkpoint. Keep the matching `.sha256` sidecars. Their digests cover the campaign identity, filename and uncompressed contents. A mismatch stops the run.
- If interrupted, run the command again. Work since the last committed checkpoint may have to be recalculated. Leftover `.part` files are ignored. If a published save is damaged, a separate campaign can use an earlier intact checkpoint as its input.
- Each stage runs sequentially. The program must still fit the growing history and its JSON representation in memory. Extremely long runs can exhaust memory, available disk space or Node's maximum JSON string size. Check available space before an unattended run.

Run `node --test campaign.test.js` for short pause, resume, branching and integrity checks.
