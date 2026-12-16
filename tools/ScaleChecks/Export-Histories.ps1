# Build once on the author machine. Copy only the offline subdirectory.
[CmdletBinding()]
param([string]$OutputFolder = $env:TEMP)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = 'true'
$root = New-Item -ItemType Directory -Path (Join-Path $OutputFolder ('strata-history-' + [guid]::NewGuid().ToString('N')))
$offline = New-Item -ItemType Directory -Path (Join-Path $root.FullName 'offline')
$binary = Join-Path $offline.FullName 'bin'
$program = Join-Path $binary 'ScaleChecks.dll'
Write-Output "Measurements and scratch files in $($root.FullName)"
dotnet publish (Join-Path $PSScriptRoot 'ScaleChecks.csproj') -c Release --no-self-contained --nologo -o $binary
if ($LASTEXITCODE) { throw 'Long history benchmark build failed.' }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Inspect-Histories.ps1') -Destination $offline.FullName
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'TRANSFER.md') -Destination $offline.FullName
$cases = @()
foreach ($seed in 5062,5063,5064) {
    foreach ($area in 28000,240000) {
        $report = dotnet $program --history-export $seed $area $root.FullName
        if ($LASTEXITCODE) { throw "Export failed for $seed and $area. $report" }
        $name = "$seed-$area"
        $report | Set-Content -LiteralPath (Join-Path $root.FullName "author/$name.json") -Encoding UTF8
        $measurement = $report | ConvertFrom-Json
        $folder = Join-Path $offline.FullName $name
        $cases += [pscustomobject]@{
            Seed = $seed
            Area = $area
            Terrain = (Get-FileHash -LiteralPath (Join-Path $folder 'land.strata') -Algorithm SHA256).Hash
            Present = (Get-FileHash -LiteralPath (Join-Path $folder 'present.country') -Algorithm SHA256).Hash
            Year310Digest = $measurement.Result.Year310Digest
        }
        Write-Output "$name export $($measurement.TotalMs) ms / $($measurement.PeakBytes) peak bytes"
    }
}
$cases | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $offline.FullName 'cases.json') -Encoding UTF8
Write-Output "Transfer folder $($offline.FullName)"
& (Join-Path $offline.FullName 'Inspect-Histories.ps1') -OutputFolder $root.FullName
