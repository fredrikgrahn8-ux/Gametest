"""What every suit is made with: the person it is cut for, cloth that is hung on the person and moved into a pose, and the way back from there to the form that a skeleton bends.

All forms are kept as the person stands in the .blend's bind pose (arms half down), in metres, x to the person's left, y backward and z up.
"""
import bpy, bmesh, math, os, time
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree

C = np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float)     # from Godot's directions to Blender's


def V(*a):
    return np.array(a, float)


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def ease(x, a, b):
    """0 before a, 1 after b, and soft between."""
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def points(me, what="co"):
    seq = me.vertices
    a = np.empty(len(seq) * 3, np.float32)
    seq.foreach_get(what, a)
    return a.reshape(-1, 3).astype(float)


def triangles(me):
    me.calc_loop_triangles()
    t = np.empty(len(me.loop_triangles) * 3, np.int32)
    me.loop_triangles.foreach_get("vertices", t)
    return t.reshape(-1, 3)


def edges_of(f):
    e = np.sort(np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]), 1)
    return np.unique(e, axis=0)


def drawn(x, e, times, pull=0.5, hold=None):
    """Every point drawn toward the middle of those that it has an edge to."""
    n = len(x)
    count = np.maximum(np.bincount(e.ravel(), minlength=n), 1)[:, None]
    for _ in range(times):
        s = np.stack([np.bincount(e[:, 0], x[e[:, 1], k], n) + np.bincount(e[:, 1], x[e[:, 0], k], n) for k in range(x.shape[1])], 1)
        y = x + pull * (s / count - x)
        x = y if hold is None else hold(x, y)
    return x


def normals_of(p, f):
    n = np.cross(p[f[:, 1]] - p[f[:, 0]], p[f[:, 2]] - p[f[:, 0]])
    out = np.stack([np.bincount(f.ravel(), np.repeat(n[:, k], 3), len(p)) for k in range(3)], 1)
    return unit(out)


def rims(f):
    """The points on an open edge."""
    e = np.sort(np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]), 1)
    u, c = np.unique(e, axis=0, return_counts=True)
    return np.unique(u[c == 1])


class Person:
    """The person of a .blend from tools/person, with the undersuit that everything is hung on."""

    def __init__(self, blend, poses, bone_map):
        bpy.ops.wm.open_mainfile(filepath=blend)
        self.who = os.path.splitext(os.path.basename(blend))[0]
        self.arm = bpy.data.objects["Armature"]
        self.poses, self.bone_map = poses, bone_map
        self.names = [b.name for b in self.arm.data.bones]
        self.at = {n: i for i, n in enumerate(self.names)}
        self.parent = {b.name: b.parent.name if b.parent else None for b in self.arm.data.bones}
        self.bind = np.array([np.array(b.matrix_local) for b in self.arm.data.bones])
        self.rest = np.array([np.array(self.arm.pose.bones[n].matrix) for n in self.names])
        self.J = {n: self.bind[i][:3, 3] for i, n in enumerate(self.names)}
        self.under = self.form("UndersuitHigh")
        self.hands, self.head = self.form("HandsHigh"), self.form("HeadHigh")

    def form(self, name):
        """Points, triangles, normals and weights of one of its forms, in the bind pose."""
        o = bpy.data.objects[name]
        p, f = points(o.data), triangles(o.data)
        w = np.zeros((len(p), len(self.names)))
        named = {g.index: self.at[g.name] for g in o.vertex_groups if g.name in self.at}
        for v in o.data.vertices:
            for g in v.groups:
                if g.group in named:
                    w[v.index, named[g.group]] = g.weight
        w /= np.maximum(w.sum(1, keepdims=True), 1e-9)
        return dict(p=p, f=f, n=normals_of(p, f), w=w)

    def moves(self, pose=None):
        """How each bone has gone from the bind pose to a pose; without one, to the rest pose of the nodes."""
        inv = np.linalg.inv(self.bind)
        if pose is None:
            return self.rest @ inv
        if isinstance(pose, dict):
            return self.turned(pose)
        c4 = np.eye(4)
        c4[:3, :3] = C
        there = {}
        for line in open(os.path.join(self.poses, f"{self.who}-{pose}.pose")):
            name, a, b = line.split()
            r, q = (np.vstack([np.array([float(x) for x in t.split(",")]).reshape(3, 4), [0, 0, 0, 1]]) for t in (a, b))
            there[self.bone_map.get(name, name)] = c4 @ q @ np.linalg.inv(r) @ np.linalg.inv(c4)
        d = np.array([there.get(n, np.eye(4)) for n in self.names])
        return d @ self.rest @ inv

    def turned(self, turns):
        """A pose of its own: from the bind pose, bones turned about their joints by so many degrees about an axis of the body; what hangs on them follows."""
        m = {}
        for n in self.names:
            up = m[self.parent[n]] if self.parent[n] else np.eye(4)
            t = np.eye(4)
            for axis, deg in turns.get(n, []):
                r = np.eye(4)
                r[:3, :3] = np.array(Matrix.Rotation(math.radians(deg), 3, Vector(axis)))
                a, b = np.eye(4), np.eye(4)
                a[:3, 3], b[:3, 3] = self.J[n], -self.J[n]
                t = a @ r @ b @ t
            m[n] = up @ t
        return np.array([m[n] for n in self.names])

    @staticmethod
    def lbs(p, w, m, back=False):
        """Points carried by the bones; or from there back to the bind pose."""
        t = np.einsum("vb,bij->vij", w, m)
        if back:
            t = np.linalg.inv(t)
        return np.einsum("vij,vj->vi", t, np.c_[p, np.ones(len(p))])[:, :3]

    def share(self, w, *names):
        return w[:, [self.at[n] for n in names]].sum(1)

    def limb(self, p, chain):
        """How far along a chain of joints each point is, how far from it, and which way out."""
        best, far, out = np.full(len(p), 9e9), np.zeros(len(p)), np.zeros((len(p), 3))
        gone = 0.0
        for i, (a, b) in enumerate(zip(chain, chain[1:])):
            d = b - a
            long = np.linalg.norm(d)
            t = np.clip(((p - a) @ d) / long ** 2, -9 if i == 0 else 0, 9 if i == len(chain) - 2 else 1)
            away = p - a - t[:, None] * d
            r = np.linalg.norm(away, axis=1)
            k = r < best
            best[k], far[k], out[k] = r[k], gone + t[k] * long, away[k] / np.maximum(r[k], 1e-9)[:, None]
            gone += long
        return far, best, out

    # ---- cloth
    def hang(self, name, p, f, w, pins, pose, ease_out=0.004, more=0.0, bending=1.5, mass=0.4, frames=70, arrive=40, still=False, extra=None, quality=6, self_meet=False, lower=None):
        """
        Cloth on the undersuit, taken with it from the bind pose to a pose, and left to come to rest there. What comes back is where its points are in that pose. With
        <c>still</c> the cloth begins in the pose, where it has been laid; with <c>lower</c> it is let down so far from there.
        """
        began = time.time()
        m = self.moves(pose)
        sc = bpy.context.scene
        made = []

        def shown(nm, q, tri):
            me = bpy.data.meshes.new(nm)
            me.from_pydata(q.tolist(), [], tri.tolist())
            o = bpy.data.objects.new(nm, me)
            sc.collection.objects.link(o)
            made.append(o)
            return o
        body = shown("body", self.under["p"], self.under["f"][::1])
        cloth = shown(name, p, f)
        bodies = [(body, self.under["p"], self.under["w"], ease_out)]
        for q, tri, wt, thick in extra or []:
            bodies.append((shown("other", q, tri), q, wt, thick))
        # The way there is kept as shape keys, so that no skeleton is needed.
        steps = np.linspace(0, 1, 9)
        eased = steps * steps * (3 - 2 * steps)

        def way(o, q, wt):
            o.shape_key_add(name="Basis")
            goals = [self.lbs(q, wt, self.between(m, t)) if t < 1 else self.lbs(q, wt, m) for t in eased]
            if still:
                goals = [goals[-1]]
            for i, g in enumerate(goals):
                k = o.shape_key_add(name=f"k{i}")
                k.data.foreach_set("co", g.astype(np.float32).ravel())
                if still:
                    k.value = 1
                    continue
                here, step = 6 + arrive * i / (len(goals) - 1), arrive / (len(goals) - 1)
                for fr, v in ((here - step, 0), (here, 1), (here + step, 0 if i < len(goals) - 1 else 1)):
                    k.value = v
                    k.keyframe_insert("value", frame=fr)
        for o, q, wt, thick in bodies:
            way(o, q, wt)
            o.modifiers.new("c", "COLLISION")
            o.collision.thickness_outer, o.collision.cloth_friction, o.collision.damping = thick, 12, 0.6
        for a in bpy.data.actions:
            for fc in curves_of(a):
                for kp in fc.keyframe_points:
                    kp.interpolation = "LINEAR"
        if not still:
            way(cloth, p, w)
            for a in bpy.data.actions:
                for fc in curves_of(a):
                    for kp in fc.keyframe_points:
                        kp.interpolation = "LINEAR"
        if lower:
            cloth.shape_key_add(name="Basis")
            k = cloth.shape_key_add(name="down")
            k.data.foreach_set("co", (p - V(0, 0, lower)).astype(np.float32).ravel())
            for fr, v in ((1, 0), (30, 1)):
                k.value = v
                k.keyframe_insert("value", frame=fr)
        g = cloth.vertex_groups.new(name="pin")
        for v in np.nonzero(pins > 0.004)[0]:
            g.add([int(v)], float(pins[v]), "REPLACE")
        c = cloth.modifiers.new("Cloth", "CLOTH")
        s = c.settings
        s.quality, s.mass, s.air_damping = quality, mass, 2.0
        s.tension_stiffness, s.compression_stiffness, s.shear_stiffness, s.bending_stiffness = 40, 12, 8, bending
        s.tension_damping = s.compression_damping = s.shear_damping = 8
        s.bending_damping = 0.6
        s.vertex_group_mass, s.shrink_min = "pin", -more
        k = c.collision_settings
        k.collision_quality, k.distance_min, k.friction = 3, 0.002, 6
        k.use_self_collision, k.self_distance_min = self_meet, 0.003
        c.point_cache.frame_start, c.point_cache.frame_end = 1, frames
        sc.frame_start, sc.frame_end = 1, frames
        for fr in range(1, frames + 1):
            sc.frame_set(fr)
        e = cloth.evaluated_get(bpy.context.evaluated_depsgraph_get())
        got = points(e.to_mesh())
        e.to_mesh_clear()
        for o in made:
            me = o.data
            bpy.data.objects.remove(o)
            bpy.data.meshes.remove(me)
        for a in list(bpy.data.actions):
            bpy.data.actions.remove(a)
        print("SUIT hung", name, len(f), "triangles in", pose if isinstance(pose, str) else "a pose", round(time.time() - began), "s", flush=True)
        return got

    def between(self, m, t):
        """The bones part of the way from the bind pose: each turned and moved on its own from its parent."""
        if t <= 0:
            return np.repeat(np.eye(4)[None], len(self.names), 0)
        world = m @ self.bind
        out = np.zeros_like(world)
        for i, n in enumerate(self.names):
            q = self.parent[n]
            if q is None:
                a, b, up = self.bind[i], world[i], np.eye(4)
            else:
                j = self.at[q]
                a, b, up = np.linalg.inv(self.bind[j]) @ self.bind[i], np.linalg.inv(world[j]) @ world[i], out[j]
            ma, mb = Matrix(a), Matrix(b)
            qa, qb = ma.to_quaternion(), mb.to_quaternion()
            r = np.eye(4)
            r[:3, :3] = np.array(qa.slerp(qb, t).to_matrix())
            r[:3, 3] = np.array(ma.to_translation().lerp(mb.to_translation(), t))
            out[i] = up @ r
        return out @ np.linalg.inv(self.bind)


def curves_of(action):
    """An action's curves, in whatever layer they are."""
    if hasattr(action, "fcurves"):
        return list(action.fcurves)
    return [fc for layer in action.layers for strip in layer.strips for bag in strip.channelbags for fc in bag.fcurves]


def part_of(form, keep):
    """The triangles whose three points are all kept, with the points that are left; and which those were."""
    f = form["f"][keep[form["f"]].all(1)]
    used = np.unique(f)
    new = np.full(len(form["p"]), -1)
    new[used] = np.arange(len(used))
    return {k: form[k][used] for k in ("p", "n", "w")} | {"f": new[f], "of": used}


def largest(form):
    """Only the piece that has the most triangles."""
    n = len(form["p"])
    root = np.arange(n)
    e = edges_of(form["f"])
    while True:
        low = np.minimum(root[e[:, 0]], root[e[:, 1]])
        new = root.copy()
        np.minimum.at(new, e[:, 0], low)
        np.minimum.at(new, e[:, 1], low)
        new = new[new]
        if (new == root).all():
            break
        root = new
    best = np.bincount(root).argmax()
    return part_of(form, root == best)


def bone_map(import_file):
    """Godot's names of the bones, from the import settings of a body, to those of the .blend."""
    import re
    found = dict(re.findall(r'"bone_map/(\w+)":&"(\w+)"', open(import_file).read()))
    return {k: v for k, v in found.items() if v}


def tree(p, f):
    return BVHTree.FromPolygons(p.tolist(), f.tolist())


def carried(p, source, fine=True):
    """The weights that points have from a form near them."""
    t = tree(source["p"], source["f"])
    out = np.zeros((len(p), source["w"].shape[1]))
    for i, q in enumerate(p):
        at, _, k, _ = t.find_nearest(Vector(q))
        v = source["f"][k]
        near = 1 / np.maximum(np.linalg.norm(source["p"][v] - np.array(at), axis=1), 1e-5)
        out[i] = (source["w"][v] * near[:, None]).sum(0) / near.sum()
    return out


def four(w):
    """At the most four bones for a point, as the engine has them."""
    k = np.argsort(w, 1)[:, :-4]
    w = w.copy()
    np.put_along_axis(w, k, 0, 1)
    w[w < 0.01] = 0
    return w / np.maximum(w.sum(1, keepdims=True), 1e-9)


def coarser(form, count):
    """The same form with about so many triangles, all of one size; its weights go with it."""
    me = bpy.data.meshes.new("c")
    me.from_pydata(form["p"].tolist(), [], form["f"].tolist())
    o = bpy.data.objects.new("c", me)
    bpy.context.scene.collection.objects.link(o)
    m = o.modifiers.new("d", "DECIMATE")
    m.ratio = count / len(form["f"])
    e = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
    q = e.to_mesh()
    p, f = points(q), triangles(q)
    e.to_mesh_clear()
    bpy.data.objects.remove(o)
    bpy.data.meshes.remove(me)
    return dict(p=p, f=f, n=normals_of(p, f), w=carried(p, form))


def hull_radius(xy, angles):
    """How far out a flat set of points reaches in each direction, when a string is drawn round it."""
    order = np.lexsort((xy[:, 1], xy[:, 0]))
    q = xy[order]

    def half(seq):
        h = []
        for a in seq:
            while len(h) > 1 and (h[-1][0] - h[-2][0]) * (a[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (a[0] - h[-2][0]) <= 0:
                h.pop()
            h.append(a)
        return h[:-1]
    h = np.array(half(q) + half(q[::-1]))
    a, b = h, np.roll(h, -1, 0)
    d = np.stack([np.cos(angles), np.sin(angles)], 1)
    out = np.zeros(len(angles))
    for s, t in zip(a, b):
        e = t - s
        den = d[:, 0] * e[1] - d[:, 1] * e[0]
        with np.errstate(divide="ignore", invalid="ignore"):
            u = (s[0] * e[1] - s[1] * e[0]) / den
            v = (s[0] * d[:, 1] - s[1] * d[:, 0]) / den
        ok = (np.abs(den) > 1e-12) & (u > 0) & (v >= -1e-9) & (v <= 1 + 1e-9)
        out[ok] = np.maximum(out[ok], u[ok])
    return out


class Trunk:
    """The body's trunk as a tailor's form: at each height as far out as a string drawn round it, and drawn even along it, so that cloth falls straight from what stands out."""

    ANGLES = 96

    def __init__(self, person, form=None, soft=0.035):
        u = form or person.under
        J = person.J
        arms = person.share(u["w"], *[f"{b}_{s}" for b in ("upperarm", "lowerarm", "hand") for s in "lr"])
        self.low, self.high = J["thigh_l"][2] - 0.10, J["upperarm_l"][2] - 0.005
        self.z = np.linspace(self.low, self.high, 60)
        self.mid = np.array([np.interp(self.z, [J["thigh_l"][2], J["spine_01"][2], J["spine_03"][2], J["neck_01"][2]], [J["thigh_l"][1], J["spine_01"][1] - 0.02, J["spine_03"][1], J["neck_01"][1]])])[0]
        self.a = np.linspace(0, 2 * np.pi, self.ANGLES, endpoint=False)
        r = np.zeros((len(self.z), self.ANGLES))
        k = (arms < 0.35) & (np.abs(u["p"][:, 0]) < 0.26)
        p = u["p"][k]
        for i, z in enumerate(self.z):
            s = p[np.abs(p[:, 2] - z) < 0.012]
            r[i] = hull_radius(np.stack([s[:, 0], s[:, 1] - self.mid[i]], 1), self.a)
        # As far out as anything near it above and below, and then even.
        step = self.z[1] - self.z[0]
        n = int(round(soft / step))
        far = np.max([np.pad(r, ((n, n), (0, 0)), "edge")[j:j + len(r)] - 0.10 * abs(j - n) * step for j in range(2 * n + 1)], 0)
        g = np.exp(-0.5 * (np.arange(-3 * n, 3 * n + 1) / n) ** 2)
        g /= g.sum()
        wide = np.pad(far, ((3 * n, 3 * n), (0, 0)), "edge")
        self.r = np.stack([np.convolve(wide[:, j], g, "valid") for j in range(self.ANGLES)], 1)

    def radius(self, angle, z):
        """How far out the form is, at an angle (0 is to the left, a quarter turn is behind) and a height."""
        i = np.clip((z - self.low) / (self.high - self.low), 0, 1) * (len(self.z) - 1)
        j = (np.asarray(angle) % (2 * np.pi)) / (2 * np.pi) * self.ANGLES
        i0, j0 = np.minimum(i.astype(int), len(self.z) - 2), j.astype(int) % self.ANGLES
        a, b = i - i0, j - np.floor(j)
        j1 = (j0 + 1) % self.ANGLES
        return (self.r[i0, j0] * (1 - b) + self.r[i0, j1] * b) * (1 - a) + (self.r[i0 + 1, j0] * (1 - b) + self.r[i0 + 1, j1] * b) * a

    def middle(self, z):
        return np.interp(z, self.z, self.mid)

    def out(self, p):
        """How far out from the trunk's middle each point is, and at what angle."""
        y = p[:, 1] - self.middle(p[:, 2])
        return np.hypot(p[:, 0], y), np.arctan2(y, p[:, 0])

    def padded(self, form, person, more=0.0):
        """A form that is nowhere nearer the middle than the tailor's form is."""
        p = form["p"].copy()
        arms = person.share(form["w"], *[f"{b}_{s}" for b in ("upperarm", "lowerarm", "hand") for s in "lr"])
        far, a = self.out(p)
        goal = self.radius(a, p[:, 2]) + more
        on = ease(arms, 0.45, 0.1) * ease(p[:, 2], self.low - 0.02, self.low + 0.05) * ease(p[:, 2], self.high + 0.02, self.high - 0.05)
        grow = np.maximum(goal - far, 0) * on
        p[:, 0] += np.cos(a) * grow
        p[:, 1] += np.sin(a) * grow
        return p


ARMS = [f"{b}_{s}" for b in ("upperarm", "lowerarm", "hand") for s in "lr"]
LEGS = [f"{b}_{s}" for b in ("thigh", "calf", "foot", "ball") for s in "lr"]


def grid(nu, nv, closed):
    """Triangles of a cloth of nu by nv points, round if it is closed. Counter-clockwise from outside when u goes to the person's left past the front and v goes down."""
    i, j = np.meshgrid(np.arange(nv - 1), np.arange(nu if closed else nu - 1), indexing="ij")
    a, b = i * nu + j, i * nu + (j + 1) % nu
    c, d = a + nu, b + nu
    flip = (i + j) % 2 == 0
    one = np.where(flip[..., None], np.stack([a, c, d], -1), np.stack([a, c, b], -1))
    two = np.where(flip[..., None], np.stack([a, d, b], -1), np.stack([b, c, d], -1))
    return np.concatenate([one.reshape(-1, 3), two.reshape(-1, 3)])
