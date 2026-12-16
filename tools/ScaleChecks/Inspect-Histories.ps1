# Run on the receiving computer using the .NET 10 runtime. No source tree or network needed.
[CmdletBinding()]
param([string]$OutputFolder = $env:TEMP)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = 'true'
$program = Join-Path $PSScriptRoot 'bin/ScaleChecks.dll'
$manifest = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'cases.json') -Raw | ConvertFrom-Json
if ($manifest.Count -ne 6) { throw 'Expected six benchmark cases.' }
$measurements = New-Item -ItemType Directory -Path (Join-Path $OutputFolder ('inspection-' + [guid]::NewGuid().ToString('N')))
Write-Output "Receiving host measurements in $($measurements.FullName)"
foreach ($seed in 5062,5063,5064) {
    foreach ($area in 28000,240000) {
        $name = "$seed-$area"
        $expected = @($manifest | Where-Object { $_.Seed -eq $seed -and $_.Area -eq $area })
        if ($expected.Count -ne 1) { throw "Missing or repeated case $name." }
        $directory = Join-Path $PSScriptRoot $name
        $terrain = Join-Path $directory 'land.strata'
        $present = Join-Path $directory 'present.country'
        $watch = [Diagnostics.Stopwatch]::StartNew()
        $report = dotnet $program --history-import $seed $area $PSScriptRoot
        $watch.Stop()
        if ($LASTEXITCODE) { throw "Import failed for $name. $report" }
        $measurement = $report | ConvertFrom-Json
        if ($measurement.Result.Year310Digest -ne $expected[0].Year310Digest -or
            (Get-FileHash -LiteralPath $terrain -Algorithm SHA256).Hash -ne $expected[0].Terrain -or
            (Get-FileHash -LiteralPath $present -Algorithm SHA256).Hash -ne $expected[0].Present) {
            throw "Mismatch in $name. Keep the original sources and verify the matching build and transfer."
        }
        $measurement | Add-Member -NotePropertyName 'ProcessMs' -NotePropertyValue $watch.Elapsed.TotalMilliseconds
        $measurement | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $measurements.FullName "$name.json") -Encoding UTF8
        Write-Output "PASS $name import $($measurement.Result.ImportMs) ms / continuation $($measurement.Result.ContinuedMsPerDecade) ms"
    }
}
