"""The colours of the suits' stuffs, whole and worn, and of what is fastened on them, in the order that client/materials/suit.gdshader has them. The two people are told
apart by them from afar, in rain and in a low sun too: her coat is dark and warm, his light and cool, and each has a patch of the other's cloth. What is on legs, arms, hands and neck is never pale and warm: in a low sun that is the colour of skin, and somebody looks undressed.

`make_suit.py` writes them into a suit's .json. To change a colour alone: python3 tools/suits/dyes.py, which writes them into the files that lie in client/suits."""
import json
import os

# In order: the coat's membrane, heat-mirror cloth, ribbed seal, cloth, filled cloth, the boots' mould, pack cloth, the hat's mould, sheet, bare metal, rubber, glove, knitted, the cape's membrane, pressed shell, a patch.
SHELL = 14
MIRROR, GLASS, WIRE, THREAD = "#7d8482", "#0d1211", "#7b7d78", "#8f897b"
COAT = {
    "woman": (["#643c34", "#6d706b", "#2b2b29", "#3b3e3d", "#464138", "#303335", "#545c56", "#383a37", "#3a4041", "#6b6c66", "#272828", "#32363a", "#4f5f68", "#403a39", "#4b514e", "#6b7776"],
              ["#80584c", "#83867f", "#474641", "#535755", "#5c564a", "#4c5051", "#7a8278", "#5f615b", "#73756f", "#9c9c94", "#4a4a47", "#3f454a", "#6a7a83", "#635d5a", "#737973", "#848e8b"],
              "#3a6673", "#37424a"),
    "man": (["#6b7776", "#666c6d", "#292a2a", "#34393b", "#4c524a", "#2b2a29", "#45484a", "#2f3231", "#383d3e", "#66665f", "#252525", "#2e3033", "#4a5050", "#5e665c", "#3d4344", "#643c34"],
            ["#848e8b", "#7d8283", "#474641", "#4a5154", "#5e645a", "#484645", "#6c7172", "#4d5150", "#73756f", "#9c9c94", "#484846", "#3c3e42", "#5e6464", "#7e867a", "#6c7477", "#80584c"],
            "#843640", "#2f3532"),
}
# What the shield has in front is meant to be seen, and is painted paler than anything that one moves in.
SHIELD_FRONT = {"woman": ("#5f6d73", "#34383a"), "man": ("#626862", "#383a37")}


def of(suit, who):
    whole, bared, signal, stripe = COAT[who]
    whole, bared = list(whole), list(bared)
    if suit == "shield":
        whole[SHELL], bared[SHELL] = SHIELD_FRONT[who]
    # The mirror cloth where an edge is turned out, wire on the boots, glass in sheet, the signal colour on shells, a dark stripe in what is knitted, thread on what is mended.
    sewn = [MIRROR, stripe, stripe, stripe, stripe, WIRE, WIRE, stripe, GLASS, WIRE, WIRE, stripe, stripe, MIRROR, signal, THREAD]
    return {"whole": whole, "bared": bared, "sewn": sewn}


if __name__ == "__main__":
    folder = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "client", "suits")
    for file in sorted(os.listdir(folder)):
        if file.endswith(".json"):
            path = os.path.join(folder, file)
            who, suit = file[:-5].split("_", 1)
            with open(path, encoding="utf-8") as f:
                told = json.load(f)
            told["dyes"] = of(suit, who)
            with open(path, "w", encoding="utf-8") as f:
                json.dump(told, f, indent=1)
