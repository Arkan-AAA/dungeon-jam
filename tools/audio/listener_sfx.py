#!/usr/bin/env python3
"""Звуки Слухача — синтез с нуля, без чужих сэмплов (лицензия проекта).

Пишет 16-бит моно WAV в game/Assets/_Project/Audio/SFX/Listener:
  lis_drone.wav     — низкий гул-«присутствие», петля 8 с (3D, слышно издалека);
  lis_breath.wav    — хриплое дыхание, петля 4 с (3D, вблизи);
  lis_clicks.wav    — щелчки-эхолокация, петля 3 с (3D, когда вслушивается);
  lis_shriek.wav    — визг-стингер, когда услышал игрока и сорвался в погоню;
  lis_step.wav      — тяжёлый шаг;
  lis_heartbeat.wav — удар сердца игрока (2D), петля 0.8 с, темп меняется pitch.

Только стандартная библиотека. Детерминированно (seed), повторный запуск даёт те же файлы.
Запуск: python3 tools/audio/listener_sfx.py
"""

from __future__ import annotations

import math
import random
import struct
import wave
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "game" / "Assets" / "_Project" / "Audio" / "SFX" / "Listener"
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
    """Полосовой/НЧ/ВЧ фильтр (RBJ cookbook)."""

    def __init__(self, kind: str, freq: float, q: float = 0.707):
        w0 = TAU * freq / SR
        cw, sw = math.cos(w0), math.sin(w0)
        a = sw / (2 * q)
        if kind == "lp":
            b = [(1 - cw) / 2, 1 - cw, (1 - cw) / 2]
        elif kind == "hp":
            b = [(1 + cw) / 2, -(1 + cw), (1 + cw) / 2]
        else:  # bp, пик 0 дБ
            b = [a, 0.0, -a]
        a0 = 1 + a
        self.b = [x / a0 for x in b]
        self.a = [-2 * cw / a0, (1 - a) / a0]
        self.z1 = self.z2 = 0.0

    def __call__(self, x: float) -> float:
        y = self.b[0] * x + self.z1
        self.z1 = self.b[1] * x - self.a[0] * y + self.z2
        self.z2 = self.b[2] * x - self.a[1] * y
        return y


def loop_crossfade(data: list[float], fade_s: float) -> list[float]:
    """Склеить хвост с началом, чтобы петля шла без щелчка."""
    n = int(fade_s * SR)
    body = data[: len(data) - n]
    tail = data[len(data) - n:]
    for i in range(n):
        g = i / n
        body[i] = body[i] * g + tail[i] * (1 - g)
    return body


def drone() -> list[float]:
    rnd = random.Random(11)
    dur = 8.0 + 1.0
    n = int(dur * SR)
    lp = Biquad("lp", 120)
    lp2 = Biquad("lp", 400)
    out = []
    for i in range(n):
        t = i / SR
        # Целое число периодов модуляций на 8 с — петля дышит ровно.
        am = 0.65 + 0.35 * math.sin(TAU * t / 8.0) * math.sin(TAU * t * 0.375)
        x = (math.sin(TAU * 41.0 * t) + 0.8 * math.sin(TAU * 43.5 * t + 1.3)
             + 0.35 * math.sin(TAU * 82.25 * t) + 0.2 * math.sin(TAU * 123.0 * t + 0.4))
        rumble = lp(rnd.uniform(-1, 1)) * 6.0
        grit = lp2(rnd.uniform(-1, 1)) * 0.6 * (0.5 + 0.5 * math.sin(TAU * t * 0.25))
        out.append((x * 0.5 + rumble + grit) * am)
    return loop_crossfade(out, 1.0)


def breath() -> list[float]:
    rnd = random.Random(23)
    dur = 4.0 + 0.5
    n = int(dur * SR)
    bp_in = Biquad("bp", 1400, 1.6)
    bp_out = Biquad("bp", 700, 1.2)
    rasp_f = Biquad("bp", 260, 4.0)
    out = []
    for i in range(n):
        t = (i / SR) % 4.0
        # вдох 0..1.4 с (выше, со свистом), выдох 1.7..3.6 с (ниже, с хрипом)
        e_in = math.sin(math.pi * min(1, t / 1.4)) ** 2 if t < 1.4 else 0.0
        e_out = math.sin(math.pi * (t - 1.7) / 1.9) ** 1.5 if 1.7 <= t < 3.6 else 0.0
        noise = rnd.uniform(-1, 1)
        rasp = 0.5 + 0.5 * math.copysign(1, math.sin(TAU * (38 + 9 * math.sin(TAU * t)) * t))
        x = bp_in(noise) * e_in * 1.1 + bp_out(noise) * e_out * 1.4
        x += rasp_f(noise * rasp) * e_out * 2.2
        out.append(x)
    return loop_crossfade(out, 0.5)


def clicks() -> list[float]:
    rnd = random.Random(37)
    dur = 3.0
    n = int(dur * SR)
    out = [0.0] * n
    times = [0.05, 0.19, 0.27, 0.92, 1.03, 1.11, 1.18, 2.05, 2.21]
    for t0 in times:
        f = rnd.uniform(2300, 3600)
        for echo, (delay, gain) in enumerate([(0.0, 1.0), (0.11, 0.3), (0.23, 0.12)]):
            start = int((t0 + delay) * SR)
            length = int(0.012 * SR)
            for j in range(length):
                k = start + j
                if k >= n:
                    k -= n  # заворачиваем эхо в начало петли
                env = math.exp(-j / (0.0025 * SR))
                out[k] += math.sin(TAU * f * j / SR) * env * gain + rnd.uniform(-0.2, 0.2) * env * gain
    # тихий «скрежет зубов» в паузах
    hp = Biquad("hp", 3000)
    for i in range(n):
        out[i] += hp(rnd.uniform(-1, 1)) * 0.015
    return out


def shriek() -> list[float]:
    rnd = random.Random(41)
    dur = 1.7
    n = int(dur * SR)
    bp = Biquad("bp", 1800, 0.8)
    out = []
    phases = [0.0, 0.0, 0.0, 0.0]
    detune = [1.0, 1.013, 0.987, 1.5]
    for i in range(n):
        t = i / SR
        attack = min(1.0, t / 0.04)
        decay = math.exp(-max(0.0, t - 0.25) * 2.4)
        f = 520 + 900 * math.sin(math.pi * min(1, t / 0.5)) - 260 * t + 40 * math.sin(TAU * 17 * t)
        x = 0.0
        for v in range(4):
            phases[v] += f * detune[v] / SR
            x += 2 * (phases[v] % 1.0) - 1  # пила
        x = x / 4 + bp(rnd.uniform(-1, 1)) * 1.6
        x = math.tanh(x * 2.5)  # перегруз — визг, а не флейта
        out.append(x * attack * decay)
    return out


def step() -> list[float]:
    rnd = random.Random(53)
    dur = 0.4
    n = int(dur * SR)
    lp = Biquad("lp", 900)
    out = []
    ph = 0.0
    for i in range(n):
        t = i / SR
        f = 95 * math.exp(-t * 9) + 38
        ph += f / SR
        body = math.sin(TAU * ph) * math.exp(-t * 11)
        grit = lp(rnd.uniform(-1, 1)) * math.exp(-t * 40) * 1.5
        out.append(body + grit)
    return out


def heartbeat() -> list[float]:
    dur = 0.8
    n = int(dur * SR)
    out = [0.0] * n
    for t0, amp in ((0.0, 1.0), (0.24, 0.7)):
        ph = 0.0
        for j in range(int(0.18 * SR)):
            t = j / SR
            f = 62 * math.exp(-t * 6) + 30
            ph += f / SR
            k = int(t0 * SR) + j
            if k < n:
                out[k] += math.sin(TAU * ph) * math.exp(-t * 22) * amp * min(1, t / 0.004)
    return out


def main() -> None:
    write("lis_drone.wav", drone(), 0.8)
    write("lis_breath.wav", breath())
    write("lis_clicks.wav", clicks())
    write("lis_shriek.wav", shriek())
    write("lis_step.wav", step())
    write("lis_heartbeat.wav", heartbeat())


if __name__ == "__main__":
    main()
