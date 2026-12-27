"""
What is painted on the hunter's parts. They are all nearly one colour, so what tells them apart is how each is sewn and where it has gone dry: waxed cloth goes pale on every fold and edge, leather cracks and is
rubbed bare where hands and straps go, and from the hem and the boots upward there is dust that has never been brushed off.
"""
import numpy as np
import coat_paint
from coat_paint import box, edges_uv, folds, hard, scratched, told_box, wrinkled
from kit import ease
from surface import creased, many, noise


def dusty(self, c, much=1.0, reach=0.34):
    """Dust from the way, thick at the ground and thinner the higher up, in clouds and not even."""
    low = np.maximum(c.p[:, 2] - self.floor, 0)
    cloud = ease(many(c.p, 0.10, 401, 4), 0.30, 0.72)
    c.wear += much * 0.85 * np.exp(-low / reach) * (0.35 + 0.65 * cloud) * (0.75 + 0.5 * many(c.p, 0.012, 403, 3))


def muddy(c, low, reach, much=1.25):
    """What was splashed up and has dried: thick at the edge and in tongues over it, and no two hands of it alike."""
    c.mud += much * ease(low / reach, 1.0, 0.0) * ease(many(c.p * np.array([1, 1, 0.45], np.float32), 0.034, 405, 4) + 0.12 * ease(low / reach, 0.4, 0.0), 0.50, 0.70)


def waxed(self, c, much=1.0):
    """Waxed cloth that has been out for years: it is dark where the wax is left, and dry and pale in creases, clouds and scuffs."""
    k = many(c.p, 0.085, 411, 4)
    c.tone *= 0.82 + 0.34 * k
    c.wear += much * (0.20 * ease(many(c.p, 0.045, 413, 4), 0.52, 0.80) * ease(k, 0.35, 0.65))
    scuffs = ease(many(c.p * np.array([1, 1, 0.35], np.float32), 0.011, 419, 3), 0.64, 0.80) * ease(many(c.p, 0.06, 421, 3), 0.50, 0.70)
    c.wear += much * 0.45 * scuffs


def hide(self, c, much=1.0):
    """Leather: cracks in a net, darker where hands have greased it, and bare in patches."""
    k = many(c.p, 0.060, 431, 4)
    c.tone *= 0.80 + 0.36 * k
    crack = creased(c.p, 0.0065, 433) ** 2 * ease(many(c.p, 0.05, 435, 3), 0.35, 0.70)
    c.lift(crack, -0.00025)
    c.tone *= 1 - 0.18 * crack
    c.wear += much * (0.14 * ease(many(c.p, 0.0055, 443, 3), 0.50, 0.75) * ease(many(c.p, 0.040, 445, 3), 0.42, 0.68) + 0.12 * ease(many(c.p, 0.070, 437, 4), 0.52, 0.80))
    c.lift(many(c.p, 0.022, 439, 3), 0.0008)


def rubbed(c, e, wide=0.006, much=1.0, seed=441):
    """An edge that has gone pale; e is how far in from it."""
    c.wear += much * ease(e, wide, 0.0) * (0.45 + 0.9 * many(c.p, 0.016, seed, 3))


def stitched(c, e, s, *rows, pitch=0.0042):
    """Rows of stitches, each so far in from an edge."""
    for d in rows:
        k = np.nonzero(np.abs(e - d) < 0.004)[0]
        if len(k):
            cc = c.some(k)
            cc.thread(e[k] - d, s[k], pitch=pitch, wide=0.0010, pale=0.45)
            c.back(k, cc)


def seams_worn(c):
    """From here on every seam that is laid on the canvas is worn as well: a pale line along its raised side, broken where nothing rubs."""
    tape = c.tape

    def worn(d, on=1.0, wide=0.016, high=0.0005):
        over = tape(d, on, wide, high * 1.8)
        c.wear += 0.80 * np.asarray(on) * np.clip(1 - np.abs(d - wide / 2 + 0.0014) / 0.0020, 0, 1) * ease(many(c.p, 0.026, 441, 3), 0.40, 0.66)
        return over
    c.tape = worn


def scuffed(c, e, reach=0.022, much=0.8):
    """Beside an edge leather is scuffed: small spots, close at the edge and fewer inward."""
    c.wear += much * ease(many(c.p, 0.0075, 447, 3) + 0.30 * ease(e, reach, 0.0), 0.66, 0.84) * ease(e, reach, 0.002)


def pushed(c, at, folds, high, on=1.0, dark=0.20, pale=0.13):
    """Small folds, of a size and as a seed has them: their tops dry and pale, their hollows dark."""
    size, seed = folds
    k = wrinkled(at, size, seed)
    c.lift(on * k, high)
    c.tone *= 1 - dark * on * ease(k, 0.5, 0.15)
    c.wear += pale * on * ease(k, 0.68, 1.0)


# ---- the cloth
def paint_coat(self, c, q):
    seams_worn(c)
    coat_paint.paint_coat(self, c, q)
    c.other[:] = 0
    # It breaks across at the elbow, and stands in short folds over the belt.
    far, r, turn, elbow, hand, side = coat_paint.sleeve(self, c)
    arm, t = ease(c.v["arm"], 0.48, 0.52), far - elbow
    pushed(c, np.stack([t + 0.10 * np.abs(turn) * 0.052, turn * 0.052], 1), ((0.017, 0.055), 611), 0.0042, arm * np.exp(-(t / 0.075) ** 2), 0.24, 0.30)
    pushed(c, np.stack([t, turn * 0.052], 1), ((0.022, 0.060), 613), 0.0026, arm * ease(t, 0.10, 0.17), 0.11, 0.12)
    round_ = np.arctan2(c.p[:, 1] - self.cut.trunk.middle(c.p[:, 2]), c.p[:, 0]) * 0.165
    up = c.p[:, 2] - self.cut.belt
    pushed(c, np.stack([round_, up], 1), ((0.026, 0.075), 615), 0.0040, (1 - arm) * ease(up, 0.125, 0.030), 0.32, 0.36)
    waxed(self, c)


def paint_skirt(self, c, q):
    seams_worn(c)
    coat_paint.paint_skirt(self, c, q)
    c.other[:] = 0
    # Long folds go down from the belt and die out.
    pushed(c, np.stack([c.v["angle"] * 0.21, c.v["down"] * 0.45], 1), ((0.030, 0.26), 617), 0.0042, ease(c.v["down"], 0.62, 0.02), 0.28, 0.30)
    waxed(self, c)
    low = (1 - c.v["down"]) * (self.cut.belt - self.cut.hem)
    rubbed(c, low, 0.030, 0.55)
    patched(c, 0.86 if self.shut else 0.20)
    dusty(self, c, 1.4, 0.40)
    muddy(c, low, 0.13)


def patched(c, turned):
    """What has been mended on the skirt: a hand's breadth, so many half turns round from the right side."""
    u, v = (c.v["angle"] - np.pi * turned) * 0.24, (c.v["down"] - 0.60) * 0.45
    u = u + 0.10 * v
    patched_with(c, u, v - 0.08 * u, (0.056, 0.050))


def patched_with(c, u, v, half):
    """A piece in the lining's colour, cut with a knife, with big stitches that are not in line; u and v are from its middle, and half is its half size."""
    k = np.nonzero((np.abs(u) < half[0] + 0.014) & (np.abs(v) < half[1] + 0.014))[0]
    if not len(k):
        return
    u, v, p = u[k], v[k], c.p[k]
    e = np.minimum(np.minimum(half[0] + 0.06 * v - np.abs(u), half[1] - 0.05 * u - np.abs(v)), half[0] + half[1] - 0.014 - np.abs(u) - np.abs(v))
    on, s = ease(e, 0.0, 0.0008), np.where(half[0] - np.abs(u) < half[1] - np.abs(v), v, u)
    stitch = np.clip(1 - np.abs(e - 0.0055 - 0.0010 * noise(np.stack([s, s * 0], 1), 0.012, 231)) / 0.0010, 0, 1) * ease(np.abs((s / 0.0085) % 1 - 0.5), 0.38, 0.30)
    cc = c.some(k)
    cc.other = np.maximum(cc.other, 0.70 * on * (1 - stitch))
    cc.lift(on, 0.0011)
    cc.lift(stitch, 0.0009)
    cc.tone *= (1 - 0.40 * np.clip(1 - np.abs(e + 0.0008) / 0.0014, 0, 1)) * (1 + on * (0.10 + 0.40 * (many(p, 0.020, 233, 4) - 0.5) + 0.35 * ease(e, 0.004, 0.0))) * (1 + 0.5 * stitch)
    c.back(k, cc)


def paint_hem(self, c, q):
    coat_paint.paint_hem(self, c, q)
    dusty(self, c, 1.2)
    muddy(c, 0 * c.wear, 0.13, 1.1)


def paint_trousers(self, c, q):
    seams_worn(c)
    coat_paint.paint_trousers(self, c, q)
    waxed(self, c, 0.8)
    dusty(self, c, 0.9, 0.36)


def paint_front(self, c, q):
    """Its hard edge is turned in and sewn twice; under it lies the coat's own cloth."""
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    # The part that goes down to the cloth beneath is its thickness.
    stitched(c, u, v, 0.0140, 0.0205)
    rubbed(c, np.abs(u - 0.0075), 0.010, 0.9)
    pushed(c, np.stack([v, u], 1), ((0.030, 0.09), 451), 0.0022, ease(u, 0.02, 0.05))
    folds(c)
    waxed(self, c)
    c.weather(self.floor)


def paint_collar(self, c, q):
    """The coat's cloth without and brown wool within. The edge is bound, and has gone dry and pale all round."""
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    out = v - q.told[0]
    ends = np.minimum(u, hi[0] - lo[0] - u)
    outside = (out > 0) * 1.0
    c.other = np.maximum(c.other, ease(out, -0.0060, -0.0070))
    c.tone *= np.where(out < -0.0065, 0.90 + 0.35 * (many(c.p, 0.010, 461, 3) - 0.5), 1)
    stitched(c, np.where(out > 0, out, 1), u, 0.0070, 0.0130, 0.034, 0.055)
    stitched(c, np.where(out > 0, ends, 1), v, 0.0070)
    rubbed(c, np.abs(out + 0.002), 0.0095, 1.15)
    rubbed(c, ends, 0.0080, 0.9)
    pushed(c, np.stack([u, v], 1), ((0.030, 0.05), 463), 0.0020, outside)
    folds(c, 0.8)
    waxed(self, c)
    c.weather(self.floor)


def paint_lapel(self, c, q):
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    half = (hi[0] - lo[0]) / 2
    e = np.minimum(np.abs(u - half), np.minimum(v, hi[1] - lo[1] - v))
    c.other = np.maximum(c.other, (u < half) * ease(e, 0.0060, 0.0072))
    c.tone *= 0.90 + 0.35 * (many(c.p, 0.010, 465, 3) - 0.5)
    stitched(c, e, u + v, 0.0068)
    rubbed(c, e, 0.007, 1.0)
    waxed(self, c, 0.6)
    c.weather(self.floor)


def paint_tab(self, c, q):
    x, y, z, size, on = told_box(c, q)
    e = np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y))
    stitched(c, np.where(on > 0.5, e, 1), x + y, 0.0032)
    d = np.hypot(x - 0.016, y)
    c.lift(on * ease(d, 0.0062, 0.0052), 0.0022)
    c.tone *= 1 - 0.45 * on * np.clip(1 - np.abs(d - 0.0066) / 0.0012, 0, 1)
    rubbed(c, e, 0.004, 0.9)
    hide(self, c)
    c.weather(self.floor)


def paint_gaiter(self, c, q):
    """Knitted, stretched pale over the nose and dark in its rings; its edge is a rib."""
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    end = hi[1] - lo[1] - v
    rib = ease(end, 0.030, 0.027) if self.shut else 0 * v
    c.lift(rib * np.abs(np.sin(u * np.pi / 0.0042)), 0.0012)
    if self.shut:
        c.tone *= 1 - 0.25 * np.clip(1 - np.abs(end - 0.0285) / 0.0014, 0, 1)
    # The stitches stand in columns that one sees at arm's length.
    c.lift((1 - rib) * np.abs(np.sin(u * np.pi / 0.0050)) * (0.6 + 0.4 * np.abs(np.sin(v * np.pi / 0.0040))), 0.0007)
    c.tone *= 0.82 + 0.36 * many(c.p, 0.030, 471, 3)
    pushed(c, np.stack([v, u], 1), ((0.016, 0.07), 473), 0.0026, 1 - rib, 0.26, 0.12)
    folds(c, 1.5)
    c.wear += 0.35 * many(c.p, 0.022, 475, 4) ** 2
    c.weather(self.floor)
    c.rain *= 0.7


# ---- the cap
def paint_crown(self, c, q):
    """Six pieces with a sewn-down seam between them, a band all round, and two eyes on each side that let the warmth out."""
    m, _, slope, high = q.told
    a = np.arctan2(c.p[:, 1] - m[1], c.p[:, 0])
    r = np.hypot(c.p[:, 1] - m[1], c.p[:, 0])
    up = c.p[:, 2] - m[2] - slope * (c.p[:, 1] - m[1])
    d = (((a / (np.pi / 3) + 0.5) % 1) - 0.5) * (np.pi / 3) * r
    above = ease(up, 0.031, 0.033)
    c.seam(d + 0.003, up + r, on=above, wide=0.0075, rows=2, high=0.0010)
    c.lift(ease(up, 0.0315, 0.0305), 0.0012)
    c.tone *= 1 - 0.35 * np.clip(1 - np.abs(up - 0.0318) / 0.0014, 0, 1)
    stitched(c, up, a * 0.10, 0.0045, 0.0275)
    for s in (0.50, 0.95, np.pi - 0.50, np.pi - 0.95):
        e = np.hypot((((a - s + np.pi) % (2 * np.pi)) - np.pi) * r, up - 0.060)
        c.tone *= 1 - 0.8 * ease(e, 0.0026, 0.0018)
        c.lift(np.clip(1 - np.abs(e - 0.0034) / 0.0012, 0, 1), 0.0009)
    pushed(c, np.stack([a * 0.09, up + r], 1), ((0.024, 0.045), 481), 0.0030, above)
    c.wear += 0.35 * np.exp(-((d - 0.001) / 0.004) ** 2) * above * many(c.p, 0.02, 483, 3)
    rubbed(c, np.abs(up - 0.001), 0.007, 1.0)
    # The sweat of years stands as a pale line over the band.
    c.wear += 0.45 * np.exp(-((up - 0.040 - 0.010 * many(np.stack([a * 0.09, 0 * a], 1), 0.03, 485, 2)) / 0.0035) ** 2)
    c.tone *= 1 - 0.18 * ease(up, 0.038, 0.020)
    folds(c, 1.2)
    waxed(self, c, 1.1)
    c.weather(self.floor)


def paint_peak(self, c, q):
    """Rows of stitches that follow its edge; the edge itself is worn down to the pale."""
    edge = q.told[1]
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    e, side = edge - v, np.minimum(u, hi[0] - lo[0] - u)
    face = v < edge
    for d in (0.0050, 0.0115, 0.0180, 0.0245):
        stitched(c, np.where(face, np.minimum(e, side), 1), u, d)
    rubbed(c, np.minimum(np.abs(e), side), 0.0065, 1.3)
    c.wear += 0.35 * face * ease(many(c.p, 0.018, 491, 4), 0.55, 0.78)
    hide(self, c, 0.9)
    c.weather(self.floor)


def paint_flaps(self, c, q):
    """Quilted in lozenges with a bound edge."""
    tall, side = q.told
    s, t, out = c.v["side"], c.v["t"], c.v["out"]
    n = len(side) // 2 + 1
    high = np.interp(s, side[:n], np.asarray(tall)[:n])
    u, v = s * 0.00185, t * high
    e = np.minimum((1 - t) * high, (s - side.min()) * 0.0019)
    inside = ease(e, 0.0105, 0.0120) * (out > 0.6)
    # Of the cap's own cloth. The lozenges are large and shallow: small dark ones read as hair from the side.
    a, b = np.abs(((u + v) / 0.036) % 1 - 0.5) * 2, np.abs(((u - v) / 0.036) % 1 - 0.5) * 2
    puff = np.sqrt(np.clip((1 - a ** 4) * (1 - b ** 4), 0, 1))
    c.lift(inside * puff, 0.0028)
    c.tone *= 1 - 0.12 * inside * ease(np.maximum(a, b), 0.93, 0.99)
    c.wear += 0.22 * inside * ease(puff, 0.75, 1.0) * many(c.p, 0.02, 501, 3)
    stitched(c, np.where(out > 0.6, e, 1), u + v, 0.0090)
    rubbed(c, e, 0.006, 1.1)
    c.tone *= 1 - 0.45 * (out < 0.4)
    waxed(self, c, 1.0)
    c.weather(self.floor)


def paint_goggles(self, c, q):
    """A pane that has been wiped with sand on the glove: it is dull toward its edges, and what is left of its shine is the sky's. Round it a frame of pressed sheet, painted once, and a rubber rim behind."""
    s, h = c.v["s"], c.v["h"]
    x, y = s * 0.078, h * 0.0245
    d = np.maximum(np.abs(h) - 0.70, (np.abs(s) - 0.90) * 3.2)
    c.weather(self.floor)
    c.wear += 0.35 * ease(np.abs(np.abs(h) - 0.90), 0.05, 0.0) * many(c.p, 0.008, 513, 3)
    c.tone *= 0.62 * (1 - 0.45 * ease(np.abs(h), 1.00, 1.03))
    c.tone *= 1 - 0.60 * np.clip(1 - np.abs(d - 0.02) / 0.05, 0, 1)
    pane = ease(d, 0.0, -0.03)
    sky = 0.30 + 0.10 * ease(h, -0.6, 0.6) + 0.14 * (many(np.stack([x, y], 1), (0.05, 0.014), 515, 3) - 0.5)
    grit = ease(many(np.stack([x + 0.5 * y, y], 1), (0.030, 0.0011), 517, 2), 0.70, 0.86) + 0.8 * ease(many(np.stack([x - 0.8 * y, y * 0.6 + x * 0.2], 1), (0.0010, 0.022), 519, 2), 0.74, 0.88)
    # Dust has stayed along the frame, where no thumb comes.
    shown = np.clip(sky + 0.16 * ease(d, -0.30, -0.03) * many(c.p, 0.012, 516, 3) + 0.14 * grit, 0.1, 0.95)
    c.tone = c.tone * (1 - pane) + pane * shown
    c.other = np.maximum(c.other, pane)
    # Where a pane is worn it is dull (suit.gdshader).
    c.wear = c.wear * (1 - pane) + pane * (1.0 + 0.4 * grit)
    c.lift(pane * grit, -0.00010)


def paint_strap(self, c, q):
    coat_paint.paint_strap(self, c, q)
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    stitched(c, np.minimum(u, hi[0] - lo[0] - u), v, 0.0040)
    c.tone *= 0.88 + 0.24 * many(c.p, 0.03, 521, 3)
    c.wear += 0.25 * ease(many(c.p, 0.02, 523, 4), 0.55, 0.78)


# ---- the shoulders
def paint_yoke(self, c, q):
    """Thick leather with a rolled edge sewn down twice. It has been slept on, crawled on and rained on."""
    e = np.minimum(c.v["eu"], c.v["ev"])
    s = np.where(c.v["eu"] < c.v["ev"], c.v["v"], c.v["u"])
    flat = np.stack([c.v["u"], c.v["v"]], 1)
    face = c.v["out"] > 0.5
    c.lift(ease(np.abs(e - 0.0042), 0.0042, 0.0010), 0.0014)
    c.tone *= 1 - 0.32 * np.clip(1 - np.abs(e - 0.0092) / 0.0018, 0, 1)
    stitched(c, np.where(face, e, 1), s, 0.0118, 0.0172, pitch=0.0050)
    rubbed(c, e, 0.0085, 1.35)
    scuffed(c, e, 0.034, 0.9)
    c.tone *= np.where(face, 1, 0.55)
    # Over the top it is pale from rain and straps, long scuffs run down, and creases go across where the arm bends it.
    c.wear += 0.30 * ease(c.n[:, 2], 0.45, 0.95) * (0.3 + 0.9 * many(c.p, 0.045, 531, 4))
    c.wear += 0.45 * ease(many(flat, (0.007, 0.045), 533, 3), 0.64, 0.84)
    pushed(c, flat[:, ::-1], ((0.022, 0.080), 535), 0.0024, pale=0.18)
    folds(c, 0.8)
    hide(self, c, 1.15)
    c.weather(self.floor)


def paint_buckle(self, c, q):
    """A frame of bent wire, thick as a pencil, with a bar over which the strap goes back."""
    x, y, z, size, on = told_box(c, q)
    hx, hy = size[0] / 2, size[1] / 2
    hard(self, c, np.minimum(hx - np.abs(x), hy - np.abs(y)) * on + (1 - on) * 0.003, 541)
    for sx in (-1, 1):
        d = box(x - sx * hx * 0.46, y, (hx * 0.26, hy * 0.66), 0.0015)
        c.lift(on * ease(d, 0.0006, -0.0006), -0.0026)
        c.tone *= 1 - 0.72 * on * ease(d, 0.0006, -0.0006)
    c.wear += 0.45 * on * many(c.p, 0.006, 543, 3)


# ---- at the belt
def paint_pouch(self, c, q):
    o, axes, size = q.told
    x, y, z = ((c.p - o) @ np.asarray(axes).T).T
    hx, hy, hz = np.array(size) / 2
    e = np.minimum(np.maximum(hx - np.abs(x), 0), np.maximum(hy + y, 0))
    front = z > hz * 0.55
    stitched(c, np.where(front, e, 1), x + y, 0.0075)
    c.lift(front * ease(np.abs(e - 0.0025), 0.0025, 0.0005), 0.0010)
    rubbed(c, np.where(front, e, np.abs(z - hz * 0.6)), 0.007, 1.2)
    scuffed(c, np.where(front, e, np.abs(z - hz * 0.6)), 0.018)
    pushed(c, np.stack([y, x + z], 1), ((0.020, 0.06), 551), 0.0028)
    folds(c)
    waxed(self, c, 1.1)
    c.weather(self.floor)


def paint_lid_(self, c, q):
    o, axes, size = q.told
    x, y, z = ((c.p - o) @ np.asarray(axes).T).T
    hx, hy, hz = np.array(size) / 2
    e = np.minimum(np.maximum(hx - np.abs(x), 0), np.maximum(hy + y + 0.16 * hy * (1 - (x / hx) ** 2), 0))
    front = z > hz * 0.55
    stitched(c, np.where(front, e, 1), x + y, 0.0062, 0.0105)
    rubbed(c, np.where(front, e, 1), 0.0060, 1.3)
    scuffed(c, np.where(front, e, 1), 0.020, 0.9)
    rubbed(c, np.where(front, 1, np.abs(z - hz * 0.7)), 0.006, 0.7)
    hide(self, c, 1.1)
    c.weather(self.floor)


def paint_flask(self, c, q):
    """Its cover is sewn round the middle, and the cap is of dark sheet."""
    low, top = q.told
    v = np.clip((c.p - low) @ (top - low) / ((top - low) @ (top - low)), 0, 1)
    lo, hi = edges_uv(q)
    u = c.uv[:, 0] - lo[0]
    cap = ease(v, 0.895, 0.902)
    for at in (0.30, 0.74):
        d = np.abs(v - at) * 0.146
        c.lift((1 - cap) * ease(d, 0.0050, 0.0040), 0.0010)
        stitched(c, d, u, 0.0035)
    c.tone *= 1 - 0.55 * cap
    c.lift(cap * np.abs(np.sin(u * np.pi / 0.0050)), 0.0010)
    pushed(c, np.stack([v * 0.146, u], 1), ((0.022, 0.05), 561), 0.0022, 1 - cap)
    folds(c)
    waxed(self, c, 1.1)
    c.weather(self.floor)


# ---- the arm
def paint_cuff(self, c, q):
    """Leather, bound at both ends and laced shut on the inside of the arm."""
    a, d, e, g, s0, s1 = q.told
    rel = c.p - a
    t, turn = rel @ d, np.arctan2(rel @ g, rel @ e)
    r = np.hypot(rel @ g, rel @ e)
    edge = np.minimum(t - s0, s1 - t)
    stitched(c, edge, turn * 0.045, 0.0055, 0.0100)
    rubbed(c, edge, 0.006, 1.1)
    gap = (np.pi - np.abs(turn)) * r
    c.tone *= 1 - 0.65 * ease(gap, 0.0030, 0.0018)
    c.lift(ease(gap, 0.0030, 0.0018), -0.0015)
    lace = np.clip(1 - np.abs(np.abs(((t - s0) / 0.014) % 1 - 0.5) * 0.028 - gap) / 0.0016, 0, 1) * (gap < 0.013)
    c.lift(lace ** 0.5, 0.0013)
    c.tone *= 1 - 0.30 * lace
    pushed(c, np.stack([t, turn * r], 1), ((0.018, 0.070), 565), 0.0018, pale=0.30)
    hide(self, c, 1.15)
    c.weather(self.floor)


def paint_box(self, c, q):
    """The arm's instrument: a box of cast sheet with a thick rim, a pane that shines by itself no more than paper does, with dark marks on it, and three keys for gloved fingers."""
    x, y, z, size, on = told_box(c, q)
    hx, hy = size[0] / 2, size[1] / 2
    hard(self, c, np.minimum(hx - np.abs(x), hy - np.abs(y)) * on + (1 - on) * 0.004, 571)
    c.wear += 0.50 * ease(np.minimum(hx - np.abs(x), hy - np.abs(y)), 0.0045, 0.0005) * many(c.p, 0.010, 573, 3)
    half, mid = (hx - 0.0115, hy - 0.0235), -0.0085
    d = box(x, y - mid, half, 0.003)
    c.lift(on * ease(np.abs(d - 0.0034), 0.0030, 0.0016), 0.0014)
    c.tone *= 1 - 0.55 * on * np.clip(1 - np.abs(d - 0.0008) / 0.0012, 0, 1)
    v = y - mid
    pane = coat_paint.glass(c, d, on, 0.86)
    # How hot one is, as a bow that is filled part of the way, and under it what is left, in blocks.
    r, turn = np.hypot(x, v - 0.010), np.degrees(np.arctan2(x, v - 0.010 + 1e-9))
    ink = ease(np.abs(r - 0.0135), 0.0020, 0.0014) * (np.abs(turn) < 118) * np.where(turn < 20, 1.0, 0.35)
    for i in range(5):
        ink = np.maximum(ink, (1.0 if i < 3 else 0.35) * ease(box(x + 0.0140 - i * 0.0070, v + 0.0150, (0.0025, 0.0038), 0.0004), 0.0003, -0.0002))
    c.tone *= (1 - 0.72 * pane * ink) * (1 - 0.20 * pane * many(c.p, 0.014, 577, 3))
    c.wear *= 1 - pane
    for k in (-0.018, 0.0, 0.018):
        d = box(x - k, y - hy + 0.0150, (0.0064, 0.0050), 0.0018)
        c.lift(on * ease(d, 0.0008, -0.0008), 0.0024)
        c.tone *= 1 - 0.60 * on * np.clip(1 - np.abs(d) / 0.0011, 0, 1)
    for sx in (-1, 1):
        for sy in (-1, 1):
            e = np.hypot(x - sx * (hx - 0.0055), y - sy * (hy - 0.0055))
            c.lift(on * ease(e, 0.0028, 0.0022), 0.0008)
            c.tone *= 1 - 0.65 * on * np.clip(1 - np.abs(e - 0.0030) / 0.0008, 0, 1)


# ---- the boots
def paint_boot(self, c, q):
    """Cut from thick leather and sewn to the sole: a cap over the toes, a counter at the heel, one strap over the instep, and the grey of many ways up over all of it."""
    ankle, ahead, aside, x, umax = q.told
    u, s = (c.p - ankle) @ ahead, (c.p - ankle) @ aside
    z = c.p[:, 2] - self.floor
    toe = u - (umax - 0.072 + 1.6 * s * s / 0.05)
    c.lift(ease(toe, -0.0006, 0.0008) * (z > 0.012), 0.0014)
    stitched(c, np.where(z > 0.014, toe, 1), s, 0.0035, 0.0080)
    heel = -u - (0.018 + 0.35 * np.maximum(z - 0.03, 0))
    c.lift(ease(heel, -0.0006, 0.0008) * (z < 0.105), 0.0014)
    stitched(c, np.where(z < 0.105, heel, 1), z, 0.0035)
    # The welt: a ledge with coarse stitches where the upper is sewn to the sole, and a dark line over it.
    c.lift(ease(np.abs(z - 0.021), 0.0036, 0.0020), 0.0022)
    around = np.arctan2(s, u - 0.04) * 0.09
    stitched(c, np.abs(z - 0.021), around, 0.0, pitch=0.0062)
    c.tone *= 1 - 0.55 * np.clip(1 - np.abs(z - 0.0262) / 0.0022, 0, 1)
    c.wear += 0.7 * ease(np.abs(z - 0.021), 0.0034, 0.0020) * many(c.p, 0.02, 587, 3)
    # The strap over the instep.
    d = c.v["way"] - 0.050
    where = ease(z, 0.030, 0.040) * (u < 0.10)
    on = ease(np.abs(d), 0.0115, 0.0107) * where
    c.lift(on, 0.0040)
    c.tone *= 1 - 0.22 * on
    c.tone *= 1 - 0.70 * np.clip(1 - np.abs(np.abs(d) - 0.0125) / 0.0018, 0, 1) * where
    rubbed(c, np.where(on > 0.5, 0.0110 - np.abs(d), 1), 0.0045, 1.3)
    stitched(c, np.where(on > 0.5, 0.0110 - np.abs(d), 1), s, 0.0035)
    bend = np.exp(-((u - 0.092) / 0.026) ** 2) * ease(c.n[:, 2], -0.05, 0.30)
    cr = np.sin((u + 0.10 * s * s / 0.03 + 0.004 * many(c.p, 0.02, 581, 2)) * 2 * np.pi / 0.0125) * 0.5 + 0.5
    c.lift(bend * cr, 0.0030)
    c.tone *= 1 - 0.38 * bend * ease(cr, 0.35, 0.05)
    c.wear += 0.65 * bend * ease(cr, 0.55, 0.95) * many(c.p, 0.03, 589, 3) + 0.9 * ease(u, umax - 0.040, umax - 0.004) * many(c.p, 0.02, 583, 3)
    pushed(c, np.stack([z, np.arctan2(s, u) * 0.05], 1), ((0.017, 0.060), 593), 0.0030, ease(z, 0.060, 0.085), 0.28, 0.30)
    folds(c, 0.6)
    hide(self, c, 1.2)
    dusty(self, c, 0.25, 0.14)
    c.weather(self.floor)
    c.mud *= 0.7
    muddy(c, z + 0.03, 0.26, 1.0)


def paint_sole_edge(self, c, q):
    coat_paint.paint_sole_edge(self, c, q)
    # Rubber, darker than all over it; what sticks to it sits in spots.
    c.tone *= 0.72
    c.mud *= 0.45
    muddy(c, 0.03 + 0 * c.wear, 0.10, 0.8)


def paint_shaft(self, c, q):
    a, d, f, g, s0, s1, x = q.told
    rel = c.p - a
    t, turn = rel @ d, np.arctan2(rel @ g, rel @ f)
    r = np.hypot(rel @ g, rel @ f)
    c.seam((np.pi - np.abs(turn)) * r - 0.004, t, on=1.0, wide=0.010, rows=2, high=0.0012)
    on = ease(t, s0 + 0.35 * (s1 - s0), s0 + 0.60 * (s1 - s0))
    pushed(c, np.stack([t, turn * r], 1), ((0.016, 0.075), 591), 0.0042, 0.35 + 0.65 * on, pale=0.22)
    folds(c, 1.3)
    # Two straps drawn round it, that press it together: dark beside them, and worn along their edges.
    for z in (0.36, 0.84):
        e = np.abs(t - s0 - z * (s1 - s0)) - 0.010
        c.lift(ease(e, 0.0008, -0.0008), 0.0028)
        c.tone *= 1 - 0.34 * ease(e, 0.0075, 0.0002) * (e > 0) - 0.16 * (e < 0)
        stitched(c, np.maximum(-e, 0), turn * r, 0.0036)
        rubbed(c, np.where(e < 0, -e, 1), 0.0030, 1.1)
    hide(self, c, 1.1)
    dusty(self, c, 0.7, 0.24)
    c.weather(self.floor)
    muddy(c, np.maximum(c.p[:, 2] - self.floor, 0), 0.26)


def paint_fold(self, c, q):
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    e = np.abs(hi[1] - lo[1] - v - 0.006)
    stitched(c, e, u, 0.0070, 0.0120)
    rubbed(c, e, 0.0065, 1.2)
    pushed(c, np.stack([u, v], 1), ((0.035, 0.04), 595), 0.0022)
    c.wear += 0.35 * np.exp(-((v - 0.010) / 0.006) ** 2) * many(c.p, 0.02, 597, 3)
    hide(self, c, 1.15)
    c.weather(self.floor)


# ---- on the skirt
def paint_pocket(self, c, q):
    half, tall, name = q.told
    x, y = c.v["u"] * half, c.v["v"] * tall
    flap = name == "skirt flap"
    # Down is more than nought. The flap's upper side is sewn to the skirt, and the pocket is open there.
    e = np.minimum(half - np.abs(x), tall - y if flap else np.minimum(tall - y, tall + y))
    stitched(c, e, x + y, 0.0055, 0.0115)
    if flap:
        stitched(c, tall + y, x, 0.0045, 0.0100)
        for s in (-1, 1):
            d = np.hypot(x - s * half * 0.62, y - tall + 0.022)
            c.lift(ease(d, 0.0072, 0.0060), 0.0020)
            c.tone *= 1 - 0.50 * np.clip(1 - np.abs(d - 0.0078) / 0.0014, 0, 1)
            c.wear += 0.7 * ease(np.abs(d - 0.0050), 0.0022, 0.0006)
    rubbed(c, e, 0.0070, 1.1)
    pushed(c, np.stack([x + 0.4 * y, y], 1), ((0.030, 0.10), 601 if flap else 603), 0.0032, ease(e, 0.004, 0.02))
    waxed(self, c, 1.1)
    dusty(self, c, 0.7, 0.42)
    c.weather(self.floor)


def paint_roll(self, c, q):
    coat_paint.paint_roll(self, c, q)
    waxed(self, c, 0.9)
