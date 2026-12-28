"""The light suit with an open face: the cloth, carrier and helmet of suit_light_loose.py, with its seams taped, rings where it is locked together, a filter with its own hose at the mouth, a hard pack, and plates off other suits."""
from heads import *  # noqa: F401,F403
import suit_light_loose

GONE = ("pack", ("elbow", "r", True), ("hoses", "light"), "tail")


class Suit(suit_light_loose.Suit):
    parts = ("neck", "tail", *(p for p in suit_light_loose.Suit.parts[1:] if p not in GONE and p != "head"), ("elbow", "r", True), ("forearm", "r", False, 1), ("lock_ring", "upperarm_r", "lowerarm_r", 0.62), *(("lock_ring", f"calf_{s}", f"foot_{s}", 0.27) for s in "lr"),
             ("pack", "hard"), "head", ("hoses", "light"), "breather")

    mended = {("shoulder plate", 1): ("swapped",), ("forearm plate", -1): ("patch", ((0.004, 0.086), (0.026, 0.022), 0.20))}
    taped = True

    def lock_ring(self, joint, following, share):
        """Two halves of pressed sheet that lock one length of the suit to the next, with a catch outside."""
        limb = self.limb(joint, following)
        w, t = self.bone(**{joint: 1}), limb.long * share
        turns = np.arange(16) * 22.5
        rows = np.array([[limb.at(t + dt, a, gap, True)[0] for a in turns] for dt, gap in ((-0.017, 0.001), (-0.012, 0.0075), (0.012, 0.0075), (0.017, 0.001))])
        out = rows - (limb.a + t * limb.d)
        out = unit(out - (out @ limb.d)[..., None] * limb.d)
        slot = "ArmGuards" if "arm" in joint else "LegGuards"
        self.add(pressed(("lock ring", slot, STUFF["steel"]), rows, w, closed=True, rim=0.0, out=out))
        # Before the arm is where a stock comes: there the catch is behind it.
        p, n = limb.at(t, -62 if "arm" in joint else 62, 0.009, True)
        self.add(case(("strap latch", slot, STUFF["steel"]), (0.034, 0.040, 0.012), p, n, w, up=limb.d, chamfer=0.003, extras=[block((0.014, 0.046, 0.006), (0, 0, 0.005))]))

    def breather(self):
        """A filter of its own on the cloth, to the left of the mouth where no stock is, and a hose from it down to the instrument."""
        turn, dz = np.array([40.0]), -0.082
        p = self.about(turn, dz, self.cloth_r(turn, dz))[0]
        n = unit((p - self.head_middle) * V(1, 1, 0) + V(0, 0, -0.012))
        self.add(turned(("filter", "Helmet", STUFF["shell"]), [(-0.008, 0.026), (0.004, 0.027), (0.006, 0.0235), (0.016, 0.0235), (0.019, 0.019), (0.020, 0.002)], p, n, self.head_bone, sides=(12, 48), soft=1,
                        extras=[knob(0.0045, 0.003, (0, 0, 0))(p + n * 0.020 + a * 0.011, np.array([a, np.cross(n, a), n])) for a in (unit(np.cross(n, V(0, 0, 1)) * np.cos(k) + V(0, 0, 1) * np.sin(k)) for k in np.arange(6) * np.pi / 3)]))
        o, axes, size = self.instrument_at
        up = axes[1] if axes[1][2] > 0 else -axes[1]
        end = o + up * size[1] / 2 + V(0.050, 0, 0)
        first = p + n * 0.006 + V(0, 0, -0.024)
        path = spline(np.array([first, first + V(0.004, -0.010, -0.032), (first + end) / 2 + V(0.016, -0.030, 0), end + up * 0.034 + V(0, -0.008, 0), end]), 40)
        top, low = first[2], end[2]
        self.add(hose(("filter hose", "Helmet", STUFF["rubber"]), path, 0.0085, lambda q: self.mix(q, ease(q[:, 2], low + 0.02, top - 0.01), "head", "spine_03"), spans=12))
