# Headless export into a new directory. The caller supplies a matching, verified
# Godot .NET Windows release template. Nothing is installed into an editor profile.
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$Template,
    [string]$GodotDir=$env:GODOT_DIR,
    [string]$OutputRoot=$env:TEMP,
    [string]$RuntimePackages
)
$ErrorActionPreference='Stop'
$env:GODOT_DIR=(Resolve-Path -LiteralPath $GodotDir).Path
$editor=Join-Path $env:GODOT_DIR 'Godot_v4.8-stable_mono_win64_console.exe'
$root=Split-Path -Parent $PSScriptRoot
$stage=New-Item -ItemType Directory -Path (Join-Path $OutputRoot ('Strata-'+[guid]::NewGuid().ToString('N')))
$client=New-Item -ItemType Directory -Path (Join-Path $stage.FullName 'clients/godot')
$target=New-Item -ItemType Directory -Path (Join-Path $stage.FullName 'Windows')
$copy=Join-Path $stage.FullName 'src'
Copy-Item -LiteralPath (Join-Path $root 'clients/godot/edrin_villages.json') -Destination $client.FullName
Copy-Item -LiteralPath (Join-Path $root 'clients/godot/edrin_timeline.bin') -Destination $client.FullName
Copy-Item -LiteralPath (Join-Path $root 'clients/godot/Surfaces') -Destination $client.FullName -Recurse
Write-Output "Staging $($stage.FullName)"
$release=(Resolve-Path -LiteralPath $Template).Path.Replace('\','/')
foreach ($file in Get-ChildItem (Join-Path $root 'clients/godot') -File) {
    if ($file.Extension -in '.cs','.csproj','.godot','.tscn','.config') {Copy-Item -LiteralPath $file.FullName -Destination $client.FullName}
}
foreach ($file in Get-ChildItem (Join-Path $root 'src') -File -Recurse) {
    if ($file.Extension -notin '.cs','.csproj','.props' -or $file.FullName -match '\\(bin|obj)\\') {continue}
    $dest=Join-Path $copy $file.FullName.Substring($root.Length+5)
    [void][IO.Directory]::CreateDirectory((Split-Path -Parent $dest))
    Copy-Item -LiteralPath $file.FullName -Destination $dest
}
if ($RuntimePackages) {
    $runtime=(Resolve-Path -LiteralPath $RuntimePackages).Path
    $nuget=Join-Path $client.FullName 'NuGet.Config'
    [xml]$sources=Get-Content -Raw -LiteralPath $nuget
    $entry=$sources.CreateElement("add")
    $entry.SetAttribute("key","runtime")
    $entry.SetAttribute("value",$runtime)
    [void]$sources.configuration.packageSources.AppendChild($entry)
    $sources.Save($nuget)
    $propsPath=Join-Path $copy 'Directory.Build.props'
    [xml]$props=Get-Content -LiteralPath $propsPath -Raw
    $props.Project.PropertyGroup.RestoreSources=$runtime
    $props.Save($propsPath)
}
$conf=@"
[preset.0]
name="Windows Desktop"
platform="Windows Desktop"
runnable=true
export_filter="all_resources"
include_filter=""
exclude_filter="*.csproj,NuGet.Config"
export_path=""
[preset.0.options]
custom_template/release="$release"
binary_format/architecture="x86_64"
binary_format/embed_pck=false
application/modify_resources=false
dotnet/include_scripts_content=false
dotnet/include_debug_symbols=false
dotnet/embed_build_outputs=false
"@
[IO.File]::WriteAllText((Join-Path $client.FullName 'export_presets.cfg'),$conf)
$game=Join-Path $target.FullName 'Strata.exe'
dotnet new sln -n Strata --format sln -o $client.FullName
dotnet sln (Join-Path $client.FullName 'Strata.sln') add (Join-Path $client.FullName 'Strata.csproj')
dotnet build (Join-Path $client.FullName 'Strata.csproj') --nologo
if ($LASTEXITCODE){throw 'Isolated client build failed'}
& $editor --headless --path $client.FullName --log-file (Join-Path $stage.FullName 'export.log') --export-release 'Windows Desktop' $game
if ($LASTEXITCODE -or -not (Test-Path -LiteralPath $game)){throw 'Windows export failed'}
$log=Join-Path $stage.FullName 'export-smoke.log'
$run=New-Item -ItemType Directory -Path (Join-Path $stage.FullName 'trial')
$proc=Start-Process -FilePath $game -ArgumentList @('--headless','--log-file',('"'+$log+'"'),'--quit-after','30000','--','--history-smoke',('"'+$run.FullName+'"')) -WorkingDirectory $target.FullName -WindowStyle Hidden -Wait -PassThru
if($proc.ExitCode -or !(Test-Path -LiteralPath $log) -or !(Select-String -LiteralPath $log -Pattern '^STRATA_HISTORY_OK$' -Quiet)){throw 'Export did not pass the history journey'}
Write-Output "WINDOWS_EXPORT_OK $($target.FullName)"
