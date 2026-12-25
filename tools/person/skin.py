"""The pictures of a person: skin for the head and the hands in one, hair in another, and the eye.

  blender -b --offline-mode --factory-startup --python-exit-code 7 -P skin.py -- people.json <who> <folder of make_person.py> <system assets> <out folder>

The skin's grain and its unevenness are MPFB's own two pictures, of middle age and of old, with the light that was in them taken out. What the
weather and the years do is painted over that by place on the head: brows, stubble, lines, spots, blood near the surface, the hair's roots. All
colours are light, not screen values, and stand against measured skin: the lighter skin of the colour checker card is 0.54, 0.31, 0.22 of the light, the darker 0.17,
0.08, 0.06, and one who has worked out of doors for thirty years lies between them.
"""
import bpy, json, math, os, sys
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.append(os.path.join(HERE, ".."))
import hair as hairs  # noqa: E402
import paint  # noqa: E402
from paint import smooth, chance3  # noqa: E402
from tool_paths import allowed  # noqa: E402

A = sys.argv[sys.argv.index("--") + 1:]
WHO, MADE, ASSETS, OUT = A[1], allowed(A[2]), allowed(A[3]), allowed(A[4])
SPEC = json.load(open(allowed(A[0])))[WHO]
LOOK = SPEC["look"]
# Each is drawn one at a time, over a picture of four million points: many more than a face has are a slip of the hand in the file.
LIP_LINES, BROW_HAIRS = int(LOOK["lip lines"]), int(LOOK["brow"]["hairs"])
if not (0 <= LIP_LINES <= 100 and 0 <= BROW_HAIRS <= 5000):
    sys.exit(f"{WHO} has {LIP_LINES} lines on the lips and {BROW_HAIRS} hairs in a brow; at most 100 and 5000 are drawn")
PACKED = json.load(open(os.path.join(HERE, "packing.json")))
SIZE = 2048
bpy.ops.wm.open_mainfile(filepath=allowed(MADE, WHO + ".blend"))
kept = np.load(allowed(MADE, WHO + "-scalp.npz"))
scalp = hairs.Scalp(kept["eye"], float(kept["back"]), SPEC["hair"])
rng = np.random.default_rng(LOOK["chance"])
head, hands = bpy.data.objects["HeadHigh"], bpy.data.objects["HandsHigh"]
bones = {b.name: np.array(b.head_local[:]) for b in bpy.data.objects["Armature"].data.bones}


# ---- the hair's own picture: strands drawn along the way the hair lies.
def strands(noise, way, steps, where):
    """The mean of chance along the way through each of these points, which makes chance into strands. Two points of the picture at a time."""
    n = noise.shape[0]
    flat, ways = noise.ravel(), way.reshape(-1, 2) * 2
    y0, x0 = np.nonzero(where)
    x0, y0 = x0.astype(np.float32), y0.astype(np.float32)
    total, weight = noise[where].copy(), 1.0
    for sign in (1, -1):
        x, y, at = x0.copy(), y0.copy(), y0.astype(np.int64) * n + x0.astype(np.int64)
        for i in range(steps // 2):
            v = ways[at]
            x += sign * v[:, 0]
            y += sign * v[:, 1]
            np.clip(x, 0, n - 1, x)
            np.clip(y, 0, n - 1, y)
            at = y.astype(np.int64) * n + x.astype(np.int64)
            w = 0.5 + 0.5 * math.cos(math.pi * (i + 1) / (steps // 2 + 1))
            total += w * flat[at]
            weight += w
    out = np.zeros_like(noise)
    out[where] = total / weight
    return out


def spread(x, on):
    """The same with a mean of 0 and a spread of 1."""
    return (x - x[on].mean()) / x[on].std()


def hair_pictures():
    n = hairs.HIGH
    d, on = scalp.places()
    v = scalp.flow(d)
    p = scalp.middle + d * 0.1
    a, b = scalp.uv(p), scalp.uv(p + v * 0.001)
    way = (b - a) * [hairs.WIDE, -hairs.HIGH]
    way = (way / np.maximum(np.linalg.norm(way, axis=-1, keepdims=True), 1e-9)).astype(np.float32)
    r = np.random.default_rng(3)
    long = 56 if SPEC["hair"]["kind"] == "tied" else 26
    hairy = on & (scalp.within(p) > -0.012)
    # Twice along the same way: once leaves beads on the strands.
    def drawn(noise, steps):
        return spread(strands(strands(noise.astype(np.float32), way, steps, hairy), way, max(steps // 2, 6), hairy), hairy)
    fine = drawn(r.standard_normal((n, n)), long)
    lock = drawn(paint.blur(r.standard_normal((n, n)), 3), long + 10)
    broad = drawn(paint.blur(r.standard_normal((n, n)), 16), long * 2)
    # The back of each lock is lit and what lies between is not.
    a_, b_, c_ = LOOK["relief"]
    high = np.clip(0.5 + a_ * fine + b_ * lock + c_ * broad, 0, 1)
    side, up, _ = scalp.angles(p)
    temple = smooth(35, 65, np.abs(side)) * smooth(45, 20, up) * smooth(150, 100, np.abs(side))
    share = LOOK["grey"][0] + (LOOK["grey"][1] - LOOK["grey"][0]) * temple + LOOK["grey"][2] * np.exp(-((np.abs(side) - 24) / 22) ** 2) * smooth(75, 50, up)
    white = drawn(r.standard_normal((n, n)), long + 8)
    # So many of the strands are grey as the share says.
    levels = np.quantile(white[hairy], np.linspace(0, 1, 201))
    rank = np.interp(white, levels, np.linspace(0, 1, 201))
    grey = 0.9 * smooth(1 - share - 0.05, 1 - share + 0.05, rank)
    tone = np.array(LOOK["hair"])[None, None] * np.exp(0.10 * broad)[..., None] * (1 + 0.05 * lock[..., None] * np.array([1.0, 0.9, 0.75]))
    pale = np.array([0.205, 0.196, 0.184])
    colour = (tone * (1 - grey[..., None]) + pale * grey[..., None]) * (0.45 + 0.95 * high)[..., None]
    inside = scalp.within(p)
    # Strand by strand it ends at the hairline, and is thinner over the crown and behind the temples.
    rough = 0.55 * fine + 0.45 * lock
    crown = np.exp(-((np.arccos(np.clip(d @ (np.array([0, 0.5, 0.86]) / np.linalg.norm([0, 0.5, 0.86])), -1, 1))) / 0.36) ** 2)
    front = smooth(0.045, 0.012, inside) * smooth(75, 40, np.abs(side))
    thin = LOOK["thin"][0] * crown + LOOK["thin"][1] * front
    alpha = smooth(-0.15, 0.55, (inside - LOOK["shell from"]) / 0.014 + 0.6 * rough - 0.2) * smooth(-0.6, 0.35, rough + 1.9 - 2.6 * thin)
    alpha[~hairy] = 0
    wide = np.zeros((n, hairs.WIDE, 4), np.float32)
    form = np.zeros((n, hairs.WIDE, 3), np.float32)
    wide[:, :n, :3], wide[:, :n, 3] = colour, alpha
    form[:, :n, 0], form[:, :n, 1], form[:, :n, 2] = 0.5 + way[..., 0] / 2, 0.5 - way[..., 1] / 2, high

    def strip(area, count, go):
        """Strands drawn one by one in a strip."""
        x0, y0, w, h = area
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        c, al, dr, hh = np.zeros((h, w, 3), np.float32) + np.array(LOOK["hair"]) * 0.6, np.zeros((h, w), np.float32), np.zeros((h, w, 2), np.float32) + 0.5, np.full((h, w), 0.4, np.float32)
        for _ in range(count):
            line, half, tone_ = go(r)
            lo, hi = line.min(0) - 3, line.max(0) + 3
            sx = slice(max(int(lo[0]), 0), min(int(hi[0]) + 1, w))
            sy = slice(max(int(lo[1]), 0), min(int(hi[1]) + 1, h))
            if sx.stop <= sx.start or sy.stop <= sy.start:
                continue
            q = np.stack([xx[sy, sx].ravel(), yy[sy, sx].ravel()], 1)
            dist, t = paint.to_line(q, line)
            # Fine where it begins, and fine where it ends.
            m = np.clip(half * (1 - 0.75 * t ** 2) * (0.35 + 0.65 * smooth(0, 0.22, t)) + 0.5 - dist, 0, 1).reshape(sy.stop - sy.start, -1) * (0.4 + 0.6 * smooth(0, 0.15, t)).reshape(sy.stop - sy.start, -1)
            t = t.reshape(m.shape)
            g = line[-1] - line[0]
            g = g / np.linalg.norm(g)
            c[sy, sx] = c[sy, sx] * (1 - m[..., None]) + np.array(tone_) * m[..., None]
            dr[sy, sx] = np.where(m[..., None] > 0.3, [0.5 + g[0] / 2, 0.5 - g[1] / 2], dr[sy, sx])
            hh[sy, sx] = hh[sy, sx] * (1 - m) + r.uniform(0.35, 0.85) * m
            al[sy, sx] = np.maximum(al[sy, sx], m)
        wide[y0:y0 + h, x0:x0 + w] = np.concatenate([c, al[..., None]], -1)
        form[y0:y0 + h, x0:x0 + w] = np.concatenate([dr, hh[..., None]], -1)

    def tone_of(r, share):
        return (pale if r.random() < share else np.array(LOOK["hair"]) * r.uniform(0.7, 1.4)) * r.uniform(0.85, 1.15)

    def in_lock(r):
        w, h = hairs.LOCKS[2:]
        each = w / hairs.STRIPS
        k = r.integers(0, hairs.STRIPS)
        middle, x = (k + 0.5) * each, np.clip(r.normal(0, 0.23), -0.46, 0.46) * each
        begins, ends = r.uniform(0, 0.16) ** 1.0, r.uniform(0.55, 1.0)
        t = np.linspace(begins, ends, 6)
        bow = r.normal(0, 0.05) * each
        close = 1 - 0.35 * t
        return np.stack([middle + x * close + bow * np.sin(3.2 * t + r.uniform(0, 3)), 4 + t * (h - 8)], 1), r.uniform(0.55, 1.0), tone_of(r, LOOK["grey"][0] * 1.2)

    def wound(r):
        w, h = hairs.COIL[2:]
        y = r.uniform(-90, h + 20)
        x = r.uniform(-240, w - 60)
        t = np.linspace(0, 1, 6)
        # Two strands laid round each other, with the dark between them.
        lay = 0.55 + 0.45 * abs(math.sin(math.pi * (y - 0.16 * x) / 62))
        return np.stack([x + 330 * t, y + 330 * 0.16 * t + 3 * np.sin(4 * t)], 1), r.uniform(1.0, 1.7), tone_of(r, LOOK["grey"][0]) * (0.45 + 0.75 * lay)

    def lash(r):
        w, h = hairs.LASH[2:]
        x = r.uniform(12, w - 48)
        t = np.linspace(0, r.uniform(0.6, 1), 5)
        lean = 52 * (x / w - 0.35)
        return np.stack([x + lean * t * (1 + t) + r.normal(0, 4) * t, h - 2 - t * (h - 8)], 1), 2.2, np.array([0.03, 0.024, 0.02])

    strip(hairs.LOCKS, LOOK["strands"] * hairs.STRIPS, in_lock)
    if SPEC["hair"]["kind"] == "tied":
        x0, y0, w, h = hairs.COIL
        strip(hairs.COIL, 5200, wound)
        wide[y0:y0 + h, x0:x0 + w, 3] = 1
    strip(hairs.LASH, LOOK["lashes"], lash)
    # Where nothing is, the colour of the nearest hair: else a pale rim is seen where the smaller pictures mix.
    a = wide[..., 3:]
    mean = paint.blur(wide[..., :3] * a, 12) / np.maximum(paint.blur(a, 12), 1e-3)
    wide[..., :3] = np.where(a > 0.02, wide[..., :3], np.where(paint.blur(a, 12) > 0.002, mean, np.array(LOOK["hair"])))
    paint.write(wide[::-1], os.path.join(OUT, f"{WHO}_hair.webp"), quality=88)
    paint.write(paint.half(form)[::-1], os.path.join(OUT, f"{WHO}_hair_form.webp"), light=False, quality=92)
    return wide, high, fine, lock


wide, high, fine, lock = hair_pictures()

# ---- the skin.
laid = paint.Laid(SIZE)


def unpack(boxes):
    def back(uv):
        at = uv.mean(0)
        for (x0, y0, x1, y1), (u, v), size in boxes:
            if u - 1e-3 <= at[0] <= u + (x1 - x0) * size + 1e-3 and v - 1e-3 <= at[1] <= v + (y1 - y0) * size + 1e-3:
                return (uv - [u, v]) / size + [x0, y0]
        raise RuntimeError(f"nothing is packed at {at}")
    return back


def group(o, name):
    g = o.vertex_groups.get(name)
    return np.array([next((q.weight for q in v.groups if g and q.group == g.index), 0.0) for v in o.data.vertices], np.float32)


def hollow(o, reach, rays=48):
    """How much of the sky each point of a form sees, with the eyes in their places."""
    verts, polys = [v.co for v in o.data.vertices], [p.vertices[:] for p in o.data.polygons]
    tree = BVHTree.FromPolygons(verts, polys)
    r = np.random.default_rng(1)
    d = r.standard_normal((rays, 3))
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    out = np.zeros(len(verts), np.float32)
    for i, v in enumerate(o.data.vertices):
        n = np.array(v.normal[:])
        way = d + n * 1.02
        way /= np.linalg.norm(way, axis=1, keepdims=True)
        start = v.co + v.normal * 0.0006
        out[i] = np.mean([1.0 if (h := tree.ray_cast(start, Vector(w), reach))[0] is None else (h[3] / reach) ** 1.5 for w in way])
    return out


for o, part, boxes in ((head, 1, PACKED["Head"]), (hands, 2, PACKED["Hands"])):
    laid.lay(o, part, {"lips": group(o, "lips"), "ears": group(o, "ears"), "nails": group(o, "fingernails"), "sky": hollow(o, 0.045 if part == 1 else 0.02)}, unpack(boxes))
P = laid.points()
W = laid.where
isHead = laid.part[W] == 1
get = lambda name: laid.carried[name][W]
N = laid.faces[W]


def sample(picture, uv):
    h, w = picture.shape[:2]
    x, y = np.clip(uv[:, 0] * w - 0.5, 0, w - 1.001), np.clip(uv[:, 1] * h - 0.5, 0, h - 1.001)
    i, j = x.astype(int), y.astype(int)
    f, g = (x - i)[:, None], (y - j)[:, None]
    return (picture[j, i] * (1 - f) + picture[j, i + 1] * f) * (1 - g) + (picture[j + 1, i] * (1 - f) + picture[j + 1, i + 1] * f) * g


def image(values):
    out = np.zeros((SIZE, SIZE) + values.shape[1:], np.float32)
    out[W] = values
    return out


young = sample(paint.read(os.path.join(ASSETS, "skins", SPEC["skin"]))[..., :3], laid.old[W])
aged = sample(paint.read(os.path.join(ASSETS, "skins", SPEC["skin"].replace("middleage_", "old_")))[..., :3], laid.old[W])
photo = young ** (1 - LOOK["old"]) * aged ** LOOK["old"]
near = image(np.ones(len(P), np.float32))


def soft(values, r):
    return (paint.blur(image(values), r) / np.maximum(paint.blur(near, r), 1e-3))[W] if values.ndim == 1 else np.stack([soft(values[:, k], r) for k in range(values.shape[1])], 1)


inside = np.where(isHead, scalp.within(P), -1)
# Where the photograph has its own cropped hair there is plain skin, and the hair is drawn again where this one has it.
light = photo @ np.array([0.3, 0.59, 0.11])
face = isHead & (inside < -0.02) & (P[:, 1] < kept["eye"][1] + 0.03)
sideways, upwards, _ = scalp.angles(P)
sideways = np.abs(sideways)
# Before the ears and behind them the photograph has its hair farther out than this one does.
furry = np.maximum(np.maximum(smooth(-0.052, -0.030, inside) * smooth(38, 55, sideways), smooth(-0.085, -0.055, inside) * smooth(58, 68, sideways)) * smooth(-14, -4, upwards), smooth(88, 100, sideways))
bald = np.where(isHead, np.maximum(np.maximum(smooth(-0.050, -0.024, inside), furry), smooth(0.62, 0.42, soft(light, 6) / np.median(light[face])) * smooth(kept["eye"][2] - 0.01, kept["eye"][2] + 0.02, P[:, 2])), 0)
grain = np.log(photo / np.maximum(soft(photo, 9), 1e-3))
wide_ = np.log(np.maximum(soft(photo, 9), 1e-3) / np.maximum(soft(photo, 90), 1e-3))
tones = np.zeros_like(photo)
keep = (1 - bald)[:, None]
tones += (np.where(isHead, 1.15, 0.55)[:, None] * grain + 0.55 * wide_) * keep
tones = np.clip(tones, -1.0, 0.6)

e = kept["eyes"]
eye_z, mm = float(kept["eye"][2]), 0.001
tree = BVHTree.FromPolygons([v.co for v in head.data.vertices], [p.vertices[:] for p in head.data.polygons])
lips = np.array([v.co[:] for v, w in zip(head.data.vertices, group(head, "lips")) if w > 0.5])
mouth = np.array([0, lips[:, 1].min(), (lips[:, 2].max() + lips[:, 2].min()) / 2])
corner = {s: lips[np.argmax(lips[:, 0] * s)] for s in (1, -1)}
middle = np.array([v.co[:] for v in head.data.vertices if abs(v.co.x) < 0.006 and mouth[2] < v.co.z < eye_z])
tip = middle[np.argmin(middle[:, 1])]
wing = {}
for s in (1, -1):
    c = np.array([v.co[:] for v in head.data.vertices if 0.010 < v.co.x * s < 0.024 and tip[2] - 0.012 < v.co.z < tip[2] + 0.012 and v.co.y < tip[1] + 0.028])
    wing[s] = c[np.argmax(c[:, 0] * s)]
chin = np.array([v.co[:] for v in head.data.vertices if abs(v.co.x) < 0.006 and mouth[2] - 0.055 < v.co.z < mouth[2] - 0.02])
chin = chin[np.argmin(chin[:, 1])]
brow_at = kept["brows"]
print("SKIN places: mouth", mouth.round(3), "nose", tip.round(3), "wings", wing[1].round(3), "chin", chin.round(3), "brows", brow_at.min(0).round(3), brow_at.max(0).round(3))


def on_skin(p):
    q = tree.find_nearest(Vector(p))
    return np.array(q[0][:])


def ball(c, r):
    return np.exp(-(((P - c) ** 2).sum(1)) / (r * r))


def shift(how, k):
    """Colours a place: the three parts of the light multiplied, as much as k says."""
    global tones
    tones += np.log(np.array(how))[None] * k[:, None]


BLOOD, TAN, PALE, BLUE = (1.02, 0.74, 0.72), (0.84, 0.72, 0.60), (1.10, 1.16, 1.20), (0.80, 0.84, 0.92)
ears = get("ears")
sky = get("sky")
broad = chance3(P, 0.030, 11, 3)
small = chance3(P, 0.006, 21, 2)
sun = np.clip(N[:, 2] * 0.75 + 0.35, 0, 1)
one = isHead.astype(np.float32)
flush = ball(tip, 0.017) * 0.9 + sum(ball(wing[s], 0.010) * 0.5 + ball(e[0 if s > 0 else 1] + np.array([s * 0.010, -0.004, -0.036]), 0.023) * 0.75 for s in (1, -1)) + ball(chin, 0.016) * 0.35
flush = (flush + 0.55 * smooth(0.2, 0.7, ears)) * one
shift(BLOOD, LOOK["blood"] * flush * (1 + 0.5 * np.clip(broad, -1.5, 1.5)))
sockets = sum(ball(e[i] + np.array([0, -0.010, 0.004]), 0.019) for i in (0, 1))
shift(TAN, LOOK["tan"] * one * sun * smooth(0.02, -0.03, inside) * (0.75 + 0.35 * broad) * (1 - 0.7 * np.clip(sockets, 0, 1)))
shift(PALE, 0.35 * one * np.clip(-N[:, 2], 0, 1) * smooth(chin[2] + 0.01, chin[2] - 0.03, P[:, 2]))
# Under the eyes the skin is thin, and blood that is tired is seen through it.
under = sum(ball(e[i] + np.array([(1 - 2 * i) * -0.003, -0.012, -0.015]), 0.011) for i in (0, 1))
shift((0.86, 0.76, 0.82), LOOK["tired"] * under)
shift((1.04, 0.95, 0.90), 0.5 * broad)
shift((0.97, 0.90, 0.86), 0.55 * small)
# Fine vessels on the nose's wings and the cheeks.
vein = np.exp(-(chance3(P, 0.0042, 31, 2) / 0.10) ** 2) * smooth(0.25, 0.9, flush) * smooth(0.0, 0.8, chance3(P, 0.012, 33) + 0.3)
shift((0.98, 0.66, 0.66), LOOK["veins"] * vein * one)

# Spots that the sun has made.
height = np.zeros(len(P), np.float32)       # millimetres out from the skin
picked = np.nonzero(isHead & (inside < 0.01) & (ears < 0.5))[0]
backs = np.nonzero(~isHead & (get("nails") < 0.1))[0]
for where, count, room in ((picked, LOOK["spots"], (0.0006, 0.0021)), (backs, LOOK["spots"] // 2, (0.0006, 0.0018))):
    for i in rng.choice(where, count):
        if rng.random() > 0.35 + 0.65 * sun[i]:
            continue
        r = rng.uniform(*room) * (1.6 if rng.random() < 0.08 else 1)
        k = near_ = paint.near_box(P, P[i][None], 2.5 * r)
        d = np.linalg.norm((P[k] - P[i]) * rng.uniform(0.8, 1.25, 3), axis=1) / r
        tones[k] += np.log(np.array([0.80, 0.66, 0.54])) * (rng.uniform(0.25, 0.85) * smooth(1.25, 0.7, d + 0.18 * small[k]))[:, None]


def line(points, wide, deep, red=0.5, ends=0.25, swell=0.35, wander=0.35):
    """A line that the years have drawn: a hollow with a little swell at each side, broken up and uneven."""
    pts = np.array([on_skin(q) for q in points])
    k = paint.near_box(P, pts, 6 * wide)
    d, t = paint.to_line(P[k], pts)
    d = np.abs(d + wander * wide * chance3(P[k], 0.0035, int(rng.integers(1e6)), 2))
    much = smooth(0, ends, t) * smooth(1, 1 - ends, t) * np.clip(0.8 + 0.35 * chance3(P[k], 0.008, int(rng.integers(1e6))), 0.2, 1.2)
    groove = np.exp(-(d / wide) ** 2) * much
    height[k] += (-deep * groove + deep * swell * np.exp(-((d - 2.1 * wide) / (1.2 * wide)) ** 2) * much) * 1000
    tones[k] += np.log(np.array([0.90, 0.72, 0.66])) * (red * groove)[:, None]


def arc(a, b, bow, n=9, out=(0, -1, 0)):
    a, b = np.array(a, float), np.array(b, float)
    t = np.linspace(0, 1, n)[:, None]
    return a + (b - a) * t + np.array(bow) * (4 * t * (1 - t))


Y = LOOK["years"]
bz = float(np.median(brow_at[:, 2]))
front = brow_at[:, 1].min()
for i, (up, half_, deep) in enumerate(LOOK["forehead"]):
    z = bz + up
    w1, w2 = half_ * rng.uniform(0.85, 1.1), half_ * rng.uniform(0.85, 1.1)
    x = np.linspace(-w1, w2, 13)
    zz = z + 0.0035 * np.cos(x / 0.013) * np.exp(-(x / 0.03) ** 2) - 0.0018 + 0.0007 * np.sin(x / 0.009 + rng.uniform(0, 6)) - 6.0 * (np.abs(x) - 0.03).clip(0) ** 2 * 1.5
    line(np.stack([x, np.full(13, front - 0.01), zz], 1), 0.0013, Y * deep, red=0.36, ends=0.25, wander=0.2)
for s in (1, -1):
    i = 0 if s > 0 else 1
    # Between the brows.
    x = s * (0.0085 if s > 0 else 0.0105)
    line(arc((x, front - 0.01, bz - 0.004), (x * 0.85, front - 0.01, bz + (0.013 if s > 0 else 0.010)), (s * 0.001, 0, 0)), 0.0010, Y * 0.00034, red=0.4, ends=0.4)
    outer = e[i] + np.array([s * 0.0165, -0.004, -0.0005])
    for turn, long in LOOK["crow"]:
        a = math.radians(turn + rng.uniform(-3, 3))
        start = outer + np.array([s * math.cos(a) * 0.0045, 0.001, math.sin(a) * 0.0045])
        end = outer + np.array([s * math.cos(a) * long, 0.012 + 0.2 * long, math.sin(a) * long * 0.9])
        line(arc(start, end, (0, 0, -0.0008 * np.sign(turn))), 0.00055, Y * 0.00030, red=0.42, ends=0.35)
    # Under the lid, and along the lower edge of the bag.
    line(arc(e[i] + np.array([-s * 0.010, -0.014, -0.0085]), e[i] + np.array([s * 0.014, -0.010, -0.0085]), (0, 0, -0.0040)), 0.0006, Y * 0.00026, red=0.4, ends=0.35)
    line(arc(e[i] + np.array([-s * 0.013, -0.014, -0.0105]), e[i] + np.array([s * 0.012, -0.012, -0.0165]), (0, 0, -0.0060)), 0.0009, Y * 0.00034, red=0.4, ends=0.3)
    for n in range(5):
        a = e[i] + np.array([s * rng.uniform(-0.008, 0.009), -0.013, -0.0115 - 0.0012 * n])
        line(arc(a, a + np.array([s * rng.uniform(0.005, 0.010), 0.002, rng.uniform(-0.003, 0.001)]), (0, 0, -0.0006)), 0.00035, Y * 0.00012, red=0.25, ends=0.45)
    # From the nose past the mouth, and down from its corner.
    c = corner[s]
    line(arc(wing[s] + np.array([s * 0.003, 0, 0.003]), c + np.array([s * 0.0095, 0.002, 0.001]), (s * 0.0042, 0, 0.001)), 0.0021, Y * 0.00050, red=0.30, ends=0.30)
    line(arc(c + np.array([s * 0.002, 0, -0.001]), c + np.array([s * 0.0045, 0.002, -0.017]), (s * 0.0014, 0, 0)), 0.0016, Y * 0.00034, red=0.28, ends=0.45)
    for n in range(LIP_LINES):
        x = s * rng.uniform(0.001, 0.017)
        z0 = lips[:, 2].max() + 0.0005 - 0.10 * abs(x)
        line(arc((x, mouth[1] - 0.004, z0), (x * 1.08, mouth[1] - 0.004, z0 + rng.uniform(0.004, 0.0085)), (0.0004, 0, 0), 5), 0.00035, Y * 0.00015, red=0.25, ends=0.45)
line(arc((-0.011, chin[1] - 0.01, (chin[2] + lips[:, 2].min()) / 2 + 0.003), (0.012, chin[1] - 0.01, (chin[2] + lips[:, 2].min()) / 2 + 0.002), (0, 0, 0.003)), 0.0014, Y * 0.00030, red=0.3)
for k in range(3):
    z = chin[2] - 0.028 - 0.015 * k
    line(np.array([[x, -0.05 + 6 * x * x, z + 1.2 * x * x] for x in np.linspace(-0.045, 0.045, 11)]), 0.0011, Y * 0.00036, red=0.4)

# The lips: a little more blood, dry, with their own fine folds.
lip = smooth(0.25, 0.9, soft(get("lips"), 2)) * one
shift((0.93, 0.68, 0.66), LOOK["lips"] * lip * (0.9 + 0.2 * small))
height += lip * 0.05 * np.sin(P[:, 0] / 0.00042 + 2.2 * small)
# Where they meet it is dark.
gap = lip * smooth(0.0016, 0.0002, np.abs(P[:, 2] - mouth[2])) * smooth(0.6, 0.3, sky)
shift((0.45, 0.30, 0.28), gap)
rim = np.zeros(len(P))
for i in (0, 1):
    q = P - e[i]
    r = np.linalg.norm(q, axis=1)
    # The wet edge of the lids is red.
    rim = np.maximum(rim, smooth(float(kept["radius"]) + 0.0017, float(kept["radius"]) + 0.0004, r) * (q[:, 1] < 0))
shift((1.0, 0.70, 0.68), 0.9 * rim)

rough = 0.68 + 0.05 * broad + 0.035 * small
rough -= 0.11 * np.clip(ball(tip, 0.02) + 0.6 * ball(np.array([0, front, bz + 0.03]), 0.035), 0, 1) * one
rough = np.where(lip > 0.5, 0.50 + 0.06 * small, rough)
rough = rough * (1 - rim) + 0.25 * rim

# Stubble.
if LOOK["beard"] > 0:
    jaw = smooth(0.006, -0.016, P[:, 2] - (mouth[2] + 0.018 - 0.10 * (np.abs(P[:, 0]) - 0.022).clip(0) + 0.62 * (P[:, 1] - mouth[1] - 0.045).clip(0)) + 0.005 * broad)
    low = smooth(chin[2] - 0.060, chin[2] - 0.035, P[:, 2] + 0.004 * broad)
    beard = jaw * low * (1 - lip) * smooth(tip[2] + 0.002, tip[2] - 0.009, P[:, 2]) * smooth(0.6, 0.2, ears) * (P[:, 1] < scalp.middle[1] + 0.004) * one
    beard *= np.clip(0.80 + 0.35 * chance3(P, 0.011, 41, 2), 0.1, 1)
    shift((0.70, 0.76, 0.84), LOOK["beard"] * 0.75 * beard)
    # A hair in each small square of the picture, somewhere in it.
    r = np.random.default_rng(5)
    cell = 2.6
    gy, gx = W[0] / cell, W[1] / cell
    iy, ix = gy.astype(int), gx.astype(int)
    n = int(SIZE / cell) + 2
    jx, jy, kind = r.uniform(0.2, 0.8, (n, n)), r.uniform(0.2, 0.8, (n, n)), r.random((n, n))
    d = np.hypot(gx - ix - jx[iy, ix], (gy - iy - jy[iy, ix]) * 0.7) * cell
    dot = smooth(1.25, 0.35, d) * beard * (r.random((n, n))[iy, ix] < 0.85)
    white = kind[iy, ix] < LOOK["beard grey"] + 0.25 * ball(chin, 0.025)
    tones += np.where(white[:, None], np.log([1.25, 1.42, 1.55]), np.log([0.40, 0.42, 0.44])) * (LOOK["beard"] * 0.8 * dot)[:, None]
    height += 0.05 * dot
    rough += 0.10 * beard

base = np.where(isHead[:, None], np.array(LOOK["skin"]), np.array(LOOK["skin"]) * [0.97, 0.93, 0.90])
colour = base * np.exp(tones)
# Within the lips it is dark.
within = isHead & (W[1] > 0.855 * SIZE) & (W[0] > 0.845 * SIZE)
colour[within] = np.array([0.045, 0.016, 0.014])

# The roots of the hair, as the hair's own picture has it there.
h = wide[:hairs.HIGH, :hairs.HIGH]
uv = scalp.uv(P)
px, py = np.clip(uv[:, 0] * hairs.WIDE, 0, hairs.HIGH - 1).astype(int), np.clip((1 - uv[:, 1]) * hairs.HIGH, 0, hairs.HIGH - 1).astype(int)
strand = 0.6 * fine[py, px] + 0.4 * lock[py, px]
# Single strands well before the hairline, and thicker for every millimetre farther in.
root = smooth(-0.10, 0.85, (inside + LOOK["roots"]) / 0.016 + 0.85 * strand - 0.75) * one * smooth(0.75, 0.45, ears)
root *= 0.80
colour = colour * (1 - root[:, None]) + h[py, px, :3] * root[:, None] * 0.75
rough = rough * (1 - root) + 0.72 * root

# The brows, hair by hair.
bk = np.nonzero(isHead & (np.abs(P[:, 2] - bz) < 0.022) & (P[:, 1] < front + 0.035))[0]
B = P[bk]
cover, tint = np.zeros(len(bk), np.float32), np.zeros((len(bk), 3), np.float32)
for s in (1, -1):
    b = brow_at[brow_at[:, 0] * s > 0]
    x = np.abs(b[:, 0])
    inner, outer = x.min() + 0.0055, x.max() - 0.001
    bins = np.linspace(inner, outer, 8)
    top = np.array([b[np.abs(x - q) < 0.006][:, 2].max() for q in bins])
    bottom = np.array([b[np.abs(x - q) < 0.006][:, 2].min() for q in bins])
    mid, half_ = (top + bottom) / 2 + LOOK["brow"]["up"], np.clip((top - bottom) / 2, 0.002, 0.0048) * LOOK["brow"]["wide"]
    for _ in range(BROW_HAIRS):
        t = rng.beta(1.15, 1.2)
        q = inner + (outer - inner) * t
        across = rng.normal(0, 0.45)
        taper = smooth(-0.12, 0.16, t) * (1 - 0.55 * smooth(0.45, 1, t))
        z = np.interp(q, bins, mid) + np.interp(q, bins, half_) * across * taper
        slope = np.interp(q + 0.003, bins, mid) - np.interp(q - 0.003, bins, mid)
        # Near the nose they stand up, and farther out they lie along it, from both edges in toward the middle.
        turn = math.radians(38) * (1 - smooth(-0.02, 0.24, t)) + math.atan2(slope, 0.006) - 0.38 * across + rng.normal(0, 0.16)
        long = rng.uniform(0.0055, 0.0095) * (0.75 + 0.5 * (t < 0.7))
        bend = -0.45
        a = np.array([s * q, front - 0.004, z])
        pts = [a]
        for k in range(3):
            pts.append(pts[-1] + np.array([s * math.cos(turn), 0, math.sin(turn)]) * long / 3)
            turn += bend / 3
        pts = np.array([on_skin(p) for p in pts])
        k = paint.near_box(B, pts, 0.0008)
        d, u = paint.to_line(B[k], pts)
        m = smooth(0.00034, 0.00008, d) * (0.45 + 0.55 * smooth(0, 0.16, t)) * (1 - 0.7 * u ** 3) * LOOK["brow"]["dense"]
        c = np.array([0.20, 0.19, 0.178]) if rng.random() < LOOK["brow"]["grey"] else np.array(LOOK["brow"]["colour"]) * rng.uniform(0.7, 1.4)
        cover[k] = cover[k] + m * (1 - cover[k])
        tint[k] = tint[k] * (1 - m[:, None]) + c * m[:, None]
shade = soft(image(np.zeros(len(P), np.float32))[W], 1)
full = np.zeros(len(P), np.float32)
full[bk] = cover
colour *= (1 - 0.35 * np.clip(soft(full, 5), 0, 1))[:, None]
colour[bk] = colour[bk] * (1 - cover[:, None]) + tint
height[bk] += 0.10 * cover
rough[bk] = rough[bk] * (1 - 0.5 * cover) + 0.35 * cover

# The hands: red over the knuckles, pale nails, dark in the folds.
hand = ~isHead
for s in "lr":
    for finger in ("thumb", "index", "middle", "ring", "pinky"):
        for i in (1, 2, 3):
            c = bones[f"{finger}_0{i}_{s}"]
            k = hand & (np.linalg.norm(P - c, axis=1) < 0.03)
            colour[k] *= np.exp(np.log(np.array(BLOOD)) * (0.55 * LOOK["blood"] * np.exp(-(np.linalg.norm(P[k] - c, axis=1) / 0.013) ** 2) * smooth(-0.2, 0.6, N[k, 2]))[:, None])
nail = smooth(0.3, 0.8, soft(get("nails"), 1)) * hand
colour = colour * (1 - 0.35 * nail[:, None]) + np.array(LOOK["skin"]) * [1.25, 1.35, 1.5] * 0.35 * nail[:, None]
rough = np.where(nail > 0.5, 0.38, rough)
shift_ = np.exp(-np.clip(-(grain @ np.array([0.3, 0.59, 0.11])), 0, 0.4) * 1.6 * hand)
colour *= shift_[:, None] ** [0.8, 1.0, 1.1]

# Form from the grain of the photographs, with its dark for its deep, and from what is painted; and pores.
lum = np.log(np.maximum(photo @ np.array([0.3, 0.59, 0.11]), 1e-3))
f1 = soft(lum, 1) - soft(lum, 5)
f2 = soft(lum, 4) - soft(lum, 14)
height += (0.42 * f1 + 0.65 * f2) * (1 - bald) * np.where(isHead, LOOK["form"], 1.1)
r = np.random.default_rng(9)
speck = paint.blur(r.standard_normal((SIZE, SIZE)), 1)
speck = (speck - paint.blur(speck, 4))[W]
speck /= speck.std()
height += -0.022 * np.clip(speck - 0.5, 0, 2.5) * (1 + 1.2 * ball(tip, 0.022) * one + 0.8 * under * 0) * (1 - root)

# How long a point of the picture is on the skin, across and up: the form's slope is reckoned with it.
at = image(P)
solid = image(np.ones(len(P), np.float32)) > 0
Hm = image(height.astype(np.float32))
du, dv = np.zeros_like(at), np.zeros_like(at)
du[:, 1:-1] = (at[:, 2:] - at[:, :-2]) / 2
dv[1:-1] = (at[2:] - at[:-2]) / 2
su, sv = np.linalg.norm(du, axis=-1), np.linalg.norm(dv, axis=-1)
hu, hv = np.zeros_like(Hm), np.zeros_like(Hm)
hu[:, 1:-1] = (Hm[:, 2:] - Hm[:, :-2]) / 2
hv[1:-1] = (Hm[2:] - Hm[:-2]) / 2
ok = solid & np.roll(solid, 1, 0) & np.roll(solid, -1, 0) & np.roll(solid, 1, 1) & np.roll(solid, -1, 1) & (su > 5e-5) & (sv > 5e-5) & (su < 2e-3) & (sv < 2e-3)
nx = np.where(ok, -hu * mm / np.maximum(su, 5e-5), 0)
ny = np.where(ok, -hv * mm / np.maximum(sv, 5e-5), 0)
big = np.hypot(nx, ny)
less = np.minimum(1, 0.9 / np.maximum(big, 1e-6))
nx, ny = nx * less, ny * less
nz = 1 / np.sqrt(1 + nx * nx + ny * ny)
form = np.stack([0.5 + nx * nz / 2, 0.5 + ny * nz / 2, image(np.clip(rough, 0.05, 1).astype(np.float32)), image(np.clip(sky ** 0.8 * 1.25, 0, 1).astype(np.float32))], -1)
form[~solid] = [0.5, 0.5, 0.6, 1]
form = paint.half(form)

out = image(np.clip(colour, 0.004, 0.95).astype(np.float32))
s_ = solid.astype(np.float32)
for r_ in (4, 24):
    fill = paint.blur(out * s_[..., None], r_) / np.maximum(paint.blur(s_, r_), 1e-4)[..., None]
    grown = (paint.blur(s_, r_) > 1e-3) & (s_ == 0)
    out[grown] = fill[grown]
    s_[grown] = 1
out[s_ == 0] = np.array(LOOK["skin"])
paint.write(out, os.path.join(OUT, f"{WHO}_skin.webp"), quality=91)
paint.write(form, os.path.join(OUT, f"{WHO}_skin_form.webp"), light=False, quality=0)

# The eye: MPFB's own picture, cut so that the ball fills it and the iris has its true width of twelve millimetres.
pic = paint.read(os.path.join(ASSETS, "eyes", "materials", SPEC["eyes"] + ".png"))
cx, cy, r0 = 146.5 / 500 * 1024, (1 - 350.5 / 500) * 1024, 117 / (0.0060 / float(kept["radius"]))
g = (np.arange(256) + 0.5) / 256 * 2 - 1
ex, ey = np.meshgrid(g, g)
eye = sample(pic[..., :3], np.stack([(cx + ex.ravel() * r0) / 1024, (cy + ey.ravel() * r0) / 1024], 1)).reshape(256, 256, 3)
# As dark and as grey as eyes are out of doors, and darker in a ring at the edge of the iris, which is what tells the iris from the white some way off.
far = np.hypot(ex, ey)[..., None] * float(kept["radius"]) > 0.0063
calm = eye.mean(-1, keepdims=True) * LOOK["iris"][1] + eye * (1 - LOOK["iris"][1])
eye = np.where(far, eye, calm * LOOK["iris"][0] * (1 - 0.65 * smooth(0.0043, 0.0058, np.hypot(ex, ey)[..., None] * float(kept["radius"]))))
paint.write(eye, os.path.join(OUT, f"{WHO}_eye.webp"), quality=90)
print("SKIN", WHO, "mean of the face", colour[face].mean(0).round(3), {f: os.path.getsize(os.path.join(OUT, f)) // 1000 for f in sorted(os.listdir(OUT)) if f.startswith(WHO) and f.endswith("webp")})
