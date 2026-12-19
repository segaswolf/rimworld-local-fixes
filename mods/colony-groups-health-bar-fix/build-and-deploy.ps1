# Builds Colony Groups Health Bar Fix and copies it into RimWorld's Mods folder.
# Then enable "Colony Groups Health Bar Fix (Local)" in the mod list, after [LTO] Colony Groups.

param(
    [string]$ModsFolder = "C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$target = Join-Path $ModsFolder "ColonyGroupsHealthBarFix"

Write-Host "Building Colony Groups Health Bar Fix..." -ForegroundColor Yellow
dotnet build (Join-Path $root "Source\ColonyGroupsHealthBarFix.csproj") -c Release
if ($LASTEXITCODE -ne 0) { Write-Host "BUILD FAILED" -ForegroundColor Red; exit 1 }

if (Test-Path $target) { Remove-Item $target -Recurse -Force }
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item (Join-Path $root "About") $target -Recurse
Copy-Item (Join-Path $root "1.6") $target -Recurse

Write-Host "Deployed to $target" -ForegroundColor Green
