"""
Hangs the coat's loose cloth on a person, in the poses that matter, and keeps where it came to rest.

  blender -b --offline-mode --factory-startup --python-exit-code 7 -P hang_coat.py -- <who.blend> <poses> <body.import> <out> <piece>[,<piece>] [<pose>]

The pieces: trousers, coat (trunk and sleeves), skirt, cape. The first pose is the one that the form is kept in; others are kept for the shapes that correct it.
"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
from kit import *  # noqa: E402,F403
from tool_paths import allowed  # noqa: E402

HOLD = "hunter-AtRest"
# A jersey, a lining, and what is in the pockets.
PADDING = 0.011
# Poses that are not one of the clips': bones turned from the bound form, in degrees about the body's own ways.
POSES = {"knees": {f"{b}_{s}": [((1, 0, 0), a)] for s in "lr" for b, a in (("thigh", -78), ("calf", 98))}}


class Cut:
    """The coat's cut on one person: the heights that everything is told from."""

    def __init__(self, P):
        J = P.J
        self.P, self.trunk = P, Trunk(P)
        self.belt = J["thigh_l"][2] + 0.115
        self.hem = J["calf_l"][2] + 0.030
        self.neck = J["neck_01"][2]
        self.wrist = lambda p: np.min([np.linalg.norm(p - J["hand_" + s], axis=1) for s in "lr"], 0)

    def body(self):
        """What the coat's cloth lies against: the undersuit, padded as by a jersey and what is in the pockets."""
        P = self.P
        return self.trunk.padded(P.under, P, PADDING)


def trousers(P, cut, pose):
    J, U = P.J, P.under
    arm = P.share(U["w"], *ARMS)
    top, low = cut.belt + 0.03, J["foot_l"][2] + 0.10
    k = (arm < 0.3) & (U["p"][:, 2] < top) & (U["p"][:, 2] > low)
    g = coarser(largest(part_of(U, k)), 26000)
    q, z = g["p"], g["p"][:, 2]
    knee = J["calf_l"][2]
    # Room at the knee and above it; below, it goes down into the gaiters.
    t = 0.030 - 0.020 * ease(z, knee - 0.10, knee - 0.20) - 0.022 * ease(z, cut.belt - 0.14, cut.belt - 0.03)
    r = np.zeros(len(q), bool)
    r[rims(g["f"])] = True

    def hold(x, y):
        y += g["n"] * np.maximum(0.7 * t - ((y - q) * g["n"]).sum(1), 0)[:, None]
        y[r] = x[r]
        return y
    p = drawn(q + g["n"] * t[:, None], edges_of(g["f"]), 60, hold=hold)
    pins = np.maximum(ease(z, cut.belt - 0.05, cut.belt), ease(z, knee - 0.19, knee - 0.23))
    return g, p, P.hang("trousers", p, g["f"], g["w"], pins, pose, more=0.07, bending=2.5)


def coat(P, cut, pose):
    J, U = P.J, P.under
    arm, leg = P.share(U["w"], *ARMS), P.share(U["w"], *LEGS)
    k = (arm > 0.5) | ((U["p"][:, 2] > cut.belt - 0.055) & (leg < 0.7))
    g = coarser(largest(part_of(U, k)), 30000)
    q, z = g["p"], g["p"][:, 2]
    arm = P.share(g["w"], *ARMS)
    wrist = cut.wrist(q)
    base = cut.trunk.padded(g, P, PADDING)
    # The sleeves are cut wide, so that they fall in folds at the elbow and over the cuff.
    t = 0.009 + 0.015 * arm - 0.015 * ease(wrist, 0.10, 0.035) - 0.004 * ease(z, cut.neck - 0.06, cut.neck) * (1 - arm)
    r = np.zeros(len(q), bool)
    r[rims(g["f"])] = True
    n = normals_of(base, g["f"])

    def hold(x, y):
        y += n * np.maximum(0.8 * t - ((y - base) * n).sum(1), 0)[:, None]
        y[r] = x[r]
        return y
    p = drawn(base + n * t[:, None], edges_of(g["f"]), 60, hold=hold)
    pins = np.maximum.reduce([ease(wrist, 0.060, 0.035), ease(z, cut.neck - 0.03, cut.neck) * (arm < 0.5), 0.95 * np.exp(-((z - cut.belt) / 0.014) ** 2) * (arm < 0.3),
                              0.10 * ease(z, J["upperarm_l"][2] - 0.02, J["upperarm_l"][2] + 0.04) * (arm < 0.6)])
    body = cut.body()
    keep = P.under["p"]
    P.under["p"] = body
    got = P.hang("coat", p, g["f"], g["w"], pins, pose, more=0.050, bending=0.7, mass=0.55)
    P.under["p"] = keep
    return g, p, got


SKIRT = (232, 58)
OVERLAP = 0.17          # how far the left front goes over the right, in radians, on each side of the middle
SLIT = 0.34             # how far down the slit behind begins, as a part of the skirt's length
OPEN = 0.24             # and how far from the middle each of them is at the hem: under the last latch the fronts go apart


def skirt(P, cut, pose):
    """From the belt down: one cloth that begins under the left front and ends over the right, slit behind so that one can stride, and open in front from the thighs down."""
    nu, nv = SKIRT
    front = -np.pi / 2
    a = np.linspace(front - OVERLAP, front + 2 * np.pi + OVERLAP, nu)
    t = np.linspace(0, 1, nv)
    A, T = np.meshgrid(a, t)
    apart = OVERLAP - (OVERLAP + OPEN) * np.clip((T - 0.40) / 0.60, 0, 1) ** 1.4
    A = front + np.pi + (A - front - np.pi) * (np.pi + apart) / (np.pi + OVERLAP)
    # The hem is no circle: longer behind, and each front's corner has been cut away round.
    behind = 0.5 - 0.5 * np.cos(A - front)
    corner = np.minimum(A - A[:, :1], A[:, -1:] - A)
    long = 0.97 + 0.11 * behind ** 1.5 - 0.13 * ease(corner, 0.42, 0.0) ** 2 + 0.012 * np.sin(3 * A + 1)
    z = cut.belt - (cut.belt - cut.hem) * T * long
    top = cut.trunk.radius(A, np.full_like(A, cut.belt)) + PADDING + 0.004
    hips = cut.trunk.radius(A, np.maximum(z, cut.trunk.low)) + 0.014
    # There is more cloth in it than its width: it is gathered under the belt, and falls in folds from there all the way down.
    B = A - np.pi / 2
    folds = 0.50 * np.sin(11 * B + 0.7) + 0.32 * np.sin(17 * B + 2.1) + 0.26 * np.sin(6 * B + 4.0)
    calm = ease(corner, 0.06, 0.34)
    r = np.maximum(top + 0.018 * T, hips * ease(T, 0, 0.2) + top * (1 - ease(T, 0, 0.2))) + calm * (1 + folds) * (0.004 * ease(T, 0.0, 0.06) + 0.012 * T)
    # What lies over is a little farther out.
    r += 0.010 * ease(A, front + 2 * np.pi - OVERLAP - 0.12, front + 2 * np.pi - OVERLAP + 0.05)
    p = np.stack([np.cos(A) * r, cut.trunk.middle(np.full_like(A, cut.belt)) + np.sin(A) * r, z], -1).reshape(-1, 3)
    f = grid(nu, nv, False)
    mid = ((A.reshape(-1)[f].mean(1) - np.pi / 2 + np.pi) % (2 * np.pi)) - np.pi
    f = f[~((np.abs(mid) < (a[1] - a[0]) * 0.6) & (T.reshape(-1)[f].mean(1) > SLIT))]
    w = np.zeros((len(p), len(P.names)))
    w[:, P.at["pelvis"]] = 1
    pins = np.where(T.reshape(-1) < 0.04, 1.0, 0.0)
    g = dict(p=p, f=f, n=normals_of(p, f), w=w)
    return g, p, P.hang("skirt", p, f, w, pins, pose, ease_out=0.014, more=0.0, bending=0.9, mass=0.7, frames=100)


CAPE = (200, 50)
LET_DOWN = 0.17


def cape(P, cut, pose):
    """A cape, laid on the posed body: over the back and both shoulders. In front it is open over the right of the breast, where the stock has its place."""
    nu, nv = CAPE
    J = P.J
    m = P.moves(pose)
    chest = m[P.at["spine_03"]]
    a = np.linspace(-np.pi, np.pi, nu, endpoint=False)       # 0 is in front, a quarter turn the person's left
    t = np.linspace(0, 1, nv)
    A, T = np.meshgrid(a, t)
    inner, wide, slope = 0.094, 0.290, np.tan(np.radians(53))
    far = inner + (wide - inner) * T
    c = J["neck_01"]
    # Cut fuller than it lies, so that it falls in folds from the shoulder.
    full = 0.012 * T * np.sin(8 * A + 0.6) + 0.007 * T * np.sin(5 * A + 2.0)
    p = np.stack([np.sin(A) * far * 1.02, c[1] + 0.012 - np.cos(A) * far * 1.05, c[2] + 0.030 + LET_DOWN - slope * (far - inner) + full], -1).reshape(-1, 3)
    f = grid(nu, nv, True)[:, ::-1]
    deg, tm = np.degrees(A.reshape(-1)), T.reshape(-1)
    md = deg[f]
    md = np.where(np.ptp(md, 1)[:, None] > 180, np.where(md < 0, md + 360, md), md).mean(1)
    md = (md + 180) % 360 - 180
    tf = tm[f].mean(1)
    # Both its fronts are cut slanting, so that no corner stands out: the right one from the collarbone back over the arm, the left one a little left of the middle.
    right = -54 - 30 * ease(tf, 0.20, 1.0)
    left = 8 + 10 * tf + 24 * np.clip((tf - 0.72) / 0.28, 0, 1) ** 2
    gone = (md > right) & (md < left) & (tf > 0.09)
    w = np.zeros((len(p), len(P.names)))
    w[:, P.at["spine_03"]] = 1
    g = largest(dict(p=p, f=f[~gone], n=normals_of(p, f), w=w))
    pins = np.where(tm[g["of"]] < 0.05, 1.0, 0.0)
    # It lies on the coat's sleeves and not on the arms.
    arm = P.share(P.under["w"], *ARMS)
    keep = P.under["p"]
    P.under["p"] = cut.body() + P.under["n"] * (0.021 + 0.012 * arm)[:, None]
    got = P.hang("cape", g["p"], g["f"], g["w"], pins, pose, ease_out=0.006, more=0.02, bending=1.6, mass=0.8, frames=90, still=True, lower=LET_DOWN, self_meet=True)
    P.under["p"] = keep
    return g, g["p"], got


if __name__ == "__main__":
    A = sys.argv[sys.argv.index("--") + 1:]
    P = Person(allowed(A[0]), allowed(A[1]), bone_map(allowed(A[2])))
    cut = Cut(P)
    pose = A[5] if len(A) > 5 else HOLD
    for piece in A[4].split(","):
        g, start, got = globals()[piece](P, cut, POSES.get(pose, pose))
        np.savez_compressed(allowed(A[3], f"{P.who}-{piece}-{pose}.npz"), start=start, got=got, f=g["f"], w=four(g["w"]), under=g["p"], n=g["n"])
