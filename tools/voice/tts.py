#!/usr/bin/env python3
"""Озвучка DEEP BELOW через ElevenLabs.

Источник текстов и настроек — tools/voice/voice_manifest.json.
Каждая реплика сохраняется как <id>.mp3 (черновик) и <id>.ogg (в игру).

Использование:
    export ELEVENLABS_API_KEY=...
    export ELEVENLABS_VOICE_ID=...        # голос Данияра, один на всю игру

    python3 tools/voice/tts.py --dry-run           # показать запросы и объём
    python3 tools/voice/tts.py                     # озвучить всё, что ещё нет
    python3 tools/voice/tts.py --line z3_voice_reveal
    python3 tools/voice/tts.py --force --line end_voice_a
    python3 tools/voice/tts.py --no-post           # без ffmpeg-обработки
    python3 tools/voice/tts.py --report            # таблица id → символы → пресет

Требует: python3, ffmpeg (для постобработки и ogg).
"""

from __future__ import annotations

import argparse
import json
import os
import shutil
import subprocess
import sys
import urllib.error
import urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
MANIFEST = ROOT / "tools" / "voice" / "voice_manifest.json"
ENV_FILE = ROOT / "tools" / "voice" / ".env"


def load_env() -> None:
    """Читает tools/voice/.env (не коммитится), не перебивая уже заданные переменные."""
    if not ENV_FILE.exists():
        return
    for raw in ENV_FILE.read_text(encoding="utf-8").splitlines():
        line = raw.strip()
        if not line or line.startswith("#") or "=" not in line:
            continue
        key, value = line.split("=", 1)
        os.environ.setdefault(key.strip(), value.strip().strip('"').strip("'"))

OUT_MP3 = ROOT / "tools" / "voice" / "out"
API = "https://api.elevenlabs.io/v1/text-to-speech"
VOICES: dict = {}


def load() -> dict:
    with MANIFEST.open(encoding="utf-8") as fh:
        return json.load(fh)


def voice_id(kind: str = "main") -> str:
    """Голос по ключу из meta.voices. У пролога и у Архива они разные."""
    env = VOICES.get(kind, {}).get("env", "ELEVENLABS_VOICE_ID")
    vid = os.environ.get(env, "").strip()
    if not vid:
        suffix = "" if kind == "main" else f"_{kind}"
        path = ROOT / "tools" / "voice" / f"voice_id{suffix}.txt"
        if path.exists():
            vid = path.read_text(encoding="utf-8").strip()
    if not vid:
        sys.exit(f"не задан {env} (или tools/voice/voice_id{suffix if kind != 'main' else ''}.txt)")
    return vid


def payload(line: dict, preset: dict, model: str) -> dict:
    """Тело запроса. Для v2 — слайдеры, для v4/v3 — только stability + теги в тексте."""
    text = line["tags"] if model.startswith("eleven_v") else line["text"]
    body: dict = {"text": text, "model_id": model}
    settings = dict(preset["settings"])

    if model.startswith("eleven_v"):
        # v3/v4: similarity, style и speed не поддерживаются, работают теги в тексте
        settings = {"stability": settings.get("stability", 0.5)}

    body["voice_settings"] = settings
    if line.get("seed") is not None:
        body["seed"] = int(line["seed"])
    return body


def post_process(mp3: Path, ogg: Path, chain: str) -> None:
    if not shutil.which("ffmpeg"):
        sys.exit("ffmpeg не найден — поставь ffmpeg или запусти с --no-post")
    ogg.parent.mkdir(parents=True, exist_ok=True)
    cmd = [
        "ffmpeg", "-y", "-loglevel", "error", "-i", str(mp3),
        "-af", chain, "-c:a", "libvorbis", "-q:a", "5", "-ar", "48000", str(ogg),
    ]
    subprocess.run(cmd, check=True)


def synth(line: dict, preset: dict, model: str, fmt: str, auto_post: bool) -> Path:
    vid = voice_id(line.get("voice", "main"))
    key = os.environ.get("ELEVENLABS_API_KEY", "").strip()
    if not key:
        sys.exit("не задан ELEVENLABS_API_KEY")

    url = f"{API}/{vid}?output_format={fmt}"
    data = json.dumps(payload(line, preset, model), ensure_ascii=False).encode("utf-8")
    req = urllib.request.Request(
        url, data=data,
        headers={"xi-api-key": key, "Content-Type": "application/json"},
        method="POST",
    )
    OUT_MP3.mkdir(parents=True, exist_ok=True)
    mp3 = OUT_MP3 / f"{line['id']}.mp3"
    try:
        with urllib.request.urlopen(req, timeout=120) as resp:
            mp3.write_bytes(resp.read())
    except urllib.error.HTTPError as exc:
        detail = exc.read().decode("utf-8", "replace")[:400]
        sys.exit(f"{line['id']}: HTTP {exc.code} — {detail}")

    if auto_post:
        ogg = ROOT / "game" / "Assets" / "_Project" / "Audio" / "Voices" / f"{line['id']}.ogg"
        post_process(mp3, ogg, preset["post"])
    return mp3


def check(data: dict) -> int:
    """Сверяет манифест с STORY.md и сам с собой. Код возврата 1 — есть ошибки."""
    story = (ROOT / "docs" / "MD" / "STORY.md").read_text(encoding="utf-8")
    lines = data["lines"]
    problems: list[str] = []

    ids = [l["id"] for l in lines]
    for dup in {i for i in ids if ids.count(i) > 1}:
        problems.append(f"повтор id: {dup}")

    seeds = [l.get("seed") for l in lines if l.get("seed") is not None]
    for dup in {x for x in seeds if seeds.count(x) > 1}:
        problems.append(f"повтор seed: {dup}")

    for line in lines:
        if line["preset"] not in data["presets"]:
            problems.append(f"{line['id']}: неизвестный пресет {line['preset']}")
        if line.get("voice", "main") not in data["meta"].get("voices", {}):
            problems.append(f"{line['id']}: неизвестный голос {line.get('voice')}")
        if f"`{line['id']}`" not in story:
            problems.append(f"{line['id']}: нет в docs/MD/STORY.md")
        if len(line["subtitle"]) > 120:
            problems.append(f"{line['id']}: субтитр {len(line['subtitle'])} символов (макс 120)")
        if len(line["text"]) == 0:
            problems.append(f"{line['id']}: пустой text")

    for preset, body in data["presets"].items():
        for key in ("stability", "similarity_boost", "style"):
            val = body["settings"].get(key)
            if val is not None and not 0.0 <= float(val) <= 1.0:
                problems.append(f"пресет {preset}: {key}={val} вне 0..1")

    if problems:
        print("Ошибки манифеста:")
        for p in problems:
            print(f"  x {p}")
        return 1

    print(f"Манифест согласован: {len(lines)} реплик, "
          f"{len(data['presets'])} пресетов, STORY.md совпадает.")
    return 0


def main() -> int:
    load_env()
    ap = argparse.ArgumentParser()
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--report", action="store_true")
    ap.add_argument("--check", action="store_true")
    ap.add_argument("--line")
    ap.add_argument("--force", action="store_true")
    ap.add_argument("--no-post", action="store_true")
    ap.add_argument("--model", default=None)
    args = ap.parse_args()

    data = load()
    meta = data["meta"]
    VOICES.update(meta.get("voices", {"main": {"env": "ELEVENLABS_VOICE_ID"}}))
    model = args.model or meta["model_primary"]
    presets = data["presets"]
    lines = data["lines"]

    if args.line:
        lines = [l for l in lines if l["id"] == args.line]
        if not lines:
            sys.exit(f"нет реплики с id {args.line}")

    total = sum(len(l["text"]) for l in data["lines"])
    print(f"Реплик: {len(data['lines'])}. Символов: {total}. Модель: {model}.")

    if args.check:
        return check(data)

    if args.report:
        print(f"\n{'id':22} {'тир':>3} {'симв':>5}  {'пресет':9} голос")
        for l in data["lines"]:
            print(f"{l['id']:22} {l['tier']:>3} {len(l['text']):>5}  {l['preset']:9} {l.get('voice', 'main')}")
        print(f"\nИтого символов: {total}")
        return 0

    if args.dry_run:
        for l in data["lines"]:
            body = payload(l, presets[l["preset"]], model)
            print(f"\n--- {l['id']} ({l['preset']}, seed {l.get('seed')})")
            print(json.dumps(body, ensure_ascii=False, indent=2))
        print(f"\nВсего символов: {total}. Сухой прогон, запросы не отправлялись.")
        return 0

    made = skipped = 0
    for line in lines:
        ogg = ROOT / meta["target_dir"] / f"{line['id']}{meta['target_ext']}"
        if ogg.exists() and not args.force:
            print(f"  = {line['id']} уже есть")
            skipped += 1
            continue
        synth(line, presets[line["preset"]], model, meta["output_format"], not args.no_post)
        print(f"  + {line['id']}")
        made += 1

    print(f"\nГотово: {made}, пропущено: {skipped}.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
