"""
Makes a suit for one person: its parts with three levels of detail and the skeleton with the suit's own bones, as a .glb, and its two pictures.

  blender -b --offline-mode --factory-startup --python-exit-code 7 -P make_suit.py -- <who.blend> <poses> <body.import> <hung cloth> <out> <suit> [<side of the pictures> [<folder> <views> [clay]]]

The first picture is the form: normal x and y, how hollow it is, and where something of another colour lies (1 for nowhere, 0.25 for wholly). The second is how it is made and worn: tone, wear, mud, rain (from 0.1).
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(1, os.path.join(HERE, "..", "person"))
sys.path.append(os.path.join(HERE, ".."))
from kit import *  # noqa: E402,F403
import paint  # noqa: E402
from surface import Canvas, many, noise  # noqa: E402
import json  # noqa: E402
import dyes  # noqa: E402
import finish  # noqa: E402
from hang_coat import POSES  # noqa: E402
from suit_coat import STUFF  # noqa: E402
from tool_paths import allowed  # noqa: E402

LEVELS = (1.0, 0.40, 0.13)
# How far out what is sewn on lies on each, in metres.
LIFTS = (0, 0.005, 0.010)
CHAINS = 8
STUFFS = 16
STUFF_PATCH = 15          # in the order that the surface has them


class Form:
    """A part as the engine gets it: points, triangles, and for each corner where it lies in the picture and on its cloth."""

    def __init__(self, piece, covered=None):
        self.piece = q = piece
        self.uv = self.cloth = None
        if q.count is None:
            self.p, self.f, self.w, self.flap, self.v = q.p, q.f, q.w, q.flap, q.carry
            self.uv, self.cloth = q.atlas.copy(), q.uv.copy()
        else:
            q.high = q.high or (q.p, q.f)
            self.p, self.f, *laid = q.coarse or self.thinned(q, None if covered is None else ~covered(q))
            told = np.column_stack([q.flap, *q.carry.values()])
            got = carried(self.p, dict(p=q.p, f=q.f, w=np.hstack([q.w, told])))
            n = q.w.shape[1]
            self.w, self.flap = four(got[:, :n]), got[:, n]
            self.v = {k: got[:, n + 1 + i] for i, k in enumerate(q.carry)}
            if laid:
                self.uv, self.cloth = laid
        self.keys = {k: carried(self.p, dict(p=q.p, f=q.f, w=off)) for k, off in q.keys.items()}
        # Where two edges meet there can be triangles with nothing in them.
        some = area(self.p[self.f]) > 1e-10
        if self.uv is not None:
            some &= area(self.uv) > 1e-10
            self.uv, self.cloth = self.uv[some], self.cloth[some]
        self.f = self.f[some]
        if self.uv is None:
            self.cloth = q.cloth(self.p, self.f)
        self.n = normals_of(self.p, self.f)

    @staticmethod
    def thinned(q, seen=None):
        """About so many triangles, more of them where it is bent. A part that is laid out already stays so. What is told as covered by another part is left out, so that it can not come through that."""
        p, f, laid = q.p, q.f, {} if q.atlas is None else {"UVMap": q.atlas, "Cloth": q.uv}
        if seen is not None and not seen.all():
            of, f = np.unique(f[seen], return_inverse=True)
            p, f, laid = p[of], f.reshape(-1, 3), {k: uv[seen] for k, uv in laid.items()}
        o = mesh_of("t", p, f, laid)
        m = o.modifiers.new("d", "DECIMATE")
        m.ratio = min(q.count / len(f), 1)
        e = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
        x = e.to_mesh()
        p, f = points(x), triangles(x)
        out = [p, f]
        if q.atlas is not None:
            loops = np.empty(len(x.loop_triangles) * 3, np.int32)
            x.loop_triangles.foreach_get("loops", loops)
            for name in ("UVMap", "Cloth"):
                uv = np.empty(len(x.loops) * 2, np.float32)
                x.uv_layers[name].data.foreach_get("uv", uv)
                out.append(uv.reshape(-1, 2)[loops].reshape(-1, 3, 2).astype(float))
        e.to_mesh_clear()
        bpy.data.objects.remove(o)
        return out


def area(p):
    """Of triangles given by their corners, in the plane or in space."""
    a, b = p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]
    return np.abs(a[:, 0] * b[:, 1] - a[:, 1] * b[:, 0]) / 2 if p.shape[2] == 2 else np.linalg.norm(np.cross(a, b), axis=1) / 2


def mesh_of(name, p, f, uvs, sharp=None):
    me = bpy.data.meshes.new(name)
    me.from_pydata(p.tolist(), [], f.tolist())
    for n, uv in uvs.items():
        me.uv_layers.new(name=n).data.foreach_set("uv", uv.reshape(-1).astype(np.float32))
    me.polygons.foreach_set("use_smooth", np.ones(len(f), bool))
    if sharp:
        me.set_sharp_from_angle(angle=math.radians(sharp))
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    return o


def only(*objects):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]


def corners(o, name):
    a = np.empty(len(o.data.loops) * 2, np.float32)
    o.data.uv_layers[name].data.foreach_get("uv", a)
    return a.reshape(-1, 3, 2).astype(float)


def flattened(form):
    """Cloth laid flat: cut where its panels meet."""
    q = form.piece
    o = mesh_of("flat", form.p, form.f, {"UVMap": np.zeros((len(form.f), 3, 2))})
    me = o.data
    label = q.panels(form.p, form.f)
    sides = {}
    for t, tri in enumerate(form.f):
        for i in range(3):
            sides.setdefault((min(tri[i], tri[i - 1]), max(tri[i], tri[i - 1])), []).append(t)
    for e in me.edges:
        t = sides[tuple(sorted(e.vertices))]
        if len(t) == 2 and label[t[0]] != label[t[1]]:
            e.use_seam = q.uncut is None or not q.uncut(form.p[list(e.vertices)].mean(0), label[t[0]], label[t[1]])
    only(o)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.unwrap(method="ANGLE_BASED", margin=0.002)
    bpy.ops.uv.average_islands_scale()
    bpy.ops.object.mode_set(mode="OBJECT")
    uv = corners(o, "UVMap")
    form.uv = uv * np.sqrt(area(form.p[form.f]).sum() / area(uv).sum())
    bpy.data.objects.remove(o)


def packed(forms):
    """Every part laid in one picture, each as large as it matters."""
    at, first = [], 0
    for i, m in enumerate(forms):
        at.append(m.uv * m.piece.matters + np.array([i * 3.0, 0]))
    p = np.concatenate([m.p for m in forms])
    base = np.cumsum([0] + [len(m.p) for m in forms])
    f = np.concatenate([m.f + b for m, b in zip(forms, base)])
    o = mesh_of("all", p, f, {"UVMap": np.concatenate(at) * 0.02})
    only(o)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, rotate_method="ANY", scale=True, margin_method="FRACTION", margin=0.0014, shape_method="CONCAVE")
    bpy.ops.object.mode_set(mode="OBJECT")
    uv = corners(o, "UVMap")
    first = 0
    for m in forms:
        m.uv = uv[first:first + len(m.f)]
        first += len(m.f)
    print("SUIT packed: used", round(float(area(uv).sum()), 3), "points a metre at 4096:", {m.piece.name: int(4096 * np.sqrt(area(m.uv).sum() / area(m.p[m.f]).sum())) for m in forms}, flush=True)
    return o


def bake_ready(samples):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples, sc.cycles.use_denoising = samples, False
    sc.render.threads_mode, sc.render.threads = "FIXED", 4
    sc.world = sc.world or bpy.data.worlds.new("w")
    sc.world.light_settings.distance = 0.11
    return sc


def material(o, image, tell=None):
    """The picture that is baked to; or what a fine form tells of itself, as light."""
    m = bpy.data.materials.new("m")
    m.use_nodes = True
    t = m.node_tree
    if image is not None:
        n = t.nodes.new("ShaderNodeTexImage")
        n.image = image
        t.nodes.active = n
    if tell is not None:
        a, e = t.nodes.new("ShaderNodeAttribute"), t.nodes.new("ShaderNodeEmission")
        a.attribute_name = "tell"
        t.links.new(a.outputs["Color"], e.inputs["Color"])
        t.links.new(e.outputs[0], next(n for n in t.nodes if n.type == "OUTPUT_MATERIAL").inputs["Surface"])
        c = o.data.color_attributes.new("tell", "FLOAT_COLOR", "POINT")
        c.data.foreach_set("color", np.repeat(tell[:, None], 4, 1).astype(np.float32).ravel())
    o.data.materials.clear()
    o.data.materials.append(m)


def pixels(image):
    a = np.empty(image.size[0] * image.size[1] * 4, np.float32)
    image.pixels.foreach_get(a)
    return a.reshape(image.size[1], image.size[0], 4)


def bend_of(p, f):
    """More than nought on a ridge, less in a hollow; about one where it is sharp."""
    e = edges_of(f)
    n = normals_of(p, f)
    d = drawn(p, e, 2, 0.7) - p
    b = -(d * n).sum(1)
    # A free edge has no ridge of its own.
    r = np.zeros(len(p))
    r[rims(f)] = 1
    b *= 1 - np.clip(3 * drawn(r[:, None], e, 2, 0.8)[:, 0] + r, 0, 1)
    b = drawn(b[:, None], e, 2, 0.5)[:, 0]
    return np.clip(b / 0.0011, -1, 1)


def baked(forms, whole, side):
    """The folds of the fine cloth as form, how it is bent, and how open each place is to the sky with all the parts in their places."""
    # The person of the file stands there in another pose, and what came to be inside him was as dark as a pocket.
    for o in bpy.data.objects:
        o.hide_render = o is not whole
    sc = bake_ready(1)
    images = {k: bpy.data.images.new(k, side, side, float_buffer=True, is_data=True) if k != "AO" else bpy.data.images.new(k, side // 2, side // 2, float_buffer=True, is_data=True) for k in ("NORMAL", "EMIT", "AO")}
    for k, v in (("NORMAL", (0.5, 0.5, 1, 1)), ("EMIT", (0.5, 0.5, 0.5, 1))):
        images[k].generated_color = v
    for m in forms:
        q = m.piece
        if q.high is None:
            continue
        low = mesh_of("low", m.p, m.f, {"UVMap": m.uv})
        p, f = q.high
        high = mesh_of("high", p, f, {})
        bend = bend_of(p, f)
        for kind in ("NORMAL", "EMIT"):
            material(low, images[kind])
            material(high, None, bend * 0.5 + 0.5)
            only(low, high)
            bpy.ops.object.bake(type=kind, use_selected_to_active=True, cage_extrusion=q.reach, max_ray_distance=2.2 * q.reach, margin=6, use_clear=False, normal_space="TANGENT")
        bpy.data.objects.remove(low)
        bpy.data.objects.remove(high)
    sc.cycles.samples = 48
    material(whole, images["AO"])
    only(whole)
    bpy.ops.object.bake(type="AO", margin=6, use_clear=True)
    # The skirt hangs for a pose, and as the form is bound the legs stand elsewhere: they are not to darken it.
    for m in forms:
        if m.piece.without:
            low = mesh_of("low", m.p, m.f, {"UVMap": m.uv})
            others = [q for q in forms if q is not m and q.piece.slot not in m.piece.without]
            base = np.cumsum([0] + [len(q.p) for q in others])
            round_ = mesh_of("round", np.concatenate([q.p for q in others]), np.concatenate([q.f + b for q, b in zip(others, base)]), {})
            whole.hide_render = True
            material(low, images["AO"])
            only(low)
            bpy.ops.object.bake(type="AO", margin=6, use_clear=False)
            bpy.data.objects.remove(low)
            bpy.data.objects.remove(round_)
    out = {k: pixels(v)[..., :3 if k == "NORMAL" else 1].copy() for k, v in images.items()}
    for v in images.values():
        bpy.data.images.remove(v)
    return out


def rastered(form, size):
    """Each point of the picture that a part covers: where on the part it is, how it faces, and what else its points tell."""
    n = size
    tell = [form.p, form.n]
    names = list(form.v)
    if names:
        tell.append(np.column_stack([form.v[k] for k in names]))
    tell = np.column_stack(tell).astype(np.float32)
    k = tell.shape[1]
    wide = area(form.p[form.f]) / np.maximum(area(form.uv) * n * n, 1e-9)
    seen, ids, got, on = np.full((n, n), -1, np.int32), [], [], 0
    lo, hi = np.floor(form.uv.min((0, 1)) * n).astype(int) - 4, np.ceil(form.uv.max((0, 1)) * n).astype(int) + 4
    lo, hi = np.maximum(lo, 0), np.minimum(hi, n)
    box = hi - lo
    value = np.zeros((box[1], box[0], k + 3), np.float32)
    state = np.zeros((box[1], box[0]), np.uint8)
    for t in range(len(form.f)):
        p = form.uv[t] * n - lo
        d = (p[1, 1] - p[2, 1]) * (p[0, 0] - p[2, 0]) + (p[2, 0] - p[1, 0]) * (p[0, 1] - p[2, 1])
        if abs(d) < 1e-7:
            continue
        x0, y0 = np.maximum(np.floor(p.min(0)).astype(int) - 3, 0)
        x1, y1 = np.minimum(np.ceil(p.max(0)).astype(int) + 3, box)
        gx, gy = np.arange(x0, x1) + 0.5, (np.arange(y0, y1) + 0.5)[:, None]
        a = ((p[1, 1] - p[2, 1]) * (gx - p[2, 0]) + (p[2, 0] - p[1, 0]) * (gy - p[2, 1])) / d
        b = ((p[2, 1] - p[0, 1]) * (gx - p[2, 0]) + (p[0, 0] - p[2, 0]) * (gy - p[2, 1])) / d
        w = np.stack([a, b, 1 - a - b], -1)
        tall = np.array([np.linalg.norm(p[i] - p[(i + 1) % 3]) for i in (1, 2, 0)])
        out = (np.maximum(-w, 0) * (abs(d) / np.maximum(tall, 1e-6))).max(-1)
        block = (slice(y0, y1), slice(x0, x1))
        inside = out <= 0.001
        take = inside | ((out <= 2.5) & (state[block] == 0))
        if not take.any():
            continue
        w = np.clip(w[take], 0, 1).astype(np.float32)
        w /= w.sum(1, keepdims=True)
        row = np.empty((len(w), k + 3), np.float32)
        row[:, :k] = w @ tell[form.f[t]]
        row[:, k:k + 2] = w @ form.cloth[t].astype(np.float32)
        row[:, k + 2] = max(np.sqrt(wide[t]), 1e-5)
        value[block][take] = row
        s = state[block]
        s[take & (s == 0)] = 1
        s[inside] = 2
    y, x = np.nonzero(state)
    v = value[y, x]
    return (y + lo[1], x + lo[0]), v[:, :3], unit(v[:, 3:6]), v[:, k:k + 2], v[:, k + 2], {c: v[:, 6 + i] for i, c in enumerate(names)}


def painted(suit, forms, bakes, size):
    """The two pictures."""
    def wide(a):
        up = size // a.shape[0]
        return paint.blur(np.repeat(np.repeat(a, up, 0), up, 1), up // 2) if up > 1 else a
    normal, bend, open_ = wide(bakes["NORMAL"]) * 2 - 1, wide(bakes["EMIT"])[..., 0] * 2 - 1, wide(paint.blur(bakes["AO"], 1))[..., 0]
    form, made = np.zeros((size, size, 4), np.float32), np.zeros((size, size, 4), np.float32)
    form[..., :3], form[..., 3], made[..., 0], made[..., 3] = 0.5, 1, 0.5, 0.5
    # In a point that is quite clear the file would forget the other three: neither picture has one.
    for m in forms:
        q = m.piece
        at, p, n, uv, scale, v = rastered(m, size)
        c = Canvas(p, n, uv, bend[at] if q.high is not None else None, v)
        q.paint(c, q)
        # Nothing wears evenly: it goes thread by thread, and in spots.
        c.wear *= 0.45 + 0.75 * many(p, 0.016, 301, 5) + 0.35 * noise(p, 0.0022, 303)
        c.wear = suit.told_wear(c.wear, q)
        # What is raised becomes slope: along the picture's two ways, in metres to metres.
        h = np.full((size, size), np.nan, np.float32)
        h[at] = c.h
        y, x = at
        lo_y, hi_y, lo_x, hi_x = np.maximum(y - 1, 0), np.minimum(y + 1, size - 1), np.maximum(x - 1, 0), np.minimum(x + 1, size - 1)
        here = c.h
        side = lambda yy, xx: np.where(np.isnan(h[yy, xx]), here, h[yy, xx])
        dx, dy = (side(y, hi_x) - side(y, lo_x)) / (2 * scale), (side(hi_y, x) - side(lo_y, x)) / (2 * scale)
        b = normal[at] if q.high is not None else np.repeat(np.array([[0, 0, 1]], np.float32), len(here), 0)
        s = b[:, :2] / np.maximum(b[:, 2:], 0.25) - np.stack([dx, dy], 1)
        r = unit(np.column_stack([s, np.ones(len(s))]))
        # A hollow is where the form is lower than what is round it.
        mean = np.nan_to_num(h, nan=0.0)[lo_y.min():hi_y.max() + 1, lo_x.min():hi_x.max() + 1]
        mean = paint.blur(mean, 4)[y - lo_y.min(), x - lo_x.min()]
        deep = np.clip((mean - here) / 0.0012, 0, 1)
        dark = (0.30 + 0.70 * np.clip(open_[at], 0, 1)) * (1 - 0.50 * deep) * (1 - 0.35 * np.clip(c.hollow, 0, 1))
        form[at] = np.column_stack([r[:, 0] * 0.5 + 0.5, r[:, 1] * 0.5 + 0.5, dark, 1 - 0.75 * np.clip(c.other, 0, 1)])
        made[at] = np.column_stack([np.clip(c.tone * 0.5, 0, 1), np.clip(c.wear, 0, 1), np.clip(c.mud, 0, 1), 0.1 + 0.9 * np.clip(c.rain, 0, 1)])
        print("SUIT painted", q.name, len(here), flush=True)
    return form, made


def dressed(P, slot, forms, bones):
    """All the parts of one slot as one form on the skeleton."""
    base = np.cumsum([0] + [len(m.p) for m in forms])
    p = np.concatenate([m.p for m in forms])
    f = np.concatenate([m.f + b for m, b in zip(forms, base)])
    o = mesh_of(slot, p, f, {"UVMap": np.concatenate([m.uv for m in forms]), "Cloth": np.concatenate([m.cloth for m in forms])}, sharp=52)
    c = o.data.color_attributes.new("Told", "FLOAT_COLOR", "POINT")
    v = np.ones((len(p), 4), np.float32)
    v[:, 0] = np.concatenate([np.full(len(m.p), (m.piece.stuff + 0.5) / STUFFS) for m in forms])
    v[:, 1] = np.concatenate([m.flap for m in forms])
    # Of a cell it says how far up along it a point is, for the marks in its window.
    v[:, 2] = np.concatenate([0.05 + 0.40 * np.clip(m.v["along"], 0, 1) if "along" in m.v else np.full(len(m.p), 1.0 if m.piece.two_sided else 0.0) for m in forms])
    v[:, 3] = np.concatenate([np.full(len(m.p), m.piece.tint) for m in forms])
    c.data.foreach_set("color", v.ravel())
    o.data.color_attributes.active_color = c
    w = np.concatenate([m.w for m in forms])
    for i, name in enumerate(bones):
        k = np.nonzero(w[:, i] > 0.004)[0]
        if len(k):
            g = o.vertex_groups.new(name=name)
            for j in k:
                g.add([int(j)], float(w[j, i]), "REPLACE")
    keys = sorted({k for m in forms for k in m.keys})
    if keys:
        o.shape_key_add(name="Basis")
    for k in keys:
        off = np.concatenate([m.keys.get(k, np.zeros((len(m.p), 3))) for m in forms])
        o.shape_key_add(name=k).data.foreach_set("co", (p + off).astype(np.float32).ravel())
    o.parent = P.arm
    o.modifiers.new("Armature", "ARMATURE").object = P.arm
    return o


def level(o, ratio, name, lift):
    """The same with fewer triangles."""
    n = o.copy()
    n.data = o.data.copy()
    if n.data.shape_keys:
        n.shape_key_clear()
    n.name = n.data.name = name
    bpy.context.scene.collection.objects.link(n)
    m = n.modifiers.new("d", "DECIMATE")
    m.ratio = ratio
    only(n)
    bpy.ops.object.modifier_move_to_index(modifier="d", index=0)
    bpy.ops.object.modifier_apply(modifier="d")
    n.data.color_attributes.active_color_index = 0
    lifted(n.data, lift)
    return n


def lifted(me, by):
    """What is sewn on lies farther out on a coarse form, or the cloth under it comes through."""
    c = np.empty(len(me.vertices) * 4, np.float32)
    me.color_attributes[0].data.foreach_get("color", c)
    sewn = np.floor(c.reshape(-1, 4)[:, 0] * STUFFS + 0.01).astype(int) == STUFF_PATCH
    p, out = np.empty(len(me.vertices) * 3, np.float32), np.empty(len(me.vertices) * 3, np.float32)
    me.vertices.foreach_get("co", p)
    me.vertices.foreach_get("normal", out)
    me.vertices.foreach_set("co", (p.reshape(-1, 3) + by * sewn[:, None] * out.reshape(-1, 3)).ravel())


STUFF_COLOURS = np.array([(.10, .13, .15), (.32, .33, .32), (.05, .05, .05), (.09, .085, .075), (.1, .1, .1), (.055, .05, .048), (.12, .12, .10), (.10, .10, .09), (.13, .14, .14), (.2, .2, .18), (.03, .03, .03), (.09, .06, .04), (.16, .07, .05),
                          (.14, .16, .12), (.36, .34, .29), (.20, .08, .06)])


class Fine:
    """A part as the picture of its form will have it, with its folds, bevels and bolts: only to look at."""

    def __init__(self, form, covered):
        self.piece = q = form.piece
        self.p, self.f = q.high
        if len(self.p) == len(q.p):
            self.f = self.f[~covered(q)]
        same = len(self.p) == len(q.p)
        hold = lambda values: values if same else carried(self.p, dict(p=q.p, f=q.f, w=values))
        self.w = np.repeat(q.w[:1], len(self.p), 0) if np.ptp(q.w, 0).max() < 1e-9 else four(q.hold(self.p) if q.hold and not same else hold(q.w))
        self.v = {k: v if same else hold(v[:, None])[:, 0] for k, v in q.carry.items()}
        self.keys = {k: hold(off) for k, off in q.keys.items()}


# What the clay is told apart by: cloth, what is hard, what is soft and dark, and glass.
CLAY = {"cloth": (.17, .165, .15), "hard": (.42, .41, .385), "metal": (.27, .275, .275), "soft": (.055, .055, .055), "canvas": (.24, .225, .19), "glass": (.012, .016, .02)}
CLAYED = {"shell": "hard", "steel": "metal", "brass": "metal", "rubber": "soft", "canvas": "canvas", "leather": "canvas", "glove": "soft", "patch": "canvas"}
PANES = ("pane", "goggle glass", "lens")


def clay(names):
    """The colour of each stuff, when only the forms are to be seen."""
    return np.array([CLAY[CLAYED.get(n, "cloth")] for n in names])


def outermost(suit, made, forms):
    """How much of each hard part is hidden by cloth that has come out through it, seen from outside: a share for each part that has any."""
    cloth = [o for o, q in zip(made, forms) if q.piece.name in ("coat", "trousers")]
    first = np.cumsum([0] + [len(p) for p, _ in cloth])
    under = tree(np.concatenate([p for p, _ in cloth]), np.concatenate([f + k for (_, f), k in zip(cloth, first)]))
    told = {}
    for (p, f), q in zip(made, forms):
        if q.piece.slot in ("Gloves", "Cloak") or q.piece.name in ("coat", "trousers", "boot", "shaft", "sole", "sole under", "collar", "neck cloth"):
            continue
        some = np.arange(0, len(f), max(len(f) // 160, 1))
        a = p[f[some]]
        n, m = unit(np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0])), a.mean(1)
        near = [under.find_nearest(Vector(o)) for o in m]
        # Only what faces away from the cloth is seen.
        outside = np.array([(np.array(k[1]) @ d) > 0.5 for k, d in zip(near, n)])
        through = sum(under.ray_cast(Vector(o + d * 0.028), Vector(-d), 0.0265)[0] is not None for o, d in zip(m[outside], n[outside])) / max(outside.sum(), 1)
        if through > 0.02:
            told[q.piece.name] = max(told.get(q.piece.name, 0), round(float(through), 2))
    return told


def outline(suit, made, forms, step=0.012, sides=12):
    """What is seen of it from all round: the share of cloth, of plate, and of the rest, and how broad it is from the front and from the side at some heights over the ground, in millimetres."""
    kinds = np.concatenate([np.full(len(f), list(CLAY).index("glass" if q.piece.name in PANES else CLAYED.get(list(STUFF)[q.piece.stuff], "cloth"))) for (_, f), q in zip(made, forms)])
    first = np.cumsum([0] + [len(p) for p, _ in made])
    p = np.concatenate([p for p, _ in made])
    whole = tree(p, np.concatenate([f + k for (_, f), k in zip(made, first)]))
    hits = np.zeros(len(CLAY))
    across, up = np.arange(-0.6, 0.6, step), np.arange(suit.floor, suit.floor + 2.1, step)
    broad = {}
    for k in range(sides):
        a = 2 * np.pi * k / sides
        side, way = V(np.cos(a), np.sin(a), 0), V(-np.sin(a), np.cos(a), 0)
        got = [whole.ray_cast(Vector(side * x + way * -2 + V(0, 0, z)), Vector(way), 4)[2] for x in across for z in up]
        seen = np.array([i for i in got if i is not None], int)
        hits += np.bincount(kinds[seen], minlength=len(CLAY))
        if k in (0, sides // 4):
            broad["front" if k == 0 else "side"] = {round(h, 2): int(1000 * np.ptp(p[np.abs(p[:, 2] - suit.floor - h) < 0.03] @ side)) for h in (0.10, 0.45, 0.70, 0.85, 1.05, 1.30, 1.45, 1.60, 1.75) if (np.abs(p[:, 2] - suit.floor - h) < 0.03).any()}
    return dict(zip(CLAY, np.round(hits / hits.sum(), 2).tolist())), broad, round(float(p[:, 2].max() - suit.floor), 3)


def own_face(P, folder):
    """The person's own head and eyes with their own pictures: each form, where its triangles lie in the picture, and its stuff."""
    made = []
    for name, picture in (("Head", "skin"), ("Eyes", "eye")):
        me = bpy.data.objects[name].data
        form = P.form(name)
        loops = np.empty(len(me.loop_triangles) * 3, np.int32)
        me.loop_triangles.foreach_get("loops", loops)
        uv = np.empty(len(me.loops) * 2, np.float32)
        me.uv_layers.active.data.foreach_get("uv", uv)
        m = bpy.data.materials.new(picture)
        m.use_nodes = True
        n = m.node_tree.nodes.new("ShaderNodeTexImage")
        n.image = bpy.data.images.load(os.path.join(folder, f"{P.who}_{picture}.webp"))
        m.node_tree.links.new(n.outputs["Color"], m.node_tree.nodes["Principled BSDF"].inputs["Base Color"])
        m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.55 if picture == "skin" else 0.15
        made.append((form, uv.reshape(-1, 2)[loops], m))
    return made


def studio(fine):
    """An empty room with a sky, a sun and a camera."""
    for o in list(bpy.data.objects):
        o.hide_render = True
    sc = bpy.context.scene
    bake_ready(20)
    sc.cycles.use_denoising = True
    sc.view_settings.view_transform = "Standard"
    sc.world = bpy.data.worlds.new("w")
    sc.world.use_nodes = True
    sky = sc.world.node_tree.nodes["Background"].inputs
    sky[0].default_value, sky[1].default_value = (.62, .68, .76, 1), 0.55 if fine else 0.9
    sun = bpy.data.objects.new("s", bpy.data.lights.new("s", "SUN"))
    sun.data.energy, sun.data.angle = 2.6 if fine else 3.0, 0.1
    cam = bpy.data.objects.new("c", bpy.data.cameras.new("c"))
    for o in (sun, cam):
        sc.collection.objects.link(o)
    sc.camera, cam.data.lens = cam, 60
    return sun, cam


def plain(name, colour, rough):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    told = m.node_tree.nodes["Principled BSDF"].inputs
    told["Base Color"].default_value, told["Roughness"].default_value = (*colour, 1), rough
    return m


def taken(shot, tall, file, wide, made):
    """One picture. A shot whose name begins with black is only the outline: what is not the person is left clear."""
    sc = bpy.context.scene
    black = shot.startswith("black")
    sc.render.film_transparent, sc.cycles.samples = black, 4 if black else 20
    for o in made:
        o.visible_camera = not (black and o.name.startswith("ground"))
    sc.render.resolution_x, sc.render.resolution_y = wide, int(wide * tall)
    sc.render.filepath = file
    bpy.ops.render.render(write_still=True)


def looked(sun, cam, view):
    """The camera from a side and a height in degrees, so far from a place; the sun follows it."""
    az, el, d, x, y, z = map(float, view)
    r, e, t = math.radians(az), math.radians(el), Vector((x, y, z))
    cam.location = t + d * Vector((math.sin(r) * math.cos(e), -math.cos(r) * math.cos(e), math.sin(e)))
    cam.rotation_euler = (t - cam.location).to_track_quat("-Z", "Y").to_euler()
    sun.rotation_euler = (math.radians(48), 0, r - math.radians(50))


def posed(P, suit, forms, pose):
    """How every bone of the person and of the suit has moved in a pose, and each part as it is then."""
    m = P.moves(POSES.get(pose, pose))
    bones = suit.bones()
    names = P.names + [b[0] for b in bones]
    full = list(m)
    for _, parent, *_ in bones:
        full.append(full[names.index(parent)])
    full = np.array(full)
    return m, [P.lbs(q.p + sum((suit.how_bent(k, m) * off for k, off in q.keys.items()), 0), q.w, full) for q in forms]


def told_of(suit, made, forms, pose, said):
    """What can be measured on it in a pose, said once for each."""
    if pose in said:
        return
    told = [(points(o.data), triangles(o.data)) for o in made]
    if not said:
        print("SUIT outline", *outline(suit, told, forms), flush=True)
    print("SUIT through", pose, outermost(suit, told, forms), flush=True)
    said.add(pose)


def sketched(P, suit, forms, shots, people, fine=False):
    """The forms alone, without a picture on them, on the person in some of the clips' poses: to see faults of form before an hour goes to the pictures. Shots are the folder they go to and the views. With fine they are in clay, as the picture of the form will have them."""
    out, views = shots
    names = P.names + [b[0] for b in suit.bones()]
    for m in forms:
        suit.weights(m, names)
    sun, cam = studio(fine)
    stuffs = [plain("m", c, 0.7) for c in (clay(STUFF) if fine else STUFF_COLOURS)]
    glass = plain("glass", CLAY["glass"], 0.12)
    # In a helmet that shuts tight the client draws no head, and neither does the clay.
    face = [] if getattr(suit, "sealed", False) else own_face(P, people)
    said, far, low = set(), 9, suit.floor - 0.02
    for v in views:
        shot, pose, *view, tall = v.split(":")
        m, places = posed(P, suit, forms, pose)
        made = [mesh_of("x", p, q.f, {}, sharp=52) for p, q in zip(places, forms)]
        for o, q in zip(made, forms):
            o.data.materials.append(glass if q.piece.name in PANES else stuffs[q.piece.stuff])
        if fine:
            told_of(suit, made, forms, pose, said)
            made.append(mesh_of("ground", np.array([(-far, -far, low), (far, -far, low), (far, far, low), (-far, far, low)]), np.array([(0, 1, 2), (0, 2, 3)]), {}))
            made[-1].data.materials.append(stuffs[3])
        for form, uv, stuff in face:
            made.append(mesh_of("head", P.lbs(form["p"], form["w"], m), form["f"], {"UVMap": uv}))
            made[-1].data.materials.append(stuff)
        looked(sun, cam, view)
        taken(shot, float(tall), f"{out}/{P.who}-{shot}.png", 900 if fine else 620, made)
        for o in made:
            bpy.data.objects.remove(o)
    print("SUIT sketched", out, flush=True)


def bones_added(P, new):
    """The suit's own bones on the person's skeleton: name, its parent, where it begins and where it ends."""
    only(P.arm)
    bpy.ops.object.mode_set(mode="EDIT")
    for name, parent, a, b in new:
        e = P.arm.data.edit_bones.new(name)
        e.head, e.tail, e.parent = a, b, P.arm.data.edit_bones[parent]
        e.use_connect = False
    bpy.ops.object.mode_set(mode="OBJECT")


if __name__ == "__main__":
    A = sys.argv[sys.argv.index("--") + 1:]
    blend, poses, settings, hung, folder = (allowed(p) for p in A[:5])
    P = Person(blend, poses, bone_map(settings))
    suit = __import__("suit_" + A[5]).Suit(P, hung)
    size = int(A[6]) if len(A) > 6 else 4096
    pieces = suit.make()
    bones = suit.bones()
    forms = [Form(q, suit.covered) for q in pieces]
    print("SUIT triangles", sum(len(m.f) for m in forms), {m.piece.name: len(m.f) for m in forms}, flush=True)
    if len(A) > 7:
        fine = len(A) > 9 and A[9] == "clay"
        sketched(P, suit, [Fine(m, suit.covered) if m.piece.high is not None else m for m in forms] if fine else forms, (allowed(A[7]), A[8].split(",")), os.path.dirname(settings), fine)
        sys.exit(0)
    for m in forms:
        if m.uv is None:
            flattened(m)
    whole = packed(forms)
    bakes = baked(forms, whole, min(size, 2048))
    bpy.data.objects.remove(whole)
    form, made = painted(suit, forms, bakes, size)
    os.makedirs(folder, exist_ok=True)
    name = allowed(folder, f"{P.who}_{A[5]}")
    paint.write(form, name + "_form.webp", light=False, quality=92)
    paint.write(made, name + "_made.webp", light=False, quality=88)
    del form, made, bakes
    json.dump({**suit.measures(forms), "dyes": dyes.of(A[5], P.who)}, open(name + ".json", "w"), indent=1)
    bones_added(P, bones)
    names = P.names + [b[0] for b in bones]
    slots = {}
    for m in forms:
        suit.weights(m, names)
        slots.setdefault(m.piece.slot, []).append(m)
    for o in list(bpy.data.objects):
        if o.type == "MESH":
            bpy.data.objects.remove(o)
    out = []
    for slot, parts_ in slots.items():
        o = dressed(P, slot, parts_, names)
        out += [o] + [level(o, r, f"{slot}{i}", LIFTS[i]) for i, r in enumerate(LEVELS) if i]
    only(P.arm, *out)
    print("SUIT levels", {i: sum(len(o.data.polygons) for o in out if (o.name[-1] == str(i)) or (i == 0 and not o.name[-1].isdigit())) for i in range(3)}, flush=True)
    bpy.ops.export_scene.gltf(filepath=name + ".glb", use_selection=True, export_rest_position_armature=False, export_animations=False, export_def_bones=False, export_skins=True, export_influence_nb=4, export_morph=True, export_morph_normal=True, export_morph_tangent=False,
                              export_normals=True, export_tangents=False, export_materials="NONE", export_image_format="NONE", export_vertex_color="ACTIVE", export_yup=True)
    finish.finish(name + ".glb", allowed(os.path.dirname(A[2]), P.who + ".glb"), name + ".json")
    print("SUIT done", name, flush=True)
