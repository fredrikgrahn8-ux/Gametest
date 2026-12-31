#!/usr/bin/env python3
"""Makes the game's sound layers: from the free recordings named in client/sounds/SOURCES.md, and by arithmetic.

    python3 -I tools/sound/make.py <downloads> <client/sounds> [<pictures>]

<downloads> holds one folder for each source (see SOURCES.md). Everything is worked out again from the same seed, so a run
gives the same sounds. Each layer ends at the loudness that its line asks for, with its true peak at -1.5 dB at most, and is
written down in levels.tsv, which the tests hold against the rule library's own table. inputs.sha256, beside this file, names
every recording that was used.
Needs numpy and the system's libsndfile, and nothing else.
"""
import hashlib
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import numpy as np  # noqa: E402
import snd  # noqa: E402
from tool_paths import allowed  # noqa: E402

R = 44100
SRC, OUT = allowed(sys.argv[1]), allowed(sys.argv[2])
PICTURES = allowed(sys.argv[3]) if len(sys.argv) > 3 else None
rng = np.random.default_rng(20261223)
PEAK = -1.5
made = []
used = set()


# ---------------------------------------------------------------- the tools
def take(path, start=0.0, length=None, stereo=False):
    """A piece of a recording, at the game's rate."""
    used.add(path)
    a, r = snd.read(os.path.join(SRC, path), start, length)
    a = snd.resample(a, r, R)
    return a if stereo else a.mean(1)


def onsets(x, count, least=0.25, rise=0.12):
    """Where the first <count> blows begin: the first sample over a share of the peak, <least> seconds apart."""
    found, i, level = [], 0, rise * np.abs(x).max()
    while len(found) < count:
        over = np.nonzero(np.abs(x[i:]) > level)[0]
        if not len(over):
            break
        found.append(i + int(over[0]))
        i = found[-1] + int(least * R)
    return found


def cut(x, at, length, before=0.004, out=0.05):
    """From just before <at>, with a soft start and end."""
    a = max(0, at - int(before * R))
    return fade(x[a:a + int((before + length) * R)].copy(), before / 2, out)


def first(x, length, before=0.004, out=0.05, rise=0.12):
    return cut(x, onsets(x, 1, rise=rise)[0], length, before, out)


def fade(x, into=0.002, out=0.03):
    n, m = max(2, int(into * R)), max(2, int(out * R))
    n, m = min(n, len(x)), min(m, len(x))
    x = x.copy()
    x[:n] = (x[:n].T * np.linspace(0, 1, n)).T
    x[-m:] = (x[-m:].T * np.cos(np.linspace(0, np.pi / 2, m)) ** 2).T
    return x


def shape(x, gain, rounded=False):
    """The sound through a gain that is a function of the frequency; the length is kept, and with <rounded> the end meets the start."""
    n = len(x)
    size = n if rounded else 1 << int(np.ceil(np.log2(n + R // 8)))
    f = np.fft.rfftfreq(size, 1 / R)
    g = gain(f)
    y = np.fft.irfft((np.fft.rfft(x, size, axis=0).T * g).T, size, axis=0)
    return y[:n]


def low(f0, order=2):
    return lambda f: 1 / np.sqrt(1 + (f / f0) ** (2 * order))


def high(f0, order=2):
    return lambda f: 1 / np.sqrt(1 + (f0 / np.maximum(f, 1e-3)) ** (2 * order))


def band(f0, f1, order=2):
    return lambda f: low(f1, order)(f) * high(f0, order)(f)


def speed(x, by):
    """Played faster (by over 1) or slower: the pitch follows."""
    n = int(len(x) / by)
    return np.interp(np.arange(n) * by, np.arange(len(x)), x)


def mix(length, *layers):
    """Layers of (sound, gain, seconds in); a length of None is as long as they need."""
    ends = [int(at * R) + len(x) for x, _, at in layers]
    y = np.zeros(int(length * R) if length else max(ends))
    for x, g, at in layers:
        a = int(at * R)
        k = min(len(x), len(y) - a)
        if k > 0:
            y[a:a + k] += x[:k] * g
    return y


def unit(x):
    return x / max(np.abs(x).max(), 1e-9)


def spray(length, gain, channels=1, wide=1.0, wrap=True):
    """Noise whose strength is a function of time and frequency. It meets itself at the end, so that it goes round."""
    n = int(length * R)
    size = 2048
    hop = size // 4
    win = np.hanning(size)
    f = np.fft.rfftfreq(size, 1 / R)
    y = np.zeros((n, channels))
    middle = rng.standard_normal(n)
    for c in range(channels):
        own = rng.standard_normal(n)
        x = middle * np.sqrt(1 - wide) + own * np.sqrt(wide) if channels > 1 else own
        for at in (j * n // (n // hop) for j in range(n // hop)):
            i = np.arange(at, at + size) % n
            y[i, c] += np.fft.irfft(np.fft.rfft(x[i] * win) * gain((at + size / 2) % n / R, f)) * win / 1.5
    if not wrap:
        y = fade(y)
    return y[:, 0] if channels == 1 else y


def around(length, parts, seed):
    """A slow, even wander between 0 and 1 that goes round after <length> seconds."""
    g = np.random.default_rng(seed)
    a = [(g.uniform(0.5, 1) / k ** 0.6, k, g.uniform(0, 2 * np.pi)) for k in range(1, parts + 1)]
    top = sum(p[0] for p in a)
    return lambda t: 0.5 + 0.5 * sum(p[0] * np.sin(2 * np.pi * p[1] * t / length + p[2]) for p in a) / top * 1.6


def goes_round(x, length, over=1.5):
    """A recording made to go round: its end is laid over its start, as strong all the way."""
    n, m = int(length * R), int(over * R)
    y = x[:n].copy()
    t = np.linspace(0, np.pi / 2, m)
    a, b = x[:m], x[n:n + m]
    alike = (a * b).sum() / np.sqrt((a * a).sum() * (b * b).sum())
    y[:m] = ((a.T * np.sin(t) + b.T * np.cos(t)) / np.sqrt(1 + 2 * alike * np.sin(t) * np.cos(t))).T
    return y


def ring(freqs, falls, gains, length):
    """A struck body: damped tones."""
    t = np.arange(int(length * R)) / R
    return sum(g * np.sin(2 * np.pi * f * t + i) * np.exp(-t / d) for i, (f, d, g) in enumerate(zip(freqs, falls, gains)))


def drops(length, each, make, channels=1):
    """<each> small sounds a second, put down by chance and going round."""
    n = int(length * R)
    y = np.zeros((n, channels))
    for _ in range(rng.poisson(each * length)):
        x = make()
        i = (rng.integers(n) + np.arange(len(x))) % n
        side = rng.uniform(0.15, 0.85) if channels == 2 else 1
        for c in range(channels):
            y[i, c] += x * (np.sqrt(side if c else 1 - side) if channels == 2 else 1)
    return y[:, 0] if channels == 1 else y


def grain(f0, f1, fall, strong=1.0):
    """One small click: a breath of noise in a band."""
    n = int(fall * 7 * R) + 8
    x = rng.standard_normal(n) * np.exp(-np.arange(n) / (fall * R))
    x[:6] *= np.linspace(0, 1, 6)
    return shape(x, band(f0, f1)) * strong


def saw(phase, dull):
    """A tone of all harmonics, weaker the higher, from its phase in turns."""
    return sum(np.sin(2 * np.pi * k * phase) / k ** dull for k in range(1, 24))


def held(x, ceiling):
    """The highest peaks are bent softly down, never cut."""
    knee = 0.6 * ceiling
    a = np.abs(x)
    over = a > knee
    y = x.copy()
    y[over] = np.sign(x[over]) * (knee + (ceiling - knee) * np.tanh((a[over] - knee) / (ceiling - knee)))
    return y


def save(name, x, lufs, loop=False):
    """At its loudness (the whole of a loop; the loudest 400 ms of a blow), with the true peak held."""
    x = np.asarray(x, float)
    if not loop:
        x = shape(x, high(25))
        x = fade(x, 0.001, 0.02)
    else:
        x = x - x.mean(0)
    ceiling = 10 ** ((PEAK - 0.5) / 20)
    for _ in range(8):
        i, m = snd.loud(x, R)
        now = i if loop else m
        if abs(now - lufs) < 0.05 and np.abs(x).max() <= ceiling:
            break
        x = held(x * 10 ** ((lufs - now) / 20), ceiling)
    path = os.path.join(OUT, name + (".ogg" if loop else ".wav"))
    snd.write(path, x, R, 0.5)
    back, _ = snd.read(path)
    i, m = snd.loud(back, R)
    peak = snd.tpeak(back, R)
    joint = np.abs(back[0] - back[-1]).max() / max(np.sqrt((back ** 2).mean()), 1e-9)
    step = np.abs(np.diff(back, axis=0)).max() / max(np.sqrt((back ** 2).mean()), 1e-9)
    made.append((name, path, len(back) / R, back.shape[1], i if loop else m, peak, joint if loop else 0, step))
    print(f"{name:18} {len(back) / R:6.2f} s  {'loop' if loop else 'once'} {i if loop else m:6.1f} LUFS  peak {peak:5.1f}  joint {joint if loop else 0:4.2f} of {step:4.2f}  {os.path.getsize(path) // 1024:4} kB", flush=True)


ONCE, LOOP, SHOT = -26, -23, -18

# ---------------------------------------------------------------- weather
gust, slow = around(24, 9, 1), around(24, 4, 2)
save("wind-low", spray(24, lambda t, f: (0.35 + 0.65 * gust(t)) * band(70, 260 + 240 * gust(t), 1)(f) * low(2500, 2)(f), 2, 0.7), LOOP, True)


def edge(t, f):
    g = gust((t + 5) % 24)
    at = 420 + 520 * g + 90 * slow(t)
    return g ** 1.6 * (np.exp(-(np.log(np.maximum(f, 1) / at) / 0.32) ** 2) + 0.5 * np.exp(-(np.log(np.maximum(f, 1) / (at * 2.1)) / 0.12) ** 2) + 0.12 * band(1500, 6000)(f)) + 0.05 * band(200, 900)(f)


save("wind-high", spray(24, edge, 2, 0.8), LOOP, True)
flutter = around(12, 70, 3)
save("wind-hood", spray(12, lambda t, f: flutter(t) ** 2 * band(35, 170, 2)(f) + 0.03 * band(300, 1500)(f), 2, 0.5), LOOP, True)
howl = shape(take("commons-howling-wind/Howling_wind.ogg", 30, 22), lambda f: band(180, 1800)(f))
save("wind-walls", goes_round(howl, 20, 2), LOOP, True)
real = shape(take("archive-rain-bcn/RAIN07072014BCN.ogg", 88, 23, True), high(450))
save("rain-ground", goes_round(real, 20, 2)[:, :] * 1.0 / np.abs(real).std() * 0.05 + 0.03 * drops(20, 500, lambda: grain(900, 5200, 0.0016, rng.uniform(0.2, 1) ** 2), 2), LOOP, True)
save("rain-stone", drops(12, 420, lambda: grain(2200, 9000, 0.0011, rng.uniform(0.1, 1) ** 3), 2) + 0.05 * spray(12, lambda t, f: band(1500, 7000)(f), 2)[:12 * R], LOOP, True)


def on_plate():
    f0 = np.exp(rng.uniform(np.log(380), np.log(2600)))
    return rng.uniform(0.15, 1) ** 2 * (ring([f0, f0 * 2.71], [0.03, 0.012], [0.8, 0.4], 0.25) + mix(0.25, (grain(1500, 7000, 0.001), 0.5, 0)))


save("rain-metal", drops(12, 75, on_plate, 2) + 0.03 * spray(12, lambda t, f: band(700, 4000)(f), 2)[:12 * R], LOOP, True)
save("rain-hood", drops(12, 60, lambda: grain(180, 1100, 0.006, rng.uniform(0.15, 1) ** 2), 2) + 0.25 * drops(12, 90, lambda: grain(1500, 4200, 0.0018, rng.uniform(0.1, 1) ** 2), 2), LOOP, True)
save("night-air", spray(24, lambda t, f: (0.6 + 0.4 * slow(t)) * (band(90, 420, 2)(f) + 0.02 * np.exp(-(np.log(np.maximum(f, 1) / 3100) / 0.05) ** 2))), LOOP, True)
for k, f0 in enumerate((1150, 1480, 940)):
    t = np.arange(int(0.16 * R)) / R
    save(f"fog-drip-{k + 1}", np.sin(2 * np.pi * (f0 * t + 1100 * t * t)) * np.exp(-t / 0.018) + mix(0.16, (grain(2000, 8000, 0.0008), 0.25, 0)), ONCE)

# ---------------------------------------------------------------- steps, clothes, breath
KEN = "kenney-impact/"


def stones(count, over, f0, f1, fall=0.0022):
    """Many small clicks, the most of them early: gravel under a sole."""
    return mix(over + 0.05, *[(grain(f0 * rng.uniform(0.7, 1.4), f1, fall * rng.uniform(0.5, 1.6)), rng.uniform(0.15, 1) ** 1.5, over * rng.beta(1.3, 2.4)) for _ in range(count)])


for k in range(5):
    hard = first(take(f"{KEN}footstep_concrete_00{k}.ogg"), 0.1, 0.002, 0.03)
    grass = first(take(f"{KEN}footstep_grass_00{k}.ogg"), 0.34, 0.006, 0.12)
    soft = first(take(f"{KEN}impactSoft_medium_00{k}.ogg"), 0.11, 0.002, 0.05)
    heel = shape(unit(hard), low(500))
    save(f"step-grass-{k + 1}", mix(0.34, (unit(grass), 1, 0), (shape(unit(soft), low(350)), 0.35, 0)), ONCE)
    save(f"step-gravel-{k + 1}", mix(0.24, (unit(stones(26, 0.085, 1500, 7500)), 1, 0), (unit(stones(12, 0.06, 1200, 5000)), 0.55, 0.085), (heel, 0.5, 0)), ONCE)
    save(f"step-rock-{k + 1}", mix(0.2, (unit(hard), 1, 0), (unit(stones(6, 0.05, 2500, 9000, 0.0014)), 0.3, 0.02)), ONCE)
    f0 = rng.uniform(260, 420)
    squelch = spray(0.3, lambda t, f: np.exp(-((t - 0.07) / 0.05) ** 2) * np.exp(-(np.log(np.maximum(f, 1) / (f0 + 2600 * max(0, t - 0.03))) / 0.35) ** 2), wrap=False)
    pops = mix(0.3, *[(ring([rng.uniform(350, 900)], [0.008], [1], 0.05), rng.uniform(0.2, 0.8), rng.uniform(0.06, 0.2)) for _ in range(5)])
    save(f"step-mud-{k + 1}", mix(0.3, (unit(squelch), 1, 0), (unit(pops), 0.35, 0), (shape(unit(soft), low(260)), 0.8, 0)), ONCE)
    plate = first(take(f"{KEN}impactPlate_light_00{k}.ogg"), 0.4, 0.002, 0.2)
    save(f"step-metal-{k + 1}", mix(0.45, (unit(hard), 0.7, 0), (speed(unit(plate), 0.62), 0.55, 0.003)), ONCE)
    splash = spray(0.42, lambda t, f: np.exp(-t / 0.09) * min(1, t / 0.012) * band(420, 3500 - 3000 * min(t, 0.4), 1)(f), wrap=False)
    bubbles = mix(0.42, *[(ring([rng.uniform(450, 1300)], [0.014], [1], 0.08), rng.uniform(0.1, 0.6), rng.uniform(0.03, 0.28)) for _ in range(9)])
    save(f"step-water-{k + 1}", mix(0.42, (unit(splash), 1, 0), (unit(bubbles), 0.4, 0)), ONCE)
RPG = "kenney-rpg/"
for k, name in enumerate(("cloth1", "cloth2", "cloth3", "cloth4")):
    save(f"gear-{k + 1}", shape(first(take(f"{RPG}{name}.ogg"), 0.35, 0.02, 0.15, 0.06), band(250, 6500)), ONCE)
for k, name in enumerate(("clothBelt", "clothBelt2", "beltHandle1", "beltHandle2")):
    save(f"gear-heavy-{k + 1}", first(take(f"{RPG}{name}.ogg"), 0.4, 0.02, 0.15, 0.06), ONCE)


def breath(into, wait, out, rough):
    """In through the nose and mouth, a pause, and out: noise through a mouth's hollows."""
    whole = into + wait + out + 0.12

    def mouth(t, f):
        if t < into:
            s, hollows = np.sin(np.pi * t / into) ** 1.4 * 0.7, ((900, 0.25, 0.6), (1900, 0.2, 1), (3400, 0.2, 0.5))
        elif t > into + wait:
            u = min(1, (t - into - wait) / out)
            s, hollows = np.sin(np.pi * u ** 0.55) ** 1.2, ((520, 0.35, 1), (1250, 0.22, 0.7), (2600, 0.25, 0.3))
        else:
            return 0 * f
        return s * sum(g * np.exp(-(np.log(np.maximum(f, 1) / (c * k_)) / w) ** 2) for c, w, g in hollows) + s * rough * band(300, 5000)(f)

    k_ = rng.uniform(0.93, 1.07)
    return spray(whole, mouth, wrap=False)


for k in range(3):
    save(f"breath-easy-{k + 1}", breath(0.75, 0.12, 0.95, 0.03), ONCE)
    save(f"breath-hard-{k + 1}", breath(0.34, 0.03, 0.46, 0.10), ONCE)

# ---------------------------------------------------------------- the work at the silo
BOX, MEC = "bb-toolbox/", "bb-mechanisms/"
burn = around(8, 160, 5)
crackle = drops(8, 14, lambda: grain(1200, 9000, 0.0025, rng.uniform(0.2, 1) ** 2))
flame = spray(8, lambda t, f: (0.75 + 0.35 * burn(t)) * (0.55 * band(900, 9000, 1)(f) + 1.5 * burn(t) * band(55, 210)(f)))
save("torch-burn", unit(flame) + 0.45 * unit(crackle)[:len(flame)], LOOP, True)
click = first(take(BOX + "Flashlight Clicky 1.wav"), 0.03)
rush = spray(1.0, lambda t, f: min(1, (max(0, t - 0.09) / 0.05)) * np.exp(-max(0, t - 0.14) / 0.3) * (0.5 * band(700, 8000, 1)(f) + 1.6 * band(60, 240)(f)), wrap=False)
save("torch-light", mix(1.0, (unit(click), 0.5, 0), (unit(rush), 1, 0)), ONCE)
out = spray(0.4, lambda t, f: np.exp(-t / 0.05) * (band(200, 5000, 1)(f) + 2 * band(60, 200)(f)), wrap=False)
save("torch-out", mix(0.4, (unit(out), 1, 0), (shape(unit(click), low(3000)), 0.4, 0.06)), ONCE)
groan = speed(take(RPG + "creak2.ogg"), 0.42)
save("torch-bind", mix(1.6, (unit(groan), 1, 0), (unit(stones(60, 1.2, 1500, 9000, 0.003)), 0.35, 0.05), (unit(first(take(KEN + "impactPlate_heavy_001.ogg"), 0.4)), 0.4, 0.02)), ONCE)

n = 6 * R
t = np.arange(n) / R
# Four strokes of different length: a small motor that is given work and let go, not a hum that never ends.
strokes = ((0.0, 1.5, 1.0), (1.85, 0.9, 1.12), (3.1, 1.7, 0.94), (5.1, 0.7, 1.05))
pull = sum(np.clip((t - a) / 0.12, 0, 1) * np.clip((a + d - t) / 0.2, 0, 1) for a, d, _ in strokes)
turn = sum(k * (np.clip((t - a) / 0.25, 0, 1) ** 0.5 * (1 - 0.12 * np.clip((t - a) / d, 0, 1))) * ((t >= a) & (t < a + d + 0.2)) for a, d, k in strokes)
whirr = saw(np.cumsum(205 * turn) / R, 1.1) * (0.75 + 0.25 * np.sin(2 * np.pi * 27 * t)) * pull
teeth = take(MEC + "Ratchet Muted 4.wav")
teeth = mix(6, *[(unit(cut(teeth, i, 0.04, 0.002, 0.02)), 0.5 + 0.4 * (j % 3 == 0), 0.1 + j * 0.37) for j, i in enumerate((onsets(teeth, 6, 0.06, 0.2) * 3)[:15])])
save("breach-tool", shape(unit(whirr), band(420, 3200, 1), True) * 0.5 + 0.8 * teeth + 0.10 * pull * spray(6, lambda t, f: band(2000, 7000)(f))[:n], LOOP, True)
button = take(MEC + "Click Button 1.wav")
save("lock-tick", first(button, 0.05, 0.001, 0.03) + mix(0.054, (ring([2350, 3900], [0.008, 0.005], [0.12, 0.06], 0.05), 0.5 * np.abs(button).max(), 0.001))[:len(first(button, 0.05, 0.001, 0.03))], ONCE)
save("lock-answer", mix(0.7, (unit(first(button, 0.05)), 0.5, 0), (unit(first(take(MEC + "Spring Loaded Blade 5.wav"), 0.3)), 0.7, 0.08), (unit(first(take(BOX + "Good Thunk.wav"), 0.25)), 0.9, 0.16)), ONCE)

# Two calls of a horn that rises, in four seconds: low enough to go far.
n = 4 * R
t = np.arange(n) / R
u = t % 2
pitch = 392 + 130 * np.clip(u / 1.1, 0, 1) ** 1.5 - 60 * np.clip((u - 1.25) / 0.3, 0, 1)
call = np.clip(u / 0.05, 0, 1) * np.clip((1.55 - u) / 0.22, 0, 1)
horn = saw(np.cumsum(pitch) / R, 0.75) + 0.6 * saw(np.cumsum(pitch * 1.498) / R, 0.9)
horn = shape(np.tanh(unit(horn) * 2.2) * call, lambda f: band(330, 1500, 1)(f) * low(4500)(f) * (1 + 1.2 * np.exp(-(np.log(np.maximum(f, 1) / 1050) / 0.3) ** 2)), True)
save("alarm", horn, LOOP, True)

for k, (name, length) in enumerate((("Ratchet Muted 1.wav", 0.32), ("Ratchet Muted 2.wav", 0.5), ("Ratchet Harsh 1.wav", 0.8))):
    save(f"bolt-{k + 1}", shape(first(take(MEC + name), length, out=0.06), low(7000, 1)), ONCE)
for k in range(2):
    clink = first(take(f"{KEN}impactMetal_light_00{k * 2}.ogg"), 0.3)
    save(f"bolt-drop-{k + 1}", mix(0.75, *[(unit(speed(clink, 1 + 0.03 * j)), 0.55 ** j, a) for j, a in enumerate((0, 0.21, 0.35, 0.44, 0.50))]), ONCE)
thump = take(BOX + "Big Thump.wav")
blow = cut(thump, onsets(thump, 2, 0.3, 0.3)[-1], 0.5, 0.003, 0.2)
heavy = speed(first(take(KEN + "impactPlate_heavy_002.ogg"), 0.45), 0.55)
save("hatch", mix(1.9, (unit(first(take(BOX + "Metal Hinge 1.wav"), 0.5)), 0.4, 0), (unit(speed(take(RPG + "creak1.ogg"), 0.6)), 0.7, 0.12), (unit(blow), 1, 1.15), (unit(heavy), 0.6, 1.16)), ONCE)
save("yoke", mix(1.6, (unit(speed(take(RPG + "creak3.ogg"), 0.35)), 0.6, 0), (unit(heavy), 1, 0.85), (unit(first(take(MEC + "Pipe Wrench 5.wav"), 0.5)), 0.4, 0.8)), ONCE)
steam = spray(1.6, lambda t, f: min(1, t / 0.03) * np.exp(-t / 0.42) * band(1600, 9000, 1)(f), wrap=False)
save("tank-loose", mix(2.0, (unit(speed(first(take(KEN + "impactPlate_heavy_000.ogg"), 0.45), 0.42)), 1, 0), (unit(first(take(MEC + "Pipe Wrench 7.wav"), 0.7)), 0.45, 0.01), (unit(blow), 0.7, 0), (unit(steam), 0.32, 0.12)), ONCE)
groans = mix(8, *[(unit(speed(take(f"{RPG}creak{j}.ogg"), s)), g, a) for j, s, g, a in ((1, 0.33, 0.9, 0.3), (3, 0.28, 0.7, 2.7), (2, 0.36, 0.8, 4.2), (3, 0.4, 0.5, 6.6))])
t = np.arange(8 * R) / R
save("lift-strain", shape(groans, low(1800), True) + 0.10 * shape(saw(56 * t, 1.1) * (0.85 + 0.15 * np.sin(2 * np.pi * 3.5 * t)), low(600), True) + 0.03 * spray(8, lambda t, f: band(200, 1500)(f))[:8 * R], LOOP, True)
save("set-down", mix(1.1, (unit(blow), 1, 0), (unit(heavy), 0.55, 0.01), (unit(first(take(BOX + "Shake Nail Box 3.wav"), 0.3)), 0.25, 0.09), (unit(stones(25, 0.25, 900, 5000)), 0.3, 0.03)), ONCE)
wrench, harsh = take(MEC + "Pipe Wrench 3.wav"), take(MEC + "Ratchet Muted 5.wav")
save("repair", mix(7, (unit(fade(wrench[:3 * R], 0.01, 0.1)), 0.8, 0.1), (unit(fade(harsh, 0.01, 0.1)), 0.5, 3.4), (unit(first(take(BOX + "Metal Hinge 2.wav"), 0.6)), 0.4, 4.9), (unit(fade(harsh, 0.01, 0.1)), 0.45, 5.5)), LOOP - 3, True)
save("tool-up", mix(0.6, (unit(first(take(RPG + "beltHandle2.ogg"), 0.4, 0.02, 0.1, 0.06)), 1, 0), (unit(first(take(RPG + "metalClick.ogg"), 0.2)), 0.5, 0.22)), ONCE)
save("tool-down", mix(0.6, (unit(first(take(KEN + "impactPlate_light_003.ogg"), 0.4)), 0.6, 0), (shape(unit(first(take(KEN + "impactSoft_medium_001.ogg"), 0.15)), low(900)), 1, 0)), ONCE)
save("crate-up", mix(0.9, (unit(speed(take(RPG + "creak3.ogg"), 0.7)), 0.45, 0.05), (unit(first(take(RPG + "cloth1.ogg"), 0.5, 0.02, 0.2, 0.06)), 1, 0.1), (unit(stones(12, 0.12, 900, 5000)), 0.3, 0)), ONCE)
save("crate-down", mix(0.8, (unit(first(take(KEN + "impactSoft_heavy_001.ogg"), 0.45)), 1, 0), (unit(speed(first(take(KEN + "impactPlate_medium_001.ogg"), 0.4), 0.7)), 0.4, 0.004), (unit(stones(16, 0.15, 900, 5000)), 0.3, 0.02)), ONCE)
lamp = take(BOX + "Flashlight Clicky 1.wav")
save("lamp", cut(lamp, onsets(lamp, 1)[0], 0.22), ONCE)

# ---------------------------------------------------------------- the buoy, and work far away
t = np.arange(int(1.1 * R)) / R
ping = lambda f0, a: np.where(t > a, np.sin(2 * np.pi * f0 * (t - a)) * np.exp(-np.maximum(t - a, 0) / 0.16) * np.clip((t - a) / 0.012, 0, 1), 0)
save("buoy-call", ping(740, 0) + 0.8 * ping(988, 0.24) + 0.12 * ping(1480, 0), ONCE)
beat = shape(mix(8, *[(fade(ring([46, 71, 118], [0.12, 0.09, 0.05], [1, 0.6, 0.35], 0.6), 0.004, 0.1), 1 if j % 2 else 0.8, 0.1 + j * 0.8) for j in range(10)]), low(400), True)
save("work-far", unit(beat) + 0.16 * shape(saw(31 * np.arange(8 * R) / R, 0.7), low(320), True) + 0.22 * unit(spray(8, lambda t, f: band(120, 700, 1)(f))[:8 * R]), LOOP, True)

# ---------------------------------------------------------------- weapons: the same two real ones, near and at a distance
GUN = "firearm/"
for name, near, far in (("carbine", "D_32P.wav", "D_24P.wav"), ("rifle", "W_29P.wav", "W_24P.wav")):
    a, b = take(GUN + near), take(GUN + far)
    for k, i in enumerate(onsets(a, 2, 1.5, 0.25)):
        save(f"{name}-near-{k + 1}", cut(a, i, 0.55, 0.002, 0.3), SHOT)
    for k, i in enumerate(onsets(b, 2, 1.5, 0.25)):
        save(f"{name}-far-{k + 1}", cut(b, i, 1.9, 0.002, 0.9), SHOT)
b = take(GUN + "D_24P.wav")
i = onsets(b, 1, 1.5, 0.25)[0]
save("tail-open", shape(fade(b[i + int(0.12 * R):i + int(2.6 * R)], 0.05, 1.2), low(1800, 1)), ONCE)
grey = b[i:i + int(0.5 * R)]
hills = mix(4.4, *[(shape(speed(grey, 1), low(c, 2)), g, a) for a, g, c in ((0.42, 0.5, 1400), (0.93, 0.8, 950), (1.35, 0.45, 800), (1.9, 0.5, 620), (2.7, 0.28, 480), (3.4, 0.16, 380))])
rumble = spray(4.4, lambda t, f: min(1, t / 0.4) * np.exp(-t / 1.1) * band(60, 700 - 130 * min(t, 4), 1)(f), wrap=False)
save("tail-valley", mix(4.4, (unit(hills), 1, 0), (unit(rumble), 0.35, 0.15)), ONCE)
for k, name in enumerate(("Spring Loaded Blade 3.wav", "Spring Loaded Blade 1.wav")):
    a = take(MEC + name)
    save(f"action-{k + 1}", shape(cut(a, onsets(a, 1)[0], 0.22, 0.002, 0.1), band(400, 7000, 1)), ONCE)
bolt = take(MEC + "Jagged Scissors 1.wav")
save("action-bolt-1", mix(0.9, *[(unit(cut(bolt, p, 0.14, 0.002, 0.06)), g, at) for p, g, at in zip(onsets(bolt, 2, 0.2, 0.2) * 2, (0.8, 1, 0.6, 0.9), (0, 0.13, 0.46, 0.6))]), ONCE)
for k in range(2):
    tin = speed(first(take(f"{KEN}impactMetal_light_00{k + 1}.ogg"), 0.24), 1.7)
    save(f"casing-{k + 1}", mix(0.5, *[(unit(tin), 0.5 ** j, a) for j, a in enumerate((0, 0.13, 0.21, 0.26))]), ONCE)
for k in range(3):
    save(f"suit-hit-{k + 1}", mix(0.5, (unit(first(take(f"{KEN}impactPunch_heavy_00{k}.ogg"), 0.4)), 1, 0), (unit(speed(first(take(f"{KEN}impactPlate_medium_00{k}.ogg"), 0.4), 0.8)), 0.45, 0.002)), SHOT)

# ---------------------------------------------------------------- the interface: dry and short
tap = first(take(MEC + "Click Button 3.wav"), 0.028, 0.001, 0.018)
save("ui-tick", shape(tap, band(900, 6000, 1)), ONCE)
save("ui-yes", mix(0.12, (shape(unit(tap), band(700, 6000, 1)), 0.8, 0), (shape(unit(tap), band(1100, 7000, 1)), 1, 0.055)), ONCE)
dull = shape(grain(120, 700, 0.012), low(900))
save("ui-no", mix(0.2, (unit(dull), 1, 0), (unit(dull), 0.9, 0.085)), ONCE)
save("ui-notice", mix(0.2, (ring([1244], [0.03], [1], 0.15), 1, 0), (shape(unit(tap), band(900, 6000, 1)), 0.6, 0)), ONCE)

# ---------------------------------------------------------------- the outpost
hum = shape(take("bb-fans/Outdoor AC Unit.wav", 4, 23), low(1600, 1))
save("outpost-hum", goes_round(hum, 20, 2), LOOP, True)
pulse = lambda: fade(ring([62, 118, 205, 390], [0.018, 0.014, 0.008, 0.004], [1, 0.7, 0.4, 0.25], 0.12), 0.0015, 0.02)
motor = np.zeros(6 * R)
for j in range(6 * 24):
    p = pulse() * (1 + 0.14 * np.sin(2 * np.pi * j / 4) + rng.uniform(-0.05, 0.05))
    motor[(int(j * R / 24) + np.arange(len(p))) % len(motor)] += p
save("generator", unit(motor) + 0.18 * unit(goes_round(shape(take("bb-fans/Dehumidifier.wav", 3, 7), band(300, 3500, 1)), 6, 0.8)), LOOP, True)


def halyard():
    f0 = rng.choice([1870, 1980, 2110])
    return rng.uniform(0.25, 1) * (ring([f0, f0 * 1.61, f0 * 2.42], [0.09, 0.05, 0.02], [1, 0.45, 0.25], 0.5) + mix(0.5, (grain(2000, 8000, 0.001), 0.7, 0)))


line = drops(10, 1.7, halyard)
flap = around(10, 90, 8)
save("flag-line", unit(line) + 0.55 * unit(spray(10, lambda t, f: max(0, flap(t) - 0.45) ** 2 * band(130, 1400, 1)(f))[:10 * R]), LOOP, True)

# ---------------------------------------------------------------- whoever takes aim. Last, and without <rng>, so that no other file is other for it
t = np.arange(2 * R) / R
save("aim-tone", sum(g * np.sin(2 * np.pi * 330 * k * t) for k, g in ((1, 1), (2, 0.32), (3, 0.14), (4, 0.05))), LOOP, True)

with open(os.path.join(OUT, "levels.tsv"), "w", encoding="utf-8") as f:
    f.write("file\tseconds\tchannels\tlufs\ttrue_peak_db\n")
    for name, path, s, c, l, p, _, _ in made:
        f.write(f"{os.path.basename(path)}\t{s:.2f}\t{c}\t{l:.1f}\t{p:.1f}\n")
with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "inputs.sha256"), "w", encoding="utf-8") as f:
    for path in sorted(used):
        with open(os.path.join(SRC, path), "rb") as g:
            f.write(f"{hashlib.sha256(g.read()).hexdigest()}  {path}\n")
if PICTURES:
    cols, w, h = 8, 260, 160
    rows = (len(made) + cols - 1) // cols
    sheet = np.full((rows * (h + 6), cols * (w + 6), 3), 60, np.uint8)
    for k, (name, path, *_) in enumerate(made):
        a, r = snd.read(path)
        y, x = k // cols * (h + 6), k % cols * (w + 6)
        one = snd.picture(a, r, w, h - 45, wave=45)
        sheet[y:y + h, x:x + w] = one
        snd.png(os.path.join(PICTURES, name + ".png"), snd.picture(a, r, 800, 300, wave=120))
    snd.png(os.path.join(PICTURES, "all.png"), sheet)
    print("\n".join(f"row {k // cols} col {k % cols}: {m[0]}" for k, m in enumerate(made)))
