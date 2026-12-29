"""The light suit with another head: the same shell with a lamp and an aerial, and no goggles."""
from heads import HIGH_CUT
import suit_light_loose


class Suit(suit_light_loose.Suit):
    def head(self):
        self.moulded(HIGH_CUT)
        self.lamp_on()
        self.whip()
