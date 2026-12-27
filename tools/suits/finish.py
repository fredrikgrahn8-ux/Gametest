"""
What is added to a suit's .glb when its parts are made, so that nothing has to be worked out while somebody plays:

- `Whole`, `Whole1`, `Whole2`: all parts of a level as one form, for each form is drawn for itself. Near by, the parts that take a shape at bent joints stay for themselves and are not in it.
- `Hair`, `Hair1`: the person's hair as it is under this suit's hat: what would be inside the crown is not there, and what is just under its edge lies flat. Not there at all where the suit's measures say that nothing is left of it ("hair": 0): then cloth goes up under the shell all round.
- `Far`: the person from afar less all that this suit covers. Coarse as a suit is from there, a bare hand or knee would be seen through it.

make_suit.py calls it. Alone: python3 tools/suits/finish.py <suit.glb> <person.glb> <suit.json>, on a file that has not been finished.
"""
import json
import os
import struct
import sys

import numpy as np

sys.path.append(os.path.join(os.path.dirname(os.path.abspath(__file__)), ".."))
from tool_paths import allowed  # noqa: E402

TYPES = {5121: np.uint8, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}
WIDE = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}
# How far over a hat's edge hair may still be, so that no gap is seen from below, and how far under it the hat presses it down, in metres.
OVER, UNDER = 0.012, 0.030
# The hair's own colour tells how far out it stands, in this many metres; so much of it is left where it is pressed.
FAR_OUT, LEFT = 0.03, 0.2
# From afar the face is kept so far behind what covers it, and is taken to have come through it where it is no farther out than so; and where the head's middle line is, forward, in metres.
ROOM, THROUGH, MIDDLE = 0.005, 0.03, 0.02
# What a whole suit leaves open.
OPEN = {"neck_01", "head", "eye_l", "eye_r", "lid_l", "lid_r"}


class Glb:
    def __init__(self, path):
        with open(path, "rb") as f:
            data = f.read()
        size = struct.unpack("<I", data[12:16])[0]
        self.root, self.bin = json.loads(data[20:20 + size]), bytearray(data[28 + size:])
        self.nodes = {n["name"]: n for n in self.root["nodes"]}

    def array(self, index):
        a = self.root["accessors"][index]
        v = self.root["bufferViews"][a["bufferView"]]
        kind, wide = TYPES[a["componentType"]], WIDE[a["type"]]
        at = v.get("byteOffset", 0) + a.get("byteOffset", 0)
        return np.frombuffer(bytes(self.bin[at:at + a["count"] * wide * kind().nbytes]), kind).reshape(a["count"], wide)

    def form(self, name):
        """The arrays of one mesh, with its triangles under 'f'."""
        g = self.root["meshes"][self.nodes[name]["mesh"]]["primitives"][0]
        return {**{k: self.array(i) for k, i in g["attributes"].items()}, "f": self.array(g["indices"]).reshape(-1, 3).astype(np.int64)}

    def joints(self):
        return [self.root["nodes"][j]["name"] for j in self.root["skins"][0]["joints"]]

    def put(self, array, like, target):
        """A new array in the file; like is an accessor that it is told as."""
        while len(self.bin) % 4:
            self.bin.append(0)
        self.root["bufferViews"].append({"buffer": 0, "byteOffset": len(self.bin), "byteLength": array.nbytes, "target": target})
        self.bin += array.tobytes()
        made = {**{k: v for k, v in like.items() if k in ("componentType", "type", "normalized")}, "bufferView": len(self.root["bufferViews"]) - 1, "count": len(array)}
        if like.get("max") is not None:
            made["min"], made["max"] = array.min(0).tolist(), array.max(0).tolist()
        self.root["accessors"].append(made)
        return len(self.root["accessors"]) - 1

    def add(self, name, form, like):
        """A new part beside another one, on the same bones. like is a dictionary of accessors."""
        used = np.unique(form["f"])
        if len(used) > 65535:
            raise ValueError(f"{name} has too many points")
        g = {"attributes": {k: self.put(v[used], like[k], 34962) for k, v in form.items() if k != "f"}}
        g["indices"] = self.put(np.searchsorted(used, form["f"]).astype(np.uint16).reshape(-1, 1), {"componentType": 5123, "type": "SCALAR"}, 34963)
        self.root["meshes"].append({"name": name, "primitives": [g]})
        self.root["nodes"].append({"mesh": len(self.root["meshes"]) - 1, "name": name, "skin": 0})
        here = len(self.root["nodes"]) - 1
        beside = next(i for i, n in enumerate(self.root["nodes"]) if "mesh" in n)
        for lists in (self.root["scenes"][0]["nodes"], *(n["children"] for n in self.root["nodes"] if "children" in n)):
            if beside in lists:
                lists.append(here)
        self.nodes[name] = self.root["nodes"][here]

    def likes(self, name):
        g = self.root["meshes"][self.nodes[name]["mesh"]]["primitives"][0]
        return {k: self.root["accessors"][i] for k, i in g["attributes"].items()}

    def write(self, path):
        while len(self.bin) % 4:
            self.bin.append(0)
        self.root["buffers"][0]["byteLength"] = len(self.bin)
        told = json.dumps(self.root, separators=(",", ":")).encode()
        told += b" " * (-len(told) % 4)
        with open(path, "wb") as f:
            f.write(struct.pack("<4sII", b"glTF", 2, 28 + len(told) + len(self.bin)) + struct.pack("<I4s", len(told), b"JSON") + told + struct.pack("<I4s", len(self.bin), b"BIN\0") + bytes(self.bin))


def joined(suit, level):
    names = [n for n, node in suit.nodes.items() if "mesh" in node and (n[-1] if n[-1] in "12" else "") == level and "targets" not in suit.root["meshes"][node["mesh"]]["primitives"][0]]
    forms = [suit.form(n) for n in names]
    first = np.cumsum([0] + [len(m["POSITION"]) for m in forms])
    whole = {k: np.concatenate([m[k] for m in forms]) for k in forms[0] if k != "f"}
    whole["f"] = np.concatenate([m["f"] + b for m, b in zip(forms, first)])
    suit.add("Whole" + level, whole, suit.likes(names[0]))


def above(p, hat):
    """How far over the hat's edge each point is; the form is told as it is bound, y up and z forward."""
    return p[:, 1] - hat[0] - hat[2] * (-p[:, 2] - hat[1])


def on_bones(form, of, to):
    """The same on the suit's bones, which are the person's and some more."""
    place = np.array([to.index(n) for n in of])
    return {**form, "JOINTS_0": np.where(form["WEIGHTS_0"] > 0, place[form["JOINTS_0"]], 0).astype(form["JOINTS_0"].dtype)}


def hair(form, hat, left=LEFT):
    colour = form["COLOR_0"]
    out = colour[:, 0] / (np.iinfo(colour.dtype).max if colour.dtype.kind == "u" else 1.0)
    a = above(form["POSITION"], hat)
    t = np.clip((a + UNDER) / UNDER, 0, 1)
    p = form["POSITION"] - form["NORMAL"] * (out * FAR_OUT * t * t * (3 - 2 * t) * (1 - left))[:, None]
    return {**form, "POSITION": p.astype(np.float32), "f": form["f"][(a[form["f"]] < OVER).any(1)]}


def far(form, hat, joints):
    is_open = np.array([n in OPEN for n in joints])
    w = form["WEIGHTS_0"]
    seen = (w * is_open[form["JOINTS_0"]]).sum(1) > 0.5 * w.sum(1)
    a = above(form["POSITION"], hat)
    # What is left of the crown is drawn down into the hat.
    p = form["POSITION"].copy()
    p[:, 1] -= np.maximum(a, 0)
    keep = seen[form["f"]].all(1) & (a[form["f"]] < OVER).any(1)
    return {**form, "POSITION": p, "f": form["f"][keep]}


def outermost(p, form):
    """How far out from the head's middle line the outermost cloth is that lies the same way as each point, and how far out the point is; so far that it does not count where there is none."""
    a, b, c = (form["POSITION"][form["f"][:, i]].astype(np.float64) for i in range(3))
    from_ = np.stack([0 * p[:, 0], p[:, 1], 0 * p[:, 2] + MIDDLE], 1)
    out = np.maximum(np.linalg.norm(p - from_, axis=1), 1e-6)
    way = ((p - from_) / out[:, None])[:, None]
    e, g, to = b - a, c - a, from_[:, None] - a
    x, y = np.cross(way, g), np.cross(to, e)
    det = (e * x).sum(-1)
    det = np.where(np.abs(det) < 1e-14, np.inf, det)
    u, v, t = (to * x).sum(-1) / det, (way * y).sum(-1) / det, (g * y).sum(-1) / det
    return np.where((u >= 0) & (v >= 0) & (u + v <= 1) & (t > 0.02), t, -1).max(1), out


def behind(form, cloth):
    """The face drawn in behind what covers nose and mouth: coarse as both are from afar, the nose would come through it."""
    p = form["POSITION"].astype(np.float64)
    cover, out = outermost(p, cloth)
    less = np.where((cover > 0) & (out - cover < THROUGH), np.minimum(cover - ROOM, out) / out, 1)
    p[:, 0] *= less
    p[:, 2] = MIDDLE + (p[:, 2] - MIDDLE) * less
    return {**form, "POSITION": p.astype(np.float32)}


def finish(suit_file, person_file, measures_file):
    with open(measures_file, encoding="utf-8") as f:
        told = json.load(f)
    suit, person = Glb(suit_file), Glb(person_file)
    if "Whole" in suit.nodes:
        raise ValueError(f"{suit_file} is finished already")
    for level in ("", "1", "2"):
        joined(suit, level)
    if not told.get("sealed"):
        of, to = person.joints(), suit.joints()
        for name in ("Hair", "Hair1") if told.get("hair", LEFT) > 0 else ():
            suit.add(name, on_bones(hair(person.form(name), told["hat"], told.get("hair", LEFT)), of, to), person.likes(name))
        left = far(person.form("Far"), told["hat"], of)
        if told.get("mouthOver"):
            left = behind(left, suit.form("Whole2"))
        suit.add("Far", on_bones(left, of, to), person.likes("Far"))
    suit.write(suit_file)
    print("SUIT finished", {n: len(suit.form(n)["f"]) for n in ("Whole", "Whole1", "Whole2", "Hair", "Hair1", "Far") if n in suit.nodes}, flush=True)


if __name__ == "__main__":
    finish(*(allowed(p) for p in sys.argv[1:4]))
