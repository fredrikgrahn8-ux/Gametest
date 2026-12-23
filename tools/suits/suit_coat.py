"""
The waxed coat: every part of it on one person, and what is painted on each. What hangs loose comes from hang_coat.py; the rest is laid here on what is under it.
"""
from parts import *  # noqa: F401,F403
from hang_coat import Cut, HOLD, OVERLAP, SKIRT, CAPE
from surface import many, noise, creased

STUFF = {k: i for i, k in enumerate(("wax", "lining", "cord", "wool", "blanket", "leather", "canvas", "felt", "steel", "brass", "rubber", "glove", "knit"))}


# How many triangles each cloth has near by, and how thick the soles are.
SPEC = dict(triangles=dict(coat=2420, skirt=1160, trousers=620, cape=760, gloves=1120, boot=380), sole=0.024)
# The same for what is not cloth; what is not named here is as it is made.
THINNED = {"collar": 260, "scarf": 260, "belt": 190, "buckle": 90, "belt end": 70, "bag": 260, "bag strap": 70, "bag buckle": 60, "sling": 220, "roll": 240, "roll strap": 90, "roll buckle": 50, "bracer": 260,
           "bracer strap": 80, "gaiter": 420, "gaiter strap": 90, "sole": 200, "sole under": 90, "hat": 720, "hat band": 130,
           "screen": 110, "cell": 56, "rack": 60, "rack strap": 60, "tile": 90, "plate": 150, "eye": 80}
CHAINS = 8
FRONT = -np.pi / 2
# How far out from the neck's joint the collar stands at the most.
COLLAR = 0.090


class Suit:
    def __init__(self, P, cache):
        self.P, self.cut, self.spec = P, Cut(P), SPEC
        self.J = P.J
        self.floor = P.under["p"][:, 2].min()
        m = P.moves(HOLD)
        self.hung = {}
        for piece in ("trousers", "coat", "skirt", "cape"):
            d = np.load(f"{cache}/{P.who}-{piece}-{HOLD}.npz")
            w = d["w"].astype(float)
            f = d["f"]
            if piece == "cape":
                # It was laid where the arms are in the hold; it goes with what it lies on.
                there = P.lbs(self.hung["coat"]["p"], self.hung["coat"]["w"], m)
                w = carried(d["got"], dict(p=there, f=self.hung["coat"]["f"], w=self.hung["coat"]["w"]))
                w = four(drawn(w, edges_of(f), 60))
            p = P.lbs(d["got"], w, m, back=True)
            p = drawn(p, edges_of(f), 1, 0.4)
            self.hung[piece] = dict(p=p, f=f, w=w, start=d["start"], n=normals_of(p, f))
        self.up = {}
        rest = P.moves()
        for b in ("upperarm", "lowerarm"):
            for s in "lr":
                self.up[f"{b}_{s}"] = unit(rest[P.at[f"{b}_{s}"]][:3, :3].T @ V(0, 0, 1))
        self.gathered()
        c, k = self.hung["coat"], self.hung["skirt"]
        self.outer = tree(np.concatenate([c["p"], k["p"]]), np.concatenate([c["f"], k["f"] + len(c["p"])]))
        self.outer_form = dict(p=np.concatenate([c["p"], k["p"]]), f=np.concatenate([c["f"], k["f"] + len(c["p"])]), w=np.concatenate([c["w"], k["w"]]))
        self.pieces = []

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
        thick = np.array([np.percentile(r[k & (np.abs(t - s) < 0.02)], 90) for s in S])
        self.bracer_at = (S, np.polyval(np.polyfit(S, thick, 1), S) + 0.013)
        t, away, r = told(h["p"])
        most = np.interp(t, *self.bracer_at) - 0.004
        on = ease(t, 0.030, 0.055) * ease(t, L - 0.030, L - 0.055) * (r < 0.13) * (h["p"][:, 0] > 0)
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
        self.scarf()
        self.belt()
        self.sling_and_bag()
        self.tile()
        self.plate()
        self.cells()
        self.roll()
        self.bracer()
        self.gloves()
        self.gaiters()
        self.boots()
        self.hat()
        return self.pieces

    def add(self, piece):
        if piece.count is None and piece.name in THINNED:
            piece.count, piece.reach = THINNED[piece.name], 0.004
        self.pieces.append(piece)
        return piece

    def cloth(self):
        n = self.spec["triangles"]
        for name, slot, stuff, paint in (("coat", "ChestPlate", "wax", self.paint_coat), ("skirt", "ChestPlate", "wax", self.paint_skirt), ("trousers", "LegGuards", "wool", self.paint_trousers), ("cape", "Cloak", "wax", self.paint_cape)):
            h = self.hung[name]
            piece = Piece(name, slot, STUFF[stuff], h["p"], h["f"], h["w"], paint=paint, high=(h["p"], h["f"]), count=n[name], two_sided=name in ("skirt", "cape"))
            getattr(self, "told_" + name)(piece, h)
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
        c = self.J["neck_01"]
        p = h["p"]
        away = p[:, :2] - c[:2]
        r = np.linalg.norm(away, axis=1)
        least = COLLAR + 0.012 + 0.03 * np.maximum(c[2] - p[:, 2], 0)
        grow = np.maximum(least - r, 0) * (p[:, 2] > c[2] - 0.12)
        p = p + np.column_stack([away / np.maximum(r, 1e-6)[:, None] * grow[:, None], 0 * r])
        # Its own edge there lies down round the collar's foot.
        p[:, 2] -= np.maximum(p[:, 2] - (c[2] + 0.022), 0) * 0.8
        h["p"] = drawn(p, edges_of(h["f"]), 3, 0.4)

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
        back = max(m.p[(np.abs(m.p[:, 0]) < 0.2) & (m.p[:, 2] > self.cut.belt - 0.02), 1].max(initial=-9) for m in forms if m.piece.name not in ("bag", "flap", "bag strap", "bag buckle"))
        low = min(m.p[:, 2].min() for m in forms if m.piece.slot == "Boots")
        c, slope = self.hat_line
        return {"sole": round(float(self.floor - low), 4), "back": round(float(back - chest[1]), 4), "hat": [round(float(x), 4) for x in (c[2], c[1], slope)]}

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
        if form.piece.name == "skirt":
            a, t = form.v["angle"], form.v["down"]
            k = np.clip((a - (FRONT - OVERLAP)) / (2 * np.pi + 2 * OVERLAP) * CHAINS - 0.5, 0, CHAINS - 1)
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
        elif form.piece.name in ("bag", "flap", "bag strap", "bag buckle"):
            form.w[:] = 0
            form.w[:, at["bag"]] = 1

    def collar(self):
        """A storm collar of corduroy that stands, open in front, a little higher behind."""
        c = self.J["neck_01"]
        q = self.hung["coat"]["p"]
        z0 = c[2] - 0.006
        k = (np.abs(q[:, 2] - z0 - 0.004) < 0.010) & (np.hypot(q[:, 0], q[:, 1] - c[1]) < 0.13)
        n = 72
        a = np.linspace(np.radians(16), np.radians(344), n) - np.pi / 2          # from the left of the opening round behind to the right
        # No farther out than a scarf needs, whatever the shoulders do under it.
        r = np.minimum(hull_radius(np.stack([q[k][:, 0], q[k][:, 1] - c[1]], 1), a) + 0.004, COLLAR - 0.004)
        back = 0.5 - 0.5 * np.cos(a + np.pi / 2)
        high = 0.056 + 0.020 * back
        rows = []
        lean = 0.004 + 0.016 * (1 - back) + 0.010 * noise(np.stack([a * 1.5, a * 0], 1), 1.0, 3)
        def at(t, out):
            z = z0 - 0.026 + (high + 0.026) * t
            rr = r + lean * t - 0.004 * np.sin(np.pi * t) + out + 0.090 * np.clip(0.30 - t, 0, 1)
            fwd = -0.030 * t * (1 - back)                                         # the neck goes forward, and the collar with it
            return np.stack([np.cos(a) * rr, c[1] + fwd + np.sin(a) * rr, z + 0.0 * a], 1)
        for t, o in ((0.0, 0.004), (0.2, 0.004), (0.45, 0.004), (0.7, 0.004), (0.90, 0.0035), (0.985, 0.0015), (1.0, -0.0015), (0.975, -0.0035), (0.8, -0.004), (0.5, -0.004), (0.15, -0.004)):
            rows.append(at(t, o))
        share = lambda p: self.mix(p, ease(p[:, 2], z0, z0 + high.max()) * 0.35, "neck_01", "spine_03")
        q = sheet(rows, False, "collar", "ChestPlate", STUFF["cord"], share, self.paint_collar)
        if (normals_of(q.p, q.f)[:3 * n] * (q.p[:3 * n] - c) * V(1, 1, 0)).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        q.matters = 1.3
        self.add(q)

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
        q = tube(path, r, 12, "scarf", "ChestPlate", STUFF["knit"], lambda p: self.mix(p, 0.40 + 0 * p[:, 0], "neck_01", "spine_03"), self.paint_scarf, squash=0.80)
        self.add(q)

    def belt(self):
        z = self.cut.belt + 0.002
        a, r, mid = self.ring_at(z, 0.0015)
        w = 0.0235
        tilt = -0.004
        rows = []
        for x, o in ((-w, 0.0), (-w, 0.0028), (-w + 0.0016, 0.0042), (w - 0.0016, 0.0042), (w, 0.0028), (w, 0.0)):
            rr = r + o
            rows.append(np.stack([np.cos(a) * rr, mid + np.sin(a) * rr, z - x + tilt * np.sin(a)], 1))
        body = lambda p: self.mix(p, 0.55 + 0 * p[:, 0], "pelvis", "spine_01")
        q = self.add(sheet(rows, True, "belt", "Belt", STUFF["leather"], body, self.paint_belt))
        # The buckle: a frame and its tongue, a little to the left of the middle, and the belt's end through a loop.
        rr = float(np.interp(-np.pi / 2 + 0.10, a, r)) + 0.0045
        at = lambda ang, out, h: np.stack([np.cos(ang) * (rr + out), mid + np.sin(ang) * (rr + out), z + h + 0 * ang], -1)
        s = np.linspace(0, 1, 41)
        k = 2 * np.pi * s
        sx, sy = np.sign(np.cos(k)) * np.abs(np.cos(k)) ** 0.35, np.sign(np.sin(k)) * np.abs(np.sin(k)) ** 0.35
        frame = at(-np.pi / 2 + 0.06 + 0.024 / rr * sx, 0.0035, 0.0315 * sy)
        self.add(tube(frame, 0.0032, 6, "buckle", "Belt", STUFF["brass"], body, self.paint_metal, caps=False, ref=(0, -1, 0)))
        tongue = at(np.linspace(-np.pi / 2 + 0.06 - 0.024 / rr, -np.pi / 2 + 0.06 + 0.026 / rr, 5), np.array([0.003, 0.006, 0.0075, 0.007, 0.0045]), 0 * np.arange(5.0))
        self.add(tube(tongue, 0.0024, 5, "tongue", "Belt", STUFF["brass"], body, self.paint_metal))
        end = np.linspace(-np.pi / 2 - 0.02, -np.pi / 2 - 0.72, 16)
        path = np.stack([np.cos(end) * (np.interp(end % (2 * np.pi), a % (2 * np.pi), r, period=2 * np.pi) + 0.0050), mid + np.sin(end) * (np.interp(end % (2 * np.pi), a % (2 * np.pi), r, period=2 * np.pi) + 0.0050), z + 0.001 - 0.004 * np.linspace(0, 1, 16) ** 2], 1)
        self.add(ribbon(path, np.stack([np.cos(end), np.sin(end), 0 * end], 1), 0.040, 0.003, "belt end", "Belt", STUFF["leather"], body, self.paint_strap))

    def sling_and_bag(self):
        """A canvas bag at the left hip, on a broad strap over the right shoulder and under the cape."""
        J, cut = self.J, self.cut
        out = unit(V(0.80, 0.60, 0))
        across = unit(V(-0.60, 0.80, 0))
        z = cut.belt
        reach = self.outer.ray_cast(Vector(V(0, cut.trunk.middle(np.array([z - 0.1]))[0], z - 0.12) + out * 0.6), Vector(-out), 0.7)
        side = np.array(reach[0]) if reach[0] else V(0.2, 0.1, z)
        size = (0.285, 0.250, 0.100)
        middle = V(side[0], side[1], z - 0.165) + out * (size[2] / 2 + 0.004)
        axes = np.array([across, V(0, 0, 1), out])
        if np.linalg.det(axes) < 0:
            axes[0] = -axes[0]
        # It sags at the bottom, and its top is pressed together.
        def sag(q):
            q = q.copy()
            q[:, 2] *= 1 - 0.34 * ease(q[:, 1], 0.1, 1.0)
            q[:, 0] *= 1 - 0.05 * ease(q[:, 1], 0.0, 1.0) + 0.02 * ease(-q[:, 1], 0.2, 1)
            q[:, 1] -= 0.05 * (1 - q[:, 0] ** 2) * ease(-q[:, 1], 0.3, 1)
            return q
        w = self.bone(pelvis=1)
        self.bag_at = middle + V(0, 0, size[1] / 2 + 0.02)
        def shaped(q):
            shaped.round = np.maximum(np.abs(q[:, 0]), np.abs(q[:, 1]))
            return sag(q)
        q = self.add(rounded(size, (10, 8, 4), 7, "bag", "Backpack", STUFF["canvas"], w, middle, axes, self.paint_bag, bulge=0.012, shape=shaped))
        q.carry = dict(round=shaped.round)
        # The flap: over the top from behind and down the front.
        x = np.linspace(-1, 1, 13)
        rows = []
        hy, hz = size[1] / 2, size[2] / 2
        for s, (y, d) in enumerate(((hy - 0.055, -hz * 0.80), (hy - 0.006, -hz * 0.72), (hy + 0.0085, -hz * 0.40), (hy + 0.0105, 0.0), (hy + 0.0065, hz * 0.52), (hy - 0.012, hz * 0.80), (hy - 0.05, hz * 1.03), (hy - 0.10, hz * 1.22), (hy - 0.150, hz * 1.275), (hy - 0.156, hz * 1.26))):
            half = size[0] / 2 * (0.985 + 0.02 * min(s, 6) / 6)
            bow = 0.012 * (1 - x ** 2) * ease(np.array([s]), 4, 8)[0]
            dip = 0.010 * np.abs(x) ** 3 * (s > 7)
            rows.append(middle + np.outer(x * half, axes[0]) + np.outer(np.full(13, y) + dip, axes[1]) + np.outer(np.full(13, d) + bow - 0.006 * x ** 4, axes[2]))
        q = sheet(rows, False, "flap", "Backpack", STUFF["canvas"], w, self.paint_flap, two_sided=True)
        if (normals_of(q.p, q.f) @ out).mean() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        self.add(q)
        for s in (-0.27, 0.27):
            y = np.array([hy + 0.010, hy - 0.010, hy - 0.05, hy - 0.10, hy - 0.15, hy - 0.19])
            d = np.array([hz * 0.42, hz * 0.86, hz * 1.08, hz * 1.27, hz * 1.33, hz * 1.12]) + 0.0125
            path = middle + s * size[0] * axes[0] + np.outer(y, axes[1]) + np.outer(d, axes[2])
            path = spline(path, 14)
            nn = unit(np.cross(np.gradient(path, axis=0), axes[0]))
            nn *= np.sign((nn @ out).sum())
            self.add(ribbon(path, nn, 0.024, 0.0028, "bag strap", "Backpack", STUFF["rubber"], w, self.paint_strap))
            b = middle + s * size[0] * axes[0] + axes[1] * (hy - 0.135) + axes[2] * (hz * 1.33 + 0.018)
            k = 2 * np.pi * np.linspace(0, 1, 25)
            sx, sy = np.sign(np.cos(k)) * np.abs(np.cos(k)) ** 0.4, np.sign(np.sin(k)) * np.abs(np.sin(k)) ** 0.4
            self.add(tube(b + np.outer(sx * 0.0165, axes[0]) + np.outer(sy * 0.012, axes[1]), 0.0019, 5, "bag buckle", "Backpack", STUFF["brass"], w, self.paint_metal, caps=False, ref=out))
        # The strap itself: over the coat, from the bag's back corner up over the right shoulder and down in front to the other.
        up = J["upperarm_l"][2]
        neck = J["neck_01"]
        x0 = -0.52 * abs(J["upperarm_r"][0])
        m = cut.trunk.middle(np.array([J["spine_03"][2]]))[0]
        corner = lambda sgn: middle + axes[0] * sgn * size[0] * 0.44 + axes[1] * (hy - 0.02) - axes[2] * hz * 0.4
        front, back = sorted((corner(-1), corner(1)), key=lambda q: q[1])
        path = [front, V(front[0] - 0.030, front[1] - 0.045, z + 0.02), V(0.085, m - 0.13, J["spine_03"][2] - 0.03), V(-0.010, m - 0.14, J["spine_03"][2] + 0.09), V(x0 * 0.86, m - 0.10, up - 0.03), V(x0, neck[1] - 0.045, up + 0.040),
                V(x0, neck[1] + 0.010, up + 0.058), V(x0 * 0.95, neck[1] + 0.065, up + 0.035), V(x0 * 0.62, m + 0.13, up - 0.09), V(0.010, m + 0.16, J["spine_03"][2] + 0.02), V(0.115, m + 0.14, z + 0.06), V(back[0] - 0.03, back[1] + 0.01, z - 0.005), back]
        path = spline(path, 90)
        trunk = np.stack([0 * path[:, 0], cut.trunk.middle(path[:, 2]), path[:, 2]], 1)
        way = path - trunk
        top = ease(path[:, 2], up - 0.02, up + 0.04)[:, None]
        way = unit(way) * (1 - top) + V(-0.05, 0, 1) * top
        on, no = laid(path, self.outer, way, 0.0075, even=60)
        for i, e in ((0, front), (len(on) - 1, back)):
            k = np.arange(8) if i == 0 else np.arange(len(on) - 8, len(on))
            t = np.linspace(1, 0, 8) if i == 0 else np.linspace(0, 1, 8)
            on[k] = on[k] * (1 - t[:, None]) + path[k] * t[:, None]
            no[k] = unit(no[k] * (1 - t[:, None]) + unit(out + V(0, 0, 0.3)) * t[:, None])
        self.bag_corners = np.array([front, back])
        w2 = self.like_outer
        self.add(ribbon(on, no, 0.044, 0.0030, "sling", "Harness", STUFF["canvas"], w2, self.paint_sling))
        self.sling_path = on

    def roll(self):
        """What one sleeps in: the coat's own heat-mirror cloth, filled in rows and rolled, on two straps under the cape behind."""
        cut = self.cut
        z = cut.belt + 0.082
        m = cut.trunk.middle(np.array([z]))[0]
        r = 0.049
        y = self.outer.ray_cast(Vector((0, 0.7, z)), Vector((0, -1, 0)), 0.9)[0]
        y = (y[1] if y else m + 0.14) + r + 0.006
        x = np.linspace(-0.205, 0.205, 25)
        path = np.stack([x, y - 0.055 * (np.abs(x) / 0.205) ** 2.2, z - 0.016 * (np.abs(x) / 0.205) ** 2 + 0.004 * np.sin(x * 23)], 1)
        w = self.bone(pelvis=0.45, spine_01=0.55)
        bump = lambda q: r * (1 + 0.070 * (noise(np.stack([q * 9, 0 * q], 1), 0.7, 8) - 0.5) * 2)
        cinch = 1 - 0.16 * np.exp(-((np.abs(x) - 0.115) / 0.012) ** 2)
        ends = 1 - 0.10 * ease(np.abs(x), 0.188, 0.205)
        q = tube(path, bump(x) * cinch * ends, 22, "roll", "Backpack", STUFF["lining"], w, self.paint_roll, ref=(0, 0, 1))
        self.add(q)
        for s in (-0.115, 0.115):
            k = np.linspace(0, 2 * np.pi, 29)
            c = V(s, np.interp(s, x, path[:, 1]), np.interp(s, x, path[:, 2]))
            d = np.stack([0 * k, np.cos(k), np.sin(k)], 1)
            self.add(ribbon(c + d * (r * 0.85 + 0.0035), d, 0.022, 0.0026, "roll strap", "Backpack", STUFF["rubber"], w, self.paint_strap))
            b = c + V(0, 0.80, 0.60) * (r * 0.85 + 0.0080)
            t = 2 * np.pi * np.linspace(0, 1, 25)
            sx, sy = np.sign(np.cos(t)) * np.abs(np.cos(t)) ** 0.4, np.sign(np.sin(t)) * np.abs(np.sin(t)) ** 0.4
            self.add(tube(b + np.outer(sx * 0.0155, V(1, 0, 0)) + np.outer(sy * 0.011, V(0, -0.6, 0.8)), 0.0018, 5, "roll buckle", "Backpack", STUFF["brass"], w, self.paint_metal, caps=False, ref=(0, 0.8, 0.6)))

    def bracer(self):
        """A sheet of steel bent round the outside of the left forearm, over the sleeve."""
        J = self.J
        a, b = J["lowerarm_l"], J["hand_l"]
        d = unit(b - a)
        e = self.up["lowerarm_l"]
        e = unit(e - (e @ d) * d)
        g = np.cross(d, e)
        L = np.linalg.norm(b - a)
        s0, s1 = 0.055, L - 0.055
        q = self.hung["coat"]["p"]
        rel = q - a
        t = rel @ d
        k = (t > s0 - 0.02) & (t < s1 + 0.02) & (np.linalg.norm(rel - np.outer(t, d), axis=1) < 0.10)
        ang = np.arctan2(rel[k] @ g, rel[k] @ e)
        rad = np.linalg.norm(rel[k] - np.outer(t[k], d), axis=1)
        half = np.radians(84)
        S, A = np.linspace(s0, s1, 15), np.linspace(-half, half, 17)
        base = np.interp(S, *self.bracer_at)
        rows = []
        corner = lambda s: np.clip(1 - (np.clip(np.abs((s - (s0 + s1) / 2) / ((s1 - s0) / 2)) - 0.80, 0, 1) / 0.20) ** 2 * 0.10, 0, 1)
        flare = lambda s: 0.0035 * ease(s, s0 + 0.018, s0) + 0.0030 * ease(s, s1 - 0.016, s1)
        def line(s, r, o):
            x = A * corner(s)
            return a + s * d + ((r + flare(s) + o)[None] * np.cos(x))[:, None] * e * 1.0 + ((r + flare(s) + o)[None] * np.sin(x))[:, None] * g
        rows = [line(s, np.array(r), 0.0) for s, r in zip(S, base)]
        w = self.bone(lowerarm_l=1)
        # Outside, over the edge, and the inside as far as one sees it.
        thick = 0.0022
        R = np.array(rows)
        n = normals_of(R.reshape(-1, 3), grid(R.shape[1], R.shape[0], False)).reshape(R.shape)
        if (n * (R - (a + np.outer(S, d))[:, None])).sum() < 0:
            n = -n
        self.add(self.shell(R, n, thick, "bracer", "ArmGuards", STUFF["steel"], w, self.paint_bracer))
        s = (s0 + s1) / 2 + 0.002
        self.box((0.047, 0.076, 0.0135), (3, 4, 2), "screen", "ArmGuards", w, a + s * d + e * (float(np.interp(s, S, base)) + 0.0085), e, self.paint_screen, up=d)
        for s in (s0 + 0.030, s1 - 0.027):
            r = float(np.interp(s, S, base))
            x = np.linspace(half * 0.86, 2 * np.pi - half * 0.86, 20)
            near = np.abs(t[k] - s) < 0.016
            rr = np.array([max(np.percentile(rad[near & (np.abs((ang - q_ + np.pi) % (2 * np.pi) - np.pi) < 0.4)], 85) if (near & (np.abs((ang - q_ + np.pi) % (2 * np.pi) - np.pi) < 0.4)).sum() > 3 else r, 0.6 * r) for q_ in x]) + 0.001
            rr[[0, -1]] = r + thick + 0.0005
            rr = np.convolve(np.r_[rr[:1], rr, rr[-1:]], [0.25, 0.5, 0.25], "valid")
            path = a + s * d + (rr * np.cos(x))[:, None] * e + (rr * np.sin(x))[:, None] * g
            self.add(ribbon(path, path - (a + s * d), 0.020, 0.0024, "bracer strap", "ArmGuards", STUFF["rubber"], w, self.paint_strap))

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

    def gaiters(self):
        """Canvas from under the knee and out over the boot's instep, buttoned on the outside, with a strap at the top."""
        J, U = self.J, self.P.under
        for s, x in (("l", 1), ("r", -1)):
            a, b = self.leg(s)
            d = unit(b - a)
            ahead = unit(V(J[f"ball_{s}"][0] - b[0], J[f"ball_{s}"][1] - b[1], 0))
            f = unit(ahead - (ahead @ d) * d)
            g = np.cross(d, f)
            L = np.linalg.norm(b - a)
            q = np.concatenate([self.hung["trousers"]["p"], U["p"]])
            q = q[(q[:, 0] * x > 0)]
            rel = q - a
            t = rel @ d
            n = 44
            A = np.linspace(0, 2 * np.pi, n, endpoint=False)
            S = np.linspace(0.105, L - 0.012, 20)
            rows = []
            for i, z in enumerate(S):
                k = np.abs(t - z) < 0.014
                r = hull_radius(np.stack([rel[k] @ f, rel[k] @ g], 1), A)
                rows.append(r)
            R = np.array(rows)
            low = ease(S, L - 0.075, L + 0.01)[:, None]
            front = np.maximum(np.cos(A), 0)[None]
            # Stiff cloth: straight from the calf down, and out over the boot.
            for i in range(1, len(R)):
                R[i] = np.maximum(R[i], R[i - 1] - 0.0045)
            R = drawn(R, edges_of(np.stack([np.arange(len(R) - 2), np.arange(1, len(R) - 1), np.arange(2, len(R))], 1)), 3, 0.5)
            R = R + 0.0065 + low * (0.0125 + 0.012 * front ** 1.5)
            wr = many(np.stack([np.repeat(A[None], len(S), 0) * 0.055, np.repeat(S[:, None], n, 1), np.full((len(S), n), 0.3 * x)], -1).reshape(-1, 3), (0.06, 0.020, 0.05), 17 + (x > 0), 3).reshape(len(S), n)
            R += (wr - 0.5) * 0.016 * (0.35 + 0.65 * ease(S, 0.18, L - 0.02)[:, None])
            drop = low * 0.012 * front ** 2
            ring = a + (S[:, None] + drop)[..., None] * d + (R * np.cos(A))[..., None] * f + (R * np.sin(A))[..., None] * g
            ring = np.concatenate([ring[:1] - (ring[:1] - (a + S[0] * d)) * 0.09, ring, ring[-1:] - (ring[-1:] - (a + S[-1] * d)) * 0.05])
            w = lambda p: self.mix(p, ease((p - a) @ d, L - 0.035, L + 0.02), f"foot_{s}", f"calf_{s}")
            q = sheet(ring, True, "gaiter", "LegGuards", STUFF["canvas"], w, self.paint_gaiter)
            if (normals_of(q.p, q.f) * (ring - ring.mean(1, keepdims=True)).reshape(-1, 3)).sum() < 0:
                q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
                q.atlas = q.uv
            q.told = (a, d, f, g, L, x)
            q.tint = 0.62
            self.add(q)
            top = ring[3]
            c = a + S[2] * d
            closed = np.concatenate([top, top[:1]])
            self.add(ribbon(closed + unit(closed - c) * 0.0012, closed - c, 0.021, 0.0026, "gaiter strap", "LegGuards", STUFF["rubber"], self.bone(**{f"calf_{s}": 1}), self.paint_strap))

    def boots(self):
        """A plain laced boot on a thick sole with a heel; the sole's pattern is what is seen in the ground behind."""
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
            t = 0.0050 + 0.0035 * ease(u, 0.13, 0.20) + 0.002 * ease(low, 0.10, 0.03)
            r = np.zeros(len(q), bool)
            r[rims(g["f"])] = True
            p = q + g["n"] * t[:, None]
            # A toe cap has room over the toes.
            p[:, 2] += 0.010 * ease(u, 0.12, 0.19) * ease(low, 0.015, 0.05)
            p = drawn(p, edges_of(g["f"]), 10, 0.5, hold=lambda a_, b_: np.where(r[:, None], a_, b_))
            p[:, 2] = np.maximum(p[:, 2], self.floor + 0.004)
            piece = Piece("boot", "Boots", STUFF["leather"], p, g["f"], four(g["w"]), high=(p, g["f"]), paint=self.paint_boot, count=self.spec["triangles"]["boot"])
            piece.told = (ankle, ahead, aside, x, u.max())
            piece.matters, piece.reach = 1.2, 0.006
            piece.panels = lambda p_, f_, o=ankle, d=aside: ((p_[f_].mean(1) - o) @ d > 0) * 1
            # How far up along the front of the foot a point is: forward at the toes, and then up the leg.
            piece.carry = dict(way=0.10 - np.where(low > 0.055, (p - ankle) @ unit(ahead - V(0, 0, 0.8)), (p - ankle) @ ahead))
            self.add(piece)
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
        """Felt, soft and low, with a brim that dips before and behind so that water runs off beyond the collar."""
        h = self.P.head
        ey = (self.J["eye_l"] + self.J["eye_r"]) / 2
        # Over a knot at the nape it sits level and does not dip behind.
        knot = self.P.who == "woman"
        c = V(0, ey[1] + 0.084, ey[2] + (0.041 if knot else 0.034))
        slope, behind = (-0.05, 0.55) if knot else (-0.17, 1.1)
        self.hat_line = (c, slope)
        q = h["p"]
        above = q[:, 2] - (c[2] + slope * (q[:, 1] - c[1]))
        k = np.abs(above) < 0.010
        n = 80
        A = np.linspace(0, 2 * np.pi, n, endpoint=False) - np.pi / 2          # the front first
        r = hull_radius(np.stack([q[k][:, 0], q[k][:, 1] - c[1]], 1), A) + 0.0085
        top = above.max()
        soft = lambda f_, z: (many(np.stack([np.cos(A) * f_, np.sin(A) * f_, 0 * A + z], 1), 0.75, 23, 2) - 0.5)
        def ring(rr, z):
            y = np.sin(A) * rr
            return np.stack([np.cos(A) * rr, c[1] + y, c[2] + z + slope * y], 1)
        high = top + 0.009
        rows = []
        for t, m in ((1.0, 0.03), (0.998, 0.28), (0.985, 0.50), (0.955, 0.68), (0.90, 0.81), (0.80, 0.905), (0.67, 0.96), (0.50, 0.985), (0.28, 0.975), (0.10, 0.955), (0.0, 0.0)):
            if t == 0.0:
                break
            rows.append((t, m))
        crown = []
        for z, m in ((0.0, 1.0), (0.12, 1.018), (0.30, 1.020), (0.48, 0.995), (0.64, 0.945), (0.78, 0.865), (0.89, 0.750), (0.96, 0.60), (0.995, 0.43), (1.00, 0.24), (1.00, 0.04)):
            dent = soft(1.0, z * 1.3) * 0.022 * ease(np.array([z]), 0.15, 0.7)[0]
            pinch = 0.004 * np.exp(-((np.abs((A + np.pi / 2 + np.pi) % (2 * np.pi) - np.pi) - 0.55) / 0.30) ** 2) * ease(np.array([z]), 0.45, 0.8)[0]
            # A crease from front to back, as where one takes hold of it.
            crease = 0.005 * np.exp(-(np.cos(A) * m / 0.30) ** 2) * ease(np.array([1 - m]), 0.2, 0.6)[0] * (1 - 0.35 * np.sin(A) * m)
            crown.append(ring(r * m + (dent - pinch) * (m > 0.1), high * z + 0.5 * dent - crease))
        w = self.bone(head=1)
        front, back = np.maximum(-np.sin(A), 0), np.maximum(np.sin(A), 0)
        wide = 0.051 + 0.009 * front + 0.011 * back
        def brim(t, o):
            wave = (soft(1.0, 3.0) * 0.040 + 0.006 * np.sin(2 * A + 0.5) - 0.005 * np.sin(A - 0.8)) * t ** 1.5
            drop = -(0.012 * t + 0.018 * t * t * (1.0 + 0.75 * front ** 1.5 + behind * back ** 1.5)) + 0.003 * t * t * (1 - np.maximum(front, back))
            return ring(r + 0.001 + wide * t, drop + wave + o)
        T = 0.0032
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
        # The band with its windows, and the eye at the left temple.
        a = np.r_[A, A[:1] + 2 * np.pi]
        rr = np.r_[r, r[:1]] * 1.012 + 0.0016
        band = np.stack([np.cos(a) * rr, c[1] + np.sin(a) * rr, c[2] + 0.0125 + slope * np.sin(a) * rr], 1)
        self.add(ribbon(band[::2], np.stack([np.cos(a), np.sin(a), 0 * a], 1)[::2], 0.0135, 0.0022, "hat band", "Helmet", STUFF["steel"], w, self.paint_band))

        z = np.radians(-28)
        out = V(np.cos(z), np.sin(z), 0)
        o = V(0, c[1], 0) + out * (float(np.interp(z, a, rr, period=2 * np.pi)) + 0.0050)
        o[2] = c[2] + 0.0150 + slope * (o[1] - c[1])
        self.box((0.026, 0.034, 0.015), (3, 3, 2), "eye", "Helmet", w, o, out, self.paint_eye)

    # ---- what is hard
    def box(self, size, cells, name, slot, w, at, out, paint, up=(0, 0, 1), more=()):
        """A small box of painted sheet: its face looks out, and it stands along up."""
        out = unit(np.asarray(out, float))
        up = np.asarray(up, float)
        up = unit(up - (up @ out) * out)
        axes = np.array([np.cross(up, out), up, out])
        q = rounded(size, cells, 9, name, slot, STUFF["steel"], w, at, axes, paint)
        q.told, q.matters = (at, axes, size, *more), 1.6
        return self.add(q)

    def tile(self):
        """The lamp and what answers for one, on the carrying strap in front, under the cape's edge."""
        path = self.sling_path
        mid = self.cut.trunk.middle(path[:, 2])
        front = np.nonzero(path[:, 1] < mid - 0.03)[0]
        i = front[np.argmin(np.abs(path[front, 2] - (self.cut.belt + 0.115)))]
        out = unit(V(path[i, 0], path[i, 1] - mid[i], 0))
        way = path[i + 1] - path[i - 1]
        self.box((0.036, 0.062, 0.015), (3, 4, 2), "tile", "Harness", self.like_outer, path[i] + out * 0.0100, out, self.paint_tile, up=way * np.sign(way[2]))

    def plate(self):
        """A bent plate at the nape, over the cape, that the cape hangs from."""
        h, c = self.hung["cape"], self.J["neck_01"]
        cape = tree(h["p"], h["f"])
        A, Z = np.linspace(-0.54, 0.54, 13), np.linspace(c[2] - 0.068, c[2] - 0.006, 7)
        R = np.zeros((len(Z), len(A), 3))
        for i, z in enumerate(Z):
            r = []
            for a in A:
                way = V(np.sin(a), np.cos(a), 0)
                hit = cape.ray_cast(Vector(V(c[0], c[1], z) + way * 0.5), Vector(-way), 0.6)
                r.append(np.hypot(hit[0][0] - c[0], hit[0][1] - c[1]) if hit[0] else np.nan)
            r = np.array(r)
            r = np.where(np.isnan(r), np.nanmedian(r), r)
            # The plate is bent once and does not follow the cloth's folds.
            fit = np.polyval(np.polyfit(A, r, 2), A)
            fit += max(np.percentile(r - fit, 85) - 0.001, 0)
            R[i] = V(c[0], c[1], z) + np.stack([np.sin(A) * fit, np.cos(A) * fit, 0 * A], 1)
        n = normals_of(R.reshape(-1, 3), grid(R.shape[1], R.shape[0], False)).reshape(R.shape)
        if n[..., 1].mean() < 0:
            n = -n
        source = dict(p=h["p"], f=h["f"], w=h["w"])
        w = self.like(source, R[3, 6])
        q = self.shell(R + n * 0.0015, n, 0.0075, "plate", "Cloak", STUFF["steel"], w, self.paint_plate)
        q.matters = 1.3
        self.add(q)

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
        step = 0.0305 / float(np.interp(np.pi * 0.84, a, r))
        where = np.pi * 0.84 + step * (np.arange(4) - 1.5)
        for i, charge in ((0, 4), (1, 2), (3, 1)):
            o, up = at(where[i], -0.016, 0.0190), at(where[i], 0.022, 0) - at(where[i], -0.055, 0)
            self.box((0.0255, 0.078, 0.0235), (3, 3, 2), "cell", "Belt", body, o, V(np.cos(where[i]), np.sin(where[i]), 0), self.paint_cell, up=up, more=(charge,))
        span = np.linspace(where[0] - 0.62 * step, where[-1] + 0.62 * step, 12)
        for h, out, wide, name in ((-0.016, 0.0058, 0.060, "rack"), (-0.034, 0.0318, 0.013, "rack strap")):
            path = np.array([at(s, h, out) for s in span])
            if name == "rack strap":
                path[0], path[-1] = at(span[0], h, 0.008), at(span[-1], h, 0.008)
            nn = np.stack([np.cos(span), np.sin(span), 0 * span], 1)
            self.add(ribbon(path, nn, wide, 0.0030, name, "Belt", STUFF["rubber"], body, self.paint_strap))

    from coat_paint import (paint_screen, paint_cell, paint_tile, paint_plate, paint_band, paint_eye,
                            paint_coat, paint_skirt, paint_cape, paint_trousers, paint_collar, paint_scarf, paint_belt, paint_strap, paint_sling, paint_metal, paint_bag, paint_flap, paint_roll, paint_bracer,
                            paint_gloves, paint_gaiter, paint_boot, paint_sole, paint_sole_edge, paint_hat)
