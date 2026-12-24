"""
What is painted on a suit's picture, point by point: seams with their stitches, hems, pockets, laces, where it wears, where the rain comes first and where the mud does.

A Canvas is every point of the picture that one part covers, with its place on the person and its place on the cloth in metres. Heights are in metres too, and become form.
"""
import numpy as np
from kit import ease, unit


def chance(i, seed):
    """A number of chance, 0 to 1, for each cell of whole numbers."""
    i = i.astype(np.int64)
    h = (i[..., 0] * 73856093) ^ (i[..., 1] * 19349663) ^ ((i[..., 2] if i.shape[-1] > 2 else 0) * 83492791) ^ (seed * 2654435761 & 0x7FFFFFFF)
    h = (h ^ (h >> 13)) * 1274126177 & 0x7FFFFFFF
    return ((h ^ (h >> 16)) & 0xFFFF).astype(np.float32) / 65535.0


def noise(p, size, seed=0):
    """Soft chance over places, 0 to 1; size is how far apart its hills are."""
    q = np.asarray(p, np.float32) / np.asarray(size, np.float32)
    i = np.floor(q)
    f = q - i
    f = f * f * (3 - 2 * f)
    i = i.astype(np.int64)
    k = q.shape[-1]
    out = 0
    for c in range(2 ** k):
        d = np.array([(c >> b) & 1 for b in range(k)])
        w = np.prod(np.where(d, f, 1 - f), -1)
        out = out + w * chance(i + d, seed)
    return out


def many(p, size, seed=0, times=4):
    """Several sizes of it, each half as large and half as strong."""
    s, a, t = 0, 1.0, 0
    for i in range(times):
        s = s + a * noise(np.asarray(p) + 7.31 * i, np.asarray(size) / 2 ** i, seed + i)
        t += a
        a *= 0.5
    return s / t


def creased(p, size, seed=0):
    """Thin lines, as where a stiff cloth has been folded: 1 on a line."""
    n = noise(p, size, seed) * 0.65 + noise(np.asarray(p) * 1.9 + 3.1, size, seed + 9) * 0.35
    return np.clip(1 - np.abs(n - 0.5) * 16, 0, 1)


def drops(p, size, share, seed):
    """Round spots of chance, no two alike: one in each cube of so large a side, where its chance is under the share that has one there; 1 within."""
    q = np.asarray(p, np.float32) / size
    i, out = np.floor(q - 0.5).astype(np.int64), np.zeros(len(q), np.float32)
    for c in range(8):
        cell = i + np.array([(c >> b) & 1 for b in range(3)])
        middle = cell + 0.5 + 0.6 * (np.stack([chance(cell, seed + 10 * k) for k in (1, 2, 3)], 1) - 0.5)
        far = 0.12 + 0.36 * chance(cell, seed + 40) ** 2
        out = np.maximum(out, ease(np.linalg.norm(q - middle, axis=1), far, far * 0.55) * (chance(cell, seed + 50) < share))
    return out


class Canvas:
    def __init__(self, p, n, uv, bend, v=None):
        self.p, self.n, self.uv = p, n, uv
        self.v = v or {}                    # what else the part's points tell
        self.welded = False                 # pressed together instead of sewn: no thread, no holes
        self.bend = bend                    # how it is folded there: more than 0 on a ridge, less in a hollow
        z = np.zeros(len(p), np.float32)
        self.h, self.tone, self.wear, self.mud, self.rain, self.hollow, self.other = z.copy(), z + 1, z.copy(), z.copy(), z.copy(), z.copy(), z.copy()

    LAYERS = ("h", "tone", "wear", "mud", "rain", "hollow", "other")

    def some(self, k):
        """A canvas of only some of the points, to paint on where a whole one is not needed; back() puts it in its place."""
        c = Canvas(self.p[k], self.n[k], self.uv[k], None if self.bend is None else self.bend[k])
        c.welded = self.welded
        for name in self.LAYERS:
            setattr(c, name, getattr(self, name)[k].copy())
        return c

    def back(self, k, c):
        for name in self.LAYERS:
            getattr(self, name)[k] = getattr(c, name)

    def near(self, path):
        """How far each point is from a line of points; far away it is only far."""
        path = np.asarray(path, np.float32)
        best = np.full(len(self.p), 1.0, np.float32)
        for a, b in zip(path[:-1], path[1:]):
            m, room = (a + b) / 2, np.linalg.norm(b - a) / 2 + 0.07
            k = np.nonzero(np.abs(self.p - m).max(1) < room)[0]
            q = self.p[k] - a
            t = np.clip(q @ (b - a) / ((b - a) @ (b - a) + 1e-9), 0, 1)
            best[k] = np.minimum(best[k], np.linalg.norm(q - t[:, None] * (b - a), axis=1))
        return best

    def lift(self, how, height):
        """Raises it, as much as says how, 0 to 1."""
        self.h += np.asarray(how, np.float32) * height

    def lift_at(self, k, how, height):
        """The same for some of the points."""
        self.h[k] += np.asarray(how, np.float32) * height

    def thread(self, d, s, pitch=0.0034, wide=0.00085, pale=0.30):
        """A row of stitches, or a pressed weld: d is how far beside the row, s how far along it."""
        if self.welded:
            line = np.clip(1 - np.abs(d) / (1.5 * wide), 0, 1) ** 0.5
            self.h -= line * (0.00022 + 0.00016 * ease(np.abs((s / 0.0022) % 1 - 0.5), 0.35, 0.20))
            self.tone *= 1 - 0.16 * line
            return line
        a = (s / pitch) % 1
        on = np.clip(1 - np.abs(d) / wide, 0, 1) ** 0.6 * ease(np.abs(a - 0.5), 0.40, 0.30)
        hole = np.clip(1 - np.hypot(d, (np.minimum(a, 1 - a)) * pitch) / 0.0009, 0, 1)
        self.h += on * 0.00030 - hole * 0.00035 - np.clip(1 - np.abs(d) / 0.0030, 0, 1) * 0.00022
        self.tone *= 1 + pale * on - 0.45 * hole
        return on

    def seam(self, d, s, on=1.0, wide=0.0095, rows=2, high=0.0009):
        """Two pieces of cloth sewn over each other: a step on one side of the line, with rows of stitches on it. On says where the seam is, 0 to 1."""
        on = np.broadcast_to(np.asarray(on, np.float32), d.shape)
        k = on > 0.01
        if not k.any():
            return
        c = Canvas(self.p[k][:, :1], None, None, None)
        c.welded = self.welded
        x, t, o = d[k], s[k], on[k]
        c.h += (ease(x, -0.0004, 0.0008) * ease(x, wide + 0.0012, wide)) * high - np.clip(1 - np.abs(x) / 0.0012, 0, 1) * 0.0005
        c.tone *= 1 - 0.30 * np.clip(1 - np.abs(x + 0.0003) / 0.0010, 0, 1)
        for r in range(rows):
            c.thread(x - (0.0018 + r * (wide - 0.0036)), t)
        self.h[k] += c.h * o
        self.tone[k] *= 1 + (c.tone - 1) * o
        self.wear[k] += 0.22 * o * np.clip(1 - np.abs(x - wide / 2) / (wide * 0.7), 0, 1)

    def hem(self, d, s, wide=0.022, high=0.0010, on=1.0):
        """An edge that is turned in and sewn down: d is how far in from the edge."""
        on = np.broadcast_to(np.asarray(on, np.float32), d.shape)
        self.h += ease(d, wide + 0.0010, wide - 0.0004) * high * on
        k = (on > 0.01) & (np.abs(d - wide + 0.003) < 0.006)
        c = Canvas(self.p[k][:, :1], None, None, None)
        c.welded = self.welded
        c.thread(d[k] - wide + 0.0030, s[k])
        self.h[k] += c.h * on[k]
        self.tone[k] *= 1 + (c.tone - 1) * on[k]
        self.wear += 0.50 * ease(d, 0.0050, 0.0) * on

    def tape(self, d, on=1.0, wide=0.016, high=0.0005):
        """A weld with a tape over it: d is how far from the line between the two panels."""
        on = np.broadcast_to(np.asarray(on, np.float32), d.shape)
        over = ease(np.abs(d), wide / 2 + 0.0004, wide / 2 - 0.0004) * on
        self.h += over * high - 0.0005 * on * np.clip(1 - np.abs(d) / 0.0011, 0, 1)
        self.tone *= 1 + 0.10 * over - 0.30 * on * np.clip(1 - np.abs(np.abs(d) - wide / 2 - 0.0006) / 0.0010, 0, 1)
        self.wear += 0.16 * over
        return over

    def panel(self, d, tone=0.85, wide=0.016, high=0.0007):
        """A panel of a tougher sort, welded on: d is less than nought within it."""
        on = ease(d, 0.0004, -0.0004)
        self.h += on * high
        self.tone *= 1 + (tone - 1) * on
        self.tape(d + wide / 2, wide=wide)
        return on

    def slit(self, x, y, long, wide=0.022):
        """An opening that shuts tight: a lip on each side of a line, a flat all round it, and at its upper end the tab that is drawn. X across, y along, from its middle."""
        q = np.hypot(np.maximum(np.abs(y) - long / 2, 0), x)
        self.h += ease(q, wide / 2 + 0.0004, wide / 2 - 0.0004) * 0.0007
        self.tone *= 1 - 0.30 * np.clip(1 - np.abs(q - wide / 2) / 0.0010, 0, 1)
        within = np.abs(y) < long / 2
        self.h += within * (np.clip(1 - np.abs(np.abs(x) - 0.0022) / 0.0018, 0, 1) ** 0.5 * 0.0013 - np.clip(1 - np.abs(x) / 0.0009, 0, 1) * 0.0010)
        self.tone *= 1 - 0.55 * within * np.clip(1 - np.abs(x) / 0.0012, 0, 1)
        tab = ease(np.maximum(np.abs(x) / 0.0060, np.abs(y + long / 2 - 0.012) / 0.0120), 1.04, 0.96)
        self.h += tab * 0.0022
        self.tone *= 1 - 0.35 * tab

    def patch(self, x, y, half, high=0.0016, corner=0.010, rows=1, inset=0.0045):
        """A piece sewn on: x and y from its middle, its half size; what comes back is 1 on it."""
        qx, qy = np.abs(x) - half[0] + corner, np.abs(y) - half[1] + corner
        d = np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - corner       # less than nought within
        on = ease(d, 0.0005, -0.0006)
        self.h += on * high - np.clip(1 - np.abs(d - 0.0006) / 0.0014, 0, 1) * 0.0004
        self.tone *= 1 - 0.35 * np.clip(1 - np.abs(d - 0.0008) / 0.0014, 0, 1)
        near = np.abs(d) < 0.03
        along = np.where(np.abs(x) / half[0] > np.abs(y) / half[1], y, x)
        for r in range(rows):
            k = near & (np.abs(d + inset + r * 0.006) < 0.004)
            c = Canvas(self.p[k][:, :1], None, None, None)
            c.welded = self.welded
            c.thread(d[k] + inset + r * 0.006, along[k])
            self.h[k] += c.h
            self.tone[k] *= c.tone
        self.wear += 0.45 * np.clip(1 - np.abs(d + 0.0012) / 0.0035, 0, 1)
        return on

    def button(self, x, y, r=0.0085, high=0.0026, holes=4):
        """A sewn button, or a rivet when it has no holes."""
        d = np.hypot(x, y)
        on = ease(d, r + 0.0004, r - 0.0006)
        self.h = np.where(on > 0, np.maximum(self.h, 0) * (1 - on) + on * (np.maximum(self.h, 0) + high * (1 - 0.35 * np.clip(1 - np.abs(d - r * 0.45) / (r * 0.4), 0, 1))), self.h)
        if holes:
            for sx in (-1, 1):
                for sy in (-1, 1):
                    q = np.hypot(x - sx * r * 0.22, y - sy * r * 0.22)
                    self.h -= 0.0012 * ease(q, r * 0.16, r * 0.08)
                    self.tone *= 1 - 0.5 * ease(q, r * 0.16, r * 0.08)
        self.tone *= 1 - 0.40 * np.clip(1 - np.abs(d - r - 0.0008) / 0.0016, 0, 1)
        return on

    def latch(self, x, y, half=(0.0130, 0.0078), high=0.0034):
        """What a suit is closed with: a flat slab that is pressed down on its other half, with a groove for a gloved nail."""
        qx, qy = np.abs(x) - half[0] + 0.003, np.abs(y) - half[1] + 0.003
        d = np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - 0.003
        on = ease(d, 0.0004, -0.0006)
        self.h = np.where(on > 0, self.h * (1 - on) + on * (np.maximum(self.h, 0) + high * (1 - 0.4 * ease(d, -0.0022, -0.0002))), self.h)
        groove = on * ease(np.abs(x - 0.35 * half[0]), 0.0015, 0.0008) * ease(np.abs(y), half[1] * 0.72, half[1] * 0.60)
        self.h -= groove * 0.0016
        self.tone *= (1 - 0.60 * groove) * (1 - 0.45 * np.clip(1 - np.abs(d - 0.0009) / 0.0016, 0, 1))
        return on

    def marked(self, x, y, high=0.010, much=0.8):
        """A maker's mark and a lot in painted bars, no letters: a ring, and strokes of different width beside it. Half worn off."""
        ring = ease(np.abs(np.hypot(x, y) - high * 0.42), high * 0.12, high * 0.07)
        at, bars = high * 0.95, np.zeros(len(x), np.float32)
        for i, w in enumerate((3, 1, 1, 2, 1, 3, 2, 1)):
            w = w * high * 0.075
            bars = np.maximum(bars, ease(np.abs(x - at - w / 2), w / 2 + 0.0002, w / 2 - 0.0002) * ease(np.abs(y), high * (0.5 if i % 3 else 0.62), high * (0.5 if i % 3 else 0.62) - 0.0004))
            at += w + high * 0.10
        near = np.nonzero(np.maximum(ring, bars) > 0)[0]
        left = np.zeros(len(x), np.float32)
        left[near] = np.maximum(ring, bars)[near] * ease(many(self.p[near], 0.006, 311, 3), 0.36, 0.48)
        self.tone *= 1 + much * left

    def rubbed(self, middle, size, much=1.0):
        """Where something rubs: a place on the person, and how far it reaches."""
        d = np.linalg.norm((self.p - np.asarray(middle, np.float32)) / np.asarray(size, np.float32), axis=1)
        self.wear += much * np.exp(-1.6 * d * d)

    def pressed_line(self, a, b, wide, much=1.0):
        """The same along a line, as under a strap."""
        a, b = np.asarray(a, np.float32), np.asarray(b, np.float32)
        t = np.clip(((self.p - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1)
        d = np.linalg.norm(self.p - a - t[:, None] * (b - a), axis=1)
        self.wear += much * np.exp(-1.6 * (d / wide) ** 2)

    def weather(self, floor=0.0, tall=1.8):
        """Where the rain comes first, by how it faces the sky and how high it is; and where the mud does."""
        up = self.n[:, 2]
        z = (self.p[:, 2] - floor) / tall
        self.rain += np.clip(0.50 + 0.42 * up + 0.10 * z + 0.22 * (many(self.p, 0.09, 31, 3) - 0.5), 0, 1)
        # The heels throw it up from below and behind: a film at the ground, and over it fine drops, close at first and then fewer and fewer.
        low = np.maximum(self.p[:, 2] - floor, 0)
        k = np.nonzero(low < 0.95)[0]
        p, l = self.p[k], low[k]
        behind = 0.30 + 0.70 * ease(self.n[k, 1], -0.35, 0.55)
        inside = 1 + 0.5 * ease(-self.n[k, 0] * np.sign(p[:, 0]), 0.2, 0.8) * (l < 0.5)
        thick = behind * inside * (0.45 + 1.1 * ease(many(p, 0.075, 41, 3), 0.35, 0.68))
        got = 0.95 * np.exp(-l / 0.080) * (0.45 + 0.9 * many(p, 0.016, 47, 4))
        for size, reach, much, seed in ((0.0120, 0.32, 0.62, 43), (0.0068, 0.27, 0.70, 44), (0.0230, 0.19, 0.42, 45)):
            got = np.maximum(got, drops(p, size, much * thick * np.exp(-l / reach), seed))
        self.mud[k] += np.clip(got, 0, 1)
