#!/usr/bin/env python3
"""Валидатор контента «Поющего пласта».

Проверяет JSON в game/Assets/StreamingAssets/content:
  - уникальность id;
  - диапазоны tier/priority;
  - длину текста (<= 120 символов, субтитр в две строки);
  - наличие аудиофайла для каждой реплики;
  - известность флагов из requires;
  - наличие всех трёх тиров в голосе третьей зоны;
  - ровно две концовки end_a / end_b;
  - шесть записок.

Без внешних зависимостей. Код возврата 1 — есть ошибки, 0 — чисто.
Запуск: python3 tools/validate_content.py
"""

from __future__ import annotations

import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
CONTENT = ROOT / "game" / "Assets" / "StreamingAssets" / "content"
VOICES = ROOT / "game" / "Assets" / "_Project" / "Audio" / "Voices"

MAX_TEXT = 120
VOICE_FILES = ("voice_z1.json", "voice_z2.json", "voice_z3.json")

errors: list[str] = []
warnings: list[str] = []


def load(name: str):
    path = CONTENT / name
    if not path.exists():
        return None
    try:
        with path.open(encoding="utf-8") as fh:
            return json.load(fh)
    except json.JSONDecodeError as exc:
        errors.append(f"{name}: невалидный JSON — {exc}")
        return None


def as_list(data, name: str):
    if isinstance(data, list):
        return data
    if isinstance(data, dict) and isinstance(data.get("lines"), list):
        return data["lines"]
    errors.append(f"{name}: ожидался список или объект с полем lines")
    return []


def check_voice(entry: dict, source: str, flags: set[str]) -> None:
    ident = entry.get("id")
    where = f"{source}: {ident or '<без id>'}"

    if not ident:
        errors.append(f"{where}: нет поля id")
        return
    if not isinstance(ident, str) or ident != ident.lower():
        errors.append(f"{where}: id должен быть в нижнем регистре")

    tier = entry.get("tier")
    if not isinstance(tier, int) or tier not in (1, 2, 3):
        errors.append(f"{where}: tier должен быть 1..3, получено {tier!r}")

    priority = entry.get("priority", 1)
    if not isinstance(priority, int) or not 1 <= priority <= 9:
        errors.append(f"{where}: priority должен быть 1..9, получено {priority!r}")

    text = entry.get("text", "")
    if not isinstance(text, str) or not text.strip():
        errors.append(f"{where}: пустой text")
    elif len(text) > MAX_TEXT:
        errors.append(f"{where}: text длиннее {MAX_TEXT} символов ({len(text)})")

    clip = entry.get("clip", "")
    if not clip:
        errors.append(f"{where}: нет поля clip")
    elif not (VOICES / clip).exists():
        warnings.append(f"{where}: нет аудиофайла {clip} (появится после записи)")

    requires = entry.get("requires", [])
    if not isinstance(requires, list):
        errors.append(f"{where}: requires должен быть списком")
    else:
        for flag in requires:
            if flags and flag not in flags:
                errors.append(f"{where}: неизвестный флаг requires: {flag}")


def main() -> int:
    if not CONTENT.exists():
        print(f"[!] Нет папки контента: {CONTENT.relative_to(ROOT)}")
        print("    Валидировать нечего — это нормально до этапа 1.")
        return 0

    flags: set[str] = set()
    flags_data = load("flags.json")
    if isinstance(flags_data, list):
        flags = {str(f) for f in flags_data}
    elif isinstance(flags_data, dict) and isinstance(flags_data.get("flags"), list):
        flags = {str(f) for f in flags_data["flags"]}
    else:
        warnings.append("flags.json отсутствует или пуст — проверка requires пропущена")

    seen: dict[str, str] = {}
    total_lines = 0

    for name in VOICE_FILES:
        data = load(name)
        if data is None:
            continue
        entries = as_list(data, name)
        total_lines += len(entries)
        for entry in entries:
            if not isinstance(entry, dict):
                errors.append(f"{name}: элемент не объект")
                continue
            check_voice(entry, name, flags)
            ident = entry.get("id")
            if ident:
                if ident in seen:
                    errors.append(f"дубль id {ident}: {seen[ident]} и {name}")
                else:
                    seen[ident] = name

    z3 = load("voice_z3.json")
    if z3 is not None:
        tiers = {e.get("tier") for e in as_list(z3, "voice_z3.json") if isinstance(e, dict)}
        missing = {1, 2, 3} - tiers
        if missing:
            errors.append(f"voice_z3.json: нет тиров {sorted(missing)}")

    notes = load("notes.json")
    if notes is not None:
        entries = as_list(notes, "notes.json")
        if len(entries) != 6:
            warnings.append(f"notes.json: записок {len(entries)}, по плану 6")
        for entry in entries:
            if isinstance(entry, dict):
                if not entry.get("id") or not entry.get("body"):
                    errors.append(f"notes.json: запись без id или body: {entry.get('id')!r}")
                if len(str(entry.get("body", ""))) > 480:
                    warnings.append(f"notes.json: {entry.get('id')} — текст длиннее 480 символов")

    endings = load("endings.json")
    if endings is not None:
        entries = as_list(endings, "endings.json")
        ids = {e.get("id") for e in entries if isinstance(e, dict)}
        if ids != {"end_a", "end_b"}:
            errors.append(f"endings.json: ожидались end_a и end_b, получено {sorted(ids)}")
        for entry in entries:
            if isinstance(entry, dict) and not entry.get("text"):
                errors.append(f"endings.json: {entry.get('id')} без text")

    print(f"Реплик: {total_lines}. Ошибок: {len(errors)}. Предупреждений: {len(warnings)}.")

    for warn in warnings:
        print(f"  [~] {warn}")
    for err in errors:
        print(f"  [x] {err}")

    if errors:
        print("\nВалидатор красный: мерж запрещён.")
        return 1

    print("Валидатор зелёный.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
