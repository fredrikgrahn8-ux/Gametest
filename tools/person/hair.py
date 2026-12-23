"""The hair: shells that lie over the scalp and grow thin at the hairline, a few loose tufts, and for her a knot at the nape.

All of it is reckoned from a map of the head as seen from a point within it: `Scalp`. The same map is the hair's picture, so the shells, the
roots that are painted on the skin under them and the strands in the picture always agree. make_person.py makes the form, skin.py the pictures.
"""
import bmesh, bpy, math
import numpy as np

# The picture: a round map of the head to the left, and strips for tufts and lashes to the right.
WIDE, HIGH = 1536, 1024
REACH = math.radians(126)          # how far from the middle of the map its edge is
TUFTS = (1040, 8, 480, 500)        # x, y, width, height in points, from the picture's top
KNOT = (1040, 520, 480, 300)
LASH = (1040, 840, 480, 170)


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
    ear = np.array([v[deform].get(ears, 0) > 0.3 for v in bm.verts])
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


def tufts(scalp, tree, spec, collection, rng):
    """Loose tufts that stand a little out of the shell, so that its edge against the sky is not a line."""
    verts, faces, uv, colour = [], [], [], []
    for side, up, length, wide, lift, sag in spec["tufts"]:
        a, b = math.radians(side), math.radians(up)
        d = np.array([math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), math.sin(b)])
        hit = tree.ray_cast(scalp.middle + d * 0.3, -d, 0.3)
        if not hit[0]:
            continue
        at = np.array(hit[0][:])
        strip = rng.integers(0, 6)
        ahead = scalp.flow(d[None])[0]
        n = d.copy()
        across = np.cross(ahead, n)
        root = at + n * scalp.height(at[None])[0] * 0.7
        first = len(verts)
        steps = 3
        for i in range(steps + 1):
            t = i / steps
            p = root + ahead * length * t + n * lift * math.sin(math.pi * min(t * 0.8, 1)) + np.array([0, 0, -sag]) * t * t
            half = wide / 2 * (1 - 0.35 * t)
            # Turned a little out of the shell's own surface, so that it is seen also from beside.
            lean = across * math.cos(0.3) + n * math.sin(0.3) * (1 if strip % 2 else -1)
            for s in (-1, 1):
                verts.append(p + lean * half * s)
                uv.append(box(TUFTS, (strip + 0.5 + 0.46 * s) / 6, 0.02 + 0.96 * t))
                colour.append((min(scalp.height(at[None])[0] / 0.03, 1), t, 1.0))
            if i:
                k = first + 2 * i
                faces.append((k - 2, k - 1, k + 1, k))
    return build("tufts", verts, faces, uv, colour, collection)


def knot(scalp, tree, spec, collection):
    """Her hair wound up low behind: a flat ball with two turns in it."""
    c = np.array(spec["knot"], float)
    d = scalp.way(c[None])[0][0]
    hit = tree.ray_cast(c + d * 0.2, -d, 0.4)
    at = np.array(hit[0][:]) if hit[0] else c
    size = np.array(spec["knot_size"])
    out = d.copy()
    out[2] *= 0.5
    out /= np.linalg.norm(out)
    aside = np.array([1.0, 0, 0])
    upward = np.cross(out, aside)
    centre = at + out * size[1] * 0.62
    verts, faces, uv, colour = [], [], [], []
    rounds, rings = 12, 5
    for i in range(rings + 1):
        lat = -0.35 + (math.pi / 2 + 0.35) * i / rings
        for k in range(rounds + 1):
            turn = 2 * math.pi * k / rounds
            swell = 1 + 0.10 * math.cos(2 * turn + 3.0 * lat)
            p = centre + (aside * math.cos(turn) * size[0] + upward * math.sin(turn) * size[2]) * math.cos(lat) * swell + out * math.sin(lat) * size[1] * (1 - 0.35 * max(math.sin(lat), 0) ** 8)
            verts.append(p)
            uv.append(box(KNOT, k / rounds, (i / rings) * 0.98 + 0.01))
            colour.append((1.0, 0.0, 1.0))
            if i and k:
                a = i * (rounds + 1) + k
                faces.append((a - 1, a, a - rounds - 1, a - rounds - 2))
    return build("knot", verts, faces, uv, colour, collection)


def build(name, verts, faces, uv, colour, collection):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(map(float, v)) for v in verts], [], faces)
    o = bpy.data.objects.new(name, me)
    collection.objects.link(o)
    paint(me, np.array(uv), np.array(colour))
    return o
