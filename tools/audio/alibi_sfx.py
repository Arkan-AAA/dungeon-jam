#!/usr/bin/env python3
"""Звуки призрака Алиби — синтез с нуля, без чужих сэмплов.

Пишет 16-бит моно WAV в game/Assets/_Project/Audio/SFX/Alibi:
  ghost_whisper.wav — неразборчивый шёпот (шум через «гласные» фильтры, слоги), петля 4 с;
  ghost_hit.wav     — пугалка: вдох-всасывание наоборот, низкий удар и хвост.

Только стандартная библиотека, детерминированно (seed).
Запуск: python3 tools/audio/alibi_sfx.py
"""

from __future__ import annotations

import math
import random
import struct
import wave
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "game" / "Assets" / "_Project" / "Audio" / "SFX" / "Alibi"
SR = 44100
TAU = 2 * math.pi


def write(name: str, data: list[float], peak: float = 0.89) -> None:
    m = max(1e-9, max(abs(x) for x in data))
    k = peak / m
    OUT.mkdir(parents=True, exist_ok=True)
    with wave.open(str(OUT / name), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, x * k)) * 32767)) for x in data))
    print(f"{name}: {len(data) / SR:.2f} s")


class Biquad:
    """Полосовой/НЧ/ВЧ фильтр (RBJ cookbook), частоту можно менять на ходу."""

    def __init__(self, kind: str, freq: float, q: float = 0.707):
        self.kind, self.q = kind, q
        self.z1 = self.z2 = 0.0
        self.set(freq)

    def set(self, freq: float) -> None:
        w0 = TAU * freq / SR
        cw, sw = math.cos(w0), math.sin(w0)
        a = sw / (2 * self.q)
        if self.kind == "lp":
            b = [(1 - cw) / 2, 1 - cw, (1 - cw) / 2]
        elif self.kind == "hp":
            b = [(1 + cw) / 2, -(1 + cw), (1 + cw) / 2]
        else:
            b = [a, 0.0, -a]
        a0 = 1 + a
        self.b = [x / a0 for x in b]
        self.a = [-2 * cw / a0, (1 - a) / a0]

    def __call__(self, x: float) -> float:
        y = self.b[0] * x + self.z1
        self.z1 = self.b[1] * x - self.a[0] * y + self.z2
        self.z2 = self.b[2] * x - self.a[1] * y
        return y


# Пары формант «гласных» шёпота (Гц): а, о, у, э, ы.
VOWELS = [(800, 1250), (550, 900), (350, 700), (550, 1800), (400, 1500)]


def whisper() -> list[float]:
    rnd = random.Random(7)
    dur = 4.0
    n = int(dur * SR)
    f1, f2 = Biquad("bp", 600, 5.0), Biquad("bp", 1200, 6.0)
    hiss = Biquad("hp", 3500)
    out = [0.0] * n
    # Слоги: случайные длины и паузы, на краях петли — тишина, чтобы шов не щёлкал.
    t = 0.15
    syllables = []
    while t < dur - 0.4:
        length = rnd.uniform(0.12, 0.3)
        syllables.append((t, length, rnd.choice(VOWELS), rnd.random() < 0.35))
        t += length + rnd.uniform(0.03, 0.12) + (rnd.uniform(0.3, 0.6) if rnd.random() < 0.2 else 0)
    for start, length, (a, b), sibilant in syllables:
        i0, i1 = int(start * SR), int((start + length) * SR)
        for i in range(i0, min(i1, n)):
            p = (i - i0) / (i1 - i0)
            env = math.sin(math.pi * p) ** 1.5
            glide = 1 + 0.15 * (p - 0.5)
            f1.set(a * glide)
            f2.set(b * glide)
            x = rnd.uniform(-1, 1)
            v = f1(x) * 1.6 + f2(x) * 1.1
            if sibilant and p < 0.35:
                v += hiss(x) * 0.8 * (1 - p / 0.35)
            out[i] += v * env
    # Второй, тише и «дальше» — шепчут двое.
    delay = int(0.37 * SR)
    lp = Biquad("lp", 1800)
    for i in range(n):
        out[i] += lp(out[(i - delay) % n]) * 0.35
    return out


def hit() -> list[float]:
    rnd = random.Random(19)
    dur = 2.2
    n = int(dur * SR)
    out = [0.0] * n
    # 1) «вдох наоборот»: нарастающий шум 0..0.45 с с поднимающимся фильтром
    swell_end = int(0.45 * SR)
    bp = Biquad("bp", 300, 1.2)
    for i in range(swell_end):
        p = i / swell_end
        bp.set(300 + 2500 * p * p)
        out[i] += bp(rnd.uniform(-1, 1)) * (p ** 2.5) * 2.0
    # 2) удар: низкий тон с падением + щелчок
    ph = 0.0
    lp = Biquad("lp", 700)
    for j in range(n - swell_end):
        t = j / SR
        f = 70 * math.exp(-t * 5) + 32
        ph += f / SR
        body = math.sin(TAU * ph) * math.exp(-t * 2.8) * 1.4
        click = lp(rnd.uniform(-1, 1)) * math.exp(-t * 30) * 1.2
        # 3) хвост: диссонанс двух высоких синусов, тает
        ring = (math.sin(TAU * 1131 * t) + math.sin(TAU * 1187 * t)) * 0.06 * math.exp(-t * 1.8) * min(1, t / 0.05)
        out[swell_end + j] += math.tanh((body + click) * 1.5) + ring
    return out


def main() -> None:
    write("ghost_whisper.wav", whisper(), 0.8)
    write("ghost_hit.wav", hit())


if __name__ == "__main__":
    main()
