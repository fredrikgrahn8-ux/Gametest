"""Makes a person with MPFB, without a window, and writes it as a glTF binary that Godot binds to its humanoid profile.

  blender -b --offline-mode --factory-startup --python-exit-code 7 -P make_person.py -- people.json bones.json <who> <out folder>

Bones have the names of today's body, and two for each eye beside: the eye itself and its upper lid. The bind pose is MPFB's own relaxed
one, and the rest pose of the nodes stands as today's body does, with straight arms, so that the same movements and holds fit: nothing is
deformed twice. Three levels of detail come out: the parts near by, the same parts with a third of the triangles, and one form for far away.
Beside it lies a .blend with the head and the hands as they were before anything was taken from them, which skin.py paints from.
"""
import bpy, bmesh, sys, os, json, math, importlib
import numpy as np
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import hair as hairs  # noqa: E402
sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
from tool_paths import allowed  # noqa: E402

ARGS = sys.argv[sys.argv.index("--") + 1:]
SPEC = json.load(open(allowed(ARGS[0])))[ARGS[2]]
REF = {k.lower(): Vector(v) for k, v in json.load(open(allowed(ARGS[1]))).items()}
WHO, OUT = ARGS[2], allowed(ARGS[3])
# Triangles of the parts near by, a little farther off, and in the one form for far away. The face is worth most, then the hands.
BUDGET = {"Head": (3650, 1150, 230), "Hands": (1650, 420, 90), "Undersuit": (4300, 1100, 330), "Hair": (700, 260, 90), "Eyes": (232, 40, 0)}
# Whoever is seen from one side only, or wears more, may do with fewer.
BUDGET.update(SPEC.get("budget", {}))
LIDS = {"l": "left", "r": "right"}
LID_KEYS = {}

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
    # The lids rest a little way down, as they do in one who has looked into the wind all day.
    for side, word in LIDS.items():
        TargetService.load_target(body, os.path.join(root, "expression", "units", "caucasian", f"eye-{word}-closure.target.gz"), weight=SPEC["lids"])
        LID_KEYS[side] = body.data.shape_keys.key_blocks[-1].name
    return body


def form(body):
    """Where every point of the body is with its sliders as they stand."""
    keys = body.data.shape_keys
    if not keys:
        return np.array([v.co[:] for v in body.data.vertices])
    at = np.array([k.co[:] for k in keys.reference_key.data])
    base = at.copy()
    for k in keys.key_blocks[1:]:
        if k.value:
            at += (np.array([q.co[:] for q in k.data]) - base) * k.value
    return at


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
for part, sub, file, kind in [("Eyes", "eyes", "low-poly", "Eyes"), ("Brows", "eyebrows", SPEC["brows"], "Eyebrows")]:
    path = AssetService.find_asset_absolute_path(file + ".mhclo", asset_subdir=sub)
    parts[part] = HumanService.add_mhclo_asset(path, body, asset_type=kind, subdiv_levels=0)

# How the lids go when the eyes are shut: from where they rest to all the way.
rests = form(body)
shut = {}
for side, name in LID_KEYS.items():
    key = body.data.shape_keys.key_blocks[name]
    key.value = 1
    shut[side] = (form(body) - rests) * body.matrix_world.to_scale()[0]
    key.value = SPEC["lids"]
assert np.abs(form(body) - rests).max() < 1e-6
for side in LIDS:
    a = body.data.attributes.new("shut_" + side, "FLOAT_VECTOR", "POINT")
    a.data.foreach_set("vector", shut[side].astype(np.float32).ravel())

# What the face does by what happens to one, each of several of MPFB's sliders: drawn together under a load, held against the cold and the rain, and with one eye nearly shut behind a sight.
SAYS = {
    "strains": {"eyebrows-left-down": 0.8, "eyebrows-right-down": 0.8, "mouth-compression": 0.8, "mouth-retraction": 0.45, "nose-compression": 0.5, "eye-left-slit": 0.5, "eye-right-slit": 0.5, "nose-left-dilatation": 0.5, "nose-right-dilatation": 0.5},
    "braces": {"eyebrows-left-down": 0.45, "eyebrows-right-down": 0.45, "eyebrows-left-inner-up": 0.2, "eyebrows-right-inner-up": 0.2, "eye-left-slit": 0.65, "eye-right-slit": 0.65, "mouth-compression": 0.35, "mouth-depression": 0.6},
    "aims": {"eyebrows-left-down": 0.75, "eyebrows-right-down": 0.4, "eye-left-slit": 1.0, "eye-right-slit": 0.25, "mouth-compression": 0.5},
}
for name, units in SAYS.items():
    made = []
    for unit, weight in units.items():
        TargetService.load_target(body, os.path.join(LocationService.get_mpfb_data("targets"), "expression", "units", "caucasian", unit + ".target.gz"), weight=weight)
        made.append(body.data.shape_keys.key_blocks[-1])
        made[-1].value = weight
    says = (form(body) - rests) * body.matrix_world.to_scale()[0]
    for key in made:
        key.value = 0
    print("PERSON", name, "moves the face by at most", round(float(np.linalg.norm(says, axis=1).max()) * 1000, 1), "mm")
    a = body.data.attributes.new("says_" + name, "FLOAT_VECTOR", "POINT")
    a.data.foreach_set("vector", says.astype(np.float32).ravel())
assert np.abs(form(body) - rests).max() < 1e-6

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
# The brows are painted on the skin; of MPFB's own only the place is kept.
BROWS = np.array([v.co[:] for v in parts["Brows"].data.vertices])
bpy.data.objects.remove(parts.pop("Brows"))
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
# The hips' bone turns about the same place between the hips' joints as today's body's. MPFB's is 4 cm higher, and in a sprint, where the hips turn the most, a planted
# foot then slid 5 cm.
hips = (eb["thigh_l"].head + eb["thigh_r"].head) / 2 - (REF["thigh_l"] + REF["thigh_r"]) / 2 + REF["pelvis"]
eb["pelvis"].tail += hips - eb["pelvis"].head
eb["pelvis"].head = hips
# And the ball of the foot is as far before the ankle and under it as there, for legs as long as these: it is by the ball's height that one tells when a
# foot has landed. A shorter foot may want it a little nearer, or it is never seen to be flat in a jog.
for side in "lr":
    ankle, ball, foot = eb[f"foot_{side}"].head, eb[f"ball_{side}"], REF[f"ball_{side}"] - REF[f"foot_{side}"]
    legs = ((eb[f"calf_{side}"].head - eb[f"thigh_{side}"].head).length + (ankle - eb[f"calf_{side}"].head).length) / (
        (REF[f"calf_{side}"] - REF[f"thigh_{side}"]).length + (REF[f"foot_{side}"] - REF[f"calf_{side}"]).length)
    ahead = Vector((ball.head.x - ankle.x, ball.head.y - ankle.y, 0)).normalized()
    goal = ankle + ahead * math.hypot(foot.x, foot.y) * legs * SPEC["ball"] + Vector((0, 0, foot.z * legs))
    ball.tail += goal - ball.head
    ball.head = goal
for side in "lr":
    for name in (f"eye_{side}", f"lid_{side}"):
        e = eb.new(name)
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


skin = bisected(body, "Skin", cuts(0.025, 0.032), True)
suit = bisected(body, "Undersuit", cuts(0, 0), False)


# ---- the undersuit: thick wool that lies over the body and not in its hollows. It is made as one closed form, so that nothing is left in it of toes
# and folds of skin, and is opened again at the collar and the wrists.
LIMBS = {"torso": ["pelvis", "spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "neck_01", "head"]}
for side in "lr":
    LIMBS["arm_" + side] = [f"upperarm_{side}", f"lowerarm_{side}", f"hand_{side}"]
    LIMBS["leg_" + side] = [f"thigh_{side}", f"calf_{side}", f"foot_{side}", f"ball_{side}"]


def lines(limb):
    """The middle of a limb: from joint to joint."""
    if limb == "torso":
        low = head_of("pelvis") - Vector((0, 0, 0.12))
        return [low, head_of("spine_01"), head_of("spine_03"), neck.lerp(skull, 0.5)]
    side = limb[-1]
    names = [f"upperarm_{side}", f"lowerarm_{side}", f"hand_{side}"] if limb[0] == "a" else [f"thigh_{side}", f"calf_{side}", f"foot_{side}"]
    return [head_of(n) for n in names]


def along(limb, p):
    """How far along a limb's middle each place is, in metres, and the way out from there."""
    at = [np.array(q[:]) for q in lines(limb)]
    best, far, out = np.full(len(p), 9e9), np.zeros(len(p)), np.zeros((len(p), 3))
    gone = 0.0
    for i, (one, two) in enumerate(zip(at, at[1:])):
        d = two - one
        long = np.linalg.norm(d)
        t = ((p - one) @ d) / (long * long)
        t = np.clip(t, -np.inf if i == 0 else 0, np.inf if i == len(at) - 2 else 1)
        away = p - one - t[:, None] * d
        r = np.linalg.norm(away, axis=1)
        near = r < best
        best[near], far[near], out[near] = r[near], (gone + t * long)[near], (away / np.maximum(r, 1e-9)[:, None])[near]
        gone += long
    return far, out, best


def drawn(p, edges, n, times, pull=0.5, hold=None):
    count = np.maximum(np.bincount(edges.ravel(), minlength=n), 1)[:, None]
    for _ in range(times):
        total = np.zeros_like(p)
        np.add.at(total, edges[:, 0], p[edges[:, 1]])
        np.add.at(total, edges[:, 1], p[edges[:, 0]])
        moved = p + pull * (total / count - p)
        p = moved if hold is None else hold(p, moved)
    return p


def arrays(o):
    me = o.data
    return np.array([v.co[:] for v in me.vertices]), np.array([v.normal[:] for v in me.vertices]), np.array([e.vertices[:] for e in me.edges])


def limb_of(o):
    """Which limb each point belongs to."""
    w = np.stack([group_weights(o, names) for names in LIMBS.values()], 1)
    return np.array(list(LIMBS))[np.argmax(w, 1)]


def limb_at(o, named, w):
    """The same, of weights that are not yet the form's own."""
    kinds = list(LIMBS)
    share = np.stack([w[:, [i for i, q in enumerate(named) if q in LIMBS[kind]]].sum(1) for kind in kinds], 1)
    return np.array(kinds)[np.argmax(share, 1)]


def put(o, p):
    for v, q in zip(o.data.vertices, p):
        v.co = q
    o.data.update()


def dress(o):
    source = body
    at, normal, edges = arrays(o)
    n = len(at)
    limb = limb_of(o)
    out, far = np.zeros_like(at), np.zeros(n)
    for name in LIMBS:
        k = limb == name
        if k.any():
            far[k], out[k], _ = along(name, at[k])
    # What does not face out from its limb is in a fold of the body, and the cloth goes straight over it.
    fold = (normal * out).sum(1) < np.where(limb == "torso", 0.90, 0.72)
    top = np.array(neck.lerp(skull, 0.42)[:])
    collar = np.clip(1 - np.linalg.norm(at - top, axis=1) / 0.14, 0, 1)
    wrist = np.min([np.linalg.norm(at - np.array(head_of(f"hand_{s}")[:]), axis=1) for s in "lr"], 0)
    cuff = np.clip(1 - wrist / 0.10, 0, 1)
    foot = np.clip((0.10 - at[:, 2]) / 0.03, 0, 1)
    slack = (1 - np.sqrt(collar)) * (1 - np.sqrt(cuff)) * (1 - foot)
    leg = np.char.startswith(limb, "leg")
    seat = np.clip(1 - np.abs(at[:, 2] - head_of("thigh_l").z + 0.02) / 0.16, 0, 1)
    waist = np.clip(1 - np.abs(at[:, 2] - head_of("spine_01").z - 0.03) / 0.16, 0, 1) * (limb == "torso")
    thick = 0.0045 + slack * (0.008 + 0.005 * leg + 0.004 * seat + 0.012 * waist) + 0.007 * foot + 0.005 * np.clip(3 * collar, 0, 1) + 0.0035 * np.clip(3 * cuff, 0, 1)
    p = at + normal * thick[:, None]
    # From the seat the trousers fall straight to the middle of the thigh, and are not drawn in under it.
    hip = head_of("thigh_l")
    high_, low_ = hip.z - 0.06, hip.z - 0.40
    for i in np.nonzero(leg & (at[:, 2] < high_) & (at[:, 2] > low_) & (normal[:, 1] > 0.05))[0]:
        same = np.abs(np.abs(at[:, 0]) - abs(at[i, 0])) < 0.02
        seat_, thigh_ = same & (np.abs(at[:, 2] - high_) < 0.025), leg & (np.abs(at[:, 2] - low_) < 0.025)
        if seat_.any() and thigh_.any():
            t = (high_ - at[i, 2]) / (high_ - low_)
            falls = at[seat_, 1].max() * (1 - t) + at[thigh_, 1].max() * t
            fill = max(falls - at[i, 1], 0) * 0.8 * min(normal[i, 1] / 0.6, 1)
            thick[i] += fill
            p[i, 1] += fill
    tight = np.where(foot > 0.3, 0.7 * thick, np.where(fold, -0.06, 0.0035 + 0.55 * (thick - 0.0045)))
    uses = {}
    for q in o.data.polygons:
        for k in q.edge_keys:
            uses[k] = uses.get(k, 0) + 1
    rim = np.zeros(n, bool)
    for k, u in uses.items():
        if u == 1:
            rim[list(k)] = True

    def hold(was, moved):
        moved[rim] = was[rim]
        over = ((moved - at) * normal).sum(1)
        return moved + normal * np.maximum(tight - over, 0)[:, None]
    p = drawn(p, edges, n, 140, hold=hold)
    put(o, p)
    # Closed, made anew of small squares, and opened again.
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=0)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    bm.to_mesh(o.data)
    bm.free()
    activate(o)
    m = o.modifiers.new("r", "REMESH")
    m.mode, m.voxel_size = "VOXEL", 0.0065
    bpy.ops.object.modifier_apply(modifier="r")
    p, no, edges = arrays(o)
    floor = at[:, 2].min() - 0.011
    toes = np.zeros(len(p), bool)
    for side in "lr":
        ball = head_of(f"ball_{side}")
        toes |= (p[:, 0] * (1 if side == "l" else -1) > 0) & (p[:, 1] < ball.y + 0.055) & (p[:, 2] < 0.11)
    free = np.where(toes, 1.0, 0.12)[:, None]
    # In and out by turns, which takes away what is small and leaves the foot as thick as it was.
    for pull in (0.5, -0.52) * 30:
        p = drawn(p, edges, len(p), 1, pull, hold=lambda was, moved: was + (moved - was) * free)
    # The front of the foot is a last with a rounded end, and the sole is flat.
    for side, sign in (("l", 1), ("r", -1)):
        ankle, ball = head_of(f"foot_{side}"), head_of(f"ball_{side}")
        ahead = np.array([ball.x - ankle.x, ball.y - ankle.y]); ahead /= np.linalg.norm(ahead)
        k = np.nonzero(toes & (p[:, 0] * sign > 0))[0]
        u = (p[k][:, :2] - np.array([ankle.x, ankle.y])) @ ahead
        on = np.clip((u - (u.max() - 0.12)) / 0.06, 0, 1)
        p[k, 2] += on * 0.010 * np.clip((p[k, 2] - floor) / 0.03, 0, 1)
        p[k, :2] += ahead * (on * 0.010)[:, None]
    p[:, 2] = np.where(p[:, 2] < floor + 0.012, floor + 0.30 * (p[:, 2] - floor).clip(0), p[:, 2])
    p[:, 2] = np.maximum(p[:, 2], floor)
    put(o, p)
    rims = [(neck.lerp(skull, 0.42), (skull - neck).normalized())] + [(head_of(f"hand_{s}") - 0.012 * (head_of(f"hand_{s}") - head_of(f"lowerarm_{s}")).normalized(), (head_of(f"hand_{s}") - head_of(f"lowerarm_{s}")).normalized()) for s in "lr"]
    # Who wants one has a band of the cloth laid double round the neck, with an edge below it.
    if SPEC.get("collar"):
        place, up_ = (np.array(q[:]) for q in rims[0])
        below = (place - p) @ up_
        out_ = (p - place) + below[:, None] * up_
        out_ /= np.linalg.norm(out_, axis=1)[:, None].clip(1e-6)
        band = np.clip((SPEC["collar"]["high"] - below) / 0.006, 0, 1) * (below > -0.02) * (np.linalg.norm(p - place, axis=1) < 0.13)
        put(o, p + out_ * (SPEC["collar"]["thick"] * band)[:, None])
    # Open again, a little inside where the skin begins.
    bm = bmesh.new()
    bm.from_mesh(o.data)
    for place, up_ in rims:
        near = [f for f in bm.faces if (f.calc_center_median() - place).length < 0.10]
        geom = list({e for f in near for e in f.edges} | {v for f in near for v in f.verts}) + near
        bmesh.ops.bisect_plane(bm, geom=geom, plane_co=place - 0.004 * up_, plane_no=up_, dist=1e-5)
        gone = [f for f in bm.faces if (f.calc_center_median() - place).length < 0.12 and (f.calc_center_median() - place + 0.004 * up_).dot(up_) > 0]
        bmesh.ops.delete(bm, geom=gone, context="FACES")
    made = bmesh.ops.extrude_edge_only(bm, edges=[e for e in bm.edges if e.is_boundary])["geom"]
    for v in [g for g in made if isinstance(g, bmesh.types.BMVert)]:
        place, up_ = min(rims, key=lambda q: (q[0] - v.co).length)
        flat = (place - v.co) - (place - v.co).dot(up_) * up_
        deep = SPEC["collar"]["deep"] if SPEC.get("collar") and place is rims[0][0] else 0.006
        v.co += flat.normalized() * deep - up_ * 0.006
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(o.data)
    bm.free()
    # The bones that the skin under it follows, over a longer way at the shoulder and the hip than skin has.
    tree = tree_of(source)
    named = [g.name for g in source.vertex_groups if g.name in DEFORM and not g.name.startswith(("thumb", "index", "middle", "ring", "pinky"))]
    index = {source.vertex_groups[q].index: i for i, q in enumerate(named)}
    p, no, edges = arrays(o)
    w = np.zeros((len(p), len(named)))
    for i, q in enumerate(p):
        place, _, f, _ = tree.find_nearest(Vector(q))
        for v in source.data.polygons[f].vertices:
            share = 1 / max((source.data.vertices[v].co - place).length, 1e-5)
            for g in source.data.vertices[v].groups:
                if g.group in index:
                    w[i, index[g.group]] += g.weight * share
    w /= w.sum(1, keepdims=True)
    shoulders = np.min([np.linalg.norm(p - np.array(head_of(f"upperarm_{q}")[:]), axis=1) for q in "lr"], 0) / 0.10
    # The seat stays with the hips when the thigh goes forward, down to the fold under it, and in the groin the thigh begins higher up. MPFB's bones let the thigh take
    # half of the seat with it, which then stood in a corner.
    hip = head_of("thigh_l")
    legs = [named.index("thigh_l"), named.index("thigh_r"), named.index("pelvis")]
    lower = np.isin(limb_at(o, named, w), ["torso", "leg_l", "leg_r"]) & (np.abs(p[:, 2] - hip.z) < 0.30)
    behind = np.clip((p[:, 1] - hip.y) / 0.08, -1, 1) / 2 + 0.5
    first, last = -0.07 + 0.05 * behind, 0.09 + 0.24 * behind
    t = np.clip((hip.z - p[:, 2] - first) / (last - first), 0, 1)
    t = t * t * (3 - 2 * t)
    left = np.clip(p[:, 0] / 0.05 + 0.5, 0, 1)
    both = w[:, legs].sum(1)
    for k, share in zip(legs, (t * left, t * (1 - left), 1 - t)):
        w[lower, k] = (both * share)[lower]
    hips = np.where(np.abs(p[:, 0]) < 0.3, np.abs(p[:, 2] - hip.z + 0.05), 9) / 0.14
    for far, times in ((shoulders, 130), (hips, 30)):
        loose = np.clip(1.6 - far, 0, 1)[:, None]
        w = drawn(w, edges, len(p), times, hold=lambda was, moved: was + (moved - was) * loose)
    w[w < 0.02] = 0
    for g in list(o.vertex_groups):
        o.vertex_groups.remove(g)
    # Four bones for a point, as the engine has them.
    for i in range(len(p)):
        for k in np.argsort(w[i])[:-4]:
            w[i, k] = 0
    w /= w.sum(1, keepdims=True)
    for i, q in enumerate(named):
        g = o.vertex_groups.new(name=q)
        for k in np.nonzero(w[:, i])[0]:
            g.add([int(k)], float(w[k, i]), "REPLACE")


def knit(o):
    """How the wool lies: for each face how far round its limb and how far along it, in metres. Where limbs meet there is a seam."""
    me = o.data
    while me.uv_layers:
        me.uv_layers.remove(me.uv_layers[0])
    layer = me.uv_layers.new(name="UVMap").data
    at, _, _ = arrays(o)
    limb = limb_of(o)
    where = {name: along(name, at) for name in LIMBS}
    girth = {"torso": 0.145, "arm_l": 0.047, "arm_r": 0.047, "leg_l": 0.075, "leg_r": 0.075}
    for q in me.polygons:
        names = [limb[v] for v in q.vertices]
        name = max(set(names), key=names.count)
        far, out, _ = where[name]
        side = np.array([1.0, 0, 0]) if name[0] != "a" else np.array([0, 0, 1.0])
        first = None
        for l in q.loop_indices:
            v = me.loops[l].vertex_index
            a = math.atan2(out[v] @ side, out[v] @ np.array([0, 1.0, 0]))
            first = a if first is None else first
            a = first + (a - first + math.pi) % (2 * math.pi) - math.pi
            layer[l].uv = (a * girth[name], far[v])


def shade_cloth(o):
    """In the cloth's points: how much of the sky each sees, and how far it is under the shirt's hem, in tenths of a metre from one half."""
    me = o.data
    at, normal, _ = arrays(o)
    limb = limb_of(o)
    tree = TREES["UndersuitHigh"]
    r = np.random.default_rng(1)
    d = r.standard_normal((40, 3))
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    while me.color_attributes:
        me.color_attributes.remove(me.color_attributes[0])
    c = me.color_attributes.new("Colour", "FLOAT_COLOR", "POINT")
    for i, v in enumerate(at):
        way = d + normal[i] * 1.02
        sky = np.mean([1.0 if (h := tree.ray_cast(Vector(v + normal[i] * 0.004), Vector(q).normalized(), 0.10))[0] is None else h[3] / 0.10 for q in way])
        c.data[i].color = (sky, min(max(0.5 + (HEM - v[2]) * 5, 0), 1) if not limb[i].startswith("arm") else 0.0, 0, 1)
    me.color_attributes.active_color = c


HEM = head_of("thigh_l").z + 0.045


def tree_of(o):
    return BVHTree.FromPolygons([v.co for v in o.data.vertices], [p.vertices[:] for p in o.data.polygons])


dress(suit)
knit(suit)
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
        if ob is o:
            # The eyes are balls of their own, and of the mouth's inside only what is just behind the lips can be seen.
            uv = bm.loops.layers.uv.active
            lips = [v.co for v in bm.verts if v[bm.verts.layers.deform.verify()].get(o.vertex_groups["lips"].index, 0) > 0.5]
            front = min(p.y for p in lips)
            socket = [f for f in bm.faces if all(l[uv].uv.x < 0.2 for l in f.loops)]
            throat = [f for f in bm.faces if all(l[uv].uv.x > 0.7 and l[uv].uv.y < 0.14 for l in f.loops)
                      and f.calc_center_median().y > front + 0.022]
            bmesh.ops.delete(bm, geom=socket + throat, context="FACES")
            # The collar's cut leaves a bit of the throat under it by itself.
            left, parts_ = set(bm.verts), []
            while left:
                todo, part = [left.pop()], []
                while todo:
                    q = todo.pop()
                    part.append(q)
                    for e in q.link_edges:
                        w_ = e.other_vert(q)
                        if w_ in left:
                            left.remove(w_)
                            todo.append(w_)
                parts_.append(part)
            parts_.sort(key=len)
            bmesh.ops.delete(bm, geom=[v for part in parts_[:-1] for v in part], context="VERTS")
        bm.to_mesh(ob.data)
        bm.free()
    o.name = o.data.name = first
    second.name = second.data.name = other
    return o, second


headpart, hands = split(skin, ["head", "neck_01", "spine_03", "clavicle_l", "clavicle_r"], "Head", "Hands")
# Under the collar and the cuffs the skin is drawn in, so that it does not come out through the wool when the neck or the wrist bends.
for o, places_ in ((headpart, [(neck.lerp(skull, 0.42), up)]), (hands, [(head_of(f"hand_{s}"), (head_of(f"hand_{s}") - head_of(f"lowerarm_{s}")).normalized()) for s in "lr"])):
    for v in o.data.vertices:
        place, out_ = min(places_, key=lambda q: (q[0] - v.co).length)
        far = (v.co - place).dot(out_)
        deep = min(max((-far - 0.016) / 0.012, 0), 1)
        if deep:
            axis = place + out_ * far
            v.co += (axis - v.co).normalized() * (0.005 if o is headpart else 0.007) * deep


# ---- one picture for the head and the hands, of what they need of the one for the whole body.
def pack(o, boxes):
    """Moves each of the parts of a form's picture: from a box in the old picture to a corner and a scale in the new."""
    layer = o.data.uv_layers.active.data
    for p in o.data.polygons:
        at = np.mean([layer[l].uv[:] for l in p.loop_indices], 0)
        for (x0, y0, x1, y1), (u, v), size in boxes:
            if x0 <= at[0] <= x1 and y0 <= at[1] <= y1:
                for l in p.loop_indices:
                    q = layer[l].uv
                    q.x, q.y = u + (q.x - x0) * size, v + (q.y - y0) * size
                break
        else:
            raise RuntimeError(f"{o.name} has a part of its picture at {at} that is not packed")


# How the old picture's boxes lie in the new; skin.py reads the same list.
PACKED = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "packing.json")))
pack(headpart, PACKED["Head"])
pack(hands, PACKED["Hands"])


# ---- the lids: one bone for each, which turns about the eye's middle.
def lids(o):
    """How much of the lid's turn each point takes, so that a turn of one bone shuts the eye as the slider does; and how far that turn is."""
    turns = {}
    at = np.array([v.co[:] for v in o.data.vertices])
    for side in "lr":
        d = np.empty(len(at) * 3, np.float32)
        o.data.attributes["shut_" + side].data.foreach_get("vector", d)
        d = d.reshape(-1, 3)
        e = np.array(EYE[side])
        a, b = at - e, at + d - e
        moves = (np.linalg.norm(d, axis=1) > 2e-4) & (d[:, 2] < 0) & (np.linalg.norm(a, axis=1) < 0.03)
        turn = np.where(moves, np.arctan2(a[:, 2], -a[:, 1]) - np.arctan2(b[:, 2], -b[:, 1]), 0)
        full = np.percentile(turn[turn > 0], 97)
        w = np.clip(turn / full, 0, 1)
        # What a turn leaves of the slider's own way.
        y, z, c, s_ = -a[:, 1], a[:, 2], np.cos(w * full), np.sin(w * full)
        got = np.stack([a[:, 0], -(y * c + z * s_), z * c - y * s_], 1)
        left = np.linalg.norm(got - b, axis=1)[moves]
        up = d[(d[:, 2] > 2e-4) & (np.linalg.norm(a, axis=1) < 0.03)]
        print("PERSON lid", side, "shuts by", round(math.degrees(full), 1), "degrees; off the slider's way by at most", round(float(left.max()) * 1000, 2), "mm; the lower lid rises", round(float(up[:, 2].max()) * 1000, 2) if len(up) else 0, "mm")
        turns[side] = float(full)
        names = {g.index: g for g in o.vertex_groups if g.name in DEFORM}
        lid = o.vertex_groups.new(name=f"lid_{side}")
        for i in np.nonzero(w > 0.01)[0]:
            for g in list(o.data.vertices[i].groups):
                if g.group in names:
                    names[g.group].add([int(i)], g.weight * (1 - float(w[i])), "REPLACE")
            lid.add([int(i)], float(w[i]), "REPLACE")
    return turns


SHUT = lids(headpart)
high = headpart.copy()
high.data = headpart.data.copy()
high.name = high.data.name = "HeadHigh"
bpy.context.collection.objects.link(high)
fine = hands.copy()
fine.data = hands.data.copy()
fine.name = fine.data.name = "HandsHigh"
bpy.context.collection.objects.link(fine)


TREES = {o.name: tree_of(o) for o in (high, fine)}


# ---- the eyes: a cap of a ball each, whose place in the picture is where on the ball it is.
def eyeball(rounds, rings, name):
    verts, faces, uv, groups = [], [], [], []
    for side, sign in (("l", 1), ("r", -1)):
        first = len(verts)
        r = RADIUS
        for i in range(rings + 1):
            # Closer together at the edge of the iris.
            turn = math.radians(78) * (i / rings) ** 1.25
            for k in range(rounds if i else 1):
                a = 2 * math.pi * k / rounds
                x, z = math.sin(turn) * math.cos(a), math.sin(turn) * math.sin(a)
                verts.append(EYE[side] + Vector((x, -math.cos(turn), z)) * r)
                uv.append((0.5 + x / 2, 0.5 + z / 2))
                groups.append(side)
        ring = lambda i, k: first + (0 if i == 0 else 1 + (i - 1) * rounds + k % rounds)
        for i in range(1, rings + 1):
            for k in range(rounds):
                f = (ring(i - 1, k), ring(i, k), ring(i, k + 1), ring(i - 1, k + 1))
                faces.append(f if i > 1 else (f[0], f[1], f[2]))
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    o = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(o)
    layer = me.uv_layers.new(name="UVMap")
    for l in me.loops:
        layer.data[l.index].uv = uv[l.vertex_index]
    for side in "lr":
        o.vertex_groups.new(name=f"eye_{side}").add([i for i, g in enumerate(groups) if g == side], 1, "REPLACE")
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    if bm.faces[0].normal.y > 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    return o


def ball():
    """The ball that just fills the lids: MPFB's own eye is larger and lies behind them."""
    near = []
    for side in "lr":
        g = high.vertex_groups[f"lid_{side}"].index
        for v in high.data.vertices:
            d = v.co - EYE[side]
            if abs(d.x) < 0.008 and d.y < -0.010 and any(q.group == g and q.weight > 0.97 for q in v.groups):
                near.append(d.length)
    return float(min(near)) - 0.0001


RADIUS = ball()
print("PERSON the eye's ball is", round(RADIUS * 1000, 2), "mm")
bpy.data.objects.remove(eyes)


# ---- the hair.
back = max(v.co.y for v in high.data.vertices if v.co.z > skull.z + 0.04)
SPEC["hair"].setdefault("knot", None)
scalp = hairs.Scalp(np.array([0, EYE["l"].y, EYE["l"].z]), back, SPEC["hair"])
rng = np.random.default_rng(7)


def follow(o, source="HeadHigh"):
    """Gives a form the bones that the head under it has."""
    src = bpy.data.objects[source]
    named = {g.index: g.name for g in src.vertex_groups if g.name in bone}
    for g in list(o.vertex_groups):
        o.vertex_groups.remove(g)
    for v in o.data.vertices:
        hit = TREES[source].find_nearest(v.co)
        near = min(src.data.polygons[hit[2]].vertices, key=lambda i: (src.data.vertices[i].co - v.co).length)
        for g in src.data.vertices[near].groups:
            name = named.get(g.group)
            if name and not name.startswith("lid") and g.weight > 0:
                (o.vertex_groups.get(name) or o.vertex_groups.new(name=name)).add([v.index], g.weight, "REPLACE")


def follow_head(o):
    follow(o)
    return o


def rigid(o, name):
    o.vertex_groups.new(name=name).add(range(len(o.data.vertices)), 1, "REPLACE")
    return o


def lashes():
    """A strip of lashes along each upper lid's edge: the outermost points that the lid's bone carries all the way."""
    verts, faces, uv, colour, sides = [], [], [], [], []
    at = np.array([v.co[:] for v in high.data.vertices])
    for side, sign in (("l", 1), ("r", -1)):
        e = np.array(EYE[side])
        g = high.vertex_groups[f"lid_{side}"].index
        w = np.array([next((q.weight for q in v.groups if q.group == g), 0) for v in high.data.vertices])
        a = at - e
        near = np.nonzero((w > 0.6) & (np.linalg.norm(a, axis=1) < RADIUS + 0.0035) & (a[:, 1] < 0))[0]
        edge = []
        cuts_ = np.linspace(a[near][:, 0].min(), a[near][:, 0].max(), 10)
        for x0, x1 in zip(cuts_, cuts_[1:]):
            here = [i for i in near if x0 - 1e-5 <= a[i, 0] <= x1 + 1e-5]
            if here:
                low = min(a[i, 2] for i in here)
                row = [i for i in here if a[i, 2] < low + 0.0012]
                edge.append(at[min(row, key=lambda i: a[i, 1])])
        edge = np.array(edge)
        first = len(verts)
        for i, p in enumerate(edge):
            t = i / (len(edge) - 1)
            outer = t if sign > 0 else 1 - t
            d = p - e
            d /= np.linalg.norm(d)
            long = SPEC["lash"] * (0.55 + 0.45 * math.sin(math.pi * min(0.15 + outer * 0.8, 1)))
            go = d * 0.9 + np.array([sign * 0.35 * (outer - 0.35), 0, 0.12])
            for k in (0, 1):
                verts.append(p + go * long * k)
                uv.append(hairs.box(hairs.LASH, outer, 1 - k * 0.98))
                colour.append((0, 0, 0))
                sides.append(side)
            if i:
                k = first + 2 * i
                faces.append((k - 2, k, k + 1, k - 1))
    o = hairs.build("lashes", verts, faces, uv, colour, bpy.context.collection)
    for side in "lr":
        o.vertex_groups.new(name=f"lid_{side}").add([i for i, q in enumerate(sides) if q == side], 1, "REPLACE")
    return o


def join(pieces, name):
    bpy.ops.object.select_all(action="DESELECT")
    for q in pieces:
        q.select_set(True)
    bpy.context.view_layer.objects.active = pieces[0]
    bpy.ops.object.join()
    pieces[0].name = pieces[0].data.name = name
    return pieces[0]


EARS = np.array([v.co[:] for v in high.data.vertices if any(q.group == high.vertex_groups["ears"].index and q.weight > 0.5 for q in v.groups)])


def hair_of(level):
    made, laid = [], []
    if level < 2:
        laid.append(follow_head(hairs.locks(scalp, TREES["HeadHigh"], EARS, SPEC["hair"], bpy.context.collection, np.random.default_rng(7), 1.0 if level == 0 else 0.16)))
    if level == 0:
        laid.append(lashes())
    if SPEC["hair"]["kind"] == "tied":
        made.append(rigid(hairs.coil(scalp, TREES["HeadHigh"], SPEC["hair"], bpy.context.collection, *((7, 30) if level == 0 else (4, 11) if level == 1 else (3, 6))), "head"))
    for q in hairs.shells(scalp, high, {**SPEC["hair"], "shells": SPEC["hair"]["shells"] if level == 0 else [(1.0, 1.0)]}, bpy.context.collection, BUDGET["Hair"][level]):
        follow(q)
        made.insert(0, q)
    return join(made + laid, "Hair" + str(level or ""))


# ---- fewer triangles, and the light of the whole form on them.
def thin(o, count, weigh=None):
    if triangles(o) <= count:
        return o
    activate(o)
    m = o.modifiers.new("d", "DECIMATE")
    m.ratio = count / triangles(o)
    if weigh is not None:
        g = o.vertex_groups.new(name="keep")
        for v, w in zip(o.data.vertices, weigh(np.array([v.co[:] for v in o.data.vertices]))):
            g.add([v.index], float(w), "REPLACE")
        m.vertex_group, m.vertex_group_factor = "keep", 1.0
    bpy.ops.object.modifier_apply(modifier="d")
    return o


def weigh_head(at):
    """The more, the more is taken: most of it at the back of the head, under the hair and down the neck; nothing round the eyes."""
    front = np.array(skull) + np.array([0, -0.09, 0.01])
    away = np.clip((np.linalg.norm(at - front, axis=1) - 0.075) / 0.05, 0, 1)
    eye = np.min([np.linalg.norm(at - np.array(EYE[s]), axis=1) for s in "lr"], 0)
    under = np.clip(scalp.within(at) / 0.03, 0, 1)
    g = high.vertex_groups["ears"].index
    ears = [v.co for v in high.data.vertices if any(q.group == g and q.weight > 0.5 for q in v.groups)]
    ear = np.min(np.linalg.norm(at[:, None] - np.array([e[:] for e in ears])[None, ::6], axis=2), 1) < 0.004
    w = 0.03 + 0.8 * away + 0.17 * under
    w = np.where(ear, 0.3, w)
    return np.clip(np.where(eye < 0.024, 0.0, w), 0, 1)


def weigh_suit(at):
    """Most is left where the body bends, and round the seat, where a corner would be seen against the sky."""
    near = np.min([np.linalg.norm(at - np.array(head_of(f"{q}_{s}")[:]), axis=1) / wide for q, wide in (("upperarm", 0.13), ("lowerarm", 0.09), ("thigh", 0.19), ("calf", 0.12)) for s in "lr"], 0)
    collar = np.linalg.norm(at - np.array(neck.lerp(skull, 0.42)[:]), axis=1) / 0.11
    seat = np.min([np.linalg.norm((at - np.array(head_of(f"thigh_{s}")[:]) - [0, 0.09, -0.09]) / [0.10, 0.07, 0.12], axis=1) for s in "lr"], 0)
    chest = np.min([np.linalg.norm((at - np.array(head_of("spine_03")[:]) - [x, -0.11, 0.03]) / 0.09, axis=1) for x in (-0.08, 0.08)], 0)
    seat = np.minimum(np.minimum(seat, chest), np.linalg.norm(at - np.array(neck.lerp(skull, 0.42)[:]), axis=1) / 0.085)
    return (0.15 + 0.35 * np.clip((np.minimum(near, collar) - 0.8) / 0.5, 0, 1)) * (0.15 + 0.85 * np.clip((seat - 0.8) / 0.4, 0, 1))


def lit_as(o, source):
    """Which way each point faced on the form before anything was taken from it."""
    src = bpy.data.objects[source]
    me = o.data
    me.update()
    out = []
    for v in me.vertices:
        hit, n, i, d = TREES[source].find_nearest(v.co)
        p = src.data.polygons[i]
        w = [1 / max((src.data.vertices[k].co - hit).length, 1e-6) for k in p.vertices]
        q = sum((src.data.vertices[k].normal * f for k, f in zip(p.vertices, w)), Vector())
        out.append((q.normalized() if q.length > 1e-6 and q.dot(v.normal) > 0 else v.normal)[:])
    me.normals_split_custom_set_from_vertices(out)


def says(o, source):
    """The face's ways as sliders of the form with fewer triangles, each point as the place on the first form that it is at."""
    src = bpy.data.objects[source].data
    o.shape_key_add(name="Basis")
    hits = [TREES[source].find_nearest(v.co) for v in o.data.vertices]
    for name in SAYS:
        moves = np.empty(len(src.vertices) * 3, np.float32)
        src.attributes["says_" + name].data.foreach_get("vector", moves)
        moves = moves.reshape(-1, 3)
        key = o.shape_key_add(name=name)
        for v, (hit, _, i, _) in zip(o.data.vertices, hits):
            corners = list(src.polygons[i].vertices)
            w = np.array([1 / max((src.vertices[k].co - hit).length, 1e-6) for k in corners])
            key.data[v.index].co = v.co + Vector((w @ moves[corners] / w.sum()).tolist())
        key.value = 0


def duplicate(o, name):
    q = o.copy()
    q.data = o.data.copy()
    q.name = q.data.name = name
    bpy.context.collection.objects.link(q)
    return q


cloth = duplicate(suit, "UndersuitHigh")
TREES["UndersuitHigh"] = tree_of(cloth)
bpy.data.objects.remove(headpart)
bpy.data.objects.remove(hands)
bpy.data.objects.remove(suit)
levels = []
for level in range(3):
    tail = str(level or "")
    parts = {}
    for name, source, weigh in (("Head", "HeadHigh", weigh_head), ("Hands", "HandsHigh", None), ("Undersuit", "UndersuitHigh", weigh_suit)):
        o = duplicate(bpy.data.objects[source], name + tail)
        # With few triangles all of the rest would be taken away for the sake of the eyes.
        thin(o, BUDGET[name][level], weigh if level == 0 else None)
        for p in o.data.polygons:
            p.use_smooth = True
        lit_as(o, source)
        if name == "Head" and level == 0:
            says(o, source)
        if name == "Undersuit" and level < 2:
            shade_cloth(o)
        parts[name] = o
    parts["Hair"] = hair_of(level)
    if level < 2:
        parts["Eyes"] = eyeball(*((16, 4) if level == 0 else (8, 1)), "Eyes" + tail)
    levels.append(parts)

# Far away it is one form with one surface, and its colours are in its points.
FAR = json.load(open(allowed(ARGS[0])))["far"]
far = levels[2]
# The hem is a line, also when there are so few triangles: they are cut along it.
bm = bmesh.new()
bm.from_mesh(far["Undersuit"].data)
bmesh.ops.bisect_plane(bm, geom=[*bm.verts, *bm.edges, *[f for f in bm.faces if abs(f.calc_center_median().x) < 0.35]], plane_co=(0, 0, HEM), plane_no=(0, 0, 1), dist=1e-4)
bm.to_mesh(far["Undersuit"].data)
bm.free()
for name, o in far.items():
    tone = {"Head": SPEC["far"]["skin"], "Hands": SPEC["far"]["skin"], "Hair": SPEC["far"]["hair"], "Undersuit": FAR["undersuit"]}[name]
    while o.data.color_attributes:
        o.data.color_attributes.remove(o.data.color_attributes[0])
    c = o.data.color_attributes.new("Colour", "FLOAT_COLOR", "CORNER")
    for p in o.data.polygons:
        for l in p.loop_indices:
            c.data[l].color = (*(tone if name != "Undersuit" else tone[0] if p.center.z > HEM else tone[1]), 1)
    o.data.color_attributes.active_color = c
whole = join([far["Undersuit"], far["Head"], far["Hands"], far["Hair"]], "Far")
levels[2] = {"Far": whole}
for parts in levels:
    for name, o in parts.items():
        for g in [g for g in o.vertex_groups if g.name not in bone]:
            o.vertex_groups.remove(g)
        for a in [a.name for a in o.data.attributes if a.name.startswith(("shut_", "says_"))]:
            o.data.attributes.remove(o.data.attributes[a])
        for p in o.data.polygons:
            p.use_smooth = True
        o.data.materials.clear()
        o.data.materials.append(bpy.data.materials.get(name) or bpy.data.materials.new(name))
        for m in list(o.modifiers):
            o.modifiers.remove(m)
        m = o.modifiers.new("Armature", "ARMATURE")
        m.object = arm
        o.parent = arm
suit, headpart = levels[0]["Undersuit"], levels[0]["Head"]
for o in (high, fine, cloth):
    o.modifiers.clear()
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
tri = {name + str(i or ""): triangles(o) for i, parts in enumerate(levels) for name, o in parts.items()}
print("PERSON triangles near", sum(triangles(o) for o in levels[0].values()), "without the undersuit", sum(triangles(o) for n, o in levels[0].items() if n != "Undersuit"), tri)
os.makedirs(OUT, exist_ok=True)
json.dump({"measures": {k: round(float(v), 4) for k, v in measures.items()}, "triangles": tri, "lid": {k: round(v, 4) for k, v in SHUT.items()}, "eye radius": round(RADIUS, 5),
           "joints": {k: [round(x, 4) for x in v] for k, v in j.items()}}, open(allowed(OUT, WHO + ".json"), "w"), indent=1)
np.savez(allowed(OUT, WHO + "-scalp.npz"), eye=np.array([0, EYE["l"].y, EYE["l"].z]), eyes=np.array([EYE["l"], EYE["r"]]), back=back, radius=RADIUS, brows=BROWS)
bpy.ops.wm.save_as_mainfile(filepath=allowed(OUT, WHO + ".blend"))
bpy.ops.object.select_all(action="DESELECT")
for o in [arm, *(o for parts in levels for o in parts.values())]:
    o.select_set(True)
bpy.ops.export_scene.gltf(filepath=allowed(OUT, WHO + ".glb"), use_selection=True, export_rest_position_armature=False, export_animations=False,
                          export_materials="EXPORT", export_image_format="NONE", export_tangents=False, export_apply=False, export_def_bones=False, export_vertex_color="ACTIVE")
print("PERSON written", WHO)
