# Run after dotnet build Strata.slnx -c Release. Always create a fresh kit.
[CmdletBinding()]
param([string]$OutputFolder = $env:TEMP)
$ErrorActionPreference = 'Stop'
$kit = New-Item -ItemType Directory -Path (Join-Path $OutputFolder ('strata-offline-' + [guid]::NewGuid().ToString('N')))
$bin = New-Item -ItemType Directory -Path (Join-Path $kit.FullName 'bin')
$surveys = New-Item -ItemType Directory -Path (Join-Path $kit.FullName 'surveys')
$root = Split-Path -Parent $PSScriptRoot
$build = Join-Path $root 'src/Strata.Generator/bin/Release/net10.0'
foreach ($project in 'Contracts','Core','Diagnostics','Generator','Simulation','Storage') {
    Copy-Item -LiteralPath (Join-Path $build "Strata.$project.dll") -Destination $bin.FullName
}
foreach ($config in 'deps','runtimeconfig') {
    Copy-Item -LiteralPath (Join-Path $build "Strata.Generator.$config.json") -Destination $bin.FullName
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'verify-offline.ps1') -Destination $kit.FullName
$reuse = Join-Path $kit.FullName 'reuse'
dotnet publish (Join-Path $PSScriptRoot 'ReuseChecks/ReuseChecks.csproj') -c Release --no-self-contained -o $reuse
if ($LASTEXITCODE) {throw 'World verification build failed.'}
dotnet (Join-Path $reuse 'ReuseChecks.dll') --export (Join-Path $kit.FullName 'worlds')
if ($LASTEXITCODE) {throw 'World export failed.'}
$engine = Join-Path $bin.FullName 'Strata.Generator.dll'
$ocean = Join-Path $env:TEMP ('strata-empty-' + [guid]::NewGuid().ToString('N') + '.json')
dotnet $engine 5062 0 $ocean
if ($LASTEXITCODE) { throw 'Isolated survey generation failed.' }
foreach ($name in 'rift','basin','ocean') {
    $source = if ($name -eq 'ocean') { $ocean } else { Join-Path $root "_bmad-output/worlds/5062-$name.json" }
    dotnet $engine --pack Selection $source (Join-Path $surveys.FullName "$name.strata")
    if ($LASTEXITCODE) { throw "Could not package $name." }
}
Push-Location -LiteralPath $kit.FullName
try {
    & (Join-Path $kit.FullName 'verify-offline.ps1')
    Write-Output "Portable check folder: $($kit.FullName)"
} finally { Pop-Location }
