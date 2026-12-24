"""The colours of the suits' stuffs, whole and worn, and of what is fastened on them, in the order that client/materials/suit.gdshader has them. The two people are told
apart by them from afar, in rain and in a low sun too: her coat is dark and warm, his light and cool, and each has a patch of the other's cloth. What is on legs, arms, hands and neck is never pale and warm: in a low sun that is the colour of skin, and somebody looks undressed.

`make_suit.py` writes them into a suit's .json. To change a colour alone: python3 tools/suits/dyes.py, which writes them into the files that lie in client/suits."""
import json
import os

# In order: the coat's membrane, heat-mirror cloth, ribbed seal, cloth, filled cloth, the boots' mould, pack cloth, the hat's mould, sheet, bare metal, rubber, glove, knitted, the cape's membrane, pressed shell, a patch.
SHELL = 14
MIRROR, GLASS, WIRE, THREAD = "#7d8482", "#0d1211", "#7b7d78", "#8f897b"
COAT = {
    "woman": (["#643c34", "#6d706b", "#2b2b29", "#3b3e3d", "#464138", "#303335", "#545c56", "#444640", "#3a4041", "#6b6c66", "#272828", "#32363a", "#45484a", "#403a39", "#4b514e", "#4c5655"],
              ["#80584c", "#83867f", "#474641", "#535755", "#5c564a", "#4c5051", "#7a8278", "#5f615b", "#73756f", "#9c9c94", "#4a4a47", "#3f454a", "#5f6365", "#635d5a", "#737973", "#66716f"],
              "#3a6673", "#37424a"),
    "man": (["#6b7776", "#666c6d", "#292a2a", "#383733", "#4c524a", "#2b2a29", "#45484a", "#3d403d", "#383d3e", "#66665f", "#252525", "#2e3033", "#4a5050", "#5e665c", "#474a45", "#643c34"],
            ["#848e8b", "#7d8283", "#474641", "#52514c", "#5e645a", "#484645", "#6c7172", "#4d5150", "#73756f", "#9c9c94", "#484846", "#3c3e42", "#5e6464", "#7e867a", "#70746c", "#80584c"],
            "#843640", "#2f3532"),
}
# The shield's plates, and under their polymer the bare fibre; and its apron of hide, which is dark: pale and warm over the thighs would be skin in a low sun.
WOOL, HIDE = 3, 5
SHIELD = {"woman": {SHELL: ("#4d585e", "#7d7a6d"), HIDE: ("#2f2926", "#6a5d52"), WOOL: ("#4a4e51", "#63676a")}, "man": {SHELL: ("#4f554f", "#7d7a6d"), HIDE: ("#33291f", "#6e6050"), WOOL: ("#4b4a45", "#65645e")}}

# The hunter's cloth and leather are nearly one colour, a dark grey olive, and what tells one part from another is what it is made of and where it has gone dry and pale. Who is who is told by small things in an old dye that has faded:
# her gaiter and her patch are rust, his patch is blue. What is folded out is lined with brown wool, and not with mirror cloth.
HUNTER = {
    "woman": (["#4c4842", "#5a5048", "#2b2a29", "#44403b", "#49453f", "#39332f", "#48443d", "#48443d", "#484947", "#676461", "#272625", "#302c2b", "#4e3e3b", "#39332f", "#3f3e3c", "#554742"],
              ["#898177", "#86786d", "#484543", "#6d665c", "#706961", "#7c7167", "#81786b", "#80776b", "#81807c", "#9e9a95", "#4b4947", "#58514f", "#7b6864", "#7c7167", "#74716e", "#81736a"]),
    "man": (["#4a4944", "#574e46", "#2b2928", "#43413b", "#484641", "#36322f", "#48443c", "#45433c", "#494947", "#696461", "#272524", "#2e2b2a", "#44423d", "#36322f", "#3e3d3b", "#4c4e4c"],
            ["#898177", "#86756b", "#494543", "#6b655c", "#6f6962", "#7b6e65", "#81776b", "#7f776c", "#84807c", "#a19a95", "#4a4745", "#57504e", "#6c665e", "#7b6e65", "#74706d", "#7b7874"]),
}


def of(suit, who):
    whole, bared, signal, stripe = COAT[who]
    whole, bared = list(whole), list(bared)
    if suit == "hunter":
        whole, bared = HUNTER[who]
        return {"whole": whole, "bared": bared, "sewn": [whole[1], *["#6f6a5b"] * 4, WIRE, WIRE, "#6f6a5b", "#61655f", WIRE, WIRE, "#6f6a5b", "#6f6a5b", whole[1], "#7a7566", THREAD], "mirrors": 0.0}
    if suit == "shield":
        for stuff, (new, worn) in SHIELD[who].items():
            whole[stuff], bared[stuff] = new, worn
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
