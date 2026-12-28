"""
What the combat suits have on the head and round the neck, in parts that every helmet is put together from: a skull shell cut to the head it sits on, plates riveted on that, goggles on a strap, cups over the ears, a cloth over nose and mouth,
a jaw or a whole face of plate, and what sees in the dark. Places are told as degrees round the head from straight ahead, more than nought to the person's left, and as heights over the eyes.
"""
from plates import *  # noqa: F401,F403
from suit_coat import STUFF
from surface import many

# A helmet's lower edge round the head: at so many degrees, so high over the eyes. A stock lies on the right cheek when its owner aims, from 20 to 95 mm under the eye: nothing that is stiff may be there, and the edge is over it to behind the ears.
HIGH_CUT = ((0, 30, 56, 72, 104, 136, 180), (0.036, 0.036, 0.032, 0.028, 0.026, -0.040, -0.044))
LONG = ((0, 25, 42, 54, 66, 80, 118, 136, 154, 180), (0.027, 0.024, 0.020, 0.016, 0.008, -0.026, -0.028, -0.036, -0.076, -0.080))        # its brow rests on the goggles
CLOSED = ((0, 60, 76, 90, 118, 136, 154, 180), (0.030, 0.026, -0.022, -0.025, -0.027, -0.036, -0.088, -0.092))
# The upper edge of the cloth over nose and mouth.
CLOTH = ((0, 13, 40, 57, 70, 110, 180), (-0.023, -0.031, -0.041, -0.037, 0.034, 0.048, 0.048))
# The same where goggles are worn before the eyes: it goes in under their frame, and no skin is seen.
CLOTH_UP = ((0, 13, 30, 45, 57, 70, 110, 180), (-0.006, -0.021, -0.019, -0.012, 0.022, 0.040, 0.048, 0.048))
COLUMNS, LEVELS = (0, 24, 48, 64, 79, 101, 124, 150, 180), (0, 0.20, 0.42, 0.65, 0.86, 1)
# A rounder one, for a helmet that is seen near at hand without a frame round it.
ROUNDER = (0, 16, 33, 50, 65, 80, 96, 113, 130, 147, 164, 180), (0, 0.17, 0.34, 0.51, 0.67, 0.81, 0.93, 1)


def round_(half):
    """The same angles on both sides of the head, once round."""
    half = np.asarray(half, float)
    return np.concatenate([half, 360 - half[-2:0:-1]])


def aside(turns):
    """How far from straight ahead, whichever side."""
    return np.abs((np.asarray(turns, float) + 180) % 360 - 180)


class Heads:
    cloth_edge = CLOTH

    # ---- the head that it is cut to
    def head_table(self):
        turns, heights = np.arange(0, 361, 5.0), np.arange(-0.15, 0.121, 0.01)
        r = np.array([np.minimum(self.hull_of_head(self.eye[2] + dz, turns, hair=False, band=0.010), 0.125) for dz in heights])
        self.told_head = turns, heights, r

    def head_r(self, turns, dz, more=0.0):
        """How far out a string round the head is there."""
        if not hasattr(self, "told_head"):
            self.head_table()
        a, h, r = self.told_head
        turns, dz = np.broadcast_arrays(np.asarray(turns, float) % 360, np.asarray(dz, float))
        i = np.clip(np.interp(dz, h, np.arange(len(h))), 0, len(h) - 1.001)
        j = np.clip(turns / 5, 0, len(a) - 1.001)
        i0, j0, x, y = i.astype(int), j.astype(int), i % 1, j % 1
        return (r[i0, j0] * (1 - y) + r[i0, j0 + 1] * y) * (1 - x) + (r[i0 + 1, j0] * (1 - y) + r[i0 + 1, j0 + 1] * y) * x + more

    def about(self, turns, dz, r):
        """Places round the head's middle."""
        return self.round_head(self.eye[2] + np.asarray(dz, float), turns, r)

    def hull_of_head(self, z, turns, more=0.0, hair=True, band=0.009):
        """How far out the head is at a height, as a string drawn round it, for angles in degrees."""
        if not hasattr(self, "head_points"):
            self.head_points = {h: np.concatenate([self.P.head["p"], self.P.under["p"]] + ([self.P.form("Hair")["p"]] if h else [])) for h in (True, False)}
        q = self.head_points[hair]
        q = q[(np.abs(q[:, 2] - z) < band) & (np.hypot(q[:, 0], q[:, 1] - self.head_middle[1]) < 0.15) & (np.abs(q[:, 0]) < 0.10)]
        return hull_radius(np.stack([q[:, 0], q[:, 1] - self.head_middle[1]], 1), np.radians(np.asarray(turns, float) - 90) % (2 * np.pi)) + more

    def round_head(self, z, turns, r):
        """Places round the head's middle."""
        t = np.radians(np.asarray(turns, float))
        return np.stack([np.sin(t) * r, self.head_middle[1] - np.cos(t) * r, np.broadcast_to(z, t.shape)], -1)

    # ---- the skull shell
    def skull(self, low, grow=0.024, crown=0.024, power=2.25, flare=0.0):
        """How a shell is cut: its lower edge, how far off the head it stands, how high over it, how square its shoulders are and how much it widens over the nape."""
        self.cut_of = low, grow, self.P.head["p"][:, 2].max() + crown - self.eye[2], power, flare
        self.head_bone = self.bone(head=1)

    def skull_low(self, turns):
        return np.interp(aside(turns), *self.cut_of[0])

    def skull_r(self, turns, dz):
        """How far out the shell is; it goes on below its edge as if it had none."""
        _, grow, top, power, flare = self.cut_of
        turns, dz = np.broadcast_arrays(np.asarray(turns, float), np.asarray(dz, float))
        wide = np.max([self.head_r(turns, h) for h in (0.035, 0.050, 0.065)], 0) + grow
        q = np.clip((dz - 0.030) / (top - 0.030), 0, 1)
        out = flare * ease(aside(turns), 80, 150) * ease(dz, 0.015, -0.070) - 0.05 * wide * ease(dz, 0.020, -0.080) * (flare == 0)
        return np.maximum(wide * (1 - q ** power) ** (1 / power) + out, 0.0015)

    def skull_at(self, turn, dz, gap=0.0):
        """A place on the shell, and the way out there."""
        g = np.array([self.about(np.array([turn - 1.5, turn, turn + 1.5]), z, self.skull_r(np.array([turn - 1.5, turn, turn + 1.5]), z)) for z in (dz - 0.002, dz, dz + 0.002)])
        n = unit(np.cross(g[1, 2] - g[1, 0], g[2, 1] - g[0, 1]))
        n = n if n @ (g[1, 1] - self.head_middle - V(0, 0, 0.02)) > 0 else -n
        return g[1, 1] + n * gap, n

    def shell(self, relief=None, rivets=(), cut=(COLUMNS, LEVELS)):
        """The shell itself. Relief says how far it is raised, from how far aside, how high over the eyes and how far from the middle line a place is; rivets are places."""
        top = self.cut_of[2]

        def dome(turns, levels):
            low = self.skull_low(turns)
            return np.array([self.about(turns, low + (top - low) * np.sin(s * np.pi / 2), self.skull_r(turns, low + (top - low) * np.sin(s * np.pi / 2)) if s < 1 else 0.0015) for s in levels])
        turns = np.arange(180) * 2.0
        fine = dome(turns, np.linspace(0, 1, 90))
        n = ways_out(fine, True)
        n = n if (n * (fine - self.head_middle)).sum() > 0 else -n
        dz = fine[..., 2] - self.eye[2]
        edge = dz - self.skull_low(turns)
        # A lip runs round the edge.
        rise = 0.0020 * ease(edge, 0.0090, 0.0075)
        if relief is not None:
            rise = rise + relief(aside(turns)[None].repeat(len(fine), 0), dz, np.abs(fine[..., 0]))
        helmet = pressed(("helmet", "Helmet", STUFF["shell"]), dome(round_(cut[0]), cut[1]), self.head_bone, fine=fine + n * rise[..., None], closed=True, rim=0.010, extras=[disc(*self.skull_at(a, z), r, 0.0030, 12, False) for a, z, r in rivets])
        # One sees in under the edge behind the ears, and there its lining shows and not the dark.
        helmet.two_sided = True
        self.add(helmet)

    def crest(self, wide=0.046, high=0.0042, reach=(0.066, 0.010), rivets=0.0042):
        """A strap of plate from the brow over the crown to the nape, where the two halves of the shell meet. Its sides slope: an upright one would be a black line."""
        top = self.cut_of[2]
        a, b = (np.degrees(np.arcsin(np.clip((h - 0.030) / (top - 0.030), -1, 1))) for h in reach)
        turn = np.linspace(a, 180 - b, 13)

        def rows(phi, across):
            made = []
            for f in phi:
                z = 0.030 + (top - 0.0004 - 0.030) * np.sin(np.radians(f))
                p, n = self.skull_at(0.0 if f < 90 else 180.0, min(z, top - 0.004))
                if abs(f - 90) < 25:
                    # Over the crown the shell closes to a point, and the strap goes straight on.
                    q, n = p, unit(V(0, -np.cos(np.radians(f)), np.sin(np.radians(f))))
                    p = V(0, self.head_middle[1] - self.skull_r(0.0 if f < 90 else 180.0, z) * np.sign(90 - f + 1e-6), self.eye[2] + z)
                made.append([p + V(x, 0, 0) + n * (h - 3.4 * x * x) for x, h in across])
            return np.array(made)
        h = wide / 2
        g = rows(turn, [(-h, -0.003), (-h + 0.008, high), (h - 0.008, high), (h, -0.003)])
        fine = rows(np.linspace(turn[0], turn[-1], 110), [(x, np.interp(h - abs(x), (0, 0.008), (-0.003, high))) for x in np.linspace(-h, h, 30)])
        studs = [disc(p, unit(p - self.head_middle - V(0, 0, 0.02)), rivets, 0.0028, 12, False) for f in np.linspace(turn[0] + 6, turn[-1] - 6, 6) for p in rows([f], [(-h * 0.45, high), (h * 0.45, high)])[0]] if rivets else []
        self.add(pressed(("crest", "Helmet", STUFF["shell"]), g, self.head_bone, fine=fine, rim=0.0, extras=studs))

    def on_shell(self, name, half, bottom, top_, lift=0.006, **more):
        """A plate on the shell, the same on both sides of the middle line: from how low to how high it reaches at each of its columns."""
        turns = np.concatenate([-np.asarray(half, float)[::-1], np.asarray(half, float)[1 if half[0] == 0 else 0:]])
        lo, hi = (np.interp(np.abs(turns), half, x) for x in (bottom, top_))
        rows = np.array([self.about(turns, lo + (hi - lo) * s, self.skull_r(turns, lo + (hi - lo) * s) + lift) for s in (1, 0.5, 0)])
        self.add(pressed((name, "Helmet", STUFF["shell"]), rows, self.head_bone, rim=lift + 0.003, out=V(0, -1, 0.2), **more))

    # ---- what is hung on it
    def rails(self, dz=0.044):
        """A rail on each side of the shell, over the ear."""
        for x in (1, -1):
            got = [self.skull_at(x * a, dz + 0.004 * np.cos(np.radians(2 * a)), 0.0005) for a in np.linspace(66, 128, 5)]
            self.add(self.bar("rail", [p for p, _ in got], [n for _, n in got], 0.022, 0.0085))

    def bar(self, name, path, way, wide, thick, stuff="steel"):
        """A thin bar of metal along a line, with teeth to hook things on."""
        q = band(np.array(path), np.array(way), wide, thick, (name, "Helmet", STUFF[stuff]), self.head_bone)
        return q

    def cup(self, x, size=(0.066, 0.094, 0.040), plated=False, dz=-0.016):
        """What one hears by, over each ear: a cup on an arm, or on the armoured helmets a riveted cover."""
        turn = x * (90 if plated else 88)
        r = float(self.skull_r(turn, dz) if plated else self.head_r(turn, dz, 0.012))
        axis = unit(V(x, 0.02, 0.05))
        at = self.head_middle + V(0, 0.010, dz) + V(x * (r + (0.002 if plated else 0.006)), 0, 0)
        a, b, c = size
        more = [block((a * 0.50, b * 0.52, 0.006), (0, -0.002, c / 2), 0.002), *(knob(0.0042, 0.003, (u * a * 0.36, v * b * 0.36, c / 2 - 0.001), 12, not plated) for u in (1, -1) for v in (1, -1))]
        if not plated:
            more = [block((a * 0.56, b * 0.50, 0.007), (0, -0.006, c / 2), 0.003), block((a * 0.30, 0.006, 0.006), (0, b * 0.30, c / 2 - 0.001), 0.0015), knob(0.0075, 0.007, (0.012, -0.022, c / 2 + 0.002), 14)]
        self.add(case(("ear cover" if plated else "ear cup", "Helmet", STUFF["shell"]), size, at + axis * c * 0.15, axis, self.head_bone, up=V(0, 0.12, 1), chamfer=0.010 if not plated else 0.005, taper=(0.86, 0.88) if not plated else (0.90, 0.92), cut=a * 0.30, extras=more))
        self.ears = getattr(self, "ears", {}) | {x: (at, axis)}

    def whip(self, x=-1, turn=118, dz=0.040, tall=0.165):
        """An aerial in its foot on the side of the shell."""
        p, n = self.skull_at(x * turn, dz)
        self.add(case(("aerial foot", "Helmet", STUFF["steel"]), (0.020, 0.038, 0.018), p + n * 0.006, n, self.head_bone, chamfer=0.003))
        a = p + n * 0.012 + V(0, 0, 0.012)
        self.add(tube(np.array([a, a + V(0, 0.003, tall * 0.4), a + V(0, 0.012, tall)]), V(0.0030, 0.0024, 0.0012), 5, "whip", "Helmet", STUFF["rubber"], self.head_bone))

    def lamp_on(self, x=1, turn=58, dz=0.062, r=0.016, long=0.050):
        """A lamp in a clamp on the side of the brow."""
        p, n = self.skull_at(x * turn, dz)
        ahead = unit(V(x * 0.06, -1, -0.06))
        at = p + n * (r + 0.003)
        self.barrel("lamp", at - ahead * long * 0.45, ahead, r, long)
        self.add(case(("lamp clamp", "Helmet", STUFF["steel"]), (0.022, 0.026, r + 0.006), p + n * (r * 0.45), n, self.head_bone, chamfer=0.003))

    def barrel(self, name, at, ahead, r, long, sides=9):
        """A tube with a glass in its end."""
        self.add(turned((name, "Helmet", STUFF["steel"]), [(0.0, r * 0.62), (0.004, r * 0.86), (long * 0.60, r * 0.86), (long * 0.66, r), (long, r), (long, r * 0.80), (long - 0.004, r * 0.78)], at, ahead, self.head_bone, sides=(sides, 44), soft=1, relief=lambda u, v, e: 0.0006 * np.sin(u / 0.0045 * 2 * np.pi) * ease(v, r * 0.4 + long * 0.62, r * 0.4 + long * 0.70)))
        self.add(turned(("lens", "Helmet", STUFF["rubber"]), [(0.0, r * 0.80), (0.0030, r * 0.45), (0.0040, 0.0008)], at + ahead * (long - 0.0045), ahead, self.head_bone, sides=(sides, 32), soft=1))

    # ---- goggles
    def goggles(self, up=False, dz=0.0, half=50):
        """Goggles as anybody has them: a soft frame with one glass, on a strap that goes round the helmet. Up on the brow, or before the eyes."""
        w, deep = self.head_bone, 0.026 if not up else 0.024
        low0, high0 = (-0.023, 0.027) if not up else (-0.026, 0.026)
        own = (lambda t, z: self.skull_r(t, z) + 0.001) if up else (lambda t, z: np.maximum(self.head_r(t, z, 0.003), 0.105 - 0.010 * (aside(t) / half) ** 2))

        def edges(s):
            """Its lower and its upper edge, from its middle at nought to its end at one: there is room for the nose, and its corners are cut."""
            s = np.abs(s)
            return dz + low0 + 0.017 * np.exp(-(s / 0.17) ** 2) + 0.013 * ease(s, 0.70, 1.0), dz + high0 - 0.004 * ease(s, 0.0, 0.5) - 0.009 * ease(s, 0.70, 1.0)

        def rows(s, points_):
            lo, hi = edges(s)
            end = 1 - 0.62 * ease(np.abs(s), 0.86, 1.0)
            return np.array([self.about(s * half, lo + (hi - lo) * h, own(s * half, lo + (hi - lo) * h) + deep * d * end) for h, d in points_])
        s = np.array([-1, -0.84, -0.46, -0.15, 0, 0.15, 0.46, 0.84, 1])
        section = [(0, 0), (0.03, 1), (0.97, 1), (1, 0)]
        fine = [(0, x) for x in np.linspace(0, 0.94, 12)] + [(h, 1.0) for h in np.linspace(0.02, 0.98, 40)] + [(1, x) for x in np.linspace(0.94, 0, 12)]
        t = np.linspace(-1, 1, 170)
        high = rows(t, fine)
        lo, hi = edges(t)
        n = ways_out(high, False)
        n = n if (n[20:40] @ V(0, -1, 0)).sum() > 0 else -n
        h = np.array([h for h, _ in fine])[:, None]
        front = (np.array([d for _, d in fine]) > 0.99)[:, None]
        # The frame stands out round the glass, and is of a soft foam where it lies on the face.
        room = np.minimum(np.minimum(h, 1 - h) * (hi - lo)[None], (1 - np.abs(t))[None] * np.radians(half) * 0.13)
        rise = front * (0.0025 * ease(room, 0.0075, 0.0060) - 0.0050 * ease(room, 0.0070, 0.0085)) - (~front) * 0.0018 * np.exp(-((np.array([d for _, d in fine])[:, None] - 0.42) / 0.08) ** 2)
        self.add(pressed(("goggles", "Helmet", STUFF["rubber"]), rows(s, section), w, fine=high + n * rise[..., None], rim=0.0, out=V(0, -1, 0)))
        s = np.array([-0.88, -0.68, -0.40, -0.15, 0, 0.15, 0.40, 0.68, 0.88])
        self.add(pressed(("goggle glass", "Helmet", STUFF["rubber"]), rows(s, [(0.88, 1.0), (0.12, 1.0)]), w, rim=0.0, out=V(0, -1, 0)))
        turn = np.linspace(half - 2, 362 - half, 17)
        a = aside(turn)
        mid = dz + (0.036 * ease(a, half, 92) - 0.012 * ease(a, 110, 175) if not up else -0.004 * ease(a, half, 100) - 0.024 * ease(a, 100, 175))
        r = np.maximum(self.skull_r(turn, mid), self.head_r(turn, mid, 0.010)) + 0.0035 + deep * 0.30 * ease(a, half + 16, half)
        on = self.about(turn, mid, r)
        way = np.array([self.skull_at(q, z)[1] for q, z in zip(turn, mid)])
        self.add(band(on, way, 0.026, 0.0030, ("goggle strap", "Helmet", STUFF["canvas"]), w))
        for x in (1, -1):
            p, n = self.skull_at(x * 104, float(np.interp(104, a[:9], mid[:9])), 0.0065)
            self.add(case(("strap clip", "Helmet", STUFF["steel"]), (0.020, 0.034, 0.006), p, n, w, chamfer=0.0015))

    # ---- the face in cloth
    def cloth_r(self, turns, dz):
        """How far out the cloth over nose and mouth is: close on the nose and the cheeks, and from the chin straight down into the collar."""
        a = aside(turns)
        low = self.ring_place[2] + 0.006 - self.eye[2]
        chin = -0.098
        k = np.clip((chin - np.asarray(dz, float)) / (chin - low), 0, 1)
        drop = (1 - k) * self.head_r(turns, chin) + k * (0.072 + 0.010 * ease(a, 60, 120))
        r = np.where(np.asarray(dz) < chin, np.maximum(drop, self.head_r(turns, np.maximum(dz, -0.150)) * (a > 70)), self.head_r(turns, dz))
        # At the nape it lies in a roll: a thin neck would show the sky between the helmet and the collar.
        chin_free = 0.006 * ease(a, 55, 25) * np.exp(-((np.asarray(dz, float) - chin) / 0.024) ** 2)
        # It stands off the lips and the wings of the nose.
        chin_free = chin_free + 0.0032 * ease(a, 50, 25) * ease(np.abs(np.asarray(dz, float) + 0.056), 0.036, 0.020)
        return np.minimum(r, 0.122) + 0.0065 + chin_free + 0.014 * ease(a, 95, 140) * ease(np.asarray(dz, float), -0.035, -0.070) * (1 - 0.6 * k)

    def wrap(self):
        """A cloth over nose and mouth and round the neck, which goes on up under the helmet: it holds the hair, and in its front a filter is sewn."""
        low = self.ring_place[2] + 0.004 - self.eye[2]

        def rows(turns, levels):
            top = np.interp(aside(turns), *self.cloth_edge)
            return np.array([self.about(turns, top + (low - top) * s, self.cloth_r(turns, top + (low - top) * s)) for s in levels])
        turns = np.arange(180) * 2.0
        fine = rows(turns, np.linspace(0, 1, 80))
        n = ways_out(fine, True)
        n = n if (n * (fine - self.head_middle)).sum() > 0 else -n
        dz = fine[..., 2] - self.eye[2]
        # It is drawn into folds from the cheeks down round the throat.
        t = np.radians(turns)[None]
        wave = np.sin(dz / 0.0150 * 2 * np.pi + 1.7 * np.sin(2 * t + 0.6) + 5.0 * many(np.stack([fine[..., 0], fine[..., 1]], -1), 0.05, 7, 2))
        rise = 0.0030 * np.maximum(wave, -0.4) * ease(dz, -0.070, -0.108) + 0.0016 * many(fine, 0.022, 9, 3)
        rise = rise + 0.0014 * ease(dz - np.interp(aside(turns), *self.cloth_edge), 0, -0.007)
        self.add(pressed(("neck cloth", "Helmet", STUFF["knit"]), rows(round_((*self.cloth_edge[0][:-2], 95, 125, 155, 180)), (0, 0.20, 0.38, 0.50, 0.64, 0.81, 1)), self.with_the_skin, fine=fine + n * rise[..., None], closed=True, rim=0.0))

    def with_the_skin(self, p):
        """What lies close on the face goes with the skin under it, or the chin comes through when the head is turned; but it does not blink. Its foot stays in the collar."""
        w, c = carried(p, self.P.head), self.ring_place[2]
        w[:, [i for i, b in enumerate(self.P.names) if b.startswith(("eye_", "lid_"))]] = 0
        up = ease(p[:, 2], c - 0.005, c + 0.040)[:, None]
        return four(w / np.maximum(w.sum(1, keepdims=True), 1e-9) * up + self.mix(p, 0, "head", "neck_01") * (1 - up))

    def chin_strap(self):
        """From both sides of the helmet down under the chin, and a shorter one on each side from the nape."""
        w = self.head_bone
        turn = np.array([-76, -70, -62, -50, -33, -14, 0, 14, 33, 50, 62, 70, 76.0])
        dz = np.interp(np.abs(turn), (0, 14, 33, 50, 62, 70, 76), (-0.112, -0.110, -0.102, -0.082, -0.050, -0.014, self.skull_low(76) + 0.006))
        on = self.about(turn, dz, self.cloth_r(turn, dz) + 0.002)
        self.add(band(on, on - self.head_middle - V(0, 0, -0.050), 0.018, 0.0026, ("chin strap", "Helmet", STUFF["canvas"]), w))
        for x in (1, -1):
            turn = x * np.array([60, 82, 108, 128.0])
            dz = np.array([-0.058, -0.062, -0.054, self.skull_low(128) + 0.004])
            on = self.about(turn, dz, self.cloth_r(turn, dz) + 0.002)
            self.add(band(on, (on - self.head_middle) * V(1, 1, 0.2), 0.016, 0.0024, ("nape strap", "Helmet", STUFF["canvas"]), w))

    def microphone(self, x=1):
        """On a thin arm from the left cup to the corner of the mouth."""
        at, axis = self.ears[x]
        places = [(66, -0.066, 0.016), (48, -0.080, 0.016), (30, -0.078, 0.015)]
        path = [at + axis * 0.014 + V(0, -0.022, -0.030)] + [self.about(np.array([x * a]), z, self.cloth_r(np.array([x * a]), z) + d)[0] for a, z, d in places]
        self.add(tube(np.array(path), V(0.0028, 0.0024, 0.0024, 0.0024), 4, "microphone arm", "Helmet", STUFF["rubber"], self.head_bone))
        n = unit((path[-1] - self.head_middle) * V(1, 1, 0))
        self.add(case(("microphone", "Helmet", STUFF["rubber"]), (0.024, 0.014, 0.012), path[-1] - n * 0.002, n, self.head_bone, chamfer=0.003, back=True))

    # ---- the face in plate
    def front(self, turns, reach, side, square):
        """How far out a plate before the face is: so far ahead and so far aside, and how square between."""
        t = np.radians(turns)
        return 1 / ((np.abs(np.sin(t)) / side) ** square + (np.abs(np.cos(t)) / reach) ** square) ** (1 / square)

    def face(self, name, half, rows, stuff="shell", side=0, **more):
        """A plate before the face, the same on both sides, on the left (1) or the right (-1) alone, or from the first of its columns on the right to the last on the left: at each of its columns the height, and for each row how far ahead and aside it is and how square."""
        half = np.asarray(half, float)
        if half[0] < 0:
            turns = told = half
        else:
            turns = np.concatenate([-half[::-1], half[1 if half[0] == 0 else 0:]]) if side == 0 else np.sort(side * half)
            told = np.abs(turns)
        g = np.array([self.about(turns, np.interp(told, half, dz), self.front(turns, *how)) for dz, *how in rows])
        if "grooves" in more:
            # Slots are narrower than the points of a plain plate stand apart.
            more["fine"] = folded(g, 0.0010, 6)
            if side:
                # They are told from the face's middle line, and lie on the plate from its own middle.
                off = side * told_in_metres(g, False)[0].max()
                more["grooves"] = [(tuple((u - off, v) for u, v in line), *how) for line, *how in more["grooves"]]
        self.faces = getattr(self, "faces", {}) | {name: (half, rows)}
        return self.add(pressed((name, "Helmet", STUFF[stuff]), g, self.head_bone, out=V(0, -1, 0), **more))

    def on_face(self, name, turn, dz):
        """A place on such a plate, and the way out there."""
        half, rows = self.faces[name]

        def at(a, z):
            heights = np.array([np.interp(abs(a), half, r[0]) for r in rows])
            far = np.array([float(self.front(np.array([a]), *r[1:])[0]) for r in rows])
            return self.about(np.array([a]), z, np.interp(z, heights[::-1], far[::-1]))[0]
        n = unit(np.cross(at(turn + 1, dz) - at(turn - 1, dz), at(turn, dz + 0.002) - at(turn, dz - 0.002)))
        p = at(turn, dz)
        return p, n if n @ (p - self.head_middle) > 0 else -n

    def studs(self, name, places, r=0.0048, high=0.0034):
        """Rivets on a plate before the face."""
        return [disc(*self.on_face(name, a, z), r, high, 12, False) for a, z in places]

    def fasten(self, name, extras):
        """What is only seen in the picture of the form, put on a plate that is made already."""
        q = next(q for q in self.pieces if q.name == name)
        q.high = together([q.high, *extras])

    # ---- round the neck
    def collar_foot(self, t, far):
        """Ways out from the neck, and how high what lies there is."""
        c, (over, _) = self.ring_place, self.all_over(("collar", "shoulder strap", "strap latch", "neck cloth"))
        way = np.stack([np.sin(t), -1.04 * np.cos(t), 0 * t], 1)
        foot = []
        for d in way:
            p = V(c[0], c[1] - 0.006, 0) + d * far
            hit = over.ray_cast(Vector((p[0], p[1], c[2] + 0.10)), Vector((0, 0, -1)), 0.3)[0]
            foot.append(max(hit[2] if hit is not None else -9, c[2] - 0.075) - 0.008)
        return way, np.array(foot)

    def neck(self, high=(0.022, 0.044)):
        """A padded collar of the suit's own cloth, that stands round the throat: two filled rolls, and a flap over where it closes."""
        self.ring_place = c = self.J["neck_01"] + V(0, -0.016, 0.004)
        middle = V(c[0], c[1] - 0.006, 0)
        w = self.bone(spine_03=0.75, neck_01=0.25)

        def rows(turns, levels):
            t = np.radians(turns)
            way, foot = self.collar_foot(t, 0.122)
            foot = foot + 0.006
            for _ in range(max(len(t) // 12, 1) ** 2 // 2):
                foot = (np.roll(foot, 1) + 2 * foot + np.roll(foot, -1)) / 4
            top = c[2] + high[0] + (high[1] - high[0]) * ease(aside(turns), 30, 140)
            r = np.interp(levels, (0, 0.30, 0.65, 1), (0.122, 0.104, 0.095, 0.092))
            return np.array([middle + way * q + V(0, 0, 1) * (foot + (top - foot) * s)[:, None] for s, q in zip(levels, r)])
        turns = np.arange(120) * 3.0
        levels = np.linspace(0, 1, 50)
        fine = rows(turns, levels)
        n = ways_out(fine, True)
        n = n if (n * (fine - middle - V(0, 0, c[2]))).sum() > 0 else -n
        rise = 0.0055 * np.abs(np.sin(levels * 2.5 * np.pi))[:, None] ** 0.6 + 0.0015 * many(fine, 0.020, 11, 3)
        flap = ease(np.abs((turns + 180) % 360 - 180 - 14), 13, 11)[None]
        self.add(pressed(("collar", "ChestPlate", STUFF["wool"]), rows(np.arange(16) * 22.5, np.array([0, 0.34, 0.68, 1.0])), w, fine=fine + n * (rise * (1 - 0.7 * flap) + 0.0040 * flap)[..., None], closed=True, rim=0.012))

    def neck_guard(self, r=0.120, front=-0.006, back=(0.008, 0.028)):
        """The plates' own neck: one plate before the throat, that is part of the breast's, and one round from cheek to cheek behind. They end in straight cuts, with a gap to turn the head in."""
        c, w = self.ring_place, self.bone(spine_03=0.95, neck_01=0.05)
        middle = V(c[0], c[1] - 0.006, 0)
        for name, turns, top, lean in (("throat plate", np.array([-50, -34, -13, 13, 34, 50.0]), np.array([-0.016, 0.0, 0.0, 0.0, 0.0, -0.016]) + front, 0.012), ("nape guard", np.array([44, 60, 84, 112, 146, 180, 214, 248, 276, 300, 316.0]), None, 0.004)):
            if top is None:
                a = aside(turns)
                top = np.interp(a, (44, 60, 112, 180), (back[0] - 0.026, back[0], back[0] + 0.004, back[1]))
            out = r + (0.006 if name == "throat plate" else 0.0)
            way, foot = self.collar_foot(np.radians(turns), out + 0.008)
            foot = np.minimum(foot, c[2] + top - 0.022)
            rows = np.array([middle + way * (out + d) + V(0, 0, 1) * (foot + (c[2] + top - foot) * s)[:, None] for s, d in ((1.0, lean), (0.55, 0.002), (0.0, 0.008))])
            if name == "throat plate":
                # Its foot lies on the breast's plate.
                up = self.J["upperarm_l"][2]
                rows[2] = [self.trunk_at(up - 0.006 + 0.012 * (abs(q) > 40), q * (0.46 if abs(q) < 40 else 0.40), 0.034 + (r > 0.13) * 0.006, True)[0] for q in turns]
                rows[1] = (rows[0] + rows[2]) / 2 + way * 0.004
            u = np.linalg.norm(np.diff(rows[1], axis=0), axis=1).sum() / 2 - 0.016
            plate = pressed((name, "ChestPlate", STUFF["shell"]), rows, w, rim=0.012, flange=0.007, out=way[None].repeat(3, 0), grooves=[(((-0.030, 0.020), (0.030, 0.020)), 0.0030, 0.0018)] if name == "throat plate" else (), bolts=[(x * k, 0.026, 0.0055) for x in (1, -1) for k in ((u,) if name == "throat plate" else (u, u * 0.45))])
            # Its other side is seen past the cheeks.
            plate.two_sided = True
            self.add(plate)
