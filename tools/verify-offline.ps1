# Copy the whole kit, including bin, surveys, reuse and worlds, to an offline PC with .NET 10.
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$env:DOTNET_NOLOGO = 'true'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$engine = Join-Path $PSScriptRoot 'bin/Strata.Generator.dll'
$expected = @(
    @{Name='rift'; Id='1/5062/-16.33250803/-139.69979153'; Start='cell-35790'; Sites=28; Routes=52; Hash='0bd0400ede76df9b6f2a94e7a97c7e606cdebd6f688b293c7480faa9d94cee83'},
    @{Name='basin'; Id='1/5062/-28.91899411/52.13955291'; Start='cell-43055'; Sites=28; Routes=57; Hash='70f5ff0dfa868bfb979c2a0db0900d13bacfeb6584170c04cf49177e1cd8abcd'},
    @{Name='ocean'; Id='1/5062/-49.41926295/-2.10012188'; Start=$null; Sites=0; Routes=0; Hash='0e94b55c6800dfcd2e749b08b6a75d11f26b7b0b19ccd0d70d2bcbe0c2f88a7e'}
)
$cpu = (Get-ItemProperty -LiteralPath 'HKLM:\HARDWARE\DESCRIPTION\System\CentralProcessor\0').ProcessorNameString
Write-Output "Host $cpu | OS $([System.Environment]::OSVersion.Version) | $([System.Environment]::ProcessorCount) logical processors"
$reuse = Join-Path $PSScriptRoot 'reuse/ReuseChecks.dll'
dotnet $reuse --verify (Join-Path $PSScriptRoot 'worlds')
if ($LASTEXITCODE) {throw 'One or more world layers could not be verified.'}
foreach ($case in $expected) {
    $path = Join-Path $PSScriptRoot ('surveys/' + $case.Name + '.strata')
    $before = (Get-FileHash -LiteralPath $path).Hash
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $result = dotnet $engine --inspect Selection $path
    if ($LASTEXITCODE) {throw "Import failed for $path"}
    $clock.Stop()
    $land = $result | ConvertFrom-Json
    if ($land.mode -ne 'Selection' -or $land.id -ne $case.Id -or $land.sha256 -ne $case.Hash -or
        $land.start -ne $case.Start -or $land.sites -ne $case.Sites -or $land.corridors -ne $case.Routes -or
        $land.residents -ne 0 -or (Get-FileHash -LiteralPath $path).Hash -ne $before) {
        throw "Portable survey mismatch for $path"
    }
    Write-Output "PASS $($case.Name) $($land.id) | $($land.sites) sites, $($land.corridors) corridors | $((Get-Item -LiteralPath $path).Length) bytes | $($clock.ElapsedMilliseconds) ms"
}
