"""The middle suit with another head: a half mask of plate from ear to ear under the goggles."""
from heads import *  # noqa: F401,F403
import suit_medium


class Suit(suit_medium.Suit):
    def head(self):
        self.long_shell([(s * a, z, 0.0038) for s in (1, -1) for a, z in ((40, 0.056), (128, -0.022), (160, -0.050))])
        self.ears_and_cloth()
        half = (0, 13, 30, 52, 70, 86)
        self.face("jaw", half, [((-0.024, -0.033, -0.045, -0.045, -0.036, -0.022), 0.131, 0.096, 2.0), ((-0.050, -0.053, -0.059, -0.058, -0.050, -0.040), 0.145, 0.099, 1.95), ((-0.096, -0.096, -0.090, -0.082, -0.074, -0.068), 0.139, 0.094, 1.9), ((-0.118, -0.117, -0.108, -0.098, -0.088, -0.080), 0.121, 0.086, 1.95)], rim=0.008, relief=lambda u, v, e: 0.0022 * ease(e, 0.0070, 0.0085) * ease(np.abs(u), 0.044, 0.047), grooves=[(((s * (0.019 + 0.007 * i), 0.044), (s * (0.022 + 0.007 * i), 0.068)), 0.0034, 0.0040) for s in (1, -1) for i in range(3)])
        # Three slots to breathe through on each side of the chin.
        self.fasten("jaw", self.studs("jaw", [(s * a, z) for s in (1, -1) for a, z in ((62, -0.056), (62, -0.080))], 0.0042))
        self.goggles()
