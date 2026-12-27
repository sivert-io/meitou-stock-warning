# Builds the StockWarning mod and copies it into Kenshi's mods folder. Kenshi's folder is -KenshiPath, else KENSHI_PATH, else the Steam default.
param([string]$KenshiPath = $(if ($env:KENSHI_PATH) { $env:KENSHI_PATH } else { "C:\Program Files (x86)\Steam\steamapps\common\Kenshi" }))

$ErrorActionPreference = "Stop"
Set-Location $PSScriptRoot

dotnet build src -c Release
if ($LASTEXITCODE -ne 0) { Write-Host "Build failed" -ForegroundColor Red; exit $LASTEXITCODE }

$target = Join-Path $KenshiPath "mods\StockWarning"
New-Item -ItemType Directory -Force $target | Out-Null
Copy-Item "src\bin\Release\net11.0\StockWarning.dll", "mod\meitou.json", "mod\StockWarning.mod" $target -Force
Write-Host "Installed to $target. Enable StockWarning in the launcher's mod list, then click Main menu (not Continue)." -ForegroundColor Green
