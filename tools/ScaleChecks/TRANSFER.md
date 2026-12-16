# Strata · long history transfer

This read-only check needs Windows x64, PowerShell and a .NET 10 runtime. It needs no game installation, project files or network access. Extract the entire folder before running the check. Use a trusted copy and your normal local script policy.

From the extracted folder, run

```powershell
./Inspect-Histories.ps1
```

The script creates a new measurements folder under the local temporary directory. Supply `-OutputFolder` with an existing directory to keep the measurements elsewhere. It prints the location first. A successful check prints six PASS lines. Each measurement records the receiving computer’s processor, operating system, runtime, import time, ten years of continued simulation, population, peak working set and process time. Retain failed outputs and the unchanged source kit.

Three seeds each have a 28,000 and a 240,000 km² case. The cases contain a verified physical survey and a year-300 country checkpoint. The tool compares the imported ten-year continuation with a digest from an independently continued author copy and verifies the source files remain unchanged. No author logs, intermediate checkpoints or year-400 references are included.

The method uses one 500-year natural history for each 20 × 20 km district containing land, then annual human cohorts. Results describe this aggregate model. They do not measure individual biographies, a live rendering workload or a full environment simulation in every square kilometre.
