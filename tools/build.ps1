# Сборка Windows из PowerShell.
# Использование: .\tools\build.ps1
#               .\tools\build.ps1 -Unity "D:\Unity\6000.3.29f1\Editor\Unity.exe"

param(
    [string]$Unity = "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe",
    [string]$Project = "game"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

if (-not (Test-Path $Unity)) {
    Write-Error "Не найден Unity: $Unity"
    exit 1
}

Write-Host "Сборка: $Project → game/Builds/Win64/DungeonJam.exe"
& $Unity -batchmode -quit -projectPath $Project `
    -executeMethod Jam.EditorTools.BuildScript.BuildWindowsCli `
    -logFile -

if ($LASTEXITCODE -ne 0) {
    Write-Error "Сборка упала, код $LASTEXITCODE"
    exit $LASTEXITCODE
}

Write-Host "Готово: game/Builds/Win64/DungeonJam.exe"
