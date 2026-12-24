"""
The hunter: a long waxed coat, shut over the chest, with a stiff collar that stands open round a knitted gaiter, a field cap with ear flaps, and goggles pushed up on the brow. Its cloth hangs as the coat's does and
comes from the same files; what is laid on it is its own. He goes with the gaiter up over the nose and the flaps down, she with the gaiter under the chin and the flaps tied up.
"""
import suit_coat
from suit_coat import *  # noqa: F401,F403
from suit_coat import COLLAR, FRONT, STUFF

# What these parts have near by; the rest is as the coat has it.
THINNED = {"cap crown": 170, "peak": 72, "flaps": 150, "flap strap": 20, "goggles": 170, "goggles strap": 56, "gaiter": 200, "collar": 200, "collar tab": 14, "skirt pocket": 60, "skirt flap": 26, "yoke back": 70, "yoke front": 36, "yoke shoulder": 120, "pouch": 46, "pouch lid": 40, "pouch latch": 12, "flask": 90, "flask strap": 18, "guard": 130, "wrist strap": 24, "shaft": 150, "shaft fold": 90, "boot strap": 28, "boot buckle": 12}


class Suit(suit_coat.Suit):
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
        self.patches(True, 0.86 if self.shut else 0.20)
        self.pocket()
        self.hat()
        self.leads()
        return self.pieces

    def add(self, piece):
        if piece.count is None and piece.name in THINNED:
            piece.count, piece.reach = THINNED[piece.name], 0.003
        return super().add(piece)

    @staticmethod
    def outward(q, middle):
        """The same piece with its face turned away from a place."""
        if (normals_of(q.p, q.f) * (q.p - middle)).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        return q

    # ---- the shoulders
    def cloth(self):
        """The coat's cloth without its cape: what lies over the shoulders here is stiff, and is sewn on."""
        n = self.spec["triangles"]
        for name, slot, stuff, paint in (("coat", "ChestPlate", "wax", self.paint_coat), ("skirt", "ChestPlate", "wax", self.paint_skirt), ("trousers", "LegGuards", "wool", self.paint_trousers)):
            h = self.hung[name]
            piece = Piece(name, slot, STUFF[stuff], h["p"], h["f"], h["w"], paint=paint, high=(h["p"], h["f"]), count=n[name], two_sided=name == "skirt")
            getattr(self, "told_" + name)(piece, h)
            piece.keys = self.keys.get(name, {})
            self.add(piece)
        self.yoke()

    def yoke(self):
        """Leather over the shoulders in plates that lie on each other as shingles do: one over the back, one on each side of the chest, and over them one for each shoulder, which stands off the sleeve at its lower edge."""
        J, coat = self.J, self.hung["coat"]
        on = tree(coat["p"], coat["f"])
        c, up = J["neck_01"], J["upperarm_l"][2]

        def plate(name, axis, ways, gap, thick, stands=None):
            """A sheet cast onto the coat: from so many places on an axis, in so many ways out. Its gap to the cloth is made even, and its edges go down to it."""
            m, n = ways.shape[:2]
            p, no = np.zeros((m, n, 3)), np.zeros((m, n, 3))
            for i in range(m):
                for j in range(n):
                    d = unit(ways[i, j])
                    hit = on.ray_cast(Vector(axis[i, j] + d * 0.32), Vector(-d), 0.32)
                    p[i, j] = np.array(hit[0]) if hit[0] is not None else np.nan
                    no[i, j] = d
            for _ in range(60):
                k = np.isnan(p[..., 0])
                if not k.any():
                    break
                wide = np.pad(p, ((1, 1), (1, 1), (0, 0)), constant_values=np.nan)
                near = np.stack([wide[:-2, 1:-1], wide[2:, 1:-1], wide[1:-1, :-2], wide[1:-1, 2:]])
                with np.errstate(invalid="ignore"):
                    p[k] = (np.nansum(near, 0) / np.maximum((~np.isnan(near)).sum(0), 1e-9))[k]
                p[p[..., 0] == 0] = np.nan
            f = grid(n, m, False)
            e = edges_of(f)
            flat = p.reshape(-1, 3)
            soft = flat
            for _ in range(5):
                soft = drawn(soft, e, 6, 0.5)
                out = no.reshape(-1, 3)
                soft = soft + out * np.maximum(((flat - soft) * out).sum(1), 0)[:, None]
            soft = drawn(soft, e, 3, 0.5).reshape(m, n, 3)
            face = normals_of(soft.reshape(-1, 3), f).reshape(m, n, 3)
            face *= np.sign((face * no).sum(-1, keepdims=True))
            outer = soft + face * (gap + thick + (0 if stands is None else stands[..., None]))
            under = soft + face * (gap - 0.004 + (0 if stands is None else stands[..., None]))
            # The outside, a rounded edge, and a finger's breadth of its inside.
            ring = lambda q, i: np.concatenate([q[i, i:n - i], q[i + 1:m - i, n - 1 - i], q[m - 1 - i, i:n - 1 - i][::-1], q[i + 1:m - 1 - i, i][::-1]])
            rim = ring(np.arange(m * n).reshape(m, n, 1), 0)[:, 0]
            r = len(rim)
            a, b = np.arange(r), (np.arange(r) + 1) % r
            low = m * n + a
            side = np.concatenate([np.stack([rim[a], rim[b], low[b]], 1), np.stack([rim[a], low[b], low[a]], 1)])
            points_ = np.concatenate([outer.reshape(-1, 3), ring(under, 0)])
            if (normals_of(outer.reshape(-1, 3), f) * no.reshape(-1, 3)).sum() < 0:
                f = f[:, ::-1]
            middle = outer.reshape(-1, 3).mean(0)
            tri = points_[side]
            nn = np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0])
            if (nn * (tri.mean(1) - middle)).sum() < 0:
                side = side[:, ::-1]
            f = np.concatenate([f, side])
            q = Piece(name, "Cloak", STUFF["cape"], points_, f, four(carried(points_, coat)), paint=self.paint_yoke)
            x = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(outer[m // 2], axis=0), axis=1))])
            y = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(outer[:, n // 2], axis=0), axis=1))])
            u, v = (k.reshape(-1) for k in np.meshgrid(x, y))
            lie = lambda k: np.concatenate([k, k[rim]])
            q.carry = dict(u=lie(u), v=lie(v), eu=lie(np.minimum(u, x[-1] - u)), ev=lie(np.minimum(v, y[-1] - v)), out=np.r_[np.ones(m * n), np.zeros(r)])
            q.high, q.matters = (q.p, q.f), 1.25
            q.told = (x[-1], y[-1])
            self.add(q)

        # Over the back, from the collar's foot down between the shoulder blades.
        m = self.cut.trunk.middle(np.array([up - 0.05]))[0]
        a, t = np.meshgrid(np.linspace(np.radians(168), np.radians(12), 29), np.linspace(0, 1, 13))
        down = 0.130 - 0.012 * np.cos(2 * (a - np.pi / 2))
        axis = np.stack([0 * a + np.cos(a) * 0.05, 0 * a + m, c[2] - 0.026 - down * t], -1)
        plate("yoke back", axis, np.stack([np.cos(a), np.sin(a), 0.75 * (1 - t) ** 1.5], -1), 0.0045, 0.0030)
        for s, x in (("l", 1), ("r", -1)):
            a, t = np.meshgrid(FRONT + x * np.linspace(np.radians(14 if x > 0 else 26), np.radians(78), 15), np.linspace(0, 1, 13))
            axis = np.stack([0 * a + np.cos(a) * 0.05, 0 * a + m, c[2] - 0.036 - 0.125 * t], -1)
            plate("yoke front", axis, np.stack([np.cos(a), np.sin(a), 0.60 * (1 - t) ** 1.5], -1), 0.0045, 0.0030)
            o, e = J[f"upperarm_{s}"], J[f"lowerarm_{s}"]
            d = unit(e - o)
            line = spline([V(x * 0.060, c[1], up - 0.030), V(x * 0.110, (c[1] + o[1]) / 2, up - 0.028), o - d * 0.01, o + d * 0.060, o + d * 0.128], 17)
            way = unit(np.gradient(line, axis=0))
            top = unit(V(0, 0, 1) - way * way[:, 2:3])
            ahead = np.cross(way, top) * x
            ahead = ahead * np.sign(-ahead[:, 1:2])
            b, i = np.meshgrid(np.linspace(-1, 1, 25), np.arange(17))
            t = i / 16
            # Broad over the arm, narrow at the neck.
            phi = b * np.radians(62 + 24 * ease(t, 0.05, 0.75))
            ways = np.cos(phi)[..., None] * top[i] + np.sin(phi)[..., None] * ahead[i]
            plate("yoke shoulder", line[i], ways, 0.0095, 0.0034, 0.0075 * ease(t, 0.55, 1.0) * (1 - 0.5 * np.abs(b) ** 3))
        made = [q for q in self.pieces if q.name.startswith("yoke")]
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
            gap = np.radians(5 + 34 * ease(np.array([t]), 0.05, 1.0)[0])
            a = np.pi / 2 + s * (np.pi - gap)
            back = 0.5 + 0.5 * np.cos(s * np.pi)
            foot = np.interp(a % (2 * np.pi), around, base, period=2 * np.pi)
            # It is highest at the sides of the neck behind the ears, and falls a little to its ends.
            high = (0.082 if self.shut else 0.092) * (0.86 + 0.14 * ease(back, 0.0, 0.5))
            wide = foot + (0.112 + 0.010 * (1 - back) - foot) * t ** 1.4
            # A stiff cloth stands in flat pieces with a bend between them, and does not go round as a pipe.
            flat = 0.0028 * np.cos(5 * a + 0.8) * t
            rr = wide + flat + out - inward
            z = z0 - 0.026 + (high + 0.026) * t
            return np.stack([np.cos(a) * rr, c[1] - 0.012 * t + np.sin(a) * rr, z], 1)
        inner = [row(t, -0.0024) for t in (0.0, 0.30, 0.62, 0.90, 0.985)]
        outer = [row(t, 0.0024) for t in (1.0, 0.90, 0.62, 0.30, 0.0)]
        rows = inner + [row(1.012, 0.0)] + outer
        share = lambda p: self.mix(p, 0.32 * ease(p[:, 2], z0, z0 + 0.07), "neck_01", "spine_03")
        q = sheet(rows, False, "collar", "ChestPlate", STUFF["wax"], share, self.paint_collar)
        out = q.p.reshape(len(rows), n, 3)[-4:-1]
        if (normals_of(q.p, q.f).reshape(len(rows), n, 3)[-4:-1] * (out - c) * V(1, 1, 0)).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        down = np.cumsum(np.r_[0, np.linalg.norm(np.diff(np.array(rows), axis=0), axis=2).mean(1)])
        q.matters, q.told = 1.4, (down[5], down[-1])
        self.add(q)
        # The tab: it goes across to the other end when it blows.
        at, up = row(0.70, 0.0058)[-7], row(0.95, 0.005)[-7] - row(0.45, 0.005)[-7]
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
        low = c[2] - 0.004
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
                rows.append((z, tilt, y, np.minimum(r, 0.128) + loose + rings))
            r = np.array([q[3] for q in rows])
            r = 0.25 * np.roll(r, 1, 1) + 0.5 * r + 0.25 * np.roll(r, -1, 1)
            r[1:-1] = 0.2 * r[:-2] + 0.6 * r[1:-1] + 0.2 * r[2:]
            at = lambda q, rr: np.stack([np.cos(a) * rr, q[2] + np.sin(a) * rr, q[0] + q[1] * np.sin(a) * rr], 1)
            rings = [at(q, rr) for q, rr in zip(rows, r)]
            # Its edge is a turned-in rib, and lies close over the nose.
            rings += [rings[-1] + V(0, 0, 0.0030) - 0.0016 * unit(rings[-1] - rings[-1].mean(0)), rings[-1] + V(0, 0, 0.0014) - 0.0042 * unit(rings[-1] - rings[-1].mean(0))]
            follows = np.repeat(ease(np.r_[np.linspace(0, 1, 19), 1, 1], 0.16, 0.46), n)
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
        self.add(self.outward(q, V(0, c[1] - 0.03, 0) + V(0, 0, q.p[:, 2].mean())))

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
        high = above.max() + 0.013
        self.crown = (c, r, slope, high)
        self.dome = ((0.0, 0.14, 0.32, 0.50, 0.66, 0.79, 0.89, 0.95, 0.985, 1.0, 1.0), (1.0, 1.012, 1.020, 1.004, 0.955, 0.870, 0.745, 0.60, 0.42, 0.22, 0.03))
        self.hat_back = float(np.interp(np.pi / 2, self.around, r))
        head = self.bone(head=1)
        A = self.around
        soft = lambda k_, z: many(np.stack([np.cos(A) * k_, np.sin(A) * k_, 0 * A + z], 1), 0.7, 23, 2) - 0.5
        rows = [self.crown_at(A, 0.0) * V(0.94, 0.94, 1) + V(0, 0.06 * c[1], 0.012)]
        for z, m in zip(self.dome[0], self.dome[1]):
            ring = self.crown_at(A, z * high)
            if z >= 1.0:
                ring = V(0, c[1], 0) + (self.crown_at(A, 0.985 * high) - V(0, c[1], 0)) * V(m / 0.42, m / 0.42, 1) + V(0, 0, 0.0015)
            # The cloth has sunk a little between the seams and behind.
            slack = 0.0075 * ease(np.array([z]), 0.30, 0.75)[0] * soft(1.2, 1.7 * z)
            pieces = -0.0022 * np.abs(np.cos(3 * A)) ** 8 * ease(np.array([z]), 0.20, 0.5)[0]
            rows.append(ring + unit((ring - V(0, c[1], c[2] + 0.02)))* (slack + pieces)[:, None])
        q = self.outward(sheet(rows, True, "cap crown", "Helmet", STUFF["felt"], head, self.paint_crown), V(0, c[1], c[2] + 0.03))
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
        long = 0.062 * np.maximum(1 - np.abs(s) ** 2.3, 0) ** 0.62

        def at(t, o):
            y = long * t
            p = root + np.stack([0.10 * s * y, -y, -0.17 * y - 0.14 * y * y / 0.062 - 0.010 * s * s * t], 1)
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
        low = 0.018 + 0.092 * ease(side, 55, 80) * ease(side, 136, 108) + 0.040 * ease(side, 108, 136)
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
        q = sheet(rows, False, "flaps", "Helmet", STUFF["leather"], w, self.paint_flaps)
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
        q = sheet(rows, False, "flaps", "Helmet", STUFF["leather"], w, self.paint_flaps)
        out = q.p.reshape(len(rows), -1, 3)[1:6]
        if (normals_of(q.p, q.f).reshape(len(rows), -1, 3)[1:6] * (out - V(0, self.hat_line[0][1], 0)) * V(1, 1, 0)).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        q.carry = dict(side=np.tile(side, len(rows)), t=np.repeat([0.02, 0.0, 0.22, 0.45, 0.70, 0.90, 1.0, 0.96], len(turn)), out=np.repeat([0.0, 1, 1, 1, 1, 1, 0.5, 0.0], len(turn)))
        q.told, q.matters = (tall, side), 1.4
        self.add(q)
        c, r, _, high = self.crown
        x = np.linspace(-1, 1, 15)
        lift = np.interp(np.abs(x), (0, 0.25, 0.5, 0.75, 0.9, 1.0), (1.0, 0.985, 0.90, 0.72, 0.58, 0.44)) * high
        b = np.where(x > 0, np.radians(12), np.pi - np.radians(12))
        path = self.crown_at(b, lift)
        path[7] = (path[6] + path[8]) / 2 + V(0, 0, 0.001)
        no = unit(path - V(0, c[1], c[2] - 0.02))
        path = path + no * (0.0012 + 0.0125 * ease(np.abs(x), 0.80, 0.95))[:, None]
        self.add(ribbon(path, no, 0.016, 0.0026, "flap strap", "Helmet", STUFF["leather"], w, self.paint_strap))

    def goggles(self, w):
        """One pane in a frame of sheet with a soft rim behind it, pushed up on the brow over the peak, and its wide strap round the cap."""
        c, r, slope, high = self.crown
        n = 37
        s = np.linspace(-1, 1, n)
        a = FRONT + s * np.radians(50)
        lean = np.radians(20)
        out = np.stack([np.cos(a) * np.cos(lean), np.sin(a) * np.cos(lean), 0 * a + np.sin(lean)], 1)
        up = np.stack([-np.cos(a) * np.sin(lean), -np.sin(a) * np.sin(lean), 0 * a + np.cos(lean)], 1)
        middle = self.crown_at(a, 0.046) + out * 0.0010
        top = 0.0275 * np.maximum(1 - np.abs(s) ** 4.5, 0) ** 0.42
        # Room for the nose below.
        low = top * (1 - 0.34 * np.exp(-(s / 0.17) ** 2))
        ends = np.maximum(1 - np.abs(s) ** 6, 0) ** 0.5

        def at(h, o):
            return middle + up * (np.where(h > 0, top, low) * h)[:, None] + out * (o * (0.35 + 0.65 * ends) if o > 0 else o + 0 * ends)[:, None]
        rows = [at(h, o) for h, o in ((-1.0, -0.012), (-1.02, 0.010), (-0.97, 0.020), (-0.84, 0.0245), (-0.72, 0.0225), (-0.36, 0.0262), (0.0, 0.0275), (0.36, 0.0262), (0.72, 0.0225), (0.84, 0.0245), (0.97, 0.020), (1.02, 0.010), (1.0, -0.012))]
        q = sheet(rows, False, "goggles", "Helmet", STUFF["steel"], w, self.paint_goggles)
        if (normals_of(q.p, q.f).reshape(len(rows), n, 3)[2:-2] * out).sum() < 0:
            q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
            q.atlas = q.uv
        q.carry = dict(s=np.tile(s, len(rows)), h=np.repeat([-1.1, -1.02, -0.97, -0.84, -0.72, -0.36, 0.0, 0.36, 0.72, 0.84, 0.97, 1.02, 1.1], n))
        q.matters = 1.9
        self.add(q)
        b = np.linspace(FRONT + np.radians(46), FRONT + 2 * np.pi - np.radians(46), 49)
        side = np.degrees(np.abs((b - np.pi / 2)))
        path = self.crown_at(b, 0.043 - 0.012 * ease(side, 90, 10))
        way = np.stack([np.cos(b), np.sin(b), 0 * b], 1)
        over = 0.0010 if self.shut else 0.0010 + 0.0125 * ease(side, 124, 112)
        no = unit(way + V(0, 0, 0.18))
        self.add(ribbon(path + way * np.broadcast_to(over, b.shape)[:, None], no, 0.030, 0.0030, "goggles strap", "Helmet", STUFF["canvas"], w, self.paint_strap)).matters = 1.2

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
            q = self.add(rounded(size, (6, 6, 3), 8, "pouch", "Belt", STUFF["canvas"], w, o, axes, self.paint_pouch, bulge=0.007, shape=sag))
            q.told = (o, axes, size)
            lid = (size[0] + 0.008, size[1] * 0.52, size[2] * 0.86 + 0.010)
            at = o + up * (size[1] * 0.5 - lid[1] * 0.5 + 0.007) + out * 0.0015

            def lie(q):
                q = q.copy()
                q[:, 2] += 0.12 * ease(-q[:, 1], -0.6, 1.0) * (q[:, 2] > 0)
                q[:, 1] -= 0.16 * (1 - q[:, 0] ** 2) * ease(-q[:, 1], 0.2, 1) * (q[:, 2] > 0)
                return q
            q = self.add(rounded(lid, (6, 4, 3), 8, "pouch lid", "Belt", STUFF["leather"], w, at, axes, self.paint_lid_, bulge=0.004, shape=lie))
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

    def weights(self, form, names):
        super().weights(form, names)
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
            t = np.linspace(np.radians(34), np.radians(326), 25)
            way = np.cos(t)[:, None] * e + np.sin(t)[:, None] * g
            rr = float(np.interp(z, S, r)) + 0.0034 + 0.0070 * ease(np.abs(t - np.pi), np.radians(105), np.radians(146))
            self.add(ribbon(a + z * d + way * np.asarray(rr)[:, None], way, 0.021, 0.0024, "wrist strap", "ArmGuards", STUFF["canvas"], w, self.paint_strap))
        self.guard_end = a + (s0 + 0.004) * d + e * (float(np.interp(s0, S, r)) + 0.0085)
        self.box((0.024, 0.030, 0.0130), (2, 2, 1), "coupling", "ArmGuards", w, self.guard_end + 0.004 * d, e, self.paint_latch, up=d)

    # ---- the boots
    def shafts(self):
        """The boot's shaft: leather up over the half of the calf, turned down at the top, with two straps round it that are drawn on the outside. The trousers go down into it."""
        J, U = self.J, self.P.under
        for s, x in (("l", 1), ("r", -1)):
            a, b = self.leg(s)
            d = unit(b - a)
            ahead = unit(V(J[f"ball_{s}"][0] - b[0], J[f"ball_{s}"][1] - b[1], 0))
            f = unit(ahead - (ahead @ d) * d)
            g = np.cross(d, f)
            L = np.linalg.norm(b - a)
            q = np.concatenate([U["p"], self.boot_tops[s]])
            q = q[q[:, 0] * x > 0]
            rel = q - a
            t = rel @ d
            n = 48
            A = np.linspace(0, 2 * np.pi, n, endpoint=False)
            turn = (A + np.pi) % (2 * np.pi) - np.pi
            s0, s1 = 0.36 * L, L - 0.028
            S = np.r_[s0, s0 + 0.006, np.linspace(s0 + 0.020, s1 - 0.008, 14), s1]
            waves = np.column_stack([np.ones(n)] + [h(i * A) for i in (1, 2) for h in (np.cos, np.sin)])
            R = []
            for z in S:
                k = np.abs(t - z) < 0.014
                r = hull_radius(np.stack([rel[k] @ f, rel[k] @ g], 1), A)
                even = waves @ np.linalg.lstsq(waves, r, rcond=None)[0]
                R.append(even + max((r - even).max(), 0) * 0.7)
            u = (S - S[0]) / (S[-1] - S[0])
            R = np.stack([np.polyval(np.polyfit(u, np.array(R)[:, i], 3), u) for i in range(n)], 1) + 0.0062
            # It has sunk into soft rings above the ankle, where it bends.
            sunk = ease(u, 0.52, 0.70) * ease(u, 1.0, 0.90)
            R += (0.0034 * np.sin(u * 46)[:, None] * (0.7 + 0.3 * np.cos(A))[None] + 0.0030) * sunk[:, None]
            w = self.bone(**{f"calf_{s}": 1})
            q = self.tube_shell(a, d, f, g, S, R, 0.0030, "shaft", "Boots", STUFF["leather"], w, self.paint_shaft)
            q.told, q.matters = (a, d, f, g, s0, s1, x), 1.2
            self.add(q)
            self.tucked(a, d, f, g, x, S, R, 0 * turn)
            # The top is turned down: a band that stands off a little at its lower edge.
            z = s0 + np.array([0.004, -0.0035, -0.0010, 0.020, 0.038, 0.052, 0.0535, 0.050])
            o = np.array([-0.001, 0.0010, 0.0050, 0.0072, 0.0085, 0.0100, 0.0082, 0.0050])
            dip = 0.007 * np.cos(A - 0.4 * x) * np.array([0, 0, 0, 0.3, 0.7, 1, 1, 1])[:, None]
            rows = [a + (zz + dd)[:, None] * d + (np.interp(zz + dd, S, np.arange(len(S)))[:, None] * 0 + 1) * (np.array([np.interp(q_, S, R[:, i]) for i, q_ in enumerate(zz + dd)]) + oo)[:, None] * (np.cos(A)[:, None] * f + np.sin(A)[:, None] * g)
                    for zz, oo, dd in zip(z, o, dip)]
            q = sheet(rows, True, "shaft fold", "Boots", STUFF["leather"], w, self.paint_fold)
            mid = a + np.outer((q.p - a) @ d, d)
            ring = slice(2 * n, 5 * n)
            if (normals_of(q.p, q.f)[ring] * (q.p - mid)[ring]).sum() < 0:
                q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
                q.atlas = q.uv
            q.matters = 1.2
            self.add(q)
            out = V(x, 0, 0)
            side = np.arctan2(out @ g, out @ f)
            for z in (0.36, 0.84):
                zz = s0 + z * (s1 - s0)
                r = np.array([np.interp(zz, S, R[:, i]) for i in range(n)])
                t_ = side + np.linspace(0, 2 * np.pi, 31)
                rr = np.interp(t_ % (2 * np.pi), np.r_[A, 2 * np.pi], np.r_[r, r[0]]) + 0.0030 + 0.0015 * (np.linspace(0, 1, 31) > 0.9)
                way = np.cos(t_)[:, None] * f + np.sin(t_)[:, None] * g
                self.add(ribbon(a + zz * d + way * rr[:, None], way, 0.020, 0.0026, "boot strap", "Boots", STUFF["leather"], w, self.paint_strap))
                way = np.cos(side) * f + np.sin(side) * g
                self.box((0.026, 0.026, 0.0075), (2, 2, 1), "boot buckle", "Boots", w, a + zz * d + way * (rr[0] + 0.0055), way, self.paint_buckle, up=d)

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

    from hunter_paint import paint_pouch, paint_lid_, paint_flask, paint_cuff, paint_box, paint_shaft, paint_fold, paint_buckle, paint_yoke, paint_collar, paint_tab, paint_gaiter, paint_crown, paint_peak, paint_flaps, paint_goggles, paint_pocket
