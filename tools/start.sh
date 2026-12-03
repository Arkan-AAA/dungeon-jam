#!/usr/bin/env bash
# Начать работу: свежий main и своя ветка.
# Использование: tools/start.sh feat/ai-1
set -euo pipefail
branch="${1:-}"
if [ -z "$branch" ]; then
  echo "Использование: tools/start.sh feat/<место>"
  exit 1
fi
cd "$(dirname "$0")/.."
git fetch origin
git checkout main
git pull --ff-only origin main
git checkout -b "$branch" 2>/dev/null || git checkout "$branch"
git rebase origin/main
echo "Готово: ветка $branch от origin/main."
