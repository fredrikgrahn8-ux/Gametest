#!/usr/bin/env python3
"""Omräkning av ekonomi- och skalmodellen efter ägarens beslut (spelkoncept.md avsnitt 15: punkt 13, 2, 3, 11).

Körs med:  python3 docs/modell/ekonomimodell2.py     (läser antagandena ur ekonomimodell.py; sista raden "klar")

H. Världen växer: en värld går från 500 till 5 000 samtidiga spelare. Megastaden bygger ut som projekt.
I. Kassetterna sätter gränsen: skördarens drifttid följer ägarens besök.
J. Tre utvecklade världar med var sin exportfördel, lika och olika stora.
Alla tal är antaganden. Modellen söker fel i reglernas form, inte balansvärden.
"""
import math
from ekonomimodell import P, budget, brytpunkt, yta

def rubrik(t): print("\n" + "=" * 100 + "\n" + t + "\n" + "=" * 100)

# ------------------------------------------------------------------------------------------------
# H. Världen växer med befolkningen
# ------------------------------------------------------------------------------------------------
PROJEKT_CELLER = 50000      # ett reaktorsteg: celler/dygn
PROJEKT_TON = 20000         # material som ska fraktas dit
BYGGTID_MIN = 21            # dygn, även om materialet finns
UTLOSARE = 0.85             # megastaden beslutar när den egna energin är utnyttjad till så här mycket
NAVSTAD_VID = 1500          # var 1 500:e samtidig spelare bär en ny navstad, som vidgar den brukade ytan
NAVSTAD_YTA = 0.35          # varje ny navstad lägger till så här stor andel av grundytan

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
        # megastaden beslutar om nästa steg
        if framsyn:
            N_sen = n0 + (n1 - n0) * min(1.0, (dag + 2 * byggtid) / (veckor_till_topp * 7))
            matt = budget(N_sen, p)["energi"]
        else:
            matt = behov
        if bygge is None and matt > utlosare * egen:
            bygge = dict(start=dag, ton=PROJEKT_TON)
        if bygge is not None:
            # överskottet av malmkapacitet (skördare som inte behövs till annat) går till bygget
            kap = (b["Hs"] + b["Hn"] - b["H_hog"] - b["H_lag"]) * p["ton_per_skordare"]
            bygge["ton"] -= max(0.0, kap - b["malm"]) * 0.25        # en fjärdedel av överskottet går att köpa upp
            if bygge["ton"] <= 0 and dag - bygge["start"] >= byggtid:
                egen += PROJEKT_CELLER; klara.append((dag, N)); bygge = None
        if dag % 28 == 0: logg.append((dag, N, behov, egen, osig, brist, nav))
    return dict(brist_dagar=brist_dagar, storst_brist=storst_brist, storst_osig=storst_osig, klara=klara,
                forsta_brist=forsta_brist, logg=logg, egen0=egen0, egen=egen, slutbehov=behov)

def del_h():
    rubrik("H1. En värld växer från 500 till 5 000 samtidiga: megastaden bygger ut i steg")
    print(f"Megastadens egen energi från början: {vaxer(26)['egen0']:,.0f} celler/dygn. Varje steg ger {PROJEKT_CELLER:,} "
          f"och kräver {PROJEKT_TON:,} ton och minst {BYGGTID_MIN} dygn.")
    print(f"{'tillväxt till 5 000 på':26}{'steg byggda':>12}{'dygn med brist':>16}{'största brist':>15}"
          f"{'mest osigillerat':>18}{'första bristen':>26}")
    for v in (4, 8, 13, 26, 52, 104):
        r = vaxer(v)
        fb = f"dygn {r['forsta_brist'][0]}, N={r['forsta_brist'][1]:,.0f}" if r["forsta_brist"] else "aldrig"
        print(f"{str(v) + ' veckor':26}{len(r['klara']):>12}{r['brist_dagar']:>16}{r['storst_brist']:>15.0%}"
              f"{r['storst_osig']:>18.0%}{fb:>26}")
    rubrik("H2. Förloppet vid 26 veckors tillväxt (var fjärde vecka)")
    r = vaxer(26)
    print(f"{'dygn':>6}{'samtidiga':>11}{'behov':>12}{'megastaden':>12}{'spelarkraft':>13}{'brist':>10}{'navstäder':>11}")
    for dag, N, behov, egen, osig, brist, nav in r["logg"][:12]:
        print(f"{dag:>6}{N:>11,.0f}{behov:>12,.0f}{egen:>12,.0f}{osig:>13,.0f}{brist:>10,.0f}{nav + 3:>11}")
    print("steg klara: " + ", ".join(f"dygn {d} (N={n:,.0f})" for d, n in r["klara"]))
    rubrik("H3. Vad som avgör om megastaden hinner (26 veckors tillväxt om inget annat sägs)")
    fall = [("grundfall", {}), ("byggtid 60 dygn", dict(byggtid=60)), ("byggtid 120 dygn", dict(byggtid=120)),
            ("beslut vid 70 % i stället för 85 %", dict(utlosare=0.70)),
            ("megastaden ser två byggtider framåt", dict(framsyn=True)),
            ("byggtid 60 dygn, med framsyn", dict(byggtid=60, framsyn=True)),
            ("inga nya navstäder (fast yta)", dict(navstader=False)),
            ("8 veckors tillväxt, fast yta", dict(navstader=False, veckor=8)),
            ("8 veckors tillväxt, med framsyn", dict(framsyn=True, veckor=8))]
    print(f"{'fall':40}{'steg':>6}{'dygn med brist':>16}{'största brist':>15}{'mest osigillerat':>18}")
    for txt, kw in fall:
        kw = dict(kw); v = kw.pop("veckor", 26); r = vaxer(v, **kw)
        print(f"{txt:40}{len(r['klara']):>6}{r['brist_dagar']:>16}{r['storst_brist']:>15.0%}{r['storst_osig']:>18.0%}")
    rubrik("H4. Världen krymper: från 5 000 tillbaka till 1 000 efter utbyggnaden")
    r = vaxer(26); p = dict(P)
    for N in (5000, 3000, 1000, 500):
        b = budget(N, p)["energi"]
        print(f"  N={N:>5}: behov {b:>10,.0f} celler/dygn, megastadens utbyggda energi {r['egen']:>10,.0f}, "
              f"utnyttjad till {min(1, b / r['egen']):.0%}")

# ------------------------------------------------------------------------------------------------
# I. Kassetterna sätter gränsen
# ------------------------------------------------------------------------------------------------
def del_i():
    rubrik("I. Kassetterna sätter gränsen: en skördare går 1,5 dygn per laddning och står sedan still")
    GANGTID = 1.5           # dygn per kassettladdning (beslutet säger ett till två)
    BESOK_TIM = 0.3         # timmar per besökt skördare, med resa, när skördarna står nära varandra
    p0 = dict(P)
    tim_per_konto = p0["timmar_per_samtidig"] / p0["konton_per_samtidig"]
    print(f"Genomsnittskontot spelar {tim_per_konto:.1f} timmar per dygn. En ägare har {p0['skordare_per_agare']} skördare.")
    print(f"{'besök var':>12}{'drifttid':>10}{'malm kap/behov N=500':>22}{'N=5000':>9}{'energibrytpunkt':>17}"
          f"{'skördartim/spelad tim':>23}{'andel av ägarens speltid':>26}")
    for v in (1, 1.5, 2, 3, 5, 7, 14):
        drift = min(1.0, GANGTID / v)
        p = dict(p0); p["skotselgrad"] = p0["skotselgrad"] * drift
        kvot = []
        for N in (500, 5000):
            b = budget(N, p)                                   # megastaden utbyggd: inga skördare på lågbränsle
            kap = (b["Hs"] + b["Hn"] - b["H_hog"]) * p["ton_per_skordare"]
            kvot.append(kap / b["H_malm"] / p["ton_per_skordare"])
        sk = p["konton_per_samtidig"] * p["andel_agare"] * p["skordare_per_agare"] * p["skotselgrad"] * 24 / p["timmar_per_samtidig"]
        andel = p0["skordare_per_agare"] * BESOK_TIM / v / tim_per_konto
        print(f"{str(v) + ' dygn':>12}{drift:>10.0%}{kvot[0]:>21.1f}x{kvot[1]:>8.1f}x{brytpunkt(p):>17,.0f}{sk:>23.1f}{andel:>26.0%}")
    print("\nUtan NPC-skördare (noll NPC-prospektörer), besök var tredje dygn:")
    p = dict(p0); p["skotselgrad"] = p0["skotselgrad"] * 0.5; p["npc_prosp"] = 1e-9
    for N in (50, 500, 5000):
        b = budget(N, p); kap = (b["Hs"] + b["Hn"] - b["H_hog"]) * p["ton_per_skordare"]
        print(f"  N={N:>5}: malm kapacitet/behov {kap / b['H_malm'] / p['ton_per_skordare']:.2f}x")

# ------------------------------------------------------------------------------------------------
# J. Tre utvecklade världar
# ------------------------------------------------------------------------------------------------
def tre_varldar(folk, lastrum, fordel=3.0, veckor=1560, energi_egen=True):
    """Tre världar, tre varor. Värld i är bäst på vara i. Skeppet flyttar varje vecka varje vara från den
    billigaste världen till den dyraste tills skillnaden är fraktkostnaden eller lastrummet är fullt."""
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
        for w in W:                                           # importören betalar, högst 2 % av sina pengar per vecka
            x = max(-0.02 * M[w], min(0.02 * M[w], bet[w]))
            bet[w] = x
        tot = sum(bet)                                        # det som betalas ska tas emot: fördela resten
        ut = [max(0.0, x) for x in bet]; inn = [max(0.0, -x) for x in bet]
        if sum(ut) > 0 and sum(inn) > 0:
            k = min(sum(ut), sum(inn))
            for w in W:
                M[w] += -ut[w] / sum(ut) * k + inn[w] / sum(inn) * k
    slut = [[pris(w, g) for g in G] for w in W]
    prod = [[s[w][g] * slut[w][g] for g in G] for w in W]
    return aut, slut, frakt, imp, M0, M, prod

def del_j():
    rubrik("J. Tre utvecklade världar med var sin exportfördel")
    namn = ["Fjord", "Kanjon", "Tidvatten"]
    for txt, folk in (("lika stora", (1, 1, 1)), ("60 / 30 / 10 % av spelarna", (1.8, 0.9, 0.3)),
                      ("90 / 8 / 2 % av spelarna", (2.7, 0.24, 0.06))):
        for lastrum, ltxt in ((300, "litet lastrum"), (3000, "stort lastrum")):
            aut, slut, frakt, imp, M0, M, prod = tre_varldar(folk, lastrum)
            print(f"\n{txt}, {ltxt}:")
            for w in range(3):
                gap0 = max(aut[x][w] for x in range(3)) / min(aut[x][w] for x in range(3))
                gap1 = max(slut[x][w] for x in range(3)) / min(slut[x][w] for x in range(3))
                exp = -imp[w][w]; s_egen = prod[w][w]
                print(f"  {namn[w]:10} pengar {M[w] / M0[w]:>5.0%} av start, per spelare {M[w] / folk[w] / 1e6:>4.2f} | exporterar {exp / s_egen:>4.0%} av sin "
                      f"specialvara | prisskillnad på den i klustret: {gap0:.1f}x -> {gap1:.1f}x")
    rubrik("J2. Tre megastäder: hur många spelare bär klustret innan någon megastad måste bygga ut")
    bp = brytpunkt(dict(P))
    print(f"  En megastads egen energi räcker till {bp:,.0f} samtidiga. Tre megastäder: {3 * bp:,.0f} om spelarna fördelar sig lika.")
    for andel in ((1/3, 1/3, 1/3), (0.6, 0.3, 0.1), (0.9, 0.08, 0.02)):
        storsta = max(andel); print(f"  fördelning {' / '.join(f'{a:.0%}' for a in andel)}: den största megastaden når sin gräns "
                                    f"vid {bp / storsta:,.0f} samtidiga i hela klustret")
    p = dict(P)
    for N in (0, 20, 100):
        b = budget(N, p)
        print(f"  en megastad med {N} samtidiga: energibehov {b['energi']:,.0f}, varav megastadens egen drift "
              f"{b['stad_energi'] / b['energi']:.0%}; NPC-skördare i arbete {b['npc_i_arbete']:.0%}")

if __name__ == "__main__":
    del_h(); del_i(); del_j()
    print("\nklar")
