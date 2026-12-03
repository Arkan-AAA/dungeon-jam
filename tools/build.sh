#!/usr/bin/env bash
# Сборка Windows из Linux/macOS через unity CLI.
set -euo pipefail
cd "$(dirname "$0")/.."
unity run game -- -executeMethod Jam.EditorTools.BuildScript.BuildWindowsCli -logFile -
echo "Готово: game/Builds/Win64/DungeonJam.exe"
