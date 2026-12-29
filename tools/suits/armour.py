"""
The combat suits' kit: the parts that every weight class is put together from, each cut from the person who wears it. A suit is a list of these parts; see suit_light.py, suit_medium.py and suit_heavy.py, and the table in
docs/superpowers/specs/2026-12-25-combat-suits-design.md.

Under all of them is the same padded cloth, closed from the collar to the gloves, and what is worn outside is hung on that. What is on the head is in heads.py. Angles are told in degrees from straight ahead, more than nought to the
person's left on the trunk and the head, and to the outside on a leg; on an arm from its outside, more than nought toward the front.
"""
import suit_coat
import suit_hunter
from suit_hunter import *  # noqa: F401,F403
from suit_coat import FRONT, SLIT, STUFF
from plates import *  # noqa: F401,F403
from heads import Heads
from armour_paint import Painted

KIT = dict(triangles=dict(coat=500, trousers=800, gloves=360, boot=180, tail=260), sole=0.026)
TRUNK_ROWS = 0.010
# Under these the cloth is left out, but for so much along their edges: the coat's under the trunk's and the arms' plates, and the trousers' under the thighs' and the shins'.
STIFF = {"coat": (("breastplate", "backplate", "belly", "carrier front", "carrier back"), ("shoulder plate", "upper arm plate", "forearm plate")), "trousers": (("thigh plate", "thigh side"), ("shin plate", "shin side"))}
GOES_ON = (0.022, 0.014)
# How far from the hand's joint the glove's ring sits.
CUFF = 0.014
# It takes its bones from the coat's skirt, and so its name begins as that does.
TAIL = "skirt tail"
# The packs: how far over the belt they begin and how near the shoulders they end, how wide and deep they are, what they are made of, and how much is taken off their edges and corners.
PACKS = {"light": (0.150, -0.035, 0.215, 0.090, "canvas", 0.016, 0.0), "hard": (0.140, -0.035, 0.215, 0.090, "shell", 0.014, 0.026), "medium": (0.110, -0.010, 0.250, 0.100, "shell", 0.014, 0.030), "heavy": (0.060, 0.075, 0.350, 0.150, "shell", 0.026, 0.050)}
# On which side, how thick and how long.
BOTTLES = {"light": ((-1, 0.034, 0.215),), "hard": ((-1, 0.034, 0.215),), "medium": ((-1, 0.038, 0.250), (1, 0.038, 0.250)), "heavy": ()}
# The cloth is filled in channels, so far apart and so deep; at a joint it is drawn into rings that open and close, for what is blown up does not bend by itself.
CHANNEL, SEAM, RING, RAISED = 0.058, 0.0030, 0.0200, 0.0032
# How far over the cloth a strap round a leg lies.
STRAP = 0.0050
# How thick the filling is on a limb, how much is left of what the cloth had in width besides, and how much of what it does by itself at a bent joint.
FILLED, LOOSE, BUNCHED = {"coat": 0.013, "trousers": 0.008}, 0.25, 0.35
SEAT = 0.085          # so far out from the middle the seat of the trousers is one filled piece, with no furrow in it


def evened(p, e, times):
    """The same form without its small folds, and no thinner: it is drawn together and let out again."""
    for _ in range(times):
        p = drawn(drawn(p, e, 1, 0.60), e, 1, -0.62)
    return p


def lifts(*of):
    """How much farther out each column of a plate stands, evenly down it."""
    return lambda s, t: np.interp(s, np.linspace(-1, 1, len(of)), of)


def goes_with(path, source, but=(), bone=None, share=1.0):
    """The bones of what lies along a line: those of what is under the line there, the same all across, and even along it. What is broad would tear if each point of it asked for itself."""
    path = np.asarray(path, float)
    w = carried(path, source)
    w[:, list(but)] = 0
    w /= np.maximum(w.sum(1, keepdims=True), 1e-6)
    for _ in range(4):
        q = np.pad(w, ((1, 1), (0, 0)), "edge")
        w = (q[:-2] + 2 * q[1:-1] + q[2:]) / 4
    if bone is not None:
        w = share * w + (1 - share) * np.asarray(bone)[None]
    t = np.linspace(0, len(path) - 1, 20 * len(path))
    line = np.stack([np.interp(t, np.arange(len(path)), path[:, i]) for i in range(3)], 1)

    def told(p):
        at = t[np.array([((line - q) ** 2).sum(1).argmin() for q in p])]
        i = np.minimum(at.astype(int), len(path) - 2)
        k = (at - i)[:, None]
        return four(w[i] * (1 - k) + w[i + 1] * k)
    return told


class Limb:
    """A leg or an arm as a rod with cloth on it: how far out the cloth is, so far along and so far round."""

    def __init__(self, suit, joints, ahead, side, points_):
        self.a, b = suit.J[joints[0]], suit.J[joints[1]]
        self.long = np.linalg.norm(b - self.a)
        self.d = unit(b - self.a)
        self.f = unit(ahead - (ahead @ self.d) * self.d)
        g = np.cross(self.d, self.f)
        self.g = g if g @ side > 0 else -g
        rel = points_ - self.a
        t = rel @ self.d
        self.places = t, np.arctan2(rel @ self.g, rel @ self.f), np.hypot(rel @ self.f, rel @ self.g)
        self.t = np.linspace(-0.02, self.long + 0.02, 24)
        self.ring = np.linspace(0, 2 * np.pi, 48, endpoint=False)
        waves = np.column_stack([np.ones(48)] + [h(i * self.ring) for i in (1, 2, 3) for h in (np.cos, np.sin)])
        self.r, self.tight = [], []
        for z in self.t:
            far = np.abs(t - z)
            k = far < max(0.016, np.sort(far)[24])
            r = hull_radius(np.stack([rel[k] @ self.f, rel[k] @ self.g], 1), self.ring)
            self.tight.append(r)
            even = waves @ np.linalg.lstsq(waves, r, rcond=None)[0]
            self.r.append(even + np.maximum(r - even, 0).max())
        self.r, self.tight = np.array(self.r), np.array(self.tight)
        for _ in range(3):
            q = np.pad(self.r, ((1, 1), (0, 0)), "edge")
            self.r = np.maximum(0.25 * q[:-2] + 0.5 * q[1:-1] + 0.25 * q[2:], self.r - 0.001)

    def far(self, t, turn, tight=False):
        """What is stiff stands clear of every fold; a strap is drawn tighter round them."""
        rows = np.array([np.interp(turn % (2 * np.pi), np.r_[self.ring, 2 * np.pi], np.r_[r, r[0]]) for r in (0.75 * self.tight + 0.25 * self.r if tight else self.r)])
        return float(np.interp(t, self.t, rows))

    def near(self, t, turn):
        """How far out the cloth itself is just there, a little over its middle: beside a joint what clears every fold hangs out in the air."""
        along, round_, r = self.places
        off = np.maximum(np.abs(along - t) / 0.014, np.abs((round_ - turn + np.pi) % (2 * np.pi) - np.pi) / 0.32)
        return float(np.percentile(r[off < max(1, np.sort(off)[6])], 60))

    def way(self, turn):
        return np.cos(turn) * self.f + np.sin(turn) * self.g

    def at(self, t, turn, gap, tight=False):
        """A place on it, and the way out there; the angle in degrees."""
        turn = np.radians(turn)
        return self.a + t * self.d + (self.far(t, turn, tight) + gap) * self.way(turn), self.way(turn)


class Suit(Heads, Painted, suit_hunter.Suit):
    turned_down = False
    swell = 0.0         # how much thicker the filled cloth is than on the others
    # How many millimetres farther out than on the coat each body holds a weapon's butt, with the weapon up and let down; then, where the chest is deep, how many degrees less a weapon that is let down is turned in across it, and how many millimetres nearer to the neck one that is up is held, past the plates on the arm. Measured in the game with --stock-check.
    stock = {"man": [0.0, 0.0], "woman": [0.0, 0.0]}
    CHANNEL = CHANNEL
    parts = ()          # what the suit is made of: the names of the methods below, in the order that they are put on

    def __init__(self, P, cache):
        super().__init__(P, cache)
        self.spec = dict(KIT, triangles={k: self.many(P, k, v) for k, v in KIT["triangles"].items()})
        self.eye = (self.J["eye_l"] + self.J["eye_r"]) / 2
        self.head_middle = V(0, self.eye[1] + 0.084, self.eye[2])
        self.hat_line = (self.head_middle + V(0, 0, 0.03), -0.05)
        self.lamp_said = []
        self.bag_at = V(0, 0, 1)

    def make(self):
        self.cloth()
        for part in self.parts:
            name, *how = (part,) if isinstance(part, str) else part
            getattr(self, name)(*how)
        self.painted_over()
        return self.pieces

    def told_wear(self, wear, piece):
        """On plates too somebody has on as much as is painted: their chalk and their scuffs are as soft as a cloth's."""
        return super().told_wear(wear, self.pieces[0])

    def measures(self, forms):
        """What the client has to know. All hair is in the helmet. The breath comes through what is before the mouth: the cloth there, or a jaw of plate; an aerial is not something to keep a weapon clear of."""
        told = suit_coat.Suit.measures(self, [m for m in forms if m.piece.name != "antenna"]) | {"hair": 0.0, "stock": self.stock[self.P.who]}
        if getattr(self, "sealed", False):
            return told | {"sealed": True}
        lips = self.eye[2] - 0.068
        front = lambda p: min((p[(np.abs(p[:, 0]) < 0.020) & (np.abs(p[:, 2] - lips) < h), 1].min(initial=9.0) for h in (0.012, 0.030)))
        over = front(self.P.head["p"]) - min(front(q.p) for q in self.pieces if q.name in ("neck cloth", "jaw"))
        return told | {"mouthOver": round(1000 * float(over), 1)}

    def bones(self):
        """Only a tail hangs loose; nothing swings at the hip."""
        return [b for b in super().bones() if b[0].startswith("skirt")] if any(q.name == TAIL for q in self.pieces) else []

    def weights(self, form, names):
        if form.piece.name == TAIL:
            super().weights(form, names)
        else:
            form.w = np.hstack([form.w, np.zeros((len(form.w), len(names) - form.w.shape[1]))])
        if form.piece.name == "trousers":
            # The thighs touch, and a point of one of them that has been moved a little may have got its bones from the other: between the legs it would be a web.
            at = {n: i for i, n in enumerate(names)}
            for own, other, x in (("_l", "_r", 1), ("_r", "_l", -1)):
                pairs = [(at[n], at[n[:-2] + own]) for n in names if n.endswith(other) and n[:-2] + own in at]
                k = ease(form.p[:, 0] * x, 0.003, 0.018)
                for i, j in pairs:
                    form.w[:, j] += k * form.w[:, i]
                    form.w[:, i] *= 1 - k

    def covered(self, piece):
        """The cloth goes on a little under what is stiff, and no farther: with a raised arm or a bent knee it would come through. Under the belt the coat ends."""
        p, f = piece.p, piece.f
        gone = np.zeros(len(f), bool)
        if piece.name not in STIFF:
            return gone
        n = normals_of(p, f)
        for names, goes_on in zip(STIFF[piece.name], GOES_ON):
            plates = [(q.p, q.f) for q in self.pieces if q.name in names]
            if plates:
                gone |= (self.far_under(tree(*together(plates)), p, n) > goes_on)[f].all(1)
        if piece.name != "coat":
            # At the hip the plates stand off the thigh when it is lifted, and one sees in under them.
            return gone & (p[f][..., 2] < self.J["thigh_l"][2] - 0.135).all(1)
        below = (p[:, 2] < self.cut.belt - 0.013) & (self.P.share(piece.w, *ARMS) < 0.3)
        past = np.zeros(len(p), bool)
        for s in "lr":
            a, b = self.J[f"lowerarm_{s}"], self.J[f"hand_{s}"]
            past |= (np.sign(p[:, 0]) == np.sign(b[0])) & ((p - b) @ unit(b - a) > -CUFF + 0.004)
        return gone | below[f].any(1) | past[f].any(1)

    @staticmethod
    def far_under(over, p, n):
        """How far each point of a cloth is from where it is seen beside what lies over it; nought for one that is seen."""
        under = np.array([over.ray_cast(Vector(q - m * 0.004), Vector(m), 0.050)[0] is not None for q, m in zip(p, n)])
        bare, far = p[~under], np.zeros(len(p))
        k = np.nonzero(under)[0]
        for part in np.array_split(k, max(len(k) // 400, 1)):
            far[part] = np.sqrt(((p[part][:, None] - bare[None]) ** 2).sum(2).min(1))
        return far

    def add(self, piece):
        self.pieces.append(piece)
        return piece

    def thin(self, piece, count, reach=0.004):
        piece.count, piece.reach = count, reach
        return piece

    # ---- under all
    def cloth(self):
        """Padded cloth on the trunk, the arms and the legs."""
        self.drawn_in()
        self.fitted()
        c, k = self.hung["coat"], self.hung["trousers"]
        if self.swell:
            self.swollen(c, k)
        for name, slot, stuff in (("coat", "ChestPlate", "wool"), ("trousers", "LegGuards", "wool")):
            h = self.hung[name]
            piece = Piece(name, slot, STUFF[stuff], h["p"], h["f"], h["w"], high=(h["p"], h["f"]), count=self.spec["triangles"][name])
            getattr(self, "told_" + name)(piece, h)
            piece.keys = self.keys.get(name, {})
            self.add(piece)
        self.outer_form = {i: np.concatenate([c[i], k[i] + (len(c["p"]) if i == "f" else 0)]) for i in ("p", "f", "w")}
        self.outer = tree(self.outer_form["p"], self.outer_form["f"])
        self.trunk_told()
        for q in self.pieces:
            self.filled(q)

    def fitted(self):
        """What the cloth was hung as was cut wide, for a coat. A filled suit is cut to its wearer: its folds are ironed out, and on arms and legs it lies as far out as its filling is thick."""
        U = self.P.under
        body = tree(U["p"], U["f"])
        for name in ("coat", "trousers"):
            h = self.hung[name]
            e = edges_of(h["f"])
            p = evened(h["p"], e, 90)
            if name == "trousers":
                self.parted(p, h["w"])
            on = ease(self.P.share(h["w"], *ARMS), 0.75, 0.97) if name == "coat" else ease(p[:, 2], self.J["thigh_l"][2] - 0.06, self.J["thigh_l"][2] - 0.16)
            thick = np.full(len(p), FILLED[name])
            if name == "trousers":
                # Into the boots they go flat.
                thick = np.interp(p[:, 2], self.J["calf_l"][2] - V(0.13, 0.07), V(0.002, FILLED[name]))
            for i in np.nonzero(on > 0.01)[0]:
                at, n, _, _ = body.find_nearest(Vector(p[i]))
                gap = (Vector(p[i]) - at).dot(n)
                p[i] += np.array(n) * ((thick[i] - gap) * (1 - LOOSE if gap > thick[i] else 1) * on[i])
            if name == "trousers":
                self.seated(p)
            p = evened(p, e, 12)
            h["p"] = self.joined(p, h["w"], e) if name == "trousers" else p
            h["n"] = normals_of(h["p"], h["f"])
            self.keys[name] = {k: BUNCHED * drawn(off, e, 10) for k, off in self.keys.get(name, {}).items()}

    def parted(self, p, w):
        """Each leg on its own side of the middle: they were hung close together and have come to rest a little in over each other."""
        left, right = (self.P.share(w, *(f"{b}_{x}" for b in ("thigh", "calf", "foot"))) for x in "lr")
        x = np.where(left > right, 1, -1)
        least = 0.013 * ease(p[:, 2], self.J["thigh_l"][2] - 0.125, self.J["thigh_l"][2] - 0.165)
        p[:, 0] = np.where(p[:, 2] < self.J["thigh_l"][2] - 0.125, x * np.maximum(p[:, 0] * x, least), p[:, 0])

    def joined(self, p, w, e):
        """Where the legs meet, one even arch: pinched together there, the cloth would lie in rags between the thighs."""
        self.parted(p, w)
        under = self.J["thigh_l"][2] - 0.105
        k = (ease(np.abs(p[:, 0]), 0.075, 0.025) * ease(np.abs(p[:, 2] - under), 0.095, 0.045))[:, None]
        for _ in range(80):
            p = p + k * (drawn(p, e, 1) - p)
        return p

    def seated(self, p):
        """The seat goes straight across from one side to the other: filled cloth does not follow the body in there."""
        crotch = self.J["thigh_l"][2] - 0.10
        for z in np.arange(crotch - 0.01, self.cut.belt, 0.004):
            row = np.nonzero((np.abs(p[:, 2] - z) <= 0.002) & (p[:, 1] > 0) & (np.abs(p[:, 0]) < SEAT))[0]
            if len(row) > 3:
                back = np.sort(p[row, 1])[-3]
                p[row, 1] += np.maximum(back - p[row, 1], 0) * ease(np.abs(p[row, 0]), SEAT, 0.03) * ease(z, crotch - 0.01, crotch + 0.03)

    def swollen(self, coat, trousers):
        """Thicker filling: not at the wrists, the neck, the feet and where the boots' shafts go over it."""
        J = self.J
        for h in (coat, trousers):
            p, arm = h["p"], self.P.share(h["w"], *ARMS)
            hand = np.min([np.linalg.norm(p - J[f"hand_{s}"], axis=1) for s in "lr"], 0)
            on = np.maximum(ease(hand, 0.05, 0.13) * ease(arm, 0.3, 0.7), 0.7 * (1 - ease(arm, 0.3, 0.7)))
            on *= ease(p[:, 2], self.cut.neck, self.cut.neck - 0.07) * ease(p[:, 2], J["calf_l"][2] - 0.14, J["calf_l"][2] - 0.02)
            e = edges_of(h["f"])
            p = p + drawn(normals_of(p, h["f"]), e, 6) * (self.swell * on)[:, None]
            h["p"] = self.joined(p, h["w"], e) if h is trousers else p
            h["n"] = normals_of(h["p"], h["f"])

    def filled(self, q):
        """The cloth's channels and rings, in its fine form alone."""
        p, f = q.high
        J, n = self.J, normals_of(p, f)
        arm = self.P.share(q.w, *ARMS)
        rise = np.zeros(len(p))
        for limb, x in ((limb, x) for limb in (("upperarm", "lowerarm", "hand"), ("thigh", "calf", "foot")) for x in ("l", "r")):
            chain = [J[f"{b}_{x}"] for b in limb]
            far, _, _ = self.P.limb(p, chain)
            bend, long = np.linalg.norm(chain[1] - chain[0]), sum(np.linalg.norm(b - a) for a, b in zip(chain, chain[1:]))
            on = (np.sign(p[:, 0]) == (1 if x == "l" else -1)) * (ease(arm, 0.35, 0.75) if limb[0] == "upperarm" else ease(p[:, 2], J["thigh_l"][2] - 0.02, J["thigh_l"][2] - 0.09)) * ((q.name == "coat") == (limb[0] == "upperarm"))
            ring = ease(np.abs(far - bend), 0.085, 0.060)
            channel = -SEAM * np.exp(-(((far % CHANNEL) - CHANNEL / 2) / 0.0045) ** 2)
            rise += on * ease(far, long, long - 0.05) * (ring * RAISED * np.sin(far / RING * 2 * np.pi) + (1 - ring) * channel)
        trunk = ease(arm, 0.35, 0.05) * (q.name == "coat")
        rise += trunk * -SEAM * np.exp(-((((p[:, 2] - self.cut.belt) % CHANNEL) - CHANNEL / 2) / 0.0045) ** 2) * ease(p[:, 2], self.cut.neck - 0.02, self.cut.neck - 0.06)
        q.high = (p + n * rise[:, None], f)

    def trunk_told(self):
        """How far out the cloth is round the trunk, at all heights."""
        self.trunk_z = np.arange(self.cut.belt - 0.20, self.J["upperarm_l"][2] + 0.035, TRUNK_ROWS)
        rows = [self.ring_at(z, 0.0, band=0.012) for z in self.trunk_z]
        self.trunk_turn = np.linspace(-np.pi, np.pi, 129)
        r = np.array([np.interp(self.trunk_turn, a + np.pi / 2, q, period=2 * np.pi) for a, q, _ in rows])
        for _ in range(3):
            q = np.pad(r, ((1, 1), (0, 0)), "edge")
            r = np.maximum(0.25 * q[:-2] + 0.5 * q[1:-1] + 0.25 * q[2:], r - 0.001)
        self.trunk_r = r
        # A stiff plate goes straight over a hollow, and is the same on everybody: from the belly up over the breast it is a line drawn taut.
        z = self.trunk_z
        k = np.nonzero((z > self.cut.belt + 0.06) & (z < self.J["upperarm_l"][2] + 0.012))[0]
        self.trunk_taut = r.copy()
        for j in range(r.shape[1]):
            top = []
            for i in k:
                while len(top) > 1 and (r[top[-1], j] - r[top[-2], j]) * (i - top[-1]) <= (r[i, j] - r[top[-1], j]) * (top[-1] - top[-2]):
                    top.pop()
                top.append(i)
            self.trunk_taut[k, j] = np.interp(k, top, r[top, j])

    def trunk_at(self, z, turn, gap, taut=False):
        """A place outside the cloth of the trunk, so many degrees from ahead, and the way out there."""
        t = (np.radians(turn) + np.pi) % (2 * np.pi) - np.pi
        i = np.clip(np.interp(z, self.trunk_z, np.arange(len(self.trunk_z))), 0, len(self.trunk_z) - 1.001)
        far = self.trunk_taut if taut else self.trunk_r
        r = np.interp(t, self.trunk_turn, far[int(i)]) * (1 - i % 1) + np.interp(t, self.trunk_turn, far[int(i) + 1]) * (i % 1) + gap
        out = V(np.sin(t), -np.cos(t), 0)
        return V(0, float(self.cut.trunk.middle(np.array([z]))[0]), z) + out * r, out

    def limb(self, joint, following, with_=()):
        """A limb with the cloth and what else is told by name on it."""
        s = joint[-1]
        k = self.P.share(self.outer_form["w"], joint) > (0.5 if "arm" in joint else 0.30)
        p = [self.outer_form["p"][k]] + [q.p for q in self.pieces if q.name in with_ and np.sign(q.p[:, 0].mean()) == (1 if s == "l" else -1)]
        arm = "arm" in joint
        return Limb(self, (joint, following), self.up[joint] if arm else V(0, -1, 0), V(0, -1, 0) if arm else V(1 if s == "l" else -1, 0, 0), np.concatenate(p))

    # ---- plates
    def on_trunk(self, what, sheet, w, gap=0.010, turned_=0.0, taut=False, **more):
        """A plate on the trunk. Its sheet is rows of a height and from where to where round it, its columns, and how far those stand out."""
        return self.plate_on(lambda z, turn, out: self.trunk_at(z, turn + turned_, out, taut), what, sheet, w, gap, wide=0.17, **more)

    def on_limb(self, limb, what, sheet, w, gap=0.008, **more):
        return self.plate_on(limb.at, what, sheet, w, gap, **more)

    def plate_on(self, place, what, sheet, w, gap, wide=0.09, **more):
        """A plate where place says, of what it is called, its slot and its stuff."""
        name, slot, stuff = what
        rows, columns, lift = sheet
        s = np.asarray(columns, float)
        low, ways = [], []
        for i, (t, lo, hi) in enumerate(rows):
            turn = (lo + hi) / 2 + s * (hi - lo) / 2
            # From one column to the next it is flat, and may not cut into what is round under it.
            flat = np.interp(np.arange(len(s)), np.arange(len(s) - 1) + 0.5, wide * (1 / np.cos(np.radians(np.minimum(np.diff(turn), 80)) / 2) - 1))
            raised = lift(s, i / max(len(rows) - 1, 1))
            got = [place(t, a, gap + b + c) for a, b, c in zip(turn, flat, raised)]
            low.append([p for p, _ in got])
            ways.append([o for _, o in got])
        return self.add(pressed((name, slot, STUFF[stuff]), np.array(low), w, out=np.array(ways), **more))

    def strap(self, what, place, w, gap=0.0060, points_=9, cloth=0.5):
        """A strap round the back of a limb, from one edge of its plate to the other. It lies on the cloth, and goes where that goes. What is its name and its slot; its place is the limb, how far down it, from where to where round it, and how wide it is."""
        limb, t, turns, wide = place
        turn = np.linspace(*turns, points_)
        # A thigh swells when it is lifted.
        got = [limb.at(t, a, gap, True) for a in turn]
        # Its ends go with the plate and the rest with the cloth; nothing of the other leg.
        other = [i for i, b in enumerate(self.P.names) if b.endswith("_r" if limb.a[0] > 0 else "_l")]
        share = cloth + (1 - cloth) * np.sin(np.linspace(0, np.pi, points_))[:, None] ** 0.5
        own = goes_with(np.array([p for p, _ in got]), self.outer_form, other, w, share)
        return self.add(band([p for p, _ in got], [o for _, o in got], wide, 0.0026, (*what, STUFF["rubber"]), own))

    def all_over(self, but=()):
        """What lies outermost by now: the cloth and every part on it."""
        some = [q for q in self.pieces if q.name not in ("coat", "trousers", "gloves", TAIL, *but)]
        forms = [(self.outer_form["p"], self.outer_form["f"])] + [(q.p, q.f) for q in some]
        p, f = together(forms)
        return tree(p, f), dict(p=p, f=f, w=np.concatenate([self.outer_form["w"]] + [q.w for q in some]))

    # ---- the chest
    def carrier(self):
        """What the light class wears on the trunk: a stiff padded front and back of canvas, joined over the shoulders and at the sides. It carries, and stops a splinter."""
        J, up, belt = self.J, self.J["upperarm_l"][2], self.cut.belt
        w = lambda p: self.mix(p, ease(p[:, 2], belt + 0.26, belt + 0.08) * 0.75, "spine_01", "spine_03")
        lo = belt + 0.105
        side = (-1, -0.62, -0.25, 0.25, 0.62, 1)
        quilt = lambda u, v, e: 0.0045 * ease(e, 0.0, 0.016) - 0.0024 * np.exp(-((np.abs(u) - 0.052) / 0.0030) ** 2) * ease(e, 0.008, 0.016)
        self.on_trunk(("carrier front", "ChestPlate", "canvas"), ([(up - 0.010, -16, 26), (up - 0.050, -26, 36), (up - 0.115, -40, 46), (up - 0.165, -62, 62), (lo + 0.050, -64, 64), (lo, -56, 56)], side, lifts(0, 0.006, 0.010, 0.010, 0.006, 0)), w, gap=0.012, taut=True, relief=quilt)
        self.on_trunk(("carrier back", "ChestPlate", "canvas"), ([(up + 0.000, -26, 26), (up - 0.060, -36, 36), (up - 0.165, -60, 60), (lo + 0.050, -64, 64), (lo, -56, 56)], side, lifts(0, 0.005, 0.007, 0.007, 0.005, 0)), w, gap=0.010, turned_=180, taut=True, relief=quilt)
        for z in (lo + 0.040, lo + 0.090):
            for x in (1, -1):
                got = [self.trunk_at(z, x * a, 0.015) for a in np.linspace(58, 122, 4)]
                self.add(band(np.array([p for p, _ in got]), np.array([o for _, o in got]), 0.030, 0.0030, ("side strap", "ChestPlate", STUFF["rubber"]), w))
        self.shoulder_straps()

    def shoulder_straps(self, stands=0.0140, wide=0.046):
        """What carries the front and the back: a broad strap over each shoulder, close to the neck."""
        up, neck = self.J["upperarm_l"][2], self.J["neck_01"][1]
        over, form = self.all_over(("collar", "neck cloth"))
        for x in (1, -1):
            a, b = self.trunk_at(up - 0.052, x * 27, 0.010)[0], self.trunk_at(up - 0.066, 180 - x * 24, 0.010)[0]
            path = spline([a, V(x * 0.124, (a[1] + neck) / 2 - 0.025, up + 0.026), V(x * 0.134, neck + 0.010, up + 0.055), V(x * 0.122, neck + 0.070, up + 0.028), b], 26)
            way = path - np.stack([0 * path[:, 0], np.full(len(path), neck), np.full(len(path), up - 0.12)], 1)
            on, no = laid(path, over, way, stands, even=40)
            on, no = on[::3], no[::3]
            q = self.add(band(on, no, wide, 0.0055, ("shoulder strap", "Harness", STUFF["canvas"]), goes_with(on, form)))
            q.matters = 1.1
            i = 1
            self.add(case(("strap latch", "Harness", STUFF["steel"]), (0.056, 0.026, 0.011), on[i] + no[i] * 0.009, no[i], self.like(form, on[i]), up=on[i + 1] - on[i - 1], chamfer=0.003, extras=[block((0.020, 0.030, 0.006), (0, 0, 0.004))]))

    def breastplate(self, heavy=False):
        """The chest's plate: a flat field down its middle between slanting sides, with cut corners. It is cut away at the right shoulder, for that is where a stock goes."""
        up, belt = self.J["upperarm_l"][2], self.cut.belt
        lo = belt + (0.150 if heavy else 0.165)
        w = self.bone(spine_03=0.8, spine_02=0.2)
        grow = 0.012 if heavy else 0.0
        rows = [(up + 0.006 + grow, -17, 25), (up - 0.030, -29, 38), (up - 0.100, -42, 47), (up - 0.160, -53, 53), (lo + 0.036, -53, 53), (lo, -41, 41)]
        deep = np.array([0.000, 0.008, 0.013, 0.013, 0.017, 0.016]) + (np.array([0.004, 0.010, 0.016, 0.018, 0.016, 0.010]) if heavy else 0)
        out = lifts(0.0, 0.007, 0.011, 0.011, 0.007, 0.0)
        q = self.on_trunk(("breastplate", "ChestPlate", "shell"), (rows, (-1, -0.60, -0.26, 0.26, 0.60, 1), lambda s, t: out(s, t) + np.interp(t, np.linspace(0, 1, 6), deep) * (1 - 0.25 * np.abs(s) ** 2)), w, gap=0.012 + grow * 0.5, taut=True, rim=0.016, flange=0.010,
                          bolts=[(x, y, 0.0062) for x in (-0.118, 0.118) for y in (0.140, 0.215)] + [(-0.036, 0.018, 0.0062), (0.052, 0.018, 0.0062)], grooves=[(((-0.062, 0.03), (-0.062, 0.21), (-0.030, 0.243)), 0.0028, 0.0018), (((0.062, 0.03), (0.062, 0.21), (0.030, 0.243)), 0.0028, 0.0018)])
        self.breast_low = lo
        return q

    def backplate(self, heavy=False):
        """The same behind, simpler: a pack lies over it."""
        up, lo = self.J["upperarm_l"][2], self.cut.belt + (0.150 if heavy else 0.165)
        rows = [(up + 0.010, -26, 26), (up - 0.030, -38, 38), (up - 0.150, -56, 56), (lo + 0.030, -56, 56), (lo, -36, 36)]
        self.on_trunk(("backplate", "ChestPlate", "shell"), (rows, (-1, -0.45, 0.45, 1), lifts(0, 0.010, 0.010, 0)), self.bone(spine_03=0.8, spine_02=0.2), gap=0.012, turned_=180, taut=True, rim=0.014, flange=0.010, bolts=[(x, y, 0.0062) for x in (-0.115, 0.115) for y in (0.03, 0.20)])
        w = self.bone(spine_03=0.8, spine_02=0.2)
        for z in (lo + 0.045, lo + 0.100):
            for x in (1, -1):
                got = [self.trunk_at(z, x * a, 0.015) for a in np.linspace(50, 130, 5)]
                self.add(band(np.array([p for p, _ in got]), np.array([o for _, o in got]), 0.032, 0.0032, ("side strap", "ChestPlate", STUFF["rubber"]), w))
        if not heavy:
            # On the heavy suit it is the collar that joins them.
            self.shoulder_straps(0.0140, 0.050)

    def belly(self, count=2, wide=44):
        """Bands across the belly, each a little under the one above: so one can bend."""
        top, low = self.breast_low, self.cut.belt + 0.030
        step = (top - low) / count
        for i in reversed(range(count)):
            z1 = top - i * step + 0.016
            z0 = top - (i + 1) * step
            s = (i + 0.5) / count
            w = self.bone(spine_01=0.35 + 0.35 * s, spine_02=0.50 - 0.35 * s, pelvis=0.15 * (1 + 0 * s))
            # The two lines down the breastplate go on over them, and the lowest is cut like the breastplate's own lower edge.
            long, last = z1 - z0, 16 if i == count - 1 else 8
            self.on_trunk(("belly", "ChestPlate", "shell"), ([(z1, -wide + 5, wide - 5), (z1 - 0.012, -wide, wide), (z0 + 0.016, -wide, wide), (z0, -wide + last, wide - last)], (-1, -0.60, -0.26, 0.26, 0.60, 1), lambda s_, t, k=i: lifts(0, 0.004, 0.007, 0.007, 0.004, 0)(s_, t) + 0.009 * t), w / w.sum(),
                          gap=0.007 + 0.0015 * (count - i), rim=0.012, flange=0.007, bolts=[(-0.085, 0.030, 0.005), (0.085, 0.030, 0.005)], grooves=[(((x, 0.0), (x, long * 0.60), (x * 0.70, long)), 0.0028, 0.0018) for x in (-0.050, 0.050)])

    def groin(self, heavy=False):
        """A plate that hangs from the belt before the body, narrow enough to run in."""
        z = self.cut.belt - 0.024
        long = 0.170 if heavy else 0.140
        self.on_trunk(("groin plate", "LegGuards", "shell"), ([(z, -25, 25), (z - 0.035, -27, 27), (z - long + 0.040, -21, 21), (z - long, -12, 12)], (-1, -0.36, 0.36, 1), lambda s, t: lifts(0, 0.008, 0.008, 0)(s, t) + 0.004 + 0.010 * t), self.bone(pelvis=1), gap=0.010, rim=0.010, flange=0.008,
                      bolts=[(-0.050, 0.022, 0.0056), (0.050, 0.022, 0.0056)])

    def instrument(self, at=(0.115, 0.004), heavy=False):
        """What tells of air, heat and cells: a box on the chest, a little to the left, with one small pane and three keys. The hoses go into it from its two ends."""
        up = self.J["upperarm_l"][2]
        z = up - at[0]
        over, form = self.all_over()
        p = self.trunk_at(z, 0, 0.0)[0] + V(at[1], 0, 0)
        hit = over.ray_cast(Vector(p + V(0, -0.4, 0)), Vector((0, 1, 0)), 0.6)
        p = np.array(hit[0])
        n = np.array(hit[1])
        n = unit((n if n[1] < 0 else -n) * V(0.3, 1, 0.7))
        size = V(0.158, 0.088, 0.046)
        o = p + n * (size[2] / 2 - 0.004)
        keys = [knob(0.0062, 0.005, (0.056, y, size[2] / 2 - 0.001)) for y in (0.022, 0.002, -0.018)]
        more = [block((0.074, 0.046, 0.004), (-0.020, 0.006, size[2] / 2), 0.0012), block((0.060, 0.034, 0.006), (-0.020, 0.006, size[2] / 2 - 0.0008), 0.0006), block((0.100, 0.007, 0.004), (-0.004, -0.031, size[2] / 2), 0.0010),
                block((0.012, 0.050, 0.030), (0.081, 0, -0.002), 0.003), block((0.012, 0.050, 0.030), (-0.081, 0, -0.002), 0.003)]
        self.add(case(("instrument", "ChestPlate", STUFF["steel"]), size, o, n, self.like(form, p), chamfer=0.008, taper=(0.95, 0.90), extras=[*more, *keys], round_=0.0025))
        axes = self.pieces[-1].told[1]
        left = 1 if axes[0][0] > 0 else -1
        self.ports = {x: (o + axes[0] * left * x * 0.082, axes[0] * left * x) for x in (1, -1)}
        self.instrument_at = o, axes, size

    # ---- arms
    def shoulder(self, s, size=1.0, layers=1):
        """A cap over the shoulder that goes with the arm, and under it, on the heavy suit, more of them down the arm. Its inner edge rises before the neck."""
        limb = self.limb(f"upperarm_{s}", f"lowerarm_{s}")
        flat = limb.far
        reach = 0.115
        big = layers > 1

        def place(t, turn, gap):
            a = np.radians(turn)
            if t >= 0.045:
                return limb.at(t, turn, gap)
            # Over the joint it closes like a dome.
            u = (0.045 - t) / reach
            r = (flat(0.045, a) + gap) * np.sqrt(max(1 - u * u, 0.0))
            return limb.a + t * limb.d + r * limb.way(a), unit(limb.way(a) * np.sqrt(max(1 - u * u, 0.04)) - limb.d * u)
        w = self.bone(**{f"upperarm_{s}": 0.8, f"clavicle_{s}": 0.2})
        # Where the stock goes there is less of it, and least of what stands far out.
        front = 1.0 if s == "l" else 0.44 if big else 0.62
        turn = 92 if big else 82
        columns = (-1, -0.62, -0.24, 0.24, 0.62, 1)
        n = np.linspace(0, 1, 5)
        rows = [(-0.030, -30, 30 * front), (-0.010, -turn * 0.72, turn * 0.72 * front), (0.040, -turn, turn * front), (0.092 * size, -turn, turn * front), (0.122 * size, -turn * 0.62, turn * 0.62 * front)]
        for i in reversed(range(1, layers)):
            t0 = 0.092 * size + 0.040 * (i - 1) - 0.012
            share = self.bone(**{f"upperarm_{s}": 1})
            self.on_limb(limb, ("shoulder lame", "ShoulderGuards", "shell"), ([(t0, -turn * 0.90, turn * 0.90 * front), (t0 + 0.034, -turn * 0.94, turn * 0.94 * front), (t0 + 0.062, -turn * 0.62, turn * 0.62 * front)], columns,
                         lambda c, t, k=i: lifts(0, 0.006, 0.010, 0.010, 0.006, 0)(c, t) + 0.014 * t), share, gap=0.026 - 0.004 * i, rim=0.012, flange=0.007, bolts=[(-0.075, 0.028, 0.0052), (0.075 * front, 0.028, 0.0052)])
        if big:
            # So large that its corners would be counted near at hand.
            rows, columns = spline(rows, 9), spline(np.array(columns)[:, None], 11)[:, 0]
        self.plate_on(place, ("shoulder plate", "ShoulderGuards", "shell"), (rows, columns, lambda c, t: lifts(0, 0.007, 0.011, 0.011, 0.007, 0)(c, t) + np.interp(t, n, (0.004, 0.012, 0.012, 0.014, 0.022) if big else (0.0, 0.003, 0.004, 0.006, 0.010))), w, 0.030 if big else 0.012, rim=0.013, flange=0.009,
                      bolts=[(-0.085, 0.085, 0.0062), (0.085 * front, 0.085, 0.0062), (0.0, 0.028, 0.0056)], grooves=[(((-0.030, 0.045), (-0.030, 0.150)), 0.0026, 0.0016), (((0.030, 0.045), (0.030, 0.150)), 0.0026, 0.0016)])
        if layers == 1:
            self.strap(("shoulder band", "ShoulderGuards"), (limb, 0.080 * size, (turn * front - 6, 360 - turn + 6), 0.026), self.bone(**{f"upperarm_{s}": 1}))

    def upper_arm(self, s):
        """A narrow plate on the outside of the upper arm, below the shoulder's."""
        limb = self.limb(f"upperarm_{s}", f"lowerarm_{s}")
        L, w = limb.long, self.bone(**{f"upperarm_{s}": 1})
        self.on_limb(limb, ("upper arm plate", "ArmGuards", "shell"), ([(0.120, -46, 46), (0.134, -56, 56), (L - 0.082, -52, 52), (L - 0.066, -38, 38)], (-1, -0.36, 0.36, 1), lifts(0, 0.006, 0.006, 0)), w, gap=0.007, rim=0.010, flange=0.007, bolts=[(0, 0.060, 0.005)])
        self.strap(("arm band", "ArmGuards"), (limb, L - 0.100, (48, 312), 0.022), w)

    def elbow(self, s, soft=False):
        """A cap over the elbow's point, that goes with the forearm."""
        a, b, c = (self.J[f"{n}_{s}"] for n in ("upperarm", "lowerarm", "hand"))
        point = unit(b - (a + (c - a) * ((b - a) @ (c - a)) / ((c - a) @ (c - a))) + V(0, 0.004, 0))
        self.cap_on(("elbow", "ArmGuards"), (f"lowerarm_{s}", f"hand_{s}"), point, (0.030, 0.078), 64, soft)

    def knee(self, s, soft=False):
        """A cap over the knee. It goes mostly with the shin, as the kneecap does, and stays before the joint when that is bent."""
        self.cap_on(("knee", "LegGuards"), (f"calf_{s}", f"foot_{s}"), V(0, -1, 0), (0.060, 0.088), 62, soft)

    def cap_on(self, what, bones, point, reach, wide, soft):
        """A cap on a bent joint, of its name and its slot, and the bones after and past the joint: along the limb below it lies close, and past the joint it closes like a dome, so that the joint turns in it whatever it is bent to."""
        (name, slot), (joint, following) = what, bones
        limb = self.limb(joint, following)
        ahead = np.degrees(np.arctan2(point @ limb.g, point @ limb.f))
        up, down = reach
        first, closes = 0.012, 0.85 if "arm" in joint else 0.60

        def place(t, turn, gap):
            a = np.radians(ahead + turn)
            r = np.mean([limb.near(max(t, first), a + b) for b in (-0.15, 0, 0.15)]) + gap
            if t >= first:
                return limb.a + t * limb.d + r * limb.way(a), limb.way(a)
            # It does not close wholly: a thigh is thicker than the knee it goes in under, when that is bent.
            u = min((first - t) / r * closes, 0.97)
            return limb.a + first * limb.d + r * (np.sqrt(1 - u * u) * limb.way(a) - u * limb.d), unit(np.sqrt(1 - u * u) * limb.way(a) - u * limb.d)
        rows = [(-up, -wide * 0.62, wide * 0.62), (-up * 0.66, -wide * 0.92, wide * 0.92), (0.0, -wide, wide), (down * 0.55, -wide, wide), (down, -wide * 0.62, wide * 0.62)]
        most = 0.003 if soft else 0.006
        # A bent joint draws its cloth in and shows its point halfway between the two bones; what sat on the lower one alone would slide down it.
        w = self.bone(**{joint: 0.7, joint.replace("lower", "upper").replace("calf", "thigh"): 0.3})
        if soft:
            how = dict(relief=lambda u, v, e: 0.004 * ease(e, 0.0, 0.014) - 0.0022 * np.exp(-((v % 0.030 - 0.015) / 0.0022) ** 2) * ease(e, 0.012, 0.018))
        else:
            how = dict(flange=0.008, bolts=[(-0.040, (up + down) * 0.66, 0.0056), (0.040, (up + down) * 0.66, 0.0056)], grooves=[(((x, 0.024), (x, up + down - 0.014)), 0.0026, 0.0016) for x in (-0.020, 0.020)])
        self.plate_on(place, (f"{name} pad" if soft else f"{name} cap", slot, "rubber" if soft else "shell"), (rows, (-1, -0.62, -0.24, 0.24, 0.62, 1), lambda c, t: lifts(0, most, most * 1.6, most * 1.6, most, 0)(c, t)), w, 0.006 if soft else 0.009 if slot == "LegGuards" else 0.006, wide=0.06, rim=0.011, **how)
        # A hard cap is held by the cloth's own ring at the joint; only a pad is strapped on.
        if soft:
            self.strap((f"{name} strap", slot), (limb, down - (0.006 if "arm" in joint else 0.014), (ahead + wide * 0.72, ahead + 360 - wide * 0.72), 0.022), self.bone(**{joint: 1}), cloth=0.5 if "arm" in joint else 0.15)

    def forearm(self, s, heavy=False, straps=2):
        """The plate on the outside of a forearm."""
        limb = self.limb(f"lowerarm_{s}", f"hand_{s}")
        L, w = limb.long, self.bone(**{f"lowerarm_{s}": 1})
        wide = 84 if heavy else 66
        self.on_limb(limb, ("forearm plate", "ArmGuards", "shell"), ([(0.060, -wide + 14, wide - 14), (0.080, -wide, wide), (L - 0.062, -wide + 6, wide - 6), (L - 0.036, -wide + 22, wide - 22)], (-1, -0.52, -0.18, 0.18, 0.52, 1), lambda c, t: lifts(0, 0.005, 0.009, 0.009, 0.005, 0)(c, t) + heavy * 0.016 * (1 - t) ** 2), w,
                     gap=0.008 + 0.002 * heavy, rim=0.010 + 0.012 * heavy, flange=0.007, bolts=[(-0.034, 0.030, 0.005), (0.034, 0.030, 0.005)])
        for t in (0.100, L - 0.076)[2 - straps:]:
            self.strap(("arm band", "ArmGuards"), (limb, t, (wide - 8, 368 - wide), 0.022), w)

    def cuffs(self):
        """The rings that the gloves are locked to: the suit is tight there too."""
        for s in "lr":
            limb = self.limb(f"lowerarm_{s}", f"hand_{s}")
            r = max(float(np.interp(limb.long - 0.022, limb.t, limb.r.mean(1))), 0.030) + 0.0035
            at = limb.a + limb.d * (limb.long - CUFF)
            self.add(turned(("cuff ring", "Gloves", STUFF["steel"]), [(-0.013, r - 0.003), (-0.011, r + 0.003), (-0.002, r + 0.004), (0.002, r + 0.0015), (0.011, r + 0.003), (0.013, r - 0.004)], at, limb.d, self.bone(**{f"lowerarm_{s}": 0.6, f"hand_{s}": 0.4}), sides=(12, 60), soft=1,
                            extras=[block((0.016, 0.030, 0.008), (0, 0, 0), 0.0015)(at + limb.way(0.6) * (r + 0.003), np.array([np.cross(limb.d, limb.way(0.6)), limb.d, limb.way(0.6)]))]))

    def wrist(self, plated_=False):
        """The arm's instrument: a box with a pane, held to the left forearm by two bands."""
        limb = self.limb("lowerarm_l", "hand_l")
        w, L = self.bone(lowerarm_l=1), limb.long
        t = L * 0.60
        lift = 0.012 if plated_ else 0.0
        p, out = limb.at(t, 8, 0.012 + lift)
        size = V(0.074, 0.112, 0.026)
        z = size[2] / 2
        more = [block((0.052, 0.066, 0.004), (0, 0.012, z), 0.0012), block((0.044, 0.056, 0.006), (0, 0.012, z - 0.001), 0.0006)] + [block((0.012, 0.009, 0.004), (x, -0.036, z), 0.0010) for x in (-0.017, 0, 0.017)] + [block((0.012, 0.040, 0.010), (0.040, 0.020, -0.004), 0.002)]
        self.add(case(("screen", "ArmGuards", STUFF["steel"]), size, p, out, w, up=limb.d, chamfer=0.006, taper=(0.92, 0.95), extras=more, round_=0.0022))
        for z in (t - 0.040, t + 0.040):
            self.strap(("wrist strap", "ArmGuards"), (limb, z, (30, 346), 0.024), w, 0.003 + lift * 0)
        self.wrist_at = p, out, limb

    # ---- legs
    def thigh(self, s, heavy=False, straps=(0.240,)):
        """The thigh's plate, ahead and outside. It begins below the fold of the groin, or it would lie as a shelf in the lap of one who kneels. On the right one the holster lies on its outer edge."""
        limb = self.limb(f"thigh_{s}", f"calf_{s}")
        w, L = self.bone(**{f"thigh_{s}": 1}), limb.long
        # Who kneels turns the thigh in, and then a plate that ends ahead is a lid on it: only the holster keeps the right one from going round to the side.
        lo, hi = (-52, 60) if heavy else (-28, 74) if s == "r" else (-22, 102)
        self.off_the_hip(limb, ("thigh plate", "LegGuards", "shell"), ([(0.122, lo + 24, hi - 26), (0.146, lo + 4, hi - 8), (L * 0.56, lo, hi), (L - 0.128, lo + 8, hi - 10), (L - 0.105, lo + 24, hi - 28)], (-1, -0.55, -0.10, 0.45, 1), lifts(0, 0.005, 0.009, 0.006, 0)), w, gap=0.010 + 0.005 * heavy, radius=Limb.near, rim=0.012 + 0.008 * heavy,
                     flange=0.009, bolts=[(-0.056, 0.045, 0.0058), (0.058, 0.045, 0.0058), (0.055, 0.135, 0.0058)], grooves=[(((-0.004, 0.024), (-0.004, 0.128), (0.026, 0.158)), 0.0026, 0.0016)])
        if heavy:
            self.side_plate(limb, "thigh side", (0.060, L - 0.090), (58, 138), w)
            hi = 138
        for t in straps:
            self.strap(("thigh strap", "LegGuards"), (limb, t, (hi - 8, lo + 368), 0.034), w, STRAP, cloth=1.0)

    def off_the_hip(self, limb, what, sheet, w, gap, radius=Limb.far, **more):
        """A plate on a limb that does not widen with what is over it: at the hip it would stand out like a bowl."""
        def place(t, turn, gap):
            a = np.radians(turn)
            return limb.a + t * limb.d + (radius(limb, max(t, 0.125), a) + gap) * limb.way(a), limb.way(a)
        return self.plate_on(place, what, sheet, w, gap, **more)

    def side_plate(self, limb, name, reach, turns, w):
        """The housing down the outside of the heavy leg, which the frame's bar lies in."""
        (a, b), (lo, hi) = reach, turns
        self.off_the_hip(limb, (name, "LegGuards", "shell"), ([(a, lo + 18, hi - 18), (a + 0.024, lo, hi), (b - 0.024, lo, hi), (b, lo + 18, hi - 18)], (-1, -0.45, 0.45, 1), lifts(0, 0.010, 0.010, 0)), w, gap=0.014, rim=0.018, flange=0.007, bolts=[(x, y, 0.0052) for x in (-0.036, 0.036) for y in (0.032, 0.150)])

    def shin(self, s, heavy=False, straps=(0.200,)):
        """The shin's plate: a ridge down its middle, from under the knee out over the boot."""
        limb = self.limb(f"calf_{s}", f"foot_{s}", ("shaft", "shaft fold"))
        w, L = self.bone(**{f"calf_{s}": 1}), limb.long
        wide = 80 if heavy else 74
        self.on_limb(limb, ("shin plate", "LegGuards", "shell"), ([(0.092, -wide * 0.62, wide * 0.62), (0.116, -wide, wide), (L * 0.56, -wide, wide), (L - 0.080, -wide * 0.86, wide * 0.86), (L - 0.052, -wide * 0.45, wide * 0.45)], (-1, -0.55, -0.16, 0.16, 0.55, 1), lifts(0, 0.007, 0.015, 0.015, 0.007, 0)), w,
                     gap=0.008 + 0.008 * heavy, rim=0.012 + 0.010 * heavy, flange=0.008, bolts=[(-0.050, 0.030, 0.0056), (0.050, 0.030, 0.0056), (-0.044, 0.200, 0.0056), (0.044, 0.200, 0.0056)])
        last = wide
        if heavy:
            self.side_plate(limb, "shin side", (0.080, L - 0.070), (74, 146), w)
            last = 146
        for t in straps:
            self.strap(("shin strap", "LegGuards"), (limb, t, (last - 6, 366 - wide), 0.034), w, STRAP)

    def frame(self, s):
        """What bears the heavy suit: a bar down the outside of each leg with a motor at the hip, the knee and the ankle, so that the weight goes past the one who wears it."""
        x = 1 if s == "l" else -1
        calf = self.limb(f"calf_{s}", f"foot_{s}", ("shaft", "shaft fold", "shin side"))
        side = V(x, 0, 0)
        joint = self.J[f"thigh_{s}"][2]
        # A plate at the hip carries the first of them. It hangs from the belt, and the thigh's own goes free under it.
        self.on_trunk(("hip plate", "LegGuards", "shell"), ([(self.cut.belt - 0.026, x * 90 - 34, x * 90 + 34), (joint + 0.020, x * 90 - 36, x * 90 + 36), (joint - 0.020, x * 90 - 24, x * 90 + 24)], (-1, -0.45, 0.45, 1), lambda c, t: lifts(0, 0.008, 0.008, 0)(c, t) + 0.010 * t), self.bone(pelvis=1), gap=0.012, rim=0.014, flange=0.008)
        hip = self.trunk_at(joint + 0.040, x * 90, 0.040)[0]
        knee, foot = calf.at(0.012, 90, 0.004)[0], calf.at(calf.long - 0.062, 90, 0.012)[0]
        for p, bone, r, deep in ((hip, "pelvis", 0.056, 0.050), (knee, f"calf_{s}", 0.050, 0.046), (foot, f"calf_{s}", 0.036, 0.034)):
            axis = unit(side + V(0, 0.05, 0))
            self.add(turned(("motor", "LegGuards", STUFF["steel"]), [(-deep * 1.10, r * 0.60), (-deep * 0.55, r * 0.86), (deep * 0.12, r), (deep * 0.34, r * 0.94), (deep * 0.45, r * 0.62), (deep * 0.45, 0.001)], p, axis, self.bone(**{bone: 1}), sides=(12, 56), soft=2,
                            extras=[disc(p + axis * deep * 0.44 + unit(V(0, np.cos(a), np.sin(a))) * r * 0.72, axis, 0.0050, 0.003) for a in np.arange(6) * np.pi / 3] + [disc(p + axis * deep * 0.45, axis, r * 0.34, 0.004, 24)]))
        thigh = self.limb(f"thigh_{s}", f"calf_{s}", ("thigh side",))
        # The thigh's bar is bent, to lie close to the housing.
        bend = thigh.at(thigh.long * 0.50, 92, 0.014)[0]
        for a, b, bone in ((hip, bend, f"thigh_{s}"), (bend, knee, f"thigh_{s}"), (knee, foot, f"calf_{s}")):
            way = b - a
            long = np.linalg.norm(way)
            n = unit(side - (side @ unit(way)) * unit(way))
            self.add(case(("frame bar", "LegGuards", STUFF["steel"]), (0.050, long - (0.0 if a is bend or b is bend else 0.070), 0.028), (a + b) / 2 + n * 0.001, n, self.bone(**{bone: 1}), up=way, chamfer=0.005, back=True, extras=[block((0.024, long * 0.52, 0.008), (0, 0, 0.013), 0.002)], cut=0.012))

    def feet(self, plate=False):
        """Boots with a laced shaft and straps, and on the heavier suits a plate over the instep and the toes."""
        n = len(self.pieces)
        self.boots()
        self.shafts()
        kinds = {"sole": 60, "sole under": 24, "shaft": 120, "shaft fold": 56, "boot buckle": None}
        for q in self.pieces[n:]:
            if q.name in kinds and kinds[q.name]:
                self.thin(q, kinds[q.name])
        gone = ("dial", "boot buckle") if plate else ("dial",)
        self.pieces[n:] = [q for q in self.pieces[n:] if q.name not in gone]
        for s in "lr":
            if plate:
                self.instep(s)
                continue
            limb = self.limb(f"calf_{s}", f"foot_{s}", ("shaft",))
            first, last = 0.36 * limb.long, limb.long - 0.028
            for t in (0.36, 0.84):
                self.strap(("boot strap", "Boots"), (limb, first + t * (last - first), (0, 360), 0.024), self.bone(**{f"calf_{s}": 1}), 0.002)

    def instep(self, s):
        """A plate over the instep."""
        x = 1 if s == "l" else -1
        boot = next(q for q in self.pieces if q.name == "boot" and q.told[3] == x)
        limb = Limb(self, (f"foot_{s}", f"ball_{s}"), V(0, 0, 1), V(x, 0, 0), boot.p)
        L = limb.long
        self.on_limb(limb, ("instep plate", "Boots", "shell"), ([(0.030, -40, 40), (0.044, -62, 62), (L - 0.016, -64, 64), (L + 0.002, -46, 46)], (-1, -0.45, 0.45, 1), lifts(0, 0.005, 0.005, 0)), self.bone(**{f"foot_{s}": 1}), gap=0.006, rim=0.010, flange=0.006, bolts=[(0, 0.020, 0.005)])

    # ---- what is carried
    def belts(self):
        """A broad belt with a flat clasp."""
        n = len(self.pieces)
        self.belt()
        for q in self.pieces[n:]:
            if q.name == "belt":
                self.thin(q, 90)
            if q.name == "clasp":
                q.count = 24
        self.pieces[n:] = [q for q in self.pieces[n:] if q.name != "belt end"]

    def pouches(self, turns=((-34, 0.070, 0.105, 0.040), (-62, 0.082, 0.128, 0.050), (52, 0.090, 0.120, 0.048))):
        """Pouches on the belt, filled, each with a stiff lid and a latch."""
        w = self.bone(pelvis=0.85, spine_01=0.15)
        for turn, x, y, z in turns:
            top, out = self.trunk_at(self.cut.belt + 0.016, turn, 0.013)
            low, _ = self.trunk_at(self.cut.belt + 0.016 - y, turn, 0.017)
            up = unit(top - low)
            o = (top + low) / 2 + out * z / 2
            lid = [block((x * 1.02, y * 0.40, z * 0.96), (0, y * 0.315, 0.004), 0.003), block((0.022, 0.034, 0.008), (0, y * 0.10, z / 2 + 0.002), 0.002)]
            self.add(case(("pouch", "Belt", STUFF["canvas"]), (x, y, z), o, out, w, up=up, chamfer=0.010, taper=(0.94, 0.95), extras=lid, round_=0.004))

    def pocket(self):
        """A filled pocket with a lid on the outside of the left thigh."""
        limb = self.limb("thigh_l", "calf_l")
        p, out = limb.at(0.215, 78, 0.012)
        x, y, z = 0.118, 0.150, 0.034
        lid = [block((x * 1.00, y * 0.34, 0.012), (0, y * 0.31, z / 2 + 0.001), 0.004), *(block((0.018, 0.026, 0.008), (s * x * 0.27, y * 0.12, z / 2 + 0.002), 0.002) for s in (1, -1))]
        self.add(case(("thigh pocket", "LegGuards", STUFF["canvas"]), (x, y, z), p, out, self.bone(thigh_l=1), up=-limb.d, chamfer=0.012, taper=(0.92, 0.94), extras=lid, round_=0.005))

    def holster(self):
        """The sidearm on the right thigh: a stiff sheath on a pad, a strap up to the belt and two round the leg."""
        limb = self.limb("thigh_r", "calf_r", ("thigh plate",))
        w = self.bone(thigh_r=1)
        turn, gap = 92, 0.005
        p, out = limb.at(0.205, turn, gap + 0.020)
        size = V(0.074, 0.180, 0.042)
        grip = [block((0.034, 0.074, 0.030), (0.010, 0.118, 0.0), 0.006), block((0.080, 0.022, 0.048), (0, 0.055, 0), 0.003), block((0.024, 0.090, 0.050), (-0.026, -0.030, 0.002), 0.004)]
        self.add(case(("holster", "Belt", STUFF["leather"]), size, p, out, w, up=-limb.d, chamfer=0.008, taper=(0.92, 0.94), extras=grip, round_=0.004))
        self.add(case(("sidearm", "Belt", STUFF["steel"]), (0.034, 0.075, 0.030), p - limb.d * 0.120 + np.cross(limb.d, out) * 0.0, out, w, up=-limb.d, chamfer=0.005, back=True))
        for t in (0.165, 0.250):
            self.strap(("holster strap", "Belt"), (limb, t, (turn + 20, turn + 340), 0.026), w, STRAP, 13, cloth=1.0)
        top, _ = self.trunk_at(self.cut.belt - 0.010, -84, 0.010)
        a = p - limb.d * 0.085 - out * 0.018
        lies = [self.trunk_at(top[2] + (a[2] - top[2]) * k, -84, 0.006)[0] for k in (0.3, 0.6)]
        self.add(band(spline([top, *lies, a], 9), np.repeat(out[None], 9, 0), 0.036, 0.0030, ("holster hanger", "Belt", STUFF["rubber"]), lambda q: self.mix(q, ease(q[:, 2], top[2], a[2]), "thigh_r", "pelvis")))

    def pack(self, kind="light"):
        """What feeds the suit, on a frame against the back: air in bottles and what drives it; on the heavy suit a power pack with a fan, which hums. It leans as the back does."""
        up, belt = self.J["upperarm_l"][2], self.cut.belt
        w = self.bone(spine_03=0.75, spine_02=0.25)
        low, high, x, deep, stuff, chamfer, cut = PACKS[kind]
        z0, z1 = belt + low, up + high
        middle, tall = (z0 + z1) / 2, z1 - z0
        over, _ = self.all_over(("collar", "side strap"))
        hits = (over.ray_cast(Vector((px, 0.6, z)), Vector((0, -1, 0)), 0.8)[0] for px in (-0.07, 0, 0.07) for z in np.linspace(z0 + 0.03, min(z1, up - 0.02), 6))
        back = np.array([h[:] for h in hits if h is not None])
        slope = float(np.clip(np.polyfit(back[:, 2] - middle, back[:, 1], 1)[0], -0.25, 0.25))
        y = float((back[:, 1] - slope * (back[:, 2] - middle)).max())
        upward, out = unit(V(0, slope, 1)), unit(V(0, 1, -slope))
        o = V(0, y, middle) + out * (deep / 2 - 0.004)
        self.on_pack = lambda a, b, c: o + V(a, 0, 0) + upward * b + out * c          # across, up and out from its middle
        self.pack_ways, self.pack_size = (upward, out), V(x, tall, deep)
        self.add(case(("pack", "Backpack", STUFF[stuff]), (x, tall, deep), o, out, w, up=upward, back=True, chamfer=chamfer, taper=(0.93, 0.96), cut=cut, extras=getattr(self, "on_pack_" + kind)(x, tall, deep / 2), round_=0.006 if kind == "light" else 0.003))
        # What the back leans against: a filled frame, so deep that no light comes through between the pack and the back, however one bends.
        self.add(case(("pack pad", "Backpack", STUFF["canvas"]), (x * 0.76, tall * 0.84, 0.066), o - out * (deep / 2 + 0.024), -out, w, up=upward, chamfer=0.012, round_=0.004))
        self.bottle_top = {}
        for side, r, long in BOTTLES[kind]:
            self.bottle(side, r, long, w)
        if kind == "heavy":
            self.fan(w)
        if kind in ("medium", "heavy"):
            at = self.on_pack(x * 0.34, tall / 2 - 0.006, 0.0)
            self.add(tube(np.array([at, at + V(0.002, 0.004, 0.05), at + V(0.006, 0.020, 0.24)]), V(0.0065, 0.0060, 0.0022), 5, "antenna", "Backpack", STUFF["rubber"], w))

    @staticmethod
    def on_pack_light(x, tall, z):
        """A soft bag: a lid with two straps over it, and a pocket below."""
        straps = [block((0.026, tall * 0.98, 0.008), (s * x * 0.28, 0, z + 0.008), 0.002) for s in (1, -1)]
        return [block((x * 0.90, tall * 0.42, 0.018), (0, tall * 0.23, z + 0.002), 0.006), block((x * 0.72, tall * 0.34, 0.026), (0, -tall * 0.24, z + 0.004), 0.009), *straps]

    @staticmethod
    def on_pack_medium(x, tall, z):
        """What dries and drives the air, behind a grating."""
        bars = [block((x * 0.50, 0.007, 0.008), (0, tall * (0.02 + 0.075 * i), z + 0.012), 0.0018) for i in range(5)]
        return [block((x * 0.62, tall * 0.54, 0.018), (0, tall * 0.14, z), 0.004), block((x * 0.80, tall * 0.17, 0.034), (0, -tall * 0.34, z), 0.005), *bars, *(knob(0.0060, 0.004, (s * x * 0.38, t * tall * 0.42, z - 0.001), 12, True) for s in (1, -1) for t in (1, -1))]

    on_pack_hard = on_pack_medium

    @staticmethod
    def on_pack_heavy(x, tall, z):
        """The cells' cover above, with ribs that shed heat, and a rail below to lift it by."""
        ribs = [block((x * 0.80, 0.012, 0.018), (0, tall * (0.10 + 0.070 * i), z), 0.003) for i in range(5)]
        return [*ribs, block((x * 0.88, tall * 0.040, 0.030), (0, tall * 0.030, z), 0.004), block((x * 0.62, 0.022, 0.044), (0, -tall * 0.44, z + 0.002), 0.006), *(knob(0.0075, 0.005, (s * x * 0.40, y * tall, z - 0.001), 12, True) for s in (1, -1) for y in (-0.38, -0.06))]

    def bottle(self, side, r, long, w):
        """A bottle of air beside the pack, in two bands."""
        upward = self.pack_ways[0]
        at = self.on_pack(side * (self.pack_size[0] / 2 + r - 0.004), -self.pack_size[1] / 2 + 0.012, -0.004)
        self.add(turned(("bottle", "Backpack", STUFF["shell"]), [(0.0, r * 0.45), (0.008, r * 0.86), (0.020, r), (long - 0.030, r), (long - 0.012, r * 0.80), (long, r * 0.42), (long + 0.018, r * 0.42), (long + 0.020, 0.002)], at, upward, w, sides=(9, 40), soft=3))
        for z in (0.055, long - 0.070):
            ring = np.linspace(0, 2 * np.pi, 9)
            away = np.cos(ring)[:, None] * V(1, 0, 0) + np.sin(ring)[:, None] * self.pack_ways[1]
            self.add(band(at + upward * z + away * (r + 0.0012), away, 0.018, 0.0030, ("bottle band", "Backpack", STUFF["rubber"]), w))
        self.bottle_top[side] = at + upward * (long + 0.016)

    def fan(self, w):
        """What cools the heavy suit: a fan behind a grating, and a duct on each side that the warm air leaves by."""
        x, tall, deep = self.pack_size
        upward, out = self.pack_ways
        c, r = self.on_pack(0, -tall * 0.195, deep / 2 - 0.004), 0.080
        spokes = np.arange(6) * np.pi / 6
        ways = [np.cos(a) * V(1, 0, 0) + np.sin(a) * upward for a in spokes]
        bars = [block((0.007, r * 1.96, 0.006), (0, 0, 0), 0.0015)(c + out * 0.022, np.array([np.cross(way, out), way, out])) for way in ways]
        self.add(turned(("fan", "Backpack", STUFF["steel"]), [(0.0, r * 1.20), (0.022, r * 1.17), (0.027, r * 1.06), (0.024, r * 0.97), (0.004, r * 0.94), (0.004, r * 0.70), (0.022, r * 0.68), (0.022, r * 0.60), (0.004, r * 0.58), (0.004, r * 0.34), (0.026, r * 0.30), (0.028, 0.001)], c, out, w, sides=(26, 84), soft=1, extras=bars))
        for side in (1, -1):
            louvres = [block((0.086, 0.010, 0.012), (0, tall * (0.055 * i - 0.19), 0.028), 0.002) for i in range(8)]
            self.add(case(("pack duct", "Backpack", STUFF["shell"]), (0.116, tall * 0.64, 0.060), self.on_pack(side * (x / 2 + 0.014), tall * 0.10, 0.0), unit(V(side, 0, 0) + out * 0.12), w, up=upward, chamfer=0.016, taper=(0.86, 0.90), cut=0.022, extras=louvres, round_=0.003))

    def tail(self):
        """What hangs loose on the light suit and tells it from the others far off: a short split tail of waxed cloth from the belt behind, to sit on and to keep the rain off."""
        h = self.hung["skirt"]
        nu, nv = SKIRT
        a = np.linspace(FRONT - OVERLAP, FRONT + 2 * np.pi + OVERLAP, nu)
        down = np.linspace(0, 1, nv)
        k, j = np.nonzero((a > np.radians(26)) & (a < np.radians(154)))[0], np.nonzero(down < 0.72)[0]
        p = h["p"].reshape(nv, nu, 3)[np.ix_(j, k)].copy()
        # Its corners are cut away toward the front.
        end = ease(np.abs(a[k] - np.pi / 2), np.radians(30), np.radians(66))
        z = down[j][:, None] * (1 - 0.42 * end[None])
        for i in range(len(k)):
            for x in range(3):
                p[:, i, x] = np.interp(z[:, i], down, h["p"].reshape(nv, nu, 3)[:, k[i], x])
        self.skirt_at = lambda angle, d: h["p"].reshape(nv, nu, 3)[int(round(d * (nv - 1))), int(round((angle - a[0]) / (a[-1] - a[0]) * (nu - 1)))]
        # It is slit behind where the skirt is: a sheet that went on over the slit would sew its halves together.
        f = grid(len(k), len(j), False)
        mid = np.tile(a[k], len(j))[f].mean(1) - np.pi / 2
        f = f[(np.abs(mid) > (a[1] - a[0]) * 0.6) | (z.reshape(-1)[f].mean(1) < SLIT)]
        q = Piece(TAIL, "Cloak", STUFF["wax"], p.reshape(-1, 3), f, h["w"].reshape(nv, nu, -1)[np.ix_(j, k)].reshape(-1, h["w"].shape[1]), high=(p.reshape(-1, 3), f), count=self.spec["triangles"]["tail"], two_sided=True)
        q.carry = dict(angle=np.tile(a[k], len(j)), down=z.reshape(-1))
        q.flap = ease(q.carry["down"], 0.1, 1.0)
        self.add(q)

    # ---- hoses
    def lead(self, name, points_, ways, radius, spans=12):
        """A hose laid over what is there, from one coupling to another."""
        over, form = self.all_over()
        path, way = spline(points_, 60), unit(spline(ways, 60))
        on, _ = laid(path, over, way, radius * 0.9, even=30)
        # Its ends go straight into what they are fastened to.
        t = np.minimum(np.linspace(0, 1, 60), np.linspace(1, 0, 60))
        k = ease(t, 0.02, 0.14)[:, None]
        on = path * (1 - k) + on * k
        for _ in range(12):
            # A hose has no kinks.
            on[1:-1] = (on[:-2] + 2 * on[1:-1] + on[2:]) / 4
        on[0], on[-1] = points_[0], points_[-1]
        self.led = on
        return self.add(hose((name, "Harness", STUFF["rubber"]), on, radius, goes_with(on, form), spans=spans))

    def hoses(self, kind="light"):
        """Air from a bottle over the right shoulder to the instrument."""
        up, neck = self.J["upperarm_l"][2], self.J["neck_01"]
        for x in (-1,):
            size = self.pack_size
            a = self.bottle_top.get(x, self.on_pack(x * size[0] * 0.24, size[1] / 2 - 0.006, -0.02))
            port, way = self.ports[x]
            r = 0.0085
            stay = 0.116 if kind == "light" else 0.160
            path = [a, a + V(0, 0, 0.030), V(x * stay * 1.02, neck[1] + 0.075, up + 0.055), V(x * stay, neck[1] + 0.005, up + 0.075), V(x * stay * 0.98, neck[1] - 0.070, up + 0.035), V(x * 0.108, port[1] + 0.012, up - 0.040), port + way * 0.030 + V(0, 0, 0.012), port]
            self.lead("air hose", path, [V(0, 0.4, 1), V(0, 0.4, 1), V(x * 0.2, 0.5, 1), V(x * 0.2, 0, 1), V(x * 0.2, -0.6, 1), V(x * 0.2, -1, 0.3), V(x, -1, 0), V(x, -1, 0)], r, spans=14)
            # What it is screwed on with looks the way that it leaves by.
            self.add(turned(("hose coupling", "Backpack", STUFF["steel"]), [(-0.012, 0.002), (-0.010, r + 0.006), (0.010, r + 0.006), (0.016, r + 0.003), (0.018, r - 0.002)], a, unit(self.led[8] - self.led[0]), self.bone(spine_03=0.75, spine_02=0.25), sides=(8, 28), soft=1))
