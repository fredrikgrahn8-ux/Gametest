"""What is painted on the parts that only the shield has; the rest of it is painted as on the coat (coat_paint.py)."""
from coat_paint import *  # noqa: F401,F403


def field_of(c, q):
    """On a plate that was made from a field of points: how far across and down it each point is, in metres from its middle, how far in from its edge, and whether it is on the outside."""
    lo, hi = edges_uv(q)
    wide = q.width
    u, v = (c.uv - lo).T
    out = u < wide + 0.005
    across, down = np.where(out, u, u - wide - 0.01), v
    edge = np.minimum(np.minimum(across, wide - across), np.minimum(down, hi[1] - lo[1] - down))
    return across - wide / 2, down, edge, out * 1.0


def paint_quilt(self, c, q):
    """A jacket that is filled: channels round the trunk and the arms, with the mirror cloth turned out at the cuffs; tough cloth where the straps lie and at the elbows."""
    c.welded = True
    J, cut = self.J, self.cut
    x, y, z = c.p.T
    arm = c.v["arm"]
    trunk = ease(arm, 0.52, 0.48)
    far, r, turn, elbow, hand, side = sleeve(self, c)
    mid = cut.trunk.middle(z)
    c.tape(c.v["armhole"], on=(np.abs(c.v["armhole"]) < 0.03) * 1.0, wide=0.014)
    # The channels bulge between their welds.
    for on, s, pitch in ((trunk, z - cut.belt, 0.046), (1 - trunk, far, 0.050)):
        k = np.abs((s / pitch) % 1 - 0.5) * 2
        c.lift(on * np.sqrt(np.clip(1 - k ** 2, 0, 1)), 0.0042)
        c.tone *= 1 - 0.34 * on * ease(k, 0.90, 0.99)
        c.wear += 0.22 * on * ease(k, 0.5, 0.1) * many(c.p, 0.06, 301, 3)
    up = J["upperarm_l"][2]
    c.panel(np.where(trunk > 0.5, up - 0.030 - z, 1), 0.78)
    s = ease(arm, 0.48, 0.52)
    t = far - elbow
    c.panel(np.where(s > 0.5, np.maximum(np.abs(turn * 0.052) - 0.038, np.abs(t - 0.015) - 0.080), 1), 0.76, wide=0.011, high=0.0012)
    c.tape((np.abs(turn) - 2.70) * 0.052, on=s, wide=0.012)
    cuff = hand - 0.028 - far
    turned = s * (side < 0) * ease(cuff, 0.0165, 0.0155)
    c.other = np.maximum(c.other, turned)
    c.tape(cuff - 0.026, on=s, wide=0.009)
    folds(c, 0.8)
    c.wear += 0.6 * s * np.exp(-((t - 0.005) / 0.045) ** 2 - (turn / 0.60) ** 2) + 0.35 * trunk * ease(z, up - 0.06, up) * many(c.p, 0.05, 303, 3)
    c.tone *= 1 - 0.16 * trunk * (y > mid) * ease(np.abs(x), 0.06, 0.02) * many(c.p, 0.05, 305, 2)
    c.weather(self.floor)


def paint_breast(self, c, q):
    """The great plate: pressed in one blow, with a ridge, a field on each side that makes it stiff, a band in the signal colour across the shoulder, dents and long scratches."""
    x, down, edge, out = field_of(c, q)
    hard(self, c, edge + 0.0004, 311)
    long = self.edge_long(q)
    c.lift(out * ease(np.abs(edge - 0.0075), 0.0032, 0.0018), 0.0014)
    u = down / long
    for s in (-1, 1):
        d = box(s * x - 0.088 + 0.018 * u, down - 0.60 * long, (0.046 - 0.012 * u, 0.24 * long), 0.016)
        c.lift(out * ease(d, 0.0020, -0.0020), -0.0030)
        c.tone *= 1 - 0.24 * out * np.clip(1 - np.abs(d) / 0.0016, 0, 1)
    signalled(c, np.abs(x * 0.42 + down - 0.165 * long) - 0.0125, out * (x > 0.012) * ease(edge, 0.012, 0.013), 313)
    c.marked(np.where(out > 0.5, x + 0.052, 1), -(down - 0.235 * long), 0.016, -0.55)
    scratched(c, x + 0.25, down, 0.5, long, 190, 17)
    c.lift(out * many(c.p, 0.028, 315, 2), 0.0012)
    c.wear += 0.65 * out * np.exp(-(x / 0.012) ** 2) * many(c.p, 0.03, 317, 4) + 0.40 * out * many(c.p, 0.035, 319, 4) ** 2
    # Where the stock has rubbed.
    c.rubbed(np.array([-0.120, -0.16, self.J["upperarm_r"][2] - 0.10]), (0.05, 0.08, 0.06), 0.7)
    runs = many(np.stack([x, down * 0.10], 1), 0.0045, 321, 3)
    c.tone *= 1 - 0.30 * out * ease(runs, 0.55, 0.72) * ease(u, 0.10, 0.4)


def paint_gorget(self, c, q):
    """The lip before the throat, with a soft edge of rubber above."""
    x, down, edge, out = field_of(c, q)
    hard(self, c, edge + 0.0004, 331)
    lip = ease(down, 0.0105, 0.0095)
    c.tone *= 1 - 0.62 * lip
    c.lift(lip, 0.0012)
    c.lift(out * ease(np.abs(down - 0.030), 0.0030, 0.0018), 0.0012)
    c.wear += 0.3 * out * many(c.p, 0.02, 333, 3) ** 2


def paint_apron(self, c, q):
    """One of the three plates for a thigh: a ridge toward its outside, two bolts, and on the middle one slots that let the warmth out."""
    x, down, edge, out = field_of(c, q)
    hard(self, c, edge + 0.0004, 341)
    long = self.edge_long(q)
    c.lift(out * ease(np.abs(edge - 0.0070), 0.0030, 0.0018), 0.0013)
    d = box(x, down - 0.50 * long, (q.width / 2 - 0.034, 0.24 * long), 0.010)
    c.lift(out * ease(d, 0.0018, -0.0018), -0.0022)
    c.tone *= 1 - 0.22 * out * np.clip(1 - np.abs(d) / 0.0014, 0, 1)
    if q.told[-1] == 1:
        for k in range(3):
            slot = box(np.abs(x) - 0.026, down - long * 0.52 - (k - 1.0) * 0.0095, (0.018, 0.0022), 0.002)
            c.lift(out * ease(slot, 0.0005, -0.0005), -0.0020)
            c.tone *= 1 - 0.72 * out * ease(slot, 0.0004, -0.0006)
    # Two bolts hold it to the bands.
    e = np.hypot(np.abs(x) - q.width / 2 + 0.018, down - long * 0.5)
    c.lift(out * ease(e, 0.0052, 0.0044), 0.0014)
    c.tone *= 1 - 0.4 * out * np.clip(1 - np.abs(e - 0.0054) / 0.0010, 0, 1)
    scratched(c, x + 0.15, down, 0.3, long, 60, 19 + q.told[-1])
    c.lift(out * many(c.p, 0.026, 343, 2), 0.0009)
    c.wear += 0.45 * out * many(c.p, 0.030, 345, 4) ** 2


def paint_right_guard(self, c, q):
    """The plate on the arm that shoots: two ribs along it and holes over the wrist."""
    x, down, edge, out = field_of(c, q)
    hard(self, c, edge + 0.0004, 351)
    for s in (-0.018, 0.018):
        c.lift(out * ease(np.abs(x - s), 0.0046, 0.0028) * ease(edge, 0.010, 0.016), 0.0016)
    for i in range(3):
        e = np.hypot(x, down - self.edge_long(q) + 0.030 + 0.012 * i)
        c.tone *= 1 - 0.8 * out * ease(e, 0.0030, 0.0022)
    scratched(c, x + 0.10, down, 0.2, self.edge_long(q), 70, 23)
    c.wear += 0.5 * out * many(c.p, 0.026, 353, 4) ** 2


def paint_helmet(self, c, q):
    """A pressed shell: a keel, a seam where its two halves are welded, a lip round the brim, and holes under the band behind."""
    m, r, slope, high, wide = q.told
    d = np.hypot(c.p[:, 0], c.p[:, 1] - m[1])
    a = np.arctan2(c.p[:, 1] - m[1], c.p[:, 0])
    A = np.linspace(0, 2 * np.pi, len(r), endpoint=False) - np.pi / 2
    k, w = np.interp(a, A, r, period=2 * np.pi), np.interp(a, A, wide, period=2 * np.pi)
    t = (d - k) / w
    up = c.p[:, 2] - m[2] - slope * (c.p[:, 1] - m[1])
    brim = ease(t, 0.03, 0.08) * (up < 0.03)
    crown = 1 - brim
    lip = (1 - t) * w
    hard(self, c, np.where(brim > 0.5, np.abs(lip) + 0.0004, 0.01), 361)
    c.lift(brim * ease(np.abs(lip - 0.0055), 0.0026, 0.0014), 0.0012)
    x = np.abs(c.p[:, 0])
    c.lift(crown * np.clip(1 - np.abs(x - 0.0290) / 0.0016, 0, 1) * (up > 0.045), -0.0012)
    c.tone *= 1 - 0.45 * crown * np.clip(1 - np.abs(x - 0.0290) / 0.0014, 0, 1) * (up > 0.045)
    # Three slots on each side, and the band of the signal colour across the left half behind.
    for i in range(3):
        for s in (0.0, np.pi):
            e = ((a - s + np.pi) % (2 * np.pi) - np.pi) * k
            slot = box(e, up - 0.066 - i * 0.0105, (0.020, 0.0024), 0.002)
            c.lift(crown * ease(slot, 0.0005, -0.0005), -0.0020)
            c.tone *= 1 - 0.75 * crown * ease(slot, 0.0004, -0.0006)
    signalled(c, np.abs(c.p[:, 1] - m[1] - 0.048) - 0.0100, crown * (up > 0.050) * (c.p[:, 0] > 0.034), 363)
    scratched(c, (a + np.pi) * 0.11, np.where(brim > 0.5, -d, up), 0.70, 0.2, 130, 29)
    c.lift(many(c.p, 0.030, 365, 2), 0.0009)
    c.wear += 0.45 * many(c.p, 0.035, 367, 4) ** 2 + 0.35 * crown * ease(up, high * 0.75, high) * many(c.p, 0.02, 369, 3)
    c.rain += 0.15
