[CmdletBinding()]
param(
    [switch]$Headless,
    [int]$QuitAfter = 0,
    [string[]]$ExtraArgument = @()
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$godot = & (Join-Path $PSScriptRoot 'find-godot.ps1')
if ($ExtraArgument -notcontains '--import' -and !(Test-Path (Join-Path $root 'src/Game/.godot/imported'))) {
    & $godot --path (Join-Path $root 'src/Game') --headless --import
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}
$arguments = @('--path', (Join-Path $root 'src/Game'))
if ($Headless) { $arguments += '--headless' }
if ($QuitAfter -gt 0) { $arguments += @('--quit-after', $QuitAfter) }
$arguments += $ExtraArgument

& $godot @arguments
exit $LASTEXITCODE
