"""
The coat: every part of it on one person, and what is painted on each. What hangs loose comes from hang_coat.py; the rest is laid here on what is under it.
"""
from parts import *  # noqa: F401,F403
from hang_coat import Cut, HOLD, OVERLAP, POSES, SKIRT, SLIT, CAPE
from surface import many, noise, creased

STUFF = {k: i for i, k in enumerate(("wax", "lining", "cord", "wool", "blanket", "leather", "canvas", "felt", "steel", "brass", "rubber", "glove", "knit", "cape", "shell", "patch"))}


# How many triangles each cloth has near by, and how thick the soles are. A person, with head, hair under the hat and eyes, has 12,000 of them in all, and her hair takes more than his:
# what is left for a suit is about 6,000 on her and 7,300 on him. Folds are in the picture, and here is only what is seen against something else.
SPEC = dict(triangles=dict(coat=940, skirt=570, trousers=320, cape=310, gloves=430, boot=184), sole=0.024)
# The same for what is not cloth; what is not named here is as it is made.
THINNED = {"collar": 240, "scarf": 100, "belt": 80, "belt end": 12, "bag": 80, "lid": 60, "sling": 80, "roll": 120, "roll strap": 28, "riser": 16, "guard": 210, "shin": 195, "sole": 60, "sole under": 24,
           "hat": 284, "hat band": 104, "screen": 56, "coupling": 16, "cell": 28, "rack": 24, "rack strap": 24, "tile": 14, "pump": 84, "lead": 140, "skirt hem": 110, "cape strap": 24, "cap": 104, "hanger": 14, "latch": 12, "skirt latch": 12, "clasp": 16, 
           "lamp": 28, "dial": 28, "patch": 24, "bag latch": 14, "roll latch": 14, "guard latch": 14, "shin latch": 14}
# He has so many times as many of what his outline is made of.
HIS = dict(coat=1.43, skirt=1.35, cape=1.3, gloves=1.3, boot=1.3, collar=1.25, hat=1.35, **{"skirt hem": 1.2}, guard=1.25, shin=1.25, roll=1.25, trousers=0.8)
CHAINS = 8
FRONT = -np.pi / 2
# How far out from the neck's joint the collar stands at the most.
COLLAR = 0.084


def shin_ends(turn):
    """How far along the leg the shin's shell is drawn at its two ends, round it: up is less than nought."""
    c = np.cos(turn)
    return -0.036 * np.maximum(c, 0) ** 2 + 0.030 * np.maximum(-c, 0) ** 1.5, 0.014 * np.maximum(c, 0) ** 2 - 0.030 * np.maximum(-c, 0) ** 1.5


class Suit:
    shin_ends = staticmethod(shin_ends)
    turned_down = True          # its collar

    def __init__(self, P, cache):
        self.P, self.cut, self.spec = P, Cut(P), dict(SPEC, triangles={k: self.many(P, k, v) for k, v in SPEC["triangles"].items()})
        self.J = P.J
        # He goes with his collar shut to the chin, she with hers open over a scarf.
        self.shut = P.who == "man"
        self.floor = P.under["p"][:, 2].min()
        m = P.moves(HOLD)
        self.hung = {}
        for piece in ("trousers", "coat", "skirt", "cape"):
            d = dict(np.load(f"{cache}/{P.who}-{piece}-{HOLD}.npz"))
            if piece == "cape":
                self.opened(d)
            w = d["w"].astype(float)
            f = d["f"]
            if piece == "cape":
                # It was laid where the arms are in the hold; it goes with what it lies on.
                there = P.lbs(self.hung["coat"]["p"], self.hung["coat"]["w"], m)
                w = carried(d["got"], dict(p=there, f=self.hung["coat"]["f"], w=self.hung["coat"]["w"]))
                w = four(drawn(w, edges_of(f), 60))
            p = P.lbs(d["got"], w, m, back=True)
            p = drawn(p, edges_of(f), 1, 0.4)
            if piece == "coat":
                p = self.eased(p, f)
            self.hung[piece] = dict(p=p, f=f, w=w, start=d["start"], n=normals_of(p, f))
            if piece == "skirt":
                self.apart(self.hung[piece])
        self.beneath(m)
        self.cache = cache
        self.up = {}
        rest = P.moves()
        for b in ("upperarm", "lowerarm"):
            for s in "lr":
                self.up[f"{b}_{s}"] = unit(rest[P.at[f"{b}_{s}"]][:3, :3].T @ V(0, 0, 1))
        self.gathered()
        self.keys, self.bends = {}, {}
        self.bent()
        c, k = self.hung["coat"], self.hung["skirt"]
        self.outer = tree(np.concatenate([c["p"], k["p"]]), np.concatenate([c["f"], k["f"] + len(c["p"])]))
        self.outer_form = dict(p=np.concatenate([c["p"], k["p"]]), f=np.concatenate([c["f"], k["f"] + len(c["p"])]), w=np.concatenate([c["w"], k["w"]]))
        self.pieces = []

    def eased(self, p, f):
        """The folds at an elbow were laid for one bend and one turn of the arm: they are made shallow, so that they do not break into splinters in another."""
        soft = drawn(p, edges_of(f), 36, 0.5)
        for s, x in (("l", 1), ("r", -1)):
            o, e = self.J[f"lowerarm_{s}"], self.J[f"upperarm_{s}"]
            away = np.linalg.norm(p - o, axis=1)
            k = 0.62 * ease(away, 0.165, 0.075) * (p[:, 0] * x > 0) * ease(np.abs(p[:, 0]), np.abs(e[0]) * 0.9, np.abs(e[0]) * 1.05)
            p = p + (soft - p) * k[:, None]
        return p

    def beneath(self, m):
        """The trousers lie under the skirt as one stands: where they would go through it, coarse as both are, they are drawn in against the leg."""
        t, k = self.hung["trousers"], self.hung["skirt"]
        p, over = self.P.lbs(t["p"], t["w"], m), self.P.lbs(k["p"], k["w"], m)
        n, skin = normals_of(over, k["f"]), tree(over, k["f"])
        in_ = np.zeros(len(p))
        way = np.zeros_like(p)
        for i, q in enumerate(p):
            at, _, f, far = skin.find_nearest(Vector(q), 0.06)
            if at is None:
                continue
            out = unit(n[k["f"][f]].mean(0))
            in_[i], way[i] = np.clip((q - np.array(at)) @ out + 0.016, 0, 0.046), out
        in_ = np.maximum(in_, drawn(in_[:, None], edges_of(t["f"]), 6, 0.5)[:, 0])
        way = unit(drawn(way, edges_of(t["f"]), 6, 0.5) + 1e-9)
        t["p"] = self.P.lbs(p - way * in_[:, None], t["w"], m, back=True)
        t["n"] = normals_of(t["p"], t["f"])

    def opened(self, d):
        """The band at the cape's neck, which held it round while it was hung, is cut where the cape is open."""
        s, c = d["start"], self.J["neck_01"]
        x, y = s[:, 0] / 1.02, -(s[:, 1] - c[1] - 0.012) / 1.05
        far, turn = np.hypot(x, y), np.degrees(np.arctan2(x, y))
        t = (far - far.min()) / (far.max() - far.min())
        gone = ((turn > -51) & (turn < 9) & (t < 0.105))[d["f"]].sum(1) >= 2
        f = d["f"][~gone]
        used = np.unique(f)
        new = np.full(len(s), -1)
        new[used] = np.arange(len(used))
        d["f"] = new[f]
        for k in ("start", "got", "w", "under", "n"):
            d[k] = d[k][used]

    def apart(self, h):
        """Where the skirt's two fronts lie over each other, the one beneath is kept beneath, whatever the cloth did."""
        nu, nv = SKIRT
        a = np.linspace(FRONT - OVERLAP, FRONT + 2 * np.pi + OVERLAP, nu)
        q = h["p"].reshape(nv, nu, 3)
        mid = self.cut.trunk.middle(np.array([self.cut.belt]))[0]
        far = np.hypot(q[..., 0], q[..., 1] - mid)
        turn = np.unwrap(np.arctan2(q[..., 1] - mid, q[..., 0]), axis=1)
        turn += 2 * np.pi * np.round((a[nu // 2] - turn[:, nu // 2:nu // 2 + 1]) / (2 * np.pi))
        for i in range(nv):
            over = turn[i] - 2 * np.pi
            o = np.argsort(over)
            most = np.interp(turn[i], over[o], far[i][o], left=9, right=9) - 0.012
            k = ease(np.arange(nu), nu * 0.16, nu * 0.10) > 0
            less = np.where(k, np.minimum(far[i], np.where(most > 5, far[i], most)), far[i])
            less = np.where(k, np.convolve(np.r_[less[:3], less, less[-3:]], np.ones(7) / 7, "valid"), less)
            q[i, :, 0] *= less / far[i]
            q[i, :, 1] = mid + (q[i, :, 1] - mid) * less / far[i]
        h["p"] = q.reshape(-1, 3)
        h["n"] = normals_of(h["p"], h["f"])

    def how_bent(self, key, m):
        """How much of a shape comes in a pose."""
        word, s = key.split("_")
        a, b, c = {"elbow": ("upperarm", "lowerarm", "hand"), "knee": ("thigh", "calf", "foot"), "hip": (None, "thigh", "calf")}[word]
        joint = lambda n: (m[self.P.at[n]] @ np.r_[self.J[n], 1])[:3]
        up = unit(joint(f"{b}_{s}") - joint(f"{a}_{s}")) if a else m[self.P.at["pelvis"]][:3, :3] @ V(0, 0, -1)
        lo, hi = self.bends[key]
        return float(np.clip((np.degrees(np.arccos(np.clip(up @ unit(joint(f"{c}_{s}") - joint(f"{b}_{s}")), -1, 1))) - lo) / (hi - lo), 0, 1))

    def bent(self):
        """How the cloth lies when a joint is bent as in another pose, beside how the bones alone would have it: a shape for each elbow, knee and hip, and from how many degrees to how many it comes."""
        P, J = self.P, self.J
        for piece, pose, joints in (("coat", "hunter-Aiming", (("elbow", "upperarm", "lowerarm", "hand"),)), ("trousers", "knees", (("knee", "thigh", "calf", "foot"), ("hip", None, "thigh", "calf")))):
            name = f"{self.cache}/{P.who}-{piece}-{pose}.npz"
            if not os.path.exists(name):
                continue
            d, h = np.load(name), self.hung[piece]
            there, here = P.moves(POSES.get(pose, pose)), P.moves(HOLD)
            off = P.lbs(d["got"], h["w"], there, back=True) - h["p"]
            off = drawn(off, edges_of(h["f"]), 24)
            off *= np.minimum(1, 0.040 / np.maximum(np.linalg.norm(off, axis=1), 1e-6))[:, None]
            joint = lambda m, b: (m[P.at[b]] @ np.r_[J[b], 1])[:3]
            for word, a, b, c in joints:
                for s, x in (("l", 1), ("r", -1)):
                    o, e = J[f"{b}_{s}"], J[f"{c}_{s}"]
                    way = unit(e - o) if a is None else unit(unit(e - o) + unit(o - J[f"{a}_{s}"]))
                    t = (h["p"] - o) @ way
                    k = (np.exp(-(np.abs(t) / 0.13) ** 3) if a else ease(t, -0.10, 0.0) * ease(t, 0.24, 0.12)) * (h["p"][:, 0] * x > 0) * (np.linalg.norm(h["p"] - o, axis=1) < 0.30)
                    if piece == "coat":
                        k = k * (P.share(h["w"], f"upperarm_{s}", f"lowerarm_{s}") > 0.5)
                    if (word, s) == ("elbow", "l"):
                        # Under the arm's shell nothing moves.
                        k = k * ease((h["p"] - o) @ unit(e - o), 0.045, 0.010)

                    def bend(m):
                        up = unit(joint(m, f"{b}_{s}") - joint(m, f"{a}_{s}")) if a else m[P.at["pelvis"]][:3, :3] @ V(0, 0, -1)
                        return float(np.degrees(np.arccos(np.clip(up @ unit(joint(m, f"{c}_{s}") - joint(m, f"{b}_{s}")), -1, 1))))
                    lo, hi = bend(here), bend(there)
                    print("SUIT bent", word, s, round(lo), round(hi), "most", round(float(np.linalg.norm(off * k[:, None], axis=1).max()), 3), flush=True)
                    if abs(hi - lo) > 15:
                        self.keys.setdefault(piece, {})[f"{word}_{s}"] = off * k[:, None]
                        self.bends[f"{word}_{s}"] = [round(lo, 1), round(hi, 1)]

    def gathered(self):
        """The left sleeve goes in under the bracer, which sits on the arm and not on the cloth's folds."""
        J, h, U = self.J, self.hung["coat"], self.P.under
        a, b = J["lowerarm_l"], J["hand_l"]
        d, L = unit(b - a), np.linalg.norm(b - a)

        def told(p):
            t = (p - a) @ d
            away = p - a - np.outer(t, d)
            return t, away, np.linalg.norm(away, axis=1)
        t, _, r = told(U["p"])
        k = (self.P.share(U["w"], "lowerarm_l", "hand_l", "upperarm_l") > 0.6) & (r < 0.10)
        S = np.linspace(0.045, L - 0.045, 9)
        thick = np.array([np.percentile(r[k & (np.abs(t - s) < 0.02)], 66) for s in S])
        self.bracer_at = (S, np.polyval(np.polyfit(S, thick, 1), S) + 0.0025)
        t, away, r = told(h["p"])
        most = np.interp(t, *self.bracer_at) - 0.004
        on = ease(t, 0.030, 0.055) * ease(t, L - 0.012, L - 0.032) * (r < 0.13) * (h["p"][:, 0] > 0)
        less = np.minimum(1, most * (0.94 + 0.06 * np.minimum(r / most, 1.5) / 1.5) / np.maximum(r, 1e-6))
        h["p"] = h["p"] + away * ((less - 1) * on)[:, None]
        h["n"] = normals_of(h["p"], h["f"])

    # ---- what is told from the person
    def bone(self, **share):
        w = np.zeros(len(self.P.names))
        for n, v in share.items():
            w[self.P.at[n]] = v
        return w

    def like_outer(self, p):
        return four(carried(p, self.outer_form))

    def ring_at(self, z, thick, band=0.016, count=128, drop=None):
        """How far out the coat is all round at a height, as a string drawn round it; from the front and round by the left."""
        q = self.outer_form["p"]
        arm = self.P.share(self.outer_form["w"], *ARMS)
        k = (np.abs(q[:, 2] - z) < band) & (arm < 0.4) & (np.abs(q[:, 0]) < 0.28)
        mid = self.cut.trunk.middle(np.array([z]))[0]
        a = np.linspace(-np.pi / 2, 1.5 * np.pi, count, endpoint=False)
        r = hull_radius(np.stack([q[k][:, 0], q[k][:, 1] - mid], 1), a) + thick
        return a, r, mid

    # ---- the parts
    def make(self):
        self.cloth()
        self.collar()
        if not self.shut:
            self.scarf()
        self.belt()
        self.sling_and_bag()
        self.fronts()
        self.lamp()
        self.hem()
        self.slimmed()
        self.pump()
        self.cape_strap()
        self.cells()
        self.roll()
        self.guard()
        self.gloves()
        self.boots()
        self.shins()
        self.patches()
        self.hat()
        self.leads()
        return self.pieces

    @staticmethod
    def many(P, name, count):
        return int(count * HIS.get(name, 1)) if P.who == "man" else count

    def covered(self, piece):
        """Which of its triangles lie under another part everywhere, and need not be there on the form that the engine gets."""
        return np.zeros(len(piece.f), bool)

    def told_wear(self, wear, piece):
        """The wear as it is painted, told as the picture has it: how early it comes when there is more and more of it."""
        return wear

    def add(self, piece):
        if piece.count is None and piece.name in THINNED:
            piece.count, piece.reach = self.many(self.P, piece.name, THINNED[piece.name]), 0.004
        self.pieces.append(piece)
        return piece

    def cloth(self):
        n = self.spec["triangles"]
        for name, slot, stuff, paint in (("coat", "ChestPlate", "wax", self.paint_coat), ("skirt", "ChestPlate", "wax", self.paint_skirt), ("trousers", "LegGuards", "wool", self.paint_trousers), ("cape", "Cloak", "cape", self.paint_cape)):
            h = self.hung[name]
            piece = Piece(name, slot, STUFF[stuff], h["p"], h["f"], h["w"], paint=paint, high=(h["p"], h["f"]), count=n[name], two_sided=name in ("skirt", "cape"))
            getattr(self, "told_" + name)(piece, h)
            piece.keys = self.keys.get(name, {})
            self.add(piece)

    def told_coat(self, q, h):
        """Where the sleeves are set in: how far each point is from there, outward on the sleeve more than nought."""
        P, e, p, f = self.P, edges_of(h["f"]), h["p"], h["f"]
        arm = drawn(P.share(h["w"], *ARMS)[:, None], e, 14)[:, 0]
        n = np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]])
        two = np.linalg.norm(n, axis=1, keepdims=True)
        g = sum(arm[f[:, i]][:, None] * np.cross(n / two, p[f[:, (i + 2) % 3]] - p[f[:, (i + 1) % 3]]) for i in range(3)) / two
        steep = np.bincount(f.ravel(), np.repeat(np.linalg.norm(g, axis=1), 3), len(p)) / np.maximum(np.bincount(f.ravel(), minlength=len(p)), 1)
        steep = drawn(steep[:, None], e, 6)[:, 0]
        q.carry = dict(arm=arm, armhole=np.clip((arm - 0.5) / np.maximum(steep, 0.5), -0.12, 0.12))
        q.matters = 1.05

        def turn(p):
            return self.sleeve_turn(p)

        def panels(p, f):
            m = p[f].mean(1)
            got = carried(m, dict(p=h["p"], f=h["f"], w=arm[:, None]))[:, 0] > 0.5
            a, side = turn(m)
            back = m[:, 1] > self.cut.trunk.middle(m[:, 2])
            return np.where(got, 2 + 2 * (side > 0) + (a > 0), back * 1)
        q.panels = panels
        q.uncut = lambda m, a, b: a > 1 and b > 1 and abs(turn(m[None])[0][0]) < np.pi / 2

        def cloth(p, f):
            m = p[f]
            lab = panels(p, f)
            a, side = turn(m.reshape(-1, 3))
            a = a.reshape(-1, 3)
            a = np.where((np.ptp(a, 1) > np.pi)[:, None] & (a < 0), a + 2 * np.pi, a)
            J = P.J
            far = np.min([np.where((m.reshape(-1, 3)[:, 0] * x > 0), P.limb(m.reshape(-1, 3), [J[f"upperarm_{s}"], J[f"lowerarm_{s}"], J[f"hand_{s}"]])[0], 9) for s, x in (("l", 1), ("r", -1))], 0).reshape(-1, 3)
            return np.where((lab > 1)[:, None, None], np.stack([a * 0.056, far], -1), np.stack([m[..., 0] * np.where(lab == 1, -1, 1)[:, None], m[..., 2]], -1))
        q.cloth = cloth

    def sleeve_turn(self, p):
        """How far round its arm a point is from the arm's outside, and which arm."""
        J, best, out, side = self.J, np.full(len(p), 9e9), np.zeros(len(p)), np.zeros(len(p))
        for s, x in (("l", 1), ("r", -1)):
            for b, c in (("upperarm", "lowerarm"), ("lowerarm", "hand")):
                a, d = J[f"{b}_{s}"], J[f"{c}_{s}"] - J[f"{b}_{s}"]
                t = np.clip((p - a) @ d / (d @ d), 0, 1)
                away = p - a - t[:, None] * d
                r = np.linalg.norm(away, axis=1)
                d = unit(d)
                up = unit(self.up[f"{b}_{s}"] - (self.up[f"{b}_{s}"] @ d) * d)
                k = r < best
                best[k], side[k] = r[k], x
                out[k] = np.arctan2(away[k] @ np.cross(d, up), away[k] @ up)
        return out, side

    def told_skirt(self, q, h):
        nu, nv = SKIRT
        a = np.linspace(FRONT - OVERLAP, FRONT + 2 * np.pi + OVERLAP, nu)
        q.carry = dict(angle=np.tile(a, nv), down=np.repeat(np.linspace(0, 1, nv), nu))
        q.flap = ease(q.carry["down"], 0.1, 1.0)
        q.without = ("LegGuards", "Boots")
        long = self.cut.belt - self.cut.hem
        self.skirt_at = lambda angle, down: h["p"].reshape(nv, nu, 3)[int(round(down * (nv - 1))), int(round((angle - a[0]) / (a[-1] - a[0]) * (nu - 1)))]

        def cloth(p, f):
            got = carried(p, dict(p=h["p"], f=h["f"], w=np.column_stack([q.carry["angle"] * 0.235, q.carry["down"] * long])))
            return got[f]
        q.cloth = cloth

    def told_cape(self, q, h):
        if normals_of(h["p"], h["f"])[:, 2].mean() < 0:
            h["f"] = h["f"][:, ::-1]
            q.f, q.high = h["f"], (h["p"], h["f"])
        self.round_the_collar(h)
        q.p, q.high = h["p"], (h["p"], h["f"])
        c, s = self.J["neck_01"], h["start"]
        x, y = s[:, 0] / 1.02, -(s[:, 1] - c[1] - 0.012) / 1.05
        far = np.hypot(x, y)
        inner, wide = far.min(), far.max()
        rim = rims(h["f"])
        rim = rim[far[rim] > inner + 0.02]
        edge = np.array([np.linalg.norm(h["p"][rim] - p, axis=1).min() for p in h["p"]])
        q.carry = dict(angle=np.arctan2(x, y), down=(far - inner) / (wide - inner), edge=edge)
        q.flap = ease(far, inner + 0.3 * (wide - inner), wide)
        q.matters = 1.1

    def round_the_collar(self, h):
        """The collar stands up inside the cape."""
        s = h["start"]
        c = self.J["neck_01"]
        p = h["p"]
        away = p[:, :2] - c[:2]
        r = np.linalg.norm(away, axis=1)
        least = COLLAR + 0.012 + 0.03 * np.maximum(c[2] - p[:, 2], 0)
        grow = np.maximum(least - r, 0) * (p[:, 2] > c[2] - 0.12)
        p = p + np.column_stack([away / np.maximum(r, 1e-6)[:, None] * grow[:, None], 0 * r])
        # Its own edge there lies down round the collar's foot.
        p[:, 2] -= np.maximum(p[:, 2] - (c[2] + 0.022), 0) * 0.8
        p = drawn(p, edges_of(h["f"]), 3, 0.4)
        # Its edge at the neck is a band that has been pressed into its form: one even line round, and no frill.
        x, y = s[:, 0] / 1.02, -(s[:, 1] - c[1] - 0.012) / 1.05
        far, turn = np.hypot(x, y), np.arctan2(x, y)
        t = (far - far.min()) / (far.max() - far.min())
        for row in np.unique(np.round(t[t < 0.24], 3)):
            k = np.abs(t - row) < 0.004
            if k.sum() < 12:
                continue
            u = turn[k]
            f = np.column_stack([np.ones(k.sum())] + [g(i * u) for i in (1, 2, 3) for g in (np.cos, np.sin)])
            away_ = p[k, :2] - c[:2]
            r_, th = np.linalg.norm(away_, axis=1), np.arctan2(away_[:, 1], away_[:, 0])
            fit = lambda v: f @ np.linalg.solve(f.T @ f + 1e-3 * np.eye(f.shape[1]), f.T @ v)
            much = ease(np.array([row]), 0.24, 0.08)[0]
            r2, z2 = r_ + much * (fit(r_) - r_), p[k, 2] + much * (fit(p[k, 2]) - p[k, 2])
            p[k] = np.column_stack([c[0] + np.cos(th) * r2, c[1] + np.sin(th) * r2, z2])
        h["p"] = p

    def told_trousers(self, q, h):
        J = self.J
        q.matters = 0.75

        def panels(p, f):
            m = p[f].mean(1)
            x = np.where(m[:, 0] > 0, 1, 0)
            y = np.interp(m[:, 2], [J["foot_l"][2], J["calf_l"][2], J["thigh_l"][2]], [J["foot_l"][1], J["calf_l"][1], J["thigh_l"][1]])
            return 2 * x + (m[:, 1] > y)
        q.panels = panels

    def measures(self, forms):
        """What the client has to know: how thick the soles are under the foot, how far out the back reaches from the chest's joint, and where the hat goes round the head (how high and how far back its middle is on the form as it is bound, and how it rises backward)."""
        chest = self.J["spine_03"]
        back = max(m.p[(np.abs(m.p[:, 0]) < 0.2) & (m.p[:, 2] > self.cut.belt - 0.02), 1].max(initial=-9) for m in forms if m.piece.name not in ("bag", "lid", "bag latch", "hanger", "cell", "rack", "rack strap"))
        low = min(m.p[:, 2].min() for m in forms if m.piece.slot == "Boots")
        c, slope = self.hat_line
        return {"sole": round(float(self.floor - low), 4), "back": round(float(back - chest[1]), 4), "hat": [round(float(x), 4) for x in (c[2], c[1], slope)], "bends": self.bends, "lamp": self.lamp_said}

    # ---- the suit's own bones
    def bones(self):
        """The skirt's strips, two bones each, and the bag."""
        span = 2 * np.pi + 2 * OVERLAP
        out = []
        for i in range(CHAINS):
            a = FRONT - OVERLAP + (i + 0.5) * span / CHAINS
            q = [self.skirt_at(a, d) for d in (0.05, 0.5, 1.0)]
            out += [(f"skirt_{i}_0", "pelvis", q[0], q[1]), (f"skirt_{i}_1", f"skirt_{i}_0", q[1], q[2])]
        return out + [("bag", "pelvis", self.bag_at, self.bag_at - V(0, 0, 0.2))]

    def weights(self, form, names):
        """What hangs from the suit's own bones and not from the person's."""
        at = {n: i for i, n in enumerate(names)}
        form.w = np.hstack([form.w, np.zeros((len(form.w), len(names) - form.w.shape[1]))])
        if form.piece.name.startswith("skirt"):
            a, t = form.v["angle"], form.v["down"]
            k = np.clip((a - (FRONT - OVERLAP)) / (2 * np.pi + 2 * OVERLAP) * CHAINS - 0.5, 0, CHAINS - 1)
            # Where the skirt is slit, each edge goes with its own half: shared between the two, the edges would be sewn together and the slit could never open.
            half = self.halves(form.f, a - FRONT - np.pi, t)
            k += (np.where(half < 0, np.minimum(k, CHAINS // 2 - 1), np.maximum(k, CHAINS // 2)) - k) * ease(t, SLIT, SLIT + 0.12)
            i = np.minimum(k.astype(int), CHAINS - 2)
            u = ease(k - i, 0, 1)
            top, low = 1 - ease(t, 0.0, 0.16), ease(t, 0.36, 0.64)
            form.w[:] = 0
            v = np.arange(len(a))
            form.w[v, at["pelvis"]] = top
            for j, share in ((i, 1 - u), (i + 1, u)):
                for b, part in ((0, 1 - low), (1, low)):
                    np.add.at(form.w, (v, np.array([at[f"skirt_{x}_{b}"] for x in j])), (1 - top) * share * part)
            form.w = four(form.w)
        elif form.piece.name == "sling":
            t = ease(np.linalg.norm(form.p[:, None] - self.bag_corners[None], axis=2).min(1), 0.11, 0.03)
            form.w *= 1 - t[:, None]
            form.w[:, at["bag"]] += t
            form.w = four(form.w)
        elif form.piece.name in ("bag", "lid", "bag latch"):
            form.w[:] = 0
            form.w[:, at["bag"]] = 1

    def halves(self, f, off, down):
        """Which side of the slit behind each point is on, -1 or 1. The edges hang over each other there, so close to it a point's place does not tell: it is asked of the cloth that it is sewn to."""
        e = edges_of(np.asarray(f))
        e = e[(down[e] > SLIT).all(1)]
        half = np.where(np.abs(off) > 0.15, np.sign(off), 0)
        for _ in range(40):
            told = np.bincount(e[:, 0], half[e[:, 1]], len(off)) + np.bincount(e[:, 1], half[e[:, 0]], len(off))
            half = np.where(half == 0, np.sign(told), half)
        return np.where(half == 0, np.where(off < 0, -1, 1), half)

    def neck_at(self, z, angles):
        """How far out the bare neck is all round at a height, and how far back its middle is there: it goes forward the higher up."""
        q = np.concatenate([self.P.head["p"], self.P.under["p"]])
        q = q[(np.abs(q[:, 2] - z) < 0.007) & (np.abs(q[:, 0]) < 0.075)]
        q = q[(q[:, 1] - self.J["neck_01"][1] > -0.084) & (q[:, 1] - self.J["neck_01"][1] < 0.060)]
        mid = (q[:, 1].min() + q[:, 1].max()) / 2
        return hull_radius(np.stack([q[:, 0], q[:, 1] - mid], 1), angles), mid

    def collar(self):
        """A soft collar that lies against the neck, folded over once: the coat's cloth outside, and the mirror cloth it is lined with only where the edge has rolled out and where it stands open. His laps shut under the chin, hers is open over the scarf."""
        c = self.J["neck_01"]
        n = 72
        a = (np.linspace(np.radians(-14), np.radians(352), n) if self.shut else np.linspace(np.radians(24), np.radians(336), n)) - np.pi / 2          # from the left of the opening round behind to the right
        z0 = c[2] - 0.006
        q = self.hung["coat"]["p"]
        k = (np.abs(q[:, 2] - z0 - 0.004) < 0.010) & (np.hypot(q[:, 0], q[:, 1] - c[1]) < 0.13)
        foot = np.minimum(hull_radius(np.stack([q[k][:, 0], q[k][:, 1] - c[1]], 1), a) + 0.004, COLLAR - 0.004)
        back = 0.5 - 0.5 * np.cos(a + np.pi / 2)
        high = (0.046 + 0.014 * back) if self.shut else (0.040 + 0.020 * back)
        soft = lambda size, seed: 2 * noise(np.stack([a * 1.5, 0 * a], 1), size, seed) - 1
        high = high + 0.0035 * soft(0.8, 3)
        # Higher up it would be the jaw.
        bare, mid = self.neck_at(c[2] + 0.034, a)
        top = bare + 0.010 if self.shut else np.maximum(bare + 0.012, 0.081 - 0.010 * (1 - back))
        # Where it laps, the end that is outside goes outside.
        lap = 0.006 * ease(np.degrees(a) + 90, 352 - 24, 352 - 12) if self.shut else 0 * a
        row = lambda rr, z, y=0.0: np.stack([np.cos(a) * (rr + lap), y + np.sin(a) * (rr + lap), z + 0 * a], 1)
        rows = [row(foot - 0.004, z0 - 0.024, c[1]), row((foot + top) / 2 - 0.004, z0 + 0.4 * high, (c[1] + mid) / 2), row(top - 0.002, z0 + high - 0.004, mid), row(top + 0.0015, z0 + high, mid)]
        lining = len(rows) - 1
        if self.turned_down:
            # It falls outward from there and lies on what is under it; its two ends are drawn out to points.
            ends = np.minimum(a - a[0], a[-1] - a)
            long = 0.041 + 0.024 * ease(ends, 0.55, 0.10) + 0.003 * soft(0.9, 11)
            h = self.hung["cape"]
            under = tree(np.concatenate([q, h["p"]]), np.concatenate([self.hung["coat"]["f"], h["f"] + len(q)]))
            falls = lambda t, o: row(top + 0.007 + long * t * 0.66 + 0.0035 * t * soft(0.45, 17) + o, z0 + high - 0.002 - long * 0.78 * t * (0.6 + 0.4 * t), mid)
            over = [self.resting(falls(t, 0), under, 0.0095) for t in (0.0, 0.25, 0.55, 0.85, 1.0)]
            rows += over + [over[-1] - V(0, 0, 0.0035), over[2] - V(0, 0, 0.0045), over[0] - V(0, 0, 0.0040)]
        lip = lining + 5 if self.turned_down else lining
        rows += [row((foot + top) / 2 + 0.002, z0 + 0.4 * high, (c[1] + mid) / 2), row(foot, z0 - 0.026, c[1])]
        # The two points of an open collar lie on the breast, and do not follow the neck when it is bent to aim.
        lies = lambda p: 1 if self.shut else 1 - 0.75 * ease(np.abs(np.arctan2(p[:, 0], mid - p[:, 1])), np.radians(80), np.radians(45))
        share = lambda p: self.mix(p, ease(p[:, 2], z0 - 0.006, z0 + high.max()) * ease(np.hypot(p[:, 0], p[:, 1] - mid), 0.108, 0.080) * 0.85 * lies(p), "neck_01", "spine_03")
        q = sheet(rows, False, "collar", "ChestPlate", STUFF["wax"], share, self.paint_collar)
        if (normals_of(q.p, q.f)[:2 * n] * (q.p[:2 * n] - V(0, mid, c[2])) * V(1, 1, 0)).sum() > 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        down = np.cumsum(np.r_[0, np.linalg.norm(np.diff(np.array(rows), axis=0), axis=2).mean(1)])
        q.matters, q.told = 1.3, (down[lining], down[lip])
        self.add(q)

    @staticmethod
    def resting(row, under, gap):
        """Points that lie no lower than on what is under them."""
        row = row.copy()
        for i, p in enumerate(row):
            hit = under.ray_cast(Vector(p + V(0, 0, 0.12)), Vector((0, 0, -1)), 0.2)
            if hit[0] is not None:
                row[i, 2] = max(p[2], hit[0][2] + gap)
        z = np.r_[row[:2, 2], row[:, 2], row[-2:, 2]]
        row[:, 2] = np.maximum(row[:, 2], np.convolve(z, np.ones(5) / 5, "valid"))
        return row

    def mix(self, p, t, one, other):
        w = np.zeros((len(p), len(self.P.names)))
        w[:, self.P.at[one]], w[:, self.P.at[other]] = t, 1 - t
        return w

    def scarf(self):
        """A knitted scarf, twice round the neck, that fills the collar."""
        c, s = self.J["neck_01"], self.J["head"]
        n = 90
        t = np.linspace(0, 1, n)
        a = -np.pi / 2 + 0.5 + 2 * np.pi * 1.95 * t
        up = unit(s - c)
        lift = 0.014 + 0.024 * t + 0.006 * np.sin(a * 2 + 1)
        rr = 0.060 + 0.005 * (1 - t) + 0.003 * np.sin(a * 3)
        path = c + up * (lift + 0.006)[:, None] + np.stack([np.cos(a) * rr, np.sin(a) * rr * 1.12 - 0.004, 0 * a], 1)
        r = 0.0165 * (0.75 + 0.35 * noise(np.stack([a, 0 * a], 1), 0.55, 5)) * ease(t, 0, 0.03) ** 0.5
        q = tube(path, r, 12, "scarf", "ChestPlate", STUFF["knit"], lambda p: self.mix(p, 0.70 + 0 * p[:, 0], "neck_01", "spine_03"), self.paint_scarf, squash=0.80)
        self.add(q)

    def hem(self):
        """The skirt's edge, turned in twice with a cord in it, so that it hangs by its own weight: a thick band on each side of the opening behind."""
        nu, nv = SKIRT
        h = self.hung["skirt"]
        p, n = h["p"].reshape(nv, nu, 3), h["n"].reshape(nv, nu, 3)
        a = np.linspace(FRONT - OVERLAP, FRONT + 2 * np.pi + OVERLAP, nu)
        made = []
        for some in (np.arange(1, nu // 2 - 1), np.arange(nu // 2 + 1, nu - 1)):
            some = np.unique(np.r_[some[::3], some[-1]])
            out = unit(n[-4, some] * V(1, 1, 0.2))
            out = np.where((out * (p[-1, some] - V(0, self.cut.trunk.middle(np.array([self.cut.belt]))[0], 0)) * V(1, 1, 0)).sum(1)[:, None] < 0, -out, out)
            path = p[-1, some] * 0.3 + p[-2, some] * 0.7 - out * 0.0042
            q = ribbon(path, out, 0.020, 0.0084, "skirt hem", "ChestPlate", STUFF["wax"], self.bone(pelvis=1), self.paint_hem, edge=0.0030)
            q.carry = dict(angle=np.repeat(a[some], 6), down=np.full(len(some) * 6, 0.985))
            q.flap = np.ones(len(some) * 6)
            made.append(q)
        q = joined("skirt hem", made)
        q.uv = np.concatenate([made[0].uv, made[1].uv + np.array([0.06, 0])])
        q.atlas, q.paint = q.uv, self.paint_hem
        q.carry = {k: np.concatenate([m.carry[k] for m in made]) for k in ("angle", "down")}
        q.flap, q.without = np.ones(len(q.p)), ("LegGuards", "Boots")
        q.told = float(np.ptp(made[0].uv[..., 0])), made[0].uv[..., 0].min()
        self.add(q)

    def belt(self):
        z = self.cut.belt + 0.002
        a, r, mid = self.ring_at(z, 0.0055)
        w = 0.0235
        tilt = -0.004
        rows = []
        for x, o in ((-w, 0.0), (-w, 0.0028), (-w + 0.0016, 0.0042), (w - 0.0016, 0.0042), (w, 0.0028), (w, 0.0)):
            rr = r + o
            rows.append(np.stack([np.cos(a) * rr, mid + np.sin(a) * rr, z - x + tilt * np.sin(a)], 1))
        body = lambda p: self.mix(p, 0.55 + 0 * p[:, 0], "pelvis", "spine_01")
        q = self.add(sheet(rows, True, "belt", "Belt", STUFF["rubber"], body, self.paint_belt))
        # A flat clasp, a little to the left of the middle, and the belt's end through it.
        ang = -np.pi / 2 + 0.06
        rr = float(np.interp(ang, a, r)) + 0.0085
        self.box((0.058, 0.056, 0.012), (4, 4, 1), "clasp", "Belt", body, V(np.cos(ang) * rr, mid + np.sin(ang) * rr, z), V(np.cos(ang), np.sin(ang), 0), self.paint_clasp)
        end = np.linspace(-np.pi / 2 - 0.10, -np.pi / 2 - 0.62, 12)
        far = np.interp(end % (2 * np.pi), a % (2 * np.pi), r, period=2 * np.pi) + 0.0050
        self.add(ribbon(np.stack([np.cos(end) * far, mid + np.sin(end) * far, z + 0 * end], 1), np.stack([np.cos(end), np.sin(end), 0 * end], 1), 0.040, 0.003, "belt end", "Belt", STUFF["rubber"], body, self.paint_strap))

    def sling_and_bag(self):
        """A case at the left hip, with a hard lid, on a broad strap over the right shoulder and under the cape."""
        J, cut = self.J, self.cut
        out = unit(V(0.80, 0.60, 0))
        across = unit(V(-0.60, 0.80, 0))
        z = cut.belt
        size = (0.225, 0.200, 0.080) if self.shut else (0.245, 0.212, 0.086)
        # It lies against the coat as that falls from the belt: its back is drawn through where the cloth is at its upper edge and at its lower one.
        def cloth_at(down):
            reach = self.outer.ray_cast(Vector(V(0, cut.trunk.middle(np.array([z - 0.05]))[0], z - down) + out * 0.6), Vector(-out), 0.7)
            return np.array(reach[0]) if reach[0] else V(0.2, 0.1, z - down)
        above, below = cloth_at(0.045), cloth_at(0.045 + size[1])
        # Its weight draws it in against the hip, and the cloth gives.
        along = unit(above - below)
        out = unit(out - (out @ along) * along)
        middle = (above + below) / 2 + out * (size[2] / 2 - 0.010)
        axes = np.array([across, along, out])
        if np.linalg.det(axes) < 0:
            axes[0] = -axes[0]
        # It sags at the bottom, and its top is pressed together.
        def sag(q):
            q = q.copy()
            q[:, 2] *= 1 - 0.10 * ease(q[:, 1], 0.1, 1.0)
            q[:, 0] *= 1 - 0.05 * ease(q[:, 1], 0.0, 1.0) + 0.02 * ease(-q[:, 1], 0.2, 1)
            q[:, 1] -= 0.05 * (1 - q[:, 0] ** 2) * ease(-q[:, 1], 0.3, 1)
            return q
        w = self.bone(pelvis=1)
        self.bag_at = middle + V(0, 0, size[1] / 2 + 0.02)
        def shaped(q):
            shaped.round = np.maximum(np.abs(q[:, 0]), np.abs(q[:, 1]))
            return sag(q)
        q = self.add(rounded(size, (10, 8, 4), 7, "bag", "Backpack", STUFF["canvas"], w, middle, axes, self.paint_bag, bulge=0.010, shape=shaped))
        q.carry = dict(round=shaped.round)
        # The lid is moulded in one piece and goes down over the case's upper edge.
        hy, hz = size[1] / 2, size[2] / 2
        q = self.add(rounded((size[0] + 0.012, 0.094, size[2] + 0.014), (6, 4, 4), 9, "lid", "Backpack", STUFF["shell"], w, middle + axes[1] * (hy - 0.030), axes, self.paint_lid))
        q.told, q.matters = (middle + axes[1] * (hy - 0.030), axes, (size[0] + 0.012, 0.094, size[2] + 0.014)), 1.3
        for s in (-0.30, 0.30):
            self.box((0.026, 0.050, 0.010), (2, 3, 1), "bag latch", "Backpack", w, middle + axes[0] * s * size[0] + axes[1] * (hy - 0.080) + axes[2] * (hz + 0.0095), axes[2], self.paint_latch)
        # Two hangers take it up to the belt, so that it does not swing about.
        for s in (-0.27, 0.27):
            low = middle + axes[0] * s * size[0] + axes[1] * (hy - 0.018) - axes[2] * (hz + 0.001)
            reach = self.outer.ray_cast(Vector(V(low[0], low[1], z) + axes[2] * 0.3), Vector(-V(axes[2][0], axes[2][1], 0)), 0.5)
            top = np.array(reach[0]) if reach[0] else V(low[0], low[1], z)
            top = top + axes[2] * 0.0075
            path = spline([top + V(0, 0, 0.026), top + axes[2] * 0.001, (top + low) / 2 + axes[2] * 0.004, low + axes[2] * 0.004], 8)
            self.add(ribbon(path, np.repeat(axes[2][None], 8, 0), 0.026, 0.0030, "hanger", "Backpack", STUFF["rubber"], w, self.paint_strap))
        # The strap itself: over the coat, from the bag's back corner up over the right shoulder and down in front to the other.
        up = J["upperarm_l"][2]
        neck = J["neck_01"]
        x0 = -0.52 * abs(J["upperarm_r"][0])
        m = cut.trunk.middle(np.array([J["spine_03"][2]]))[0]
        corner = lambda sgn: middle + axes[0] * sgn * size[0] * 0.44 + axes[1] * (hy - 0.015) - axes[2] * hz * 0.55
        front, back = sorted((corner(-1), corner(1)), key=lambda q: q[1])
        path = [front, V(front[0] - 0.030, front[1] - 0.045, z + 0.02), V(0.085, m - 0.13, J["spine_03"][2] - 0.03), V(-0.010, m - 0.14, J["spine_03"][2] + 0.09), V(x0 * 0.86, m - 0.10, up - 0.03), V(x0, neck[1] - 0.045, up + 0.040),
                V(x0, neck[1] + 0.010, up + 0.058), V(x0 * 0.95, neck[1] + 0.065, up + 0.035), V(x0 * 0.62, m + 0.13, up - 0.09), V(0.010, m + 0.16, J["spine_03"][2] + 0.02), V(0.115, m + 0.14, z + 0.06), V(back[0] - 0.03, back[1] + 0.01, z - 0.005), back]
        path = spline(path, 90)
        trunk = np.stack([0 * path[:, 0], cut.trunk.middle(path[:, 2]), path[:, 2]], 1)
        way = path - trunk
        top = ease(path[:, 2], up - 0.02, up + 0.04)[:, None]
        way = unit(way) * (1 - top) + V(-0.05, 0, 1) * top
        on, no = laid(path, self.outer, way, 0.0130, even=60)
        for i, e in ((0, front), (len(on) - 1, back)):
            k = np.arange(8) if i == 0 else np.arange(len(on) - 8, len(on))
            t = ease(np.linspace(1, 0, 8) if i == 0 else np.linspace(0, 1, 8), 0.0, 0.9)
            on[k] = on[k] * (1 - t[:, None]) + path[k] * t[:, None]
            no[k] = unit(no[k] * (1 - t[:, None]) + unit(out + V(0, 0, 0.3)) * t[:, None])
        on[:, 2] = np.maximum(on[:, 2], min(front[2], back[2]) - 0.004)
        self.bag_corners = np.array([front, back])
        on = self.pressed(on, no)
        w2 = self.like_outer
        self.add(ribbon(on, no, 0.044, 0.0030, "sling", "Harness", STUFF["canvas"], w2, self.paint_sling))
        self.sling_path = on

    def pressed(self, path, out, half=0.020, deep=0.0070):
        """A strap that carries something presses the coat in, and the cloth rises beside it. What comes back is where the strap lies then."""
        q = next(p for p in self.pieces if p.name == "coat")
        n = normals_of(q.p, q.f)
        k = np.nonzero((q.p[:, 2] > self.cut.belt - 0.03) & (self.P.share(q.w, *ARMS) < 0.7))[0]
        fine = spline(path, 360)
        d = np.array([np.linalg.norm(fine - p, axis=1).min() for p in q.p[k]])
        q.p[k] += n[k] * (0.0035 * np.exp(-((d - half * 1.9) / (half * 0.65)) ** 2) - deep * ease(d, half * 1.5, half * 0.8))[:, None]
        return path - out * (deep * 0.35)

    def roll(self):
        """What one sleeps in, filled in rows and rolled. It rests on the belt behind, and two straps go round both it and the belt."""
        cut = self.cut
        r = 0.046
        z = cut.belt + 0.0235 + r * 0.93
        m = cut.trunk.middle(np.array([z]))[0]
        # Its middle is a little to the left, for the line from the cells goes up on the right.
        mid, half = 0.040, 0.150
        y = self.outer.ray_cast(Vector((0, 0.7, z)), Vector((0, -1, 0)), 0.9)[0]
        y = (y[1] if y else m + 0.14) + r * 0.80 - 0.012
        x = mid + np.linspace(-half, half, 21)
        # It follows the back round.
        path = np.stack([x, y - 0.075 * (np.abs(x) / 0.205) ** 2.0, z + 0.003 * np.sin(x * 23)], 1)
        w = self.bone(pelvis=0.45, spine_01=0.55)
        bump = lambda q: r * (1 + 0.070 * (noise(np.stack([q * 9, 0 * q], 1), 0.7, 8) - 0.5) * 2)
        cinch = 1 - 0.17 * np.exp(-((np.abs(x - mid) - 0.085) / 0.012) ** 2)
        ends = 1 - 0.10 * ease(np.abs(x - mid), half - 0.016, half)
        q = tube(path, bump(x) * cinch * ends, 22, "roll", "Backpack", STUFF["blanket"], w, self.paint_roll, ref=(0, 0, 1))
        self.add(q)
        for t in (mid - 0.085, mid + 0.085):
            c = V(t, np.interp(t, x, path[:, 1]), z)
            # From the belt's lower edge in front of the roll up over it, down behind it and in again under the belt: a loop that is longer than it is wide.
            k = np.linspace(0, 2 * np.pi, 25)
            rr = r * 0.83 + 0.0040
            loop = c + np.stack([0 * k, np.cos(k) * rr, np.sin(k) * rr], 1)
            low = ease(-np.sin(k), 0.55, 1.0)
            loop[:, 2] -= 0.044 * low
            loop[:, 1] -= 0.010 * low
            away = unit(np.stack([0 * k, np.cos(k), np.sin(k)], 1))
            self.add(ribbon(loop, away, 0.026, 0.0030, "roll strap", "Backpack", STUFF["rubber"], w, self.paint_strap))
            self.box((0.034, 0.030, 0.0090), (2, 2, 1), "roll latch", "Backpack", w, c + V(0, 0.92, 0.38) * (rr + 0.0045), V(0, 0.92, 0.38), self.paint_latch)

    def tube_shell(self, a, d, f, g, S, R, thick, name, slot, stuff, w, paint):
        """A hard shell all round a limb: from its inside at one end, over a rolled lip, along the outside, over the other lip and in again. R is how far out it is, at each height and round."""
        n = R.shape[1]
        A = np.linspace(0, 2 * np.pi, n, endpoint=False)
        at = lambda s, r: a + s * d + (r * np.cos(A))[:, None] * f + (r * np.sin(A))[:, None] * g
        rows = [at(S[0] + 0.020, R[0] - thick), at(S[0] + 0.001, R[0] - thick), at(S[0] - 0.0008, R[0] - thick * 0.5), at(S[0] + 0.0004, R[0])]
        rows += [at(s, r) for s, r in zip(S[1:-1], R[1:-1])]
        rows += [at(S[-1] - 0.0004, R[-1]), at(S[-1] + 0.0008, R[-1] - thick * 0.5), at(S[-1] - 0.001, R[-1] - thick), at(S[-1] - 0.020, R[-1] - thick)]
        q = sheet(rows, True, name, slot, stuff, w, paint)
        ring = np.array(rows)
        if (normals_of(q.p, q.f).reshape(ring.shape)[4:-4] * (ring - ring.mean(1, keepdims=True))[4:-4]).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        return q

    def guard(self):
        """The one arm that wears metal: a thin shell all round the left forearm, and round its outside the bent screen."""
        J = self.J
        a, b = J["lowerarm_l"], J["hand_l"]
        d = unit(b - a)
        e = self.up["lowerarm_l"]
        e = unit(e - (e @ d) * d)
        g = np.cross(d, e)
        L = np.linalg.norm(b - a)
        s0, s1 = 0.058, L - 0.022
        S, n = np.r_[s0, np.linspace(s0 + 0.007, s1 - 0.007, 15), s1], 48
        A = np.linspace(0, 2 * np.pi, n, endpoint=False)
        turn = (A + np.pi) % (2 * np.pi) - np.pi
        r = np.interp(S, *self.bracer_at) + 0.0015
        R = np.repeat(r[:, None], n, 1)
        # The upper of its two halves lies over the lower one.
        R += 0.0016 * ease(np.abs(turn), np.radians(98), np.radians(94))[None]
        R += 0.0018 * ease(S, s0 + 0.012, s0)[:, None] + 0.0016 * ease(S, s1 - 0.010, s1)[:, None]
        w = self.bone(lowerarm_l=1)
        q = self.add(self.tube_shell(a, d, e, g, S, R, 0.0026, "guard", "ArmGuards", STUFF["steel"], w, self.paint_guard))
        q.told, q.matters = (a, d, e, g, s0, s1), 1.35
        # The instrument stands on the outside of it, in a case with a raised rim: the one thing on the arm that one looks at.
        m = (s0 + s1) / 2 + 0.004
        size = (0.060, 0.104, 0.0190)
        self.box(size, (4, 5, 2), "screen", "ArmGuards", w, a + m * d + e * (float(np.interp(m, S, r)) + size[2] * 0.30), e, self.paint_screen, up=d).matters = 2.0
        for side in (-1, 1):
            for z in ((s0 + s1) / 2,):
                t = side * np.radians(106)
                way = np.cos(t) * e + np.sin(t) * g
                self.box((0.024, 0.018, 0.0075), (2, 2, 1), "guard latch", "ArmGuards", w, a + z * d + way * (float(np.interp(z, S, r)) + 0.0045), way, self.paint_latch, up=d)
        self.guard_end = a + (s0 + 0.004) * d + e * (float(np.interp(s0, S, r)) + 0.0085)
        self.box((0.024, 0.030, 0.0130), (2, 2, 1), "coupling", "ArmGuards", w, self.guard_end + 0.004 * d, e, self.paint_latch, up=d)

    def shell(self, R, n, thick, name, slot, stuff, w, paint):
        """A sheet with a thickness: its outside, a rounded edge all round, and its inside."""
        m, k = R.shape[:2]
        rows = [R[0] - n[0] * thick * 0.0]
        out = np.concatenate([(R[:1] - n[:1] * 0.0), R + n * thick, R[-1:]])
        pad = np.concatenate([np.concatenate([R[:1, :1], R[:, :1], R[-1:, :1]]), out, np.concatenate([R[:1, -1:], R[:, -1:], R[-1:, -1:]])], 1)
        inner = R[:, ::-1]
        a = sheet(pad, False, name, slot, stuff, w, paint)
        b = sheet(inner, False, name, slot, stuff, w, paint)
        for q, way in ((a, 1), (b, -1)):
            if (normals_of(q.p, q.f) * np.repeat(n.mean((0, 1))[None], len(q.p), 0)).sum() * way < 0:
                q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
        width = a.uv[..., 0].max()
        b.uv = b.uv + np.array([width + 0.01, 0])
        q = self.both(a, b)
        q.told = width
        return q

    @staticmethod
    def both(*pieces):
        q = joined(pieces[0].name, pieces)
        q.paint, q.atlas = pieces[0].paint, q.uv
        q.flap = np.concatenate([x.flap for x in pieces])
        q.two_sided = False
        return q

    def gloves(self):
        h = self.P.hands
        p = drawn(h["p"] + h["n"] * 0.0020, edges_of(h["f"]), 2, 0.3)
        q = self.add(Piece("gloves", "Gloves", STUFF["glove"], p, h["f"], four(h["w"]), high=(p, h["f"]), paint=self.paint_gloves, count=self.spec["triangles"]["gloves"]))
        q.matters, q.reach = 1.5, 0.005
        J, e = self.J, edges_of(h["f"])
        up = np.zeros(len(p))
        for s, x in (("l", 1), ("r", -1)):
            palm = unit(np.cross(J[f"index_01_{s}"] - J[f"hand_{s}"], J[f"pinky_01_{s}"] - J[f"hand_{s}"]))
            back = -palm if palm @ (J[f"thumb_01_{s}"] - J[f"hand_{s}"]) > 0 else palm
            up = np.where(p[:, 0] * x > 0, h["n"] @ back, up)
        up = drawn(up[:, None], e, 12)
        q.panels = lambda p_, f_: (p_[f_].mean(1)[:, 0] > 0) * 2 + (carried(p_[f_].mean(1), dict(p=p, f=h["f"], w=up))[:, 0] > 0.0)

    # ---- legs and feet
    def leg(self, s):
        J = self.J
        return [J[f"calf_{s}"], J[f"foot_{s}"]]

    def shins(self):
        """Two pressed shells round each shin, the one in front with a ridge down its middle, closed on the outside with latches: from under the knee and out over the boot's upper."""
        J, U = self.J, self.P.under
        for s, x in (("l", 1), ("r", -1)):
            a, b = self.leg(s)
            d = unit(b - a)
            ahead = unit(V(J[f"ball_{s}"][0] - b[0], J[f"ball_{s}"][1] - b[1], 0))
            f = unit(ahead - (ahead @ d) * d)
            g = np.cross(d, f)
            L = np.linalg.norm(b - a)
            q = np.concatenate([U["p"], self.boot_tops[s]])
            q = q[(q[:, 0] * x > 0)]
            rel = q - a
            t = rel @ d
            n = 48
            A = np.linspace(0, 2 * np.pi, n, endpoint=False)
            turn = (A + np.pi) % (2 * np.pi) - np.pi
            s0, s1 = 0.082, L - 0.030
            # Two shells: the upper one goes down over a lower one that follows the ankle.
            step = self.step = 0.70
            S = np.r_[s0, s0 + np.linspace(0.008, step * (s1 - s0) - 0.012, 11), s0 + step * (s1 - s0) + np.array([-0.0030, -0.0006, 0.0006, 0.0050]), np.linspace(s0 + step * (s1 - s0) + 0.022, s1 - 0.008, 4), s1]
            waves = np.column_stack([np.ones(n)] + [h(i * A) for i in (1, 2) for h in (np.cos, np.sin)])
            R = []
            for z in S:
                k = np.abs(t - z) < 0.014
                r = hull_radius(np.stack([rel[k] @ f, rel[k] @ g], 1), A)
                c = np.linalg.lstsq(waves, r, rcond=None)[0]
                even = waves @ c
                R.append(even + max((r - even).max(), 0) * 0.7)
            # Along the leg it is bent once: out over the calf, in again at the ankle.
            R = np.array(R)
            u = (S - S[0]) / (S[-1] - S[0])
            R = np.stack([np.polyval(np.polyfit(u, R[:, i], 3), u) for i in range(n)], 1) + 0.0070 + 0.0042 * ease(u, step + 0.002, step - 0.002)[:, None]
            R += 0.0085 * np.exp(-(turn / 0.20) ** 2)[None] * (0.55 + 0.45 * ease(u, 1.0, 0.3))[:, None]
            self.seam_at = np.radians(104)
            R += 0.0034 * ease(np.abs(turn), self.seam_at + 0.03, self.seam_at - 0.03)[None]
            R += (0.0050 * ease(u, 0.085, 0.0) - 0.0025 * ease(u, 0.85, 1.0))[:, None]
            w = self.bone(**{f"calf_{s}": 1})
            q = self.tube_shell(a, d, f, g, S, R, 0.0030, "shin", "LegGuards", STUFF["shell"], w, self.paint_shin)
            rows = q.p.reshape(-1, n, 3)
            low = np.interp(np.clip(((rows - a) @ d), S[0], S[-1]), S, np.arange(len(S)))
            # It reaches highest in front, up under the kneecap, and lies open behind where the calf bulges as one sits; at the foot it goes down over the instep and leaves the heel free.
            up, foot = self.shin_ends(turn)
            rows += (np.interp(low, [0, 6], [1, 0]) * up[None] + np.interp(low, [len(S) - 5, len(S) - 1], [0, 1]) * foot[None])[..., None] * d
            q.p = rows.reshape(-1, 3)
            q.told, q.matters = (a, d, f, g, s0, s1, x), 1.15
            # Inside its upper edge, the edge, down the outside to the step between the two shells, and the foot's edge.
            q.coarse = coarser(q, n, [0, 1, 3, 8, 16, 21, 23], np.arange(0, n, 3)) if self.P.who == "woman" else coarser(q, n, [0, 1, 3, 8, 16, 23], np.arange(0, n, 2))
            self.add(q)
            self.tucked(a, d, f, g, x, S, R, up)
            out = V(x, 0, 0)
            side = np.sign(np.arctan2(out @ g, out @ f))
            for z in (0.20, 0.55, 0.86):
                zz = s0 + z * (s1 - s0)
                m = side * self.seam_at
                r = float(np.interp(zz, S, R[:, int(round((m % (2 * np.pi)) / (2 * np.pi) * n)) % n]))
                way = np.cos(m) * f + np.sin(m) * g
                self.box((0.030, 0.021, 0.0085), (2, 2, 1), "shin latch", "LegGuards", w, a + zz * d + way * (r + 0.0012), way, self.paint_latch, up=d)

    def slimmed(self):
        """Under the skirt the trousers lie closer to the leg than cloth does: so a bent knee does not come out through it."""
        q = next(p for p in self.pieces if p.name == "trousers")
        for s, x in (("l", 1), ("r", -1)):
            a, b = self.J[f"thigh_{s}"], self.J[f"calf_{s}"]
            d = unit(b - a)
            rel = q.p - a
            away = rel - np.outer(rel @ d, d)
            on = (q.p[:, 0] * x > 0) * ease(q.p[:, 2], a[2] - 0.03, a[2] - 0.12) * ease(q.p[:, 2], self.cut.hem - 0.01, self.cut.hem + 0.07)
            q.p = q.p - unit(away + 1e-9) * (0.011 * on)[:, None]
        q.high = (q.p, q.f)

    def tucked(self, a, d, f, g, x, S, R, up):
        """The trousers go in under the shin's shell, and hang out over its edge a little."""
        q = next(p for p in self.pieces if p.name == "trousers")
        rel = q.p - a
        t = rel @ d
        away = rel - np.outer(t, d)
        r, turn = np.linalg.norm(away, axis=1), np.arctan2(rel @ g, rel @ f)
        n = R.shape[1]
        k = (turn % (2 * np.pi)) / (2 * np.pi) * n
        i, j, u = np.floor(k).astype(int) % n, (np.floor(k).astype(int) + 1) % n, k % 1
        row = np.interp(t, S, np.arange(len(S)))
        lo = np.clip(np.floor(row).astype(int), 0, len(S) - 2)
        v = row - lo
        at = lambda m: R[m, i] * (1 - u) + R[m, j] * u
        above = S[0] + np.interp(turn % (2 * np.pi), np.linspace(0, 2 * np.pi, n + 1), np.r_[up, up[0]]) - t
        # Below the edge there is room for the coarse form's own error too.
        most = at(lo) * (1 - v) + at(lo + 1) * v - 0.0110 - 0.0050 * ease(above, -0.004, -0.022) + 0.045 * ease(above, 0.006, 0.090)
        on = (q.p[:, 0] * x > 0) & (t > S[0] - 0.13) & (r < 0.2)
        less = np.where(on, np.minimum(1, most / np.maximum(r, 1e-6)), 1)
        moved = q.p + away * (less - 1)[:, None]
        hidden = np.where(q.p[:, 0] * x > 0, ease(t, S[0] + 0.035, S[0] - 0.015), 1)
        q.keys = {w: o * hidden[:, None] if w.endswith("_l" if x > 0 else "_r") else o for w, o in q.keys.items()}
        q.p = moved
        q.high = (q.p, q.f)

    def boots(self):
        """A boot moulded in one piece with its sealed upper, drawn tight by a wire on a reel; the sole's pattern is what is seen in the ground behind."""
        self.boot_tops = {}
        J, U = self.J, self.P.under
        for s, x in (("l", 1), ("r", -1)):
            leg = self.P.share(U["w"], *LEGS)
            ankle, ball = J[f"foot_{s}"], J[f"ball_{s}"]
            k = (U["p"][:, 0] * x > 0) & (leg > 0.8) & (U["p"][:, 2] < ankle[2] + 0.15)
            g = largest(part_of(U, k))
            q = g["p"]
            ahead = unit(V(ball[0] - ankle[0], ball[1] - ankle[1], 0))
            aside = V(-ahead[1], ahead[0], 0)
            u = (q - ankle) @ ahead
            low = q[:, 2] - self.floor
            t = 0.0062 + 0.0045 * ease(u, 0.12, 0.20) + 0.0045 * ease(low, 0.050, 0.030)
            r = np.zeros(len(q), bool)
            r[rims(g["f"])] = True
            p = q + g["n"] * t[:, None]
            # A toe cap has room over the toes.
            p[:, 2] += 0.010 * ease(u, 0.12, 0.19) * ease(low, 0.015, 0.05)
            p = drawn(p, edges_of(g["f"]), 34, 0.5, hold=lambda a_, b_: np.where(r[:, None], a_, b_))
            p[:, 2] = np.maximum(p[:, 2], self.floor + 0.004)
            self.boot_tops[s] = p[low > 0.10]
            piece = Piece("boot", "Boots", STUFF["leather"], p, g["f"], four(g["w"]), high=(p, g["f"]), paint=self.paint_boot, count=self.spec["triangles"]["boot"])
            piece.told = (ankle, ahead, aside, x, u.max())
            piece.matters, piece.reach = 1.2, 0.006
            piece.panels = lambda p_, f_, o=ankle, d=aside: ((p_[f_].mean(1) - o) @ d > 0) * 1
            # How far up along the front of the foot a point is: forward at the toes, and then up the leg.
            piece.carry = dict(way=0.10 - np.where(low > 0.055, (p - ankle) @ unit(ahead - V(0, 0, 0.8)), (p - ankle) @ ahead))
            self.add(piece)
            skin = tree(p, g["f"])
            hit = skin.ray_cast(Vector(ankle + ahead * 0.050 + aside * x * 0.12 - V(0, 0, 0.012)), Vector(-aside * x), 0.2)
            if hit[0]:
                self.box((0.030, 0.030, 0.012), (3, 3, 1), "dial", "Boots", four(carried(np.array(hit[0])[None], dict(p=p, f=g["f"], w=g["w"])))[0], np.array(hit[0]) + np.array(hit[1]) * np.sign(np.array(hit[1]) @ (aside * x)) * 0.004,
                         np.array(hit[1]) * np.sign(np.array(hit[1]) @ (aside * x)), self.paint_dial, power=3)
            # The sole.
            n = 60
            foot = p[p[:, 2] < self.floor + 0.040]
            c = V(*foot[:, :2].mean(0), 0)
            A = np.linspace(0, 2 * np.pi, n, endpoint=False)
            R = hull_radius(np.stack([(foot - c) @ ahead, (foot - c) @ aside], 1), A)
            # Narrower at the waist of the foot, on the inside most.
            U_, S_ = np.cos(A) * R, np.sin(A) * R
            waist = np.exp(-((U_ + 0.022) / 0.045) ** 2)
            R = R - 0.010 * waist * (0.4 + 0.6 * (S_ * x < 0))
            R = np.convolve(np.r_[R[-2:], R, R[:2]], [0.1, 0.2, 0.4, 0.2, 0.1], "valid")
            at = lambda off, z: c + ((R + off) * np.cos(A))[:, None] * ahead + ((R + off) * np.sin(A))[:, None] * aside + V(0, 0, 1) * (self.floor + z)
            arch = 0.009 * np.exp(-((U_ + 0.012) / 0.026) ** 2)
            toe = 0.007 * ease(U_, 0.075, 0.15) ** 2
            heel = 0.003 * ease(-U_, 0.09, 0.13)
            SOLE = self.spec["sole"]
            rows = [at(-0.006, 0.017), at(0.0035, 0.0165), at(0.0050, 0.014), at(0.0050, 0.0095), at(0.0030, 0.0080), at(0.0034, 0.0060)]
            bottom = 0.006 - SOLE + arch + toe + heel
            rows += [at(0.0040, 0.0) * V(1, 1, 0) + V(0, 0, 1) * (self.floor + (0.006 + bottom)[:, None] * 0.5 * V(1, 1, 1)), at(0.0025, 0.0) * V(1, 1, 0) + V(0, 0, 1) * (self.floor + bottom[:, None] * V(1, 1, 1)),
                     at(-0.0010, 0.0) * V(1, 1, 0) + V(0, 0, 1) * (self.floor + bottom[:, None] * V(1, 1, 1) - 0.001)]
            ww = lambda q_: self.mix(q_, ease((q_ - ball) @ ahead, -0.030, 0.012), f"ball_{s}", f"foot_{s}")
            side = sheet(rows, True, "sole", "Boots", STUFF["rubber"], ww, self.paint_sole_edge)
            if (normals_of(side.p, side.f) * (side.p - c) * V(1, 1, 0)).sum() < 0:
                side.f, side.uv = side.f[:, ::-1], side.uv[:, ::-1]
                side.atlas = side.uv
            self.add(side)
            # Its underside, as rows across the foot.
            v = np.linspace(U_.min() + 0.001, U_.max() - 0.001, 22)
            rows = []
            for y in v:
                up, dn = S_[(S_ > 0)], S_[(S_ <= 0)]
                hi = np.interp(y, np.sort(U_[S_ > 0]), up[np.argsort(U_[S_ > 0])])
                lo = np.interp(y, np.sort(U_[S_ <= 0]), dn[np.argsort(U_[S_ <= 0])])
                z = np.interp(y, np.sort(U_), bottom[np.argsort(U_)]) - 0.001
                rows.append([c + y * ahead + m * aside + V(0, 0, self.floor + z) for m in np.linspace(lo, hi, 7)])
            under = sheet(rows, False, "sole under", "Boots", STUFF["rubber"], ww, self.paint_sole)
            if normals_of(under.p, under.f)[:, 2].mean() > 0:
                under.f, under.uv = under.f[:, ::-1], under.uv[:, ::-1]
                under.atlas = under.uv
            under.told = (c, ahead, aside, x)
            under.matters = 0.6
            self.add(under)

    # ---- the hat
    def hat(self):
        """Moulded in one piece and light, with a brim that dips before and behind so that water runs off beyond the collar. Its band is what sees."""
        h = self.P.head
        ey = (self.J["eye_l"] + self.J["eye_r"]) / 2
        # It sits down on the brow, just over the ears. Over a knot at the nape it is level and does not dip behind.
        knot = self.P.who == "woman"
        c = V(0, ey[1] + 0.084, ey[2] + (0.029 if knot else 0.027))
        slope, behind = (-0.03, 0.15) if knot else (-0.06, 0.7)
        self.hat_line = (c, slope)
        q = h["p"]
        above = q[:, 2] - (c[2] + slope * (q[:, 1] - c[1]))
        k = np.abs(above) < 0.010
        n = 80
        A = np.linspace(0, 2 * np.pi, n, endpoint=False) - np.pi / 2          # the front first
        r = hull_radius(np.stack([q[k][:, 0], q[k][:, 1] - c[1]], 1), A) + 0.0085
        self.hat_back = float(r[n // 2])
        top = above.max()
        soft = lambda f_, z: (many(np.stack([np.cos(A) * f_, np.sin(A) * f_, 0 * A + z], 1), 0.75, 23, 2) - 0.5)
        def ring(rr, z):
            y = np.sin(A) * rr
            return np.stack([np.cos(A) * rr, c[1] + y, c[2] + z + slope * y], 1)
        high = top + 0.009
        crown = []
        for z, m in ((0.0, 1.0), (0.12, 1.006), (0.30, 1.002), (0.50, 0.978), (0.70, 0.935), (0.84, 0.880), (0.93, 0.800), (0.98, 0.68), (0.995, 0.50), (1.00, 0.30), (1.00, 0.04)):
            dent = soft(1.0, z * 1.3) * 0.003 * ease(np.array([z]), 0.15, 0.7)[0]
            pinch = 0.0015 * np.exp(-((np.abs((A + np.pi / 2 + np.pi) % (2 * np.pi) - np.pi) - 0.55) / 0.30) ** 2) * ease(np.array([z]), 0.45, 0.8)[0]
            # A trough from front to back, where one takes hold of it.
            crease = 0.007 * np.exp(-(np.cos(A) * m / 0.30) ** 2) * ease(np.array([1 - m]), 0.2, 0.6)[0] * (1 - 0.35 * np.sin(A) * m)
            crown.append(ring(r * m + (dent - pinch) * (m > 0.1), high * z + 0.5 * dent - crease))
        w = self.bone(head=1)
        front, back = np.maximum(-np.sin(A), 0), np.maximum(np.sin(A), 0)
        wide = 0.051 + 0.009 * front + 0.011 * back
        def brim(t, o):
            wave = (soft(1.0, 3.0) * 0.010 + 0.004 * np.sin(2 * A + 0.5)) * t ** 1.5
            drop = -(0.012 * t + 0.018 * t * t * (1.0 + 0.20 * front ** 1.5 + behind * back ** 1.5)) + 0.003 * t * t * (1 - np.maximum(front, back))
            return ring(r + 0.001 + wide * t, drop + wave + o)
        T = 0.0044
        steps = np.linspace(0, 1, 8)
        rows = crown[::-1] + [brim(t, T / 2) for t in steps[0:]] + [brim(1.012, 0.0)] + [brim(t, -T / 2) for t in steps[::-1]] + [ring(r - 0.004, 0.012)]
        q = sheet(rows, True, "hat", "Helmet", STUFF["felt"], w, self.paint_hat)
        mid = (q.p - (c + V(0, 0, 0.02))).reshape(len(rows), n, 3)[:8]
        if (normals_of(q.p, q.f).reshape(len(rows), n, 3)[:8] * mid).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        q.told = (c, r, slope, high, wide)
        q.matters = 1.35
        self.add(q)
        self.cap(c, slope)
        # The band: a ring round it, and in front, from temple to temple, a pane that looks; small panes behind it all round.
        turn = (A + np.pi / 2 + np.pi) % (2 * np.pi) - np.pi
        ahead = ease(np.abs(turn), np.radians(66), np.radians(58))
        rr = r * 1.008 + 0.0022
        rows = []
        for h_, o in ((0.0, 0.0005), (0.0, 0.0042), (0.10, 0.0062), (0.5, 0.0068), (0.90, 0.0062), (1.0, 0.0042), (1.0, 0.0005)):
            tall = 0.021 + 0.007 * ahead
            y = np.sin(A) * (rr + o + 0.0035 * ahead * (o > 0.001))
            rows.append(np.stack([np.cos(A) * (rr + o + 0.0035 * ahead * (o > 0.001)), c[1] + y, c[2] + 0.0035 + tall * h_ + slope * y], 1))
        q = sheet(rows, True, "hat band", "Helmet", STUFF["steel"], w, self.paint_band)
        ring_ = q.p.reshape(len(rows), n, 3)
        if (normals_of(q.p, q.f).reshape(ring_.shape)[2:5] * (ring_ - ring_.mean(1, keepdims=True))[2:5]).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        q.matters = 1.6
        self.add(q)

    def cap(self, c, slope):
        """What one has under a hat out here: a thin knitted cap. It is seen at the temples, over the ears and down to the nape."""
        at = [self.P.head] + [self.P.form(n) for n in ("Hair",)]
        first = np.cumsum([0] + [len(m["p"]) for m in at])
        skin = tree(np.concatenate([m["p"] for m in at]), np.concatenate([m["f"] + b for m, b in zip(at, first)]))
        turn = np.linspace(np.radians(38), np.radians(322), 61)
        side = np.degrees(np.minimum(turn, 2 * np.pi - turn))
        # Well down at the temples, in one soft line up over the ear, and down behind it.
        low = 0.036 * ease(side, 36, 54) - 0.014 * ease(side, 58, 84) + 0.034 * ease(side, 98, 150)
        way = np.stack([np.sin(turn), -np.cos(turn), 0 * turn], 1)
        rows = []
        for t, gap in ((1.0, 0.0002), (1.0, 0.0034), (0.55, 0.0042), (0.0, 0.0042), (-0.30, 0.0030)):
            z = c[2] - low * t + slope * 0.09 * -np.cos(turn) + (0.004 if t < 0 else 0)
            row = []
            for w, h in zip(way, z):
                hit = skin.ray_cast(Vector(V(0, c[1], h) + w * 0.16), Vector(-w), 0.16)
                row.append(np.hypot(hit[0][0], hit[0][1] - c[1]) if hit[0] is not None else np.nan)
            row = np.array(row)
            row = np.where(np.isnan(row), np.nanmedian(row), row)
            row = np.convolve(np.r_[row[:2], row, row[-2:]], np.ones(5) / 5, "valid")
            rows.append(V(0, c[1], 0) + way * (row + gap)[:, None] + z[:, None] * V(0, 0, 1))
        q = sheet(rows, False, "cap", "Helmet", STUFF["knit"], self.bone(head=1), self.paint_cap)
        if (normals_of(q.p, q.f) * (q.p - V(0, c[1], c[2])) * V(1, 1, 0)).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        self.add(q)

    # ---- what is hard
    def box(self, size, cells, name, slot, w, at, out, paint, up=(0, 0, 1), more=(), power=9, stuff="steel", carry=None):
        """A small box of painted sheet: its face looks out, and it stands along up."""
        out = unit(np.asarray(out, float))
        up = np.asarray(up, float)
        up = unit(up - (up @ out) * out)
        axes = np.array([np.cross(up, out), up, out])
        q = rounded(size, cells, power, name, slot, STUFF[stuff], w, at, axes, paint)
        q.told, q.matters = (at, axes, size, *more), 1.6
        if carry:
            q.carry = {k: np.full(len(q.p), v) for k, v in carry.items()}
        return self.add(q)

    def lamp(self):
        """A flat lamp on the carrying strap in front: its light goes out from the pane on its underside and no other way."""
        path = self.sling_path
        mid = self.cut.trunk.middle(path[:, 2])
        front = np.nonzero(path[:, 1] < mid - 0.03)[0]
        i = front[np.argmin(np.abs(path[front, 2] - (self.J["spine_03"][2] + 0.055)))]
        self.lamp_index = int(i)
        out = unit(V(path[i, 0], path[i, 1] - mid[i], 0))
        way = path[i + 1] - path[i - 1]
        self.box((0.040, 0.052, 0.022), (3, 3, 2), "lamp", "Harness", self.like_outer, path[i] + out * 0.0130, out, self.paint_lamp, up=way * np.sign(way[2]))
        # As the client has it: x, up, ahead.
        at, down = path[i] + out * 0.026 - V(0, 0, 0.012), unit(out - V(0, 0, 0.55))
        self.lamp_said = [round(float(x), 4) for x in (at[0], at[2], -at[1], down[0], down[2], -down[1])]

    def on_cloth(self, at, way, gap, which=None):
        """A place on the coat, seen from outside, and the way out there."""
        t = which or self.outer
        way = unit(np.asarray(way, float))
        hit = t.ray_cast(Vector(np.asarray(at, float) + way * 0.4), Vector(-way), 0.8)
        if hit[0] is None:
            hit = t.find_nearest(Vector(at))
        n = np.array(hit[1])
        n = n if n @ way > 0 else -n
        n = unit(n + 0.6 * way)
        return np.array(hit[0]) + n * gap, n

    def front_at(self, z):
        """Where the left front's edge lies on the right one: it slants from the middle of the belt out toward the right shoulder."""
        return -0.048 - 0.034 * np.clip((z - self.cut.belt) / (self.J["upperarm_l"][2] - self.cut.belt), 0, 1.1)

    def fronts(self):
        """The latches down the front, and high on the right of the chest the tile that answers for who one is."""
        cut = self.cut
        for z in (cut.belt + 0.085, cut.neck - 0.110):
            o, n = self.on_cloth(V(self.front_at(z) + 0.028, cut.trunk.middle(np.array([z]))[0], z), V(0, -1, 0), 0.0025)
            self.box((0.064, 0.024, 0.0090), (3, 2, 1), "latch", "ChestPlate", self.like(self.outer_form, o), o, n, self.paint_latch)
        long = cut.belt - cut.hem
        for down in (0.16, 0.42):
            ang = FRONT + 2 * np.pi + OVERLAP - 0.105
            q, away = self.skirt_at(ang, down), V(np.cos(ang), np.sin(ang), 0)
            self.box((0.064, 0.024, 0.0090), (3, 2, 1), "skirt latch", "ChestPlate", self.bone(pelvis=1), q + away * 0.0030, away, self.paint_latch, carry=dict(angle=ang, down=down))
        z = self.J["upperarm_l"][2] - 0.165
        o, n = self.on_cloth(V(-0.108, cut.trunk.middle(np.array([z]))[0], z), V(-0.35, -1, 0.1), 0.0022)
        self.box((0.064, 0.036, 0.0070), (3, 2, 1), "tile", "ChestPlate", self.like(self.outer_form, o), o, n, self.paint_tile, stuff="shell")

    def leads(self):
        """The one line that is seen, thick as a finger and ribbed: from the cells up over the cape to the pump at its neck, held to the cloth on the way, and from the pump over the left shoulder and down the sleeve to the arm's instrument."""
        over, both = self.over_all()
        like = lambda p: four(carried(p, both))
        J, cut = self.J, self.cut
        c, z = J["neck_01"], cut.belt
        m = lambda z: cut.trunk.middle(np.array([z]))[0]
        o, axes, size = self.pump_at
        port = o - axes[1] * size[1] * 0.49
        first = [self.rack_top, V(self.rack_top[0] * 0.96, self.rack_top[1] + 0.012, z + 0.09), V(self.rack_top[0] * 0.80, m(z + 0.18) + 0.12, z + 0.18), V(self.rack_top[0] * 0.50, m(z + 0.27) + 0.15, z + 0.27), V(self.rack_top[0] * 0.20, port[1] + 0.03, port[2] - 0.085), port + V(0, 0.004, -0.030), port]
        ways = [V(-1, 0.35, 0), V(-0.9, 0.6, 0), V(-0.6, 0.9, 0), V(-0.3, 1, 0.1), V(-0.1, 1, 0.2), V(0, 1, 0.3), V(0, 1, 0.3)]
        a, e, w = J["upperarm_l"], J["lowerarm_l"], J["hand_l"]
        ua, fa = unit(e - a), unit(w - e)
        u1, u2 = self.up["upperarm_l"], self.up["lowerarm_l"]
        u1, u2 = unit(u1 - (u1 @ ua) * ua), unit(u2 - (u2 @ fa) * fa)
        side = o - axes[0] * size[0] * 0.49 * np.sign(axes[0][0])
        side = side if side[0] > 0 else o + axes[0] * size[0] * 0.49 * np.sign(axes[0][0])
        second = [side, side + V(0.022, -0.010, 0.004), V(a[0] * 0.75, a[1] + 0.055, a[2] + 0.055), a + ua * 0.05 + u1 * 0.07, a + ua * 0.14 + u1 * 0.06, a + ua * 0.23 + u1 * 0.055, self.guard_end - fa * 0.045, self.guard_end]
        ways2 = [V(0.2, 1, 0.5), V(0.2, 0.7, 0.8), V(0.1, 0.4, 1), u1 + V(0, 0.2, 0), u1, u1, u2, u2]
        for path, out, ends, thick, clear in ((first, ways, (self.rack_top, port), 0.0088, 0.75), (second, ways2, (side, self.guard_end), 0.0074, 1.35)):
            on, _ = laid(spline(path, 60), over, spline(out, 60), thick * clear, even=60)
            # Its ends go straight into what they are fastened to.
            for i, k in ((0, np.arange(5)), (-1, np.arange(55, 60))):
                t = np.linspace(1, 0, 5) if i == 0 else np.linspace(0, 1, 5)
                on[k] = on[k] * (1 - t[:, None]) + spline(path, 60)[k] * t[:, None]
            on[0], on[-1] = ends
            q = tube(on, thick + 0 * on[:, 0], 6, "lead", "Harness", STUFF["rubber"], like, self.paint_lead, squash=0.85)
            q.reach = 0.004
            self.add(q)
        # Where it goes in under the cape's edge it is held to it.
        self.coupled(first[4] * 0.45 + first[3] * 0.55, V(-0.2, 1, 0.2), over, like)

    def over_all(self):
        """What lies outermost: the coat with the cape on it."""
        h = self.hung["cape"]
        both = dict(p=np.concatenate([self.outer_form["p"], h["p"]]), f=np.concatenate([self.outer_form["f"], h["f"] + len(self.outer_form["p"])]), w=np.concatenate([self.outer_form["w"], h["w"]]))
        return tree(both["p"], both["f"]), both

    def coupled(self, at, out, over, like):
        """A coupling where the line goes into something."""
        hit = over.find_nearest(Vector(np.asarray(at, float)))
        o = np.array(hit[0])
        self.box((0.026, 0.034, 0.0130), (2, 2, 1), "coupling", "Cloak", like(o[None])[0], o + unit(out) * 0.005, out, self.paint_latch)

    def patches(self, skirt=None, turned=0.86):
        """What has been mended with a piece of somebody else's suit: hers on the cape's back, his on the skirt's right side."""
        skirt = self.shut if skirt is None else skirt
        h = self.hung["skirt" if skirt else "cape"]
        p, f = h["p"], h["f"]
        if skirt:
            nu, nv = SKIRT
            a = np.tile(np.linspace(FRONT - OVERLAP, FRONT + 2 * np.pi + OVERLAP, nu), nv)
            t = np.repeat(np.linspace(0, 1, nv), nu)
            u, v = (a - np.pi * turned) * 0.24 / 0.058, (t - 0.60) / 0.115
        else:
            c, s = self.J["neck_01"], h["start"]
            x, y = s[:, 0] / 1.02, -(s[:, 1] - c[1] - 0.012) / 1.05
            far = np.hypot(x, y)
            u, v = ((np.arctan2(x, y) - np.radians(148) + np.pi) % (2 * np.pi) - np.pi) * 0.24 / 0.060, ((far - far.min()) / (far.max() - far.min()) - 0.66) / 0.17
        # A piece that was cut with a knife: four straight sides, no two of them alike, and its corners taken off.
        n = 13
        cut = np.linspace(-1, 1, n)
        X, Y = [k.reshape(-1) for k in np.meshgrid(cut, cut)]
        k = np.minimum(1, 1.72 / np.maximum(np.abs(X) + np.abs(Y), 1e-6))
        X, Y = X * k, Y * k
        flat = lambda a_, b_: np.stack([a_, b_, 0 * a_], 1)
        near = (np.abs(u) < 2.5) & (np.abs(v) < 2.5)
        said = np.column_stack([p, normals_of(p, f), a if skirt else 0 * u, t if skirt else far, h["w"]])
        got = carried(flat(X * (1 + 0.10 * Y) - 0.10 * Y, Y + 0.07 * X), dict(p=flat(np.where(near, u, 9), np.where(near, v, 9)), f=f[near[f].all(1)], w=said))
        g = grid(n, n, False)
        q = Piece("skirt patch" if skirt else "patch", "ChestPlate" if skirt else "Cloak", STUFF["patch"], got[:, :3] + got[:, 3:6] * 0.0022, g, got[:, 8:], paint=self.paint_patch, count=56)
        if (normals_of(q.p, q.f) * got[:, 3:6]).sum() < 0:
            q.f = q.f[:, ::-1]
        q.high = (q.p, q.f)
        q.carry = dict(u=X, v=Y) | (dict(angle=got[:, 6], down=got[:, 7]) if skirt else {})
        t, far = (got[:, 7], None) if skirt else (None, got[:, 7])
        whole_far = None if skirt else (np.hypot(x, y).min(), np.ptp(np.hypot(x, y)))
        q.flap = (ease(t, 0.1, 1.0) if skirt else ease(far, whole_far[0] + 0.3 * whole_far[1], whole_far[0] + whole_far[1]))
        q.without = ("LegGuards", "Boots")
        self.add(q)

    def pump(self):
        """
        Everything that works is seen by its heat, and every shot heats the suit: so the cape is the suit's cooler. This box at the nape drives what has been warmed out through the ducts that are sewn into the cape, and takes its power from
        the cells at the belt by the line. The cape hangs from it.
        """
        h, c = self.hung["cape"], self.J["neck_01"]
        cape = tree(h["p"], h["f"])
        size = (0.148, 0.086, 0.036)
        at = [cape.ray_cast(Vector(V(x, c[1] + 0.5, c[2] - z)), Vector((0, -1, 0)), 0.6)[0] for z in (0.030, 0.096) for x in (-0.05, 0.0, 0.05)]
        at = np.array([q[:] for q in at if q is not None])
        up = unit(V(0, *(np.polyfit(at[:, 2], at[:, 1], 1)[:1]), 1))
        out = unit(np.cross(V(1, 0, 0), up))
        out = out if out[1] > 0 else -out
        o = V(0, at[:, 1].max(), c[2] - 0.063) + out * (size[2] / 2 - 0.007)
        w = self.like(h, V(0, at[:, 1].mean(), c[2] - 0.063))
        q = self.box(size, (5, 4, 2), "pump", "Cloak", w, o, out, self.paint_pump, up=up, power=8, stuff="shell")
        self.pump_at = (o, q.told[1], size)

    def cape_strap(self):
        """What the cape is shut with: a strap from one front to the other over the breast, with a clasp on it."""
        h, c = self.hung["cape"], self.J["neck_01"]
        s = h["start"]
        x, y = s[:, 0] / 1.02, -(s[:, 1] - c[1] - 0.012) / 1.05
        far, turn = np.hypot(x, y), np.degrees(np.arctan2(x, y))
        t = (far - far.min()) / (far.max() - far.min())
        place = lambda deg, down: h["p"][np.argmin(np.abs(turn - deg) / 90 + np.abs(t - down))]
        a, b = place(-64, 0.34), place(18, 0.34)
        over, both = self.over_all()
        path = np.linspace(a, b, 24) - V(0, 0.02, 0) * np.sin(np.linspace(0, np.pi, 24))[:, None]
        out = np.stack([path[:, 0] * 1.2, path[:, 1] - c[1], 0 * path[:, 0] + 0.05], 1)
        on, no = laid(path, over, out, 0.0110, even=30)
        like = lambda p: four(carried(p, both))
        q = self.add(ribbon(on, no, 0.030, 0.0034, "cape strap", "Cloak", STUFF["cape"], like, self.paint_strap))
        q.matters = 1.3
        i = 11
        self.box((0.052, 0.044, 0.0120), (3, 3, 1), "clasp", "Cloak", like(on[i][None])[0], on[i] + no[i] * 0.0075, no[i], self.paint_clasp, up=np.cross(on[i + 1] - on[i - 1], no[i]) * -1)

    @staticmethod
    def like(source, at):
        """All of a hard part goes with one place on what it is fastened to."""
        return carried(np.asarray(at)[None], source)[0]

    def cells(self):
        """Three packs in a rack for four at the belt behind the right hip: what one has left."""
        z = self.cut.belt
        a, r, mid = self.ring_at(z + 0.022, 0.0)
        _, low, _ = self.ring_at(z - 0.055, 0.0)
        body = self.bone(pelvis=0.75, spine_01=0.25)
        at = lambda ang, h, out: V(np.cos(ang) * (np.interp(ang, a, np.interp(h, (-0.055, 0.022), (0, 1)) * (r - low) + low) + out), mid + np.sin(ang) * (np.interp(ang, a, np.interp(h, (-0.055, 0.022), (0, 1)) * (r - low) + low) + out), z + h)
        step = 0.0385 / float(np.interp(np.pi * 0.90, a, r))
        where = np.pi * 0.90 + step * (np.arange(4) - 1.5)
        self.rack_top = at(where[3], 0.036, 0.0170)
        for i in (0, 1, 3) if self.shut else (0, 3):
            o, up = at(where[i], -0.018, 0.0190), at(where[i], 0.022, 0) - at(where[i], -0.055, 0)
            cell = self.box((0.0335, 0.098, 0.0260), (3, 3, 2), "cell", "Belt", body, o, V(np.cos(where[i]), np.sin(where[i]), 0), self.paint_cell, up=up)
            cell.carry = {"along": (cell.p - o) @ cell.told[1][1] / 0.098 + 0.5}
        span = np.linspace(where[0] - 0.62 * step, where[-1] + 0.62 * step, 12)
        for h, out, wide, name in ((-0.016, 0.0058, 0.072, "rack"), (-0.040, 0.0338, 0.013, "rack strap")):
            path = np.array([at(s, h, out) for s in span])
            if name == "rack strap":
                path[0], path[-1] = at(span[0], h, 0.008), at(span[-1], h, 0.008)
            nn = np.stack([np.cos(span), np.sin(span), 0 * span], 1)
            self.add(ribbon(path, nn, wide, 0.0030, name, "Belt", STUFF["rubber"], body, self.paint_strap))

    from coat_paint import (paint_coat, paint_skirt, paint_cape, paint_trousers, paint_collar, paint_scarf, paint_belt, paint_strap, paint_sling, paint_bag, paint_lid, paint_roll, paint_gloves, paint_boot, paint_sole, paint_sole_edge,
                            paint_hat, paint_band, paint_guard, paint_shin, paint_screen, paint_cell, paint_pump, paint_hem, paint_cap, paint_latch, paint_clasp, paint_tile, paint_lamp, paint_lead, paint_dial, paint_patch)
