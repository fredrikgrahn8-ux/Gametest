"""The heavy suit with another head: riveted plate with one slit, and a keel down the middle that turns off what comes from ahead."""
from heads import *  # noqa: F401,F403
import suit_heavy
from suit_heavy import SIDES


class Suit(suit_heavy.Suit):
    def head(self):
        self.closed([(s * a, z, 0.0054) for s in (1, -1) for a, z in ((26, 0.088), (62, 0.080), (100, 0.074), (136, 0.070), (118, 0.034), (150, 0.030), (128, -0.026), (158, -0.034), (168, 0.066))])
        self.crest(0.050, 0.006, reach=(0.072, -0.030), rivets=0.0050)
        rows = [((0.070, 0.068, 0.062, 0.052, 0.040), 0.137, 0.118, 2.1), ((0.034,) * 5, 0.147, 0.121, 1.95), ((-0.012,) * 5, 0.153, 0.121, 1.74), ((-0.072, -0.071, -0.068, -0.062, -0.054), 0.154, 0.118, 1.68), ((-0.138, -0.132, -0.112, -0.092, -0.074), 0.142, 0.106, 1.72)]
        self.face("face plate", SIDES, rows, rim=0.012, flange=0.006)
        holes = [(x * (15 + 6.5 * i + 3.2 * (j % 2)), -0.078 - 0.0095 * j) for x in (1, -1) for j in range(3) for i in range(3)]
        self.fasten("face plate", self.studs("face plate", [(s * a, z) for s in (1, -1) for a, z in ((12, 0.052), (38, 0.048), (60, 0.036), (71, 0.004), (71, -0.036), (62, -0.070), (40, -0.100), (12, -0.118), (6, 0.034), (6, -0.030))], 0.0050) + [disc(*self.on_face("face plate", a, z), 0.0034, 0.0016, 12) for a, z in holes])
        # The slit in its frame, which is welded on: what comes along the plate goes over it.
        half, more = (0, 14, 34, 48), 0.012
        frame = [((0.026,) * 4, 0.146, 0.120, 1.84), ((0.023,) * 4, 0.147 + more, 0.121 + more, 1.84), ((-0.012,) * 4, 0.149 + more, 0.121 + more, 1.76), ((-0.015,) * 4, 0.150, 0.120, 1.76)]
        self.face("slit frame", half, frame, rim=0.0)
        self.face("pane", (0, 14, 32, 43), [((0.0125,) * 4, 0.1488 + more, 0.1222 + more, 1.82), ((-0.0020,) * 4, 0.1500 + more, 0.1222 + more, 1.79)], "rubber", rim=0.0)
        for x in (1, -1):
            # The hinges that it is lifted on.
            at = self.head_middle + V(x * (float(self.skull_r(90, 0.0)) + 0.002), 0.004, -0.004)
            self.add(turned(("hinge", "Helmet", STUFF["shell"]), [(-0.004, 0.042), (0.010, 0.042), (0.014, 0.036), (0.022, 0.034), (0.026, 0.024), (0.026, 0.001)], at, V(x, 0, 0), self.head_bone, sides=(12, 56), soft=1, extras=[disc(at + V(x * 0.0255, 0, 0), V(x, 0, 0), 0.012, 0.005, 6)] + [disc(at + V(x * 0.0135, 0.0385 * np.cos(q), 0.0385 * np.sin(q)), V(x, 0, 0), 0.0030, 0.003, 10, False) for q in np.arange(6) * np.pi / 3]))
