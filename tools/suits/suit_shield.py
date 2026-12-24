"""
The shield: all that is hard is in front. A padded jacket with a broad plate from the collar to the belt, an apron of two plates over the thighs, shells for shins and
forearms, and a helmet with a brim that is short in front and long over the neck. Behind there are only straps and a small pack. It is made of the coat's own cloth and parts.
"""
from suit_coat import *  # noqa: F401,F403
import suit_coat

# Its own parts; see THINNED for how many there can be of all.
THINNED.update({"breast": 480, "gorget": 130, "apron": 60, "apron strap": 16, "cross": 80, "pack": 90, "pack lid": 80, "helmet": 400, "helmet band": 80, "right guard": 130, "guard strap": 16})
HIS.update(trousers=1.15, breast=1.2, helmet=1.2, apron=1.1)
SHIELD = dict(triangles=dict(coat=880, trousers=410, gloves=440, boot=190), sole=0.024)


class Suit(suit_coat.Suit):
    turned_down = False

    def __init__(self, P, cache):
        super().__init__(P, cache)
        self.spec = dict(SHIELD, triangles={k: self.many(P, k, v) for k, v in SHIELD["triangles"].items()})
        c, k = self.hung["coat"], self.hung["trousers"]
        self.outer_form = {i: np.concatenate([c[i], k[i] + (len(c["p"]) if i == "f" else 0)]) for i in ("p", "f", "w")}
        self.outer = tree(self.outer_form["p"], self.outer_form["f"])

    @staticmethod
    def shin_ends(turn):
        """The shell goes up over the knee in front, and is low behind so that the knee can bend."""
        c = np.cos(turn)
        return -0.092 * np.maximum(c, 0) ** 1.6 + 0.034 * np.maximum(-c, 0) ** 1.5, 0.014 * np.maximum(c, 0) ** 2 - 0.030 * np.maximum(-c, 0) ** 1.5

    def make(self):
        for part in (self.cloth, self.collar, self.belt, self.cells, self.guard, self.right_guard, self.breast, self.crossed, self.pack, self.leads, self.gloves, self.boots, self.shins, self.apron, self.helmet):
            part()
        return self.pieces

    def cloth(self):
        for name, slot, stuff, paint in (("coat", "ChestPlate", "wax", self.paint_quilt), ("trousers", "LegGuards", "wool", self.paint_trousers)):
            h = self.hung[name]
            piece = Piece(name, slot, STUFF[stuff], h["p"], h["f"], h["w"], paint=paint, high=(h["p"], h["f"]), count=self.spec["triangles"][name])
            getattr(self, "told_" + name)(piece, h)
            piece.keys = self.keys.get(name, {})
            self.add(piece)

    def bones(self):
        """Nothing hangs loose on it."""
        return []

    def weights(self, form, names):
        pass

    # ---- plates
    @staticmethod
    def outline(n, m, power, narrow=None):
        """A field of n by m from -1 to 1 whose corners are round: where across each point is at each height."""
        v = np.linspace(-1, 1, m)
        v = np.sign(v) * (1 - (1 - np.abs(v)) ** 1.25)
        half = np.maximum(np.maximum(1 - np.abs(v) ** power, 0) ** (1 / power), 0.80)
        if narrow is not None:
            half = half * narrow(v)
        return np.linspace(-1, 1, n)[None] * half[:, None], np.repeat(v[:, None], n, 1)

    def round_limb(self, joint, a, d, f, g, t, ring, gap=0.0, near=0.018):
        """How far out the cloth is round a limb, so far along it, as a string drawn round it."""
        k = self.P.share(self.outer_form["w"], joint) > 0.35
        rel = self.outer_form["p"][k] - a
        far = np.abs(rel @ d - t)
        rel = rel[far < max(near, np.sort(far)[20])]
        return hull_radius(np.stack([rel @ f, rel @ g], 1), ring % (2 * np.pi)) + gap

    def limb_plate(self, name, slot, joints, reach, turns, gap, w, paint, thick=0.0042, size=(19, 13), more=None, arm=False):
        """A plate that lies outside a limb: reach is where along it, in metres from its upper joint, turns where round it, in degrees from ahead."""
        a, b = self.J[joints[0]], self.J[joints[1]]
        d = unit(b - a)
        ahead = V(0, -1, 0) if not arm else self.up[joints[0]]
        f = unit(ahead - (ahead @ d) * d)
        g = np.cross(d, f)
        A = np.linspace(0, 2 * np.pi, 48, endpoint=False)
        waves = np.column_stack([np.ones(48)] + [h(i * A) for i in (1, 2, 3) for h in (np.cos, np.sin)])
        R = np.array([waves @ np.linalg.lstsq(waves, self.round_limb(joints[0], a, d, f, g, z, A), rcond=None)[0] for z in np.linspace(*reach, 9)])
        fit = np.array([np.polyfit(np.linspace(0, 1, 9), R[:, i], 2) for i in range(48)])
        x, y = self.outline(size[0], size[1], 5)
        turn, v = np.radians((turns[0] + turns[1]) / 2 + x * (turns[1] - turns[0]) / 2), (y + 1) / 2
        k = (turn % (2 * np.pi)) / (2 * np.pi) * 48
        i, j = np.floor(k).astype(int) % 48, (np.floor(k).astype(int) + 1) % 48
        at = lambda q: fit[q, 0] * v ** 2 + fit[q, 1] * v + fit[q, 2]
        far = at(i) * (1 - k % 1) + at(j) * (k % 1) + gap + (0 if more is None else more(turn, v))
        out = np.cos(turn)[..., None] * f + np.sin(turn)[..., None] * g
        q = self.plated(a + (reach[0] + v * (reach[1] - reach[0]))[..., None] * d + far[..., None] * out, out, thick, name, slot, w, paint)
        q.told = (a, d, f, g, reach, turns)
        return q

    def plated(self, p, out, thick, name, slot, w, paint):
        """Points of a plate made into a sheet with a thickness."""
        n = unit(np.cross(np.gradient(p, axis=1), np.gradient(p, axis=0)))
        n = np.where((n * out).sum(-1, keepdims=True) < 0, -n, n)
        q = self.shell(p, n, thick, name, slot, STUFF["shell"], w, paint)
        q.count, q.reach, q.width = self.many(self.P, name, THINNED[name]), 0.0030, q.told
        self.pieces.append(q)
        return q

    @staticmethod
    def edge_long(q):
        """How long a plate is, down it."""
        return float(np.ptp(q.uv[..., 1]))

    def strapped(self, name, slot, joint, frame, t, turns, wide, w):
        """A strap round the back of a limb, from one edge of its plate to the other."""
        a, d, f, g = frame
        ring = np.radians(np.linspace(*turns, 22))
        out = np.cos(ring)[:, None] * f + np.sin(ring)[:, None] * g
        self.add(ribbon(a + t * d + out * self.round_limb(joint, a, d, f, g, t, ring, 0.0025)[:, None], out, wide, 0.0026, name, slot, STUFF["rubber"], w, self.paint_strap))

    def breast(self):
        """One broad plate from the collar to the belt. It is cut out at the right shoulder for the stock, and a ridge down it turns away what comes from in front."""
        cut, J = self.cut, self.J
        lo, hi = cut.belt + 0.030, J["upperarm_l"][2] + 0.012
        x, y = self.outline(33, 21, 6, narrow=lambda v: 0.94 - 0.05 * v)
        z, turn = hi + (lo - hi) * (y + 1) / 2, np.radians(4 + 58 * x)
        high = np.clip((hi - z) / (hi - lo), 0, 1)
        far = np.zeros_like(z)
        for i, h in enumerate(z[:, 0]):
            a, r, _ = self.ring_at(h, 0.0, band=0.02)
            a = (a + np.pi / 2 + np.pi) % (2 * np.pi) - np.pi
            o = np.argsort(a)
            far[i] = np.interp(turn[i], a[o], r[o], period=2 * np.pi)
        far = evened(far, 14)
        far += 0.016 + 0.016 * np.cos(np.clip(turn * 1.3, -1.57, 1.57)) * np.sin(np.pi * np.clip(high * 0.92 + 0.10, 0, 1)) + 0.007 * np.exp(-(turn / 0.10) ** 2) * ease(high, 0.05, 0.2)
        # The right corner above is cut away in a slant.
        z = z - 0.105 * ease(turn, np.radians(-18), np.radians(-46)) * ease(high, 0.42, 0.0)
        mid = cut.trunk.middle(z.reshape(-1)).reshape(z.shape)
        out = np.stack([np.sin(turn), -np.cos(turn), 0 * turn], -1)
        p = np.stack([out[..., 0] * far, mid + out[..., 1] * far, z], -1)
        q = self.plated(p, out, 0.0050, "breast", "ChestPlate", lambda q: self.mix(q, ease(q[:, 2], J["spine_03"][2] + 0.02, cut.belt + 0.02) * 0.55, "spine_01", "spine_03"), self.paint_breast)
        q.told, q.matters = (lo, hi), 1.25
        plate, form = tree(q.p, q.f), dict(p=q.p, f=q.f, w=q.w)
        # What answers for who one is, a latch at each corner, and the lamp high on the left.
        o, n = self.on_cloth(V(0.085, -0.2, hi - 0.155), V(0.35, -1, 0), 0.0020, plate)
        self.box((0.064, 0.036, 0.0070), (3, 2, 1), "tile", "ChestPlate", self.like(form, o), o, n, self.paint_tile, stuff="shell")
        for at in ((0.120, hi - 0.018), (-0.095, hi - 0.115), (0.165, lo + 0.030), (-0.150, lo + 0.030)):
            o, n = self.on_cloth(V(at[0], -0.2, at[1]), V(np.sign(at[0]) * 0.7, -1, 0), 0.0024, plate)
            self.box((0.030, 0.044, 0.0100), (2, 2, 1), "latch", "ChestPlate", self.like(form, o), o, n, self.paint_latch)
        o, n = self.on_cloth(V(0.108, -0.2, hi - 0.080), V(0.4, -1, 0), 0.0110, plate)
        self.box((0.040, 0.052, 0.022), (3, 3, 2), "lamp", "Harness", self.like(form, o), o, n, self.paint_lamp)
        ahead = unit(V(n[0] * 0.3, -1, 0))
        at, down = o + ahead * 0.014 - V(0, 0, 0.012), unit(ahead - V(0, 0, 0.55))
        self.lamp_said = [round(float(k), 4) for k in (at[0], at[2], -at[1], down[0], down[2], -down[1])]
        # A lip that stands up before the throat.
        c, t = J["neck_01"], np.linspace(-1, 1, 25)
        A = np.radians(-2 + 74 * t)
        out = np.stack([np.sin(A), -np.cos(A), 0 * A], 1)
        rows = [c + V(0, -0.012, 0.006) + out * (COLLAR + o_ + 0.006 * np.cos(A))[:, None] + (h * (1 - (0.55 * np.abs(t) ** 3 if h > 0 else 0 * t)))[:, None] * V(0, 0, 1)
                for h, o_ in ((-0.050, 0.030), (-0.030, 0.019), (-0.008, 0.013), (0.010, 0.012), (0.024, 0.0145))]
        self.plated(np.array(rows), np.repeat(out[None], 5, 0), 0.0038, "gorget", "ChestPlate", self.bone(spine_03=0.8, neck_01=0.2), self.paint_gorget)

    def apron(self):
        """Two plates over the thighs that hang from the belt, each held to its leg by two straps."""
        for s, x in (("l", 1), ("r", -1)):
            joints = f"thigh_{s}", f"calf_{s}"
            way = self.J[joints[1]] - self.J[joints[0]]
            side = np.sign(np.cross(unit(way), V(0, -1, 0))[0] * x)
            turns = tuple(sorted((-26 * side, 62 * side)))
            # Three to a leg, each over the next like the tiles of a roof, on two bands of rubber: so it bends where the leg does.
            low = np.linalg.norm(way) - 0.085
            step = (low + 0.012) / 3
            for i in (2, 1, 0):
                top, end = -0.012 + i * step, -0.012 + (i + 1) * step + (0.026 if i < 2 else 0)
                share = (0.55, 0.86, 1.0)[i]
                q = self.limb_plate("apron", "LegGuards", joints, (top, end), turns, 0.0105 + 0.0010 * (2 - i), self.bone(**{joints[0]: share, "pelvis": 1 - share}), self.paint_apron, size=(17, 7),
                                    more=lambda a, v: 0.0065 * v + 0.0045 * np.exp(-((a - np.radians(14 * side)) / 0.12) ** 2))
                q.told = q.told + (x, side, i)
            for t in (0.150, 0.255):
                self.strapped("apron strap", "LegGuards", joints[0], q.told[:4], t, (turns[1] - 8, turns[0] + 368), 0.026, self.like_outer)

    def right_guard(self):
        """The other forearm has a plate outside only, for that arm works the stock."""
        L, w = np.linalg.norm(self.J["hand_r"] - self.J["lowerarm_r"]), self.bone(lowerarm_r=1)
        q = self.limb_plate("right guard", "ArmGuards", ("lowerarm_r", "hand_r"), (0.030, L - 0.030), (-86, 86), 0.0060, w, self.paint_right_guard, thick=0.0034, size=(15, 11), more=lambda a, v: 0.010 * (1 - v) ** 4 + 0.003 * v ** 6, arm=True)
        for t in (0.075, L - 0.075):
            self.strapped("guard strap", "ArmGuards", "lowerarm_r", q.told[:4], t, (80, 280), 0.022, w)

    def crossed(self):
        """What carries the plate: two straps that go over the shoulders and cross behind, down to the belt."""
        cut, J = self.cut, self.J
        up, z, neck = J["upperarm_l"][2], cut.belt, J["neck_01"][1]
        m = lambda h: cut.trunk.middle(np.array([h]))[0]
        for x in (1, -1):
            path = spline([V(x * 0.118, m(up) - 0.13, up - 0.045), V(x * 0.112, m(up) - 0.08, up + 0.028), V(x * 0.108, neck + 0.010, up + 0.055), V(x * 0.098, neck + 0.075, up + 0.030), V(x * 0.060, m(up) + 0.14, up - 0.080),
                           V(0, m(up - 0.2) + 0.15, up - 0.180), V(-x * 0.075, m(z + 0.1) + 0.13, z + 0.12), V(-x * 0.120, m(z) + 0.12, z + 0.018)], 60)
            way = path - np.stack([0 * path[:, 0], cut.trunk.middle(path[:, 2]), path[:, 2]], 1)
            top = ease(path[:, 2], up - 0.02, up + 0.04)[:, None]
            on, no = laid(path, self.outer, unit(way) * (1 - top) + V(0, 0, 1) * top, 0.0050 if x > 0 else 0.0078, even=40)
            self.add(ribbon(on, no, 0.044, 0.0030, "cross", "Harness", STUFF["rubber"], self.like_outer, self.paint_strap))
        o, n = self.on_cloth(V(0, 0.1, up - 0.185), V(0, 1, 0), 0.0135)
        self.box((0.072, 0.072, 0.012), (4, 4, 1), "clasp", "Harness", self.like(self.outer_form, o), o, n, self.paint_clasp)

    def pack(self):
        """A small soft pack low on the back, with a moulded lid."""
        z = self.cut.belt + 0.118
        o, _ = self.on_cloth(V(0.030, 0.1, z), V(0, 1, 0), 0.0)
        size, axes = (0.250, 0.165, 0.098), np.array([V(-1, 0, 0), V(0, 0, 1), V(0, 1, 0)])
        middle = V(0.020, o[1] + size[2] / 2 + 0.006, z)
        w = self.bone(spine_01=0.7, pelvis=0.3)
        self.bag_at = middle + V(0, 0, size[1] / 2 + 0.02)

        def shaped(q):
            shaped.round = np.maximum(np.abs(q[:, 0]), np.abs(q[:, 1]))
            return q
        q = self.add(rounded(size, (10, 8, 4), 7, "pack", "Backpack", STUFF["canvas"], w, middle, axes, self.paint_bag, bulge=0.010, shape=shaped))
        q.carry = dict(round=shaped.round)
        lid, at = (size[0] + 0.012, 0.070, size[2] + 0.014), middle + axes[1] * (size[1] / 2 - 0.022)
        q = self.add(rounded(lid, (6, 4, 4), 9, "pack lid", "Backpack", STUFF["shell"], w, at, axes, self.paint_lid))
        q.told, q.matters = (at, axes, lid), 1.3
        for s in (-0.30, 0.30):
            self.box((0.026, 0.050, 0.010), (2, 3, 1), "bag latch", "Backpack", w, middle + axes[0] * s * size[0] + axes[1] * (size[1] / 2 - 0.066) + axes[2] * (size[2] / 2 + 0.0095), axes[2], self.paint_latch)

    def leads(self):
        """Power goes from the cells up beside the strap, over the left shoulder and down the sleeve to the arm's shell."""
        J, cut = self.J, self.cut
        m = lambda h: cut.trunk.middle(np.array([h]))[0]
        z, c = cut.belt, J["neck_01"]
        a, e, w = J["upperarm_l"], J["lowerarm_l"], J["hand_l"]
        ua, fa = unit(e - a), unit(w - e)
        u1, u2 = self.up["upperarm_l"], self.up["lowerarm_l"]
        u1, u2 = unit(u1 - (u1 @ ua) * ua), unit(u2 - (u2 @ fa) * fa)
        path = spline([self.rack_top, V(self.rack_top[0] * 0.98, self.rack_top[1] + 0.012, z + 0.09), V(-0.150, m(z + 0.2) + 0.10, z + 0.20), V(-0.085, m(z + 0.3) + 0.15, z + 0.315), V(0.020, c[1] + 0.12, c[2] - 0.085), V(0.105, c[1] + 0.085, c[2] - 0.040),
                       V(a[0] * 0.80, a[1] + 0.045, a[2] + 0.055), a + ua * 0.05 + u1 * 0.07, a + ua * 0.14 + u1 * 0.06, a + ua * 0.23 + u1 * 0.055, self.guard_end - fa * 0.045, self.guard_end], 90)
        ways = spline([V(-1, 0.35, 0), V(-0.9, 0.6, 0), V(-0.7, 0.8, 0), V(-0.3, 1, 0.1), V(0, 1, 0.3), V(0.1, 0.8, 0.8), V(0.1, 0.4, 1), u1 + V(0, 0.2, 0), u1, u1, u2, u2], 90)
        on, _ = laid(path, self.outer, ways, 0.0044, even=14)
        on[0], on[-1] = self.rack_top, self.guard_end
        q = tube(on, 0.0062 + 0 * on[:, 0], 6, "lead", "Harness", STUFF["rubber"], self.like_outer, self.paint_lead, squash=0.75)
        q.count, q.reach = 300, 0.004
        self.add(q)

    def helmet(self):
        """A deep shell with room for padding, and a brim that is short in front and long and low over the neck. Its band is what sees."""
        ey = (self.J["eye_l"] + self.J["eye_r"]) / 2
        c, slope, q, n = V(0, ey[1] + 0.084, ey[2] + 0.030), -0.10, self.P.head["p"], 80
        self.hat_line = (c, slope)
        above = q[:, 2] - (c[2] + slope * (q[:, 1] - c[1]))
        k = np.abs(above) < 0.012
        A = np.linspace(0, 2 * np.pi, n, endpoint=False) - np.pi / 2
        r = hull_radius(np.stack([q[k][:, 0], q[k][:, 1] - c[1]], 1), A) + 0.017
        high = above.max() + 0.015
        front, back = np.maximum(-np.sin(A), 0), np.maximum(np.sin(A), 0)

        def ring(rr, z):
            y = np.sin(A) * rr
            return np.stack([np.cos(A) * rr, c[1] + y, c[2] + z + slope * y], 1)
        crown = []
        for z, m in ((0.0, 1.0), (0.16, 1.006), (0.34, 1.000), (0.52, 0.978), (0.68, 0.940), (0.80, 0.880), (0.885, 0.780), (0.945, 0.64), (0.98, 0.46), (1.00, 0.24), (1.00, 0.03)):
            # A keel from front to back, broad and low.
            keel = 0.0095 * np.exp(-(np.cos(A) * m / 0.30) ** 4) * ease(np.array([z]), 0.20, 0.45)[0]
            crown.append(ring(r * m + keel * (m > 0.5), high * z + keel * (z > 0.5)))
        w = self.bone(head=1)
        wide = 0.009 + 0.024 * front ** 3 + 0.050 * back ** 1.6

        def brim(t, o):
            return ring(r + 0.0015 + wide * t, -0.010 * t - (0.002 + 0.006 * front ** 3 + 0.078 * back ** 1.6) * t ** 1.10 + o)
        T, steps = 0.0044, np.linspace(0, 1, 8)
        q = self.ringed(crown[::-1] + [brim(t, T / 2) for t in steps] + [brim(1.012, 0.0)] + [brim(t, -T / 2) for t in steps[::-1]] + [ring(r - 0.004, 0.012)], "helmet", STUFF["shell"], w, self.paint_helmet, slice(0, 8))
        q.told, q.matters = (c, r, slope, high, wide), 1.35
        ahead = ease(np.abs((A + np.pi / 2 + np.pi) % (2 * np.pi) - np.pi), np.radians(74), np.radians(66))
        rows = []
        for h_, o in ((0.0, 0.0005), (0.0, 0.0042), (0.10, 0.0062), (0.5, 0.0068), (0.90, 0.0062), (1.0, 0.0042), (1.0, 0.0005)):
            rows.append(ring(r * 1.004 + o + 0.0035 * ahead * (o > 0.001), 0.006 + (0.019 + 0.010 * ahead) * h_))
        self.ringed(rows, "helmet band", STUFF["steel"], w, self.paint_band, slice(2, 5)).matters = 1.6

    def ringed(self, rows, name, stuff, w, paint, outside):
        """A sheet that goes round, with its outside outward."""
        q = sheet(rows, True, name, "Helmet", stuff, w, paint)
        p = q.p.reshape(len(rows), -1, 3)
        if (normals_of(q.p, q.f).reshape(p.shape)[outside] * (p - p.mean((0, 1)))[outside]).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        return self.add(q)

    from shield_paint import paint_quilt, paint_breast, paint_gorget, paint_apron, paint_right_guard, paint_helmet


def evened(x, times):
    """A field of numbers without its small hills."""
    for _ in range(times):
        y = np.pad(x, 1, "edge")
        x = (y[:-2, 1:-1] + y[2:, 1:-1] + y[1:-1, :-2] + y[1:-1, 2:] + 4 * x) / 8
    return x
