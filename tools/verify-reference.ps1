[CmdletBinding()]
param(
    [string]$Reference = '29731d6480d167776177548b4ef5728aca0f6986',
    [switch]$KeepCopy,
    [switch]$CheckIsland
)

# Run the fixed-route cases in a disposable checkout. Never run the exporter
# in the artist's project or copy generated snapshots back to it.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$copy = Join-Path ([IO.Path]::GetTempPath()) "opencode/engawa-reference-$([guid]::NewGuid().ToString('N'))"
$mapFiles = @('src/Game/world/town.tscn', 'src/Game/world/art/locale_scenery.tres', 'src/Game/world/art/locale_surfaces.tres')
$snapshotFiles = @('src/Game/content/authored/town.json', 'src/Game/content/authored/rooms.json', 'src/Game/content/generated/world.json')
try {
    git clone --quiet --no-hardlinks -- $root $copy
    if ($LASTEXITCODE) { throw 'Could not create the reference checkout.' }
    git -C $copy restore --source=$Reference --worktree -- @mapFiles @snapshotFiles
    if ($LASTEXITCODE) { throw 'Reference town unavailable. Fetch the reference commit first.' }
    $changes = @(git -C $root -c core.quotepath=false diff --name-only HEAD -- src tests tools ProjectEngawa.sln 2>$null)
    $changes += @(git -C $root -c core.quotepath=false ls-files --others --exclude-standard -- src tests tools ProjectEngawa.sln)
    if ($LASTEXITCODE) { throw 'Could not enumerate source changes.' }
    foreach ($file in $changes) {
        if ($file -in $mapFiles -or $file -in $snapshotFiles -or $file -match '/player_cardinal_directions\.png(\.import)?$') { continue }
        $source = Join-Path $root $file
        $target = Join-Path $copy $file
        if (Test-Path -LiteralPath $source -PathType Leaf) {
            New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
            Copy-Item -LiteralPath $source -Destination $target
        } elseif (Test-Path -LiteralPath $target -PathType Leaf) {
            Remove-Item -LiteralPath $target
        }
    }
    $preset = 'src/Game/world/presets/seaside_house.tscn'
    $presetPath = Join-Path $copy $preset
    New-Item -ItemType Directory -Force (Split-Path $presetPath) | Out-Null
    Copy-Item (Join-Path $root 'tests/Game.IntegrationTests/fixtures/seaside_house.tscn') $presetPath
    Write-Host "Testing reference town in $copy"
    & pwsh -NoProfile -File (Join-Path $copy 'tools/verify-foundation.ps1')
    if ($LASTEXITCODE) { throw 'Reference verification failed.' }
    git -C $copy diff --exit-code --stat $Reference -- @snapshotFiles
    if ($LASTEXITCODE) { throw 'The reference snapshots changed during export.' }
    # This probe drives the actual editor undo stack. Only the disposable
    # checkout ever loads it, and the normal project config is restored first
    # before launching an optional copy of the artist's island.
    $project = Join-Path $copy 'src/Game/project.godot'
    $original = [IO.File]::ReadAllText($project)
    $probe = New-Item -ItemType Directory -Force (Join-Path $copy 'src/Game/addons/editor_probe')
    Copy-Item (Join-Path $copy 'tests/Game.IntegrationTests/builder.gd') $probe.FullName
    Set-Content (Join-Path $probe.FullName 'plugin.cfg') "[plugin]`nname=`"Builder test`"`nscript=`"builder.gd`""
    $run = Join-Path $copy 'tools/run-godot.ps1'
    try {
        [IO.File]::WriteAllText($project, $original.Replace('"res://addons/engawa/plugin.cfg"', '"res://addons/engawa/plugin.cfg", "res://addons/editor_probe/plugin.cfg"'))
        $editor = & $run -Headless -QuitAfter 300 -ExtraArgument @('--editor', 'res://world/town.tscn') 2>&1
        $editor | Write-Host
        if ($LASTEXITCODE -or $editor -match 'SCRIPT ERROR:|ERROR:' -or !($editor -match 'Engawa Build & Buy editor integration passed')) {
            throw 'Build & Buy editor integration failed.'
        }
    } finally {
        [IO.File]::WriteAllText($project, $original)
        Remove-Item -LiteralPath $probe.FullName -Recurse -Force
    }
    if ($CheckIsland) {
        foreach ($file in ($mapFiles + $preset)) {
            Copy-Item -LiteralPath (Join-Path $root $file) -Destination (Join-Path $copy $file)
        }
        & $run -Headless -ExtraArgument @('--import')
        if ($LASTEXITCODE) { throw 'Island import failed.' }
        $launch = & $run -Headless -QuitAfter 90 2>&1
        $launch | Write-Host
        if ($LASTEXITCODE -or $launch -match 'ERROR:|Invalid town:' -or !($launch -match 'Project Engawa town loaded:')) {
            throw 'The saved island did not load cleanly.'
        }
        # This export is deliberately confined to the disposable copy. Checking
        # that a map loads won't detect a whole town stuck in a doorway by noon.
        & $run -Headless -ExtraArgument @('--script', (Join-Path $copy 'tools/export-town.gd'))
        if ($LASTEXITCODE) { throw 'Island copy export failed.' }
        dotnet run --project (Join-Path $copy 'src/SimulationRunner') --no-build --no-restore -- --morning (Join-Path $copy 'src/Game/content/authored/town.json')
        if ($LASTEXITCODE) { throw 'Island morning check failed.' }
    }
} finally {
    if (!$KeepCopy -and (Test-Path -LiteralPath $copy)) { Remove-Item -LiteralPath $copy -Recurse -Force }
}
