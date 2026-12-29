"""
The hunter: a long waxed coat, shut over the chest, with a stiff collar that stands open round a knitted gaiter, a field cap with ear flaps, and goggles pushed up on the brow. Its cloth hangs as the coat's does and
comes from the same files; what is laid on it is its own. He goes with the gaiter up over the nose and the flaps down, she with the gaiter under the chin and the flaps tied up.
"""
import suit_coat
from suit_coat import *  # noqa: F401,F403
from suit_coat import COLLAR, FRONT, SKIRT, STUFF

# What these parts have near by; the rest is as the coat has it.
THINNED = {"cap crown": 230, "peak": 80, "flaps": 120, "flap strap": 18, "goggles": 130, "goggles strap": 48, "gaiter": 180, "collar": 180, "lapel": 40, "collar tab": 12, "front": 70, "chest strap": 20, "buckle": 14,
           "skirt pocket": 46, "skirt flap": 22, "yoke back": 60, "yoke shoulder": 104, "pouch": 34, "pouch lid": 28, "pouch latch": 10, "flask": 70, "flask strap": 14, "guard": 100, "wrist strap": 18, "shaft": 132, "shaft fold": 64,
           "boot buckle": 10, "roll": 90, "roll strap": 16, "skirt hem": 84, "lead": 90}


# What the coat has and the hunter has not: its boots are drawn with straps, and not with a wire on a reel.
LEFT_OUT = ("dial",)
# How much of the width that the skirt was hung with it keeps.
HANGS = 0.40
# How far in under another part the coat's cloth goes on, in metres.
GOES_ON = 0.018
# How much is worn on somebody who goes out (SuitState.Usual in the client), as the shader has it: where it begins, and over how much it comes.
USUAL = 0.4
SOFT = 0.45
BEGINS = 1 - USUAL * (1 - 0.38 * USUAL) * (1 + SOFT)


def pressed(on, axis, no):
    """How far out from its axis a sheet lies that is pressed onto a form: where it meets nothing it lies as what is beside it does."""
    m, n = no.shape[:2]
    far = np.full((m, n), np.nan)
    for i, j in np.ndindex(m, n):
        hit = on.ray_cast(Vector(axis[i, j] + no[i, j] * 0.32), Vector(-no[i, j]), 0.32)
        if hit[0] is not None:
            far[i, j] = (np.array(hit[0]) - axis[i, j]) @ no[i, j]
    around = lambda a: np.stack([np.pad(a, 1, "edge")[1 + y:1 + y + m, 1 + x:1 + x + n] for y in (-1, 0, 1) for x in (-1, 0, 1)])
    while np.isnan(far).any():
        with np.errstate(invalid="ignore"):
            near = np.nansum(around(far), 0) / np.maximum((~np.isnan(around(far))).sum(0), 1)
        far = np.where(np.isnan(far) & (near > 0), near, far)
    low = far
    for _ in range(8):
        far = np.clip(around(far).mean(0), low - 0.0025, low + 0.0060)
    for _ in range(2):
        far = around(far).mean(0)
    return far


def edged(outer, under, no, f):
    """The outside of a plate, a rounded edge, and a finger's breadth of its inside: its points, its triangles, and which points of the outside are its rim."""
    m, n = no.shape[:2]
    ring = lambda q, i: np.concatenate([q[i, i:n - i], q[i + 1:m - i, n - 1 - i], q[m - 1 - i, i:n - 1 - i][::-1], q[i + 1:m - 1 - i, i][::-1]])
    rim = ring(np.arange(m * n).reshape(m, n, 1), 0)[:, 0]
    a, b = np.arange(len(rim)), (np.arange(len(rim)) + 1) % len(rim)
    low = m * n + a
    side = np.concatenate([np.stack([rim[a], rim[b], low[b]], 1), np.stack([rim[a], low[b], low[a]], 1)])
    p = np.concatenate([outer.reshape(-1, 3), ring(under, 0)])
    if (normals_of(outer.reshape(-1, 3), f) * no.reshape(-1, 3)).sum() < 0:
        f = f[:, ::-1]
    tri = p[side]
    if (np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]) * (tri.mean(1) - outer.reshape(-1, 3).mean(0))).sum() < 0:
        side = side[:, ::-1]
    return p, np.concatenate([f, side]), rim


def faced(q, a, d, some):
    """Turns a sheet round a bone so that its outside is out, as some of its points tell."""
    if (normals_of(q.p, q.f)[some] * (q.p - a - np.outer((q.p - a) @ d, d))[some]).sum() < 0:
        q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
        q.atlas = q.uv


def outward(q, middle):
    """The same piece with its face turned away from a place."""
    if (normals_of(q.p, q.f) * (q.p - middle)).sum() < 0:
        q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
        q.atlas = q.uv
    return q


def open_behind(q, out):
    """What lies against the cloth is never seen, and is left out."""
    n = np.cross(q.p[q.f[:, 1]] - q.p[q.f[:, 0]], q.p[q.f[:, 2]] - q.p[q.f[:, 0]])
    k = unit(n) @ out > -0.75
    q.f, q.uv = q.f[k], q.uv[k]
    q.atlas = q.uv
    return q


class Suit(suit_coat.Suit):
    def __init__(self, P, cache):
        super().__init__(P, cache)
        if P.who == "woman":
            # Her hair is seen under the cap, and takes its share.
            self.spec["triangles"].update(coat=790, gloves=390, trousers=300)

    def apart(self, h):
        self.weighed(h)
        super().apart(h)

    def weighed(self, h):
        """The skirt was hung over legs that stand wide, and stood out like a bell. This cloth is heavy: from the hips it goes nearly straight down, no farther out than it must be to go clear of the legs, and what it had in width stands in long folds."""
        nu, nv = SKIRT
        q = h["p"].reshape(nv, nu, 3)
        mid = self.cut.trunk.middle(np.array([self.cut.belt]))[0]
        x, y = q[..., 0], q[..., 1] - mid
        far, turn = np.hypot(x, y), np.arctan2(y, x)
        wide = np.hanning(43)[1:-1] / np.hanning(43).sum()
        soft = lambda a: np.array([np.convolve(np.pad(r, 20, "edge"), wide, "valid") for r in a])
        plain = soft(far)
        fold = far - plain
        t = np.linspace(0, 1, nv)[:, None]
        around = np.linspace(-np.pi, np.pi, 145)
        legs = np.array([np.interp(row, around, hull_radius(self.legs_at(z) - np.array([0, mid]), around)) for row, z in zip(turn, q[..., 2].mean(1))])
        less = np.maximum(plain[3:4] + (plain - plain[3:4]) * HANGS, soft(legs) + 0.020)
        k = ease(t, 0.03, 0.22)
        new = plain + (np.minimum(less, plain) - plain) * k + fold * (1 + 0.35 * k)
        # As long as it was: what hangs straighter reaches farther down.
        ds = np.linalg.norm(np.diff(q, axis=0), axis=2)
        out = np.stack([np.cos(turn) * new, mid + np.sin(turn) * new], -1)
        dz = np.sqrt(np.maximum(ds ** 2 - (np.diff(out, axis=0) ** 2).sum(2), (0.8 * ds) ** 2))
        z = q[:1, :, 2] - np.concatenate([np.zeros((1, nu)), np.cumsum(dz, 0)])
        z = q[..., 2] + soft(np.clip(z - q[..., 2], -0.030, 0.0))
        h["p"] = np.stack([out[..., 0], out[..., 1], z], -1).reshape(-1, 3)
        h["n"] = normals_of(h["p"], h["f"])

    def legs_at(self, z):
        p = self.P.under["p"]
        return p[(np.abs(p[:, 2] - z) < 0.014) & (np.abs(p[:, 0]) < 0.24)][:, :2]

    def make(self):
        self.cloth()
        self.collar()
        self.gaiter()
        self.belt()
        self.pouches()
        self.flask()
        self.fronts()
        self.lamp()
        self.hem()
        self.slimmed()
        self.pump()
        self.cells()
        self.roll()
        self.guard()
        self.gloves()
        self.boots()
        self.shafts()
        self.pocket()
        self.hat()
        self.leads()
        return self.pieces

    def covered(self, piece):
        """The coat goes on a little under the front and the leather, and no farther: on a coarse form it would come through them."""
        got = super().covered(piece)
        if piece.name != "coat":
            return got
        over = [q for q in self.pieces if q.name == "front" or q.name.startswith("yoke")]
        first = np.cumsum([0] + [len(q.p) for q in over])
        on = tree(np.concatenate([q.p for q in over]), np.concatenate([q.f + b for q, b in zip(over, first)]))
        n = normals_of(piece.p, piece.f)
        under = np.array([on.ray_cast(Vector(p - m * 0.004), Vector(m), 0.040)[0] is not None for p, m in zip(piece.p, n)])
        bare = piece.p[~under]
        far = np.full(len(piece.p), 0.0)
        k = np.nonzero(under)[0]
        for part in np.array_split(k, max(len(k) // 400, 1)):
            far[part] = np.sqrt(((piece.p[part][:, None] - bare[None]) ** 2).sum(2).min(1))
        got = (far[piece.f] > GOES_ON).all(1)
        print("SUIT covered", int(got.sum()), "of", len(got), flush=True)
        return got

    def told_wear(self, wear, piece):
        """So told that somebody who goes out in it has on as much as is painted: the shader lets nothing be seen of what is little, and all of what is much. On painted sheet that is as it should be."""
        if piece.stuff in (STUFF["steel"], STUFF["shell"]):
            return wear
        w = np.clip(wear, 0, 1) * 0.72
        x = 0.5 - np.sin(np.arcsin(1 - 2 * w) / 3)
        return np.where(w < 0.02, BEGINS * np.sqrt(w / 0.02), BEGINS + SOFT * x)

    def measures(self, forms):
        """Besides what a coat tells: how far the knit stands before the lips, in millimetres, for the breath that comes through it, and how much of the hair stands out under a cap that lies loosely."""
        told = super().measures(forms) | {"hair": 0.10 if self.shut else 0.65}
        if self.shut:
            z = (self.J["eye_l"][2] + self.J["eye_r"][2]) / 2 - 0.068
            front = lambda p: p[(np.abs(p[:, 0]) < 0.012) & (np.abs(p[:, 2] - z) < 0.008), 1].min()
            told["mouthOver"] = round(1000 * float(front(self.P.head["p"]) - front(next(q for q in self.pieces if q.name == "gaiter").p)), 1)
        return told

    def add(self, piece):
        if piece.name in LEFT_OUT:
            return piece
        if piece.count is None and piece.name in THINNED:
            piece.count, piece.reach = THINNED[piece.name], 0.003
        return super().add(piece)

    # ---- the shoulders
    def cloth(self):
        """The coat's cloth without its cape: what lies over the shoulders here is stiff, and is sewn on."""
        n = self.spec["triangles"]
        self.drawn_in()
        for name, slot, stuff, paint in (("coat", "ChestPlate", "wax", self.paint_coat), ("skirt", "ChestPlate", "wax", self.paint_skirt), ("trousers", "LegGuards", "wool", self.paint_trousers)):
            h = self.hung[name]
            piece = Piece(name, slot, STUFF[stuff], h["p"], h["f"], h["w"], paint=paint, high=(h["p"], h["f"]), count=n[name], two_sided=name == "skirt")
            getattr(self, "told_" + name)(piece, h)
            piece.keys = self.keys.get(name, {})
            # The roll and the bag go with the hips, and this with the chest: their shade, painted on it, was left behind as a black wedge as soon as the hips turned.
            if name == "coat":
                piece.without = ("Backpack",)
            self.add(piece)
        self.front()
        self.yoke()

    def drawn_in(self):
        """The belt takes the coat in, and over it the cloth goes up straight: it is too stiff to stand in a bag there."""
        h, z0, cut = self.hung["coat"], self.cut.belt, self.cut
        tall = 0.24
        a, low, _ = self.ring_at(z0 + 0.004, 0.001)
        _, up, _ = self.ring_at(z0 + tall, 0.0)
        p = h["p"].copy()
        mid = cut.trunk.middle(p[:, 2])
        r, turn = np.hypot(p[:, 0], p[:, 1] - mid), np.arctan2(p[:, 1] - mid, p[:, 0])
        t = np.clip((p[:, 2] - z0) / tall, 0, 1)
        even = lambda ring: np.interp(turn % (2 * np.pi), np.sort(a % (2 * np.pi)), ring[np.argsort(a % (2 * np.pi))], period=2 * np.pi)
        goal = even(low) * (1 - ease(t, 0.0, 1.0)) + even(up) * ease(t, 0.0, 1.0)
        on = ease(self.P.share(h["w"], *ARMS), 0.35, 0.05) * ease(p[:, 2], z0 - 0.030, z0 + 0.010) * ease(p[:, 2], z0 + tall + 0.05, z0 + tall - 0.05)
        new = goal + 0.30 * (r - goal)
        # Under the arms it is left as it lies.
        new = np.where(np.abs(r - goal) < 0.05, new, r)
        r2 = r + (new - r) * on
        p[:, 0], p[:, 1] = np.cos(turn) * r2, mid + np.sin(turn) * r2
        p = p + (drawn(p, edges_of(h["f"]), 10, 0.5) - p) * (0.6 * on)[:, None]
        h["p"], h["n"] = p, normals_of(p, h["f"])
        k = self.hung["skirt"]
        self.outer_form = dict(p=np.concatenate([p, k["p"]]), f=np.concatenate([h["f"], k["f"] + len(p)]), w=np.concatenate([h["w"], k["w"]]))
        self.outer = tree(self.outer_form["p"], self.outer_form["f"])
        self.fallen()

    def fallen(self):
        """The trousers were cut with room for the knee and hung over legs that stand a little bent, and what was over lay in a heap on the boot. Cloth as heavy as this falls straight: from the thigh it goes in an even line down into the
        shaft, clear of the knee, with a few soft folds where the boot stops it."""
        h, U = self.hung["trousers"], self.P.under
        e = edges_of(h["f"])
        body = tree(U["p"], U["f"])
        # High up the two legs hang into each other over the middle: which one a point is on is told by the thigh that it goes with, not by its place.
        left, right = (self.P.share(h["w"], *(f"{b}_{s}" for b in ("thigh", "calf", "foot"))) for s in "lr")
        side = np.sign(left - right)
        for s, x in (("l", 1), ("r", -1)):
            thigh, knee, foot = (self.J[f"{b}_{s}"] for b in ("thigh", "calf", "foot"))
            K, top = np.linalg.norm(knee - thigh), 0.36 * np.linalg.norm(foot - knee)
            told = lambda p: self.P.limb(p, [thigh, knee, foot])
            p = h["p"]
            down, most, way = told(p)
            most = self.widest(down - K, np.arctan2(way[:, 0], -way[:, 1]), np.where(side == x, most, 0))
            on, ironed = ((side == x) * ease(down - K, *reach) for reach in ((-0.17, -0.09), (-0.29, -0.18)))
            # Farther up it is only ironed: a fold that is drawn in halfway would lie in two layers on the same place.
            p = p + (drawn(p, e, 40, 0.5) - p) * ironed[:, None]
            far, r, out = told(p)
            t, turn = far - K, np.arctan2(out[:, 0], -out[:, 1])
            around = np.linspace(-np.pi, np.pi, 25)

            def ring(q, at, wide):
                """How far out it is there, round the leg."""
                z, far_, way = told(q)
                k = (np.abs(z - K - at) < wide) & (q[:, 0] * x > 0) & (far_ < 0.16)
                a = np.arctan2(way[k, 0], -way[k, 1])
                got = np.array([far_[k][np.abs((a - b + np.pi) % (2 * np.pi) - np.pi) < 0.30].mean() for b in around])
                return np.interp(turn, around, got)
            # Straight from the thigh to over the knee, and straight from there into the shaft.
            high, over, under = ring(U["p"], -0.17, 0.02) + 0.014, ring(U["p"], -0.05, 0.02) + 0.009, ring(U["p"], top, 0.02) + 0.011
            goal = high + (over - high) * np.clip((t + 0.17) / 0.12, 0, 1) + (under - over) * np.clip((t + 0.05) / (top + 0.05), 0, 1)
            # The boot stops it: over the edge it stands out a little.
            goal = goal + 0.004 * np.exp(-((t - top + 0.030) / 0.026) ** 2)
            fold = 0.0046 * np.sin((t - top) / 0.034 * 2 * np.pi + 2.0 * np.sin(turn + 0.7 * x) + 1.1 * np.sin(2 * turn)) * ease(t, -0.03, top - 0.03) * ease(t, top + 0.03, top)
            new = goal + 0.15 * (r - goal) + fold
            # Under the coat it comes not quite as far out as its outermost layer was.
            new = np.minimum(new, most - 0.008 + 0.05 * ease(t, 0.025, 0.075))
            p = p + out * ((new - r) * on)[:, None]
            clear = on * ease(t, 0.015, 0.060)
            for i in np.nonzero(clear > 0.02)[0]:
                at, n, _, _ = body.find_nearest(Vector(p[i]))
                gap = (Vector(p[i]) - at).dot(n)
                p[i] += np.array(n) * max(0.0075 - gap, 0) * clear[i]
            h["p"] = p + (drawn(p, e, 3, 0.5) - p) * on[:, None]
        h["n"] = normals_of(h["p"], h["f"])

    def widest(self, t, turn, r):
        """How far out the cloth stands round each place, in its outermost layer: what lies folded in under another can come out that far too."""
        at = np.clip((t + 0.25) / 0.012, 0, 49).astype(int), (turn / (2 * np.pi) % 1 * 24).astype(int) % 24
        g = np.zeros((50, 24))
        np.maximum.at(g, at, r)
        around = lambda: [np.roll(g, (i, j), (0, 1)) for i in (-1, 0, 1) for j in (-1, 0, 1)]
        g = np.max(around(), 0)
        g = np.mean(around(), 0)
        return g[at]

    def front_at(self, z):
        """Where the edge of the left front lies: straight down from the throat's right side to where the skirt's slit begins."""
        return -0.040 - 0.020 * np.clip((z - self.cut.belt) / (self.J["upperarm_l"][2] - self.cut.belt), 0, 1.1)

    def front(self):
        """The left front goes far over the right one, double, with a hard edge that runs on down in the skirt's. Two straps with buckles draw it to."""
        cut, coat = self.cut, self.hung["coat"]
        on = tree(coat["p"], coat["f"])
        z = np.linspace(self.J["neck_01"][2] - 0.020, cut.belt - 0.004, 27)
        s = np.r_[0.0, 0.0, 0.05, np.linspace(0.15, 1, 9), 1.0]
        gap = np.r_[-0.0020, 0.0052, 0.0070, 0.0066, 0.0064, 0.0062, 0.0060, 0.0056, 0.0052, 0.0048, 0.0044, 0.0040, -0.0040]
        rows = []
        for zz in z:
            y = cut.trunk.middle(np.array([zz]))[0]
            x = self.front_at(zz) + s * 0.135
            row = []
            for xx, g in zip(x, gap):
                o, n = self.on_cloth(V(xx, y, zz), V(xx * 1.6, -1, 0), 0.0, on)
                row.append(np.r_[o, n])
            rows.append(row)
        rows = np.array(rows)
        # Double cloth spans the folds beneath.
        p, n = rows[..., :3], unit(rows[..., 3:])
        for _ in range(16):
            q = np.pad(p, ((1, 1), (0, 0), (0, 0)), "edge")
            q = 0.25 * q[:-2] + 0.5 * q[1:-1] + 0.25 * q[2:]
            p = p * V(1, 0, 1) + V(0, 1, 0) * np.minimum(q[..., 1:2], rows[..., 1:2])
            n = unit(0.25 * np.pad(n, ((1, 1), (0, 0), (0, 0)), "edge")[:-2] + 0.5 * n + 0.25 * np.pad(n, ((1, 1), (0, 0), (0, 0)), "edge")[2:])
        # At the throat it runs out under the collar.
        gap = gap[None] * ease(np.arange(len(z)), 0.0, 5.0)[:, None] - 0.0030 * ease(np.arange(len(z)), 3.0, 0.0)[:, None]
        q = sheet(p + n * gap[..., None], False, "front", "ChestPlate", STUFF["wax"], lambda p_: four(carried(p_, coat)), self.paint_front)
        if normals_of(q.p, q.f)[:, 1].mean() > 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        q.matters = 1.3
        self.add(q)
        over = dict(p=np.concatenate([coat["p"], q.p]), f=np.concatenate([coat["f"], q.f + len(coat["p"])]), w=np.concatenate([coat["w"], q.w]))
        k = self.hung["skirt"]
        self.outer_form = dict(p=np.concatenate([over["p"], k["p"]]), f=np.concatenate([over["f"], k["f"] + len(over["p"])]), w=np.concatenate([over["w"], k["w"]]))
        self.outer = tree(self.outer_form["p"], self.outer_form["f"])

    def fronts(self):
        """Two straps over the front, sewn on the left side and drawn through buckles on the right one; two latches in the skirt; and high on the right the tile that answers for who one is."""
        cut = self.cut
        for z in (cut.belt + 0.110, self.J["upperarm_l"][2] - 0.098):
            x = np.linspace(-0.112, 0.060, 15)
            y = cut.trunk.middle(np.array([z]))[0]
            path = np.stack([x, 0 * x + y - 0.10, z + 0.10 * (x + 0.03)], 1)
            on, no = laid(path, self.outer, np.stack([x * 1.5, 0 * x - 1, 0 * x], 1), 0.0026, even=16)
            self.add(ribbon(on, no, 0.026, 0.0032, "chest strap", "ChestPlate", STUFF["leather"], self.like_outer, self.paint_strap)).matters = 1.2
            i = 3
            self.box((0.034, 0.036, 0.0080), (3, 2, 1), "buckle", "ChestPlate", self.like(self.outer_form, on[i]), on[i] + no[i] * 0.0045, no[i], self.paint_buckle)
        for down in (0.16,):
            ang = FRONT + 2 * np.pi + OVERLAP - 0.105
            q, away = self.skirt_at(ang, down), V(np.cos(ang), np.sin(ang), 0)
            self.box((0.034, 0.026, 0.0080), (3, 2, 1), "skirt latch", "ChestPlate", self.bone(pelvis=1), q + away * 0.0030, away, self.paint_buckle, carry=dict(angle=ang, down=down))
        z = self.J["upperarm_l"][2] - 0.170
        o, n = self.on_cloth(V(-0.112, cut.trunk.middle(np.array([z]))[0], z), V(-0.35, -1, 0.1), 0.0022)
        self.box((0.054, 0.030, 0.0060), (3, 2, 1), "tile", "ChestPlate", self.like(self.outer_form, o), o, n, self.paint_tile, stuff="shell")

    def yoke(self):
        """Leather over the shoulders in thick plates: one over the back, and over it one for each shoulder, which lies close, goes with the arm and ends just below the joint in a rolled edge."""
        J, coat = self.J, self.hung["coat"]
        on = tree(coat["p"], coat["f"])
        c, up = J["neck_01"], J["upperarm_l"][2]
        # Over the back, from the collar's foot down between the shoulder blades.
        m = self.cut.trunk.middle(np.array([up - 0.05]))[0]
        a, t = np.meshgrid(np.linspace(np.radians(168), np.radians(12), 29), np.linspace(0, 1, 13))
        down = 0.130 - 0.012 * np.cos(2 * (a - np.pi / 2))
        axis = np.stack([0 * a + np.cos(a) * 0.05, 0 * a + m, c[2] - 0.026 - down * t], -1)
        self.plate(on, "yoke back", axis, np.stack([np.cos(a), np.sin(a), 0.75 * (1 - t) ** 1.5], -1), (0.0055, 0.0045))
        for s, x in (("l", 1), ("r", -1)):
            o, e = J[f"upperarm_{s}"], J[f"lowerarm_{s}"]
            d = unit(e - o)
            line = spline([V(x * 0.086, c[1], up - 0.036), V(x * 0.120, (c[1] + o[1]) / 2, up - 0.032), o - d * 0.01, o + d * 0.036, o + d * 0.082], 17)
            way = unit(np.gradient(line, axis=0))
            top = unit(V(0, 0, 1) - way * way[:, 2:3])
            ahead = np.cross(way, top) * x
            ahead = ahead * np.sign(-ahead[:, 1:2])
            b, i = np.meshgrid(np.linspace(-1, 1, 25), np.arange(17))
            t = i / 16
            # Broad over the arm, narrow at the neck.
            phi = b * np.radians(32 + 60 * ease(t, 0.05, 0.80) - 10 * ease(t, 0.85, 1.0) * np.abs(b) ** 6)
            ways = np.cos(phi)[..., None] * top[i] + np.sin(phi)[..., None] * ahead[i]
            self.plate(on, "yoke shoulder", line[i], ways, (0.0080, 0.0055), 0.0030 * ease(t, 0.6, 1.0))
        self.over_the_coat([q for q in self.pieces if q.name.startswith("yoke")])

    def plate(self, on, name, axis, ways, lies, stands=0):
        """A sheet cast onto the coat: from so many places on an axis, in so many ways out. It is pressed over a last, and does not take the cloth's folds. It lies so far off the cloth and is so thick, and stands so much farther out."""
        m, n = ways.shape[:2]
        no = unit(ways)
        soft = axis + no * pressed(on, axis, no)[..., None]
        f = grid(n, m, False)
        face = normals_of(soft.reshape(-1, 3), f).reshape(m, n, 3)
        face *= np.sign((face * no).sum(-1, keepdims=True))
        gap, thick = lies
        stands = np.zeros((m, n)) + stands
        outer = soft + face * (gap + thick + stands[..., None])
        under = soft + face * (gap - 0.005 + stands[..., None])
        points_, f, rim = edged(outer, under, no, f)
        # Thick leather does not crease where the shoulder does: it bends over a hand's breadth.
        w = drawn(carried(points_, self.hung["coat"]), edges_of(f), 24 if name == "yoke shoulder" else 8, 0.5)
        q = Piece(name, "Cloak", STUFF["leather"], points_, f, four(w), paint=self.paint_yoke)
        x = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(outer[m // 2], axis=0), axis=1))])
        y = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(outer[:, n // 2], axis=0), axis=1))])
        u, v = (k.reshape(-1) for k in np.meshgrid(x, y))
        lie = lambda k: np.concatenate([k, k[rim]])
        q.carry = dict(u=lie(u), v=lie(v), eu=lie(np.minimum(u, x[-1] - u)), ev=lie(np.minimum(v, y[-1] - v)), out=np.r_[np.ones(m * n), np.zeros(len(rim))])
        q.high, q.matters = (q.p, q.f), 1.25
        q.told = (x[-1], y[-1])
        self.add(q)

    def over_the_coat(self, made):
        """These lie outermost from here on, and what comes after is laid on them."""
        first = np.cumsum([0] + [len(q.p) for q in made])
        h = dict(p=np.concatenate([q.p for q in made]), f=np.concatenate([q.f + k for q, k in zip(made, first)]), w=np.concatenate([q.w for q in made]))
        self.hung["cape"] = h
        o = self.outer_form
        self.outer_form = dict(p=np.concatenate([o["p"], h["p"]]), f=np.concatenate([o["f"], h["f"] + len(o["p"])]), w=np.concatenate([o["w"], h["w"]]))
        self.outer = tree(self.outer_form["p"], self.outer_form["f"])

    # ---- the neck
    def collar(self):
        """Two layers of waxed cloth with something stiff between them: it stands up from the shoulders, wider the higher, and is open in front in a slanting cut. Its edge is bound, and a tab hangs from its left end."""
        c, eye = self.J["neck_01"], (self.J["eye_l"] + self.J["eye_r"]) / 2
        n = 72
        s = np.linspace(-1, 1, n)
        z0 = c[2] - 0.006
        q = self.hung["coat"]["p"]
        k = (np.abs(q[:, 2] - z0 - 0.004) < 0.010) & (np.hypot(q[:, 0], q[:, 1] - c[1]) < 0.13)
        around = np.linspace(0, 2 * np.pi, 120, endpoint=False)
        base = np.minimum(hull_radius(np.stack([q[k][:, 0], q[k][:, 1] - c[1]], 1), around) + 0.004, COLLAR - 0.004)
        # From its right end behind the neck to its left one: the cut goes from the throat out and up.
        def row(t, out, inward=0.0):
            gap = np.radians(5 + 37 * ease(np.array([t]), 0.05, 1.0)[0])
            a = np.pi / 2 + s * (np.pi - gap)
            back = 0.5 + 0.5 * np.cos(s * np.pi)
            foot = np.interp(a % (2 * np.pi), around, base, period=2 * np.pi)
            # It is highest at the sides of the neck behind the ears, and falls a little to its ends.
            high = (0.096 if self.shut else 0.110) * (0.84 + 0.16 * ease(back, 0.02, 0.35))
            wide = foot + (0.117 + 0.014 * (1 - back) - foot) * t ** 1.4
            # A stiff cloth stands in flat pieces with a bend between them, and does not go round as a pipe.
            flat = 0.0028 * np.cos(5 * a + 0.8) * t
            rr = wide + flat + out - inward
            # Where the gaiter is up its ends stand off from it.
            rr += (0.012 if self.shut else 0.0) * ease(back, 0.30, 0.0) * ease(np.array([t]), 0.15, 0.55)[0]
            z = z0 - 0.026 + (high + 0.026) * t
            return np.stack([np.cos(a) * rr, c[1] - 0.012 * t + np.sin(a) * rr, z], 1)
        inner = [row(t, -0.0036) for t in (0.0, 0.30, 0.62, 0.90, 0.985)]
        outer = [row(t, 0.0036) for t in (1.0, 0.90, 0.62, 0.30, 0.0)]
        rows = inner + [row(1.012, 0.0)] + outer

        def share(p):
            w = self.mix(p, 0.32 * ease(p[:, 2], z0, z0 + 0.07), "neck_01", "spine_03")
            if not self.shut:
                return w
            # The gaiter over the chin pushes the collar's ends along when he turns his head.
            behind = 0.5 + 0.5 * unit((p - c) * V(1, 1, 0))[:, 1]
            on = 0.70 * ease(behind, 0.62, 0.15) * ease(p[:, 2], z0 - 0.010, z0 + 0.050)
            w *= (1 - on)[:, None]
            w[:, self.P.at["head"]] += on
            return w
        q = sheet(rows, False, "collar", "ChestPlate", STUFF["wax"], share, self.paint_collar)
        out = q.p.reshape(len(rows), n, 3)[-4:-1]
        if (normals_of(q.p, q.f).reshape(len(rows), n, 3)[-4:-1] * (out - c) * V(1, 1, 0)).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        down = np.cumsum(np.r_[0, np.linalg.norm(np.diff(np.array(rows), axis=0), axis=2).mean(1)])
        q.matters, q.told = 1.4, (down[5], down[-1])
        self.add(q)
        # Its left front is folded out as a lapel: one sees what the coat is lined with, and the fold's lower point.
        k = np.linspace(0, 1, 7)
        T = np.linspace(0.12, 0.985, 12)
        wide = (0.018 + 0.054 * ease(T, 0.05, 0.70)) / 0.125 / (np.pi - 0.4)
        lies = []
        for t, w_ in zip(T, wide):
            on = row(t, 0.0036)
            at_ = np.stack([np.interp(1 - k * w_, s, on[:, i]) for i in range(3)], 1)
            way = unit((at_ - V(0, c[1], 0)) * V(1, 1, 0))
            lies.append(at_ + way * (0.0010 + 0.0045 * ease(k, 0.0, 0.17) + 0.0105 * np.sin(np.pi * np.clip(k * 1.0 + 0.12, 0, 1)) ** 0.7 + 0.0025 * k)[:, None] - V(0, 0, 0.012) * (k * ease(np.array([t]), 0.3, 1.0)[0])[:, None])
        lies = np.array(lies)
        lapel = np.concatenate([lies, (lies - unit((lies - V(0, c[1], 0)) * V(1, 1, 0)) * 0.0034)[:, ::-1]], 1)
        q = sheet(np.concatenate([lapel, lapel[:, :1]], 1), False, "lapel", "ChestPlate", STUFF["wax"], share, self.paint_lapel)
        if (normals_of(q.p, q.f).reshape(12, -1, 3)[:, 1:6] * unit((lies - V(0, c[1], 0)) * V(1, 1, 0))[:, 1:6]).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        q.matters = 1.3
        self.add(q)
        # The tab: it goes across to the other end when it blows.
        at, up = row(0.62, 0.0068)[7], row(0.95, 0.005)[7] - row(0.45, 0.005)[7]
        way = unit(V(at[0], at[1] - c[1], 0))
        self.box((0.052, 0.021, 0.0050), (3, 1, 1), "collar tab", "ChestPlate", share(at[None])[0], at, way, self.paint_tab, up=up, stuff="leather")

    def head_ring(self, z, tilt, middle, angles, more=()):
        """How far out the head and the neck are all round in a plane that tilts: z is its height at the middle, tilt how much it rises for each metre backward. What is hollow is spanned, as cloth spans it."""
        q = np.concatenate([self.P.head["p"], self.P.under["p"], *more])
        q = q[(np.abs(q[:, 2] - z - tilt * (q[:, 1] - middle)) < 0.007) & (np.abs(q[:, 0]) < 0.10) & (np.abs(q[:, 1] - middle) < 0.13)]
        return hull_radius(np.stack([q[:, 0], q[:, 1] - middle], 1), angles)

    def gaiter(self):
        """A knitted tube round the neck, pushed together in soft rings inside the collar. His is drawn up over the nose; hers lies under the chin."""
        c, eye = self.J["neck_01"], (self.J["eye_l"] + self.J["eye_r"]) / 2
        n = 72
        a = np.linspace(0, 2 * np.pi, n, endpoint=False) - np.pi / 2
        front = 0.5 + 0.5 * np.cos(a + np.pi / 2)
        low = c[2] - 0.018
        soft = lambda k, seed: 2 * noise(np.stack([np.cos(a) * k, np.sin(a) * k, 0 * a + seed], 1), 0.8, seed) - 1
        rows = []
        if self.shut:
            # How high it is, how it tilts, where its middle is, how loose it lies and how much it is pushed together.
            for t in np.linspace(0, 1, 19):
                z = low + (eye[2] - 0.040 - low) * t
                tilt = -0.36 * ease(np.array([t]), 0.10, 0.85)[0]
                y = c[1] + (eye[1] + 0.064 - c[1]) * ease(np.array([t]), 0.0, 0.9)[0]
                r = self.head_ring(z, tilt, y, a)
                loose = 0.0045 + 0.0035 * ease(np.array([t]), 1.0, 0.86)[0] + 0.0085 * ease(np.array([t]), 0.62, 0.20)[0]
                rings = 0.0050 * np.sin(t * 27 + 0.9 * soft(1.0, 7) * 2) * ease(np.array([t]), 0.66, 0.40)[0]
                rows.append((z, tilt, y, np.minimum(r, 0.128) + loose + rings + 0.0045 * ease(front, 0.75, 0.95) * ease(np.array([t]), 0.98, 0.80)[0]))
            r = np.array([q[3] for q in rows])
            r = 0.25 * np.roll(r, 1, 1) + 0.5 * r + 0.25 * np.roll(r, -1, 1)
            r[1:-1] = 0.2 * r[:-2] + 0.6 * r[1:-1] + 0.2 * r[2:]
            at = lambda q, rr: np.stack([np.cos(a) * rr, q[2] + np.sin(a) * rr, q[0] + q[1] * np.sin(a) * rr], 1)
            rings = [at(q, rr) for q, rr in zip(rows, r)]
            # Its edge is a turned-in rib, and lies close over the nose.
            rings += [rings[-1] + V(0, 0, 0.0030) - 0.0016 * unit(rings[-1] - rings[-1].mean(0)), rings[-1] + V(0, 0, 0.0014) - 0.0042 * unit(rings[-1] - rings[-1].mean(0))]
            # The jaw goes with the head, and at the nape the cloth stretches.
            t = np.r_[np.linspace(0, 1, 19), 1, 1][:, None]
            follows = np.maximum(ease(t, 0.16, 0.46), ease(front, 0.45, 0.80)[None] * ease(t, -0.10, 0.14)).reshape(-1)
            share = lambda p: self.mix(p, follows, "head", "neck_01")
        else:
            top = 0.046 + 0.018 * (1 - front)
            for t in np.linspace(0, 1, 13):
                z = low + 0.050 * t
                y = c[1] - 0.026 * t
                r = np.minimum(self.head_ring(z, 0.0, y, a), 0.074)
                rr = r + 0.0125 + 0.0060 * np.sin(t * 17 + 1.1 * soft(1.0, 7) * 2) - 0.0075 * ease(np.array([t]), 0.84, 1.0)[0]
                rows.append(np.stack([np.cos(a) * rr, y + np.sin(a) * rr, low + top * t + 0.004 * soft(1.0, 9) * t], 1))
            rings = rows + [rows[-1] - V(0, 0, 0.010) - 0.010 * unit((rows[-1] - rows[-1].mean(0)) * V(1, 1, 0))]
            share = lambda p: self.mix(p, 0.72 + 0 * p[:, 0], "neck_01", "spine_03")
        q = sheet(rings, True, "gaiter", "ChestPlate", STUFF["knit"], share, self.paint_gaiter)
        q.told, q.matters = (c, eye, len(rings)), 1.4
        self.add(outward(q, V(0, c[1] - 0.03, 0) + V(0, 0, q.p[:, 2].mean())))

    # ---- the cap
    def crown_at(self, a, z):
        """A place on the cap's outside: how far round, from the right, and how high over its edge."""
        c, r, slope, high = self.crown
        m = np.interp(np.asarray(z) / high, *self.dome)
        rr = np.interp(np.asarray(a) % (2 * np.pi), self.around, r, period=2 * np.pi) * m
        y = np.sin(a) * rr
        return np.stack(np.broadcast_arrays(np.cos(a) * rr, c[1] + y, c[2] + z + slope * y), -1)

    def hat(self):
        """A field cap: six pieces of waxed cloth over a stiff band, soft on the top. The peak is stiff and short, and the flaps are filled and quilted."""
        h, J = self.P.head, self.J
        eye = (J["eye_l"] + J["eye_r"]) / 2
        c, slope = V(0, eye[1] + 0.084, eye[2] + 0.030), -0.05
        self.hat_line = (c, slope)
        q = h["p"]
        above = q[:, 2] - (c[2] + slope * (q[:, 1] - c[1]))
        k = np.abs(above) < 0.010
        n = 72
        self.around = np.linspace(0, 2 * np.pi, n, endpoint=False)
        r = hull_radius(np.stack([q[k][:, 0], q[k][:, 1] - c[1]], 1), self.around) + 0.0080
        high = above.max() + 0.034
        self.crown = (c, r, slope, high)
        self.dome = ((0.0, 0.14, 0.30, 0.46, 0.61, 0.74, 0.85, 0.925, 0.972, 1.0, 1.0), (1.0, 1.014, 1.016, 0.985, 0.920, 0.825, 0.690, 0.535, 0.36, 0.19, 0.03))
        self.hat_back = float(np.interp(np.pi / 2, self.around, r))
        head = self.bone(head=1)
        A = self.around
        soft = lambda k_, z: many(np.stack([np.cos(A) * k_, np.sin(A) * k_, 0 * A + z], 1), 0.7, 23, 2) - 0.5
        rows = [self.crown_at(A, 0.0) * V(0.94, 0.94, 1) + V(0, 0.06 * c[1], 0.012)]
        for z, m in zip(self.dome[0], self.dome[1]):
            ring = self.crown_at(A, z * high)
            if z >= 1.0:
                ring = V(0, c[1], 0) + (self.crown_at(A, 0.972 * high) - V(0, c[1], 0)) * V(m / 0.36, m / 0.36, 1) + V(0, 0, 0.0015)
            # The cloth has sunk a little between the seams and behind.
            slack = 0.0075 * ease(np.array([z]), 0.30, 0.75)[0] * soft(1.2, 1.7 * z)
            pieces = -0.0022 * np.abs(np.cos(3 * A)) ** 8 * ease(np.array([z]), 0.20, 0.5)[0]
            rows.append(ring + unit((ring - V(0, c[1], c[2] + 0.02)))* (slack + pieces)[:, None])
        q = outward(sheet(rows, True, "cap crown", "Helmet", STUFF["felt"], head, self.paint_crown), V(0, c[1], c[2] + 0.03))
        q.told, q.matters = (c, r, slope, high), 1.4
        self.add(q)
        self.peak(head)
        (self.flaps_down if self.shut else self.flaps_up)(head)
        self.goggles(head)

    def peak(self, w):
        """Something stiff between two layers, bent once across; it ends well over the eye."""
        s = np.linspace(-1, 1, 25)
        a = FRONT + s * np.radians(64)
        root = self.crown_at(a, 0.0045) - np.stack([np.cos(a), np.sin(a), 0 * a], 1) * 0.0030
        long = 0.071 * np.maximum(1 - np.abs(s) ** 2.3, 0) ** 0.62

        def at(t, o):
            y = long * t
            p = root + np.stack([0.10 * s * y, -y, -0.15 * y - 0.16 * y * y / 0.071 - (0.012 + 0.018 * t) * s * s * t], 1)
            return p + V(0, 0, o)
        rows = [at(t, 0.0022) for t in (0.0, 0.3, 0.6, 0.85, 0.97)] + [at(1.02, 0.0)] + [at(t, -0.0022) for t in (0.97, 0.7, 0.35, 0.0)]
        q = sheet(rows, False, "peak", "Helmet", STUFF["leather"], w, self.paint_peak)
        if normals_of(q.p, q.f)[:75, 2].mean() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        down = np.cumsum(np.r_[0, np.linalg.norm(np.diff(np.array(rows), axis=0), axis=2).max(1)])
        q.told, q.matters = (root[12], down[5]), 1.4
        self.add(q)

    def flaps_down(self, w):
        """Filled and sewn through in rows: over the ears down to the jaw, and shorter over the nape."""
        c, slope = self.hat_line
        at = [self.P.head] + [self.P.form("Hair")]
        first = np.cumsum([0] + [len(m["p"]) for m in at])
        skin = tree(np.concatenate([m["p"] for m in at]), np.concatenate([m["f"] + b for m, b in zip(at, first)]))
        turn = np.linspace(np.radians(56), np.radians(304), 73)
        side = np.degrees(np.minimum(turn, 2 * np.pi - turn))
        low = 0.018 + 0.092 * ease(side, 55, 80) * ease(side, 136, 108) + 0.072 * ease(side, 108, 136)
        way = np.stack([np.sin(turn), -np.cos(turn), 0 * turn], 1)
        edge = np.interp((turn - np.pi / 2) % (2 * np.pi), self.around, self.crown[1], period=2 * np.pi)

        def row(t, gap):
            z = c[2] + 0.010 - (low + 0.010) * t + slope * -np.cos(turn) * edge
            far = []
            for d, h in zip(way, z):
                hit = skin.ray_cast(Vector(V(0, c[1], h) + d * 0.17), Vector(-d), 0.17)
                far.append(np.hypot(hit[0][0], hit[0][1] - c[1]) if hit[0] is not None else np.nan)
            far = np.array(far)
            far = np.where(np.isnan(far), np.nanmedian(far), far)
            far = np.maximum(far, np.convolve(np.r_[[far[0]] * 4, far, [far[-1]] * 4], np.ones(9) / 9, "valid"))
            far = np.convolve(np.r_[[far[0]] * 3, far, [far[-1]] * 3], np.ones(7) / 7, "valid")
            # It comes out from under the band and does not stand wider than that.
            far = np.minimum(far, edge * (1.02 - 0.10 * t))
            return V(0, c[1], 0) + way * (far + gap)[:, None] + z[:, None] * V(0, 0, 1)
        fill = lambda t: 0.0085 * np.sin(np.pi * np.clip(t, 0.0, 0.94)) ** 0.5
        rows = [row(t, 0.0012) for t in (0.0, 0.5, 0.97)] + [row(1.0, 0.0040)] + [row(t, 0.0030 + fill(t)) for t in (0.95, 0.80, 0.60, 0.40, 0.20, 0.0)]
        q = sheet(rows, False, "flaps", "Helmet", STUFF["felt"], w, self.paint_flaps)
        out = q.p.reshape(len(rows), -1, 3)[5:9]
        if (normals_of(q.p, q.f).reshape(len(rows), -1, 3)[5:9] * (out - V(0, c[1], c[2])) * V(1, 1, 0)).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        q.carry = dict(side=np.tile(side, len(rows)), t=np.repeat([0.0, 0.5, 0.97, 1.0, 0.95, 0.80, 0.60, 0.40, 0.20, 0.0], len(turn)), out=np.repeat([0.0, 0.0, 0.0, 0.5, 1, 1, 1, 1, 1, 1], len(turn)))
        q.told, q.matters = (low, side), 1.4
        self.add(q)

    def flaps_up(self, w):
        """The same flaps turned up against the crown, and the strap that holds them there goes over the top."""
        turn = np.linspace(np.radians(58), np.radians(302), 73)
        a = turn - np.pi / 2
        side = np.degrees(np.minimum(turn, 2 * np.pi - turn))
        tall = 0.030 + 0.030 * ease(side, 56, 80) * ease(side, 136, 108) + 0.010 * ease(side, 108, 136)
        way = np.stack([np.cos(a), np.sin(a), 0 * a], 1)

        def row(t, gap):
            return self.crown_at(a, tall * t - 0.004) + way * (gap * ease(side, 56, 64) + 0.0010)[:, None]
        fill = lambda t: 0.0110 * np.sin(np.pi * np.clip(0.10 + 0.86 * t, 0, 1)) ** 0.5
        rows = [row(0.02, -0.0030)] + [row(t, 0.0030 + fill(t)) for t in (0.0, 0.22, 0.45, 0.70, 0.90)] + [row(1.0, 0.0050), row(0.96, 0.0005)]
        q = sheet(rows, False, "flaps", "Helmet", STUFF["felt"], w, self.paint_flaps)
        out = q.p.reshape(len(rows), -1, 3)[1:6]
        if (normals_of(q.p, q.f).reshape(len(rows), -1, 3)[1:6] * (out - V(0, self.hat_line[0][1], 0)) * V(1, 1, 0)).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        q.carry = dict(side=np.tile(side, len(rows)), t=np.repeat([0.02, 0.0, 0.22, 0.45, 0.70, 0.90, 1.0, 0.96], len(turn)), out=np.repeat([0.0, 1, 1, 1, 1, 1, 0.5, 0.0], len(turn)))
        q.told, q.matters = (tall, side), 1.4
        self.add(q)
        c, r, _, high = self.crown
        x = np.linspace(-1, 1, 27)
        lift = np.interp(np.abs(x), (0, 0.25, 0.5, 0.75, 0.9, 1.0), (1.0, 0.985, 0.90, 0.72, 0.58, 0.44)) * high
        b = np.where(x > 0, np.radians(12), np.pi - np.radians(12))
        path = self.crown_at(b, lift)
        path[13] = (path[12] + path[14]) / 2 + V(0, 0, 0.0005)
        no = unit(path - V(0, c[1], c[2] - 0.02))
        path = path + no * (0.0002 + 0.0130 * ease(np.abs(x), 0.80, 0.95))[:, None]
        self.add(ribbon(path, no, 0.016, 0.0026, "flap strap", "Helmet", STUFF["leather"], w, self.paint_strap))

    def goggles(self, w):
        """One pane in a frame of sheet with a soft rim behind it, pushed up on the brow over the peak, and its wide strap round the cap."""
        c, r, slope, high = self.crown
        n = 37
        s = np.linspace(-1, 1, n)
        a = FRONT + s * np.radians(41)
        lean = np.radians(30)
        out = np.stack([np.cos(a) * np.cos(lean), np.sin(a) * np.cos(lean), 0 * a + np.sin(lean)], 1)
        up = np.stack([-np.cos(a) * np.sin(lean), -np.sin(a) * np.sin(lean), 0 * a + np.cos(lean)], 1)
        middle = self.crown_at(a, 0.062) - out * 0.0015
        top = 0.0245 * np.maximum(1 - np.abs(s) ** 4.5, 0) ** 0.42
        # Room for the nose below.
        low = top * (1 - 0.34 * np.exp(-(s / 0.17) ** 2))
        ends = np.maximum(1 - np.abs(s) ** 6, 0) ** 0.5

        def at(h, o):
            return middle + up * (np.where(h > 0, top, low) * h)[:, None] + out * (o * (0.35 + 0.65 * ends) if o > 0 else o + 0 * ends)[:, None]
        rows = [at(h, o) for h, o in ((-1.0, -0.012), (-1.03, 0.007), (-0.97, 0.0150), (-0.82, 0.0185), (-0.68, 0.0165), (-0.36, 0.0195), (0.0, 0.0206), (0.36, 0.0195), (0.68, 0.0165), (0.82, 0.0185), (0.97, 0.0150), (1.03, 0.007), (1.0, -0.012))]
        q = sheet(rows, False, "goggles", "Helmet", STUFF["steel"], w, self.paint_goggles)
        if (normals_of(q.p, q.f).reshape(len(rows), n, 3)[2:-2] * out).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        q.carry = dict(s=np.tile(s, len(rows)), h=np.repeat([-1.1, -1.03, -0.97, -0.82, -0.68, -0.36, 0.0, 0.36, 0.68, 0.82, 0.97, 1.03, 1.1], n))
        q.matters = 1.9
        self.add(q)
        b = np.linspace(FRONT + np.radians(38), FRONT + 2 * np.pi - np.radians(38), 57)
        side = np.degrees(np.abs((b - np.pi / 2)))
        path = self.crown_at(b, 0.064 - 0.020 * ease(side, 140, 30))
        way = np.stack([np.cos(b), np.sin(b), 0 * b], 1)
        over = 0.0010 if self.shut else 0.0010 + 0.0120 * ease(side, 122, 108)
        no = unit(way + V(0, 0, 0.18))
        self.add(ribbon(path + way * np.broadcast_to(over, b.shape)[:, None], no, 0.025, 0.0030, "goggles strap", "Helmet", STUFF["canvas"], w, self.paint_strap)).matters = 1.2

    # ---- at the belt
    def at_belt(self, turn, down, out):
        """A place at the belt, so far round, so far down from it and so far out from the cloth there; and the way out."""
        z = self.cut.belt
        a, r, mid = self.ring_at(z, 0.0)
        _, low, _ = self.ring_at(z - 0.09, 0.0)
        rr = np.interp(turn, a, r) * (1 - down / 0.09) + np.interp(turn, a, low) * down / 0.09 + out
        return V(np.cos(turn) * rr, mid + np.sin(turn) * rr, z - down)

    def pouches(self):
        """Three pouches of waxed cloth, filled, each with a stiff lid that is drawn down with a strap: two in front of the right hip, one before the left."""
        w = self.bone(pelvis=0.85, spine_01=0.15)
        self.pouch_at = []
        for turn, size in ((FRONT - 0.62, (0.078, 0.112, 0.042)), (FRONT - 1.12, (0.104, 0.142, 0.054)), (FRONT + 0.98, (0.096, 0.132, 0.050))):
            turn = turn + 2 * np.pi * (turn < -np.pi / 2)
            top, low = self.at_belt(turn, -0.012, 0.008), self.at_belt(turn, size[1] - 0.012, 0.008)
            up = unit(top - low)
            out = V(np.cos(turn), np.sin(turn), 0)
            out = unit(out - (out @ up) * up)
            axes = np.array([np.cross(up, out), up, out])
            o = (top + low) / 2 + out * size[2] / 2

            def sag(q):
                q = q.copy()
                q[:, 0] *= 1 - 0.07 * ease(q[:, 1], -0.2, 1.0)
                q[:, 2] *= 1 - 0.22 * ease(q[:, 1], -0.3, 1.0) * (q[:, 2] > 0)
                q[:, 1] -= 0.05 * (1 - q[:, 0] ** 2) * ease(-q[:, 1], 0.3, 1)
                return q
            q = self.add(open_behind(rounded(size, (6, 6, 3), 8, "pouch", "Belt", STUFF["canvas"], w, o, axes, self.paint_pouch, bulge=0.007, shape=sag), out))
            q.told = (o, axes, size)
            lid = (size[0] + 0.008, size[1] * 0.52, size[2] * 0.86 + 0.010)
            at = o + up * (size[1] * 0.5 - lid[1] * 0.5 + 0.007) + out * 0.0015

            def lie(q):
                q = q.copy()
                q[:, 2] += 0.12 * ease(-q[:, 1], -0.6, 1.0) * (q[:, 2] > 0)
                q[:, 1] -= 0.16 * (1 - q[:, 0] ** 2) * ease(-q[:, 1], 0.2, 1) * (q[:, 2] > 0)
                return q
            q = self.add(open_behind(rounded(lid, (6, 4, 3), 8, "pouch lid", "Belt", STUFF["leather"], w, at, axes, self.paint_lid_, bulge=0.004, shape=lie), out))
            q.told = (at, axes, lid)
            self.box((0.022, 0.030, 0.0080), (2, 2, 1), "pouch latch", "Belt", w, at - up * lid[1] * 0.52 + out * (lid[2] / 2 + 0.0070), out, self.paint_latch, up=up)

    def flask(self):
        """A round flask in a sewn cover, behind the left hip; it hangs free and swings."""
        turn = 0.42
        top, low = self.at_belt(turn, 0.004, 0.034), self.at_belt(turn, 0.150, 0.038)
        up = unit(top - low)
        out = V(np.cos(turn), np.sin(turn), 0)
        w = self.bone(pelvis=1)
        self.bag_at = top + up * 0.012
        t = np.array([0.0, 0.02, 0.06, 0.16, 0.45, 0.72, 0.84, 0.90, 0.905, 0.93, 0.995, 1.0])
        r = np.array([0.55, 0.80, 0.94, 1.0, 1.0, 0.97, 0.80, 0.50, 0.40, 0.42, 0.42, 0.34]) * 0.046
        path = low + np.outer(t, top - low)
        q = tube(path, r, 20, "flask", "Belt", STUFF["canvas"], w, self.paint_flask, ref=out, squash=1.0)
        # It is flat toward the hip.
        k = (q.p - low) @ out
        q.p = q.p - np.outer(k * 0.26, out)
        q.told = (low, top)
        self.add(q)
        self.add(ribbon(spline([top + up * 0.020 - out * 0.026, top + out * 0.012 - up * 0.012, (top + low) / 2 + out * 0.0355, low + out * 0.0350 + up * 0.012, low - up * 0.004 + out * 0.012], 14),
                        spline([out + up, out + up * 0.6, out, out - up * 0.2, out - up], 14), 0.022, 0.0028, "flask strap", "Belt", STUFF["leather"], w, self.paint_strap))

    def bones(self):
        """The coat's, and those of the collar and the gaiter: they go with the neck, and stand on the chest when the head comes down to a weapon's sight and pushes them along (CollarBend in the rules)."""
        c = self.J["neck_01"]
        return super().bones() + [(n, "neck_01", c, c + V(0, 0, 0.1)) for n in ("collar", "gaiter")]

    def weights(self, form, names):
        super().weights(form, names)
        own = {"collar": "collar", "lapel": "collar", "collar tab": "collar", "gaiter": "gaiter"}.get(form.piece.name)
        if own:
            own, neck = names.index(own), names.index("neck_01")
            form.w[:, own], form.w[:, neck] = form.w[:, neck].copy(), 0
        if form.piece.name in ("flask", "flask strap"):
            form.w[:] = 0
            form.w[:, names.index("bag")] = 1

    def lamp(self):
        """A flat lamp on the left plate over the chest. Its light goes out from the pane on its underside and no other way."""
        self.sling_path = np.array([[0, 0, 9.0], [0, 0, 9.1]])          # nothing is carried over the shoulder
        at, out = self.on_cloth(V(0.098, self.cut.trunk.middle(np.array([self.J["spine_03"][2] + 0.05]))[0], self.J["upperarm_l"][2] - 0.052), V(0.12, -1, 0.15), 0.0105)
        self.box((0.040, 0.052, 0.022), (3, 3, 2), "lamp", "Harness", self.like(self.outer_form, at), at, out, self.paint_lamp)
        o, down = at + out * 0.013 - V(0, 0, 0.012), unit(unit(out * V(1, 1, 0)) - V(0, 0, 0.55))
        self.lamp_said = [round(float(x), 4) for x in (o[0], o[2], -o[1], down[0], down[2], -down[1])]

    # ---- the arm
    def guard(self):
        """A cuff of leather round the left forearm, laced shut on the inside, and on it a box of sheet with a small dull pane, held by two straps."""
        J = self.J
        a, b = J["lowerarm_l"], J["hand_l"]
        d = unit(b - a)
        e = self.up["lowerarm_l"]
        e = unit(e - (e @ d) * d)
        g = np.cross(d, e)
        L = np.linalg.norm(b - a)
        s0, s1 = 0.072, L - 0.026
        S, n = np.r_[s0, np.linspace(s0 + 0.007, s1 - 0.007, 13), s1], 48
        A = np.linspace(0, 2 * np.pi, n, endpoint=False)
        m = (s0 + s1) / 2 + 0.002
        r = np.interp(S, *self.bracer_at) + 0.0012
        R = np.repeat(r[:, None], n, 1) + 0.0010 * np.sin(3 * A + 0.6)[None]
        self.strap_at = [m - 0.034, m + 0.034]
        w = self.bone(lowerarm_l=1)
        q = self.add(self.tube_shell(a, d, e, g, S, R, 0.0026, "guard", "ArmGuards", STUFF["leather"], w, self.paint_cuff))
        q.told, q.matters = (a, d, e, g, s0, s1), 1.3
        size = (0.070, 0.104, 0.0240)
        top = float(np.interp(m, S, r))
        self.box(size, (4, 5, 2), "screen", "ArmGuards", w, a + m * d + e * (top + size[2] * 0.36), e, self.paint_box, up=d).matters = 2.0
        for z in self.strap_at:
            t = np.linspace(np.radians(38), np.radians(326), 25)
            way = np.cos(t)[:, None] * e + np.sin(t)[:, None] * g
            rr = float(np.interp(z, S, r)) + 0.0034 + 0.0070 * ease(np.abs(t - np.pi), np.radians(105), np.radians(146))
            self.add(ribbon(a + z * d + way * np.asarray(rr)[:, None], way, 0.021, 0.0024, "wrist strap", "ArmGuards", STUFF["canvas"], w, self.paint_strap))
        self.guard_end = a + (s0 + 0.004) * d + e * (float(np.interp(s0, S, r)) + 0.0085)
        self.box((0.024, 0.030, 0.0130), (2, 2, 1), "coupling", "ArmGuards", w, self.guard_end + 0.004 * d, e, self.paint_latch, up=d)

    # ---- the boots
    def shafts(self):
        """The boot's shaft: leather up over the half of the calf, turned down at the top, with two straps round it that lie so close that they are painted; their buckles sit on the outside. The trousers go down into it."""
        for s, x in (("l", 1), ("r", -1)):
            self.shaft(s, x)

    def shaft(self, s, x):
        J = self.J
        a, b = self.leg(s)
        d = unit(b - a)
        ahead = unit(V(J[f"ball_{s}"][0] - b[0], J[f"ball_{s}"][1] - b[1], 0))
        f = unit(ahead - (ahead @ d) * d)
        g = np.cross(d, f)
        L = np.linalg.norm(b - a)
        n = 48
        A = np.linspace(0, 2 * np.pi, n, endpoint=False)
        s0, s1 = 0.36 * L, L - 0.028
        S = np.r_[s0, s0 + 0.006, np.linspace(s0 + 0.020, s1 - 0.008, 14), s1]
        q = np.concatenate([self.P.under["p"], self.boot_tops[s]])
        R = self.shaft_thick(q[q[:, 0] * x > 0] - a, (d, f, g), A, S)
        w = self.bone(**{f"calf_{s}": 1})
        boot = next(q for q in self.pieces if q.name == "boot" and q.told[3] == x)
        inside = lambda p: self.in_shaft(p, a, (d, f, g), S, R)
        boot.p, boot.high = inside(boot.p), (inside(boot.high[0]), boot.high[1])
        boot = dict(p=boot.p, f=boot.f, w=boot.w)

        def sewn(p):
            on = ease((p - a) @ d, s0 + 0.62 * (s1 - s0), s1)[:, None]
            return four((1 - on) * w + on * carried(p, boot))
        # Its lower edge is only turned over: a hem that goes up again inside does not stand being made coarse.
        at = lambda z, r: a + z * d + (r * np.cos(A))[:, None] * f + (r * np.sin(A))[:, None] * g
        rows = [at(S[0] + 0.001, R[0] - 0.0030)] + [at(z, r) for z, r in zip(S, R)] + [at(S[-1] + 0.0010, R[-1] - 0.0022)]
        q = sheet(rows, True, "shaft", "Boots", STUFF["leather"], sewn, self.paint_shaft)
        faced(q, a, d, slice(None))
        q.told, q.matters = (a, d, f, g, s0, s1, x), 1.2
        self.add(q)
        self.tucked(a, d, f, g, x, S, R, 0 * A)
        # The top is turned down: a band that stands off a little at its lower edge.
        z = s0 + np.array([0.004, -0.0035, -0.0010, 0.020, 0.038, 0.052, 0.0535, 0.050])
        o = np.array([-0.001, 0.0010, 0.0050, 0.0072, 0.0085, 0.0100, 0.0082, 0.0050])
        dip = 0.007 * np.cos(A - 0.4 * x) * np.array([0, 0, 0, 0.3, 0.7, 1, 1, 1])[:, None]
        thick = lambda where: np.array([np.interp(q_, S, R[:, i]) for i, q_ in enumerate(where)])
        rows = [a + (zz + dd)[:, None] * d + (thick(zz + dd) + oo)[:, None] * (np.cos(A)[:, None] * f + np.sin(A)[:, None] * g) for zz, oo, dd in zip(z, o, dip)]
        q = sheet(rows, True, "shaft fold", "Boots", STUFF["leather"], w, self.paint_fold)
        faced(q, a, d, slice(2 * n, 5 * n))
        q.matters = 1.2
        self.add(q)
        out = V(x, 0, 0)
        side = np.arctan2(out @ g, out @ f)
        for z in (0.36, 0.84):
            zz = s0 + z * (s1 - s0)
            r = thick(np.full(n, zz))
            way = np.cos(side) * f + np.sin(side) * g
            at = a + zz * d + way * (np.interp(side % (2 * np.pi), np.r_[A, 2 * np.pi], np.r_[r, r[0]]) + 0.0024)
            self.box((0.026, 0.026, 0.0075), (2, 2, 1), "boot buckle", "Boots", sewn(at[None])[0], at, way, self.paint_buckle, up=d)

    def shaft_thick(self, rel, frame, A, S):
        """How far out the shaft is at each height and all round: close to what is in it, and even."""
        d, f, g = frame
        t = rel @ d
        waves = np.column_stack([np.ones(len(A))] + [h(i * A) for i in (1, 2) for h in (np.cos, np.sin)])
        R = []
        for z in S:
            k = np.abs(t - z) < 0.014
            r = hull_radius(np.stack([rel[k] @ f, rel[k] @ g], 1), A)
            even = waves @ np.linalg.lstsq(waves, r, rcond=None)[0]
            R.append(even + max((r - even).max(), 0) * 0.7)
        u = (S - S[0]) / (S[-1] - S[0])
        R = np.stack([np.polyval(np.polyfit(u, np.array(R)[:, i], 3), u) for i in range(len(A))], 1) + 0.0062
        # It has sunk into soft rings above the ankle, where it bends.
        sunk = ease(u, 0.52, 0.70) * ease(u, 1.0, 0.90)
        R += (0.0034 * np.sin(u * 46)[:, None] * (0.7 + 0.3 * np.cos(A))[None] + 0.0030) * sunk[:, None]
        # It opens a little over the instep, and its lower end goes with the boot that it is sewn to.
        R += 0.0030 * ease(u, 0.88, 1.0)[:, None]
        return R

    def in_shaft(self, p, a, frame, S, R):
        """What is inside the shaft is drawn in, or its coarse form would come through at the heel."""
        d, f, g = frame
        n, s1 = R.shape[1], S[-1]
        rel = p - a
        t = rel @ d
        away = rel - np.outer(t, d)
        k = (np.arctan2(rel @ g, rel @ f) % (2 * np.pi)) / (2 * np.pi) * n
        at = np.clip(np.interp(t, S, np.arange(len(S))), 0, len(S) - 1).astype(int)
        most = R[at, np.round(k).astype(int) % n] - 0.0030 - 0.0080 * ease(t, s1 + 0.004, s1 - 0.012)
        far = np.linalg.norm(away, axis=1)
        less = np.minimum(1, most / np.maximum(far, 1e-6))
        return p - away * ((1 - less) * ease(t, s1 + 0.008, s1 - 0.004))[:, None]

    # ---- on the skirt
    def pocket(self):
        """A large patch pocket on each thigh, filled a little, with a flap over it."""
        h = self.hung["skirt"]
        nu, nv = SKIRT
        a = np.tile(np.linspace(FRONT - OVERLAP, FRONT + 2 * np.pi + OVERLAP, nu), nv)
        t = np.repeat(np.linspace(0, 1, nv), nu)
        p, f = h["p"], h["f"]
        n_ = normals_of(p, f)
        mid = self.cut.trunk.middle(np.array([self.cut.belt]))[0]
        n_ = n_ * np.sign((n_ * (p - V(0, mid, 0)) * V(1, 1, 0)).sum(1))[:, None]
        flat = lambda x, y: np.stack([x, y, 0 * x], 1)
        for s in (1, -1):
            m = FRONT + s * 1.02 + (0 if s > 0 else 2 * np.pi)
            for name, (y0, y1), half, high, cells in (("skirt pocket", (0.215, 0.590), 0.092, 0.0125, (11, 11)), ("skirt flap", (0.165, 0.305), 0.096, 0.0060, (11, 6))):
                u, v = (a - m) * 0.245 / half, (t - (y0 + y1) / 2) / ((y1 - y0) / 2)
                X, Y = [k.reshape(-1) for k in np.meshgrid(np.linspace(-1, 1, cells[0]), np.linspace(-1, 1, cells[1]))]
                near = (np.abs(u) < 2.2) & (np.abs(v) < 2.8)
                got = carried(flat(X, Y), dict(p=flat(np.where(near, u, 9), np.where(near, v, 9)), f=f[near[f].all(1)], w=np.column_stack([p, n_, a, t, h["w"]])))
                e = np.minimum(1 - np.abs(X), 1 - np.abs(Y))
                rise = high * ease(e, 0.0, 0.30) * (0.80 + 0.20 * ease(Y, -0.6, 0.5)) + (0.0090 * ease(Y, -1.0, -0.2) if name == "skirt flap" else 0.0)
                q = Piece(name, "ChestPlate", STUFF["wax"], got[:, :3] + got[:, 3:6] * (0.0014 + rise)[:, None], grid(cells[0], cells[1], False), got[:, 8:], paint=self.paint_pocket)
                if (normals_of(q.p, q.f) * got[:, 3:6]).sum() < 0:
                    q.f = q.f[:, ::-1]
                q.high = (q.p, q.f)
                q.uv = (np.stack([X * half, Y * (y1 - y0) / 2 * (self.cut.belt - self.cut.hem)], 1))[q.f]
                q.atlas = q.uv
                q.carry = dict(u=X, v=Y, angle=got[:, 6], down=got[:, 7])
                q.flap, q.without = ease(got[:, 7], 0.1, 1.0), ("LegGuards", "Boots")
                q.told = (half, (y1 - y0) / 2 * (self.cut.belt - self.cut.hem), name)
                self.add(q)

    from hunter_paint import (paint_coat, paint_skirt, paint_hem, paint_trousers, paint_front, paint_collar, paint_lapel, paint_tab, paint_gaiter, paint_crown, paint_peak, paint_flaps, paint_goggles, paint_strap, paint_yoke,
                              paint_buckle, paint_pouch, paint_lid_, paint_flask, paint_cuff, paint_box, paint_boot, paint_sole_edge, paint_shaft, paint_fold, paint_pocket, paint_roll)
