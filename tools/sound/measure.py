#!/usr/bin/env python3
"""Measures a recording and draws it: python3 -I tools/sound/measure.py <file> [<picture.png>] [<copy.ogg>]"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import numpy as np  # noqa: E402
import snd  # noqa: E402
from tool_paths import allowed  # noqa: E402

a, rate = snd.read(allowed(sys.argv[1]))
whole, most = snd.loud(a, rate)
flat = int((np.abs(a) > 0.999).sum())
print(f"{len(a) / rate:.1f} s, {a.shape[1]} ch at {rate} Hz: {whole:.1f} LUFS, loudest 400 ms {most:.1f}, true peak {snd.tpeak(a, rate):.1f} dB, samples at the ceiling {flat}")
step = 2 * rate
for at in range(0, len(a), step):
    piece = a[at:at + step]
    if len(piece) > rate // 2:
        i, m = snd.loud(piece, rate)
        print(f"  {at / rate:5.0f} s  {i:6.1f} LUFS  most {m:6.1f}  peak {20 * np.log10(np.abs(piece).max() + 1e-9):6.1f} dB")
if len(sys.argv) > 2:
    snd.png(allowed(sys.argv[2]), snd.picture(a, rate, 1800, 520, wave=160))
if len(sys.argv) > 3:
    snd.write(allowed(sys.argv[3]), a, rate, 0.6)
