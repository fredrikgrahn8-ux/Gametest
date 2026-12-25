"""What the holds need of a body, measured on its form as it stands at rest, in the file that the game's client reads.

  blender ... -P fit.py -- people.json <who> <folder of make_person.py> <today's body.gltf> <out.json>

Today's figure is measured too, because the places on its chest where a butt lies are found again on the new body. What is tried out and not measured, how a
finger and a thumb may bend, how the body stands when it aims and when it lets the weapon down, and how long the stride is in the sprint, is under "hold" in people.json.
"""
import bpy, json, os, sys
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
from tool_paths import allowed  # noqa: E402

A = sys.argv[sys.argv.index("--") + 1:]
WHO, MADE = A[1], A[2]


def g(v):
    """In Godot's directions."""
    return [round(v.x, 4), round(v.z, 4), round(-v.y, 4)]


class Body:
    def __init__(self, path):
        if path.endswith("blend"):
            bpy.ops.wm.open_mainfile(filepath=path)
        else:
            for o in list(bpy.data.objects):
                bpy.data.objects.remove(o)
            bpy.ops.import_scene.gltf(filepath=path)
        self.arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
        bpy.context.view_layer.update()
        self.deps = bpy.context.evaluated_depsgraph_get()
        self.j = {b.name.lower(): self.arm.matrix_world @ b.head for b in self.arm.pose.bones}

    def form(self, names):
        v, f = [], []
        for o in bpy.data.objects:
            if o.type != "MESH" or o.name not in names:
                continue
            e = o.evaluated_get(self.deps)
            m = e.to_mesh()
            n = len(v)
            v += [e.matrix_world @ x.co for x in m.vertices]
            # What is just within the lips lies in a corner of the picture of its own, and is no cheek.
            uv = m.uv_layers.active.data if o.name == "HeadHigh" else None
            f += [[n + i for i in p.vertices] for p in m.polygons if not (uv and all(uv[l].uv.x > 0.855 and uv[l].uv.y > 0.845 for l in p.loop_indices))]
            e.to_mesh_clear()
        return BVHTree.FromPolygons(v, f), v, f

    def front(self, suit):
        """How far ahead the chest is, at heights that are told on today's figure; and which way it faces where a butt lies."""
        sh = self.j["upperarm_r"]
        k = -sh.x / 0.212
        out = []
        for y in (1.08, 1.16, 1.26, 1.33, 1.40, 1.445, 1.47, 1.5):
            h = suit.ray_cast(Vector((-0.13 * k, -1, sh.z - 1.4555 + y)), Vector((0, 1, 0)))
            out.append((y, -h[0].y))
        n = suit.ray_cast(Vector((-0.13 * k, -1, sh.z - 1.4555 + 1.47)), Vector((0, 1, 0)))[1]
        return sh, k, out, n


TODAY = ("SuperHero_Male",)
today = Body(allowed(A[3]))
t_shoulder, _, t_front, _ = today.front(today.form(TODAY)[0])
body = Body(allowed(MADE, WHO + ".blend"))
made = json.load(open(allowed(MADE, WHO + ".json")))
tried = json.load(open(allowed(A[0])))[WHO]["hold"]
skin, verts, faces = body.form(("HeadHigh", "HandsHigh"))
suit = body.form(("UndersuitHigh",))[0]
j = body.j

# The right hand, as Godot's profile has it: y to the fingers, z out of the palm (down here), x to the thumb (ahead).
w = j["hand_r"]
hand = lambda p: w + Vector((-p[1], -p[0], -p[2]))
down = Vector((0, 0, -1))
scale = (j["middle_01_r"] - w).length / 0.1161


def depth(x, y):
    h = skin.ray_cast(hand((x, y, 0.08)), -down, 0.12)
    return 0.08 - h[3] if h[0] else 0.0


palm = [[round(x, 4), round(y * scale, 4), round(depth(x, y * scale), 4)] for x, y in ((-0.02, 0.105), (0.02, 0.105), (0.002, 0.098), (-0.02, 0.07), (0.015, 0.065), (0, 0.045))]
fingers = []
for f in ("thumb", "index", "middle", "ring", "pinky"):
    d = []
    for i in (1, 2, 3):
        p, q = j[f"{f}_0{i}_r"], j[f"{f}_0{i + 1}" + ("_leaf" if i == 3 else "") + "_r"]
        for t in (0.4, 0.6, 0.8):
            # To the finger's inside, square to it.
            along = (q - p).normalized()
            to = Vector((-0.5, 0.5, -1)) if f == "thumb" else down
            h = skin.ray_cast(p.lerp(q, t), (to - to.dot(along) * along).normalized(), 0.05)
            if h[0] and (i > 1 or f != "thumb"):
                d.append(h[3])
    fingers.append(round(float(np.median(d)), 4))

# Only what is seen from without: the mouth has an inside.
keep = []
for q in faces:
    p = [Vector(verts[i]) for i in q]
    c = sum(p, Vector()) / len(p)
    n = (p[1] - p[0]).cross(p[2] - p[0]).normalized()
    if not skin.ray_cast(c + n * 1e-4, n, 0.12)[0]:
        keep.append(q)
outer = BVHTree.FromPolygons(verts, keep)
head = j["head"]
eye = np.array(g(j["eye_r"] + Vector((0, -made["eye radius"], 0)) - head))
past = eye - np.array([-0.034, 0.1, 0.095])
cheek = []
for c in ((-0.012, 0.05, 0.04), (-0.008, 0.065, 0), (-0.008, 0.02, -0.01), (-0.028, 0.07, 0.045), (-0.016, 0.055, 0.06), (-0.028, 0.065, 0.065), (-0.016, 0.02, 0.055), (-0.016, 0.01, 0.075), (-0.02, 0.04, 0.085), (-0.07, 0.066, -0.003)):
    m = np.array(c) + past
    q = head + Vector((m[0], -m[2], m[1]))
    co, no, _, d = outer.find_nearest(q)
    if (co - q).dot(no) > 0 and d > 0.008:
        cheek.append([*m.round(4).tolist(), round(d, 4)])
shoulder, aside, front, n = body.front(suit)
m = made["measures"]
out = {
    "palm": palm, "rightHolds": tried.get("rightHolds", [0.01, 0, 0]), "fingers": fingers, "glove": 0, "rightEye": eye.round(4).tolist(), "shoulderSlope": [0, round(n.z, 4), round(-n.y, 4)], "cheek": cheek,
    "triggerFrom": tried.get("triggerFrom", [0.05, 0.25, 0.85]), "triggerTo": tried.get("triggerTo", [0.3, 0.65, 1.5]), "thumbBends": tried.get("thumbBends", [0.05, 0.3, 0.6]),
    **({"turned": tried["turned"]} if "turned" in tried else {}),
    **{k: tried[k] for k in ("leftAcross", "leftTipped", "leftThumbAhead", "aims", "rests", "spread") if k in tried},
    "chest": {"aside": round(aside, 4), "up": round(shoulder.z - t_shoulder.z, 4), "forward": [[y, round(a - b, 4)] for (y, a), (_, b) in zip(front, t_front)]},
    "armMetres": round(m["upper arm"] + m["forearm"], 4), "legRatio": round((m["thigh"] + m["shin"]) / 0.8876, 4), "sprintStride": tried.get("sprintStride", 1), "lidTurn": round(made["lid"]["r"], 3),
}
with open(allowed(A[4]), "w") as f:
    f.write("{\n" + ",\n".join(f"  {json.dumps(k)}: {json.dumps(v)}" for k, v in out.items()) + "\n}\n")
print("FIT", json.dumps(out))
