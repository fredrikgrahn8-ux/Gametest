#!/usr/bin/env python3
"""Recalculation of the economy and scale model after the owner's decisions (game-concept.md section 15: items 13, 2, 3, 11).

Run with:  python3 docs/model/economy_model2.py     (reads the assumptions from economy_model.py; last line "done")

H. The world grows: a world goes from 500 to 5,000 concurrent players. The megacity expands as a project.
I. The cassettes set the limit: the harvester's run time follows the owner's visits.
J. Three developed worlds with an export advantage each, of equal and of different sizes.
All numbers are assumptions. The model looks for faults in the form of the rules, not balance values.
"""
import math
from economy_model import P, budget, brytpunkt, yta

def rubrik(t): print("\n" + "=" * 100 + "\n" + t + "\n" + "=" * 100)

# ------------------------------------------------------------------------------------------------
# H. The world grows with the population
# ------------------------------------------------------------------------------------------------
PROJEKT_CELLER = 50000      # one reactor step: cells/day
PROJEKT_TON = 20000         # material to be hauled there
BYGGTID_MIN = 21            # days, even if the material is there
UTLOSARE = 0.85             # the megacity decides when its own energy is used to this extent
NAVSTAD_VID = 1500          # every 1,500th concurrent player carries a new hub town, which widens the worked area
NAVSTAD_YTA = 0.35          # each new hub town adds this share of the base area

def vaxer(veckor_till_topp, byggtid=BYGGTID_MIN, utlosare=UTLOSARE, n0=500, n1=5000, framsyn=False, navstader=True):
    p = dict(P)
    egen0 = p["grundlast"] + min(p["hog_platser"], p["reaktor_tak_iso"] / p["iso_per_dag"]) * (
        p["iso_per_dag"] * p["cell_per_iso"] - p["e_skordare"])
    netto_lag = p["lag_brutto"] - p["e_skordare"]
    egen, bygge, klara, logg = egen0, None, [], []
    dagar = veckor_till_topp * 7 + 365
    brist_dagar = 0; storst_brist = 0.0; storst_osig = 0.0; forsta_brist = None
    for dag in range(dagar):
        N = n0 + (n1 - n0) * min(1.0, dag / (veckor_till_topp * 7))
        b = budget(N, p)
        behov = b["energi"]
        nav = int(N // NAVSTAD_VID) if navstader else 0
        platser = p["lag_tathet"] * yta(p) * (1 + NAVSTAD_YTA * nav)
        spelarkraft_max = platser * netto_lag
        gap = max(0.0, behov - egen)
        osig = min(gap, spelarkraft_max)
        brist = gap - osig
        if brist > 1:
            brist_dagar += 1; storst_brist = max(storst_brist, brist / behov)
            if forsta_brist is None: forsta_brist = (dag, N)
        storst_osig = max(storst_osig, osig / behov)
        # the megacity decides on the next step
        if framsyn:
            N_sen = n0 + (n1 - n0) * min(1.0, (dag + 2 * byggtid) / (veckor_till_topp * 7))
            matt = budget(N_sen, p)["energi"]
        else:
            matt = behov
        if bygge is None and matt > utlosare * egen:
            bygge = dict(start=dag, ton=PROJEKT_TON)
        if bygge is not None:
            # the surplus of ore capacity (harvesters not needed for anything else) goes to the build
            kap = (b["Hs"] + b["Hn"] - b["H_hog"] - b["H_lag"]) * p["ton_per_skordare"]
            bygge["ton"] -= max(0.0, kap - b["malm"]) * 0.25        # a quarter of the surplus can be bought up
            if bygge["ton"] <= 0 and dag - bygge["start"] >= byggtid:
                egen += PROJEKT_CELLER; klara.append((dag, N)); bygge = None
        if dag % 28 == 0: logg.append((dag, N, behov, egen, osig, brist, nav))
    return dict(brist_dagar=brist_dagar, storst_brist=storst_brist, storst_osig=storst_osig, klara=klara,
                forsta_brist=forsta_brist, logg=logg, egen0=egen0, egen=egen, slutbehov=behov)

def del_h():
    rubrik("H1. A world grows from 500 to 5,000 concurrent: the megacity expands in steps")
    print(f"The megacity's own energy at the start: {vaxer(26)['egen0']:,.0f} cells/day. Each step gives {PROJEKT_CELLER:,} "
          f"and requires {PROJEKT_TON:,} tons and at least {BYGGTID_MIN} days.")
    print(f"{'growth to 5,000 over':26}{'steps built':>12}{'days short':>16}{'peak shortage':>15}"
          f"{'most unsealed':>18}{'first shortage':>26}")
    for v in (4, 8, 13, 26, 52, 104):
        r = vaxer(v)
        fb = f"day {r['forsta_brist'][0]}, N={r['forsta_brist'][1]:,.0f}" if r["forsta_brist"] else "never"
        print(f"{str(v) + ' weeks':26}{len(r['klara']):>12}{r['brist_dagar']:>16}{r['storst_brist']:>15.0%}"
              f"{r['storst_osig']:>18.0%}{fb:>26}")
    rubrik("H2. The course at 26 weeks of growth (every fourth week)")
    r = vaxer(26)
    print(f"{'day':>6}{'concurrent':>11}{'demand':>12}{'megacity':>12}{'player power':>13}{'shortage':>10}{'hub towns':>11}")
    for dag, N, behov, egen, osig, brist, nav in r["logg"][:12]:
        print(f"{dag:>6}{N:>11,.0f}{behov:>12,.0f}{egen:>12,.0f}{osig:>13,.0f}{brist:>10,.0f}{nav + 3:>11}")
    print("steps done: " + ", ".join(f"day {d} (N={n:,.0f})" for d, n in r["klara"]))
    rubrik("H3. What decides whether the megacity keeps up (26 weeks of growth unless said otherwise)")
    fall = [("base case", {}), ("build time 60 days", dict(byggtid=60)), ("build time 120 days", dict(byggtid=120)),
            ("decision at 70 % instead of 85 %", dict(utlosare=0.70)),
            ("the megacity sees two build times ahead", dict(framsyn=True)),
            ("build time 60 days, with foresight", dict(byggtid=60, framsyn=True)),
            ("no new hub towns (fixed area)", dict(navstader=False)),
            ("8 weeks of growth, fixed area", dict(navstader=False, veckor=8)),
            ("8 weeks of growth, with foresight", dict(framsyn=True, veckor=8))]
    print(f"{'case':40}{'steps':>6}{'days short':>16}{'peak shortage':>15}{'most unsealed':>18}")
    for txt, kw in fall:
        kw = dict(kw); v = kw.pop("veckor", 26); r = vaxer(v, **kw)
        print(f"{txt:40}{len(r['klara']):>6}{r['brist_dagar']:>16}{r['storst_brist']:>15.0%}{r['storst_osig']:>18.0%}")
    rubrik("H4. The world shrinks: from 5,000 back to 1,000 after the expansion")
    r = vaxer(26); p = dict(P)
    for N in (5000, 3000, 1000, 500):
        b = budget(N, p)["energi"]
        print(f"  N={N:>5}: demand {b:>10,.0f} cells/day, the megacity's expanded energy {r['egen']:>10,.0f}, "
              f"used to {min(1, b / r['egen']):.0%}")

# ------------------------------------------------------------------------------------------------
# I. The cassettes set the limit
# ------------------------------------------------------------------------------------------------
def del_i():
    rubrik("I. The cassettes set the limit: a harvester runs 1.5 days per charge and then stands still")
    GANGTID = 1.5           # days per cassette charge (the decision says one to two)
    BESOK_TIM = 0.3         # hours per visited harvester, with travel, when the harvesters stand close together
    p0 = dict(P)
    tim_per_konto = p0["timmar_per_samtidig"] / p0["konton_per_samtidig"]
    print(f"The average account plays {tim_per_konto:.1f} hours per day. An owner has {p0['skordare_per_agare']} harvesters.")
    print(f"{'visit every':>12}{'run time':>10}{'ore cap/demand N=500':>22}{'N=5000':>9}{'break point':>17}"
          f"{'harvester h / h played':>23}{'share of owner playtime':>26}")
    for v in (1, 1.5, 2, 3, 5, 7, 14):
        drift = min(1.0, GANGTID / v)
        p = dict(p0); p["skotselgrad"] = p0["skotselgrad"] * drift
        kvot = []
        for N in (500, 5000):
            b = budget(N, p)                                   # the megacity expanded: no harvesters on low fuel
            kap = (b["Hs"] + b["Hn"] - b["H_hog"]) * p["ton_per_skordare"]
            kvot.append(kap / b["H_malm"] / p["ton_per_skordare"])
        sk = p["konton_per_samtidig"] * p["andel_agare"] * p["skordare_per_agare"] * p["skotselgrad"] * 24 / p["timmar_per_samtidig"]
        andel = p0["skordare_per_agare"] * BESOK_TIM / v / tim_per_konto
        print(f"{str(v) + ' d':>12}{drift:>10.0%}{kvot[0]:>21.1f}x{kvot[1]:>8.1f}x{brytpunkt(p):>17,.0f}{sk:>23.1f}{andel:>26.0%}")
    print("\nWithout NPC harvesters (zero NPC prospectors), a visit every third day:")
    p = dict(p0); p["skotselgrad"] = p0["skotselgrad"] * 0.5; p["npc_prosp"] = 1e-9
    for N in (50, 500, 5000):
        b = budget(N, p); kap = (b["Hs"] + b["Hn"] - b["H_hog"]) * p["ton_per_skordare"]
        print(f"  N={N:>5}: ore capacity/demand {kap / b['H_malm'] / p['ton_per_skordare']:.2f}x")

# ------------------------------------------------------------------------------------------------
# J. Three developed worlds
# ------------------------------------------------------------------------------------------------
def tre_varldar(folk, lastrum, fordel=3.0, veckor=1560, energi_egen=True):
    """Three worlds, three goods. World i is best at good i. The ship moves each good every week from the
    cheapest world to the dearest until the difference is the freight cost or the hold is full."""
    W = range(3); G = range(3)
    M = [1e6 * f for f in folk]
    s = [[1000.0 * folk[w] * (fordel if g == w else 1.0) for g in G] for w in W]
    imp = [[0.0] * 3 for _ in W]
    OMS, ANDEL = 0.1, 1 / 3
    def pris(w, g):
        d = ANDEL * OMS * M[w]; i = imp[w][g]
        return (-i + math.sqrt(i * i + 4 * s[w][g] * d)) / (2 * s[w][g])
    aut = [[pris(w, g) for g in G] for w in W]
    frakt = [0.1 * sum(aut[w][g] for w in W) / 3 for g in G]
    M0 = list(M)
    for _ in range(veckor):
        bet = [0.0] * 3
        for g in G:
            pr = [pris(w, g) for w in W]
            lo, hi = min(W, key=lambda w: pr[w]), max(W, key=lambda w: pr[w])
            if pr[hi] - pr[lo] > frakt[g]:
                steg = 0.02 * lastrum
                if imp[hi][g] + steg <= lastrum and imp[lo][g] - steg >= -lastrum:
                    imp[hi][g] += steg; imp[lo][g] -= steg
            for w in W: bet[w] += imp[w][g] * pr[w]
        for w in W:                                           # the importer pays, at most 2 % of its money per week
            x = max(-0.02 * M[w], min(0.02 * M[w], bet[w]))
            bet[w] = x
        tot = sum(bet)                                        # what is paid must be received: distribute the rest
        ut = [max(0.0, x) for x in bet]; inn = [max(0.0, -x) for x in bet]
        if sum(ut) > 0 and sum(inn) > 0:
            k = min(sum(ut), sum(inn))
            for w in W:
                M[w] += -ut[w] / sum(ut) * k + inn[w] / sum(inn) * k
    slut = [[pris(w, g) for g in G] for w in W]
    prod = [[s[w][g] * slut[w][g] for g in G] for w in W]
    return aut, slut, frakt, imp, M0, M, prod

def del_j():
    rubrik("J. Three developed worlds with an export advantage each")
    namn = ["Fjord", "Canyon", "Tide"]
    for txt, folk in (("equal size", (1, 1, 1)), ("60 / 30 / 10 % of the players", (1.8, 0.9, 0.3)),
                      ("90 / 8 / 2 % of the players", (2.7, 0.24, 0.06))):
        for lastrum, ltxt in ((300, "small hold"), (3000, "large hold")):
            aut, slut, frakt, imp, M0, M, prod = tre_varldar(folk, lastrum)
            print(f"\n{txt}, {ltxt}:")
            for w in range(3):
                gap0 = max(aut[x][w] for x in range(3)) / min(aut[x][w] for x in range(3))
                gap1 = max(slut[x][w] for x in range(3)) / min(slut[x][w] for x in range(3))
                exp = -imp[w][w]; s_egen = prod[w][w]
                print(f"  {namn[w]:10} money {M[w] / M0[w]:>5.0%} of start, per player {M[w] / folk[w] / 1e6:>4.2f} | exports {exp / s_egen:>4.0%} of its "
                      f"specialty good | price difference on it in the cluster: {gap0:.1f}x -> {gap1:.1f}x")
    rubrik("J2. Three megacities: how many players the cluster carries before any megacity must expand")
    bp = brytpunkt(dict(P))
    print(f"  A megacity's own energy lasts to {bp:,.0f} concurrent. Three megacities: {3 * bp:,.0f} if the players spread out equally.")
    for andel in ((1/3, 1/3, 1/3), (0.6, 0.3, 0.1), (0.9, 0.08, 0.02)):
        storsta = max(andel); print(f"  distribution {' / '.join(f'{a:.0%}' for a in andel)}: the largest megacity reaches its limit "
                                    f"at {bp / storsta:,.0f} concurrent in the whole cluster")
    p = dict(P)
    for N in (0, 20, 100):
        b = budget(N, p)
        print(f"  a megacity with {N} concurrent: energy demand {b['energi']:,.0f}, of which the megacity's own operation "
              f"{b['stad_energi'] / b['energi']:.0%}; NPC harvesters at work {b['npc_i_arbete']:.0%}")

if __name__ == "__main__":
    del_h(); del_i(); del_j()
    print("\ndone")
