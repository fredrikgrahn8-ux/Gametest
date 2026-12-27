"""What the light suit is built on, before it was made tight; nobody wears it so. Cloth carries it. A padded carrier, one plate on the shoulder that is turned toward what one aims at, soft pads on the knees and elbows, a close helmet over an open face, and a short tail behind."""
from heads import *  # noqa: F401,F403
import armour

class Suit(armour.Suit):
    # What this class is told by: the eyes are seen. In the middle class they are always covered, and in the heavy one the whole face is.
    parts = ("neck", "tail", "gloves", "cuffs", "feet", "carrier", "belts", "instrument", "pack", ("shoulder", "l"), ("elbow", "l", True), ("elbow", "r", True), "wrist", ("knee", "l", True), ("knee", "r", True), "holster", "pocket", "pouches", "head", ("hoses", "light"))

    # Its one plate has torn and been welded; the trousers have been mended at one knee and behind the other.
    mended = {("shoulder plate", 1): ("weld", ((-0.050, 0.052), (-0.008, 0.074), (0.012, 0.118)))}
    battered = {"shoulder plate": 1.2}
    patches = (("r", 0.330, 40, (0.046, 0.054)), ("l", 0.250, -70, (0.044, 0.040)))

    def head(self):
        """A moulded shell cut high over the ears, with cups under it, goggles pushed up on the brow, and a cloth over nose and mouth."""
        self.moulded(HIGH_CUT)
        self.goggles(up=True, dz=0.072)

    def moulded(self, cut):
        """The shell with its rails, its cups and what holds it on: all but what is hooked to it."""
        self.skull(cut)
        # A groove round the crown and one down each side of it, where the shell is laid in three pieces.
        self.shell(lambda a, dz, x: -0.0014 * np.exp(-((x - 0.052) / 0.0018) ** 2) * ease(dz, 0.060, 0.070) - 0.0012 * np.exp(-((dz - 0.050) / 0.0018) ** 2) * ease(a, 118, 126), [(s * a, z, 0.0036) for s in (1, -1) for a, z in ((40, 0.054), (142, 0.010), (166, 0.012))])
        self.rails()
        self.wrap()
        for x in (1, -1):
            self.cup(x)
        self.chin_strap()
        self.microphone()
