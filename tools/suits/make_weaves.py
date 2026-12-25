"""
The small patterns that every suit's cloth, leather and metal is made of: sixteen squares in one picture, each of which goes on without a seam.

  blender -b --offline-mode --factory-startup --python-exit-code 7 -P make_weaves.py -- <out.webp>

Red and green are the slope, blue how high it is, alpha how rough. How large each square is in the world, in metres, is in client/materials/suit.gdshader.
"""
import os, sys
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "person"))
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
import paint  # noqa: E402
from tool_paths import allowed  # noqa: E402

N = 512
Y, X = np.meshgrid(np.arange(N) / N, np.arange(N) / N, indexing="ij")
rng = np.random.default_rng(4)


def cloud(fine, coarse=0.0, along=1.0):
    """Chance that goes round, with hills of about so many to the square; drawn out along x if along is more than 1."""
    k = np.fft.fftfreq(N) * N
    ky, kx = np.meshgrid(k, k, indexing="ij")
    r = np.hypot(kx * along, ky)
    f = np.exp(-(r / fine) ** 2) * (1 - np.exp(-(r / max(coarse, 0.5)) ** 2))
    x = np.fft.ifft2(np.fft.fft2(rng.standard_normal((N, N))) * f).real
    return x / x.std()


def threads(n, over=1, step=1, thick=0.9):
    """A weave: n threads each way; each goes over so many and under so many, and the next begins a step on."""
    u, v = X * n, Y * n
    i, j = np.floor(u), np.floor(v)
    way = ((i * step + j) % (2 * over)) < over
    fu, fv = u - i - 0.5, v - j - 0.5
    warp = np.sqrt(np.clip(1 - (2 * fu / thick) ** 2 * 0.9, 0, 1)) * (0.62 + 0.38 * np.cos(np.pi * fv))
    weft = np.sqrt(np.clip(1 - (2 * fv / thick) ** 2 * 0.9, 0, 1)) * (0.62 + 0.38 * np.cos(np.pi * fu))
    return np.where(way, np.maximum(warp, weft * 0.45), np.maximum(weft, warp * 0.45))


def cells(n, seed):
    """Small fields with furrows between them, as in leather: how near the furrow each point is."""
    r = np.random.default_rng(seed)
    p = (np.stack(np.meshgrid(np.arange(n), np.arange(n), indexing="ij"), -1) + r.uniform(0.05, 0.95, (n, n, 2))) / n
    q = np.stack([Y, X], -1)
    i = np.floor(q * n).astype(int)
    a, b = np.full((N, N), 9.0), np.full((N, N), 9.0)
    for dy in (-2, -1, 0, 1, 2):
        for dx in (-2, -1, 0, 1, 2):
            c = i + np.array([dy, dx])
            w = p[c[..., 0] % n, c[..., 1] % n] + np.floor(c / n)
            d = np.hypot(*(np.moveaxis(q - w, -1, 0))) * n
            a, b = np.minimum(a, d), np.minimum(np.maximum(a, d), b)
    return np.clip((b - a) / 0.35, 0, 1)


def drops(n, small, seed):
    """Water that stands in drops."""
    r = np.random.default_rng(seed)
    h = np.zeros((N, N))
    for _ in range(n):
        cy, cx, s = r.uniform(), r.uniform(), small * r.uniform(0.4, 1.0) ** 1.6
        dy, dx = (Y - cy + 0.5) % 1 - 0.5, (X - cx + 0.5) % 1 - 0.5
        h = np.maximum(h, np.sqrt(np.clip(1 - (dx * dx + (dy * r.uniform(0.75, 1.0)) ** 2) / s ** 2, 0, 1)) * s / small)
    return h


def net(n, wide):
    """Fine ridges in three ways, so many to the square: what keeps a tear from running on."""
    ridge = lambda t: np.clip(1 - np.abs((t % 1) - 0.5) * 2 / wide, 0, 1)
    return np.maximum(ridge(Y * n), np.maximum(ridge(X * n + Y * n / 2), ridge(X * n - Y * n / 2)))


rib = 0.5 - 0.5 * np.cos(2 * np.pi * X * 8)
stitch = 10
u = X * stitch
side = np.where(u % 1 < 0.5, 1, -1)
vee = np.abs(((Y * stitch * 1.3 // 1 * 0 + Y * 13 + side * ((u % 1) - 0.5) * 1.3) % 1) - 0.5) * 2
knit = np.sqrt(np.clip(1 - (((u * 2) % 1 - 0.5) * 2) ** 2 * 0.85, 0, 1)) * (0.55 + 0.45 * np.sqrt(np.clip(1 - vee ** 2 * 0.8, 0, 1)))
# Height in parts of the square's side; how rough.
layers = [
    (net(8, 0.16) * 0.0016 + cloud(170, 40) * 0.0002 + cloud(8, 2) * 0.0010, 0.6 - 0.10 * net(8, 0.16) + 0.05 * cloud(20)),                                # the membrane of coat and cape
    (cells(9, 21) * 0.0060 + cells(22, 22) * 0.0016 + net(12, 0.12) * 0.0008, 0.55 + 0.12 * cloud(20)),                              # heat-mirror cloth, creased
    (rib ** 0.7 * 0.030 + cloud(120, 20) * 0.0010 * rib, 0.75 - 0.15 * rib),                                              # ribbed seal
    (threads(40, 2) * 0.0045 + cloud(160, 20, 0.6) * 0.0016, 0.8 + 0.06 * cloud(60)),                                     # wool cloth
    (threads(26, 2) * 0.0060 + cloud(130, 12, 3) * 0.0028, 0.85 + 0.06 * cloud(60)),                                      # a blanket
    (cells(40, 3) * 0.0012 + cloud(14, 2) * 0.0008, 0.6 + 0.06 * cloud(16)),                                               # the boots' mould
    (threads(26) * 0.0085 + cloud(120, 30) * 0.0008, 0.7 + 0.08 * cloud(30)),                                             # pack cloth
    (cloud(150, 40) * 0.0008 + cloud(16, 3) * 0.0008, 0.6 + 0.05 * cloud(40)),                                             # the hat's mould
    (cloud(12, 2) * 0.0007 + cloud(180, 60, 0.2) * 0.0001, 0.42 + 0.10 * cloud(18) + 0.05 * cloud(120, 40, 0.15)),         # sheet steel
    (cloud(20, 4) * 0.0012, 0.36 + 0.10 * cloud(24)),                                                                     # brass
    (cloud(60, 8) * 0.0018, 0.75 + 0.08 * cloud(24)),                                                                     # rubber
    (cells(46, 8) * 0.0026 + cloud(18, 3) * 0.0030, 0.55 + 0.09 * cloud(18) - 0.05 * cells(46, 8)),                       # glove leather
    (knit * 0.040 + cloud(150, 30, 1) * 0.0020, 0.9 + 0.05 * cloud(40)),                                                  # knitted wool
    (drops(420, 0.030, 5) * 0.012, 0.5 + 0 * X),                                                                          # small drops of rain
    (drops(90, 0.060, 6) * 0.022, 0.5 + 0 * X),                                                                           # large ones
    (cloud(40, 4) * 0.0040 + cloud(120, 20) * 0.0010, 0.9 + 0.05 * cloud(30)),                                            # mud
]
rows = []
for h, rough in layers:
    dx, dy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * N / 2, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * N / 2
    z = np.sqrt(1 + dx * dx + dy * dy)
    lo, hi = np.percentile(h, 0.5), np.percentile(h, 99.5)
    rows.append(np.stack([0.5 - 0.5 * dx / z, 0.5 - 0.5 * dy / z, np.clip((h - lo) / (hi - lo + 1e-9), 0, 1), np.clip(rough, 0, 1)], -1))
# The engine cuts the picture up from its upper left corner; the file is written with its first row at the bottom.
out = np.concatenate([np.concatenate(rows[4 * r:4 * r + 4], 1) for r in (3, 2, 1, 0)], 0)
paint.write(out, allowed(sys.argv[sys.argv.index("--") + 1]), light=False, quality=94)
