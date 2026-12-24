"""What skin.py paints with: the form laid out on its picture, chance that has no seams, lines on the skin, and files."""
import numpy as np
import OpenImageIO as oiio


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def read(path):
    """A picture as light and not as the screen has it, its first row at the bottom as a form's picture is counted."""
    x = oiio.ImageBuf(path).get_pixels(oiio.FLOAT)[::-1]
    c = x[..., :3]
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    return np.concatenate([c, x[..., 3:]], -1).astype(np.float32)


def write(x, path, light=True, quality=90):
    """The other way. A quality of 0 loses nothing."""
    x = np.clip(np.asarray(x, np.float32), 0, 1)
    if light:
        c = x[..., :3]
        c = np.where(c <= 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - 0.055)
        x = np.concatenate([c, x[..., 3:]], -1)
    x = np.ascontiguousarray((x[::-1] * 255 + 0.5).astype(np.uint8))
    s = oiio.ImageSpec(x.shape[1], x.shape[0], x.shape[2], oiio.UINT8)
    s.attribute("compression", f"webp:{quality}" if quality else "lossless:80")
    # What a clear point has for a colour is kept: the engine makes the smaller pictures from it.
    s.attribute("webp:exact", 1)
    s.attribute("oiio:UnassociatedAlpha", 1)
    o = oiio.ImageOutput.create(path)
    assert o and o.open(path, s), oiio.geterror()
    o.write_image(x)
    o.close()


def blur(v, r):
    """A soft mean within r points, twice, so that no square is seen."""
    v = np.asarray(v, np.float64)
    for _ in range(2):
        for ax in (0, 1):
            pad = [(0, 0)] * v.ndim
            pad[ax] = (r + 1, r)
            c = np.cumsum(np.pad(v, pad, "edge"), ax)
            k = 2 * r + 1
            v = (np.take(c, range(k, c.shape[ax]), ax) - np.take(c, range(0, c.shape[ax] - k), ax)) / k
    return v.astype(np.float32)


def half(x):
    return (x[::2, ::2] + x[1::2, ::2] + x[::2, 1::2] + x[1::2, 1::2]) / 4


class Laid:
    """A form laid out on its picture: for each point of the picture where on the form it is, how it faces, and what its points carry."""

    def __init__(self, size):
        self.size = size
        self.on = np.zeros((size, size), bool)
        self.at = np.zeros((size, size, 3), np.float32)
        self.faces = np.zeros((size, size, 3), np.float32)
        self.old = np.zeros((size, size, 2), np.float32)
        self.part = np.zeros((size, size), np.uint8)
        self.carried = {}

    def lay(self, o, part, carries, unpack):
        me = o.data
        me.calc_loop_triangles()
        uv = np.empty(len(me.loops) * 2, np.float32)
        me.uv_layers.active.data.foreach_get("uv", uv)
        uv = uv.reshape(-1, 2)
        co = np.array([v.co[:] for v in me.vertices], np.float32)
        no = np.array([v.normal[:] for v in me.vertices], np.float32)
        loops = np.array([t.loops[:] for t in me.loop_triangles])
        verts = np.array([t.vertices[:] for t in me.loop_triangles])
        n = self.size
        for name in carries:
            self.carried.setdefault(name, np.zeros((n, n), np.float32))
        for tl, tv in zip(loops, verts):
            p = uv[tl] * n
            # A point more all round, so that no seam is seen where the smaller pictures mix.
            x0, y0 = np.maximum(np.floor(p.min(0)).astype(int) - 3, 0)
            x1, y1 = np.minimum(np.ceil(p.max(0)).astype(int) + 3, n)
            gx, gy = np.meshgrid(np.arange(x0, x1) + 0.5, np.arange(y0, y1) + 0.5)
            d = (p[1, 1] - p[2, 1]) * (p[0, 0] - p[2, 0]) + (p[2, 0] - p[1, 0]) * (p[0, 1] - p[2, 1])
            if abs(d) < 1e-9:
                continue
            a = ((p[1, 1] - p[2, 1]) * (gx - p[2, 0]) + (p[2, 0] - p[1, 0]) * (gy - p[2, 1])) / d
            b = ((p[2, 1] - p[0, 1]) * (gx - p[2, 0]) + (p[0, 0] - p[2, 0]) * (gy - p[2, 1])) / d
            w = np.stack([a, b, 1 - a - b], -1)
            tall = np.array([np.linalg.norm(p[i] - p[(i + 1) % 3]) for i in (1, 2, 0)])
            out = np.maximum(-w, 0) * (abs(d) / np.maximum(tall, 1e-6))
            near = out.max(-1) <= 2.5
            inside = near & (w.min(-1) >= -1e-4)
            block = (slice(y0, y1), slice(x0, x1))
            take = inside | (near & ~self.on[block])
            c = np.clip(w, 0, 1)
            c /= c.sum(-1, keepdims=True)
            self.at[block][take] = (c @ co[tv])[take]
            self.faces[block][take] = (c @ no[tv])[take]
            self.old[block][take] = (c @ unpack(uv[tl]))[take]
            self.part[block][take] = part
            for name, value in carries.items():
                self.carried[name][block][take] = (c @ value[tv])[take]
            self.on[block] |= inside
        self.near = self.part > 0

    def points(self):
        self.where = np.nonzero(self.near)
        return self.at[self.where]


def chance3(p, scale, seed, turns=1):
    """Chance that goes over smoothly from place to place in space, about from -1 to 1, so that it has no seam where the picture has."""
    out = np.zeros(len(p), np.float32)
    total = 0
    for k in range(turns):
        r = np.random.default_rng(seed + k)
        grid = r.standard_normal((40, 40, 40)).astype(np.float32)
        q = p / (scale / 2 ** k) + r.uniform(0, 40, 3)
        i = np.floor(q).astype(int)
        f = q - i
        f = f * f * (3 - 2 * f)
        v = 0
        for a in (0, 1):
            for b in (0, 1):
                for c in (0, 1):
                    v = v + grid[(i[:, 0] + a) % 40, (i[:, 1] + b) % 40, (i[:, 2] + c) % 40] * (f[:, 0] if a else 1 - f[:, 0]) * (f[:, 1] if b else 1 - f[:, 1]) * (f[:, 2] if c else 1 - f[:, 2])
        out += v / 2 ** k
        total += 4 ** -k
    return out / np.sqrt(total)


def to_line(p, line):
    """How far each place is from a broken line, and how far along it, from 0 to 1."""
    best, along = np.full(len(p), 9e9, np.float32), np.zeros(len(p), np.float32)
    n = len(line) - 1
    for i in range(n):
        a, b = line[i], line[i + 1]
        ab = b - a
        t = np.clip(((p - a) @ ab) / max(ab @ ab, 1e-12), 0, 1)
        d = np.linalg.norm(p - a - t[:, None] * ab, axis=1)
        nearer = d < best
        best[nearer] = d[nearer]
        along[nearer] = (i + t[nearer]) / n
    return best, along


def near_box(p, line, room):
    lo, hi = line.min(0) - room, line.max(0) + room
    return np.nonzero(((p > lo) & (p < hi)).all(1))[0]
