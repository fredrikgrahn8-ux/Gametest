"""The middle combat suit: a full set of plates on the limbs over the same cloth, a chest's plate with a band under it, a low neck of plate, and a helmet with more shell on it. Nothing hangs loose on it."""
from heads import *  # noqa: F401,F403
import armour

BOTH = ("l", "r")


class Suit(armour.Suit):
    stock = {"man": [48.0, 58.0], "woman": [52.0, 66.0]}
    parts = ("neck", "gloves", "cuffs", ("feet", True), "breastplate", "backplate", "neck_guard", "belly", "belts", "groin", "instrument", ("pack", "medium"), *(("shoulder", s) for s in BOTH), *(("upper_arm", s) for s in BOTH), *(("elbow", s) for s in BOTH), *(("forearm", s, False, 1) for s in BOTH), ("wrist", True),
             ("thigh", "l"), ("thigh", "r", False, ()), *(("shin", s) for s in BOTH), *(("knee", s) for s in BOTH), "holster", ("pouches", ((-48, 0.082, 0.120, 0.048), (46, 0.074, 0.105, 0.042), (72, 0.090, 0.128, 0.050), (152, 0.104, 0.100, 0.044), (-152, 0.104, 0.100, 0.044))), "head", ("hoses", "medium"))

    # A thigh's plate and an elbow's are off another suit, and a shin's has only been primed; the breastplate has been shot at and so has the other thigh, and the right shoulder has torn.
    mended = {("thigh plate", 1): ("swapped",), ("shin plate", -1): ("primed",), ("elbow cap", 1): ("swapped",), ("thigh plate", -1): ("patch", ((0.014, 0.064), (0.036, 0.028), -0.16)), ("breastplate", 0): ("patch", ((0.088, 0.172), (0.031, 0.025), 0.22)), ("shoulder plate", -1): ("weld", ((-0.052, 0.040), (-0.012, 0.066), (0.004, 0.112)))}
    cloth_edge = CLOTH_UP
    patches = (("l", 0.300, -58, (0.050, 0.042)),)

    def head(self):
        """Riveted: a brow of plate, a strap over the crown and covers over the ears, all put on a shell that goes down over the neck; goggles before the eyes, and a plate on the left cheek over the cloth. The right one is free for a stock."""
        self.long_shell([(s * a, z, 0.0044) for s in (1, -1) for a, z in ((96, 0.052), (118, 0.050), (140, 0.046), (128, -0.020), (156, -0.048), (156, 0.004))])
        self.on_shell("brow plate", (0, 12, 25, 39, 53, 66), (0.028, 0.027, 0.025, 0.022, 0.018, 0.012), (0.076, 0.075, 0.073, 0.068, 0.061, 0.050), 0.006)
        self.fasten("brow plate", [disc(*self.skull_at(s * a, z, 0.007), 0.0046, 0.0032, 12, False) for s in (1, -1) for a, z in ((18, 0.064), (40, 0.060), (58, 0.049))])
        self.crest(reach=(0.070, 0.010))
        self.ears_and_cloth()
        self.cheeks()
        self.goggles()

    def long_shell(self, rivets):
        self.skull(LONG, grow=0.027, crown=0.026, power=2.4, flare=0.009)
        self.shell(lambda a, dz, x: -0.0013 * np.exp(-((dz + 0.004) / 0.0018) ** 2) * ease(a, 112, 118), rivets, ROUNDER)

    def ears_and_cloth(self):
        self.wrap()
        for x in (1, -1):
            self.cup(x, (0.078, 0.084, 0.024), plated=True, dz=0.012)

    def cheeks(self, sides=(1,)):
        """A plate on the cheek, hung in the ear's cover."""
        for x in sides:
            turns = x * np.array([44, 62, 84.0])
            rows = np.array([self.about(turns, z, self.cloth_r(turns, z) + d) for z, d in ((np.array([-0.054, -0.044, -0.036]), 0.010), (np.array([-0.074, -0.070, -0.062]), 0.013), (np.array([-0.090, -0.098, -0.088]), 0.008))])
            n = unit((rows[1, 1] - self.head_middle) * V(1, 1, 0))
            self.add(pressed(("cheek plate", "Helmet", STUFF["shell"]), rows, self.head_bone, rim=0.007, flange=0.005, out=n, bolts=[(0.0, 0.012, 0.0042), (0.016, 0.026, 0.0042), (-0.016, 0.026, 0.0042)]))
