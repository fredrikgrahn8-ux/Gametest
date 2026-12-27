"""The light suit with another head: an old steel helmet that has been mended with rivets, with covers of plate over the ears and nothing before the eyes."""
from heads import *  # noqa: F401,F403
import suit_light_loose

BOWL = ((0, 30, 60, 80, 112, 150, 180), (0.036, 0.035, 0.028, 0.018, 0.010, -0.014, -0.018))


class Suit(suit_light_loose.Suit):
    # The patch over the hole is cut from another suit's plate.
    mended = suit_light_loose.Suit.mended | {("patch plate", 0): ("swapped",)}

    def head(self):
        self.skull(BOWL, grow=0.026, crown=0.027, power=2.05, flare=0.004)
        # A rolled brim, a dent, and a patch over a hole.
        self.shell(lambda a, dz, x: 0.0024 * ease(dz - np.interp(a, *BOWL), 0.013, 0.011) - 0.0040 * np.exp(-((a - 118) / 13) ** 2 - ((dz - 0.075) / 0.014) ** 2), [(a, 0.056 + 0.004 * np.cos(np.radians(3 * a)), 0.0048) for a in range(15, 360, 30)] + [(a, 0.108, 0.0044) for a in range(0, 360, 60)])
        self.on_shell("patch plate", (0, 10, 21, 32), (0.068, 0.067, 0.066, 0.074), (0.116, 0.115, 0.112, 0.102), 0.0065)
        self.fasten("patch plate", [disc(*self.skull_at(s * a, z, 0.0075), 0.0040, 0.0030, 12, False) for s in (1, -1) for a, z in ((9, 0.074), (26, 0.078), (9, 0.108), (24, 0.101))])
        self.wrap()
        for x in (1, -1):
            self.cup(x, (0.074, 0.098, 0.020), plated=True)
        self.chin_strap()
        self.microphone()
