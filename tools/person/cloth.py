"""A sleeve and a trouser leg: hung on the body, moved with it, and their folds kept as a picture of form on a simple tube.

  blender -b ... -P cloth.py -- person.blend <out folder> <frames> [self] [only=Sleeve]

"self" lets the cloth meet itself, which takes four times as long; 60 frames are enough.

The cloth is a fine tube laid round the limb as it stands in the bind pose. It is simulated twice, with the limb nearly straight and with it
bent, and each time carried back to the bind pose by the weights that it was hung with. What differs from a smooth tube there is the folds: the
large part goes into the simple tube's own points (and, for the bent limb, into a shape key), the fine part into a normal and a height picture.
"""
import bpy, bmesh, sys, os, math, json, time
import numpy as np
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
from tool_paths import allowed  # noqa: E402

A = sys.argv[sys.argv.index("--") + 1:]
OUT = allowed(A[1])
SELF = "self" in A
ONLY = [a[5:] for a in A if a.startswith("only=")]
bpy.ops.wm.open_mainfile(filepath=allowed(A[0]))
arm = [o for o in bpy.data.objects if o.type == "ARMATURE"][0]
suit = bpy.data.objects["Undersuit"]
stand = {b.name: b.matrix_basis.copy() for b in arm.pose.bones}
scene = bpy.context.scene
bone = arm.data.bones
NAMES = [g.name for g in suit.vertex_groups]

# limb: bones, where it begins and ends along them, points round and along, how loose, at the end, how much cloth too much, simple points
LIMBS = {
    "Sleeve": dict(upper="upperarm_l", lower="lowerarm_l", end="hand_l", begin=0.16, stop=0.94, round=96, along=150, ease=0.015, hem=0.004, more=0.05, low=(14, 17), bend=75, hang=28),
    "Leg": dict(upper="thigh_l", lower="calf_l", end="foot_l", begin=0.24, stop=0.93, round=120, along=190, ease=0.021, hem=0.010, more=0.05, low=(16, 18), bend=70, hang=0),
}


def weights_at(points):
    """The weights of the body's skin nearest each point."""
    me = suit.data
    tree = BVHTree.FromPolygons([v.co for v in me.vertices], [p.vertices[:] for p in me.polygons])
    w = np.zeros((len(me.vertices), len(NAMES)))
    for v in me.vertices:
        for g in v.groups:
            w[v.index, g.group] = g.weight
    out = np.zeros((len(points), len(NAMES)))
    for i, p in enumerate(points):
        co, no, f, d = tree.find_nearest(Vector(p))
        idx = me.polygons[f].vertices[:]
        near = np.array([1 / max((me.vertices[k].co - co).length, 1e-5) for k in idx])
        out[i] = (w[list(idx)] * near[:, None]).sum(0) / near.sum()
    return out / out.sum(1, keepdims=True)


def smooth_grid(x, times, ends=True):
    for _ in range(times):
        y = (np.roll(x, 1, 1) + np.roll(x, -1, 1)) / 2
        z = x.copy()
        z[1:-1] = (x[:-2] + x[2:]) / 2
        x = 0.5 * x + 0.25 * y + 0.25 * z
    return x


def gauss(x, su, sv):
    """Smooth round the tube and along it, in points."""
    n = x.shape[1]
    f = np.exp(-2 * (np.pi * np.fft.fftfreq(n) * su) ** 2)
    x = np.fft.ifft(np.fft.fft(x, axis=1) * f[None, :, None], axis=1).real
    r = int(3 * sv)
    k = np.exp(-0.5 * (np.arange(-r, r + 1) / sv) ** 2)
    k /= k.sum()
    pad = np.concatenate([2 * x[:1] - x[1:r + 1][::-1], x, 2 * x[-1:] - x[-r - 1:-1][::-1]])
    return np.stack([np.stack([np.convolve(pad[:, i, c], k, "valid") for i in range(n)], 1) for c in range(3)], 2)


def normals(p):
    du = np.roll(p, -1, 1) - np.roll(p, 1, 1)
    dv = np.gradient(p, axis=0)
    n = np.cross(du, dv)
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    t = du / np.linalg.norm(du, axis=2, keepdims=True)
    return n, t


def picture(name, x, path):
    h, w = x.shape[:2]
    im = bpy.data.images.new(name, w, h, alpha=False)
    im.colorspace_settings.name = "Non-Color"
    im.pixels.foreach_set(np.concatenate([x, np.ones((h, w, 1))], 2).astype(np.float32).ravel())
    im.filepath_raw, im.file_format = path, "PNG"
    im.save()


def finer(x, h, w):
    """A larger picture of the same, wrapped round."""
    x = np.concatenate([x, x[:, :1]], 1)
    j = np.linspace(0, x.shape[1] - 1, w + 1)[:-1]
    i = np.linspace(0, x.shape[0] - 1, h)
    j0, i0 = np.minimum(j.astype(int), x.shape[1] - 2), np.minimum(i.astype(int), x.shape[0] - 2)
    a, b = (j - j0)[None, :, None], (i - i0)[:, None, None]
    return (x[i0][:, j0] * (1 - a) + x[i0][:, j0 + 1] * a) * (1 - b) + (x[i0 + 1][:, j0] * (1 - a) + x[i0 + 1][:, j0 + 1] * a) * b


def rest_pose():
    for b in arm.pose.bones:
        b.matrix_basis = Matrix()
    bpy.context.view_layer.update()


def turn(name, axis, degrees):
    """Turns a bone from where it stands about an axis of the world."""
    pb = arm.pose.bones[name]
    m = pb.matrix.copy()
    at = m.to_translation()
    pb.matrix = Matrix.Translation(at) @ Matrix.Rotation(math.radians(degrees), 4, axis) @ Matrix.Translation(-at) @ m
    bpy.context.view_layer.update()


rest_pose()
tree = BVHTree.FromPolygons([v.co for v in suit.data.vertices], [p.vertices[:] for p in suit.data.polygons])
suit.modifiers.new("Collision", "COLLISION")
suit.collision.thickness_outer = 0.003
suit.collision.cloth_friction = 12
report = {}
made = []
for name, L in LIMBS.items():
    if ONLY and name not in ONLY:
        continue
    began = time.time()
    rest_pose()
    a, b, c = (bone[L[k]].head_local for k in ("upper", "lower", "end"))
    nu, nv = L["round"], L["along"]
    u1, u2 = (b - a).length, (c - b).length
    s = np.linspace(L["begin"] * u1, u1 + L["stop"] * u2, nv)
    way = [(a.lerp(b, x / u1) if x < u1 else b.lerp(c, (x - u1) / u2)) for x in s]
    d1, d2 = (b - a).normalized(), (c - b).normalized()
    blend = [min(max((x - u1) / 0.12 + 0.5, 0), 1) for x in s]
    along = [d1.lerp(d2, t).normalized() for t in blend]
    ref = Vector((0, -1, 0))
    r = np.zeros((nv, nu, 1))
    e = np.zeros((nv, nu, 3))
    for i in range(nv):
        p = (ref - ref.dot(along[i]) * along[i]).normalized()
        q = along[i].cross(p)
        for k in range(nu):
            t = 2 * math.pi * k / nu
            d = math.cos(t) * p + math.sin(t) * q
            hit = tree.ray_cast(way[i], d, 0.3)
            r[i, k, 0] = hit[3] if hit[0] else np.nan
            e[i, k] = d[:]
        row = r[i, :, 0]
        m = np.nanmedian(row)
        r[i, :, 0] = np.clip(np.where(np.isnan(row), m, row), 0.6 * m, 1.35 * m)
    r = np.maximum(smooth_grid(r, 60), r * 0.98)
    end = np.clip((np.arange(nv) - 0.88 * nv) / (0.1 * nv), 0, 1)[:, None, None]
    ease = L["ease"] * (1 - end) + L["hem"] * end
    base = np.array([w[:] for w in way])[:, None, :] + e * (r + ease)

    # The fine tube, hung with the skin's weights.
    verts = base.reshape(-1, 3)
    faces = [(i * nu + k, i * nu + (k + 1) % nu, (i + 1) * nu + (k + 1) % nu, (i + 1) * nu + k) for i in range(nv - 1) for k in range(nu)]
    me = bpy.data.meshes.new(name + "Fine")
    me.from_pydata(verts.tolist(), [], faces)
    fine = bpy.data.objects.new(name + "Fine", me)
    scene.collection.objects.link(fine)
    W = weights_at(verts)
    grid = smooth_grid(W.reshape(nv, nu, -1), 12)
    W = grid.reshape(-1, len(NAMES))
    W /= W.sum(1, keepdims=True)
    for g, n in enumerate(NAMES):
        if W[:, g].max() > 1e-3:
            vg = fine.vertex_groups.new(name=n)
            for v in np.nonzero(W[:, g] > 1e-3)[0]:
                vg.add([int(v)], float(W[v, g]), "REPLACE")
    pin = fine.vertex_groups.new(name="pin")
    held = np.zeros(nv)
    held[:3] = 1
    held[-4:] = 1
    for i in np.nonzero(held)[0]:
        pin.add([int(i * nu + k) for k in range(nu)], 1.0, "REPLACE")
    ar = fine.modifiers.new("Armature", "ARMATURE")
    ar.object = arm
    cl = fine.modifiers.new("Cloth", "CLOTH")
    st = cl.settings
    st.quality, st.mass, st.air_damping = 6, 0.35, 2.0
    st.tension_stiffness, st.compression_stiffness = 25, 6
    st.shear_stiffness, st.bending_stiffness = 5, 0.6
    st.tension_damping = st.compression_damping = 8
    st.vertex_group_mass = "pin"
    st.shrink_min = -L["more"]
    cs = cl.collision_settings
    cs.collision_quality, cs.distance_min, cs.use_self_collision, cs.self_distance_min, cs.friction = 2, 0.002, SELF, 0.002, 8

    # The limb's way: it comes to hang, and then it bends or not.
    side = d1.cross(Vector((0, -1, 0))).normalized()
    results = {}
    last = int(A[2])
    for pose, bend in (("rest", 0), ("bent", L["bend"])):
        for pb in arm.pose.bones:
            pb.rotation_mode = "QUATERNION"
        frames = {1: 0.0, 10: 0.0, 45: 1.0}
        for f, much in frames.items():
            rest_pose()
            if L["hang"]:
                turn(L["upper"], Vector((0, 1, 0)), L["hang"] * much)        # the arm comes down to the side
                turn(L["lower"], Vector((1, 0, 0)), -bend * much)             # and the hand comes up in front
            elif bend:
                turn(L["upper"], Vector((1, 0, 0)), -0.5 * bend * much)       # the thigh forward
                turn(L["lower"], Vector((1, 0, 0)), bend * much)              # and the shin back
            for n in (L["upper"], L["lower"]):
                pb = arm.pose.bones[n]
                pb.rotation_quaternion = pb.matrix_basis.to_quaternion()
                pb.keyframe_insert("rotation_quaternion", frame=f)
        cl.point_cache.frame_start, cl.point_cache.frame_end = 1, last
        cl.point_cache.use_disk_cache = False
        scene.frame_start, scene.frame_end = 1, last
        bpy.ops.object.select_all(action="DESELECT")
        for f in range(1, last + 1):
            scene.frame_set(f)
            if f % 10 == 0:
                print('CLOTH frame', f, round(time.time() - began), flush=True)
        dg = bpy.context.evaluated_depsgraph_get()
        ev = fine.evaluated_get(dg)
        got = ev.to_mesh()
        P = np.array([v.co[:] for v in got.vertices])
        ev.to_mesh_clear()
        # Back to the bind pose by the same weights.
        B = np.array([np.array(arm.pose.bones[n].matrix @ bone[n].matrix_local.inverted()) if n in bone else np.eye(4) for n in NAMES])
        T = np.einsum("vg,gij->vij", W, B)
        back = np.einsum("vij,vj->vi", np.linalg.inv(T), np.concatenate([P, np.ones((len(P), 1))], 1))[:, :3]
        results[pose] = back.reshape(nv, nu, 3)
        arm.animation_data_clear()
        me2 = bpy.data.meshes.new(name + "Seen" + pose)
        me2.from_pydata(P.tolist(), [], faces)
        seen = bpy.data.objects.new(name + "Seen_" + pose, me2)
        scene.collection.objects.link(seen)
        print("CLOTH", name, pose, "moved from the smooth tube, mm:", round(float(np.linalg.norm(back - verts, axis=1).mean() * 1000), 1), "at most", round(float(np.linalg.norm(back - verts, axis=1).max() * 1000), 1))

    # The simple tube.
    lu, lv = L["low"]
    knee = np.argmin(np.abs(s - u1)) / (nv - 1)
    t = np.linspace(0, 1, lv)
    rows = np.interp(t, [0, 0.30, 0.70, 1], [0, max(knee - 0.17, 0.05), min(knee + 0.17, 0.95), 1])     # closer at the joint
    su, sv = nu / lu / 2.2, nv / lv / 2.6
    broad = {k: gauss(v, su, sv) for k, v in results.items()}
    ri = np.round(rows * (nv - 1)).astype(int)
    ci = np.round(np.linspace(0, nu, lu + 1)[:-1]).astype(int)
    verts_low, uv, faces_low = [], [], []
    for i in ri:
        for k in [*ci, 0]:
            verts_low.append(broad["rest"][i, k])
    n1 = lu + 1
    for i in range(lv - 1):
        for k in range(lu):
            faces_low.append((i * n1 + k, i * n1 + k + 1, (i + 1) * n1 + k + 1, (i + 1) * n1 + k))
    me = bpy.data.meshes.new(name)
    me.from_pydata([list(map(float, v)) for v in verts_low], [], faces_low)
    layer = me.uv_layers.new(name="UVMap")
    for p in me.polygons:
        for li, vi in zip(p.loop_indices, p.vertices):
            layer.data[li].uv = ((vi % n1) / lu, ri[vi // n1] / (nv - 1))
    low = bpy.data.objects.new(name, me)
    scene.collection.objects.link(low)
    low.shape_key_add(name="Basis")
    key = low.shape_key_add(name="bent")
    for i, row in enumerate(ri):
        for k, col in enumerate([*ci, 0]):
            key.data[i * n1 + k].co = broad["bent"][row, col]
    Wg = W.reshape(nv, nu, -1)
    for g, n in enumerate(NAMES):
        w = np.array([Wg[i, k, g] for i in ri for k in [*ci, 0]])
        if w.max() > 1e-3:
            vg = low.vertex_groups.new(name=n)
            for v in np.nonzero(w > 1e-3)[0]:
                vg.add([int(v)], float(w[v]), "REPLACE")
    # Smooth normals over the seam.
    n0, _ = normals(broad["rest"])
    me.normals_split_custom_set_from_vertices([list(map(float, n0[i, k])) for i in ri for k in [*ci, 0]])
    for p in me.polygons:
        p.use_smooth = True
    m = low.modifiers.new("Armature", "ARMATURE")
    m.object = arm
    low.parent = arm
    low.data.materials.append(bpy.data.materials.new(name))
    H, Wd = (1024, 512)
    for pose, p in results.items():
        n0, t0 = normals(broad[pose])
        b0 = np.cross(n0, t0)
        nn, _ = normals(gauss(p, 1.3, 1.3))
        tn = np.stack([(nn * t0).sum(2), (nn * b0).sum(2), np.maximum((nn * n0).sum(2), 0.05)], 2)
        tn = finer(tn, H, Wd)
        tn /= np.linalg.norm(tn, axis=2, keepdims=True)
        high = finer(((p - broad[pose]) * n0).sum(2)[:, :, None], H, Wd)
        report[f"{name} {pose} folds, mm (from, to)"] = [round(float(np.percentile(high, q) * 1000), 1) for q in (1, 99)]
        lab = f"cloth_{name.lower()}_{pose}"
        # Form in red and green, and the height in blue: 0.5 is the simple tube, 1 is 12 mm out.
        picture(lab, np.concatenate([tn[:, :, :2] * 0.5 + 0.5, np.clip(high / 0.024 + 0.5, 0, 1)], 2), os.path.join(OUT, lab + ".png"))
    me.calc_loop_triangles()
    report[name + " triangles"] = len(me.loop_triangles)
    report[name + " seconds"] = round(time.time() - began)
    made.append(low)
    scene.collection.objects.unlink(fine)

suit.modifiers.remove(suit.modifiers["Collision"])
# The other side is the same in a mirror.
for low in list(made):
    other = low.copy()
    other.data = low.data.copy()
    other.name = other.data.name = low.name + "R"
    scene.collection.objects.link(other)
    for kb in other.data.shape_keys.key_blocks:
        for v in kb.data:
            v.co.x = -v.co.x
    for v in other.data.vertices:
        v.co.x = -v.co.x
    split = [Vector((-n.vector.x, n.vector.y, n.vector.z)) for n in low.data.corner_normals]
    vn = {}
    for l, n in zip(low.data.loops, split):
        vn[l.vertex_index] = n
    other.data.flip_normals()
    other.data.normals_split_custom_set_from_vertices([vn[i] for i in range(len(other.data.vertices))])
    turned = {"l": "r", "r": "l"}
    for g in other.vertex_groups:
        if g.name[-2:] in ("_l", "_r"):
            g.name = "swap " + g.name[:-1] + turned[g.name[-1]]
    for g in other.vertex_groups:
        g.name = g.name.removeprefix("swap ")
    made.append(other)
# What lies under the cloth is taken away and not only hidden.
bm = bmesh.new()
bm.from_mesh(suit.data)
under = set()
for low in made:
    side = "r" if low.name.endswith("R") else "l"
    L = LIMBS[low.name.removesuffix("R")]
    a, b, c = (bone[L[k][:-1] + side].head_local for k in ("upper", "lower", "end"))
    group = {suit.vertex_groups[L[k][:-1] + side].index for k in ("upper", "lower")}
    layer = bm.verts.layers.deform.verify()
    for v in bm.verts:
        if sum(w for g, w in v[layer].items() if g in group) < 0.6:
            continue
        t1, t2 = (v.co - a).dot((b - a).normalized()), (v.co - b).dot((c - b).normalized())
        if t1 > L["begin"] * (b - a).length + 0.03 and t2 < L["stop"] * (c - b).length - 0.03:
            under.add(v)
gone = [f for f in bm.faces if all(v in under for v in f.verts)]
report["undersuit triangles taken away"] = sum(len(f.verts) - 2 for f in gone)
bmesh.ops.delete(bm, geom=gone, context="FACES")
bm.to_mesh(suit.data)
bm.free()
for b in arm.pose.bones:
    b.rotation_mode = "QUATERNION"
    b.matrix_basis = stand[b.name]
bpy.context.view_layer.update()
print("CLOTH", json.dumps(report))
tag = os.path.splitext(os.path.basename(A[0]))[0] + "-cloth"
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, tag + ".blend"))
bpy.ops.object.select_all(action="DESELECT")
for o in bpy.data.objects:
    if o is arm or (o.parent is arm and o.type == "MESH"):
        o.select_set(True)
bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, tag + ".glb"), use_selection=True, export_rest_position_armature=False, export_animations=False,
                          export_materials="EXPORT", export_image_format="NONE", export_tangents=False, export_apply=False, export_morph=True, export_morph_normal=True, export_def_bones=False)
