"""The hair: a shell that lies over the scalp, locks laid over that and out over the hairline, and for her a coil at the nape.

All of it is reckoned from a map of the head as seen from a point within it: `Scalp`. The same map is the hair's picture, so the shells, the
roots that are painted on the skin under them and the strands in the picture always agree. make_person.py makes the form, skin.py the pictures.
"""
import bmesh, bpy, math
import numpy as np
from mathutils import Vector

# The picture: a round map of the head to the left, and strips for tufts and lashes to the right.
WIDE, HIGH = 3072, 2048
REACH = math.radians(126)          # how far from the middle of the map its edge is
STRIPS = 12
LOCKS = (2080, 16, 960, 1000)      # x, y, width, height in points, from the picture's top; so many strips beside each other
COIL = (2080, 1040, 960, 600)
LASH = (2080, 1680, 960, 340)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


class Scalp:
    """Where on the head a place is: how far round from the front and how far up, seen from its middle."""

    def __init__(self, eye, back, spec):
        # In Blender's directions: the face looks to -y, and its left is +x.
        self.middle = np.array([0.0, eye[1] * 0.42 + back * 0.58, eye[2] + 0.012])
        self.spec = spec
        # The map's own middle is behind the crown, so that its edge lies in the face and under the ears.
        tilt = math.radians(28)
        self.pole = np.array([0.0, math.sin(tilt), math.cos(tilt)])
        self.across = np.array([1.0, 0.0, 0.0])
        self.down = np.cross(self.pole, self.across)
        self.round, self.up = np.array(spec["hairline"], float).T

    def way(self, p):
        d = np.asarray(p, float) - self.middle
        r = np.linalg.norm(d, axis=-1, keepdims=True)
        return d / np.maximum(r, 1e-9), r[..., 0]

    def angles(self, p):
        d, r = self.way(p)
        side = np.degrees(np.arctan2(d[..., 0], -d[..., 1]))     # 0 before, 90 over the left ear, 180 behind
        return side, np.degrees(np.arcsin(np.clip(d[..., 2], -1, 1))), r

    def within(self, p):
        """How far inside the hairline a place is, in metres."""
        side, up, r = self.angles(p)
        side = side + self.spec.get("uneven", 0.0)
        wave = 1.6 * np.sin(side * 0.21 + 1.0) + 1.1 * np.sin(side * 0.47)
        limit = np.interp(np.abs(side), self.round, self.up) + wave * smooth(110, 60, np.abs(side))
        return np.radians(up - limit) * r

    def uv(self, p):
        """The place in the picture, from its lower left corner, as a share of its size."""
        d, _ = self.way(p)
        c = np.clip(d @ self.pole, -1, 1)
        a, b = d @ self.across, d @ self.down
        flat = np.maximum(np.hypot(a, b), 1e-9)
        t = np.arccos(c) / REACH / 2
        x, y = 0.5 + t * a / flat, 0.5 - t * b / flat
        return np.stack([x * HIGH / WIDE, y], -1)

    def places(self, size=HIGH):
        """The way from the head's middle to each point of the round map, its first row on top; and which are on it."""
        g = (np.arange(size) + 0.5) / size - 0.5
        x, y = np.meshgrid(g, g)
        t = np.hypot(x, y)
        turn = t * 2 * REACH
        s = np.sin(turn) / np.maximum(t, 1e-9)
        d = np.cos(turn)[..., None] * self.pole + (s * x)[..., None] * self.across + (s * y)[..., None] * self.down
        return d, t <= 0.5

    def flow(self, d, r=0.095):
        """Which way the hair lies there, along the head."""
        side = np.arctan2(d[..., 0], -d[..., 1])
        up = np.array([0.0, 0.0, 1.0])
        if self.spec["kind"] == "tied":
            to = (np.array(self.spec["knot"]) - self.middle) / r
            toward = to - d
            # From the brow it goes up and back before it goes down to the knot.
            lift = smooth(0.2, 1.0, -d[..., 1])[..., None]
            v = toward / np.linalg.norm(toward, axis=-1, keepdims=True) + lift * (0.9 * up + np.array([0, 0.5, 0]))
            v = v + (0.16 * np.sin(9 * side) * smooth(0, 0.6, d[..., 2]))[..., None] * np.cross(d, up)
        else:
            # From a whorl behind the crown: forward on top, down at the sides and behind.
            whorl = np.array([0.12, 0.62, 0.77])
            whorl /= np.linalg.norm(whorl)
            away = (d @ whorl)[..., None] * d - whorl
            turned = np.cross(np.broadcast_to(whorl, d.shape), d)
            v = away + 0.35 * turned * smooth(0.9, 0.2, np.linalg.norm(away, axis=-1))[..., None]
            v = v + (smooth(0.35, 0.8, d[..., 2]) * smooth(0.3, 0.8, -d[..., 1]))[..., None] * np.array([0.55, -0.2, 0.1])
        v = v - (v * d).sum(-1, keepdims=True) * d
        return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)

    def height(self, p):
        """How far out from the skin the hair stands when nothing presses it."""
        side, up, _ = self.angles(p)
        inside = self.within(p)
        top, sides, nape = self.spec["heights"]
        behind = smooth(95, 150, np.abs(side))
        low = sides + (nape - sides) * behind
        h = low + (top - low) * smooth(18, 62, up)
        # It rises from the brow over a finger's breadth, and lies flat at the ear and in the nape.
        return 0.0005 + h * smooth(0.003, 0.042, inside)


def shells(scalp, high, spec, collection, triangles):
    """The hair's form, over the head as it is before anything has been taken from it."""
    ears = high.vertex_groups["ears"].index if "ears" in high.vertex_groups else -1
    made = []
    bm = bmesh.new()
    bm.from_mesh(high.data)
    deform = bm.verts.layers.deform.verify()
    co = np.array([v.co[:] for v in bm.verts])
    inside = scalp.within(co)
    ear = np.array([v[deform].get(ears, 0) > 0.08 for v in bm.verts])
    # Not in front of the ears' own height, where the cheek is, nor on them.
    keep = (inside > -0.007) & ~ear
    bmesh.ops.delete(bm, geom=[v for v, k in zip(bm.verts, keep) if not k], context="VERTS")
    # Loose bits go.
    bm.verts.ensure_lookup_table()
    seen, parts = set(), []
    for v in bm.verts:
        if v in seen:
            continue
        todo, part = [v], []
        seen.add(v)
        while todo:
            q = todo.pop()
            part.append(q)
            for e in q.link_edges:
                o = e.other_vert(q)
                if o not in seen:
                    seen.add(o)
                    todo.append(o)
        parts.append(part)
    parts.sort(key=len)
    bmesh.ops.delete(bm, geom=[v for p in parts[:-1] for v in p], context="VERTS")
    # It lies over the hollows of the skull and does not follow them.
    base = bpy.data.meshes.new("shell")
    bm.to_mesh(base)
    bm.free()
    for share, count in spec["shells"]:
        o = bpy.data.objects.new("shell", base.copy())
        collection.objects.link(o)
        for g in high.vertex_groups:
            o.vertex_groups.new(name=g.name)
        m = o.modifiers.new("d", "DECIMATE")
        m.ratio = min(1.0, count * triangles / max(sum(len(p.vertices) - 2 for p in o.data.polygons), 1))
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.modifier_apply(modifier="d")
        me = o.data
        co = np.array([v.co[:] for v in me.vertices])
        no = np.array([v.normal[:] for v in me.vertices])
        h = scalp.height(co) * share + 0.0006
        lift = co + no * h[:, None]
        for v, p in zip(me.vertices, lift):
            v.co = p
        paint(me, scalp.uv(co), np.stack([h / 0.03, np.zeros_like(h), np.full_like(h, share)], 1))
        ways, _ = scalp.way(co)
        me.normals_split_custom_set_from_vertices([Vector(q).normalized()[:] for q in 0.6 * ways + 0.4 * no])
        made.append(o)
    return made


def paint(me, uv, colour):
    """Gives a form its place in the picture, and in its colour how far out it stands, how loose it is, and which layer it is."""
    while me.uv_layers:
        me.uv_layers.remove(me.uv_layers[0])
    layer = me.uv_layers.new(name="UVMap")
    if "Colour" in me.color_attributes:
        me.color_attributes.remove(me.color_attributes["Colour"])
    c = me.color_attributes.new("Colour", "FLOAT_COLOR", "POINT")
    for l in me.loops:
        layer.data[l.index].uv = uv[l.vertex_index] if len(uv) == len(me.vertices) else uv[l.index]
    for i, q in enumerate(colour):
        c.data[i].color = (*np.clip(q, 0, 1), 1)
    me.color_attributes.active_color = c


def box(area, x, y):
    """A place in one of the strips, from its upper left corner, as the whole picture has it."""
    return ((area[0] + x * area[2]) / WIDE, 1 - (area[1] + y * area[3]) / HIGH)


def on_skull(scalp, tree, d):
    """Where the skin is in a direction from the head's middle, and which way it faces."""
    hit = tree.ray_cast(Vector(scalp.middle + d * 0.3), Vector(-d), 0.3)
    return (None, None) if hit[0] is None else (np.array(hit[0][:]), np.array(hit[1][:]))


def locks(scalp, tree, ears, spec, collection, rng, share=1.0):
    """
    Small locks, each a narrow strip of loose strands, laid along the way the hair lies. Along the hairline they are close and begin a little unevenly before it, so that it is made of strands and
    not of an edge; farther in there are fewer, and they break the shell's outline. The last laid are those at the edge, which are drawn over the rest.
    """
    want = spec["locks"]
    placed, chosen = [], []
    for _ in range(int(9000 * share)):
        z = rng.uniform(-0.75, 1)
        a = rng.uniform(-math.pi, math.pi)
        d = np.array([math.sin(a) * math.sqrt(1 - z * z), -math.cos(a) * math.sqrt(1 - z * z), z])
        p, n = on_skull(scalp, tree, d)
        if p is None:
            continue
        inside = float(scalp.within(p[None])[0])
        if inside < want["before"]:
            continue
        # Where the hair lies out over its own edge a lock begins so far in that its end is there, and not its root.
        tip = p + scalp.flow(d[None])[0] * want["long"][1]
        ends = float(scalp.within(tip[None])[0])
        if ends < inside and ends < want["over"] or min(np.min(np.linalg.norm(ears - q, axis=1)) for q in (p, (p + tip) / 2, tip)) < want["ear"]:
            continue
        inside = min(inside, max(ends, 0))
        room = (want["close"] if inside < want["edge"] else want["apart"]) / math.sqrt(share)
        if placed and np.min(np.linalg.norm(np.array(placed) - p, axis=1)) < room:
            continue
        placed.append(p)
        chosen.append((inside, d, p))
    # From the crown outward: what is at the edge lies on top.
    chosen.sort(key=lambda c: -c[0])
    verts, faces, uv, colour, facing = [], [], [], [], []
    for inside, d, p in chosen:
        at_edge = inside < want["edge"]
        long = rng.uniform(*want["long"]) * (0.8 if at_edge else 1.0)
        wide = rng.uniform(*want["wide"])
        strip = int(rng.integers(0, STRIPS))
        steps = 4 if long > 0.03 else 3
        first = len(verts)
        q, way = p, d
        for i in range(steps + 1):
            t = i / steps
            r, _ = scalp.way(q[None])
            skin, n = on_skull(scalp, tree, r[0])
            if skin is None:
                skin, n = q, r[0]
            ahead = scalp.flow(r)[0]
            if at_edge or not i:
                turned = rng.normal(0, 0.05)
                ahead = ahead + turned * np.cross(ahead, r[0])
            across = np.cross(ahead, r[0])
            across /= np.linalg.norm(across)
            h = float(scalp.height(skin[None])[0])
            # It rises out of the skin, or out of the hair, and its end lies free just over the rest.
            stands = (0.15 + 0.85 * t) * h + 0.0004 + 0.0011 * math.sin(math.pi * min(t, 0.8)) + 0.0006 * t
            if not at_edge:
                stands = h * (0.80 + 0.28 * t) + 0.0005
            c = skin + r[0] * stands
            half = wide / 2 * (1 - 0.30 * t)
            for s in (-1, 1):
                verts.append(c + across * half * s)
                uv.append(box(LOCKS, (strip + 0.5 + 0.48 * s) / STRIPS, 0.005 + 0.99 * t))
                colour.append((min(stands / 0.03, 1), 0.25 * t * t if at_edge else 0.0, 1.0))
                facing.append(r[0] * 0.85 + n * 0.15)
            if i:
                k = first + 2 * i
                faces.append((k - 2, k - 1, k + 1, k))
            q = skin + ahead * long / steps
    o = build("locks", verts, faces, uv, colour, collection)
    o.data.normals_split_custom_set_from_vertices([Vector(f).normalized()[:] for f in facing])
    return o


def coil(scalp, tree, spec, collection, sides=7, rounds=30):
    """Her hair wound up low behind: one thick strand that goes round nearly twice, flat against the head."""
    c = np.array(spec["knot"], float)
    d = scalp.way(c[None])[0][0]
    at, _ = on_skull(scalp, tree, d)
    at = c if at is None else at
    out = d * np.array([1, 1, 0.5])
    out /= np.linalg.norm(out)
    aside = np.array([1.0, 0, 0])
    upward = np.cross(out, aside)
    size = np.array(spec["knot_size"])
    verts, faces, uv, colour, facing = [], [], [], [], []
    turns = 1.85
    for i in range(rounds + 1):
        t = i / rounds
        a = 2 * math.pi * turns * t + 1.1
        far = 0.20 + 0.80 * (1 - t) ** 0.9
        thick = (0.42 + 0.10 * math.sin(math.pi * t)) * (1 if t < 0.93 else 1 - 6 * (t - 0.93))
        middle = at + out * size[1] * (0.45 + 0.42 * t) + (aside * math.cos(a) * size[0] + upward * math.sin(a) * size[2]) * far * 0.72
        away = aside * math.cos(a) + upward * math.sin(a)
        for k in range(sides + 1):
            b = 2 * math.pi * k / sides
            n = away * math.cos(b) + out * math.sin(b)
            verts.append(middle + n * size[1] * thick * (1.0 if math.sin(b) > -0.3 else 0.8))
            # The strands go along it, and are drawn round with the twist it has got.
            uv.append(box(COIL, t, ((k / sides) * 0.9 + 0.05)))
            colour.append((1.0, 0.0, 1.0))
            facing.append(n)
            if i and k:
                q = i * (sides + 1) + k
                faces.append((q - 1, q, q - sides - 1, q - sides - 2))
    o = build("coil", verts, faces, uv, colour, collection)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(o.data)
    bm.free()
    o.data.normals_split_custom_set_from_vertices([Vector(f).normalized()[:] for f in facing])
    return o


def build(name, verts, faces, uv, colour, collection):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(map(float, v)) for v in verts], [], faces)
    o = bpy.data.objects.new(name, me)
    collection.objects.link(o)
    paint(me, np.array(uv), np.array(colour))
    return o
