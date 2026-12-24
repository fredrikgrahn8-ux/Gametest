"""What is painted on each part of the coat. Every function has the coat, the canvas (see surface.py) and the part; a part's own measures are in part.told."""
import numpy as np
from kit import ease, unit
from surface import many, noise, creased

QUARTER = np.pi / 2
OVER = 0.17            # how far the fronts of the skirt lie over each other, as hang_coat.py has it


def folds(c, much=1.0):
    """A coated cloth is rubbed a little paler on its ridges, and is dark in its hollows."""
    if c.bend is not None:
        c.wear += much * 0.24 * np.clip(c.bend, 0, 1)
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


def wrinkled(at, size, seed):
    """The small folds of a cloth that is pushed together, 1 on a ridge: they lie close in the first way and are long in the second."""
    at = np.asarray(at, np.float32)
    bent = at + np.stack([(many(at, max(size) * 0.8, seed + 5, 2) - 0.5) * size[0] * 2.2, 0 * at[:, 0]], 1)
    a, b = noise(bent, size, seed), noise(bent * 1.7 + 5.3, size, seed + 2)
    return 0.65 * (1 - np.abs(2 * a - 1)) ** 2 + 0.35 * (1 - np.abs(2 * b - 1)) ** 2


def paint_coat(self, c, q):
    c.welded = True
    J, cut = self.J, self.cut
    x, y, z = c.p.T
    arm, away = c.v["arm"], c.v["armhole"]
    trunk = ease(arm, 0.52, 0.48)
    far, r, turn, elbow, hand, side = sleeve(self, c)
    mid = cut.trunk.middle(z)
    front, back = trunk * (y < mid - 0.02), trunk * (y > mid + 0.02)
    up, low = J["upperarm_l"][2], cut.belt
    lift = np.clip((z - low) / (up - low), 0, 1.2)
    # It is cut by warmth and by what rubs: thin over the ribs, tough over the shoulders and where straps and stock lie; every seam is welded and taped.
    c.tape(away, on=(np.abs(away) < 0.03) * 1.0, wide=0.014)
    over = up - 0.075 + 0.060 * np.clip(np.abs(x) / 0.17, 0, 1) ** 1.5
    tough = c.panel(np.where(trunk > 0.5, over - z, 1), 0.84) * trunk
    ribs = np.abs(x) - (0.088 + 0.045 * lift ** 2)
    c.tape(ribs, on=trunk * (np.abs(x) > 0.05) * ease(over - z, 0.0, 0.004), wide=0.013)
    c.tone *= 1 - 0.10 * trunk * ease(ribs, -0.004, 0.004) * (z < over)
    # The left front goes over the right: its edge is turned out, more the higher up, and there one sees that the coat is mirror cloth within.
    edge = x - self.front_at(z)
    on = front > 0.5
    c.lift(ease(edge, 0.0, 0.0010) * on, 0.0024)
    wide = 0.014 + 0.014 * lift
    turned = ease(edge, 0.0006, 0.0012) * ease(edge, wide + 0.0004, wide - 0.0004) * on
    c.tone *= 1 - 0.40 * on * np.clip(1 - np.abs(edge - wide - 0.0008) / 0.0013, 0, 1)
    c.other = np.maximum(c.other, turned)
    c.lift(turned, 0.0007)
    c.tone *= 1 - 0.50 * on * np.clip(1 - np.abs(edge) / 0.0014, 0, 1)
    for d in (0.0480, 0.0530):
        rib = np.clip(1 - np.abs(edge - d) / 0.0019, 0, 1) ** 0.5 * on
        c.lift(rib, 0.0010)
        c.tone *= 1 - 0.35 * rib
    # One pocket at the breast on the left, slanting.
    k = np.radians(24)
    px, pz = x - 0.100, z - (J["spine_03"][2] - 0.045)
    c.slit(np.where(on, px * np.cos(k) + pz * np.sin(k), 1), -px * np.sin(k) + pz * np.cos(k), 0.130)
    # Sleeves: a weld under, a tough piece over the elbow that runs on down the outside, a cuff that is turned out.
    s = ease(arm, 0.48, 0.52)
    out = turn * 0.052
    c.tape((np.abs(turn) - 2.70) * 0.052, on=s, wide=0.012)
    t = far - elbow
    piece = np.maximum(np.abs(out) - 0.040 + 0.020 * ease(t, 0.02, 0.14) + 0.018 * ease(t, -0.03, -0.10), np.abs(t - 0.020) - 0.105)
    c.panel(np.where(s > 0.5, piece, 1), 0.80, wide=0.011, high=0.0010)
    cuff = hand - 0.028 - far
    c.lift(s * ease(cuff, 0.0205, 0.0195), 0.0014)
    c.tape(cuff - 0.030, on=s, wide=0.009)
    c.tape(t + 0.115, on=s, wide=0.010)
    # It is pushed together at the inside of the elbows, drawn from the arm's hole, and stands in folds over the belt.
    inner = ease(np.abs(turn), 0.7, 2.2)

    def pushed(on, at, size, seed, high):
        """Folds, with their hollows darker: from some way off it is by that one sees them."""
        k = wrinkled(at, size, seed)
        c.lift(on * k, high)
        c.tone *= 1 - 0.30 * on * ease(k, 0.55, 0.15)
        c.wear += 0.20 * on * ease(k, 0.75, 1.0)
    pushed(s * np.exp(-(np.abs(t + 0.01) / 0.090) ** 2) * (0.45 + 0.55 * inner), np.stack([t + 0.45 * np.abs(out), out], 1), (0.024, 0.095), 33, 0.0085)
    pushed(s * ease(t, 0.06, 0.12), np.stack([t + 0.2 * out, out], 1), (0.026, 0.10), 35, 0.0055)
    pushed(np.exp(-(np.abs(away - 0.012) / 0.055) ** 2), np.stack([turn * 0.06, away], 1), (0.021, 0.090), 37, 0.0055)
    pushed(trunk * np.exp(-((z - low - 0.045) / 0.050) ** 2), np.stack([x + 0.3 * z, z], 1), (0.023, 0.110), 39, 0.0050)
    # Where it wears: the elbows are polished, the shoulders have gone pale in the sun, and straps have rubbed.
    folds(c)
    c.wear += 0.75 * s * np.exp(-((t - 0.005) / 0.045) ** 2 - (turn / 0.60) ** 2)
    c.wear += 0.30 * tough * many(c.p, 0.10, 5, 3) + 0.25 * s * ease(t, -0.10, -0.24) * ease(np.abs(turn), 1.6, 0.4)
    c.tone *= 1 + 0.12 * ease(c.n[:, 2], 0.1, 0.8)
    c.rubbed(J["clavicle_r"] * 0.35 + J["upperarm_r"] * 0.65 + np.array([0, -0.10, -0.03]), (0.05, 0.06, 0.06), 0.60)
    c.wear += 0.35 * np.exp(-1.4 * (c.near(self.sling_path) / 0.026) ** 2) * trunk
    c.wear += 0.35 * np.exp(-((z - cut.belt - 0.03) / 0.02) ** 2) * trunk
    c.wear += 0.16 * creased(c.p, 0.11, 3) * many(c.p, 0.16, 5, 2)
    c.weather(self.floor)
    # The rain has come down over the shoulders and the outside of the arms.
    c.rain += 0.30 * ease(z, up - 0.10, up + 0.02) + 0.18 * s * ease(np.abs(turn), 1.6, 0.4)


def paint_skirt(self, c, q):
    c.welded = True
    cut = self.cut
    a, t = c.v["angle"], c.v["down"]
    long = cut.belt - cut.hem
    r = 0.205 + 0.060 * t
    f0, f1 = -QUARTER - OVER, -QUARTER + 2 * np.pi + OVER
    down = t * long
    first, last, low = (a - f0) * r, (f1 - a) * r, long - down
    # Panels: tough cloth below, that takes the mud, higher at the sides where the thighs rub; welds down each side.
    round_ = np.abs((a - QUARTER + np.pi) % (2 * np.pi) - np.pi)
    c.panel(low - (0.155 + 0.075 * np.sin(round_) ** 2), 0.80)
    for m in (0.62, 1.30, 2.15):
        c.tape((round_ - m) * r, on=ease(low - (0.155 + 0.075 * np.sin(round_) ** 2), 0.0, 0.004) * ease(last, 0.02, 0.03), wide=0.013)
    # The two fronts are turned out along their edge, wider toward the hem, and there one sees the mirror cloth that the coat has within. The hem and the opening behind are sewn plain.
    slit = np.where(t > 0.335, round_ * r - 0.003, 1)
    c.hem(slit, down, wide=0.014, high=0.0009)
    for d in (last, first):
        wide = 0.014 + 0.034 * t ** 1.5
        k = ease(d, wide + 0.0004, wide - 0.0004)
        c.other = np.maximum(c.other, k)
        c.lift(k, 0.0010)
        c.tone *= 1 - 0.40 * np.clip(1 - np.abs(d - wide - 0.0006) / 0.0011, 0, 1)
    c.hem(low, a * r, wide=0.014, high=0.0009)
    for d in (0.0400, 0.0450):
        rib = np.clip(1 - np.abs(last - d) / 0.0019, 0, 1) ** 0.5
        c.lift(rib, 0.0010)
        c.tone *= 1 - 0.35 * rib
    c.tape(round_ * r, on=(t < 0.325) * 1.0, wide=0.013)
    # A pocket on each side that shuts tight, slanting; and the maker's mark at the hem behind.
    for m in (-QUARTER + 0.92, -QUARTER - 0.92 + 2 * np.pi):
        k = np.radians(20) * (1 if m < 0.5 else -1)
        px, py = (a - m) * r, down - 0.135
        c.slit(px * np.cos(k) - py * np.sin(k), px * np.sin(k) + py * np.cos(k), 0.150)
    c.marked((a - QUARTER - 0.42) * r, low - 0.075, 0.018, 0.55)
    folds(c, 1.1)
    c.wear += 0.35 * ease(low, 0.05, 0.0) * many(c.p, 0.05, 8, 3)
    c.wear += 0.20 * creased(c.p, 0.13, 13) * many(c.p, 0.20, 15, 2)
    c.weather(self.floor)
    # The hem has drunk from the wet grass.
    c.rain += 0.45 * ease(low, 0.14, 0.0) * (0.6 + 0.8 * many(c.p, 0.05, 51, 3))


def paint_cape(self, c, q):
    """The suit's cooler: from the pump at the nape broad ducts go out through the cloth to one that runs along the edge, and there they turn. They stand up, for something goes through them; between them the cloth is sewn down."""
    e, a, t = c.v["edge"], c.v["angle"], c.v["down"]
    r = 0.09 + 0.29 * t
    c.welded = True
    c.hem(np.where(t > 0.10, e, 1), a * r, wide=0.015, high=0.0014)
    c.lift(wrinkled(np.stack([a * r, t * 0.29], 1), (0.026, 0.12), 29) * ease(t, 0.05, 0.3), 0.0020)
    # A yoke over the shoulders, sewn on: where the ducts begin.
    yoke = (0.205 - t) * 0.29
    c.lift(ease(yoke, -0.0004, 0.0006), 0.0012)
    c.tone *= 1 - 0.14 * ease(yoke, -0.0004, 0.0006)
    for d in (0.0035, 0.0085):
        c.thread(yoke - d, a * r, pitch=0.0040, wide=0.0011, pale=0.5)
    n = 18
    at = (a % (2 * np.pi)) / (2 * np.pi) * n
    beside = np.abs(at % 1 - 0.5) * 2 * np.pi / n * r
    within = ease(e, 0.030, 0.034) * ease(yoke, 0.002, -0.002)
    half = 0.0085
    along = np.minimum(np.where(within > 0.5, beside, 1), np.where((t > 0.21) & (e > 0.015), np.abs(e - 0.030), 1))
    along = np.minimum(along, np.where(e > 0.030, np.abs(yoke + 0.0125), 1))
    duct = np.sqrt(np.clip(1 - (along / half) ** 2, 0, 1))
    c.lift(duct, 0.0036)
    c.tone *= (1 + 0.26 * ease(along, half * 0.9, half * 0.4)) * (1 - 0.48 * np.clip(1 - np.abs(along - half - 0.0008) / 0.0022, 0, 1))
    c.wear += 0.35 * ease(along, 0.0045, 0.0) * many(c.p, 0.03, 26, 3)
    folds(c, 1.0)
    c.tone *= 1 + 0.12 * ease(c.n[:, 2], 0.1, 0.8)
    c.wear += 0.25 * ease(c.n[:, 2], 0.45, 0.85) * many(c.p, 0.07, 27, 3)
    c.weather(self.floor)
    c.rain += 0.25


def paint_hem(self, c, q):
    """The thick band at the skirt's edge: two rows of welds, worn along its lowest line and dark with what it has drunk."""
    wide, first = q.told
    u, v = (c.uv[:, 0] - first) % (wide + 0.02), c.uv[:, 1]
    c.welded = True
    c.wear += 0.45 * many(c.p, 0.03, 53, 3)
    c.lift(many(np.stack([u, v], 1), (0.02, 0.03), 55, 2), 0.0012)
    c.tone *= 0.88
    c.weather(self.floor)
    c.rain += 0.45


def paint_trousers(self, c, q):
    J = self.J
    c.welded = True
    for s, x in (("l", 1), ("r", -1)):
        far, r, out = self.P.limb(c.p, [J[f"thigh_{s}"], J[f"calf_{s}"], J[f"foot_{s}"]])
        on = (c.p[:, 0] * x > 0) * 1.0
        a = np.arctan2(-out[:, 1], out[:, 0] * x)              # 0 outside, a quarter turn in front
        L = np.linalg.norm(J[f"thigh_{s}"] - J[f"calf_{s}"])
        c.tape(a * 0.075, on=on * (np.abs(a) < 0.6), wide=0.012)
        c.patch(np.where(on > 0.5, (a - QUARTER) * 0.062, 1), far - L - 0.005, (0.066, 0.115), high=0.0012, corner=0.022, rows=1)
        c.rubbed(J[f"calf_{s}"] + np.array([0, -0.06, 0]), (0.05, 0.04, 0.06), 0.2)
    folds(c)
    c.weather(self.floor)


def edges_uv(q):
    """How wide and long a part is on its own cloth."""
    u = q.uv.reshape(-1, 2)
    return u.min(0), u.max(0)


def paint_collar(self, c, q):
    """The coat's cloth, soft and folded over; the mirror cloth within, of which a finger's breadth is seen where the edge has rolled out."""
    lo, hi = edges_uv(q)
    c.welded = True
    u, v = (c.uv - lo).T
    e = np.minimum(u, hi[0] - lo[0] - u)
    inside, lip = q.told
    c.other = np.maximum(c.other, ease(v - inside, -0.0010, -0.0030))
    if lip > inside:
        c.other = np.maximum(c.other, ease(np.abs(v - lip - 0.0010), 0.0030, 0.0022))
        c.thread(lip - v - 0.0090, u)
        c.tone *= 1 - 0.30 * np.clip(1 - np.abs(lip - v - 0.0030) / 0.0014, 0, 1)
    k = wrinkled(np.stack([u, v], 1), (0.020, 0.06), 75)
    c.lift(k, 0.0030)
    c.tone *= 1 - 0.18 * ease(k, 0.5, 0.15)
    c.tape(e - 0.010, on=(v > inside) * 1.0, wide=0.006)
    c.wear += 0.40 * np.exp(-((v - inside - 0.004) / 0.006) ** 2) * many(c.p, 0.03, 71, 3) + 0.12 * many(c.p, 0.03, 73, 3)
    c.weather(self.floor)
    c.rain += 0.25


def paint_scarf(self, c, q):
    c.weather(self.floor)
    c.rain *= 0.5
    c.tone *= 0.85 + 0.3 * many(c.p, 0.03, 81, 2)
    # Three stripes near its end, where it is nearest to being seen.
    v = c.uv[:, 1]
    for m in (0.05, 0.075, 0.42, 0.445):
        c.other = np.maximum(c.other, ease(np.abs(v - m * 2), 0.010, 0.008))


def webbing(self, c, across, along, wide):
    """A woven band, sealed: ribs across it, hard edges."""
    e = np.minimum(across, wide - across)
    c.lift(ease(np.abs((along / 0.0030) % 1 - 0.5), 0.44, 0.20) * ease(e, 0.0018, 0.0026), 0.0004)
    c.lift(ease(e, 0.0026, 0.0016), 0.0005)
    c.wear += 0.70 * ease(e, 0.0026, 0.0) * many(np.stack([across, along], 1), (0.012, 0.05), 91, 3) + 0.25 * many(np.stack([across, along], 1), (0.012, 0.05), 93, 3) ** 2
    c.weather(self.floor)


def paint_strap(self, c, q):
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    webbing(self, c, u, v, hi[0] - lo[0])


def paint_cap(self, c, q):
    """Knitted, thin and dark, with a thicker edge."""
    lo, hi = edges_uv(q)
    v = c.uv[:, 1] - lo[1]
    c.lift(ease(np.abs(v - 0.006), 0.0045, 0.0030), 0.0012)
    c.tone *= 0.62 * (1 - 0.35 * np.clip(1 - np.abs(v - 0.0112) / 0.0014, 0, 1))
    c.weather(self.floor)


def paint_belt(self, c, q):
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    webbing(self, c, v, u, hi[1] - lo[1])


def paint_sling(self, c, q):
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    wide = hi[0] - lo[0]
    for d in (u - 0.0050, wide - u - 0.0050, u - 0.0085, wide - u - 0.0085):
        c.thread(d, v, pitch=0.0036, pale=0.35)
    e = np.minimum(u, wide - u)
    c.lift(ease(e, 0.004, 0.0065), -0.0004)
    c.wear += 0.9 * ease(e, 0.004, 0) + 0.5 * many(np.stack([u, v], 1), (0.015, 0.06), 101, 3)
    # The lamp's lead lies along it, from under the cape over the shoulder, held down by a loop at every other thumb's breadth.
    far = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(self.sling_path, axis=0), axis=1))])
    v0, v1 = far[self.lamp_index] + 0.022, far[np.argmax(self.sling_path[:, 2])] + 0.06
    d = u - 0.0140 - 0.0012 * np.sin(v * 45)
    on = (v > v0) & (v < v1)
    c.lift(on * np.sqrt(np.clip(1 - (d / 0.0022) ** 2, 0, 1)), 0.0022)
    c.tone *= 1 - 0.55 * on * ease(np.abs(d), 0.0034, 0.0020)
    loop = on * ease(np.abs((v / 0.040) % 1 - 0.5) * 0.040, 0.0042, 0.0032) * ease(np.abs(d), 0.0075, 0.0060)
    c.lift(loop, 0.0010)
    c.tone *= 1 + 0.45 * loop
    c.weather(self.floor)


def paint_bag(self, c, q):
    c.weather(self.floor)
    c.welded = True
    z = self.bag_at[2] - c.p[:, 2]
    # The lower third is dipped, so that it can stand in the wet.
    c.panel(0.165 + 0.004 * np.sin(c.p[:, 0] * 40) - z, 0.62, wide=0.010)
    d = np.abs(c.v["round"] - 0.80)
    c.tape((c.v["round"] - 0.80) * 0.10, on=(d < 0.16) * 1.0, wide=0.010)
    folds(c)
    c.wear += 0.25 * many(c.p, 0.05, 121, 3) + 0.5 * ease(z, 0.215, 0.250)
    c.tone *= 0.94 + 0.12 * many(c.p, 0.06, 123, 3)


def scratched(c, u, v, wide, long, count, seed, on=1.0):
    """Scratches on a hard face: fine lines, most of them along it."""
    p2, got = np.stack([u, v], 1), np.zeros(len(u), np.float32)
    rng = np.random.default_rng(seed)
    for _ in range(count):
        o = np.array([rng.uniform(0, wide), rng.uniform(0, long)])
        t = rng.uniform(-0.7, 0.7) + (np.pi / 2 if rng.random() < 0.5 else 0)
        w = np.array([np.cos(t), np.sin(t)])
        half = rng.uniform(0.005, 0.030)
        near = np.nonzero(np.abs(p2 - o).max(1) < half * 1.5)[0]
        l, b = (p2[near] - o) @ w, (p2[near] - o) @ np.array([-w[1], w[0]])
        got[near] = np.maximum(got[near], np.clip(1 - np.abs(b) / rng.uniform(0.0003, 0.0008), 0, 1) * np.clip(1.4 - 1.4 * np.abs(l) / half, 0, 1))
    c.lift(got * on, -0.00018)
    c.wear += 0.9 * got * on


def signalled(c, d, on, seed):
    """A band of the one bright colour that somebody has painted on, half worn off: on a shell the canvas' other colour is that."""
    c.other = np.maximum(c.other, ease(d, 0.0004, -0.0004) * on * ease(many(c.p, 0.009, seed, 4), 0.34, 0.44))


def paint_lid(self, c, q):
    at, axes, size = q.told[:3]
    x, y, z = ((c.p - at) @ np.asarray(axes).T).T
    on = ease(z, 0.30 * size[2], 0.42 * size[2])
    hard(self, c, np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y)) * on + (1 - on) * 0.004, 131)
    # Pressed in on the face and on the top, to be stiff.
    d = box(x, y, (size[0] / 2 - 0.020, size[1] / 2 - 0.016), 0.008)
    c.lift(on * ease(d, 0.0012, -0.0012), -0.0016)
    top = ease(y, 0.30 * size[1], 0.42 * size[1])
    for s in (-0.075, -0.025, 0.025, 0.075):
        c.lift(top * ease(box(x - s, z, (0.014, size[2] / 2 - 0.022), 0.006), 0.0010, -0.0010), 0.0016)
    c.marked(np.where(on > 0.5, x + 0.090, 1), y - 0.004, 0.024, -0.60)
    signalled(c, np.abs(x - 0.085) - 0.011, on, 133)
    scratched(c, x + size[0] / 2, y + size[1] / 2, size[0], size[1], 40, 9, on)


def paint_roll(self, c, q):
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    c.welded = True
    # Its ends show how it is rolled; along it the last turn's edge is seen.
    x = np.abs(c.p[:, 0])
    end = ease(np.abs(c.n[:, 0]), 0.55, 0.8)
    m = np.array([0.0, c.p[:, 1][x < 0.03].mean() if (x < 0.03).any() else 0.2, self.cut.belt + 0.082])
    d = np.hypot(c.p[:, 1] - (c.p[:, 1][x > 0.18].mean() if (x > 0.18).any() else m[1]), c.p[:, 2] - m[2])
    a = np.arctan2(c.p[:, 2] - m[2], c.p[:, 1] - m[1])
    turn = (d / 0.0095 + a / (2 * np.pi)) % 1
    c.lift(end * ease(np.abs(turn - 0.5), 0.30, 0.48), -0.0030)
    c.tone *= 1 - 0.50 * end * ease(np.abs(turn - 0.5), 0.30, 0.48)
    long = c.p[:, 0]
    edge = u - 0.62 * (hi[0] - lo[0])
    c.lift((1 - end) * ease(edge, -0.0015, 0.0005) * ease(edge, 0.04, 0.01), 0.0035)
    c.tone *= 1 - 0.45 * (1 - end) * np.clip(1 - np.abs(edge + 0.002) / 0.003, 0, 1)
    # Filled in lozenges, pressed flat where they meet.
    p1, p2 = (long / 0.052 + u / 0.060) % 1 - 0.5, (long / 0.052 - u / 0.060) % 1 - 0.5
    row = np.maximum(np.abs(p1), np.abs(p2)) * 2
    c.lift((1 - end) * np.sqrt(np.clip(1 - row ** 2, 0, 1)), 0.0032)
    c.tone *= 1 - 0.22 * (1 - end) * ease(row, 0.92, 1.0)
    for s in (-0.045, 0.125):
        rays = many(np.stack([u, long * 0.25], 1), 0.014, 143, 2) - 0.5
        c.lift(np.exp(-((long - s) / 0.030) ** 2) * rays, 0.0050)
    c.lift(many(np.stack([u, long], 1), (0.05, 0.12), 145, 3), 0.003)
    c.wear += 0.25 * many(c.p, 0.05, 147, 3)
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


def paint_boot(self, c, q):
    """Moulded in one piece: a rand as high as the mud goes, ribs over the toes and at the heel, soft folds where it bends, and a wire that goes to and fro over the instep."""
    ankle, ahead, aside, x, umax = q.told
    c.welded = True
    u, s = (c.p - ankle) @ ahead, (c.p - ankle) @ aside
    z = c.p[:, 2] - self.floor
    rand = z - (0.034 + 0.016 * ease(u, umax - 0.075, umax - 0.015) + 0.020 * ease(-u, 0.020, 0.060))
    c.lift(ease(rand, 0.0008, -0.0008), 0.0018)
    c.tone *= (1 - 0.30 * ease(rand, 0.0006, -0.0006)) * (1 - 0.35 * np.clip(1 - np.abs(rand - 0.0008) / 0.0014, 0, 1))
    for k in (0.010, 0.019, 0.028):
        c.lift(np.clip(1 - np.abs(rand + k) / 0.0016, 0, 1) ** 0.5 * (z > 0.004), 0.0010)
    top = ease(c.n[:, 2], 0.05, 0.35)
    way = c.v["way"]
    # The tongue is of one piece with the rest; the wire crosses it four times, through eyes in a raised edge.
    front = ease(u, -0.02, 0.0) * ease(z, 0.050, 0.060)
    rim = np.abs(np.abs(s) - 0.027)
    ok = front * ease(way, -0.004, 0.002) * ease(way, 0.098, 0.092)
    c.lift(ok * ease(rim, 0.0062, 0.0050), 0.0018)
    c.tone *= 1 - 0.18 * ok * ease(np.abs(s), 0.0215, 0.0205)
    for l in (0.012, 0.036, 0.060, 0.084):
        wire = ok * np.clip(1 - np.abs(way - l - 0.10 * np.abs(s)) / 0.0011, 0, 1) ** 0.5 * ease(np.abs(s), 0.0265, 0.0255)
        c.lift(wire, 0.0014)
        c.other = np.maximum(c.other, wire)
        eye = np.hypot(np.abs(s) - 0.0270, way - l - 0.0027)
        c.other = np.maximum(c.other, ok * ease(eye, 0.0034, 0.0028))
        c.tone *= 1 - 0.7 * ok * ease(eye, 0.0016, 0.0010)
    bend = np.exp(-((u - 0.100) / 0.018) ** 2) * top
    cr = np.sin((u + 0.10 * s * s / 0.03 + 0.004 * noise(c.p, 0.02, 181)) * 2 * np.pi / 0.0105) * 0.5 + 0.5
    c.lift(bend * cr, 0.0011)
    c.marked(np.where(s * np.sign(x) > 0.02, u + 0.052, 1), z - 0.070, 0.011, 0.5)
    c.wear += 0.45 * bend * cr + 0.8 * ease(u, umax - 0.030, umax - 0.002) * ease(z, 0.06, 0.02) + 0.30 * many(c.p, 0.03, 183, 4)
    folds(c, 0.2)
    c.weather(self.floor)
    c.mud += 0.55 * ease(z, 0.060, 0.010) * many(c.p, 0.022, 187, 4) + 0.20 * many(c.p, 0.012, 189, 3) ** 2


def paint_dial(self, c, q):
    x, y, z, size, on = told_box(c, q)
    r = np.hypot(x, y)
    hard(self, c, 0.014 - r, 281)
    c.lift(ease(np.abs((np.arctan2(y, x) / (2 * np.pi) * 18) % 1 - 0.5), 0.35, 0.20) * ease(r, 0.0105, 0.0115), 0.0009)
    c.lift(on * ease(r, 0.0085, 0.0075), -0.0009)
    c.tone *= 1 - 0.55 * on * ease(np.abs(x), 0.0011, 0.0007) * (r < 0.0065)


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
    """Moulded of something light and tough: three shallow ribs along the crown, a turned lip round the brim, and nothing sewn."""
    m, r, slope, high, wide = q.told
    d = np.hypot(c.p[:, 0], c.p[:, 1] - m[1])
    a = np.arctan2(c.p[:, 1] - m[1], c.p[:, 0])
    A = np.linspace(0, 2 * np.pi, len(r), endpoint=False) - np.pi / 2
    k = np.interp(a, A, r, period=2 * np.pi)
    w = np.interp(a, A, wide, period=2 * np.pi)
    t = (d - k) / w
    up = c.p[:, 2] - m[2] - slope * (c.p[:, 1] - m[1])
    brim = ease(t, 0.03, 0.08) * (up < 0.03)
    crown = 1 - brim
    c.lift(brim * ease((1 - t) * w, 0.0068, 0.0056), 0.0010)
    c.tone *= 1 - 0.30 * brim * np.clip(1 - np.abs((1 - t) * w - 0.0068) / 0.0012, 0, 1)
    for x in (-0.036, 0.0, 0.036):
        c.lift(crown * ease(up, high * 0.62, high * 0.72) * ease(np.abs(c.p[:, 0] - x), 0.0085, 0.0060), 0.0018)
    c.tape(up - high * 0.56, on=crown, wide=0.007)
    # Four holes on each side let the warmth out.
    for i in range(4):
        for s in (-1, 1):
            e = np.hypot((np.abs((a - (0 if s > 0 else np.pi) + np.pi) % (2 * np.pi) - np.pi) * np.sign((a - (0 if s > 0 else np.pi) + np.pi) % (2 * np.pi) - np.pi)) * k - (i - 1.5) * 0.013, up - high * 0.47)
            c.tone *= 1 - 0.85 * crown * ease(e, 0.0026, 0.0018)
            c.lift(crown * ease(e, 0.0030, 0.0020), -0.0015)
    c.wear += 0.9 * ease(t, 0.95, 1.01) * brim * many(c.p, 0.012, 199, 3) * 1.4 + 0.25 * many(c.p, 0.05, 201, 4) ** 2 + 0.25 * ease(up, high * 0.80, high) * many(c.p, 0.03, 202, 3)
    c.tone *= 0.95 + 0.10 * many(c.p, 0.045, 205, 4) + 0.10 * ease(c.n[:, 2], 0.2, 0.9)
    c.weather(self.floor)
    c.rain += 0.40


def paint_patch(self, c, q):
    """A piece of another suit, in that one's colour, put on by hand: big stitches, not in line."""
    e = np.minimum((1 - np.abs(c.v["u"])) * 0.058, (1 - np.abs(c.v["v"])) * 0.052)
    near = np.nonzero(np.abs(e - 0.0055) < 0.005)[0]
    cc = c.some(near)
    s = np.where((1 - np.abs(c.v["u"])) * 0.058 < (1 - np.abs(c.v["v"])) * 0.052, c.v["v"] * 0.052, c.v["u"] * 0.058)
    wave = 0.0010 * noise(np.stack([s, s * 0], 1), 0.012, 231)
    on = np.clip(1 - np.abs(e - 0.0055 - wave) / 0.0010, 0, 1)[near] * ease(np.abs((s[near] / 0.0085) % 1 - 0.5), 0.38, 0.30)
    cc.lift(on, 0.0009)
    cc.other = np.maximum(cc.other, on)
    c.back(near, cc)
    c.wear += 0.55 * ease(e, 0.0040, 0.0) + 0.45 * many(c.p, 0.03, 233, 4)
    folds(c, 1.0)
    c.weather(self.floor)


# ---- what is hard: painted sheet, and shells of something pressed. On sheet the canvas' other colour is glass, and where its tone is high the glass is lit; on a shell it is the signal colour.
def hard(self, c, edge, seed):
    """Paint that has gone at the edges and in scratches."""
    c.wear += 1.0 * ease(edge, 0.0016, 0.0002) * many(c.p, 0.012, seed, 3) * 1.5 + 0.35 * ease(many(c.p, 0.060, seed + 2, 3), 0.62, 0.80)
    c.lift(many(c.p, 0.030, seed + 4, 2), 0.00030)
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
    """The arm's instrument: a thick rim, a pane sunk in it with a few plain marks that can be read at arm's length, three keys for gloved fingers at the hand's end, and a screw in each corner."""
    x, y, z, size, on = told_box(c, q)
    hx, hy = size[0] / 2, size[1] / 2
    hard(self, c, np.minimum(hx - np.abs(x), hy - np.abs(y)) * on + (1 - on) * 0.004, 231)
    c.tone *= 1 - 0.50 * (1 - on)
    half, mid = (hx - 0.0090, hy - 0.0200), -0.0090
    d = box(x, y - mid, half, 0.004)
    c.lift(on * ease(np.abs(d - 0.0030), 0.0026, 0.0014), 0.0012)
    pane = glass(c, d, on, 0.34)
    pane = pane * ease(d, -0.0020, -0.0028)
    v = y - mid
    # How hot one is, as a bow that is filled part of the way; under it how much there is left, in blocks.
    m = 0.010
    r, turn = np.hypot(x, v - m), np.degrees(np.arctan2(x, v - m + 1e-9))
    bow = ease(np.abs(r - 0.0135), 0.0019, 0.0014) * (np.abs(turn) < 118)
    lit(c, pane * bow * np.where(turn < 20, 0.88, 0.40))
    needle = ease(np.abs(x * np.cos(np.radians(20)) - (v - m) * np.sin(np.radians(20))), 0.0010, 0.0006) * (r < 0.0110) * (turn > -70) * (turn < 110)
    lit(c, pane * 0.80 * needle)
    for i in range(5):
        lit(c, pane * (0.80 if i < 3 else 0.40) * ease(box(x + 0.0140 - i * 0.0070, v + 0.0150, (0.0025, 0.0038), 0.0004), 0.0003, -0.0002))
    for k in (-0.017, 0.0, 0.017):
        d = box(x - k, y - hy + 0.0145, (0.0062, 0.0052), 0.0018)
        c.lift(on * ease(d, 0.0008, -0.0008), 0.0022)
        c.tone *= 1 - 0.55 * on * np.clip(1 - np.abs(d) / 0.0011, 0, 1)
        c.tone *= 1 + 0.35 * on * ease(d, 0.0, -0.0008)
    for sx in (-1, 1):
        for sy in (-1, 1):
            e = np.hypot(x - sx * (hx - 0.0048), y - sy * (hy - 0.0048))
            c.tone *= 1 - 0.65 * on * np.clip(1 - np.abs(e - 0.0022) / 0.0008, 0, 1)


def paint_cell(self, c, q):
    """A one-cell pack: money and fuel. Its window has five marks, of which the client lights as many as there is charge for, and the seal goes round its neck."""
    x, y, z, size, on = told_box(c, q)
    hard(self, c, (size[1] / 2 - np.abs(y)) * 0.8, 241)
    x, y = x * 0.0255 / size[0], y * 0.078 / size[1]
    c.tone *= 1.30
    ends = ease(np.abs(y), 0.0325, 0.0335)
    c.tone *= 1 - 0.55 * ends
    c.lift(ease(np.abs(np.abs(y) - 0.0325), 0.0008, 0.0002), -0.0010)
    c.lift(ends * ease(np.abs((y / 0.0028) % 1 - 0.5), 0.30, 0.20), 0.0006)
    c.tone *= 1 + 0.55 * ease(np.abs(y - 0.0262), 0.0036, 0.0032) * ease(many(c.p, 0.007, 243, 3), 0.30, 0.42)
    pane = glass(c, box(x, y - 0.002, (0.0056, 0.0170), 0.0015), on)
    for i in range(5):
        lit(c, pane * ease(box(x, y + 0.0110 - i * 0.0065, (0.0040, 0.0021), 0.0004), 0.0002, -0.0002))
    c.tone *= np.where(on * (y < -0.018) > 0.5, 1 + 0.5 * ease(np.abs((x / 0.0040) % 1 - 0.5), 0.30, 0.24) * ease(np.abs(y + 0.0255), 0.0035, 0.0032), 1)


def paint_pump(self, c, q):
    """The box at the nape: broad louvres that air is drawn in through, a rim all round with a screw in each corner, and a collar about each place where something goes in."""
    x, y, z, size, on = told_box(c, q)
    hx, hy = size[0] / 2, size[1] / 2
    hard(self, c, np.minimum(hx - np.abs(x), hy - np.abs(y)) * on + (1 - on) * 0.004, 261)
    d = box(x, y, (hx - 0.011, hy - 0.011), 0.006)
    c.lift(on * ease(d, 0.0010, -0.0010), -0.0018)
    c.tone *= 1 - 0.45 * on * np.clip(1 - np.abs(d) / 0.0014, 0, 1)
    # The louvres take two thirds of its width; beside them the maker's mark.
    within = on * ease(box(x + 0.018, y, (0.043, 0.026), 0.003), 0.0004, -0.0004)
    slat = ((y + 0.026) / 0.0104) % 1
    c.lift(within * slat, 0.0034)
    c.tone *= 1 - 0.82 * within * ease(slat, 0.50, 0.38)
    c.marked(np.where(on > 0.5, y + 0.022, 1), -(x - 0.046), 0.017, 0.7)
    signalled(c, np.abs(y - hy + 0.0052) - 0.0024, on * (np.abs(x - 0.046) < 0.014), 263)
    for sx in (-1, 1):
        for sy in (-1, 1):
            e = np.hypot(x - sx * (hx - 0.0062), y - sy * (hy - 0.0062))
            c.lift(on * ease(e, 0.0032, 0.0026), 0.0008)
            c.tone *= 1 - 0.6 * on * np.clip(1 - np.abs(e - 0.0033) / 0.0009, 0, 1)


def paint_guard(self, c, q):
    """The arm's shell: two halves, one over the other, ribs round it at both ends, runs of dirt under its latches; bare metal where it knocks against things."""
    a, d, e, g, s0, s1 = q.told
    rel = c.p - a
    t, turn = rel @ d, np.arctan2(rel @ g, rel @ e)
    r = np.hypot(rel @ g, rel @ e)
    lo, hi = edges_uv(q)
    edge = np.minimum(t - s0, s1 - t)
    hard(self, c, np.abs(edge) + 0.0004, 151)
    seam = (np.abs(turn) - np.radians(96)) * r
    c.lift(np.clip(1 - np.abs(seam) / 0.0010, 0, 1), -0.0012)
    c.tone *= 1 - 0.55 * np.clip(1 - np.abs(seam) / 0.0012, 0, 1)
    c.wear += 0.8 * np.clip(1 - np.abs(seam + 0.0018) / 0.0022, 0, 1) * many(c.p, 0.02, 153, 3)
    for z in (s0 + 0.020, s0 + 0.027, s1 - 0.016, s1 - 0.023):
        c.lift(np.clip(1 - np.abs(t - z) / 0.0022, 0, 1) ** 0.5, 0.0011)
    # Longways ribs on the half that is turned to the ground and to blows.
    for m in (1.95, 2.45, 2.95):
        c.lift(ease(np.abs(np.abs(turn) - m) * r, 0.0036, 0.0022) * ease(edge, 0.034, 0.042), 0.0013)
    scratched(c, (turn + np.pi) * 0.045, t - s0, 2 * np.pi * 0.045, s1 - s0, 24, 7)
    dents = many(c.p, 0.016, 155, 2)
    c.lift(dents, 0.0009)


def paint_shin(self, c, q):
    """A shell for the shin: pressed plate with a ridge, a stiffening field on each side of it, a band of the signal colour on the right one's top, and the mud of the way from below."""
    a, d, f, g, s0, s1, x = q.told
    rel = c.p - a
    t, turn = rel @ d, np.arctan2(rel @ g, rel @ f)
    r = np.hypot(rel @ g, rel @ f)
    long = s1 - s0
    u = (t - s0) / long
    front = np.abs(turn) < self.seam_at
    up, foot = self.shin_ends(turn)
    edge = np.minimum(np.abs(t - s0 - up), np.abs(s1 + foot - t))
    hard(self, c, edge + 0.0004, 171)
    seam = (np.abs(turn) - self.seam_at - 0.012) * r
    c.lift(np.clip(1 - np.abs(seam) / 0.0010, 0, 1), -0.0014)
    c.tone *= 1 - 0.60 * np.clip(1 - np.abs(seam) / 0.0014, 0, 1)
    # Where the upper of the two goes over the lower.
    over = u - self.step
    c.tone *= 1 - 0.65 * ease(over, 0.030, 0.004) * ease(over, -0.001, 0.001)
    c.wear += 0.5 * ease(np.abs(over + 0.006), 0.012, 0.004) * many(c.p, 0.012, 182, 3)
    side = np.abs(turn) * r - 0.041
    field = box(side, t - s0 - 0.38 * long, (0.018 - 0.004 * u, 0.24 * long), 0.010)
    c.lift(front * ease(field, 0.0012, -0.0012), -0.0018)
    c.tone *= 1 - 0.25 * front * np.clip(1 - np.abs(field) / 0.0012, 0, 1)
    for z in (0.075, 0.105, 0.925):
        c.lift(np.clip(1 - np.abs(t - s0 - z * long) / 0.0024, 0, 1) ** 0.5, 0.0012)
    back = 1.0 * ~front
    for z in np.arange(0.24, 0.62, 0.075):
        slot = box((np.pi - np.abs(turn)) * r * np.sign(turn), t - s0 - z * long, (0.017, 0.0032), 0.003)
        c.lift(back * ease(slot, 0.0006, -0.0006), -0.0022)
        c.tone *= 1 - 0.75 * back * ease(slot, 0.0004, -0.0006)
    if (x < 0) == self.shut:
        signalled(c, np.abs(t - s0 - 0.175 * long) - 0.0085, front * 1.0, 173)
    c.marked(np.where(front & (x * np.sign(turn) * np.sign(np.cross(d, f) @ np.array([1.0, 0, 0])) > 0), side + 0.012, 1), -(t - s0 - 0.30 * long), 0.013, -0.55)
    scratched(c, (turn + np.pi) * 0.055, t - s0, 2 * np.pi * 0.055, long, 36, 11)
    # One stuff all over, with no pattern in it: it is only paler along the ridge and at the edges, where the way has polished it.
    c.wear += 0.45 * np.exp(-(turn / 0.10) ** 2) * ease(many(c.p, 0.05, 175, 3), 0.35, 0.65)


def paint_latch(self, c, q):
    """A latch: a slab that is pressed down on its other half, with a groove for a gloved finger."""
    x, y, z, size, on = told_box(c, q)
    hard(self, c, np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y)) * on + (1 - on) * 0.003, 211)
    c.wear += 0.35 * on * many(c.p, 0.006, 213, 3)
    d = box(x - 0.22 * size[0], y, (0.0022, size[1] * 0.30), 0.0018)
    c.lift(on * ease(d, 0.0005, -0.0006), -0.0014)
    c.tone *= 1 - 0.65 * on * ease(d, 0.0004, -0.0006)
    c.lift(on * np.clip(1 - np.abs(x + 0.20 * size[0]) / 0.0007, 0, 1), -0.0009)
    c.tone *= 1 - 0.5 * on * np.clip(1 - np.abs(x + 0.20 * size[0]) / 0.0008, 0, 1)


def paint_clasp(self, c, q):
    x, y, z, size, on = told_box(c, q)
    hard(self, c, np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y)) * on + (1 - on) * 0.003, 215)
    d = box(x, y, (0.0195, 0.0185), 0.004)
    c.lift(on * ease(d, 0.0006, -0.0006), -0.0012)
    c.tone *= 1 - 0.45 * on * np.clip(1 - np.abs(d) / 0.0010, 0, 1)
    for s in (-1, 1):
        c.lift(on * ease(np.abs(((y + 0.010) / 0.0040) % 1 - 0.5), 0.35, 0.20) * ease(np.abs(x - s * 0.0240), 0.0030, 0.0022), 0.0008)
    c.marked(np.where(on > 0.5, x + 0.0120, 1), y, 0.0105, 0.7)


def paint_tile(self, c, q):
    """What answers when somebody asks who one is: a tile in the signal colour's band, with the bars that a reader takes."""
    x, y, z, size, on = told_box(c, q)
    hard(self, c, np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y)) * on + (1 - on) * 0.003, 251)
    signalled(c, np.abs(y - 0.0105) - 0.0042, on, 253)
    c.marked(np.where(on > 0.5, x + 0.0215, 1), y + 0.0050, 0.0165, -0.75)
    for sx in (-1, 1):
        for sy in (-1, 1):
            e = np.hypot(x - sx * 0.0285, y - sy * 0.0145)
            c.lift(on * ease(e, 0.0018, 0.0012), -0.0008)
            c.tone *= 1 - 0.6 * on * ease(e, 0.0016, 0.0010)


def paint_lamp(self, c, q):
    """A flat lamp: ribs that cool it above, and its pane below, turned down and forward."""
    x, y, z, size, on = told_box(c, q)
    hard(self, c, np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y)) * on + (1 - on) * 0.004, 255)
    c.lift(on * ease(y, 0.000, 0.002) * ease(np.abs((y / 0.0046) % 1 - 0.5), 0.34, 0.20) * ease(np.abs(x), 0.0165, 0.0150), 0.0012)
    pane = glass(c, box(x, y + 0.0130, (0.0155, 0.0085), 0.002), on, 1.15)
    c.tone *= 1 - 0.35 * pane * ease(np.abs((x / 0.0052) % 1 - 0.5), 0.40, 0.46)





def paint_lead(self, c, q):
    """The line: a ribbed hose of dark rubber, held every hand's breadth by a clip of bare metal."""
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    rib = np.abs((v / 0.0090) % 1 - 0.5) * 2
    held = ease(np.abs((v / 0.130) % 1 - 0.5) * 0.130, 0.0090, 0.0082)
    c.lift((1 - held) * np.sqrt(np.clip(1 - rib ** 2, 0, 1)), 0.0022)
    c.tone *= (1.35 - 0.75 * ease(rib, 0.55, 0.95)) * (1 - held) + 0.62 * held
    c.lift(held, 0.0020)
    c.other = np.maximum(c.other, 0.8 * held)
    c.wear += 0.35 * (1 - held) * ease(rib, 0.4, 0.0) * many(c.p, 0.03, 261, 3)
    c.weather(self.floor)


def paint_band(self, c, q):
    """The hat's band is what the helmet is in other suits: in front a pane from temple to temple with three eyes behind it, and small panes all round that look where one does not."""
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    m = self.hat_line[0]
    turn = np.arctan2(c.p[:, 0], -(c.p[:, 1] - m[1]))                             # nought in front, more to the person's left
    r = np.hypot(c.p[:, 1] - m[1], c.p[:, 0])
    up = c.p[:, 2] - m[2] - self.hat_line[1] * (c.p[:, 1] - m[1]) - 0.0035
    ahead = ease(np.abs(turn), np.radians(64), np.radians(60))
    tall = 0.021 + 0.007 * ahead
    hard(self, c, np.minimum(np.abs(up), np.abs(tall - up)), 271)
    pane = glass(c, box(turn * r, up - 0.0140, (np.radians(57) * 0.098, 0.0088), 0.003), 1.0, 0.75)
    for s, big in ((-0.34, 0.0068), (0.0, 0.0050), (0.52, 0.0074)):
        e = np.hypot((turn - s) * r, up - 0.0140)
        c.tone *= 1 + 0.5 * pane * np.clip(1 - np.abs(e - big) / 0.0011, 0, 1)
        c.tone *= 1 - 0.6 * pane * ease(e, big - 0.0016, big - 0.0024)
        c.lift(pane * np.clip(1 - np.abs(e - big) / 0.0012, 0, 1), 0.0009)
    for s in np.radians((92, 128, 164, -92, -128, -164)):
        x = ((turn - s + np.pi) % (2 * np.pi) - np.pi) * r
        glass(c, box(x, up - 0.0105, (0.0120, 0.0046), 0.002), 1.0)
    for s in np.radians((74, 110, 146, 180, -74, -110, -146)):
        x = ((turn - s + np.pi) % (2 * np.pi) - np.pi) * r
        c.tone *= 1 - 0.55 * np.clip(1 - np.abs(x) / 0.0008, 0, 1)
        c.lift(np.clip(1 - np.abs(x) / 0.0009, 0, 1), -0.0010)
