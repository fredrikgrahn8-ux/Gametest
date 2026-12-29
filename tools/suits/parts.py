"""The parts of a suit that are given their form directly: bands, sheets, straps, boxes and rolls laid on what is under them. Each comes back as a Piece."""
from kit import *  # noqa: F401,F403


class Piece:
    """One part: its form in the bind pose, its bones, what it is made of, and how its surface is told in metres."""

    def __init__(self, name, slot, stuff, p, f, w, uv=None, high=None, paint=None, count=None, two_sided=False, atlas=None, flap=None):
        self.name, self.slot, self.stuff, self.p, self.f, self.w = name, slot, stuff, np.asarray(p, float), np.asarray(f, int), w
        self.uv = uv                    # metres across and along the cloth, a pair for each corner of each triangle
        self.high = high                # the fine form that its folds are read from: points and triangles
        self.paint, self.count, self.two_sided = paint, count, two_sided
        self.atlas = atlas              # where it lies in the picture, when that is given by its own metres
        self.flap = np.zeros(len(self.p)) if flap is None else flap      # how freely each point moves in the wind
        self.keys = {}
        self.told = None                # the measures that its paint needs
        self.carry = {}                 # what its points tell the paint
        self.tint = 1.0                 # how light it is, beside others of the same stuff
        self.without = ()               # slots whose parts do not darken it
        self.matters = 1.0              # how large it lies in the picture, to its size
        self.coarse = None              # its own coarse form, when it is not to be thinned: points, triangles, and where each corner lies in the picture and on the cloth
        self.reach = 0.012              # how far the coarse form may be from the fine one
        self.uncut = None               # where two panels meet and are not cut apart
        self.hold = None                # what tells the bones of any place on it, when that is known: the fine form asks it too

    @staticmethod
    def panels(p, f):
        """Which panel of the cloth each triangle is in; between two of them it is cut when it is laid flat."""
        return np.zeros(len(f), int)

    @staticmethod
    def cloth(p, f):
        """Where each corner lies on the weave, in metres: seen from the side that the triangle faces most."""
        n = np.abs(np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]]))
        q = p[f]
        k = n.argmax(1)
        return np.stack([np.where((k == 0)[:, None], q[..., 1], q[..., 0]), np.where((k == 2)[:, None], q[..., 1], q[..., 2])], -1)


def sheet(rings, closed, name, slot, stuff, w, paint=None, count=None, v0=0.0, turn=False, two_sided=False, flap=None):
    """A piece from rows of points (m rows of n), round if closed. Across is measured on the row in the middle, along down the rows."""
    r = np.asarray(rings, float)
    m, n = r.shape[:2]
    f = grid(n, m, closed)
    if turn:
        f = f[:, ::-1]
    across = np.linalg.norm(np.diff(np.concatenate([r, r[:, :1]], 1), axis=1), axis=2)
    girth = np.cumsum(np.concatenate([np.zeros((m, 1)), across], 1), 1)
    girth = np.repeat(np.median(girth, 0)[None], m, 0)
    down = v0 + np.cumsum(np.r_[0, np.linalg.norm(np.diff(r, axis=0), axis=2).mean(1)])
    p = r.reshape(-1, 3)
    j = f % n
    if closed:
        # Where the round closes, the last corner is a whole girth on.
        wrap = (j.max(1) - j.min(1) > n // 2)[:, None] & (j == 0)
        j = np.where(wrap, n, j)
    uv = np.stack([girth[0][j], down[f // n]], -1)
    weights = w(p) if callable(w) else np.repeat(np.asarray(w, float)[None], len(p), 0)
    return Piece(name, slot, stuff, p, f, weights, uv, paint=paint, count=count, atlas=uv, two_sided=two_sided, flap=None if flap is None else np.asarray(flap).reshape(-1))


def coarser(q, across, rows, columns):
    """Of a sheet with so many points across, closed all round, the form that only some of its rows and columns make: its edges stay where they are, which they do not when it is thinned."""
    col, row = q.f % across, q.f // across
    u, v = np.zeros(across + 1), np.zeros(len(q.p) // across)
    wrapped = (col == 0) & (q.uv[..., 0] > 1e-9)
    u[col[~wrapped]], u[across], v[row] = q.uv[~wrapped][:, 0], q.uv[..., 0].max(), q.uv[..., 1]
    n = len(columns)
    p = q.p.reshape(-1, across, 3)[rows][:, columns].reshape(-1, 3)
    f = grid(n, len(rows), True)
    j = f % n
    j = np.where((j.max(1) - j.min(1) > n // 2)[:, None] & (j == 0), n, j)
    uv = np.stack([u[np.r_[columns, across]][j], v[rows][f // n]], -1)
    # The same side out as it has.
    if np.sign((normals_of(p, f) * (p - p.mean(0))).sum()) != np.sign((normals_of(q.p, q.f) * (q.p - q.p.mean(0))).sum()):
        f, uv = f[:, ::-1], uv[:, ::-1]
    return p, f, uv, uv.copy()


def joined(name, pieces):
    """Several pieces of the same slot as one."""
    first = pieces[0]
    at = np.cumsum([0] + [len(q.p) for q in pieces])
    out = Piece(name, first.slot, first.stuff, np.concatenate([q.p for q in pieces]), np.concatenate([q.f + a for q, a in zip(pieces, at)]), np.concatenate([q.w for q in pieces]),
                np.concatenate([q.uv for q in pieces]))
    return out


def ribbon(path, normal, width, thick, name, slot, stuff, w, paint=None, count=None, edge=0.0015):
    """A strap: a flat band along a path, with edges of its own thickness. The rows go across it, so that along is the strap's length."""
    path, normal = np.asarray(path, float), unit(np.asarray(normal, float))
    along = unit(np.gradient(path, axis=0))
    side = unit(np.cross(along, normal))
    up = np.cross(side, along)
    h = width / 2
    profile = [(-h, 0), (-h, thick - edge), (-h + edge, thick), (h - edge, thick), (h, thick - edge), (h, 0)]
    rings = np.stack([path + side * x + up * z for x, z in profile], 1)
    q = sheet(rings, False, name, slot, stuff, w, paint, count)
    n = normals_of(q.p, q.f)
    if (n * np.repeat(up, len(profile), 0)).sum() < 0:
        q.f = q.f[:, ::-1]
        q.uv, q.atlas = q.uv[:, ::-1], q.uv[:, ::-1]
    return q


def spline(points_, count):
    """A soft line through points."""
    q = np.asarray(points_, float)
    t = np.linspace(0, len(q) - 1, count)
    i = np.clip(t.astype(int), 0, len(q) - 2)
    u = (t - i)[:, None]
    g = lambda k: q[np.clip(k, 0, len(q) - 1)]
    a, b, c, d = g(i - 1), g(i), g(i + 1), g(i + 2)
    return 0.5 * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * u ** 2 + (3 * b - a - 3 * c + d) * u ** 3)


def laid(path, tree_, out, gap, even=10, near=None):
    """A path brought onto what lies under it, and the way out there. Out is roughly which way that is."""
    on, no = [], []
    for q, d in zip(path, unit(np.asarray(out, float))):
        hit = tree_.ray_cast(Vector(q + d * 0.12), Vector(-d), 0.30)
        if hit[0] is None:
            hit = tree_.find_nearest(Vector(q))
        on.append(hit[0][:])
        n = np.array(hit[1])
        no.append(n if n @ d > 0 else -n)
    on, no = np.array(on), np.array(no)
    for _ in range(even):
        no[1:-1] = unit(no[:-2] + 2 * no[1:-1] + no[2:])
        moved = on.copy()
        moved[1:-1] = (on[:-2] + 2 * on[1:-1] + on[2:]) / 4
        # It is drawn tight, and goes over a hollow and not into it.
        on = np.where(((moved - on) * no).sum(1)[:, None] > 0, moved, on + 0.35 * (moved - on))
    return on + no * gap, no


def rounded(size, cells, power, name, slot, stuff, w, at, axes, paint=None, count=None, bulge=0.0, shape=None):
    """A soft box: a cube of cells made round, stretched to its size, and stood on three axes (across, along, out)."""
    parts_, uv = [], []
    faces = []
    first = 0
    a, b, c = cells
    sides = [(0, 1, 2, 1, a, b), (0, 1, 2, -1, a, b), (0, 2, 1, 1, a, c), (0, 2, 1, -1, a, c), (1, 2, 0, 1, b, c), (1, 2, 0, -1, b, c)]
    offset = 0.0
    for i, j, k, s, m, n in sides:
        u, v = np.meshgrid(np.linspace(-1, 1, m + 1), np.linspace(-1, 1, n + 1), indexing="ij")
        q = np.zeros((m + 1, n + 1, 3))
        q[..., i], q[..., j], q[..., k] = u, v, s
        r = (np.abs(q) ** power).sum(-1, keepdims=True) ** (1 / power)
        q = q / r
        parts_.append(q.reshape(-1, 3))
        I, J = np.meshgrid(np.arange(m), np.arange(n), indexing="ij")
        o = (I * (n + 1) + J).reshape(-1)
        f = np.concatenate([np.stack([o, o + n + 1, o + n + 2], 1), np.stack([o, o + n + 2, o + 1], 1)])
        d = (np.cross(np.eye(3)[i], np.eye(3)[j]) @ np.eye(3)[k]) * s
        f = f if d > 0 else f[:, ::-1]
        faces.append(f + first)
        half = np.array([size[i], size[j]]) / 2
        g = np.stack([u.reshape(-1) * half[0] + offset + half[0], v.reshape(-1) * half[1] + half[1]], 1)
        uv.append(g[f])
        offset += size[i] + 0.01
        first += len(parts_[-1])
    q = np.concatenate(parts_)
    if shape is not None:
        q = shape(q)
    q = q * np.array(size) / 2
    if bulge:
        q[:, 2] += bulge * (1 - (2 * q[:, 0] / size[0]) ** 2) * (1 - (2 * q[:, 1] / size[1]) ** 2) * np.sign(q[:, 2])
    p = np.asarray(at) + q @ np.asarray(axes, float)
    weights = w(p) if callable(w) else np.repeat(np.asarray(w, float)[None], len(p), 0)
    if np.linalg.det(np.asarray(axes, float)) < 0:
        faces = [f[:, ::-1] for f in faces]
        uv = [g[:, ::-1] for g in uv]
    U = np.concatenate(uv)
    return Piece(name, slot, stuff, p, np.concatenate(faces), weights, U, paint=paint, count=count, atlas=U)


def tube(path, radius, n, name, slot, stuff, w, paint=None, caps=True, ref=(0, 0, 1), squash=1.0):
    """A round bar along a path."""
    path = np.asarray(path, float)
    d = unit(np.gradient(path, axis=0))
    ref = np.asarray(ref, float)
    a = unit(np.cross(d, ref))
    b = np.cross(d, a)
    t = np.linspace(0, 2 * np.pi, n, endpoint=False)
    r = np.broadcast_to(np.asarray(radius, float), (len(path),))
    rings = path[:, None] + (np.cos(t)[None, :, None] * a[:, None] + np.sin(t)[None, :, None] * b[:, None] * squash) * r[:, None, None]
    if caps:
        rings = np.concatenate([np.repeat(path[:1, None], n, 1) + 0.02 * (rings[:1] - path[:1, None]), rings, np.repeat(path[-1:, None], n, 1) + 0.02 * (rings[-1:] - path[-1:, None])])
    q = sheet(rings, True, name, slot, stuff, w, paint)
    c = rings.mean(1)
    if (normals_of(q.p, q.f) * (rings - c[:, None]).reshape(-1, 3)).sum() < 0:
        q.f, q.uv = q.f[:, ::-1], q.uv[:, ::-1]
        q.atlas = q.uv
    return q
