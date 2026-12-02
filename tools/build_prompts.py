#!/usr/bin/env python3
"""Собирает промты исполнителей: общая основа + блок роли.

Источник правды — docs/prompts/parts/base.md и role-N.md.
Результат — docs/prompts/00-BASE.md и docs/prompts/AI-N-*.md, готовые к копированию
целиком в чат любого ИИ.

Запуск: python3 tools/build_prompts.py [--check]
  --check  только проверить, что собранные файлы совпадают с источниками
"""

from __future__ import annotations

import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PARTS = ROOT / "docs" / "prompts" / "parts"
OUT = ROOT / "docs" / "prompts"

ROLES = [
    ("role-1.md", "AI-1-CORE.md", "AI-1 «Каркас» — техлид"),
    ("role-2.md", "AI-2-WORLD.md", "AI-2 «Мир» — зоны, свет, ассеты"),
    ("role-3.md", "AI-3-VOICE.md", "AI-3 «Голос» — сюжет, реплики, звук"),
    ("role-4.md", "AI-4-SHIP.md", "AI-4 «Сдача» — интерфейс, сборка, упаковка"),
]

RULE = "=" * 72


def read(name: str) -> str:
    path = PARTS / name
    if not path.exists():
        raise SystemExit(f"нет файла: {path.relative_to(ROOT)}")
    return path.read_text(encoding="utf-8").rstrip() + "\n"


def assemble(base: str, role: str, title: str) -> str:
    header = (
        f"<!-- Собрано из docs/prompts/parts/{'base.md'} + role-*.md.\n"
        f"     Руками не править: правь части и запусти python3 tools/build_prompts.py -->\n"
        f"<!-- ПРОМТ: {title} -->\n\n"
    )
    return f"{header}{base}\n{RULE}\n\n{role}"


def main() -> int:
    base = read("base.md")
    outputs: list[tuple[Path, str]] = [
        (OUT / "00-BASE.md", assemble(base, "", "общая основа для всех ИИ").replace(RULE + "\n\n", "")),
    ]

    for part, name, title in ROLES:
        outputs.append((OUT / name, assemble(base, read(part), title)))

    if "--check" in sys.argv:
        bad = [p.name for p, text in outputs if not p.exists() or p.read_text(encoding="utf-8") != text]
        if bad:
            print("рассинхрон:", ", ".join(bad))
            print("запусти: python3 tools/build_prompts.py")
            return 1
        print(f"промты синхронны: {len(outputs)} файлов")
        return 0

    for path, text in outputs:
        path.write_text(text, encoding="utf-8")
        print(f"  + {path.relative_to(ROOT)} — {len(text.splitlines())} строк")

    total = sum(len(text.splitlines()) for _, text in outputs)
    print(f"\nСобрано {len(outputs)} файлов, {total} строк.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
