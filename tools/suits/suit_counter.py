"""
The front that is worn at the outpost's counter, and nothing else: whoever weighs there has undersuit, trousers and boots of the coat under it.

What gave it its form: isotopes are weighed and assayed there, out of the casks that they came in, and all of it lies on the counter before one. So it shields what is in front, from the breastbone to the middle of the thighs, for the casks are
lifted up from the floor behind the counter; and behind there is nothing but the two straps that carry it, which cross so that the neck is spared a whole day. It is cut from the quilt that lay under the outer plates of the lander that is the weigh house. That is
no cloth that hangs: it is rows of stiff slabs welded in between two layers, each row over the next like tiles, and it bends only between them. The eyelets of the plates' studs are still in it.
"""
from parts import *  # noqa: F401,F403
from surface import many, creased, drops
import coat_paint
from coat_paint import QUARTER, box, edges_uv, glass, hard, lit, told_box

STUFF = {"quilt": 6, "steel": 8, "rubber": 10, "shell": 14}
# How high the counter's plate is over the floor that one stands on there, in metres, and how thick the boots' soles are.
PLATE, SOLE = 1.05, 0.0217
# The quilt: how many rows of slabs there are, how much a slab swells between its welds, how far the lower edge of a row stands out over the next one, and how thick it is.
ROWS, SWELLS, STEP, THICK = 7, 0.0035, 0.0105, 0.012
LEAN = 0.12            # it is stiff: under what stands out it falls so much inward for each metre, and no more
LIP = 0.050            # how high it stands up before the throat


class Suit:
    def __init__(self, P, _):
        self.P, self.J, self.pieces = P, P.J, []
        self.floor = P.under["p"][:, 2].min()
        self.trunk = Trunk(P)
        self.body = tree(P.under["p"], P.under["f"])
        self.edge = self.floor + PLATE - SOLE
        self.top, self.low = self.J["upperarm_l"][2] + 0.004, self.edge - 0.285
        self.slab = (self.top - self.low) / ROWS
        self.waist = self.J["spine_01"][2]
        # How far out it hangs, at each height and angle, from the top down.
        z = np.linspace(self.top, self.low, 90)
        a = np.linspace(-np.pi, 0, 73)
        r = np.array([self.trunk.radius(a, np.full(len(a), h)) for h in z])
        # She has not the woman's body that it is cut on, and it is stiff: there is air under it, and more where the legs move.
        r += 0.026 + 0.016 * ease(z, self.waist + 0.10, self.waist - 0.05)[:, None]
        for i in range(1, len(z)):
            r[i] = np.maximum(r[i], r[i - 1] - LEAN * (z[i - 1] - z[i]))
        self.hangs = z, a, drawn_even(r, 9)

    def make(self):
        self.front()
        self.straps()
        self.carried_on_it()
        return self.pieces

    def bones(self):
        return []

    def weights(self, form, names):
        pass

    def measures(self, forms):
        """Nothing under the feet or on the head, and no thicker behind than its straps."""
        return {"sole": 0.0, "back": 0.105, "hat": [0.0, 0.0, 0.0], "sealed": True}

    def goes_with(self, p):
        """It bends a little at the waist, and else it is stiff."""
        z = p[:, 2]
        w = np.zeros((len(p), len(self.P.names)))
        up, low = ease(z, self.waist, self.J["spine_03"][2] + 0.03), ease(z, self.waist + 0.06, self.J["pelvis"][2] - 0.02)
        w[:, self.P.at["spine_03"]] = up
        w[:, self.P.at["pelvis"]] = (1 - up) * low
        w[:, self.P.at["spine_01"]] = (1 - up) * (1 - low)
        return w

    def like_body(self, p):
        return four(carried(p, self.P.under))

    def half(self, h):
        """How far round it goes to each side, in radians, at a height: narrow over the breastbone, so that the arms are free, and from the waist round to the sides."""
        return np.radians(37 + 35 * ease(self.top - h, 0.10, 0.30))

    def at(self, u, h, more=0.0):
        """A place on it, -1 to 1 across and at a height, and the way out there."""
        z, a, r = self.hangs
        u, h = np.broadcast_arrays(np.asarray(u, float), np.asarray(h, float))
        turn = -QUARTER + u * self.half(h)
        i = np.interp(-h, -z, np.arange(len(z)))
        j = np.interp(turn, a, np.arange(len(a)))
        i0, j0 = np.minimum(i.astype(int), len(z) - 2), np.minimum(j.astype(int), len(a) - 2)
        b, c = i - i0, j - j0
        far = (r[i0, j0] * (1 - c) + r[i0, j0 + 1] * c) * (1 - b) + (r[i0 + 1, j0] * (1 - c) + r[i0 + 1, j0 + 1] * c) * b
        # What stands up before the throat leans out from it.
        far = far + more + 0.10 * np.maximum(h - self.top, 0)
        out = np.stack([np.cos(turn), np.sin(turn), 0 * turn], -1)
        mid = np.stack([0 * h, self.trunk.middle(h.reshape(-1)).reshape(h.shape), h], -1)
        return mid + out * far[..., None], out

    def lip(self, u):
        """How high its upper edge is over where the first row begins."""
        return LIP * ease(np.abs(u), 0.66, 0.40)

    def sheet_of(self, u, rows, swells):
        """Rows are told by how far down they are, 0 to ROWS, and less than nought in what stands up; with 1 beside it where a row is the lower edge of its slabs."""
        U, D = np.meshgrid(u, [d for d, _ in rows])
        low = np.array([e for _, e in rows], float)[:, None]
        h = np.where(D < 0, self.top - D * self.lip(U), self.top - D * self.slab)
        # The cut follows the hull's panel and not the body: to her left it is a hand longer.
        h = h - 0.030 * (U + 1) / 2 * ease(D, 4.5, ROWS)
        k = np.where(low > 0, 1.0, D - np.floor(D)) * (D >= 0)
        more = STEP * k - STEP / 2
        if swells:
            across = (U + 1) * 1.25 + 0.5 * (np.floor(np.clip(D - 1e-6 * low, 0, ROWS - 1e-6)) % 2)
            bulge = lambda x: 1 - np.abs((x % 1) * 2 - 1) ** 7
            more = more + SWELLS * np.sqrt(np.clip(bulge(k * 0.98 + 0.01) * bulge(across), 0, 1)) * (D >= 0) * ease(1 - np.abs(U), 0, 0.04)
        p, out = self.at(U, h, more)
        body = np.concatenate([(p - out * THICK)[:1], p, (p - out * THICK)[-1:]])
        o = np.concatenate([out[:1], out, out[-1:]])
        sides = []
        for s in (0, -1):
            q = body[:, s].copy()
            q[1:-1] -= o[1:-1, s] * THICK
            sides.append(q[:, None])
        q = sheet(np.concatenate([sides[0], body, sides[1]], 1), False, "front", "Harness", STUFF["quilt"], self.goes_with, self.paint_front)
        if (normals_of(q.p, q.f) * o[:, [0, *range(o.shape[1]), -1]].reshape(-1, 3)).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        pad = lambda x: np.pad(x, 1, "edge").reshape(-1)
        q.carry = {"u": pad(U), "d": pad(D + 0.0)}
        return q

    def front(self):
        rows = [(-1, 0), (0, 0)]
        for i in range(ROWS):
            rows += [(i + 0.5, 0), (i + 1, 1)] + ([(i + 1.012, 0)] if i < ROWS - 1 else [])
        q = self.sheet_of(np.linspace(-1, 1, 9), rows, False)
        fine = [(-1 + i / 12, 0) for i in range(12)]
        for i in range(ROWS):
            fine += [(i + x, 0) for x in np.linspace(0.012 if i else 0, 0.985, 30)] + [(i + 1, 1)]
        f = self.sheet_of(np.linspace(-1, 1, 100), fine, True)
        q.high, q.reach = (f.p, f.f), 0.0180
        self.pieces.append(q)
        self.form = dict(p=q.p, f=q.f, w=q.w)
        self.cloth = tree(q.p, q.f)

    def straps(self):
        """Over each shoulder a broad pad of the quilt, and from it a strap across behind and round to the other side of the waist: they are drawn tight there."""
        m = lambda h: self.trunk.middle(np.array([h]))[0]
        up, neck, z = self.J["upperarm_l"][2], self.J["neck_01"][1], self.edge - 0.040
        for x in (1, -1):
            first, _ = self.at(np.full(2, x * 0.70), np.array([self.top - 0.022, self.top + 0.010]), 0.003)
            last, _ = self.at(np.array([-x * 0.965]), np.array([z]))
            path = spline([first[0], first[1], V(x * 0.114, m(up) - 0.050, up + 0.040), V(x * 0.110, neck + 0.020, up + 0.052), V(x * 0.100, neck + 0.075, up + 0.026), V(x * 0.058, m(up) + 0.14, up - 0.085),
                           V(0, m(up - 0.2) + 0.15, up - 0.180), V(-x * 0.085, m(z + 0.1) + 0.12, z + 0.085), V(-x * 0.150, m(z) + 0.065, z + 0.015), last[0]], 80)
            way = path - np.stack([0 * path[:, 0], self.trunk.middle(path[:, 2]), path[:, 2]], 1)
            top = ease(path[:, 2], up - 0.02, up + 0.04)[:, None]
            on, no = laid(path, self.body, unit(way) * (1 - top) + V(0, 0, 1) * top, 0.0075 if x > 0 else 0.0100, even=30)
            # Both ends lie on the front, where they are fastened.
            k = np.linspace(0, 1, len(on))[:, None]
            for by in (ease(k, 0.17, 0.08), ease(k, 0.90, 0.99)):
                on, no = on * (1 - by) + (path + unit(way) * 0.006) * by, unit(no * (1 - by) + unit(way) * by)
            long = np.r_[0, np.cumsum(np.linalg.norm(np.diff(on, axis=0), axis=1))] / np.linalg.norm(np.diff(on, axis=0), axis=1).sum()

            def part(start, end, count):
                t = np.linspace(start, end, count)
                return tuple(np.stack([np.interp(t, long, v[:, i]) for i in range(3)], 1) for v in (on, unit(no)))
            self.band(*part(0, 0.34, 6), np.interp(np.linspace(0, 1, 6), [0, 0.25, 0.75, 1], [0.052, 0.062, 0.062, 0.050]), 0.0125, "pad", "quilt", self.paint_pad)
            self.band(*part(0.32, 1, 8), np.full(8, 0.044), 0.0045, "strap", "rubber", self.paint_strap)

    def band(self, path, normal, width, thick, name, stuff, paint):
        along = unit(np.gradient(path, axis=0))
        side = unit(np.cross(along, normal))
        up = np.cross(side, along)
        w = np.asarray(width)[:, None] / 2
        rings = np.stack([path - side * w - up * 0.002, path - side * w * 0.94 + up * thick, path + side * w * 0.94 + up * thick, path + side * w - up * 0.002], 1)
        q = sheet(rings, False, name, "Harness", STUFF[stuff], self.like_body, paint)
        if (normals_of(q.p, q.f) * np.repeat(up, 4, 0)).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        self.pieces.append(q)

    def box(self, size, name, stuff, x, z, gap, paint, tilt=0.0, matters=1.5, on=None):
        """A small box fastened on the front: across, along and out. With on it stands as another box does, so far to the side, up and out from the middle of that one."""
        hit = self.cloth.ray_cast(Vector((x, -0.8, z)), Vector((0, 1, 0)), 1.0) if on is None else ((0, 0, 0), (0, -1, 0))
        o, n = np.array(hit[0]), np.array(hit[1])
        n = n if n[1] < 0 else -n
        up = unit(V(math.sin(tilt), 0, math.cos(tilt)) - (V(math.sin(tilt), 0, math.cos(tilt)) @ n) * n)
        axes = np.array([np.cross(up, n), up, n])
        at = o + n * (gap + size[2] / 2)
        if on is not None:
            axes = on.told[1]
            at = on.told[0] + np.array([x, z, gap]) @ axes
        w = carried(at[None], self.form)[0]
        # The corners of a box of one cell are drawn in a little when it is made round.
        q = rounded(np.array(size) * 3 ** (1 / 9), (1, 1, 1), 9, name, "Harness", STUFF[stuff], w, at, axes, paint)
        q.told, q.matters = (at, axes, size), matters
        self.pieces.append(q)
        return q

    def carried_on_it(self):
        """What the work wants at hand: the gauge that says how much there is left in a cell, in its pocket on the left, and to the right a bundle of seals on their wire."""
        z = self.edge + 0.120
        pocket = self.box((0.074, 0.084, 0.020), "pocket", "shell", 0.066, z, -0.002, self.paint_pocket)
        self.box((0.046, 0.066, 0.014), "gauge", "steel", 0.002, 0.052, -0.001, self.paint_gauge, matters=2.2, on=pocket)
        self.box((0.040, 0.066, 0.012), "seals", "steel", -0.076, z + 0.030, 0.0, self.paint_seals, tilt=0.10, matters=2.0)

    # ---- what is painted on them
    def paint_front(self, c, q):
        c.welded = True
        x, y, z = c.p.T
        u, d = c.v["u"], c.v["d"]
        across = u * 0.16                                          # about how many metres it is from the middle
        k = d - np.floor(np.clip(d, 0, ROWS - 1e-4))
        on = (d >= 0) * 1.0
        # The welds between the slabs of a row, pressed flat, and one along the lower edge of each row.
        third = np.abs((((u + 1) * 1.25 + 0.5 * (np.floor(np.clip(d, 0, ROWS - 1e-4)) % 2)) % 1) - 0.5) * 2
        weld = on * np.maximum(ease(third, 0.960, 0.985) * (np.abs(u) < 0.94), ease(np.abs(k - 0.90), 0.050, 0.035))
        c.tone *= 1 - 0.20 * weld
        c.lift(weld * ease(np.abs((x / 0.0042) % 1 - 0.5), 0.40, 0.15), 0.0005)
        # Under the edge of the row above it is dark, and the edges themselves are rubbed.
        c.tone *= 1 - 0.55 * on * (d > 0.5) * ease(k, 0.075, 0.0)
        c.wear += 0.75 * on * ease(k, 0.965, 1.0) * many(c.p, 0.018, 609, 4) + 0.6 * ease(1 - np.abs(u), 0.030, 0.0) * many(c.p, 0.018, 610, 4)
        # Each second row has the eyelets that the hull's plates were bolted through: a steel ring pressed into it, and nothing in it.
        for i in range(0, ROWS, 2):
            for s in (-0.60, 0.60):
                e = np.hypot(across - s * 0.16, (d - i - 0.42) * self.slab)
                ring = ease(np.abs(e - 0.0085), 0.0036, 0.0028)
                c.lift(ring, 0.0016)
                c.other = np.maximum(c.other, ring)
                c.tone *= 1 - 0.78 * ease(e, 0.0058, 0.0046)
        folds = c.bend if c.bend is not None else 0 * u
        c.wear += 0.45 * np.clip(folds, 0, 1) * many(c.p, 0.05, 613, 3)
        c.hollow += 0.6 * np.clip(-folds, 0, 1)
        c.tone *= 0.90 + 0.18 * many(c.p, 0.11, 617, 4)
        # Where one leans on the counter all day it is black and shines, most in the middle; grease is wiped off on it by both hands a little over that, and downward from there it is only dull.
        lean = np.exp(-((z - self.edge - 0.010) / 0.030) ** 2) * ease(np.abs(x), 0.23, 0.06)
        spots = many(c.p, 0.022, 619, 4)
        c.tone *= 1 - 0.52 * lean * (0.75 + 0.25 * spots)
        for s, h in ((-0.135, 0.075), (0.128, 0.050)):
            e = np.hypot((x - s) / 0.040, (z - self.edge - h) / 0.052)
            c.tone *= 1 - 0.42 * ease(e, 1.25, 0.35) * (0.6 + 0.4 * many(np.stack([x + 0.5 * z, z], 1), (0.016, 0.050), 621, 3))
        # Sparks and hot sacks: small burns with a dark ring and a pale middle, and one large where something was set against it.
        burnt = drops(c.p, 0.030, 0.26, 623) * ease(z, self.edge - 0.05, self.edge + 0.02) * ease(z, self.edge + 0.30, self.edge + 0.12)
        c.tone *= 1 - 0.62 * burnt
        c.lift(burnt, -0.0006)
        e = np.hypot((x + 0.036) / 0.026, (z - self.edge - 0.050) / 0.017) + 0.5 * (many(c.p, 0.012, 625, 3) - 0.5)
        c.tone *= (1 - 0.68 * ease(np.abs(e - 0.95), 0.42, 0.10)) * (1 - 0.30 * ease(e, 1.0, 0.7))
        c.lift(creased(c.p, 0.045, 627), -0.0003)
        c.weather(self.floor)

    def paint_pad(self, c, q):
        """The same quilt, cut across its rows, so that it bends over the shoulder; its edges are bound."""
        c.welded = True
        lo, hi = edges_uv(q)
        u, v = (c.uv - lo).T
        wide = hi[0] - lo[0]
        k = np.abs((v / 0.046) % 1 - 0.5) * 2
        c.lift(np.sqrt(np.clip(1 - k ** 5, 0, 1)), 0.0036)
        c.tone *= 1 - 0.34 * ease(k, 0.90, 0.98)
        c.hem(np.minimum(u, wide - u), v, wide=0.016, high=0.0008)
        c.wear += 0.45 * many(c.p, 0.03, 661, 4) * ease(k, 0.6, 0.1)
        c.tone *= 0.84 + 0.20 * many(c.p, 0.07, 663, 4)
        c.weather(self.floor)

    def paint_strap(self, c, q):
        coat_paint.paint_strap(self, c, q)
        # A maker's band down the middle, rubbed away over the shoulder.
        lo, hi = edges_uv(q)
        u = c.uv[:, 0] - (lo[0] + hi[0]) / 2
        c.lift(ease(np.abs(u), 0.0055, 0.0045), 0.0005)

    def paint_pocket(self, c, q):
        """Bent from a bit of hull plate: it keeps its form, so that one gets the gauge out with one hand. Four studs hold it."""
        x, y, z, size, on = told_box(c, q)
        hard(self, c, np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y)) * on + (1 - on) * 0.003, 631)
        for sx in (-1, 1):
            for sy in (-1, 1):
                d = np.hypot(x - sx * 0.029, y - sy * 0.034)
                c.lift(on * ease(d, 0.0036, 0.0026), 0.0012)
                c.tone *= 1 - 0.45 * on * np.clip(1 - np.abs(d - 0.0042) / 0.0012, 0, 1)
        d = box(x, y - 0.016, (0.024, 0.0070), 0.003)
        c.lift(on * ease(d, 0.0008, -0.0010), -0.0014)
        c.tone *= 1 - 0.55 * on * ease(d, 0.0005, -0.0010)

    def paint_gauge(self, c, q):
        """What a cell is held against: a narrow pane with five marks, three of them lit, and under it the two contacts."""
        x, y, z, size, on = told_box(c, q)
        hard(self, c, np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y)) * on + (1 - on) * 0.003, 641)
        pane = glass(c, box(x, y - 0.013, (0.0150, 0.0085), 0.0015), on, 0.30)
        for i in range(5):
            mark = pane * ease(box(x + 0.0104 - 0.0052 * i, y - 0.013, (0.0017, 0.0052), 0.0004), 0.0003, -0.0003)
            if i < 3:
                lit(c, mark)
            else:
                c.tone *= 1 + 0.6 * mark
        for s in (-1, 1):
            d = np.hypot(x - s * 0.011, y - 0.028)
            c.lift(on * ease(d, 0.0032, 0.0024), 0.0014)

    def paint_seals(self, c, q):
        """Thin tags of steel, one on the other on a wire, each with its bars: one is broken off for every sack."""
        x, y, z, size, on = told_box(c, q)
        hard(self, c, np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y)) * on + (1 - on) * 0.003, 651)
        c.tone *= 1.22
        k = z / size[2]
        for s in (-0.25, 0.0, 0.25):
            c.tone *= 1 - 0.6 * (1 - on) * np.clip(1 - np.abs(k - s) / 0.06, 0, 1)
        d = np.hypot(x, y - 0.0245)
        c.tone *= 1 - 0.75 * on * ease(d, 0.0040, 0.0030)
        c.lift(on * ease(np.abs(d - 0.0052), 0.0014, 0.0008), 0.0008)
        c.marked(np.where(on > 0.5, x + 0.0105, 1), y + 0.006, 0.0150, -0.65)
        c.lift(on * ease(np.abs(y - 0.014), 0.0006, 0.0002), -0.0006)


def drawn_even(x, times):
    """A field of numbers without its small hills."""
    for _ in range(times):
        y = np.pad(x, 1, "edge")
        x = (y[:-2, 1:-1] + y[2:, 1:-1] + y[1:-1, :-2] + y[1:-1, 2:] + 4 * x) / 8
    return x
