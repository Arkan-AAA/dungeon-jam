# Один шаг человека: закоммитить работу ИИ, обновить ветку и запушить.
# Использование: .\tools\save.ps1 "TASK-010: GameState и GameEvents"

param([Parameter(Mandatory = $true)][string]$Message)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

$branch = git rev-parse --abbrev-ref HEAD
if ($branch -eq "main") {
    Write-Error "Ты в main. Создай ветку: git checkout -b feat/<место>"
    exit 1
}

git add -A
git diff --cached --quiet
if ($LASTEXITCODE -eq 0) {
    Write-Host "Нечего коммитить."
    exit 0
}

git commit -m $Message
git fetch origin
git rebase origin/main
git push -u origin $branch

if (Get-Command gh -ErrorAction SilentlyContinue) {
    gh pr create --base main --head $branch --fill
}

Write-Host "Готово: ветка $branch отправлена."
