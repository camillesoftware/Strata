# Run from any folder. Set GODOT_DIR to the extracted Windows .NET editor folder.
[CmdletBinding()]
param([string]$GodotDir = $env:GODOT_DIR)
$ErrorActionPreference = 'Stop'
if (-not $GodotDir) { throw 'Set GODOT_DIR to the 4.8 .NET editor directory.' }
$env:GODOT_DIR = (Resolve-Path -LiteralPath $GodotDir).Path
$editor = Join-Path $env:GODOT_DIR 'Godot_v4.8-stable_mono_win64_console.exe'
if (-not (Test-Path -LiteralPath $editor -PathType Leaf)) { throw "Missing editor $editor" }
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$root = Split-Path -Parent $PSScriptRoot
$work = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ('strata-verify-' + [guid]::NewGuid().ToString('N')))
Push-Location -LiteralPath $root
try {
    dotnet build Strata.slnx -c Release --nologo
    if ($LASTEXITCODE) { throw 'Generator build failed.' }
    node --test tools/verify-surveys.js tools/verify-packages.js
    if ($LASTEXITCODE) { throw 'Cross-runtime checks failed.' }
    node tools/export-village-atlas.js --verify
    if ($LASTEXITCODE) { throw 'The village archive is stale.' }
    node --test tools/village-farmland.test.js tools/village-timeline.test.js
    if ($LASTEXITCODE) { throw 'Village farm accounts failed.' }
    dotnet run --project tools/PublicationChecks -c Release
    if ($LASTEXITCODE) { throw 'Exclusive publication checks failed.' }
    dotnet run --project tools/CrossingChecks -c Release
    if ($LASTEXITCODE) { throw 'Crossing evidence checks failed.' }
    foreach ($check in 'PlainChecks','ValleyChecks','BoatChecks','NatureChecks','BotanyChecks','FounderChecks','SettlementChecks','TeachingChecks','BranchChecks','LifeChecks','ReuseChecks','DetailChecks','ExperimentChecks') {
        dotnet run --project "tools/$check" -c Release
        if ($LASTEXITCODE) { throw "Native checks failed in $check." }
    }
    foreach ($shape in '200 140','600 400') {
        $dimensions = $shape.Split(' ')
        dotnet run --project tools/ScaleChecks -c Release -- $dimensions[0] $dimensions[1]
        if ($LASTEXITCODE) { throw "Scale test failed for $shape." }
    }
    dotnet build clients/godot/Strata.csproj --nologo
    if ($LASTEXITCODE) { throw 'Godot client build failed.' }
    $paths = @()
    foreach ($setting in 5,9,0) {
        $path = Join-Path $work.FullName "survey-$setting.json"
        dotnet src/Strata.Generator/bin/Release/net10.0/Strata.Generator.dll 5062 $setting $path
        if ($LASTEXITCODE) { throw "Failed to generate setting $setting." }
        $paths += $path
    }
    $log = Join-Path $work.FullName 'godot.log'
    & $editor --headless --path clients/godot --log-file $log --quit-after 10000 -- --smoke $paths[0] $paths[1]
    if ($LASTEXITCODE -or -not (Select-String -LiteralPath $log -Pattern '^STRATA_SMOKE_OK$' -Quiet)) {
        throw "The client did not complete its checks. See $log"
    }
    $transferLog = Join-Path $work.FullName 'transfer.log'
    & $editor --headless --path clients/godot --log-file $transferLog --quit-after 10000 -- --transfer-smoke $paths[0] $paths[2] $work.FullName
    if ($LASTEXITCODE -or -not (Select-String -LiteralPath $transferLog -Pattern '^STRATA_TRANSFER_OK$' -Quiet)) {
        throw "The client did not complete package checks. See $transferLog"
    }
    $crossingLog = Join-Path $work.FullName 'crossing.log'
    & $editor --headless --path clients/godot --log-file $crossingLog --quit-after 30000 -- --crossing-smoke $work.FullName
    if ($LASTEXITCODE -or -not (Select-String -LiteralPath $crossingLog -Pattern '^STRATA_CROSSING_OK$' -Quiet)) {
        throw "The client did not complete the crossing checks. See $crossingLog"
    }
    $valleyLog = Join-Path $work.FullName 'valley.log'
    & $editor --headless --path clients/godot --log-file $valleyLog --quit-after 30000 -- --valley-smoke $work.FullName
    if ($LASTEXITCODE -or -not (Select-String -LiteralPath $valleyLog -Pattern '^STRATA_VALLEY_OK$' -Quiet)) {
        throw "Valley client verification failed. See $valleyLog"
    }
    $historyLog = Join-Path $work.FullName 'history.log'
    & $editor --headless --path clients/godot --log-file $historyLog --quit-after 30000 -- --history-smoke $work.FullName
    if ($LASTEXITCODE -or -not (Select-String -LiteralPath $historyLog -Pattern '^STRATA_HISTORY_OK$' -Quiet)) {
        throw "History client verification failed. See $historyLog"
    }
    foreach ($marker in 'VILLAGES_OK','VILLAGE_FIELDS_OK','INTERIORS_OK','FIELD_SURVEY','RESIDENT_ACCESS','EXPLORER_MAP_OK') {
        if (-not (Select-String -LiteralPath $historyLog -Pattern "^$marker\b" -Quiet)) {
            throw "Missing $marker in $historyLog"
        }
    }
    Write-Output "Verified surveys and logs in $($work.FullName)"
}
finally {
    Pop-Location
}
