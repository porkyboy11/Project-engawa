[CmdletBinding()]
param()

$candidates = @()
if ($env:ENGAWA_GODOT_PATH) { $candidates += $env:ENGAWA_GODOT_PATH }

foreach ($name in @('godot_console.exe', 'godot.exe')) {
    $command = Get-Command $name -ErrorAction SilentlyContinue
    if ($command) { $candidates += $command.Source }
}

$candidates += @(
    'C:\Godot\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64_console.exe',
    'C:\Godot\Godot_v4.8-stable_mono_win64\Godot_v4.8-stable_mono_win64.exe'
)

foreach ($candidate in $candidates | Select-Object -Unique) {
    if (Test-Path -LiteralPath $candidate) {
        (Resolve-Path -LiteralPath $candidate).Path
        exit 0
    }
}

Write-Error 'Godot 4.8 .NET was not found. Set ENGAWA_GODOT_PATH to the executable path.'
exit 1
