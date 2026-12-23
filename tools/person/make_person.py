"""Makes a person with MPFB, without a window, and writes it as a glTF binary that Godot binds to its humanoid profile.

  blender -b --offline-mode --factory-startup --python-exit-code 7 -P make_person.py -- people.json bones.json <who> <out folder> [reduce]

Bones have the names of today's body. The bind pose is MPFB's own relaxed one, and the rest pose of the nodes stands as
today's body does, with straight arms, so that the same movements and holds fit: nothing is deformed twice.
"""
import bpy, bmesh, sys, os, json, math, importlib
import numpy as np
from mathutils import Vector, Matrix, Quaternion

ARGS = sys.argv[sys.argv.index("--") + 1:]
SPEC = json.load(open(ARGS[0]))[ARGS[2]]
REF = {k.lower(): Vector(v) for k, v in json.load(open(ARGS[1])).items()}
WHO, OUT = ARGS[2], ARGS[3]
REDUCE = "reduce" in ARGS[4:]
# Triangles of the reduced parts: the face is worth most, then the hands.
BUDGET = {"Head": 3600, "Hands": 1500, "Undersuit": 3000, "Hair": 1100, "Lashes": 120, "Brows": 100}

bpy.ops.preferences.addon_enable(module="bl_ext.user_default.mpfb")
M = "bl_ext.user_default.mpfb.services."
HumanService = importlib.import_module(M + "humanservice").HumanService
AssetService = importlib.import_module(M + "assetservice").AssetService
TargetService = importlib.import_module(M + "targetservice").TargetService
LocationService = importlib.import_module(M + "locationservice").LocationService


def clear():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)


def human(scale):
    body = HumanService.create_human(macro_detail_dict=SPEC["macro"], scale=scale)
    root = LocationService.get_mpfb_data("targets")
    for name, weight in SPEC["targets"].items():
        TargetService.load_target(body, os.path.join(root, name + ".target.gz"), weight=weight)
    return body


def height(body):
    e = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    m = e.to_mesh()
    z = [v.co.z for v in m.vertices]
    e.to_mesh_clear()
    return max(z) - min(z)


def triangles(o):
    o.data.calc_loop_triangles()
    return len(o.data.loop_triangles)


def activate(o):
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o


# The height's slider first, so that the proportions follow, and the last per cent by scale.
clear()
lo, hi = 0.05, 1.0
for _ in range(9):
    SPEC["macro"]["height"] = (lo + hi) / 2
    b = human(0.1)
    h = height(b)
    bpy.data.objects.remove(b)
    lo, hi = ((lo + hi) / 2, hi) if h < SPEC["height"] else (lo, (lo + hi) / 2)
body = human(0.1 * SPEC["height"] / h)
print("PERSON height slider", round(SPEC["macro"]["height"], 3), "scale", round(SPEC["height"] / h, 4))
arm = HumanService.add_builtin_rig(body, "game_engine")
parts = {}
for part, sub, file, kind in [("Eyes", "eyes", "low-poly", "Eyes"), ("Brows", "eyebrows", SPEC["brows"], "Eyebrows"),
                              ("Lashes", "eyelashes", SPEC["lashes"], "Eyelashes"), ("Hair", "hair", SPEC["hair"], "Hair")]:
    path = AssetService.find_asset_absolute_path(file + ".mhclo", asset_subdir=sub)
    parts[part] = HumanService.add_mhclo_asset(path, body, asset_type=kind, subdiv_levels=0)

# The form is baked: one mesh without sliders, helpers or hidden parts.
activate(body)
if body.data.shape_keys:
    bpy.ops.object.shape_key_remove(all=True, apply_mix=True)
for o in [body, *parts.values()]:
    for m in list(o.modifiers):
        o.modifiers.remove(m)
    o.parent = None
    o.data.transform(o.matrix_world)
    o.matrix_world = Matrix()
arm.data.transform(arm.matrix_world)
arm.matrix_world = Matrix()
keep = body.vertex_groups["body"].index
bm = bmesh.new()
bm.from_mesh(body.data)
layer = bm.verts.layers.deform.verify()
bmesh.ops.delete(bm, geom=[v for v in bm.verts if v[layer].get(keep, 0) < 0.5], context="VERTS")
bm.to_mesh(body.data)
bm.free()
arm.name = arm.data.name = "Armature"
DEFORM = {b.name for b in arm.data.bones}
print("PERSON body as it comes", triangles(body), "triangles;", {k: triangles(o) for k, o in parts.items()})


# ---- bones that the rig has not: the eyes, and an end for each finger and toe.
eyes = parts["Eyes"]
places = np.array([v.co[:] for v in eyes.data.vertices])
EYE = {}
for side, mask in (("l", places[:, 0] > 0), ("r", places[:, 0] < 0)):
    one = places[mask]
    EYE[side] = Vector((one.min(0) + one.max(0)) / 2)
# The rig's finger joints lie near the back of the finger. A finger that is closed on a form by its bones and one
# thickness wants them in the middle, so each is moved to the middle of the skin round it.
MIDDLE = {}
seen = np.array([v.co[:] for v in body.data.vertices])
for side in "lr":
    for finger in ("thumb", "index", "middle", "ring", "pinky"):
        chain = [arm.data.bones[f"{finger}_0{i}_{side}"] for i in (1, 2, 3)]
        idx = {body.vertex_groups[b.name].index for b in chain}
        own = np.array([sum(g.weight for g in v.groups if g.group in idx) > 0.5 for v in body.data.vertices])
        joints = [b.head_local for b in chain] + [chain[2].tail_local]
        for i in range(1, 4):
            along = np.array(((joints[min(i + 1, 3)] - joints[i - 1]).normalized())[:])
            to = seen[own] - np.array(joints[i][:])
            slab = to[(np.abs(to @ along) < 0.006) & (np.linalg.norm(to, axis=1) < 0.03)]
            if len(slab) > 5:
                # The middle of its thickness, not of its points, which are thicker where the form is finer.
                off = slab - np.outer(slab @ along, along)
                a1 = np.cross(along, [0.0, 0.0, 1.0]); a1 /= np.linalg.norm(a1)
                a2 = np.cross(along, a1)
                shift = sum(((off @ q).max() + (off @ q).min()) / 2 * q for q in (a1, a2))
                MIDDLE[(finger, i, side)] = joints[i] + Vector(shift)
activate(arm)
bpy.ops.object.mode_set(mode="EDIT")
eb = arm.data.edit_bones
for (finger, i, side), place in MIDDLE.items():
    eb[f"{finger}_0{i}_{side}"].tail = place
    if i < 3:
        eb[f"{finger}_0{i + 1}_{side}"].head = place
eb["Root"].name = "root"
for side in "lr":
    e = eb.new(f"eye_{side}")
    e.head, e.tail, e.parent = EYE[side], EYE[side] + Vector((0, -0.03, 0)), eb["head"]
    for finger in ("thumb", "index", "middle", "ring", "pinky"):
        last = eb[f"{finger}_03_{side}"]
        e = eb.new(f"{finger}_04_leaf_{side}")
        e.head, e.tail, e.parent = last.tail, last.tail + (last.tail - last.head) * 0.4, last
    last = eb[f"ball_{side}"]
    e = eb.new(f"ball_leaf_{side}")
    e.head, e.tail, e.parent = last.tail, last.tail + (last.tail - last.head) * 0.4, last
for e in eb:
    e.use_connect = False
bpy.ops.object.mode_set(mode="OBJECT")
bone = arm.data.bones


def head_of(name):
    return bone[name].head_local.copy()


# ---- the parts: skin that is seen, and an undersuit over the rest.
def group_weights(o, names):
    idx = {o.vertex_groups[n].index for n in names if n in o.vertex_groups}
    return np.array([sum(g.weight for g in v.groups if g.group in idx) for v in o.data.vertices])


def bisected(source, name, cuts, keep_far):
    """A copy cut by planes, each within its own bones; keeps the side toward the hands and the head, or the other."""
    o = source.copy()
    o.data = source.data.copy()
    o.name = o.data.name = name
    bpy.context.collection.objects.link(o)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    layer = bm.verts.layers.deform.verify()
    far = set()
    for at, along, names, reach in cuts:
        idx = {o.vertex_groups[n].index for n in names}

        def inside(v):
            return sum(w for g, w in v[layer].items() if g in idx) > 0.02 and (v.co - at).length < reach
        faces = [f for f in bm.faces if any(inside(v) for v in f.verts)]
        geom = list({e for f in faces for e in f.edges} | {v for f in faces for v in f.verts}) + faces
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=at, plane_no=along, dist=1e-5)
        bm.verts.ensure_lookup_table()
        far |= {f for f in bm.faces if all(inside(v) for v in f.verts) and (f.calc_center_median() - at).dot(along) > 0}
    gone = [f for f in bm.faces if (f in far) != keep_far]
    bmesh.ops.delete(bm, geom=gone, context="FACES")
    bm.to_mesh(o.data)
    bm.free()
    return o


neck, skull = head_of("neck_01"), head_of("head")
up = (skull - neck).normalized()


def cuts(sleeve, collar):
    made = [(neck.lerp(skull, 0.42) - collar * up, up, ["neck_01", "head"], 0.5)]
    for side in "lr":
        wrist, elbow = head_of(f"hand_{side}"), head_of(f"lowerarm_{side}")
        along = (wrist - elbow).normalized()
        fingers = [n for n in DEFORM if n.endswith("_" + side) and n.split("_")[0] in ("hand", "thumb", "index", "middle", "ring", "pinky", "lowerarm")]
        made.append((wrist - (0.012 + sleeve) * along, along, fingers, 0.4))
    return made


skin = bisected(body, "Skin", cuts(0.025, 0.02), True)
suit = bisected(body, "Undersuit", cuts(0, 0), False)


def dress(o):
    """Cloth lies over the hollows of the body and not in them: drawn smooth, and nowhere nearer the skin than it is thick."""
    me = o.data
    n = len(me.vertices)
    at = np.array([v.co[:] for v in me.vertices])
    normal = np.array([v.normal[:] for v in me.vertices])
    edges = np.array([e.vertices[:] for e in me.edges])
    count = np.bincount(edges.ravel(), minlength=n)[:, None]
    uses = {}
    for p in me.polygons:
        for k in p.edge_keys:
            uses[k] = uses.get(k, 0) + 1
    rim = np.zeros(n, bool)
    for k, u in uses.items():
        if u == 1:
            rim[list(k)] = True
    foot = np.clip((0.09 - at[:, 2]) / 0.03, 0, 1)
    wide = np.clip((at[:, 2].max() - 0.13 - at[:, 2]) / 0.05, 0, 1) * np.clip(np.abs(at[:, 2] - at[:, 2].min()) / 0.25, 0, 1)
    thick = 0.0045 + 0.006 * wide + 0.008 * foot
    p = at + normal * thick[:, None]
    tight = np.where(foot > 0.5, -0.02, 0.003 + 0.004 * wide)
    for _ in range(120):
        total = np.zeros_like(p)
        np.add.at(total, edges[:, 0], p[edges[:, 1]])
        np.add.at(total, edges[:, 1], p[edges[:, 0]])
        moved = p + 0.5 * (total / count - p)
        moved[rim] = p[rim]
        over = ((moved - at) * normal).sum(1)
        p = moved + normal * np.maximum(tight - over, 0)[:, None]
    # A plain boot: at each length of the foot a rounded box round it, so that no toe is seen.
    floor = at[:, 2].min() - 0.012
    for side in (1, -1):
        ankle, ball = head_of("foot_l" if side > 0 else "foot_r"), head_of("ball_l" if side > 0 else "ball_r")
        ahead = np.array([ball.x - ankle.x, ball.y - ankle.y]); ahead /= np.linalg.norm(ahead)
        aside = np.array([-ahead[1], ahead[0]])
        near = np.where((at[:, 0] * side > 0) & (at[:, 2] < ankle.z + 0.02))[0]
        q = at[near][:, :2] - np.array([ankle.x, ankle.y])
        u, v, z = q @ ahead, q @ aside, at[near][:, 2]
        tip = u.max() + 0.012
        for k, i in enumerate(near):
            here = np.abs(u - min(u[k], tip - 0.07)) < 0.018
            lo, hi, top = v[here].min() - 0.007, v[here].max() + 0.007, max(z[here].max() + 0.01, floor + 0.062)
            shrink = math.sqrt(max(1 - max((u[k] - (tip - 0.075)) / 0.082, 0) ** 2.4, 0.05))
            my, mz, hy, hz = (lo + hi) / 2, (top + floor) / 2, (hi - lo) / 2 * shrink, (top - floor) / 2 * (0.5 + 0.5 * shrink)
            a, b = (v[k] - my) / hy, (z[k] - mz) / hz
            size = (abs(a) ** 3.5 + abs(b) ** 3.5) ** (1 / 3.5)
            on = np.clip((u[k] - 0.01) / 0.05, 0, 1)
            if size > 1e-3 and on > 0:
                w = my + a / size * hy
                xy = np.array([ankle.x, ankle.y]) + ahead * u[k] + aside * w
                goal = np.array([xy[0], xy[1], mz * 1.0 + b / size * hz - (1 - shrink) * 0.01])
                p[i] = p[i] * (1 - on) + goal * on
    p[:, 2] = np.maximum(p[:, 2], floor)
    for v, q in zip(me.vertices, p):
        v.co = q
    # A rim with a thickness, which goes in to the skin.
    bm = bmesh.new()
    bm.from_mesh(me)
    rims = [e for e in bm.edges if e.is_boundary]
    made = bmesh.ops.extrude_edge_only(bm, edges=rims)["geom"]
    bm.normal_update()
    new = [g for g in made if isinstance(g, bmesh.types.BMVert)]
    centres = [neck.lerp(skull, 0.42)] + [head_of(f"hand_{s}") for s in "lr"]
    for v in new:
        c = min(centres, key=lambda q: (q - v.co).length)
        v.co += (c - v.co).normalized() * 0.006
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()


dress(suit)
bpy.data.objects.remove(body)


def split(o, names, first, other):
    """The skin in two: the head and the hands, each with triangles of its own."""
    w = group_weights(o, names)
    second = o.copy()
    second.data = o.data.copy()
    bpy.context.collection.objects.link(second)
    for ob, on in ((o, True), (second, False)):
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        bm.verts.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if (w[v.index] > 0.5) != on], context="VERTS")
        bm.to_mesh(ob.data)
        bm.free()
    o.name = o.data.name = first
    second.name = second.data.name = other
    return o, second


headpart, hands = split(skin, ["head", "neck_01", "spine_03", "clavicle_l", "clavicle_r"], "Head", "Hands")
for side in "lr":
    g = eyes.vertex_groups.get(f"eye_{side}") or eyes.vertex_groups.new(name=f"eye_{side}")
    inside = [v.index for v in eyes.data.vertices if (v.co.x > 0) == (side == "l")]
    for other in eyes.vertex_groups:
        other.remove(inside)
    g.add(inside, 1, "REPLACE")
eyes.name = eyes.data.name = "Eyes"
parts = {"Head": headpart, "Hands": hands, "Undersuit": suit, **parts}


def cull(o):
    """Takes away what nobody sees of the head: the mouth's inside, and the scalp that is well under the hair."""
    from mathutils.bvhtree import BVHTree
    hair = BVHTree.FromPolygons([v.co for v in parts["Hair"].data.vertices], [p.vertices[:] for p in parts["Hair"].data.polygons])
    scalp = o.vertex_groups["scalp"].index
    bm = bmesh.new()
    bm.from_mesh(o.data)
    layer, uv = bm.verts.layers.deform.verify(), bm.loops.layers.uv.active
    before = len(bm.faces)
    mouth = [f for f in bm.faces if all(l[uv].uv.x < 0.2 for l in f.loops)]
    bmesh.ops.delete(bm, geom=mouth, context="FACES")
    under = set()
    for v in bm.verts:
        if v[layer].get(scalp, 0) > 0.5:
            hit = hair.ray_cast(v.co - v.normal * 0.004, v.normal, 0.045)
            if hit[0]:
                under.add(v)
    # Not at the hair's edge, where the scalp is seen between the strands.
    for _ in range(3):
        under = {v for v in under if all(e.other_vert(v) in under for e in v.link_edges)}
    bmesh.ops.delete(bm, geom=list(under), context="VERTS")
    print("PERSON of the head's faces", before, "the mouth's inside took", len(mouth), "and the scalp", before - len(mouth) - len(bm.faces))
    bm.to_mesh(o.data)
    bm.free()


for name, o in parts.items():
    o.name = o.data.name = name
    if REDUCE and name == "Head":
        cull(o)
    if REDUCE and name in BUDGET and triangles(o) > BUDGET[name]:
        activate(o)
        m = o.modifiers.new("d", "DECIMATE")
        m.ratio = BUDGET[name] / triangles(o)
        if name == "Head":
            # The mouth's inside, the ears and the back of the head give the most.
            face = o.vertex_groups.new(name="keep")
            front = skull + Vector((0, -0.09, 0.01))
            ears = o.vertex_groups["ears"].index if "ears" in o.vertex_groups else -1
            for v in o.data.vertices:
                away = min(max(((v.co - front).length - 0.075) / 0.05, 0.0), 1.0)
                ear = any(g.group == ears and g.weight > 0.5 for g in v.groups)
                # The more, the more is taken.
                face.add([v.index], 0.03 + (0.25 if ear else 0.97) * away, "REPLACE")
            m.vertex_group, m.vertex_group_factor = "keep", 1.0
        bpy.ops.object.modifier_apply(modifier="d")
    for g in [g for g in o.vertex_groups if g.name not in bone]:
        o.vertex_groups.remove(g)
    for p in o.data.polygons:
        p.use_smooth = True
    o.data.materials.clear()
    o.data.materials.append(bpy.data.materials.new(name))
    m = o.modifiers.new("Armature", "ARMATURE")
    m.object = arm
    o.parent = arm


# ---- the rest pose of the nodes: today's body's.
def basis(d, n):
    d = d.normalized()
    n = (n - n.dot(d) * d).normalized()
    return Matrix((d, n, d.cross(n))).transposed()


def arc(a, b):
    return a.normalized().rotation_difference(b.normalized()).to_matrix()


def ref(name):
    return REF[name.lower()]


turned = {b.name: Matrix.Identity(3) for b in bone}
for side, out in (("l", 1), ("r", -1)):
    n = lambda s: f"{s}_{side}"
    u, f, h = head_of(n("upperarm")), head_of(n("lowerarm")), head_of(n("hand"))
    hinge = (f - u).cross(h - f)
    level = Vector((0, 0, -out))
    turned[n("upperarm")] = basis(ref(n("lowerarm")) - ref(n("upperarm")), level) @ basis(f - u, hinge).transposed()
    fore = ref(n("hand")) - ref(n("lowerarm"))
    first = basis(fore, level) @ basis(h - f, hinge).transposed()
    across = lambda at: at(n("pinky_01")) - at(n("index_01"))
    hand = basis(ref(n("middle_01")) - ref(n("hand")), across(ref)) @ basis(head_of(n("middle_01")) - h, across(head_of)).transposed()
    rest = (hand @ first.transposed()).to_quaternion()
    if rest.w < 0:
        rest.negate()
    d = fore.normalized()
    roll = 2 * math.atan2(Vector((rest.x, rest.y, rest.z)).dot(d), rest.w)
    print("PERSON the hand is rolled", round(math.degrees(roll)), "degrees from the elbow's hinge,", side)
    turned[n("lowerarm")] = Quaternion(d, roll * 0.5).to_matrix() @ first
    turned[n("hand")] = hand
    for finger in ("thumb", "index", "middle", "ring", "pinky"):
        before = hand
        for i in range(1, 4):
            a, b = n(f"{finger}_0{i}"), n(f"{finger}_0{i + 1}" + ("_leaf" if i == 3 else ""))
            before = arc(before @ (head_of(b) - head_of(a)), ref(b) - ref(a)) @ before
            turned[a] = turned[b] = before
    t = arc(head_of(n("calf")) - head_of(n("thigh")), ref(n("calf")) - ref(n("thigh")))
    turned[n("thigh")] = t
    flat = lambda v: Vector((v.x, v.y, 0))
    c = arc(t @ (head_of(n("foot")) - head_of(n("calf"))), ref(n("foot")) - ref(n("calf"))) @ t   # today's shin leans, and the movements reckon with it
    turned[n("calf")] = c
    turned[n("foot")] = turned[n("ball")] = turned[n("ball_leaf")] = arc(flat(head_of(n("ball")) - head_of(n("foot"))), Vector((0, -1, 0)))

at = {}
for b in bone:  # parents come first
    if b.parent is None:
        at[b.name] = Vector()
    elif b.parent.parent is None:
        at[b.name] = b.head_local.copy()
    else:
        at[b.name] = at[b.parent.name] + turned[b.parent.name] @ (b.head_local - b.parent.head_local)
activate(arm)
bpy.ops.object.mode_set(mode="POSE")
for b in bone:
    arm.pose.bones[b.name].matrix = Matrix.Translation(at[b.name]) @ (turned[b.name] @ b.matrix_local.to_3x3()).to_4x4()
    bpy.context.view_layer.update()
bpy.ops.object.mode_set(mode="OBJECT")
deps = bpy.context.evaluated_depsgraph_get()


def posed(o):
    e = o.evaluated_get(deps)
    m = e.to_mesh()
    p = np.array([v.co[:] for v in m.vertices])
    e.to_mesh_clear()
    return p


ground = posed(suit)[:, 2].min()
# The root stays in the origin, from which the movements reckon the hips' height: the hips are moved, and all with them.
arm.pose.bones["pelvis"].matrix = Matrix.Translation(Vector((0, 0.05, -ground))) @ arm.pose.bones["pelvis"].matrix
bpy.context.view_layer.update()
deps = bpy.context.evaluated_depsgraph_get()
top = max(posed(headpart)[:, 2].max(), 0)
j = {b.name: arm.pose.bones[b.name].head.copy() for b in bone}
sole = posed(suit)
sole = sole[(sole[:, 2] < 0.05) & (sole[:, 0] > 0)]
measures = {
    "height": top, "eye height": j["eye_l"].z, "between the eyes": j["eye_l"].x * 2, "neck's joint": j["neck_01"].z, "head's joint": j["head"].z,
    "shoulder's joint, height": j["upperarm_l"].z, "between the shoulders' joints": j["upperarm_l"].x * 2,
    "upper arm": (j["lowerarm_l"] - j["upperarm_l"]).length, "forearm": (j["hand_l"] - j["lowerarm_l"]).length,
    "wrist to middle knuckle": (j["middle_01_l"] - j["hand_l"]).length, "wrist to middle finger's end": (j["middle_04_leaf_l"] - j["hand_l"]).length,
    "hip's joint, height": j["thigh_l"].z, "thigh": (j["calf_l"] - j["thigh_l"]).length, "shin": (j["foot_l"] - j["calf_l"]).length,
    "ankle's joint, height": j["foot_l"].z, "ankle to ball": -(j["ball_l"].y - j["foot_l"].y), "foot, with its sock": sole[:, 1].max() - sole[:, 1].min(),
}
tri = {name: triangles(o) for name, o in parts.items()}
print("PERSON triangles", sum(tri.values()), tri)
os.makedirs(OUT, exist_ok=True)
tag = WHO + ("-reduced" if REDUCE else "")
json.dump({"measures": {k: round(float(v), 4) for k, v in measures.items()}, "triangles": tri, "joints": {k: [round(x, 4) for x in v] for k, v in j.items()}}, open(os.path.join(OUT, tag + ".json"), "w"), indent=1)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, tag + ".blend"))
bpy.ops.object.select_all(action="DESELECT")
for o in [arm, *parts.values()]:
    o.select_set(True)
bpy.ops.export_scene.gltf(filepath=os.path.join(OUT, tag + ".glb"), use_selection=True, export_rest_position_armature=False, export_animations=False,
                          export_materials="EXPORT", export_image_format="NONE", export_tangents=False, export_apply=False, export_def_bones=False)
print("PERSON written", tag)
