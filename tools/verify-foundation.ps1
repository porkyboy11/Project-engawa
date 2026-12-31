[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Push-Location $root
try {
    dotnet test ProjectEngawa.sln -p:NuGetAudit=false
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    dotnet run --project src/ContentCompiler/ContentCompiler.csproj --no-build --no-restore
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    dotnet run --project src/SimulationRunner/SimulationRunner.csproj --no-build --no-restore
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    & (Join-Path $PSScriptRoot 'run-godot.ps1') -Headless -QuitAfter 120
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    git diff --check
    exit $LASTEXITCODE
}
finally {
    Pop-Location
}
