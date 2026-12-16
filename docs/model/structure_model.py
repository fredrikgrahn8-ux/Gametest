#!/usr/bin/env python3
"""Structures and crafting on paper (game-concept.md section 10.3 and 7.7).

Run with:  python3 docs/model/structure_model.py > docs/model/output-structure.txt   (last line "done")

A. Are ten plot rights enough for a village of five households and a town of twenty-five?
B. What does a power grid cost against cassettes, and what does the grid do to the cassettes' limit on ore?
C. What holds mass production in check: tool wear, material, power or demand?
All numbers are assumptions. Those in economy_model.py are read from there. The model looks for faults in the
form of the rules.
"""
from economy_model import P, budget

def rubrik(t): print("\n" + "=" * 100 + "\n" + t + "\n" + "=" * 100)

# plot rights and power (cells/day in operation) per structure
S = {  # name: (plot rights, power)
 "bostad": (1, 2), "depå": (1, 3), "skördare": (1, P["e_skordare"]), "odling": (1, 5), "vattenverk": (1, 8),
 "verkstad": (2, 10), "fabrik": (3, 0), "laboratorium": (2, 15), "butik": (1, 3), "lager": (1, 2),
 "klinik": (2, 15), "terminal": (1, 10), "kraftverk": (3, 0), "landningsplatta": (2, 10), "kontrollkärna": (2, 20),
 "cantina": (1, 5), "torn": (1, 6),
}
TAK, SKORDARTAK = 10, 3
LINJE_DELAR = 24            # parts per day from a factory line (a part is the economy model's unit: 5 tons, 10 cells)
KASSETT = 10                # cells
SILO_DYGN = 1.5             # the harvester's silo holds this many days' output
NETTO_BRANSLE = P["lag_brutto"] - P["e_skordare"]   # cells/day from a harvester on low-grade fuel

def ratt(d): return sum(S[k][0] * n for k, n in d.items())
def strom(d, linjer_i_drift=1.0):
    return sum(S[k][1] * n for k, n in d.items()) + d.get("fabrik", 0) * LINJE_DELAR * P["e_del"] * linjer_i_drift

HUSHALL = {
 "Prospektör":  {"bostad": 1, "skördare": 3, "depå": 1},
 "Bonde":       {"bostad": 1, "odling": 6, "vattenverk": 1},
 "Hantverkare": {"bostad": 1, "verkstad": 1, "fabrik": 2, "butik": 1},
 "Handlare":    {"bostad": 1, "butik": 2, "lager": 2, "cantina": 1},
 "Stridsfolk":  {"bostad": 1, "depå": 1},
 "Ensamvarg (hela kedjan själv)": {"bostad": 1, "skördare": 3, "odling": 1, "verkstad": 1, "fabrik": 1},
}
BY_GEMENSAMT = {"kraftverk": 1, "klinik": 1, "terminal": 1}
STAD_GEMENSAMT = {"kraftverk": 3, "klinik": 2, "terminal": 2, "kontrollkärna": 1, "landningsplatta": 2, "torn": 8, "lager": 4}

def del_a():
    rubrik("A. PLOT RIGHTS: are ten per player enough?")
    print(f"{'household':34}{'plot rights':>11}{'left of 10':>12}{'energy/day':>12}")
    for n, d in HUSHALL.items():
        print(f"{n:34}{ratt(d):>11}{TAK - ratt(d):>12}{strom(d):>12.0f}")
    by = ["Prospektör", "Bonde", "Hantverkare", "Handlare", "Stridsfolk"]
    eget = sum(ratt(HUSHALL[n]) for n in by)
    print(f"\nVillage of five households, one of each: own structures {eget} of {5 * TAK} plot rights, shared {ratt(BY_GEMENSAMT)}"
          f" -> {eget + ratt(BY_GEMENSAMT)} of {5 * TAK} ({5 * TAK - eget - ratt(BY_GEMENSAMT)} left)")
    eget25 = eget * 5
    print(f"Town of twenty-five households, five of each: own {eget25}, shared {ratt(STAD_GEMENSAMT)}"
          f" -> {eget25 + ratt(STAD_GEMENSAMT)} of {25 * TAK} ({25 * TAK - eget25 - ratt(STAD_GEMENSAMT)} left)")
    print("\nThe megacity's premises count against the same ten: whoever has a shop (1) and a workshop (2) in the megacity has 7 left in the wilderness.")
    print("\nA person with several accounts:")
    for k in (1, 2, 5):
        print(f"  {k} accounts: {k * TAK} plot rights, {k} households" + ("  -> a village, alone" if k >= 5 else ""))
    k = P["konton_per_samtidig"]
    for N in (50, 500, 5000):
        konton = N * k
        print(f"  {N:>5} concurrent = {konton:>6} accounts: at most {konton // 5:>5} villages or {konton // 25:>4} towns if all live in one")

def del_b():
    rubrik("B. POWER GRID AGAINST CASSETTES")
    by = {}
    for n in ("Prospektör", "Bonde", "Hantverkare", "Handlare", "Stridsfolk"):
        for k_, v in HUSHALL[n].items(): by[k_] = by.get(k_, 0) + v
    for k_, v in BY_GEMENSAMT.items(): by[k_] = by.get(k_, 0) + v
    for drift, txt in ((1.0, "the factories run around the clock"), (0.33, "the factories run a third of the time"), (0.0, "the factories stand still")):
        last = strom(by, drift)
        kass = last / KASSETT
        bransle = last / NETTO_BRANSLE
        print(f"\nThe village of five households, {txt}: load {last:.0f} cells/day")
        print(f"  on cassettes: {kass:.0f} cassettes a day, {last * 7:.0f} cells a week at full price, and someone carries them there")
        print(f"  on its own power plant with low-grade fuel ({NETTO_BRANSLE} cells net per fuel harvester): {bransle:.1f} fuel harvesters")
        print(f"    the village's harvester cap: 5 households x {SKORDARTAK} = {5 * SKORDARTAK}; ore harvesters in the village: {by['skördare']}; "
              f"left for fuel: {5 * SKORDARTAK - by['skördare']}  -> {'suffices' if bransle <= 5 * SKORDARTAK - by['skördare'] else 'DOES NOT SUFFICE'}")
    delar_dygn = P["slit_skordare"]
    print(f"\nWhat the power costs the village per cell:")
    print(f"  cassette: 1.00 cell per cell, plus the round")
    kost = delar_dygn * (P["e_del"] + 0) / NETTO_BRANSLE
    print(f"  own power plant: {delar_dygn} parts per fuel harvester per day = {delar_dygn * P['e_del']:.1f} cells in manufacturing"
          f" -> {kost:.3f} cell per cell, plus lease and a plot right per fuel harvester")
    print(f"  -> the power grid costs about {kost:.0%} of the cassettes. The village in practice makes its own cells.")

    print("\nThe power grid and the cassettes' limit on ore (economy-and-scale, finding 11):")
    print(f"{'owner visits every':22}{'run time on cassettes':>24}{'on grid, silo as limit':>28}{'on grid with NPC round':>26}")
    for besok in (1.5, 3, 7, 14):
        kas = min(1.0, 1.5 / besok); silo = min(1.0, SILO_DYGN / besok)
        print(f"{str(besok) + ' days':22}{kas:>24.0%}{silo:>28.0%}{1.0:>26.0%}")
    print("  The cassette and the silo give the same limit as long as the silo holds as many days as the cassettes last.")
    print("  A hired NPC who empties the silo removes the limit entirely: the harvester runs steadily.")
    for N in (500, 5000):
        b = budget(N, P)
        full = (b["Hs"] / P["skotselgrad"] + b["Hn"]) * P["ton_per_skordare"] / b["malm"]
        print(f"  {N} concurrent, all player harvesters in steady operation: ore capacity {full:.1f} times the demand")

def del_c():
    rubrik("C. MASS PRODUCTION: what holds it in check?")
    print(f"A factory line: {LINJE_DELAR} parts/day, {LINJE_DELAR * P['e_del']} cells/day, {LINJE_DELAR * P['ton_per_del']} tons/day"
          f" (= {LINJE_DELAR * P['ton_per_del'] / P['ton_per_skordare']:.0f} harvesters' output)")
    print(f"\n{'concurrent':>10}{'demand parts/day':>18}{'lines needed':>19}{'crafters (5 % of accounts)':>29}{'lines they can own (2)':>23}{'overcapacity':>15}")
    for N in (50, 500, 1500, 5000):
        b = budget(N, P)
        behov = b["delar"]; linjer = behov / LINJE_DELAR
        hv = N * P["konton_per_samtidig"] * 0.05
        print(f"{N:>10}{behov:>18.0f}{linjer:>19.1f}{hv:>29.0f}{hv * 2:>23.0f}{hv * 2 / linjer:>14.0f}x")
    print("\nTool wear as a brake: a tool set costs 3 parts and lasts K copies")
    print(f"{'K':>6}{'markup on each copy':>28}{'tool parts/day at 500 concurrent':>40}")
    b = budget(500, P)
    for K in (20, 50, 100, 300):
        print(f"{K:>6}{3 / K:>28.1%}{b['delar'] * 3 / K:>40.0f}")
    print("\nWhat a part costs to make (cells), with ore at 1 cell per ton:")
    for txt, el in (("on cassettes", 1.0), ("village grid", 0.01)):
        kraft = P["e_del"] * el; malm = P["ton_per_del"] * 1.0; verktyg = (kraft + malm) * 3 / 100
        print(f"  {txt:14}: power {kraft:.1f} + ore {malm:.1f} + tools {verktyg:.2f} = {kraft + malm + verktyg:.1f}")
    print("\nThe edge: a narrow tolerance band against a vein that runs dry")
    for ton in (2000, 10000, 50000):
        ex = ton * 0.3 / 0.02          # 30 % of the vein holds the band; a weapon takes 20 kg of the fine material
        print(f"  vein of {ton:>6} tons, 30 % within the band, 20 kg per item: {ex:>9.0f} copies before the template dies")

if __name__ == "__main__":
    del_a(); del_b(); del_c()
    print("\ndone")
