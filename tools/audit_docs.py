#!/usr/bin/env python3
"""Аудит документации DEEP BELOW.

Ловит то, что руками не видно: устаревшие имена, старые числа, битые ссылки
и расхождения между сюжетом и манифестом озвучки.

Запуск: python3 tools/audit_docs.py
Код возврата 1 — есть ошибки.
"""

from __future__ import annotations

import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DOCS = ROOT / "docs"

# Файлы, где старые формулировки допустимы как история.
HISTORY = {"DECISIONS.md"}

# Устаревшее: встречаться не должно.
BANNED = [
    "Данияр",
    "система диспетчеризации",
    "AI-4-SHIP",
    "AI-4 «Сдача»",
    "15 реплик",
    "16 реплик",
    "шесть пресетов",
    "кристаллическая жила, которая запоминает звук",
    "Наследник",
    "Рикошет",
    "Свидетель",
    "Дешифровка",
]

# Обязательное: должно быть в сюжете.
REQUIRED_IN_STORY = ["АРХИВ", "Кайрат Ахметов", "Инкубатор", "Алгоритм", "Слухач", "Я скоро"]

LINK = re.compile(r"\[[^\]]+\]\(([^)]+)\)")

errors: list[str] = []


def md_files() -> list[Path]:
    return sorted({*DOCS.rglob("*.md"), ROOT / "AGENTS.md", ROOT / "README.md"})


def check_banned(path: Path) -> None:
    if path.name in HISTORY:
        return
    text = path.read_text(encoding="utf-8")
    for word in BANNED:
        if word in text:
            line = text[: text.index(word)].count("\n") + 1
            errors.append(f"{path.relative_to(ROOT)}:{line}: устаревшее «{word}»")


def check_story() -> None:
    story = (DOCS / "MD" / "STORY.md").read_text(encoding="utf-8")
    for word in REQUIRED_IN_STORY:
        if word not in story:
            errors.append(f"STORY.md: нет обязательного «{word}»")
    if "древней цивилизации" not in story:
        errors.append("STORY.md: не сказано, что Архив — система древней цивилизации")


def check_voice() -> None:
    manifest = json.loads((ROOT / "tools" / "voice" / "voice_manifest.json").read_text(encoding="utf-8"))
    lines = manifest["lines"]
    story = (DOCS / "MD" / "STORY.md").read_text(encoding="utf-8")
    if len(lines) != 23:
        errors.append(f"voice_manifest: {len(lines)} реплик вместо 23")
    for line in lines:
        if f"`{line['id']}`" not in story:
            errors.append(f"voice_manifest: {line['id']} нет в STORY.md")
    if sum(len(l["text"]) for l in lines) != 951:
        errors.append("voice_manifest: изменился объём символов, обнови AUDIO_ELEVENLABS.md")


def check_links(path: Path) -> None:
    text = path.read_text(encoding="utf-8")
    for target in LINK.findall(text):
        if target.startswith(("http://", "https://", "mailto:", "#")):
            continue
        clean = target.split("#")[0].strip()
        if not clean:
            continue
        resolved = (path.parent / clean).resolve()
        if not resolved.exists():
            errors.append(f"{path.relative_to(ROOT)}: битая ссылка {target}")


def check_pdfs() -> None:
    pairs = {
        "MD/STORY.md": "PDF/STORY.pdf",
        "MD/STORY_KK.md": "PDF/STORY_KK.pdf",
        "MD/GAME_DESIGN.md": "PDF/GAME_DESIGN.pdf",
        "MD/DEEP_BELOW_PLAN.md": "PDF/DEEP_BELOW_PLAN.pdf",
        "AUDIO_ELEVENLABS.md": "PDF/AUDIO_ELEVENLABS.pdf",
        "AUDIO_MUSIC.md": "PDF/AUDIO_MUSIC.pdf",
        "PRE_JAM.md": "PDF/PRE_JAM.pdf",
        "BRIEF_INTRO.md": "PDF/BRIEF_INTRO.pdf",
    }
    for src, pdf in pairs.items():
        if not (DOCS / src).exists():
            errors.append(f"нет источника {src}")
        if not (DOCS / pdf).exists():
            errors.append(f"нет {pdf} — пересобери DOCX/PDF")
        elif (DOCS / pdf).stat().st_mtime < (DOCS / src).stat().st_mtime:
            errors.append(f"{pdf} старше источника {src}")


def main() -> int:
    files = md_files()
    for path in files:
        check_banned(path)
        check_links(path)
    check_story()
    check_voice()
    check_pdfs()

    if errors:
        print(f"Аудит: {len(errors)} проблем(ы)")
        for e in errors:
            print(f"  x {e}")
        return 1

    print(f"Аудит чист: {len(files)} файлов, 23 реплики, ссылки и PDF сходятся.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
