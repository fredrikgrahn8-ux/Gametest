"""The colours of the suits' stuffs, whole and worn, and of what is fastened on them, in the order that client/materials/suit.gdshader has them. The two people are told
apart by them from afar, in rain and in a low sun too: her coat is dark and warm, his light and cool, and each has a patch of the other's cloth. What is on legs, arms, hands and neck is never pale and warm: in a low sun that is the colour of skin, and somebody looks undressed.

`make_suit.py` writes them into a suit's .json. To change a colour alone: python3 tools/suits/dyes.py, which writes them into the files that lie in client/suits."""
import json
import os

# In order: the coat's membrane, heat-mirror cloth, ribbed seal, cloth, filled cloth, the boots' mould, pack cloth, the hat's mould, sheet, bare metal, rubber, glove, knitted, the cape's membrane, pressed shell, a patch.
PACK, SHELL = 6, 14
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
# what she has rolled up behind, and what her collar is lined with, is oxide red that has been washed out; his is bone. There is no mirror cloth.
HUNTER = {
    # Darker than the ground at night and in fog, for that is what they are found by there.
    "woman": (["#3b3935", "#46413c", "#272624", "#353330", "#3d2c28", "#2c2825", "#373531", "#373531", "#40403e", "#5e5d57", "#222120", "#292625", "#3a3632", "#292624", "#32312f", "#423e39"],
              ["#7a7468", "#766d5f", "#403f3c", "#5f5a4f", "#5e4b43", "#615a50", "#716a5b", "#6f695b", "#73736e", "#8e8c85", "#434240", "#4e4843", "#666056", "#615a50", "#66645d", "#71685e"]),
    "man": (["#393935", "#44403b", "#262523", "#353430", "#4a473d", "#2b2926", "#373631", "#353531", "#40403e", "#5e5d57", "#222120", "#282725", "#353531", "#282724", "#30302d", "#3d3d3a"],
            ["#79766a", "#746b5e", "#403f3c", "#5e5b4c", "#6e695b", "#615b50", "#706b5d", "#6e6a5b", "#73736e", "#8e8c85", "#434240", "#4d4843", "#605d55", "#615b50", "#65645d", "#6b6b62"]),
}

# The combat suits: sheet that was painted once in a grey green like stone with moss on it and has gone chalky, over dark grey cloth. Under the paint, and where only a primer has been laid on, it is the brown of rust; what is off another suit is blue grey.
# Nothing on it is white, and nothing is black beside it.
ARMOUR = (["#393935", "#44403b", "#262523", "#31322f", "#3a3a34", "#2b2825", "#484236", "#353531", "#2e3233", "#5e5d57", "#222221", "#282624", "#3b3831", "#282724", "#4a4b41", "#3d3d3a"],
          ["#79766a", "#746b5e", "#403f3c", "#5d5c53", "#6e695b", "#5b554b", "#6c6757", "#6e6a5b", "#505353", "#8e8c85", "#454440", "#4c4742", "#625e52", "#615b50", "#77746a", "#6b6b62"])
# What another class has of its own: the light one's canvas is dark, or its carrier would be told for a plate from afar; the heavy one's sheet is a little darker and greyer, and more of it is bare.
OWN = {"light": {6: ("#1d1f1f", "#484741"), 0: ("#3e3f37", "#7c796c"), 10: ("#2a2a28", "#56554f")}, "heavy": {14: ("#43453f", "#7d7c75")}}
RUST, MENDED, PANE = "#402e27", "#3a444b", "#262b2e"

# The front that is worn at the outpost's counter: glass cloth that was pale when it lay under a hull's plates, a pocket of the plate itself, and eyelets of steel.
COUNTER = {PACK: ("#74776c", "#94968a"), SHELL: ("#5c645f", "#7d827c")}
EYELET = "#8c8e88"


def of(suit, who):
    whole, bared, signal, stripe = COAT[who]
    whole, bared = list(whole), list(bared)
    if suit == "hunter":
        whole, bared = HUNTER[who]
        return {"whole": whole, "bared": bared, "sewn": ["#48302b" if who == "woman" else "#565247", *["#6f6a5b"] * 4, WIRE, WIRE, "#6f6a5b", "#4b4f4a", WIRE, WIRE, "#6f6a5b", "#6f6a5b", whole[1], "#7a7566", THREAD], "mirrors": 0.0, "weave": 0.35, "greased": 0.45}
    # The same suit with another head has the same colours.
    if suit.split("_")[0] in ("light", "medium", "heavy"):
        whole, bared = (list(some) for some in ARMOUR)
        for stuff, (new, worn) in OWN.get(suit.split("_")[0], {}).items():
            whole[stuff], bared[stuff] = new, worn
        return {"whole": whole, "bared": bared, "sewn": ["#565247", *[MENDED] * 4, WIRE, "#565247", "#6f6a5b", PANE, WIRE, WIRE, "#6f6a5b", MENDED, whole[1], RUST, THREAD], "mirrors": 0.0, "weave": 0.45, "greased": 0.40}
    if suit == "shield":
        for stuff, (new, worn) in SHIELD[who].items():
            whole[stuff], bared[stuff] = new, worn
    # The mirror cloth where an edge is turned out, wire on the boots, glass in sheet, the signal colour on shells, a dark stripe in what is knitted, thread on what is mended.
    sewn = [MIRROR, stripe, stripe, stripe, stripe, WIRE, WIRE, stripe, GLASS, WIRE, WIRE, stripe, stripe, MIRROR, signal, THREAD]
    for stuff, (new, worn) in COUNTER.items() if suit == "counter" else ():
        whole[stuff], bared[stuff], sewn[PACK] = new, worn, EYELET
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
