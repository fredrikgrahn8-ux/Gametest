"""The light suit: cloth carries it, taped and locked against thin air and dust, under the middle suit's first head, so no skin is seen. The filter sits where that head has its cheek's plate. With an open face it is suit_light_b.py."""
from heads import *  # noqa: F401,F403
import suit_light_b
import suit_medium

MIDDLE = suit_medium.Suit


class Suit(suit_light_b.Suit):
    stock = {"man": [41.0, 48.0], "woman": [46.0, 56.0]}
    cloth_edge = MIDDLE.cloth_edge
    head, long_shell, ears_and_cloth = MIDDLE.head, MIDDLE.long_shell, MIDDLE.ears_and_cloth

    def cheeks(self):
        """None: there is the filter, and on the right a stock."""
