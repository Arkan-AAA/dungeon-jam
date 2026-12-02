#!/usr/bin/env python3
"""Проверка плана музыки «Поющего пласта».

Сверяет tools/audio/music_plan.json сам с собой и с docs/AUDIO_MUSIC.md:
  - уникальность id и приоритетов;
  - длину, формат петли, целевой LUFS;
  - промпт на латинице и без запрещённых «киношных» слов;
  - каждый id упомянут в спецификации.

Запуск: python3 tools/audio/check_music.py
Код возврата 1 — есть ошибки.
"""

from __future__ import annotations

import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
PLAN = ROOT / "tools" / "audio" / "music_plan.json"
DOC = ROOT / "docs" / "AUDIO_MUSIC.md"

# Слова, которые превращают шахту в кинотрейлер.
BANNED = ("epic", "orchestral", "trailer hit", "beat drop", "female vocal",
          "singing words", "jump scare", "dubstep")

errors: list[str] = []


def main() -> int:
    plan = json.loads(PLAN.read_text(encoding="utf-8"))
    doc = DOC.read_text(encoding="utf-8")
    tracks = plan["tracks"]

    ids = [t["id"] for t in tracks]
    for dup in {i for i in ids if ids.count(i) > 1}:
        errors.append(f"повтор id: {dup}")

    priorities = [t["priority"] for t in tracks]
    for dup in {p for p in priorities if priorities.count(p) > 1}:
        errors.append(f"повтор приоритета: {dup}")
    if sorted(priorities) != list(range(1, len(tracks) + 1)):
        errors.append("приоритеты должны идти подряд с 1 без пропусков")

    for t in tracks:
        tid = t["id"]
        if not 5000 <= t["length_ms"] <= 60000:
            errors.append(f"{tid}: длина {t['length_ms']} мс вне 5..60 с")
        if not isinstance(t["loop"], bool):
            errors.append(f"{tid}: loop должен быть true или false")
        if not -30 <= t["lufs"] <= -14:
            errors.append(f"{tid}: LUFS {t['lufs']} вне −30..−14")
        if not t["prompt"].strip():
            errors.append(f"{tid}: пустой промпт")
        if not t["prompt"].isascii():
            errors.append(f"{tid}: промпт должен быть на английском (латиница)")
        low = t["prompt"].lower()
        for word in BANNED:
            if word in low and f"no {word}" not in low:
                errors.append(f"{tid}: запрещённое слово «{word}» в промпте")
        if f"`{tid}`" not in doc:
            errors.append(f"{tid}: не упомянут в docs/AUDIO_MUSIC.md")

    total = sum(t["length_ms"] for t in tracks) / 1000
    if errors:
        print("Ошибки плана музыки:")
        for e in errors:
            print(f"  x {e}")
        return 1

    loops = sum(1 for t in tracks if t["loop"])
    print(f"План музыки согласован: {len(tracks)} треков, {loops} петель, "
          f"{total:.0f} секунд, спецификация совпадает.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
