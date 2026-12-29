"""
What is hard on a suit, each part in two forms: a coarse one with few triangles, which the engine draws, and a fine one with its bevels, seams and bolts, which the picture of the form is read from.

A part is told as rows of points. The coarse form is those rows; the fine one lies on the same planes with rounded folds, and what is pressed, cut and fastened comes on it.
"""
from dataclasses import dataclass

from parts import *  # noqa: F401,F403

# How close the fine form's points lie, in metres.
STEP = 0.0026


def told_in_metres(g, closed):
    """Where each point of a sheet of rows lies on the sheet when it is laid flat, in metres: across from its middle, and down along it."""
    across = np.linalg.norm(np.diff(g, axis=1), axis=2)
    u = np.concatenate([np.zeros((len(g), 1)), np.cumsum(across, 1)], 1)
    u = np.repeat(np.median(u, 0)[None], len(g), 0) if closed else u - u[:, -1:] / 2
    v = np.r_[0, np.cumsum(np.linalg.norm(np.diff(g, axis=0), axis=2).mean(1))]
    return u, np.repeat(v[:, None], g.shape[1], 1)


def between(g, axis, count):
    """The rows of a sheet with so many more points between them, on the straight lines from one to the next."""
    n = g.shape[axis]
    at = np.concatenate([np.linspace(i, i + 1, count[i], endpoint=False) for i in range(n - 1)] + [[n - 1.0]])
    i = np.minimum(at.astype(int), n - 2)
    t = (at - i).reshape((-1, 1, 1) if axis == 0 else (1, -1, 1))
    return np.take(g, i, axis) * (1 - t) + np.take(g, i + 1, axis) * t


def folded(g, step=STEP, soft=2, closed=False):
    """The fine form of a sheet that is bent in planes: its folds are a little round."""
    if closed:
        # It goes on past where it closes, and what is over is cut away again.
        n = g.shape[1]
        count = np.maximum(np.ceil(np.linalg.norm(np.diff(np.concatenate([g, g[:, :1]], 1), axis=1), axis=2).max(0) / step).astype(int), 1)
        h = folded(np.concatenate([g[:, -1:], g, g[:, :2]], 1), step, soft)
        return h[:, count[-1]:count[-1] + count.sum()] if n else h
    down, across = np.linalg.norm(np.diff(g, axis=0), axis=2).max(1), np.linalg.norm(np.diff(g, axis=1), axis=2).max(0)
    h = between(between(g, 0, np.maximum(np.ceil(down / step).astype(int), 1)), 1, np.maximum(np.ceil(across / step).astype(int), 1))
    for _ in range(soft):
        # Past an edge it goes on as it came.
        for axis in (0, 1):
            q = np.moveaxis(h, axis, 0)
            q = np.concatenate([2 * q[:1] - q[1:2], q, 2 * q[-1:] - q[-2:-1]])
            h = np.moveaxis(0.25 * q[:-2] + 0.5 * q[1:-1] + 0.25 * q[2:], 0, axis)
    return h


def to_line(u, v, line):
    """How far each point of a flat sheet is from a line of points on it."""
    p, best = np.stack([u, v], -1), np.full(u.shape, 9.0)
    for a, b in zip(np.asarray(line, float), np.asarray(line, float)[1:]):
        d = b - a
        t = np.clip(((p - a) @ d) / max(d @ d, 1e-12), 0, 1)
        best = np.minimum(best, np.linalg.norm(p - a - t[..., None] * d, axis=-1))
    return best


def border(g):
    """The places round the edge of a sheet of m rows of n, in order."""
    m, n = g.shape[:2]
    k = np.arange(m * n).reshape(m, n)
    return np.concatenate([k[0, :-1], k[:-1, -1], k[-1, :0:-1], k[:0:-1, 0]])


def ways_out(g, closed):
    """Which way each point of a sheet faces; whether that is out is for the caller to say."""
    m, n = g.shape[:2]
    return normals_of(g.reshape(-1, 3), grid(n, m, closed)).reshape(m, n, 3)


def turned_out(p, f, uv, some, way):
    """Triangles and where their corners lie, so turned that the face looks the way that is told for some of its points."""
    if (normals_of(p, f)[some] * way).sum() < 0:
        return f[:, ::-1], None if uv is None else uv[:, ::-1]
    return f, uv


def lipped(g, n, rim, closed):
    """The points of a sheet with its edges turned in by so much, the triangles of all, and which points each edge is made of."""
    m, k = g.shape[:2]
    p, f, edges = [g.reshape(-1, 3)], [grid(k, m, closed)], []
    if rim > 0:
        rings = [np.arange(k), np.arange((m - 1) * k, m * k)] if closed else [border(g)]
        # What closes to a point has no edge there.
        rings = [r for r in rings if np.ptp(g.reshape(-1, 3)[r], 0).max() > 0.02]
        for ring in rings:
            first = sum(len(q) for q in p)
            low = g.reshape(-1, 3)[ring] - n.reshape(-1, 3)[ring] * rim
            a, b = np.arange(len(ring)), (np.arange(len(ring)) + 1) % len(ring)
            side = np.concatenate([np.stack([ring[a], ring[b], first + b], 1), np.stack([ring[a], first + b, first + a], 1)])
            q = np.concatenate([g.reshape(-1, 3)[ring], low])
            away = unit(g.reshape(-1, 3)[ring] - g.reshape(-1, 3).mean(0))
            if closed:
                away = np.repeat(unit((g[0] if ring[0] == 0 else g[-1]).mean(0) - g[m // 2].mean(0))[None], len(ring), 0)
            local = np.concatenate([np.stack([a, b, len(ring) + b], 1), np.stack([a, len(ring) + b, len(ring) + a], 1)])
            if (normals_of(q, local)[:len(ring)] * away).sum() < 0:
                side = side[:, ::-1]
            p.append(low)
            f.append(side)
            edges.append((ring, first))
    return np.concatenate(p), f, edges


def disc(at, out, radius, high, sides=12, slot=True):
    """A bolt's flat head with a rounded edge, and what it is turned by: only for the fine form."""
    out = unit(np.asarray(out, float))
    a = unit(np.cross(out, V(0, 0, 1) if abs(out[2]) < 0.9 else V(1, 0, 0)))
    b = np.cross(out, a)
    t = np.linspace(0, 2 * np.pi, sides, endpoint=False)
    ring = np.cos(t)[:, None] * a + np.sin(t)[:, None] * b
    rows = [(1.0, -0.4), (1.0, 0.65), (0.86, 1.0)] + ([(0.42, 1.0), (0.38, 0.35)] if slot else []) + [(0.05, 0.35 if slot else 1.0)]
    p = np.concatenate([at + ring * radius * r + out * high * z for r, z in rows])
    f = grid(sides, len(rows), True)
    f, _ = turned_out(p, f, None, slice(sides, 2 * sides), ring)
    return p, f


def together(forms):
    """Points and triangles of several forms as one."""
    first = np.cumsum([0] + [len(p) for p, _ in forms])
    return np.concatenate([p for p, _ in forms]), np.concatenate([f + k for (_, f), k in zip(forms, first)])


@dataclass
class Look:
    """What is pressed, cut and fastened on a part. Rim is how broad its edge is turned in; relief tells how far a place is raised, from where it lies in metres and how far it is from the edge; flange is how broad a step runs round the edge;
    bolts are places and a radius, grooves lines with their width and depth, and extras are fine forms that are only seen in the picture."""
    rim: float = 0.009
    relief: object = None
    flange: float = 0.0
    bolts: tuple = ()
    grooves: tuple = ()
    extras: tuple = ()
    paint: object = None

    def rise(self, u, v, edge):
        """How far each place stands out from the plain sheet."""
        rise = np.zeros(u.shape)
        if self.flange:
            rise += 0.0016 * ease(edge, self.flange, self.flange + 0.0028) - 0.0012 * ease(edge, 0.0030, 0.0)
        if self.relief is not None:
            rise += self.relief(u, v, edge)
        for line, wide, deep in self.grooves:
            rise -= deep * ease(to_line(u, v, line), wide * 0.5 + 0.0012, wide * 0.5 - 0.0006)
        return rise


def ways_told(g, closed, out):
    """The ways out from a sheet: out says which side that is, for each point or for all; without it, it is away from the middle."""
    n = ways_out(g, closed)
    if out is None:
        way = g - g.reshape(-1, 3).mean(0)
    else:
        out = np.asarray(out, float)
        way = np.broadcast_to(out if out.ndim == 1 or out.shape == g.shape else out.mean((0, 1)), g.shape)
    return n if (n * way).sum() > 0 else -n


def pressed(what, low, w, fine=None, closed=False, out=None, **look):
    """
    A pressed part from rows of points: what is its name, its slot and its stuff. Fine is the same with more points; without it the coarse one's planes are folded. Out says which way is out, and the rest is what Look tells of.
    """
    look = Look(**look)
    g, h = low, folded(low, closed=closed) if fine is None else fine
    n, hn = ways_told(g, closed, out), ways_told(h, closed, out)
    u, v = told_in_metres(h, closed)
    lu, lv = told_in_metres(g, closed)
    edge = np.minimum(v, v[-1:] - v) if closed else to_line(u, v, np.stack([lu, lv], -1).reshape(-1, 2)[np.r_[border(g), 0]])
    h = h + hn * look.rise(u, v, edge)[..., None]
    p, f, _ = lipped(h, hn, look.rim, closed)
    f[0], _ = turned_out(h.reshape(-1, 3), f[0], None, slice(None), hn.reshape(-1, 3))
    fine_forms = [(p, np.concatenate(f))]
    for bu, bv, r in look.bolts:
        k = np.unravel_index(((u - bu) ** 2 + (v - bv) ** 2).argmin(), u.shape)
        fine_forms.append(disc(h[k], hn[k], r, 0.0028))
    p, f, uv = laid_out(g, n, (lu, lv), look.rim, closed)
    q = Piece(*what, p, f, weights_at(w, p), uv, high=together(fine_forms + list(look.extras)), paint=look.paint, atlas=uv)
    q.reach, q.matters, q.hold = 0.006, 1.2, w if callable(w) else None
    line = None if closed else np.stack([lu, lv], -1).reshape(-1, 2)[np.r_[border(g), 0]]
    q.told = dict(wide=float(np.ptp(lu)), long=float(lv.max()), line=line, bolts=look.bolts)
    return q


def weights_at(w, p):
    """The weights of points, told for each place or once for all."""
    return w(p) if callable(w) else np.repeat(np.asarray(w, float)[None], len(p), 0)


def laid_out(g, n, places, rim, closed):
    """The coarse form with its edge turned in, and where its corners lie in the picture: the sheet as it is, and each edge a strip for itself under it."""
    lu, lv = places
    p, f, edges = lipped(g, n, rim, closed)
    k = g.shape[1]
    girth = lu[0, -1] + np.linalg.norm(g[:, 0] - g[:, -1], axis=1).mean()
    at = np.stack([lu, lv], -1).reshape(-1, 2)
    uv = [at[f[0]]]
    if closed:
        j = f[0] % k
        round_ = (j.max(1) - j.min(1) > k // 2)[:, None] & (j == 0)
        uv[0] = np.stack([np.where(round_, girth, uv[0][..., 0]), uv[0][..., 1]], -1)
    f[0], uv[0] = turned_out(g.reshape(-1, 3), f[0], uv[0], slice(None), n.reshape(-1, 3))
    top = lv.max() + 0.012
    for (ring, first), side in zip(edges, f[1:]):
        uv.append(strip(g.reshape(-1, 3), ring, first, side, (top, rim)))
        top += rim + 0.006
    return p, np.concatenate(f), np.concatenate(uv)


def strip(points_, ring, first, side, where):
    """An edge that is turned in, laid out straight: along the edge, and across it from top so far as the rim is broad."""
    top, rim = where
    q = points_[np.r_[ring, ring[0]]]
    along = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]
    place = {int(a): i for i, a in enumerate(ring)}
    outer = len(points_)
    c = np.zeros((*side.shape, 2))
    for t, tri in enumerate(side):
        i = [place[int(a)] if a < outer else int(a) - first for a in tri]
        last = max(i) - min(i) > len(ring) // 2
        c[t, :, 0] = [along[len(ring)] if last and x == 0 else along[x] for x in i]
        c[t, :, 1] = [top + (0 if a < outer else rim) for a in tri]
    return c


def bevelled(p, f, width, turns=2):
    """A coarse form with its edges rounded."""
    me = bpy.data.meshes.new("b")
    me.from_pydata(p.tolist(), [], f.tolist())
    o = bpy.data.objects.new("b", me)
    bpy.context.scene.collection.objects.link(o)
    m = o.modifiers.new("w", "WELD")
    m.merge_threshold = 1e-5
    m = o.modifiers.new("b", "BEVEL")
    m.width, m.segments, m.limit_method, m.angle_limit = width, turns, "ANGLE", math.radians(20)
    fine = bmesh.new()
    fine.from_object(o, bpy.context.evaluated_depsgraph_get())
    # How it is bent is told at its points: a broad face without any of its own would be a ridge all over.
    for _ in range(8):
        long = [k for k in fine.edges if k.calc_length() > 2 * STEP]
        if not long:
            break
        bmesh.ops.subdivide_edges(fine, edges=long, cuts=1)
        bmesh.ops.triangulate(fine, faces=fine.faces)
    fine.to_mesh(me)
    fine.free()
    got = points(me), triangles(me)
    bpy.data.objects.remove(o)
    bpy.data.meshes.remove(me)
    return got


def flat_faces(p, f):
    """Where the corners of a form of flat faces lie in the picture: each face for itself, side by side."""
    n = unit(np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]]))
    of = np.full(len(f), -1)
    kinds = []
    for i, a in enumerate(n):
        k = next((j for j, b in enumerate(kinds) if a @ b > 0.9995), None)
        if k is None:
            kinds.append(a)
            k = len(kinds) - 1
        of[i] = k
    uv, at = np.zeros((len(f), 3, 2)), 0.0
    for k, a in enumerate(kinds):
        side = unit(np.cross(V(0, 0, 1) if abs(a[2]) < 0.9 else V(0, 1, 0), a))
        up = np.cross(a, side)
        q = p[f[of == k]]
        c = np.stack([q @ side, q @ up], -1)
        c -= c.min((0, 1))
        uv[of == k] = c + V(at, 0)
        at += c[..., 0].max() + 0.004
    return uv


def outline_of(x, y, cut):
    """The corners of a box's face, with each of them cut if that is asked for."""
    if cut:
        return V(x, y - cut, x, cut - y, x - cut, -y, cut - x, -y, -x, cut - y, -x, y - cut, cut - x, y, x - cut, y).reshape(8, 2)
    return V(x, y, x, -y, -x, -y, -x, y).reshape(4, 2)


@dataclass
class Box:
    """How a box is finished: how broad its front is broken off, how small its front is against its back, and how far its corners are cut and rounded. It has no back unless that is asked for."""
    chamfer: float = 0.004
    taper: tuple = (1.0, 1.0)
    extras: tuple = ()
    paint: object = None
    back: bool = False
    round_: float = 0.0014
    cut: float = 0.0


def case(what, size, at, out, w, up=(0, 0, 1), **box):
    """A box of sheet or cast stuff: across, along and out. What is its name, its slot and its stuff, and the rest is what Box tells of."""
    box = Box(**box)
    at, out = np.asarray(at, float), unit(np.asarray(out, float))
    up = np.asarray(up, float)
    up = unit(up - (up @ out) * out)
    axes = np.array([np.cross(up, out), up, out])
    x, y, z = np.asarray(size, float) / 2
    a, b = box.taper
    corner = outline_of(x, y, box.cut)
    n = len(corner)
    inner = V((x * a - box.chamfer) / x, (y * b - box.chamfer) / y)
    q = np.concatenate([np.column_stack([corner * k, np.full(n, far)]) for k, far in ((V(1, 1), -z), (V(a, b), z - box.chamfer), (inner, z))])
    j = np.arange(n)
    k = (j + 1) % n
    f = [np.concatenate([np.stack([i + j, i + k, i + n + k], 1), np.stack([i + j, i + n + k, i + n + j], 1)]) for i in (0, n)] + [np.stack([np.full(n - 2, 2 * n), 2 * n + j[1:-1], 2 * n + j[2:]], 1)]
    if box.back:
        f.append(np.stack([np.full(n - 2, 0), j[2:], j[1:-1]], 1))
    p = at + q @ axes
    f, _ = turned_out(p, np.concatenate(f), None, slice(2 * n, 3 * n), out)
    uv = flat_faces(p, f)
    extras = [e(at, axes) if callable(e) else e for e in box.extras]
    piece = Piece(*what, p, f, weights_at(w, p), uv, high=together([bevelled(p, f, box.round_), *extras]), paint=box.paint, atlas=uv)
    # What is fastened on it stands farther out than its own face, and the picture is to be read from there.
    stands = max(((e - at) @ axes[2]).max() for e, _ in extras) - z if extras else 0
    piece.told, piece.matters, piece.reach = (at, axes, np.asarray(size, float)), 1.4, max(0.005, stands + 0.002)
    return piece


def block(size, where, round_=0.0010, depth=0.0):
    """A small box on a case, only in the fine form: its size, and where on the case its middle is."""
    def made(at, axes):
        x, y, z = np.asarray(size, float) / 2
        q = np.array([(i * x, j * y, k * z) for k in (-1, 1) for j in (-1, 1) for i in (-1, 1)]) + np.asarray(where, float)
        f = np.array([(0, 2, 3), (0, 3, 1), (4, 5, 7), (4, 7, 6), (0, 1, 5), (0, 5, 4), (2, 6, 7), (2, 7, 3), (0, 4, 6), (0, 6, 2), (1, 3, 7), (1, 7, 5)])
        return bevelled(at + q @ axes, f if np.linalg.det(axes) > 0 else f[:, ::-1], round_)
    return made


def knob(radius, high, where, sides=16, slot=False):
    """Something round on a case, only in the fine form."""
    return lambda at, axes: disc(at + np.asarray(where, float) @ axes, axes[2], radius, high, sides, slot)


def turned(what, profile, at, axis, w, sides=(10, 40), soft=3, **look):
    """What is made on a lathe: how far out it is at each height along its axis, from one end to the other. What is its name, its slot and its stuff, and the rest is what Look tells of."""
    axis = unit(np.asarray(axis, float))
    a = unit(np.cross(axis, V(0, 0, 1) if abs(axis[2]) < 0.95 else V(1, 0, 0)))
    b = np.cross(axis, a)

    def rows(q, n):
        t = np.linspace(0, 2 * np.pi, n, endpoint=False)
        ring = np.cos(t)[:, None] * a + np.sin(t)[:, None] * b
        return np.array([np.asarray(at, float) + ring * r + axis * z for z, r in q])
    fine = []
    for (z0, r0), (z1, r1) in zip(profile, profile[1:]):
        k = max(int(np.hypot(z1 - z0, r1 - r0) / 0.0016), 1)
        fine += [(z0 + (z1 - z0) * i / k, r0 + (r1 - r0) * i / k) for i in range(k)]
    fine = np.array(fine + [profile[-1]])
    for _ in range(soft):
        fine[1:-1] = 0.25 * fine[:-2] + 0.5 * fine[1:-1] + 0.25 * fine[2:]
    low, high = rows(profile, sides[0]), rows(fine, sides[1])
    middle = lambda g: g - (np.asarray(at, float) + axis * np.mean([z for z, _ in profile]))
    if (ways_out(low, True) * middle(low)).sum() * (ways_out(high, True) * middle(high)).sum() < 0:
        high = high[:, ::-1]
    return pressed(what, low, w, fine=high, closed=True, rim=0.0, **look)


def band(path, normal, width, thick, what, w):
    """A strap with few triangles; what is its name, its slot and its stuff: four points across it. The soft line it follows, its round edges and the stitches along them are in the picture."""
    path, normal = np.asarray(path, float), np.asarray(normal, float)

    def rows(p, n, across):
        along = unit(np.gradient(p, axis=0))
        side = unit(np.cross(along, unit(n)))
        up = np.cross(side, along)
        return np.stack([p + side * x + up * z for x, z in across], 1), up
    h = width / 2
    low, up = rows(path, normal, [(-h, -0.0005), (-h + 0.0004, thick), (h - 0.0004, thick), (h, -0.0005)])
    count = max(int(np.linalg.norm(np.diff(path, axis=0), axis=1).sum() / 0.0022), len(path))
    x = np.linspace(-h, h, 29)
    z = thick * np.minimum(1, ((h - np.abs(x)) / 0.0016 + 0.02)) ** 0.5
    fine, _ = rows(spline(path, count), spline(normal, count), np.column_stack([x, z]))
    return pressed(what, low, w, fine=fine, rim=0.0, out=np.repeat(up[:, None], 4, 1),
                   relief=lambda u, v, e: -0.0007 * np.exp(-((h - np.abs(u) - 0.0040) / 0.0008) ** 2) * (0.5 + 0.5 * np.sin(v / 0.0050 * 2 * np.pi)) - 0.0003 * (np.sin(u / 0.0032 * 2 * np.pi) * ease(np.abs(u), h - 0.005, h - 0.007)))


def hose(what, path, radius, w, sides=(6, 14), spans=12, rib=0.0055):
    """A ribbed hose along a line; what is its name, its slot and its stuff: its coarse form is a bar with few bends, and its rings are in the picture."""
    path = np.asarray(path, float)
    far = np.r_[0, np.cumsum(np.linalg.norm(np.diff(path, axis=0), axis=1))]
    at = lambda t: np.stack([np.interp(t, far, path[:, i]) for i in range(3)], 1)
    q = tube(at(np.linspace(0, far[-1], spans + 1)), radius, sides[0], *what, w, caps=False)
    t = np.linspace(0, far[-1], int(far[-1] / rib * 4) + 2)
    r = radius * (1 + 0.10 * np.sin(t / rib * 2 * np.pi))
    h = tube(at(t), r, sides[1], *what, np.zeros(1), caps=False)
    q.high, q.reach, q.matters, q.hold = (h.p, h.f), 0.004, 1.0, w if callable(w) else None
    return q
