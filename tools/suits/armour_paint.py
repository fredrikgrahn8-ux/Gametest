"""
What is painted on the combat suits' parts, by the part's name. A plate is sheet that was painted once and has been used since: the paint is chalky where the sun has been on it, gone along edges and round bolts, and rust runs from there; what broke has been mended
with what was at hand. Cloth is creased where a body bends it, pale on its ridges and dusty from the ground up.

Everything is told in three sizes: clouds of a hand's breadth, chips, creases and stains of a finger's, and scratches, threads and grit of a few millimetres. There is no letter and no mark anywhere.
"""
import numpy as np
import coat_paint
import hunter_paint
from coat_paint import box, edges_uv, folds, scratched, told_box, webbing
from hunter_paint import dusty, muddy, patched_with, pushed, rubbed, scuffed, stitched
from kit import ease
from plates import to_line
from suit_coat import STUFF
from surface import many, noise

# How much a plate is rubbed at its middle, by what it does: knees and elbows take the ground, a shoulder takes straps and doors.
TAKES = {"knee cap": 0.8, "elbow cap": 0.85, "shin plate": 0.40, "shoulder plate": 0.45, "instep plate": 0.35, "forearm plate": 0.40, "thigh plate": 0.25, "breastplate": 0.22, "helmet": 0.20, "crest": 0.45}
DOWN = np.array([1, 1, 0.16], np.float32)          # what runs, runs down


# ---- hard
def seed_of(q):
    """No two parts are worn alike, and each is worn alike every time."""
    return 1000 + sum(map(ord, q.name)) % 97 * 11 + (5 if q.p[:, 0].mean() > 0 else 0)


# Where a plate is touched and hits something, from its middle: s is across it, one at each side, and t goes down it from nought to one.
REACHED = {
    "forearm plate": lambda s, t: np.maximum(0.9 * ease(np.abs(s), 0.50, 0.95), ease(t, 0.72, 0.98)),
    "upper arm plate": lambda s, t: 0.8 * ease(t, 0.60, 1.0),
    "elbow cap": lambda s, t: ease(np.hypot(s / 0.75, (t - 0.42) / 0.45), 1.05, 0.35),
    "knee cap": lambda s, t: ease(np.hypot(s / 0.80, (t - 0.50) / 0.50), 1.10, 0.35),
    "shin plate": lambda s, t: np.maximum(ease(np.abs(s), 0.34, 0.10) * ease(t, 0.75, 0.25), 0.9 * ease(t, 0.78, 0.97)),
    "instep plate": lambda s, t: ease(t, 0.35, 0.90),
    "thigh plate": lambda s, t: np.maximum(0.85 * ease(t, 0.22, 0.04), ease(t, 0.84, 0.98)),
    "groin plate": lambda s, t: ease(t, 0.70, 0.98),
    "belly": lambda s, t: 0.8 * ease(np.abs(s), 0.70, 0.98),
    "breastplate": lambda s, t: np.maximum(0.8 * ease(t, 0.90, 0.99), 0.7 * ease(t, 0.10, 0.02)),
    "shoulder plate": lambda s, t: 0.9 * ease(np.hypot(s / 0.70, (t - 0.38) / 0.30), 1.10, 0.30),
    "throat plate": lambda s, t: 0.8 * ease(t, 0.20, 0.03),
    "nape guard": lambda s, t: 0.9 * ease(t, 0.22, 0.03),
    "brow plate": lambda s, t: 0.8 * ease(t, 0.60, 0.95),
    "shoulder lame": lambda s, t: np.maximum(ease(t, 0.68, 0.98), 0.8 * ease(np.abs(s), 0.66, 0.96)),
    "thigh side": lambda s, t: 0.9 * ease(np.abs(s), 0.55, 0.95),
    "shin side": lambda s, t: np.maximum(ease(t, 0.72, 0.97), 0.8 * ease(np.abs(s), 0.55, 0.95)),
    "hip plate": lambda s, t: 0.9 * ease(t, 0.62, 0.97),
    "brow": lambda s, t: 0.9 * ease(np.abs(t - 0.55), 0.24, 0.06),
    "keel": lambda s, t: 0.9 * ease(np.abs(t - 0.5), 0.45, 0.10),
    "face plate": lambda s, t: ease(np.abs(s), 0.22, 0.04) * ease(np.abs(t - 0.55), 0.48, 0.25),
    "slit frame": lambda s, t: 0.8 * ease(np.abs(s), 0.60, 0.95),
    "patch plate": lambda s, t: 0.15 + 0 * s,
    "crest": lambda s, t: ease(np.abs(t - 0.45), 0.30, 0.08),
    "jaw": lambda s, t: 0.8 * ease(np.abs(s), 0.25, 0.05) * ease(t, 0.30, 0.70),
}


def slung(self, p):
    """How near each place on the trunk's front and back is to where a weapon's sling lies: from the right shoulder down to the left hip."""
    top, low = np.array([-0.085, self.J["upperarm_l"][2] + 0.03]), np.array([0.150, self.cut.belt + 0.04])
    way = (low - top) / np.linalg.norm(low - top)
    off = np.abs((p[:, 0] - top[0]) * way[1] - (p[:, 2] - top[1]) * way[0])
    return ease(off, 0.030, 0.019), ease(np.abs(off - 0.021), 0.007, 0.001)


def painted_sheet(self, c, e, seed, much=1.0, reached=0.0):
    """Paint on sheet: e is how far each place is from an edge, and reached how much it is touched. What is bare is told as wear, and what has rusted as the other colour, but on bare steel, whose other colour is glass."""
    steel = c.steel
    big, mid, small = many(c.p, 0.085, seed, 3), many(c.p, 0.030, seed + 3, 3), many(c.p, 0.0085, seed + 5, 4)
    # Laid on by hand, more than once, and never in quite the same colour.
    c.tone *= (0.72 + 0.56 * big) * (0.95 + 0.10 * ease(many(c.p, 0.12, seed + 7, 4), 0.49, 0.52))
    c.tone *= 0.97 + 0.06 * many(c.p, 0.0024, seed + 9, 2)
    c.lift(many(c.p, 0.0050, seed + 11, 2), 0.00010)
    # The sun has made what faces it pale, and dirt has stayed on what does not.
    c.wear += 0.32 * ease(c.n[:, 2], 0.05, 0.90) * (0.4 + 1.2 * mid)
    c.tone *= 1 - 0.13 * ease(c.n[:, 2], -0.05, -0.7)
    ridge = np.clip(c.bend, 0, 1) if c.bend is not None else 0
    hollow = np.clip(-c.bend, 0, 1) if c.bend is not None else 0
    near = np.maximum(np.exp(-np.maximum(e, 0) / 0.0075), 0.85 * ridge) * (0.35 + 1.1 * ease(mid, 0.35, 0.65))
    # Chips lie along the edges and where something hits; what nothing comes at has its paint.
    gone = small + much * near * (0.36 + 0.16 * reached) + 0.13 * reached * ease(mid, 0.38, 0.62) - 0.055 * (1 - np.minimum(reached + near, 1)) - 0.05 * steel
    chip = ease(gone, 0.735, 0.755)
    c.wear += much * (0.50 * ease(gone, 0.66, 0.74) * (1 - chip) + 0.55 * near * ease(e, 0.0022, 0.0004) * small * 1.6)
    c.lift(chip, -0.00022)
    rubbed_through(c, np.minimum(reached + 0.30 * near, 1.15), (mid, small), much)
    if steel:
        c.wear += 0.45 * chip
        c.tone *= 1 - 0.30 * chip * ease(mid, 0.45, 0.60)
    else:
        c.other = np.maximum(c.other, chip * (0.65 + 0.35 * mid))
    # Dirt has stayed in every step and round every bolt.
    c.tone *= 1 - 0.34 * hollow * (0.5 + mid)
    runs = ease(many(c.p * DOWN, 0.0070, seed + 13, 3), 0.56, 0.74) * ease(big, 0.40, 0.62)
    c.tone *= 1 - 0.40 * runs
    if not steel:
        # What has rusted along an edge has run on down.
        c.other = np.maximum(c.other, 0.55 * runs * ease(np.asarray(reached) + near, 0.25, 0.75))
    c.wear += 0.22 * ease(many(c.p * DOWN, 0.0110, seed + 15, 3), 0.58, 0.76)
    # Where it has been scraped along something the paint is dull and pale in a broad smear.
    c.wear += 0.40 * ease(mid + 0.16 * reached, 0.62, 0.76) * ease(many(c.p, (0.030, 0.030, 0.004), seed + 19, 3), 0.40, 0.66)
    c.tone *= 1 - 0.30 * ease(many(c.p, 0.0042, seed + 17, 2), 0.80, 0.90)


def soiled(self, c):
    """Earth that has dried on and been wiped off so many times that it has stayed: brown from below, in tongues, and in every hollow higher up."""
    low = np.maximum(c.p[:, 2] - self.floor, 0)
    hollow = np.clip(-c.bend, 0, 1) if c.bend is not None else 0
    tongues = many(c.p * np.array([1, 1, 0.35], np.float32), 0.040, 1501, 4)
    dirt = ease(tongues - 0.75 * low + 0.10 * hollow, 0.24, 0.44)
    c.tone *= 1 - 0.30 * dirt
    if not c.steel:
        c.other = np.maximum(c.other, 0.62 * dirt * (0.6 + 0.4 * many(c.p, 0.009, 1503, 3)))


def rubbed_through(c, reached, clouds, much):
    """Where it is touched every day the paint has gone in whole patches, that one sees from afar: dull bare sheet in their middle, and brown where the paint still ends."""
    mid, small = clouds
    # Nobody kneels on the same place twice: it is no round spot.
    worn = np.asarray(reached) * much * (0.36 + 0.52 * ease(many(c.p, 0.055, 1511, 4), 0.34, 0.62)) + 0.45 * mid + 0.16 * small
    through = ease(worn, 0.62, 0.66)
    # Bare sheet is darker than the paint that has gone from it, or the plate would look like bone.
    c.wear += (0.95 if c.steel else 0.55) * through + 0.42 * ease(worn, 0.44, 0.62) * (1 - through)
    c.tone *= 1 - (0.10 if c.steel else 0.34) * through
    c.lift(through, -0.00020)
    if not c.steel:
        c.other = np.maximum(c.other, 0.95 * np.clip(1 - np.abs(worn - 0.655) / 0.034, 0, 1) + through * (0.25 + 0.55 * ease(small, 0.42, 0.60)))


def rust_from(c, u, v, bolts, seed):
    """From a bolt something brown has run down with the rain, and round its head the paint has gone."""
    for i, (bu, bv, r) in enumerate(bolts):
        d = np.hypot(u - bu, v - bv)
        k = np.nonzero((np.abs(u - bu) < 0.014) & (v > bv - 0.014) & (v < bv + 0.075))[0]
        if not len(k):
            continue
        ring = ease(np.abs(d[k] - r - 0.0008), 0.0018, 0.0004)
        c.tone[k] *= 1 - 0.40 * ring
        off = u[k] - bu - 0.004 * (noise(np.stack([v[k], 0 * v[k]], 1), 0.018, seed + i) - 0.5)
        long = 0.030 + 0.040 * ((seed * 7 + i * 31) % 10) / 10
        run = ease(np.abs(off), 0.0042, 0.0008) * ease(v[k] - bv, long, r) * (v[k] > bv + 0.4 * r) * many(c.p[k], 0.010, seed + 21, 3)
        if c.steel:
            c.tone[k] *= 1 - 0.40 * run
        else:
            c.other[k] = np.maximum(c.other[k], 0.62 * run)


def sheet_places(c, q):
    """Where on its sheet each place is, how far from the edge of that, and whether it is on the sheet or on the edge that is turned in."""
    u, v = c.uv.T
    face = v < q.told["long"] + 0.006
    line = q.told.get("line")
    e = np.minimum(v, q.told["long"] - v) if line is None else to_line(u, v, line)
    return u, v, np.where(face, e, 0.004), face


def reached_on(self, c, q, places):
    """How much each place of a plate is touched, by what it is a plate of; and where the sling lies its edges have rubbed two lines."""
    u, v, face = places
    s, t = 2 * u / q.told["wide"], v / q.told["long"]
    got = REACHED.get(q.name, lambda s, t: 0 * s)(s, np.clip(t, 0, 1)) * face
    if q.name in SLUNG:
        under, line = slung(self, c.p)
        got = np.maximum(got, face * (0.55 * under + 0.45 * line))
    return got


SLUNG = ("breastplate", "backplate", "belly", "throat plate", "carrier front", "carrier back")


def paint_plate(self, c, q):
    seed = seed_of(q)
    u, v, e, face = sheet_places(c, q)
    how = self.mended_there(q)
    if how and how[0] == "primed":
        # It is from another suit, or new, and has got no more than what keeps the rust off.
        c.other += 0.86 * (1 - 0.35 * ease(many(c.p, 0.055, seed + 31, 4), 0.50, 0.70))
        c.tone *= 1.30
    painted_sheet(self, c, e, seed, self.battered.get(q.name, self.battered.get("", 1.0)), reached_on(self, c, q, (u, v, face)))
    c.tone *= np.where(face, 1, 0.72)
    takes = TAKES.get(q.name, 0.15)
    middle = np.exp(-(u / (0.30 * q.told["wide"])) ** 2 - ((v / q.told["long"] - 0.45) / 0.34) ** 2) * face
    bare = middle * ease(many(c.p, 0.022, seed + 33, 4) + 0.10 * many(c.p, 0.0030, seed + 35, 2), 0.66 - 0.24 * takes, 0.86 - 0.18 * takes)
    c.wear += takes * 0.6 * bare
    lo = u.min(), v.min()
    scratched(c, u - lo[0], v - lo[1], np.ptp(u), q.told["long"], int(14 + 40 * takes), seed, face * 0.8)
    rust_from(c, u, v, q.told.get("bolts", ()), seed)
    if how and how[0] in ("patch", "weld"):
        (patch_on if how[0] == "patch" else weld_on)(c, u, v, how[1], seed)
    if q.slot in ("LegGuards", "Boots"):
        soiled(self, c)
        dusty(self, c, 0.40, 0.30)
    c.weather(self.floor)
    if q.slot in ("LegGuards", "Boots"):
        muddy(c, np.maximum(c.p[:, 2] - self.floor, 0) * face + 0.2 * (~face), 0.46, 2.1)


def patch_on(c, u, v, place, seed):
    """Where a plate cracked somebody has bolted a piece of other sheet over it, cut with shears."""
    at, half, turn = place
    x, y = (u - at[0]) * np.cos(turn) + (v - at[1]) * np.sin(turn), (v - at[1]) * np.cos(turn) - (u - at[0]) * np.sin(turn)
    d = np.maximum(box(x, y, half, 0.001), (np.abs(x) / half[0] + np.abs(y) / half[1] - 1.72) * half[1] * 0.6)
    on = ease(d, 0.0004, -0.0004)
    small = many(c.p, 0.0075, seed + 41, 4)
    c.lift(on, 0.0017)
    c.tone *= 1 - 0.55 * np.clip(1 - np.abs(d - 0.0009) / 0.0016, 0, 1)
    c.wear += on * (0.75 * ease(d, -0.0028, -0.0004) * (0.4 + small) + 0.25 * ease(small, 0.55, 0.75) - 0.5 * c.wear)
    c.other = c.other * (1 - on) + on * 0.80 * ease(small + 0.25 * ease(d, -0.010, 0.0), 0.36, 0.60)
    c.tone *= 1 + 0.18 * on
    for sx in (-1, 1):
        for sy in (-1, 1):
            r = np.hypot(x - sx * (half[0] - 0.008), y - sy * (half[1] - 0.008) * 0.86)
            c.lift(ease(r, 0.0040, 0.0030), 0.0018)
            c.tone *= 1 - 0.50 * np.clip(1 - np.abs(r - 0.0046) / 0.0012, 0, 1)
            c.wear += 0.6 * ease(r, 0.0036, 0.0024) * small


def weld_on(c, u, v, line, seed):
    """A tear that has been welded shut and ground down by hand: a bead in small scales, bare round it, and no paint since."""
    d = to_line(u, v, line)
    along = u * 0.7 + v
    grit = many(c.p, 0.009, seed + 51, 3)
    bead = np.clip(1 - (d / 0.0034) ** 2, 0, 1) ** 0.5
    c.lift(bead * (0.75 + 0.25 * np.sin(along / 0.0024 * 2 * np.pi)), 0.0016)
    burnt = ease(d, 0.024, 0.004) * (0.5 + grit)
    c.other = np.maximum(c.other, 0.55 * burnt * ease(grit, 0.40, 0.60))
    c.wear += 0.9 * ease(d, 0.013, 0.005) * (0.35 + grit) * (1 - bead * 0.5)
    c.tone *= 1 - 0.30 * ease(np.abs(d - 0.017), 0.009, 0.001) * grit * 1.5


def paint_case(self, c, q):
    """A box of sheet: its edges are read from its form."""
    x, y, z, size, on = told_box(c, q)
    e = np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y))
    # A box is worn at its corners and along its rim.
    corner = ease(np.hypot(np.maximum(np.abs(x) / size[0] * 2 - 0.52, 0), np.maximum(np.abs(y) / size[1] * 2 - 0.62, 0)), 0.10, 0.42) * on
    painted_sheet(self, c, np.where(on > 0.5, np.maximum(e, 0), 0.006), seed_of(q), 1.1, 1.05 * corner)
    scratched(c, x + size[0] / 2, y + size[1] / 2, size[0], size[1], 14, seed_of(q), on)
    c.weather(self.floor)
    return x, y, z, on


def paint_clasp(self, c, q):
    """The belt's clasp: a plain plate with a pressed field, and no maker's mark."""
    x, y, z, on = paint_case(self, c, q)
    d = box(x, y, (0.0195, 0.0185), 0.004)
    c.lift(on * ease(d, 0.0006, -0.0006), -0.0012)
    c.tone *= 1 - 0.45 * on * np.clip(1 - np.abs(d) / 0.0010, 0, 1)


def paint_pack(self, c, q):
    if q.stuff == STUFF["canvas"]:
        # The light class carries a soft bag.
        paint_pouch(self, c, q)
        faded(c, 1.0, 1207)
        return
    x, y, z, on = paint_case(self, c, q)
    tall = q.told[2][1]
    # The dust that the grating has drawn in lies on its bars and round it, and below it has run down.
    grate = on * ease(np.abs(x), 0.080, 0.060) * ease(np.abs(y - 0.17 * tall), 0.20 * tall, 0.12 * tall)
    c.tone *= 1 - 0.42 * grate * np.clip(-c.bend, 0, 1) - 0.10 * grate
    c.wear += 0.30 * grate * many(c.p, 0.014, 1201, 3)


def paint_pane(at, half, tone):
    """A box with one pane in it, dull and unlit: it shows something only to the one who bends over it."""
    def painting(self, c, q):
        x, y, z, on = paint_case(self, c, q)
        d = box(x - at[0], y - at[1], half, 0.0015)
        dust = many(c.p, 0.012, 1211, 3)
        # Where it is steel its other colour is glass.
        pane = coat_paint.glass(c, d, on, tone)
        c.tone *= 1 + pane * (0.45 * (dust - 0.4) + 0.35 * ease(d, -0.006, 0.0))
        c.wear = c.wear * (1 - pane) + pane * (0.55 + 0.6 * dust)
        c.tone *= 1 - 0.50 * on * np.clip(1 - np.abs(d - 0.0010) / 0.0014, 0, 1)
    return painting


def paint_turned(self, c, q):
    """What is made on a lathe or drawn: the wear goes round it, and its shoulder is where it is set down."""
    u, v, e, _ = sheet_places(c, q)
    painted_sheet(self, c, np.maximum(e, 0.0), seed_of(q), 1.0)
    scratched(c, u - u.min(), v - v.min(), np.ptp(u), np.ptp(v), 16, seed_of(q))
    if q.name == "bottle":
        long = q.told["long"]
        for at in (0.24 * long, 0.76 * long):
            c.wear += 0.55 * ease(np.abs(v - at), 0.016, 0.009) * ease(many(c.p, 0.008, 1223, 3), 0.42, 0.62)
        c.wear += 0.5 * ease(v, 0.86 * long, 0.92 * long) * many(c.p, 0.012, 1225, 3)
    c.weather(self.floor)


def paint_ribbed(self, c, q):
    """Rubber: chalky outside, and with dirt between its rings."""
    c.tone *= 0.85 + 0.35 * many(c.p, 0.040, 1231, 3)
    if c.bend is not None:
        c.wear += 0.30 * np.clip(c.bend, 0, 1) * many(c.p, 0.020, 1233, 3)
        c.tone *= 1 - 0.35 * np.clip(-c.bend, 0, 1)
    c.wear += 0.30 * ease(many(c.p, 0.030, 1235, 4), 0.55, 0.75)
    c.weather(self.floor)


# ---- the head
def paint_helmet(self, c, q):
    """The shell: pale over the crown, with a dirty band where hands take hold of its edge."""
    paint_plate(self, c, q)
    u, v = c.uv.T
    crown = ease(c.n[:, 2], 0.35, 0.95)
    c.wear += 0.16 * crown * many(c.p, 0.045, 1241, 4) * 1.6
    low = q.told["long"] - v if self.shell_low_last(q) else v
    c.tone *= 1 - 0.20 * ease(low, 0.040, 0.012) * many(c.p, 0.030, 1243, 3) * 1.4
    c.wear += 0.45 * ease(low, 0.010, 0.002) * ease(many(c.p, 0.014, 1245, 3), 0.42, 0.62)


def paint_goggle_frame(self, c, q):
    paint_ribbed(self, c, q)
    c.wear += 0.22 * ease(c.n[:, 1], -0.2, -0.9) * many(c.p, 0.010, 1251, 3)


def paint_goggle_glass(self, c, q):
    """One dark pane with dust along its frame, where no thumb comes, and with sand's fine scratches: what is left of its shine is the sky's."""
    u, v, e, face = sheet_places(c, q)
    grit = ease(many(np.stack([u + 0.5 * v, v], 1), (0.030, 0.0011), 1261, 2), 0.70, 0.86) + 0.8 * ease(many(np.stack([u - 0.8 * v, v * 0.6 + u * 0.2], 1), (0.0010, 0.022), 1263, 2), 0.74, 0.88)
    dust = ease(e, 0.011, 0.001) * many(c.p, 0.009, 1265, 3)
    c.other[:] = 1
    c.tone *= np.clip(0.50 + 0.14 * (many(np.stack([u, v], 1), (0.05, 0.014), 1267, 3) - 0.5) + 0.46 * dust + 0.14 * grit, 0.15, 1.05)
    c.wear += 0.9 * ease(grit, 0.35, 0.9) + 1.1 * ease(dust, 0.30, 0.65)
    c.weather(self.floor)


def paint_neck_cloth(self, c, q):
    """Knitted: columns of stitches that one sees at arm's length, damp and dark before the mouth, and pale on its folds."""
    u, v = c.uv.T
    c.lift(np.abs(np.sin(u * np.pi / 0.0050)) * (0.6 + 0.4 * np.abs(np.sin(v * np.pi / 0.0040))), 0.0007)
    c.tone *= 0.80 + 0.40 * many(c.p, 0.035, 1271, 3)
    pushed(c, np.stack([v, u], 1), ((0.017, 0.080), 1273), 0.0024, 1.0, 0.24, 0.16)
    folds(c, 1.6)
    d = np.linalg.norm((c.p - self.eye - np.array([0, -0.10, -0.068])) / np.array([0.034, 0.05, 0.022]), axis=1)
    c.tone *= 1 - 0.22 * ease(d, 1.3, 0.4)
    top = ease(v, 0.010, 0.007)
    c.lift(top, 0.0012)
    stitched(c, v, u, 0.0050)
    c.wear += 0.40 * many(c.p, 0.022, 1275, 4) ** 2 + 0.35 * ease(v, 0.0035, 0.0) * many(c.p, 0.010, 1277, 3)
    c.weather(self.floor)
    c.rain *= 0.7


def paint_collar(self, c, q):
    u, v = c.uv.T
    long = q.told["long"]
    c.tone *= 0.84 + 0.32 * many(c.p, 0.045, 1281, 3)
    stitched(c, np.minimum(v, long - v), u, 0.0060, 0.0110)
    rubbed(c, np.minimum(v, long - v), 0.006, 0.8)
    pushed(c, np.stack([v, u], 1), ((0.018, 0.070), 1283), 0.0022)
    folds(c, 1.2)
    c.weather(self.floor)


# ---- cloth and straps
def cloth_worn(self, c, seed):
    """What all the filled cloth has: clouds where it has been washed and where it has not, grease, and pilled places as pale grains."""
    c.tone *= 0.82 + 0.36 * many(c.p, 0.090, seed, 4)
    c.wear += 0.20 * ease(many(c.p, 0.050, seed + 3, 4), 0.50, 0.78) + 0.30 * ease(many(c.p, 0.0060, seed + 5, 3), 0.62, 0.82) * ease(many(c.p, 0.050, seed + 7, 3), 0.48, 0.70)
    c.tone *= 1 - 0.20 * ease(many(c.p, 0.060, seed + 9, 4), 0.60, 0.74)
    folds(c, 1.4)


def faded(c, on, seed):
    """Sun and washing have taken the colour where the cloth faces up and out: over the shoulders and on the thighs, in broad clouds."""
    c.wear += 0.72 * on * ease(c.n[:, 2], -0.35, 0.55) * (0.45 + 0.55 * ease(many(c.p, 0.060, seed, 4), 0.36, 0.62))


def quilted(self, c, along, on):
    """The seams of the channels that the filling lies in, as armour.py has them: dark, with stitches, and the filling swells pale between them."""
    d = (along % self.CHANNEL) - self.CHANNEL / 2
    c.tone *= 1 - on * (0.42 * np.exp(-(d / 0.0032) ** 2) + 0.16 * np.exp(-(d / 0.011) ** 2))
    c.wear += 0.16 * on * ease(np.abs(d), 0.012, self.CHANNEL / 2) * many(c.p, 0.024, 1291, 3) * 1.6


def taped(self, c, across, along):
    """A tight suit's long seam, shut with a tape that is pressed on: its edges have let go in places and hold dirt, and it has been mended with more of it."""
    if not self.taped:
        return
    half = 0.0125 + 0.0035 * ease(np.sin(along / 0.083 + 2.0 * np.sin(along / 0.19)), 0.80, 0.86)
    e = half - np.abs(across) + 0.0012 * (many(np.stack([along, across * 0], 1), 0.012, 1601, 3) - 0.5)
    on = ease(e, 0.0, 0.0008)
    c.other = np.maximum(c.other * (1 - on), 0.80 * on * (1 - 0.5 * ease(many(c.p, 0.016, 1603, 3), 0.56, 0.72)))
    c.lift(on, 0.0008)
    c.tone *= 1 - 0.35 * np.clip(1 - np.abs(e + 0.0010) / 0.0018, 0, 1)
    c.tone *= 1 + 0.25 * on * (many(c.p, 0.030, 1605, 3) - 0.5)


def paint_padded_coat(self, c, q):
    """Quilted in rings. It breaks at the inside of the elbow, under the arm and over the belt, and at the elbow and the shoulder a tougher cloth lies on it."""
    far, r, turn, elbow, hand, side = coat_paint.sleeve(self, c)
    arm, t = ease(c.v["arm"], 0.48, 0.52), far - elbow
    out = turn * 0.052
    piece = np.maximum(np.abs(out) - 0.044, np.abs(t - 0.030) - 0.120)
    on = arm * ease(piece, 0.0006, -0.0006)
    c.lift(on, 0.0012)
    c.tone *= 1 - 0.20 * on
    stitched(c, np.where(arm > 0.5, -piece, 1), far, 0.0045, 0.0085)
    quilted(self, c, far, arm * ease(np.abs(t), 0.075, 0.090) * (1 - on))
    quilted(self, c, c.p[:, 2] - self.cut.belt, (1 - arm) * ease(self.cut.neck - c.p[:, 2], 0.03, 0.06))
    inner = ease(np.abs(turn), 0.9, 2.2)
    pushed(c, np.stack([t + 0.35 * np.abs(out), out], 1), ((0.019, 0.075), 1301), 0.0048, arm * np.exp(-(t / 0.080) ** 2) * (0.35 + 0.65 * inner), 0.46, 0.34)
    pushed(c, np.stack([turn * 0.06, c.v["armhole"]], 1), ((0.019, 0.085), 1303), 0.0040, np.exp(-((np.abs(c.v["armhole"]) - 0.010) / 0.050) ** 2), 0.40, 0.26)
    round_ = np.arctan2(c.p[:, 1] - self.cut.trunk.middle(c.p[:, 2]), c.p[:, 0]) * 0.165
    up = c.p[:, 2] - self.cut.belt
    pushed(c, np.stack([up, round_], 1), ((0.026, 0.110), 1305), 0.0042, (1 - arm) * ease(up, 0.22, 0.03), 0.40, 0.28)
    taped(self, c, np.where(arm > 0.5, out, 9), far)
    cloth_worn(self, c, 1311)
    c.wear += 0.55 * on * np.exp(-(t / 0.045) ** 2) * many(c.p, 0.020, 1315, 3) * 1.5
    faded(c, ease(c.p[:, 2], self.cut.neck - 0.16, self.cut.neck - 0.02), 1317)
    c.weather(self.floor)


def paint_padded_trousers(self, c, q):
    """Its seat and the inside of the thighs are of a tougher cloth, that is sewn on; folds go out from the crotch and lie in a heap behind the knee."""
    J, hip = self.J, self.J["thigh_l"][2]
    for s, x in (("l", 1), ("r", -1)):
        far, r, out = self.P.limb(c.p, [J[f"thigh_{s}"], J[f"calf_{s}"], J[f"foot_{s}"]])
        on = ease(c.p[:, 0] * x, -0.001, 0.001)
        a = np.arctan2(-out[:, 1], out[:, 0] * x)              # nought outside, a quarter turn in front
        t = far - np.linalg.norm(J[f"thigh_{s}"] - J[f"calf_{s}"])
        behind = ease(np.sin(a), 0.35, -0.55)
        round_ = a * 0.078
        c.seam(np.where(on > 0.5, round_ + 0.004, 1), far, on=on * (np.abs(a) < 0.5), wide=0.009, high=0.0011)
        pushed(c, np.stack([t + 0.25 * np.abs(round_ + 0.12), round_], 1), ((0.022, 0.095), 1321), 0.0062, on * np.exp(-((t - 0.005) / 0.085) ** 2) * (0.30 + 0.70 * behind), 0.50, 0.34)
        # Under the seat, and slanting out from the crotch over the thigh.
        pushed(c, np.stack([far + 0.75 * c.p[:, 0] * x, round_], 1), ((0.030, 0.120), 1323), 0.0056, on * np.exp(-((far - 0.095) / 0.090) ** 2) * (0.45 + 0.55 * ease(np.cos(a), 0.4, -0.6)), 0.46, 0.30)
        quilted(self, c, far, on * ease(np.abs(t), 0.075, 0.090) * ease(far, 0.10, 0.14))
        taped(self, c, np.where(on > 0.5, round_ - 0.045, 9), far)
        knee = np.maximum(np.abs(a - np.pi / 2) * 0.070 - 0.066, np.abs(t - 0.010) - 0.105)
        tough = on * ease(knee, 0.0006, -0.0006)
        c.lift(tough, 0.0012)
        c.tone *= 1 - 0.18 * tough
        stitched(c, np.where(on > 0.5, -knee, 1), far, 0.0045, 0.0085)
    seat = np.maximum(np.abs(c.p[:, 0]) - 0.105 - 0.3 * np.maximum(hip - 0.02 - c.p[:, 2], 0), np.abs(c.p[:, 2] - hip + 0.045) - 0.115)
    back = ease(c.n[:, 1], 0.05, 0.25)
    on = back * ease(seat, 0.0006, -0.0006)
    c.lift(on, 0.0011)
    c.tone *= 1 - 0.17 * on
    stitched(c, np.where(back > 0.5, -seat, 1), c.p[:, 0] + c.p[:, 2], 0.0045, 0.0085)
    c.wear += 0.40 * on * ease(many(c.p, 0.045, 1331, 4), 0.42, 0.66)
    self.cloth_patched(c)
    cloth_worn(self, c, 1335)
    faded(c, ease(-c.n[:, 1], 0.1, 0.8) * ease(c.p[:, 2], self.J["calf_l"][2] + 0.02, self.J["calf_l"][2] + 0.12), 1337)
    dusty(self, c, 0.75, 0.34)
    c.weather(self.floor)
    muddy(c, np.maximum(c.p[:, 2] - self.floor, 0), 0.42, 1.5)


def paint_webbing(self, c, q):
    """Woven, frayed along its edges, and shiny with dirt where it is pulled."""
    lo, hi = edges_uv(q)
    u, v = (c.uv - lo).T
    wide = hi[0] - lo[0]
    webbing(self, c, u, v, wide)
    e = np.minimum(u, wide - u)
    stitched(c, e, v, 0.0040)
    c.tone *= 0.82 + 0.34 * many(c.p, 0.035, 1341, 3)
    rubbed(c, e, 0.0034, 0.9)
    c.wear += 0.28 * ease(many(c.p, 0.020, 1343, 4), 0.52, 0.76)
    if q.slot == "LegGuards" or "holster" in q.name:
        dusty(self, c, 0.7, 0.40)


def paint_pouch(self, c, q):
    """Canvas over a stiff board: its corners have gone pale, its lid is dark from hands, and it bulges."""
    x, y, z, size, on = told_box(c, q)
    hx, hy, hz = size / 2
    e = np.minimum(hx - np.abs(x), hy - np.abs(y))
    side = np.where(on > 0.5, 1, np.abs(np.abs(z) - hz * 0.5))
    stitched(c, np.where(on > 0.5, e, 1), x + y, 0.0070, 0.0110)
    c.tone *= 0.80 + 0.40 * many(c.p, 0.050, seed_of(q), 4)
    pushed(c, np.stack([y, x + z], 1), ((0.021, 0.065), 1351), 0.0022, 0.6, 0.16, 0.14)
    folds(c, 1.6)
    rubbed(c, np.where(on > 0.5, np.maximum(e, 0), side), 0.0065, 1.0)
    scuffed(c, np.where(on > 0.5, np.maximum(e, 0), 1), 0.020, 0.7)
    lid = on * ease(np.hypot(x, y - 0.06 * hy) / hx, 0.9, 0.3)
    c.tone *= 1 - 0.20 * lid * many(c.p, 0.020, 1353, 3) * 1.4
    c.wear += 0.18 * ease(many(c.p, 0.035, 1355, 4), 0.50, 0.75)
    if q.p[:, 2].mean() < self.cut.belt:
        dusty(self, c, 0.6, 0.55)
    c.weather(self.floor)


def paint_sheath(self, c, q):
    """The holster: leather over a board, polished by the hand that goes there."""
    x, y, z, size, on = told_box(c, q)
    e = np.maximum(np.minimum(size[0] / 2 - np.abs(x), size[1] / 2 - np.abs(y)), 0)
    stitched(c, np.where(on > 0.5, e, 1), x + y, 0.0060)
    rubbed(c, np.where(on > 0.5, e, 1), 0.0050, 1.1)
    if c.bend is not None:
        c.wear += 0.5 * np.clip(c.bend, 0, 1) * many(c.p, 0.012, 1361, 3)
    hunter_paint.hide(self, c, 1.1)
    c.weather(self.floor)


# ---- what only the light and the heavy class have
def paint_carrier(self, c, q):
    """Dark canvas over a stiff board: the filling lies in three fields, the rim is bound and frayed, the shoulders have gone pale, and the sling has polished two lines over it."""
    u, v, e, face = sheet_places(c, q)
    c.tone *= 0.78 + 0.42 * many(c.p, 0.060, seed_of(q), 4)
    fields = np.abs(np.abs(u) - 0.052)
    c.tone *= 1 - 0.45 * face * np.exp(-(fields / 0.0030) ** 2)
    stitched(c, np.where(face, np.abs(fields - 0.006) + 0.0045, 1), v, 0.0045, 0.0090)
    stitched(c, np.where(face, e, 1), u + v, 0.0090, 0.0100)
    pushed(c, np.stack([v, u], 1), ((0.026, 0.090), 1401), 0.0030, 0.8, 0.26, 0.24)
    folds(c, 1.5)
    rubbed(c, np.where(face, np.maximum(e, 0), 0.002), 0.0075, 1.1)
    faded(c, ease(c.p[:, 2], self.cut.neck - 0.20, self.cut.neck - 0.03), 1403)
    under, line = slung(self, c.p)
    c.wear += face * (0.55 * line * ease(many(c.p, 0.018, 1405, 3), 0.30, 0.55) + 0.18 * under)
    c.tone *= 1 - 0.18 * under * face
    # The belly's edge of it hangs over the belt and takes dirt and grease from hands.
    c.tone *= 1 - 0.30 * ease(v / q.told["long"], 0.72, 1.0) * ease(many(c.p, 0.045, 1407, 4), 0.40, 0.62)
    c.wear += 0.34 * ease(many(c.p, 0.0070, 1409, 3), 0.60, 0.78) * ease(many(c.p, 0.050, 1411, 3), 0.46, 0.66)
    if q.name == "carrier front":
        patched_with(c, np.where(face, u - 0.092, 9), v - 0.62 * q.told["long"], (0.036, 0.044))
    c.weather(self.floor)


def paint_pad(self, c, q):
    """Rubber over a filled pad: ribbed, grey with chalk and cracked where it is knelt and leaned on."""
    u, v, e, face = sheet_places(c, q)
    paint_ribbed(self, c, q)
    on = ease(np.hypot(2 * u / q.told["wide"] / 0.8, (v / q.told["long"] - 0.48) / 0.46), 1.1, 0.3) * face
    c.wear += 0.75 * on * ease(many(c.p, 0.022, 1421, 4), 0.34, 0.60)
    crack = ease(np.abs(many(c.p, 0.011, 1423, 3) - 0.5), 0.030, 0.008) * on * ease(many(c.p, 0.035, 1425, 3), 0.42, 0.60)
    c.lift(crack, -0.0005)
    c.tone *= 1 - 0.40 * crack
    if q.slot == "LegGuards":
        dusty(self, c, 0.6, 0.45)


# What the heavy suit's cheek is quilted with is the coat's own cloth, rubbed by stocks: so much paler than it is woven, and so much of it bare.
CHEEK = 1.20, 0.38


def paint_cheek_pad(self, c, q):
    """Quilted cloth, rubbed pale by stocks. The brow and the stock always shade it, so its ribs are told by the dirt in their seams and by the thread along them, and not by light alone."""
    u, v = c.uv.T
    pale, bare = CHEEK
    c.tone *= pale * (0.86 + 0.28 * many(c.p, 0.030, 1441, 3))
    c.wear += bare + 0.40 * many(c.p, 0.018, 1443, 4)
    half, seams = PAD_RIBS
    off = v[:, None] - np.array(seams)
    near = np.take_along_axis(off, np.abs(off).argmin(1)[:, None], 1)[:, 0]
    on = ease(np.abs(u), half + 0.002, half - 0.002)
    c.tone *= 1 - 0.65 * on * np.exp(-(near / 0.0025) ** 2)
    c.wear += 0.35 * on * np.exp(-((np.abs(near) - 0.0070) / 0.0025) ** 2) * many(c.p, 0.010, 1445, 3)
    stitched(c, np.where(on > 0.5, np.abs(near), 1), u, 0.0040)
    c.weather(self.floor)


def paint_tail(self, c, q):
    """Waxed cloth that is sat on: creased across, pale on its folds and splashed from below."""
    hunter_paint.waxed(self, c, 1.2)
    pushed(c, np.stack([c.p[:, 2] + 0.25 * c.p[:, 0], c.p[:, 0]], 1), ((0.034, 0.120), 1431), 0.0045, 1.0, 0.34, 0.30)
    folds(c, 1.5)
    low = np.maximum(c.p[:, 2] - q.p[:, 2].min(), 0)
    c.wear += 0.60 * ease(low, 0.012, 0.002) * many(c.p, 0.012, 1433, 3) + 0.30 * ease(many(c.p, 0.055, 1435, 4), 0.50, 0.70)
    c.weather(self.floor)
    muddy(c, low, 0.22, 1.5)


def paint_dark_pane(self, c, q):
    """Glass in the end of a lamp or before an eye: dusty and unlit."""
    u, v, e, _ = sheet_places(c, q)
    dust = many(c.p, 0.007, 1441, 3)
    c.other[:] = 1
    c.tone *= np.clip(0.42 + 0.30 * dust * ease(e, 0.008, 0.001) + 0.10 * dust, 0.15, 1.0)
    c.wear += 0.7 * ease(dust, 0.45, 0.75)
    c.weather(self.floor)


def paint_behind(self, c, q):
    """What is behind a face of plate: dull and dark. Where it shows under the strip on the right it goes on as the cheek's pad does, or it would be a black hole over it."""
    pale, bare = CHEEK
    shows = ease(c.p[:, 0], 0.004, -0.004) * ease(c.p[:, 2] - self.eye[2], -0.006, -0.012)
    c.tone *= 0.40 + (pale - 0.40) * shows
    c.wear += (bare + 0.2) * shows
    c.weather(self.floor)


def paint_fan(self, c, q):
    """A fan that draws in dust: brown in its hollows, and wiped where its rim is touched."""
    paint_turned(self, c, q)
    hollow = np.clip(-c.bend, 0, 1) if c.bend is not None else 0
    c.tone *= 1 - 0.35 * hollow
    c.wear += 0.35 * many(c.p, 0.020, 1451, 3) * (1 - hollow)


# The heavy helmet's cheek pad: how far to each side its ribs go, and how far down the seams between them are.
PAD_RIBS = 0.060, (0.026, 0.040, 0.054, 0.068, 0.082)
PLATES = ("breastplate", "backplate", "throat plate", "nape guard", "belly", "groin plate", "shoulder plate", "upper arm plate", "elbow cap", "forearm plate", "thigh plate", "shin plate", "knee cap", "instep plate", "brow plate", "crest", "cheek plate", "jaw", "cheek strip", "chin strip",
          "brow", "keel", "face plate", "slit frame", "patch plate", "rail", "shoulder lame", "thigh side", "shin side", "hip plate")
STRAPS = ("side strap", "shoulder strap", "shoulder band", "arm band", "wrist strap", "thigh strap", "shin strap", "holster strap", "holster hanger", "bottle band", "goggle strap", "chin strap", "nape strap", "boot strap", "elbow strap", "knee strap")
PAINTS = {
    **dict.fromkeys(PLATES, paint_plate), **dict.fromkeys(STRAPS, paint_webbing), **dict.fromkeys(("strap latch", "ear cover", "ear cup", "sidearm", "strap clip", "lamp clamp", "aerial foot", "frame bar", "pack duct"), paint_case),
    **dict.fromkeys(("bottle", "cuff ring", "hose coupling", "lamp", "filter", "motor", "hinge", "lock ring"), paint_turned), **dict.fromkeys(("air hose", "filter hose", "antenna", "whip", "microphone", "microphone arm"), paint_ribbed), "coat": paint_padded_coat, "trousers": paint_padded_trousers, "collar": paint_collar, "neck cloth": paint_neck_cloth,
    "helmet": paint_helmet, "goggles": paint_goggle_frame, "goggle glass": paint_goggle_glass, "pack": paint_pack, "clasp": paint_clasp, "pack pad": paint_pouch, "pouch": paint_pouch, "holster": paint_sheath,
    **dict.fromkeys(("carrier front", "carrier back"), paint_carrier), **dict.fromkeys(("elbow pad", "knee pad"), paint_pad), "cheek pad": paint_cheek_pad, **dict.fromkeys(("lens", "pane"), paint_dark_pane), "skirt tail": paint_tail, "face": paint_behind, "fan": paint_fan, "thigh pocket": paint_pouch,
    "instrument": paint_pane((-0.020, 0.006), (0.028, 0.015), 0.42), "screen": paint_pane((0.0, 0.012), (0.020, 0.026), 0.42),
}
# What is of blue-grey sheet, whatever it was made as: it came from somewhere else, or it is what glass sits in.
OF_SHEET = ("bottle", "goggle glass", "lens", "pane")


class Painted:
    """How a combat suit is painted. What has been mended on it is told by the part's name and its side: 1 for the left, -1 for the right and 0 for the middle."""
    mended = {}
    battered = {}           # how much more some plates have been through, by the name; that of all others is told without a name
    taped = False           # whether its long seams are held shut by tape of the blue-grey cloth
    patches = ()            # sewn on the trousers: the leg, how far down it, how far round it and how large

    def painted_over(self):
        """Each part gets what is painted on it, and what came from another suit gets that suit's stuff."""
        for q in self.pieces:
            if q.name in PAINTS:
                paint = PAINTS[q.name]
                q.paint = lambda c, q, paint=paint: self.on_canvas(paint, c, q)
            if q.name in OF_SHEET or (self.mended_there(q) or ("",))[0] == "swapped":
                q.stuff = STUFF["steel"]

    def on_canvas(self, paint, c, q):
        c.steel = q.stuff == STUFF["steel"]
        paint(self, c, q)
        if q.slot == "Boots" and q.name not in PLATES:
            muddy(c, np.maximum(c.p[:, 2] - self.floor, 0), 0.34, 1.7)

    def mended_there(self, q):
        x = q.p[:, 0].mean()
        return self.mended.get((q.name, 0 if abs(x) < 0.02 else int(np.sign(x))))

    def shell_low_last(self, q):
        """Whether the helmet's sheet begins at its crown."""
        return bool(q.p[0, 2] > q.p[:, 2].mean())

    def cloth_patched(self, c):
        for s, down, turn, half in self.patches:
            far, r, out = self.P.limb(c.p, [self.J[f"{b}_{s}"] for b in ("thigh", "calf", "foot")])
            x = 1 if s == "l" else -1
            a = np.arctan2(-out[:, 1], out[:, 0] * x) - np.radians(turn)
            near = c.p[:, 0] * x > 0
            patched_with(c, np.where(near, ((a + np.pi) % (2 * np.pi) - np.pi) * 0.080, 9), far - down, half)
