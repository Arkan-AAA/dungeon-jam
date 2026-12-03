#!/usr/bin/env bash
# Один шаг человека: закоммитить работу ИИ, обновить ветку и запушить.
# Использование: tools/save.sh "TASK-010: GameState и GameEvents"
set -euo pipefail

msg="${1:-}"
if [ -z "$msg" ]; then
  echo "Использование: tools/save.sh \"что сделано\""
  exit 1
fi

cd "$(dirname "$0")/.."
branch=$(git rev-parse --abbrev-ref HEAD)

if [ "$branch" = "main" ]; then
  echo "Остановка: ты в main. Создай ветку: git checkout -b feat/<место>"
  exit 1
fi

git add -A
if git diff --cached --quiet; then
  echo "Нечего коммитить — рабочее дерево чистое."
  exit 0
fi

git commit -m "$msg"
git fetch origin
git rebase origin/main
git push -u origin "$branch"

if command -v gh >/dev/null 2>&1; then
  gh pr create --base main --head "$branch" --fill 2>/dev/null || true
fi

echo "Готово: ветка $branch отправлена."
