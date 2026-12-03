#!/usr/bin/env python3
"""Проверка владения путями «Поющего пласта».

Читает tools/ownership.json и говорит, кому принадлежит каждый изменённый файл.
Без аргументов берёт `git diff --name-only HEAD` плюс неотслеживаемые файлы.

Использование:
    python3 tools/check_ownership.py                # что изменено сейчас
    python3 tools/check_ownership.py --staged       # только staged
    python3 tools/check_ownership.py path1 path2    # конкретные пути

Код возврата 1 — есть файлы в запрещённых зонах или в чужой зоне без владельца.
"""

from __future__ import annotations

import json
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MAP = ROOT / "tools" / "ownership.json"


def load() -> dict:
    return json.loads(MAP.read_text(encoding="utf-8"))


def normalize(path: str) -> str:
    """Папка и её .meta — один и тот же владелец."""
    path = path.rstrip("/")
    return path[:-5] if path.endswith(".meta") else path


def changed(staged: bool) -> list[str]:
    args = ["git", "diff", "--name-only"]
    args.append("--cached" if staged else "HEAD")
    out = subprocess.run(args, cwd=ROOT, capture_output=True, text=True).stdout
    files = [l for l in out.splitlines() if l.strip()]
    if not staged:
        untracked = subprocess.run(["git", "ls-files", "--others", "--exclude-standard"],
                                   cwd=ROOT, capture_output=True, text=True).stdout
        files += [l for l in untracked.splitlines() if l.strip()]
    return files


def owner_of(path: str, data: dict) -> str | None:
    """Побеждает самый длинный совпавший путь: Core важнее _Project."""
    best, best_len = None, -1
    for name, body in data["owners"].items():
        for prefix in body["paths"]:
            prefix = normalize(prefix)
            if path == prefix or path.startswith(prefix + "/"):
                if len(prefix) > best_len:
                    best, best_len = name, len(prefix)
    return best


def main() -> int:
    data = load()
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    if "--all" in sys.argv:
        out = subprocess.run(["git", "ls-files"], cwd=ROOT, capture_output=True, text=True).stdout
        files = [l for l in out.splitlines() if l.strip()]
    else:
        files = args or changed("--staged" in sys.argv)
    if not files:
        print("Изменений нет.")
        return 0

    problems, rows = [], []
    for f in files:
        if any(f.startswith(bad.rstrip("/") + "/") or f == bad for bad in data["forbidden"]):
            problems.append(f"{f}: запрещённая зона")
            rows.append((f, "ЗАПРЕЩЕНО"))
            continue
        owner = owner_of(normalize(f), data)
        if owner is None:
            problems.append(f"{f}: нет владельца в ownership.json")
            rows.append((f, "—"))
        else:
            who = data["shared"]["who"] if owner == "shared" else data["owners"][owner]["who"]
            rows.append((f, f"{owner} ({who})"))

    width = max(len(f) for f, _ in rows)
    for f, who in rows:
        print(f"{f:<{width}}  {who}")

    if problems:
        print("\nПроблемы:")
        for p in problems:
            print(f"  x {p}")
        return 1

    print(f"\nФайлов: {len(files)}. Все в своих зонах.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
