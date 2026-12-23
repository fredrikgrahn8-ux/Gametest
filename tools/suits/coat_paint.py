"""What is painted on each part of the waxed coat. Every function has the coat, the canvas (see surface.py) and the part; a part's own measures are in part.told."""
import numpy as np
from kit import ease, unit
from surface import many, noise, creased

QUARTER = np.pi / 2


def folds(c, much=1.0):
    """A waxed cloth goes pale on its ridges, and is dark in its hollows."""
    if c.bend is not None:
        c.wear += much * 0.42 * np.clip(c.bend, 0, 1)
        c.hollow += np.clip(-c.bend, 0, 1)


def sleeve(self, c):
    """For each point: which arm, how far along it, how far round it in metres from its outside, and the limb's length to the elbow and the hand."""
    J = self.J
    best = None
    for s in "lr":
        chain = [J[f"upperarm_{s}"], J[f"lowerarm_{s}"], J[f"hand_{s}"]]
        far, r, out = self.P.limb(c.p, chain)
        el = np.linalg.norm(chain[1] - chain[0])
        d = np.where((far < el)[:, None], unit(chain[1] - chain[0]), unit(chain[2] - chain[1]))
        up = np.where((far < el)[:, None], self.up[f"upperarm_{s}"], self.up[f"lowerarm_{s}"])
        up = unit(up - (up * d).sum(1)[:, None] * d)
        a = np.arctan2((np.cross(d, up) * out).sum(1), (up * out).sum(1))
        one = [far, r, a, np.full(len(far), el), np.full(len(far), el + np.linalg.norm(chain[2] - chain[1])), np.full(len(far), 1 if s == "l" else -1)]
        if best is None:
            best = one
        else:
            nearer = r < best[1]
            best = [np.where(nearer, x, y) for x, y in zip(one, best)]
    return best


def paint_coat(self, c, q):
    c.welded = True
    J, cut = self.J, self.cut
    x, y, z = c.p.T
    arm, away = c.v["arm"], c.v["armhole"]
    trunk = ease(arm, 0.52, 0.48)
    far, r, turn, elbow, hand, side = sleeve(self, c)
    mid = cut.trunk.middle(z)
    front, back = trunk * (y < mid - 0.02), trunk * (y > mid + 0.02)
    up = J["upperarm_l"][2]
    # Panels: shoulders set in, a yoke behind and before, a seam down the back, one at each side.
    c.seam(-away, far * 0 + turn * 0.075, on=(np.abs(away) < 0.03) * 1.0, high=0.0012)
    yoke = up - 0.085 + 0.030 * (np.abs(x) / 0.18) ** 2
    c.seam(yoke - z, x, on=back, high=0.0012)
    c.seam(up - 0.045 - 0.02 * np.abs(x) / 0.15 - z, x, on=front * (np.abs(x) > 0.055))
    c.seam(x, z, on=back * (z < yoke), high=0.0010)
    c.seam((y - mid) * np.sign(x), z, on=trunk * (np.abs(x) > 0.08) * (z < up - 0.09))
    # The left front goes over the right, seals along a double rib and is held by latches.
    over = ease(x, -0.0480, -0.0470) * front
    c.lift(over, 0.0022)
    c.tone *= 1 - 0.45 * np.clip(1 - np.abs(x + 0.0485) / 0.0016, 0, 1) * front
    c.wear += 0.8 * np.clip(1 - np.abs(x + 0.0462) / 0.004, 0, 1) * front
    for d in (0.0060, 0.0100):
        rib = np.clip(1 - np.abs(x + 0.0475 - d) / 0.0019, 0, 1) ** 0.5 * front
        c.lift(rib, 0.0011)
        c.tone *= 1 - 0.40 * rib
    for d in (0.0600,):
        k = (front > 0.5) & (np.abs(x + 0.0475 - d) < 0.006)
        cc = c.some(k)
        cc.thread(x[k] + 0.0475 - d, z[k])
        c.back(k, cc)
    for b in np.arange(cut.belt + 0.062, cut.neck - 0.02, 0.098):
        on = c.latch(np.where(front > 0.5, x + 0.030, 1), z - b, (0.0150, 0.0085))
        c.other = np.maximum(c.other, on)
    # Two breast pockets under flaps.
    for s in (-1, 1):
        px, pz = np.where(front > 0.5, x - s * 0.108, 1.0), z - (J["spine_03"][2] + 0.005)
        c.patch(px, pz + 0.052, (0.056, 0.066))
        c.patch(px, pz - 0.006 + 0.10 * np.abs(px) * 0.3, (0.060, 0.026), high=0.0024)
        c.other = np.maximum(c.other, c.latch(px, pz + 0.014, (0.0105, 0.0060)))
    # Sleeves: a seam under, a doubled elbow, a cuff with a tab.
    s = ease(arm, 0.48, 0.52)
    c.seam((np.abs(turn) - 2.75) * 0.055, far, on=s)
    out = turn * 0.056
    c.patch(np.where(s > 0.5, out, 1), far - elbow - 0.012, (0.052, 0.088), high=0.0016, corner=0.040, rows=2)
    cuff = hand - 0.028 - far
    c.hem(np.where(s > 0.5, cuff, 1), turn * 0.045, wide=0.034, high=0.0014, on=s)
    c.patch(np.where(s > 0.5, (turn - 0.9 * side) * 0.045, 1), far - (hand - 0.062), (0.042, 0.0125), high=0.0022)
    c.other = np.maximum(c.other, c.latch(np.where(s > 0.5, (turn - 0.9 * side) * 0.045 - 0.026, 1), far - (hand - 0.062), (0.0085, 0.0062), 0.0050))
    # The lead from the wrist's screen lies in a channel up the left sleeve.
    lead = s * (side > 0) * ease(hand - far, 0.05, 0.07)
    w = (turn - 0.62) * 0.056
    c.lift(lead * np.clip(1 - (w / 0.0045) ** 2, 0, 1) ** 0.5, 0.0026)
    c.tone *= 1 - 0.30 * lead * np.clip(1 - np.abs(np.abs(w) - 0.0050) / 0.0016, 0, 1)
    for m in (elbow - 0.13, elbow - 0.055, elbow + 0.045):
        c.other = np.maximum(c.other, c.latch(np.where(lead > 0.5, w, 1), far - m, (0.0085, 0.0045), 0.0036))
    # Where it wears.
    folds(c)
    c.wear += 0.60 * s * np.exp(-((far - elbow - 0.01) / 0.055) ** 2 - (turn / 0.75) ** 2) + 0.10 * s * ease(cuff, 0.05, 0.0)
    c.rubbed(J["clavicle_r"] * 0.35 + J["upperarm_r"] * 0.65 + np.array([0, -0.10, -0.03]), (0.05, 0.06, 0.06), 0.55)
    c.wear *= 1 - 0.65 * s * ease(cuff, 0.055, 0.035)
    c.wear += 0.45 * np.exp(-1.4 * (c.near(self.sling_path) / 0.026) ** 2) * trunk
    c.wear += 0.5 * np.exp(-((z - cut.belt - 0.03) / 0.02) ** 2) * trunk
    c.wear += 0.25 * creased(c.p, 0.11, 3) * many(c.p, 0.16, 5, 2)
    c.weather(self.floor)


def paint_skirt(self, c, q):
    c.welded = True
    cut = self.cut
    a, t = c.v["angle"], c.v["down"]
    long = cut.belt - cut.hem
    r = 0.205 + 0.055 * t
    f0, f1 = -QUARTER - 0.30, -QUARTER + 2 * np.pi + 0.30
    down = t * long
    # Both fronts' edges, the hem, and the slit behind.
    c.hem((f1 - a) * r, down, wide=0.030, high=0.0016)
    c.hem((a - f0) * r, down, wide=0.030, high=0.0012)
    c.hem(long - down, a * r, wide=0.034, high=0.0014)
    slit = np.abs(a - QUARTER) * r
    c.hem(np.where(t > 0.32, slit - 0.004, 1), down, wide=0.024, high=0.0010, on=ease(t, 0.33, 0.35))
    c.seam(a * r - QUARTER * r, down, on=(t < 0.335) * 1.0)
    c.patch((a - QUARTER) * r, down - 0.345 * long, (0.016, 0.009), high=0.0016, corner=0.002, rows=2, inset=0.0022)
    for s in (-0.10, np.pi + 0.10):
        c.seam((a - s) * r, down)
    for d in (0.0060, 0.0100):
        rib = np.clip(1 - np.abs((f1 - a) * r - d) / 0.0019, 0, 1) ** 0.5
        c.lift(rib, 0.0011)
        c.tone *= 1 - 0.40 * rib
    for b in np.arange(0.075, 0.66 * long, 0.115):
        c.other = np.maximum(c.other, c.latch((f1 - a) * r - 0.030, down - b, (0.0150, 0.0085)))
    c.marked((a - QUARTER - 0.42) * r, long - down - 0.075, 0.020, 0.55)
    # Two deep pockets, bellows with a flap.
    for m in (-QUARTER + 0.86, -QUARTER - 0.86 + 2 * np.pi):
        px, py = (a - m) * r, down - 0.205
        c.patch(px, py - 0.030, (0.092, 0.105), high=0.0034, corner=0.016)
        c.seam(np.abs(px) - 0.066, py, on=(np.abs(px) < 0.09) * (py > -0.05) * (py < 0.13), rows=1, high=0.0012)
        c.patch(px, py + 0.070 - 0.05 * np.abs(px), (0.098, 0.036), high=0.0040, corner=0.012, rows=2)
        for s in (-1, 1):
            c.other = np.maximum(c.other, c.latch(px - s * 0.062, py + 0.088, (0.0105, 0.0060), 0.0060))
    folds(c, 1.2)
    c.wear += 0.45 * ease(long - down, 0.05, 0.0) * many(c.p, 0.05, 8, 3)
    c.wear += 0.35 * creased(c.p, 0.13, 13) * many(c.p, 0.20, 15, 2)
    c.weather(self.floor)
    c.mud += 0.55 * ease(t, 0.55, 1.0) * many(np.stack([a * r, down * 0.35], 1), 0.030, 51, 3) * ease(t, 0.4, 0.8)


def paint_cape(self, c, q):
    e, a, t = c.v["edge"], c.v["angle"], c.v["down"]
    r = 0.09 + 0.29 * t
    c.welded = True
    c.hem(e, a * r, wide=0.018, high=0.0013, on=(t > 0.08) * 1.0)
    # Cut in four, and gathered on a band at the neck.
    for m in (-QUARTER * 1.02, QUARTER * 1.02, np.pi):
        d = (a - m + np.pi) % (2 * np.pi) - np.pi
        c.seam(d * r, t * 0.32, on=(np.abs(d) < 0.4) * ease(e, 0.012, 0.022))
    # It spreads the body's heat: a lead goes out from the nape's plate and back again, over and over, in the cloth. Some of it is broken.
    d = a % (2 * np.pi) - np.pi
    n = d / 0.150
    u = np.abs((n % 2) - 1)                                                       # nought in the middle of a loop, one between two
    side_, T0, T1 = np.abs(u - 0.5) * 0.150 * r, 0.20, 0.80
    line = lambda far: np.clip((0.0021 - far) / 0.0008, 0, 1)
    run = line(side_) * ease(t, T0 - 0.01, T0) * ease(t, T1 + 0.01, T1)
    turn = line(np.abs(t - T1) * 0.29) * (u < 0.5) + line(np.abs(t - T0) * 0.29) * (u > 0.5)
    heat = np.clip(run + turn, 0, 1) * ease(np.abs(d), 1.66, 1.64)
    c.lift(heat, 0.0007)
    c.other = np.maximum(c.other, 0.34 * heat * ease(many(c.p, 0.045, 221, 3), 0.62, 0.54))
    # Mended by hand: the one thing on it that is sewn.
    c.welded = False
    c.patch(np.where(np.abs(d + 0.62) < 0.5, (d + 0.62) * r, 1), (t - 0.62) * 0.29, (0.034, 0.027), high=0.0015, corner=0.006, rows=1)
    c.welded = True
    folds(c, 1.2)
    c.wear += 0.45 * creased(c.p, 0.12, 23) * many(c.p, 0.16, 25, 2)
    c.weather(self.floor)
    c.rain += 0.25


def paint_trousers(self, c, q):
    J = self.J
    for s, x in (("l", 1), ("r", -1)):
        far, r, out = self.P.limb(c.p, [J[f"thigh_{s}"], J[f"calf_{s}"], J[f"foot_{s}"]])
        on = (c.p[:, 0] * x > 0) * 1.0
        a = np.arctan2(-out[:, 1], out[:, 0] * x)              # 0 outside, a quarter turn in front
        L = np.linalg.norm(J[f"thigh_{s}"] - J[f"calf_{s}"])
        c.seam(a * 0.075, far, on=on * (np.abs(a) < 0.6))
        c.patch(np.where(on > 0.5, (a - QUARTER) * 0.062, 1), far - L - 0.005, (0.066, 0.115), high=0.0018, corner=0.022, rows=2)
        c.rubbed(J[f"calf_{s}"] + np.array([0, -0.06, 0]), (0.05, 0.04, 0.06), 0.6)
        c.mud += 0.55 * on * np.exp(-((far - L) / 0.09) ** 2) * ease(a, 0.2, 1.2) * many(c.p, 0.05, 61, 3)
    folds(c)
    c.weather(self.floor)


def edges_uv(q):
    """How wide and long a part is on its own cloth."""
    u = q.uv.reshape(-1, 2)
    return u.min(0), u.max(0)


def paint_collar(self, c, q):
    lo, hi = edges_uv(q)
    u, v = c.uv.T
    e = np.minimum(u - lo[0], hi[0] - u)
    c.hem(np.maximum(e, 0), v, wide=0.010, high=0.0008)
    top = 0.5 * (hi[1] - lo[1]) + lo[1]
    c.wear += 0.9 * np.exp(-((v - top) / 0.010) ** 2) + 0.35 * many(c.p, 0.03, 71, 3)
    c.wear += 0.4 * ease(e, 0.012, 0.0)
    folds(c)
    c.weather(self.floor)


def paint_scarf(self, c, q):
    c.weather(self.floor)
    c.rain *= 0.5
    c.tone *= 0.85 + 0.3 * many(c.p, 0.03, 81, 2)
    # Three stripes near its end, where it is nearest to being seen.
    v = c.uv[:, 1]
    for m in (0.05, 0.075, 0.42, 0.445):
        c.other = np.maximum(c.other, ease(np.abs(v - m * 2), 0.010, 0.008))


def leather(self, c, across, along, wide, stitched=True):
    """A strap: burnished edges, a row of stitches along each, creases where it bends, and paler where it has been bent much."""
    e = np.minimum(across, wide - across)
    c.lift(ease(e, 0.0004, 0.0022), 0.0006)
    if stitched:
        for d in (across - 0.0042, wide - across - 0.0042):
            c.thread(d, along, pitch=0.0042, wide=0.0009, pale=0.55)
    c.wear += 0.85 * ease(e, 0.0030, 0.0) + 0.55 * many(np.stack([across, along], 1), (0.012, 0.05), 91, 3) ** 2
    cr = creased(np.stack([across, along], 1), (0.05, 0.007), 93) * many(np.stack([across, along], 1), 0.05, 95, 2)
    c.lift(-cr, 0.00025)
    c.tone *= 1 - 0.25 * cr
    c.weather(self.floor)


def paint_strap(self, c, q):
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    wide = hi[0] - lo[0]
    leather(self, c, u, v, wide, stitched=q.stuff == 5)
    if wide > 0.019 and hi[1] - lo[1] > 0.12:
        for m in np.arange(0.018, 0.14, 0.022):
            d = np.hypot(u - wide / 2, hi[1] - lo[1] - v - m)
            c.lift(ease(d, 0.0026, 0.0016), -0.0012)
            c.tone *= 1 - 0.8 * ease(d, 0.0026, 0.0014)


def paint_belt(self, c, q):
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    wide = hi[1] - lo[1]
    leather(self, c, v, u, wide)
    front = (-QUARTER - np.arctan2(c.p[:, 1] - 0.0, c.p[:, 0])) * 0.16
    for m in np.arange(0.03, 0.17, 0.026):
        d = np.hypot(front - m, v - wide / 2)
        c.lift(ease(d, 0.0034, 0.0022), -0.0014)
        c.tone *= 1 - 0.8 * ease(d, 0.0034, 0.0020)


def paint_sling(self, c, q):
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    wide = hi[0] - lo[0]
    for d in (u - 0.0050, wide - u - 0.0050, u - 0.0085, wide - u - 0.0085):
        c.thread(d, v, pitch=0.0036, pale=0.35)
    e = np.minimum(u, wide - u)
    c.lift(ease(e, 0.004, 0.0065), -0.0004)
    c.wear += 0.9 * ease(e, 0.004, 0) + 0.5 * many(np.stack([u, v], 1), (0.015, 0.06), 101, 3)
    c.weather(self.floor)


def paint_metal(self, c, q):
    c.wear += 0.35 + 0.65 * many(c.p, 0.008, 111, 3)
    c.weather(self.floor)


def paint_bag(self, c, q):
    lo, hi = edges_uv(q)
    c.weather(self.floor)
    c.wear += 0.35 * many(c.p, 0.05, 121, 3) + 0.8 * ease(c.p[:, 2], self.bag_at[2] - 0.235, self.bag_at[2] - 0.275)
    folds(c)
    # A seam goes round each side, where two pieces meet.
    d = np.abs(c.v["round"] - 0.80)
    c.seam((c.v["round"] - 0.80) * 0.10, c.uv[:, 0] + c.uv[:, 1], on=(d < 0.16) * 1.0, high=0.0014)
    c.tone *= 0.92 + 0.16 * many(c.p, 0.06, 123, 3)
    c.mud += 0.25 * ease(c.p[:, 2], self.bag_at[2] - 0.16, self.bag_at[2] - 0.27) * many(c.p, 0.03, 125, 3)


def paint_flap(self, c, q):
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    wide, long = hi - lo
    e = np.minimum(np.minimum(u, wide - u), long - v)
    c.lift(ease(e, 0.0130, 0.0118), 0.0014)
    for d in (0.0040, 0.0105):
        c.thread(e - d, np.where(long - v < np.minimum(u, wide - u), u, v))
    c.wear += 0.95 * ease(e, 0.0045, 0) + 0.35 * many(c.p, 0.04, 131, 3)
    cr = creased(np.stack([u, v], 1), 0.09, 133)
    c.wear += 0.35 * cr
    c.lift(cr, 0.0004)
    c.lift(many(np.stack([u, v], 1), 0.07, 135, 2), 0.004)
    c.marked(u - 0.30 * wide, long - v - 0.048, 0.026, 0.9)
    c.weather(self.floor)
    c.rain += 0.2


def paint_roll(self, c, q):
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    # Its ends show how it is rolled; along it the last turn's edge is seen.
    x = np.abs(c.p[:, 0])
    end = ease(np.abs(c.n[:, 0]), 0.55, 0.8)
    m = np.array([0.0, c.p[:, 1][x < 0.03].mean() if (x < 0.03).any() else 0.2, self.cut.belt + 0.082])
    d = np.hypot(c.p[:, 1] - (c.p[:, 1][x > 0.18].mean() if (x > 0.18).any() else m[1]), c.p[:, 2] - m[2])
    a = np.arctan2(c.p[:, 2] - m[2], c.p[:, 1] - m[1])
    turn = (d / 0.0085 + a / (2 * np.pi)) % 1
    c.lift(end * ease(np.abs(turn - 0.5), 0.30, 0.48), -0.0040)
    c.tone *= 1 - 0.60 * end * ease(np.abs(turn - 0.5), 0.26, 0.48)
    long = c.p[:, 0]
    edge = u - 0.62 * (hi[0] - lo[0])
    c.lift((1 - end) * ease(edge, -0.0015, 0.0005) * ease(edge, 0.04, 0.01), 0.0050)
    c.tone *= 1 - 0.50 * (1 - end) * np.clip(1 - np.abs(edge + 0.002) / 0.003, 0, 1)
    # Filled in rows, with a pressed line between them.
    row = np.abs(((long + 0.5) / 0.0265) % 1 - 0.5) * 2
    c.lift((1 - end) * np.sqrt(np.clip(1 - row ** 2, 0, 1)), 0.0048)
    c.tone *= 1 - 0.30 * (1 - end) * ease(row, 0.90, 1.0)
    for s in (-0.115, 0.115):
        near = np.exp(-((long - s) / 0.018) ** 2)
        rays = many(np.stack([u, long * 0.25], 1), 0.014, 143, 2) - 0.5
        c.lift(np.exp(-((long - s) / 0.040) ** 2) * rays, 0.0060)
        c.wear += 0.5 * near
    c.lift(many(np.stack([u, long], 1), (0.05, 0.12), 145, 3), 0.004)
    c.wear += 0.35 * many(c.p, 0.05, 147, 3)
    c.weather(self.floor)


def paint_bracer(self, c, q):
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    half = (hi[0] - lo[0]) / 2
    inside = u > half * 1.05 if q.told is None else u > q.told
    e = np.minimum(np.minimum(u, np.where(inside, 1, q.told - u)), np.minimum(v, hi[1] - lo[1] - v))
    c.lift(ease(e, 0.0060, 0.0040) * ~inside, 0.0012)
    dents = many(c.p, 0.016, 151, 2)
    c.lift(dents, 0.0013)
    J = self.J
    a, d = J["lowerarm_l"], unit(J["hand_l"] - J["lowerarm_l"])
    along = (c.p - a) @ d
    g = np.cross(d, unit(self.up["lowerarm_l"]))
    aside = (c.p - a) @ g
    L = np.linalg.norm(J["hand_l"] - a)
    for s in (0.090, L - 0.087):
        for k in (-1, 1):
            t = c.button(np.where(~inside & (np.sign(aside) == k), e - 0.0125, 1), along - s, 0.0042, 0.0022, holes=0)
            c.wear += 0.6 * t
    p2 = np.stack([u, v], 1)
    scratch = np.zeros(len(u), np.float32)
    rng = np.random.default_rng(7)
    for _ in range(46):
        o = np.array([rng.uniform(0.01, q.told - 0.01), rng.uniform(0.01, hi[1] - lo[1] - 0.01)])
        t = rng.uniform(-0.7, 0.7) + (np.pi / 2 if rng.random() < 0.3 else 0)
        w = np.array([np.cos(t), np.sin(t)])
        l, b = (p2 - o) @ w, (p2 - o) @ np.array([-w[1], w[0]])
        half_long = rng.uniform(0.006, 0.030)
        scratch = np.maximum(scratch, np.clip(1 - np.abs(b) / rng.uniform(0.0004, 0.0011), 0, 1) * np.clip(1.4 - 1.4 * np.abs(l) / half_long, 0, 1))
    c.lift(scratch * ~inside, -0.00022)
    c.wear += scratch * ~inside + 1.1 * ease(e, 0.0045, 0.0005) + 0.75 * many(c.p, 0.028, 153, 4) ** 2 + 0.3 * dents
    c.weather(self.floor)


def paint_gloves(self, c, q):
    J = self.J
    for s, x in (("l", 1), ("r", -1)):
        on = c.p[:, 0] * x > 0
        h = J[f"hand_{s}"]
        k = np.nonzero(on)[0]
        p = c.p[k]
        cc = c.some(k)
        palm = unit(np.cross(J[f"index_01_{s}"] - h, J[f"pinky_01_{s}"] - h)) * x
        back = -palm if (palm @ (J[f"thumb_01_{s}"] - h)) > 0 else palm
        up = (c.n[k] @ back)
        ahead = unit(J[f"middle_01_{s}"] - h)
        t = (p - h) @ ahead
        across = np.cross(ahead, back)
        for f in ("index", "middle", "ring"):
            a, b = h + 0.35 * (J[f"{f}_01_{s}"] - h), J[f"{f}_01_{s}"]
            d = unit(b - a)
            l = (p - a) @ d
            w = (p - a) @ np.cross(d, back)
            ok = ease(up, 0.2, 0.5) * ease(l, -0.004, 0.004) * ease(l, np.linalg.norm(b - a) - 0.002, np.linalg.norm(b - a) - 0.010)
            cc.lift(ok * np.clip(1 - np.abs(w) / 0.0022, 0, 1), 0.0014)
            for r in (-0.0032, 0.0032):
                m = np.nonzero((ok > 0.05) & (np.abs(w - r) < 0.004))[0]
                e = cc.some(m)
                e.thread(w[m] - r, l[m])
                cc.back(m, e)
        # The seam between the two sides, a band at the wrist and the turned edge.
        cc.seam(up * 0.018, t, on=0.8, rows=1, wide=0.005, high=0.0008)
        cc.seam(t - 0.012, p @ across, on=1.0, high=0.0010)
        cc.lift(ease(t, 0.002, 0.000) * ease(t, -0.020, -0.018), 0.0022)
        cc.wear += 0.9 * ease(up, -0.1, -0.7) * many(p, 0.020, 161, 3) + 0.4 * many(p, 0.012, 163, 3)
        for f in ("thumb", "index", "middle", "ring", "pinky"):
            for i in (1, 2, 3):
                n = f"{f}_0{i}_{s}"
                if n in J:
                    d = np.linalg.norm(p - J[n], axis=1)
                    cr = np.exp(-(d / 0.013) ** 2) * (np.sin((p - J[n]) @ unit(J[n] - h) * 2 * np.pi / 0.0042) * 0.5 + 0.5)
                    cc.lift(cr, -0.0007)
                    cc.wear += 0.45 * np.exp(-(d / 0.012) ** 2) * ease(up, 0, 0.5)
        c.back(k, cc)
    folds(c, 0.4)
    c.weather(self.floor)


def paint_gaiter(self, c, q):
    c.welded = True
    a, d, f, g, L, x = q.told
    rel = c.p - a
    t = rel @ d
    turn = np.arctan2(rel @ g, rel @ f)
    out = np.arctan2(np.array([x, 0, 0]) @ g, np.array([x, 0, 0]) @ f)          # where the outside is
    r = 0.068
    w = ((turn - out + np.pi) % (2 * np.pi) - np.pi) * r
    lo, hi = edges_uv(q)
    v = c.uv[:, 1] - lo[1]
    low = hi[1] - lo[1] - v
    c.lift(ease(w, -0.0005, 0.0005) * ease(w, 0.034, 0.030), 0.0020)
    c.tone *= 1 - 0.45 * np.clip(1 - np.abs(w + 0.0008) / 0.0018, 0, 1)
    c.thread(w - 0.004, t)
    c.wear += 0.7 * np.clip(1 - np.abs(w - 0.001) / 0.004, 0, 1)
    for b in np.arange(0.175, L - 0.01, 0.062):
        c.other = np.maximum(c.other, c.latch(w - 0.0155, t - b, (0.0125, 0.0075), 0.0036))
    c.hem(low, w, wide=0.016, high=0.0012)
    c.hem(v, w, wide=0.022, high=0.0012)
    c.seam((np.abs(turn) - 0.02) * r, t, on=(np.abs(turn) < 0.4) * 1.0)
    wr = many(np.stack([w, t], 1), (0.05, 0.013), 171, 3)
    c.lift(wr, 0.0036)
    c.wear += 0.8 * np.clip(wr - 0.55, 0, 1) * 2
    c.weather(self.floor)
    c.mud += 0.30 * ease(t, L - 0.16, L) * many(c.p, 0.025, 173, 4)


def paint_boot(self, c, q):
    ankle, ahead, aside, x, umax = q.told
    u, s = (c.p - ankle) @ ahead, (c.p - ankle) @ aside
    z = c.p[:, 2] - self.floor
    top = ease(c.n[:, 2], 0.05, 0.35)
    # A cap over the toes, the front's edge over the sides, and the counter at the heel.
    cap = u - (umax - 0.075) + 1.4 * s * s / 0.05
    c.lift(ease(cap, -0.0006, 0.0006), 0.0012)
    c.other = np.maximum(c.other, 0.80 * ease(cap, 0.0055, 0.0065))
    c.seam(-cap, s, on=(np.abs(cap) < 0.03) * 1.0)
    c.seam(cap - 0.002, s, on=(np.abs(cap) < 0.03) * 1.0, rows=2, high=0.0004)
    quarter = np.abs(s) - 0.016 - 0.030 * ease(u, 0.055, 0.080)
    c.seam(quarter, u, on=ease(u, 0.092, 0.086) * ease(u, -0.02, 0.0) * ease(z, 0.03, 0.045), high=0.0014)
    c.seam(-u - 0.020 - 0.25 * (z - 0.03), z, on=1.0)
    # Two bands over the instep, each drawn tight by a latch on the outside.
    way, held = c.v["way"], ease(z, 0.040, 0.050) * ease(u, -0.030, -0.020)
    for l in (0.018, 0.056):
        band = held * ease(np.abs(way - l), 0.0105, 0.0098) * ease(np.abs(s), 0.046, 0.042)
        c.lift(band, 0.0026)
        c.tone *= (1 - 0.35 * band) * (1 - 0.4 * held * np.clip(1 - np.abs(np.abs(way - l) - 0.0112) / 0.0014, 0, 1) * (np.abs(s) < 0.044))
        c.other = np.maximum(c.other, held * c.latch(s * np.sign(x) - 0.022, way - l, (0.0110, 0.0080), 0.0036))
    # The welt, and the creases where the foot bends.
    c.thread(z - 0.0205, u + s, pitch=0.0050, wide=0.0011, pale=0.5)
    bend = np.exp(-((u - 0.105) / 0.020) ** 2) * top
    cr = np.sin((u + 0.10 * s * s / 0.03 + 0.004 * noise(c.p, 0.02, 181)) * 2 * np.pi / 0.0085) * 0.5 + 0.5
    c.lift(bend * cr, 0.0016)
    c.wear += 0.55 * bend * cr + 1.0 * ease(u, umax - 0.030, umax - 0.002) * ease(z, 0.06, 0.02) + 0.45 * many(c.p, 0.03, 183, 4) + 0.6 * ease(z, 0.035, 0.018) * many(c.p, 0.014, 185, 3)
    folds(c, 0.3)
    c.weather(self.floor)
    c.mud += 0.30 * ease(z, 0.045, 0.015) * many(c.p, 0.022, 187, 4)


def paint_sole_edge(self, c, q):
    z = c.p[:, 2] - self.floor
    c.lift(np.clip(1 - np.abs(z - 0.0088) / 0.0010, 0, 1), -0.0010)
    c.wear += 0.5 * many(c.p, 0.012, 191, 3)
    c.mud += 0.45
    c.weather(self.floor)


def paint_sole(self, c, q):
    """The pattern under it: bars across in the front and a broken ring at the heel, as deep as they leave in soft ground."""
    m, ahead, aside, x = q.told
    u, s = (c.p - m) @ ahead, (c.p - m) @ aside
    heel = u < -0.040
    bars = np.abs(((u - 0.35 * np.abs(s)) / 0.0165) % 1 - 0.5)
    deep = np.where(heel, np.abs(((u - 0.2 * np.abs(s)) / 0.0150) % 1 - 0.5), bars)
    deep = ease(deep, 0.30, 0.24)
    deep *= ease(np.abs(s), 0.0015, 0.0035)
    waist = np.exp(-((u + 0.022) / 0.018) ** 4)
    c.lift((1 - deep) * (1 - waist), -0.0055)
    c.tone *= 1 - 0.35 * (1 - deep)
    c.wear += 0.6 * deep
    c.mud += 0.70 - 0.35 * deep
    c.weather(self.floor)


def paint_hat(self, c, q):
    c.welded = True
    m, r, slope, high, wide = q.told
    d = np.hypot(c.p[:, 0], c.p[:, 1] - m[1])
    a = np.arctan2(c.p[:, 1] - m[1], c.p[:, 0])
    A = np.linspace(0, 2 * np.pi, len(r), endpoint=False) - np.pi / 2
    k = np.interp(a, A, r, period=2 * np.pi)
    w = np.interp(a, A, wide, period=2 * np.pi)
    t = (d - k) / w
    up = c.p[:, 2] - m[2] - slope * (c.p[:, 1] - m[1])
    brim = ease(t, 0.03, 0.08) * (up < 0.03)
    for e in (0.0045, 0.0095):
        kk = np.nonzero((brim > 0.5) & (np.abs((1.0 - t) * w - e) < 0.006))[0]
        cc = c.some(kk)
        cc.thread((1.0 - t[kk]) * w[kk] - e, a[kk] * 0.16, pitch=0.0042)
        c.back(kk, cc)
    c.wear += 0.9 * ease(t, 0.93, 1.01) * brim + 0.45 * many(c.p, 0.05, 201, 4) ** 2 + 0.20 * ease(up, high * 0.75, high)
    # The mark that sweat and rain have left above the band.
    edge = up - 0.030 - 0.012 * many(np.stack([np.cos(a), np.sin(a), a * 0], 1), 0.6, 203, 3)
    c.tone *= 1 - 0.18 * ease(edge, 0.004, 0.0) * (1 - brim) + 0.10 * np.clip(1 - np.abs(edge - 0.002) / 0.003, 0, 1) * (1 - brim)
    c.tone *= 0.90 + 0.20 * many(c.p, 0.045, 205, 4)
    c.lift(many(c.p, 0.030, 207, 3), 0.0022)
    c.weather(self.floor)
    c.rain += 0.15


# ---- what is hard: painted sheet with glass in it. On sheet the canvas' other colour is glass, and where its tone is high the glass is lit.
def hard(self, c, edge, seed):
    """Paint that has gone at the edges and in scratches."""
    c.wear += 1.0 * ease(edge, 0.0016, 0.0002) * many(c.p, 0.012, seed, 3) * 1.5 + 0.7 * many(c.p, 0.020, seed + 2, 4) ** 3
    c.lift(many(c.p, 0.010, seed + 4, 2), 0.00035)
    c.weather(self.floor)


def told_box(c, q):
    at, axes, size = q.told[:3]
    x, y, z = ((c.p - at) @ np.asarray(axes).T).T
    return x, y, z, size, ease(z, 0.20 * size[2], 0.34 * size[2])


def box(x, y, half, corner=0.002):
    """How far outside a rounded square a point is; less than nought within."""
    qx, qy = np.abs(x) - half[0] + corner, np.abs(y) - half[1] + corner
    return np.hypot(np.maximum(qx, 0), np.maximum(qy, 0)) + np.minimum(np.maximum(qx, qy), 0) - corner


def glass(c, d, on, dark=0.55):
    """A pane let in: its place, and the canvas made dark there."""
    pane = ease(d, 0.0003, -0.0004) * on
    c.lift(on * ease(d, 0.0006, -0.0006), -0.0012)
    c.tone = c.tone * (1 - pane) + pane * dark
    c.other = np.maximum(c.other, pane)
    return pane


def lit(c, how):
    c.tone = np.maximum(c.tone, how * 1.95)


def paint_screen(self, c, q):
    """The wrist's screen: the country in lines, a bearing, and under it a row of keys for gloved fingers."""
    x, y, z, size, on = told_box(c, q)
    hard(self, c, np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y)) * on + (1 - on) * 0.004, 231)
    pane = glass(c, box(x, y - 0.0075, (0.0175, 0.0225)), on)
    pane *= ease(box(x, y - 0.0075, (0.0175, 0.0225)), -0.0015, -0.0022)
    land = many(np.stack([x, y], 1), 0.024, 233, 3) * 11
    step = 0.11
    lines = ease(np.abs(land % 1 - 0.5), step, step * 0.45)
    lit(c, pane * 0.82 * lines * (y > -0.006))
    here = np.hypot(x - 0.004, y - 0.012)
    lit(c, pane * np.maximum(ease(here, 0.0013, 0.0009), ease(np.abs(here - 0.0036), 0.0006, 0.0003)))
    lit(c, pane * ease(np.abs(y + 0.0105), 0.0012, 0.0008) * ease(np.abs((x / 0.0044) % 1 - 0.5), 0.36, 0.30) * (x < 0.004))
    for k in (-0.0118, 0.0, 0.0118):
        d = box(x - k, y + 0.0255, (0.0044, 0.0040), 0.001)
        c.lift(on * ease(d, 0.0004, -0.0004), 0.0010)
        c.tone *= 1 - 0.5 * on * np.clip(1 - np.abs(d) / 0.0008, 0, 1)


def paint_cell(self, c, q):
    """A one-cell pack: money and fuel. Its window shows what is left in it, and the seal goes round its neck."""
    x, y, z, size, on = told_box(c, q)
    hard(self, c, (size[1] / 2 - np.abs(y)) * 0.8, 241)
    charge = q.told[3]
    ends = ease(np.abs(y), 0.0325, 0.0335)
    c.tone *= 1 - 0.55 * ends
    c.lift(ease(np.abs(np.abs(y) - 0.0325), 0.0008, 0.0002), -0.0010)
    c.lift(ends * ease(np.abs((y / 0.0028) % 1 - 0.5), 0.30, 0.20), 0.0006)
    c.tone *= 1 + 0.75 * ease(np.abs(y - 0.0262), 0.0036, 0.0032) * ease(many(c.p, 0.007, 243, 3), 0.30, 0.42)
    pane = glass(c, box(x, y - 0.002, (0.0042, 0.0165), 0.0015), on)
    for i in range(5):
        lit(c, pane * (i < charge) * ease(box(x, y + 0.0110 - i * 0.0065, (0.0026, 0.0020), 0.0004), 0.0002, -0.0002))
    c.tone *= np.where(on * (y < -0.018) > 0.5, 1 + 0.5 * ease(np.abs((x / 0.0040) % 1 - 0.5), 0.30, 0.24) * ease(np.abs(y + 0.0255), 0.0035, 0.0032), 1)


def paint_tile(self, c, q):
    """The lamp on the carrying strap and, under it, what answers when somebody asks who one is."""
    x, y, z, size, on = told_box(c, q)
    hard(self, c, np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y)) * on + (1 - on) * 0.004, 251)
    d = np.hypot(x, y - 0.0125)
    c.lift(on * ease(np.abs(d - 0.0125), 0.0020, 0.0008), 0.0014)
    pane = glass(c, d - 0.0110, on, 1.15)
    c.tone *= 1 - 0.35 * pane * ease(np.abs((x / 0.0042) % 1 - 0.5), 0.40, 0.46)
    low = glass(c, box(x, y + 0.0165, (0.0115, 0.0030), 0.001), on)
    lit(c, low * ease(np.hypot(x + 0.0075, y + 0.0165), 0.0017, 0.0012))
    c.marked(np.where(on > 0.5, x + 0.0085, 1), y + 0.0088, 0.0055)


def paint_plate(self, c, q):
    """The plate at the nape that the cape hangs from: two slots where the heat's lead goes in, and a small light that says that it works."""
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    wide, long = q.told, hi[1] - lo[1]
    out = u < wide
    x, y = np.where(out, u - wide / 2, 1), v - long / 2
    e = np.minimum(np.minimum(u, np.abs(wide - u)), np.minimum(v, long - v))
    hard(self, c, np.where(out, e, 0.01), 261)
    inner = box(x, y, (wide / 2 - 0.016, long / 2 - 0.014), 0.004)
    c.lift(ease(inner, 0.0006, -0.0006), 0.0012)
    c.tone *= 1 - 0.45 * np.clip(1 - np.abs(inner) / 0.0011, 0, 1)
    for s in (-0.028, -0.014, 0.0, 0.014, 0.028):
        d = box(x - s, y - 0.002, (0.0030, 0.0105), 0.0028)
        c.lift(ease(d, 0.0005, -0.0005), -0.0026)
        c.tone *= 1 - 0.85 * ease(d, 0.0004, -0.0006)
    pane = glass(c, box(x - 0.050, y - 0.002, (0.0045, 0.0075), 0.0015), 1.0 * out)
    lit(c, pane * ease(np.hypot(x - 0.050, y - 0.005), 0.0021, 0.0015))
    c.other = np.where(out, c.other, 0)
    for s in (-1, 1):
        d = np.hypot(x - s * (wide / 2 - 0.0085), y)
        c.lift(ease(d, 0.0036, 0.0030), 0.0010)
        c.tone *= 1 - 0.6 * ease(np.abs(x - s * (wide / 2 - 0.0085)), 0.0007, 0.0003) * (d < 0.0028)


def paint_band(self, c, q):
    """The hat's band is what the helmet is in other suits: small dark windows all round that look where one does not."""
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    wide = hi[0] - lo[0]
    hard(self, c, np.minimum(u, wide - u), 271)
    m = self.hat_line[0]
    a = np.arctan2(c.p[:, 1] - m[1], c.p[:, 0])
    r = np.hypot(c.p[:, 1] - m[1], c.p[:, 0])
    for s in np.radians((-125, -55, 0, 45, 90, 135, 180)):
        x = ((a - s + np.pi) % (2 * np.pi) - np.pi) * r
        glass(c, box(x, u - wide / 2, (0.0105, 0.0034), 0.0015), 1.0)
        for k in (-1, 1):
            c.tone *= 1 - 0.5 * np.clip(1 - np.abs(x - k * 0.0165) / 0.0007, 0, 1)


def paint_eye(self, c, q):
    """An eye of glass at the left temple that locks and measures."""
    x, y, z, size, on = told_box(c, q)
    hard(self, c, np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y)) * on + (1 - on) * 0.004, 281)
    d = np.hypot(x, y - 0.003)
    c.lift(on * ease(np.abs(d - 0.0082), 0.0016, 0.0006), 0.0012)
    glass(c, d - 0.0072, on, 0.7)
    lit(c, on * ease(np.hypot(x - 0.006, y + 0.0105), 0.0011, 0.0007))
