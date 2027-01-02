"""The heavy combat suit: plates all round, a closed helmet with a neck guard that is one with the armour, shoulders in layers, a frame down the legs that bears the weight, and on the back the power pack that drives it and hums."""
from heads import *  # noqa: F401,F403
import armour
from armour_paint import PAD_RIBS

BOTH = ("l", "r")
# At how many degrees round the head the columns of a plate before the whole face are.
SIDES = (0, 20, 42, 62, 80)


class Suit(armour.Suit):
    swell = 0.016
    stock = {"man": [65.0, 73.0, 13.0], "woman": [80.0, 84.0, 18.0, 8.0]}
    sealed = True
    parts = ("neck", "gloves", "cuffs", ("feet", True), ("breastplate", True), ("backplate", True), ("neck_guard", 0.138, 0.002, (0.026, 0.050)), ("belly", 3, 50), "belts", ("groin", True), ("pack", "heavy"), ("instrument", (0.150, 0.0)), *(("shoulder", s, 1.15, 3) for s in BOTH), *(("elbow", s) for s in BOTH), *(("forearm", s, True) for s in BOTH),
             ("wrist", True), *(("thigh", s, True) for s in BOTH), *(("shin", s, True) for s in BOTH), *(("knee", s) for s in BOTH), *(("frame", s) for s in BOTH), "head")

    # It has stood in the way of most, and most of all with its shoulders: a plate and two bands there are off other suits or only primed, and what tore is welded and bolted.
    mended = {("shoulder plate", -1): ("swapped",), ("shoulder plate", 1): ("weld", ((-0.070, 0.050), (-0.020, 0.082), (0.010, 0.140))), ("shoulder lame", 1): ("primed",), ("shin plate", -1): ("swapped",), ("thigh plate", 1): ("patch", ((0.016, 0.070), (0.040, 0.030), 0.12)),
              ("breastplate", 0): ("patch", ((-0.090, 0.110), (0.036, 0.028), -0.20)), ("forearm plate", 1): ("weld", ((-0.030, 0.060), (0.006, 0.084), (0.034, 0.088)))}
    battered = {"": 1.15, "shoulder plate": 1.5, "shoulder lame": 1.45, "brow": 1.25, "face plate": 1.25}
    patches = ()

    def head(self):
        """Pressed: a heavy brow, two eyes set deep under it, and a jaw of its own that goes forward and is slotted to breathe through."""
        self.closed()
        self.crest(0.060, 0.007, reach=(0.056, -0.010), rivets=0.0)
        self.face("face", (0, 20, 48, 74), [((0.034,) * 4, 0.118, 0.102, 2.1), ((0.004,) * 4, 0.118, 0.100, 2.0), ((-0.030,) * 4, 0.116, 0.096, 1.6)], "wool", rim=0.0)
        brow = (0, 12, 30, 52, 72, 84)
        self.face("brow", brow, [((0.066, 0.066, 0.064, 0.058, 0.046, 0.034), 0.131, 0.114, 2.35), ((0.044, 0.044, 0.047, 0.046, 0.036, 0.022), 0.146, 0.119, 2.2), ((0.006, 0.006, 0.015, 0.025, 0.017, 0.002), 0.153, 0.121, 2.1), ((0.004, 0.004, 0.014, 0.024, 0.016, 0.001), 0.130, 0.112, 2.2)], rim=0.0)
        for x in (1, -1):
            turns = x * np.array([5, 30, 62.0])
            self.add(pressed(("pane", "Helmet", STUFF["rubber"]), np.array([self.about(turns, z, self.front(turns, 0.129, 0.111, 2.0)) for z in (np.array([0.030, 0.034, 0.038]), np.array([-0.018, -0.016, -0.004]))]), self.head_bone, rim=0.0, out=V(0, -1, 0)))
        self.jaw()
        self.fasten("brow", self.studs("brow", [(s * a, 0.036) for s in (1, -1) for a in (10, 34, 58)]))
        self.covers()

    def jaw(self):
        """Folded from flat sheet: a keel from the nose down to a small chin, a cheek on each side that falls away from it, upright slots beside the keel, and a filter low and far back. That is the left side: on the right it is cut out for a stock, under a strip below the eye and to a lip at the chin, no farther than where the stock comes up, and what the stock lies on is a pad."""
        rows = [((0.010, -0.004, -0.008, 0.003, 0.010, 0.012), 0.134, 0.116, 2.0), ((-0.026, -0.028, -0.034, -0.030, -0.024, -0.018), 0.153, 0.115, 1.56), ((-0.092, -0.092, -0.086, -0.074, -0.064, -0.056), 0.153, 0.096, 1.42), ((-0.124, -0.122, -0.108, -0.092, -0.080, -0.070), 0.135, 0.082, 1.5)]
        slots = [(((s * (0.030 + 0.0085 * i), 0.056 + 0.003 * i), (s * (0.028 + 0.0078 * i), 0.088 - 0.002 * i)), 0.0044, 0.0048) for s in (1,) for i in range(3)]
        self.face("jaw", (0, 7, 24, 46, 68, 86), rows, rim=0.010, grooves=slots, side=1)
        self.face("keel", (-1, 0, 6), [((-0.002, -0.002, -0.006), 0.142, 0.130, 1.6), ((-0.028, -0.028, -0.030), 0.156, 0.141, 1.5), ((-0.090, -0.090, -0.090), 0.156, 0.131, 1.45), ((-0.115, -0.115, -0.113), 0.143, 0.119, 1.5)], rim=0.008)
        self.fasten("jaw", self.studs("jaw", [(74, -0.026), (40, -0.090), (30, -0.022)]))
        self.filter_on("jaw", 62, -0.060)
        self.face("cheek strip", (2, 24, 46, 66, 78), [((0.001, -0.004, 0.006, 0.011, 0.012), 0.134, 0.116, 2.0), ((-0.018, -0.017, -0.015, -0.013, -0.008), 0.144, 0.114, 1.8)], side=-1, rim=0.008)
        self.face("chin strip", (2, 11, 21), [((-0.096, -0.099, -0.107), 0.150, 0.095, 1.42), ((-0.124, -0.121, -0.117), 0.138, 0.085, 1.5)], side=-1, rim=0.008)
        self.fasten("chin strip", self.studs("chin strip", [(-12, -0.110)]))
        self.pad()

    def pad(self):
        """What a stock lies on: the coat's cloth, quilted over the right cheek, in ribs, from the keel to the ear and in under the strip and the lip."""
        turns = -np.array([88, 76, 64, 52, 41, 31, 22, 14, 7, 1.0])
        rows = np.array([self.about(turns, z, super(Suit, self).cloth_r(turns, z) + 0.001) for z in (-0.004, -0.026, -0.048, -0.068, -0.090, -0.114)])
        self.add(pressed(("cheek pad", "Helmet", STUFF["wool"]), rows, self.head_bone, rim=0.0, out=V(-1, -0.6, 0), grooves=[(((-PAD_RIBS[0], v), (PAD_RIBS[0], v)), 0.0032, 0.0022) for v in PAD_RIBS[1]]))

    def cloth_r(self, turns, dz):
        """The cloth is drawn in under the pad, or its folds would come through."""
        turns = (np.asarray(turns, float) + 180) % 360 - 180
        return super().cloth_r(turns, dz) - 0.008 * ease(turns, 4, -2) * ease(turns, -92, -84) * ease(np.asarray(dz, float), -0.120, -0.112)

    def filter_on(self, face, turn, dz, r=0.025):
        """A round filter that is screwed on a plate before the face."""
        p, n = self.on_face(face, turn, dz)
        n = unit(n + V(0, 0, -0.25))
        self.add(turned(("filter", "Helmet", STUFF["steel"]), [(-0.008, r - 0.003), (0.006, r), (0.018, r), (0.022, r - 0.004), (0.020, r * 0.5), (0.020, 0.001)], p, n, self.head_bone, sides=(10, 44), soft=1, relief=lambda u, v, d: 0.0012 * np.sin(u / 0.0070 * 2 * np.pi) * ease(v, 0.014, 0.017) * ease(v, 0.030, 0.027)))

    def closed(self, rivets=()):
        """The shell over skull and nape that every face is put before, and the cloth that the neck turns in."""
        self.skull(CLOSED, grow=0.028, crown=0.027, power=2.3, flare=0.004)
        self.shell(lambda a, dz, x: -0.0014 * np.exp(-((dz + 0.010) / 0.0018) ** 2) * ease(a, 110, 118) - 0.0014 * np.exp(-((x - 0.058) / 0.0018) ** 2) * ease(dz, 0.060, 0.070), rivets)
        self.wrap()

    def covers(self, size=(0.076, 0.084, 0.030)):
        for x in (1, -1):
            self.cup(x, size, plated=True, dz=0.013)
