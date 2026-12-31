[CmdletBinding()]
param(
    [switch]$Headless,
    [int]$QuitAfter = 0,
    [string[]]$ExtraArgument = @()
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$godot = & (Join-Path $PSScriptRoot 'find-godot.ps1')
$arguments = @('--path', (Join-Path $root 'src/Game'))
if ($Headless) { $arguments += '--headless' }
if ($QuitAfter -gt 0) { $arguments += @('--quit-after', $QuitAfter) }
$arguments += $ExtraArgument

& $godot @arguments
exit $LASTEXITCODE
