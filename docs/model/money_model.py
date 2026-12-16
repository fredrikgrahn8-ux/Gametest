#!/usr/bin/env python3
"""Money model: money that is fuel (game-concept.md section 15, item 17; sections 8.2 and 8.4).

Run with:  python3 -I docs/model/money_model.py > docs/model/output-money.txt   (the last line is "done")

The question: does the money run out when the world works hard, and do players save cells instead of using their
gear? The model steps day by day through three year cycles: a year to get in step, the year that is tested and
a year after. It follows charged cells (sealed at Meridian, unsealed in player power plants), cells that are
burned, account credits and the vault behind them, the ship's net flow on shuttle day, hoarded cells, goods
that are made and a price level from the money supply against the goods.

All numbers are assumptions, not measurements. The energy need and the capacities are read from economy_model.py.
The model looks for faults in the shape of the rules, not balance values.

Unit: cells (1 cell = 1 charged kWh). Price level P = 1.00 in the starting position. P below 1 is deflation (a cell
buys more), P above 1 is inflation. The value of a cell in goods is 1/P.
"""
import os
import sys

sys.dont_write_bytecode = True                                   # no __pycache__ beside the models
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # so that python3 -I finds economy_model.py
from economy_model import P as E, budget, yta  # noqa: E402

A = dict(
    # --- time ---
    ar=56,                  # days per year cycle: eight weeks, two per season (game concept 4.4)
    sasong=(0.85, 1.05, 1.00, 1.10),  # activity winter, spring, summer, autumn; mean 1.0. My assumption from 4.4:
                            # winter closes passes, spring and autumn are expensive freight and "the last chance to fill the stocks"
    # --- consumption ---
    nat_andel=0.10,         # share of the energy that goes through villages' power grids and not as cells (10.3). My assumption
    pasl=0.30,              # turnover = 1.3 x the energy that is burned (economy_model.py part G: "the energy plus markup")
    eps=0.30,               # what is burned responds to the cell's value: 1 % dearer energy gives 0.3 % less burned.
                            # My assumption (real energy in the short run: 0.1-0.3)
    cykel=7,                # days from fuel to sold goods (cassette 1.5 days, then freight and sale). My assumption
    parkera=0.5,            # share of gear that is parked on the days when running gives a loss. My assumption
    # --- money ---
    kassa_dagar=21,         # all together hold money for this many days of turnover. My assumption
                            # (part G in economy_model.py counts on a pile of two months' income for one who saves)
    konto_andel=0.5,        # share of the money that is account credits (8.2: the town pays by account). My assumption
    tackning=1.0,           # cells in Meridian's vault per account credit. The concept does not say it explicitly (see the text)
    prisfart=0.3,           # prices go 30 % of the way to balance per day. My assumption
    varor_minne=14,         # the money is measured against the goods as an average over a season (14 days), not against today's. My assumption:
                            # no one holds less money because winter is calm
    # --- charging ---
    eta=2.0,                # charging responds to the cell's value: a cell worth 1 % more gives 2 % more charged, up to
                            # capacity (isotope miners and power plants run more when it pays). My assumption
    hog_kap=min(E["hog_platser"], E["reaktor_tak_iso"] / E["iso_per_dag"]) * E["iso_per_dag"] * E["cell_per_iso"],
                            # Meridian's charging in a new world: 150 sites x 10 isotopes x 100 cells = 150 000/day
                            # (economy_model.py: hog_platser, iso_per_dag, cell_per_iso)
    marginal=1 / 0.85 - 1,  # a built-out megacity has 18 % more capacity than the mean need: new reactor step at 85 %
                            # utilization (economy_model2.py, UTLOSARE)
    osig_platser=E["lag_tathet"] * yta(E),   # 982 sites for low-grade fuel, radius 25 km (economy_model.py)
    osig_netto=E["lag_brutto"] - E["e_skordare"],  # 40 cells/day per site (economy_model.py)
    navstad_vid=1500, navstad_yta=0.35,      # every 1,500th player gives a hub town that widens the area (economy_model2.py)
    osig_fullt_vid=1000,    # the player power plants are fully built out at 1,000 concurrent, in proportion below. My assumption
    osig_nyttj=0.5,         # player power plants run at half at normal cell value (dearer to charge). My assumption
    osig_skala=1.0,         # 1 = with unsealed charging, 0 = without
    # --- the ship ---
    skepp_varde=30000,      # shuttle day's trade in each direction, cells/week: 5,000 tons of bulk (economy_model.py)
                            # x 3 cells/ton (economy_model.py part C), times two for goods that are not bulk. My assumption
    skepp_sving=0.5,        # largest net flow of cells with the ship, share of the trade. My assumption
    skepp_svar=2.5,         # the ceiling is reached at a 20 % price difference against the cluster (8.4: "prices lean toward the imbalance")
    skepp_netto=0.0,        # fixed net flow per week, share of the trade (negative = money leaves the world)
    # --- proposals being tested (not in the concept) ---
    reserv_dagar=10,        # policy 'reserv': Meridian stocks charged cells for this many days of consumption,
                            # charged with spare capacity in calm seasons. The owner's decision (game concept 8.2)
    # --- build-out (part H) ---
    steg=50000,             # one reactor step: cells/day (economy_model2.py, PROJEKT_CELLER)
    byggtid=21,             # days from decision to operation (economy_model2.py, BYGGTID_MIN); one step at a time (4.5)
    bygg_vid=0.85,          # new step when the need is 85 % of capacity (economy_model2.py, UTLOSARE)
    bygg_snitt=56,          # the need is measured as an average over a year cycle, so that the seasons do not build. My assumption
    malpase=False,          # alternative: a step that is not needed (the average under 85 % without it) is mothballed,
                            # tested once per year cycle; putting it back in operation takes the build time. Not in the concept
    upptag=False,           # alternative: when the money is more than the price level needs, Meridian takes cells into the stock
                            # (pays out less), and the stock is used before new charging. Not in the concept
)

NS = (50, 5000)
SASONG_NAMN = ("winter", "spring", "summer", "autumn")


def rubrik(t):
    print("\n" + "=" * 100 + "\n" + t + "\n" + "=" * 100)


def rad(*celler, bredd=11, forsta=36):
    print("".join(str(c).rjust(bredd) if i else str(c).ljust(forsta) for i, c in enumerate(celler)))


def grund(N, a, e=E):
    """The starting position at N concurrent players and P = 1."""
    b = budget(N, e)
    B0 = max(0.0, b["energi"] - e["grundlast"]) * (1 - a["nat_andel"])   # the base load is current directly, no cells
    nav = int(N // a["navstad_vid"])
    capU = (a["osig_platser"] * a["osig_netto"] * (1 + a["navstad_yta"] * nav)
            * min(1.0, N / a["osig_fullt_vid"]) * a["osig_skala"])
    QU0 = a["osig_nyttj"] * capU
    QM0 = B0 - QU0
    capM = max(a["hog_kap"], QM0 * (1 + a["marginal"]))
    return dict(B0=B0, QU0=QU0, QM0=QM0, capU=capU, capM=capM, M0=a["kassa_dagar"] * (1 + a["pasl"]) * B0,
                spelar=b["spel_energi"] / b["energi"])


def sim(N, a, fall=(), politik="pris", spar=0.0, e=E, ar_antal=3, bygg=None, spar_ar=None, uttag_ar=None):
    """Three year cycles. fall: 'dubbel' (double activity in autumn: double fuel and double goods),
    'belagring' (double fuel in autumn, no more goods), 'blockad' (Meridian charges nothing on days 14-27).
    politik: 'pris' (charging responds to the cell's value), 'monopol' (Meridian charges the same whatever happens),
    'malpris' (Meridian charges to hold P = 1), 'reserv' (malpris and a stock of charged cells),
    'fiat' (comparison: what is burned is replaced the same day, as if the money were not fuel).
    spar: share of the players' income that is put in a pile as cells.
    The cases and the saving apply to year 2 (days 56-111) and, for the saving, also year 3.
    bygg: None (fixed capacity), 'bränt' (new reactor step when what is burned reaches 85 % of capacity),
    'laddat' (when what Meridian wants to charge, saving and correction against the price included, reaches 85 %) or
    'sparat' (what is burned plus what is saved, without the correction). spar_ar = (first, last) years with
    saving; uttag_ar = (first, last) years when the pile is taken out again, evenly spread."""
    g = grund(N, a, e)
    B0, QU0, QM0, capU, capM, M0 = g["B0"], g["QU0"], g["QM0"], g["capU"], g["capM"], g["M0"]
    m, h, L = a["pasl"], a["kassa_dagar"], a["ar"]
    K = a["konto_andel"] * M0
    R = a["tackning"] * K
    kontant = M0 - K
    Cu = kontant * QU0 / B0 if B0 else 0.0
    Cs = kontant - Cu
    H = 0.0
    P = 1.0
    Ph = []
    B_ig, QU_ig, Hf_ig, Yref = B0, QU0, 0.0, (1 + m) * B0
    Sr = 0.0                                                    # Meridian's stock of charged cells (no money)
    if spar_ar is None:
        spar_ar = (1, ar_antal - 1)
    matt_bygg, bygge, steg, H_uttag = [], None, 0, 0.0
    logg = []
    for d in range(ar_antal * L):
        ar, dag = divmod(d, L)
        s = dag // 14
        akt = akt_y = a["sasong"][s]
        stress = ar == 1
        if stress and s == 3 and ("dubbel" in fall or "belagring" in fall):
            akt *= 2.0
            if "dubbel" in fall:
                akt_y *= 2.0
        v = 1.0 / P
        # --- park: does it pay to run a cycle if the price fall continues as in the last cycle? ---
        park, parkdag = 0.0, False
        if d >= a["cykel"]:
            avk = (1 + m) * P / Ph[d - a["cykel"]] - 1
            if avk < 0:
                park, parkdag = a["parkera"], True
        B_vill = B0 * akt * P ** a["eps"] * (1 - park)
        # --- charging ---
        if politik == "fiat":   # comparison: money that is not fuel (the fuel is bought, the money goes around)
            QM = max(0.0, B_vill - min(capU, QU0 * v ** a["eta"]))
        elif politik == "pris":
            QM = min(capM, QM0 * v ** a["eta"])
        elif politik == "monopol":
            QM = QM0
        else:  # malpris: replace yesterday's fuel and correct toward the money supply needed at P = 1
            vill = max(0.0, B_ig - QU_ig + Hf_ig + 0.15 * (h * Yref - (Cs + Cu + K)))
            QM = min(capM, vill)
        blockad = stress and "blockad" in fall and 14 <= dag < 28
        if blockad and politik != "fiat":
            QM = 0.0
        if politik == "reserv":
            ut = min(Sr, vill - QM)                              # the stock is released when the reactors are not enough
            Sr -= ut
            if a["upptag"]:                                      # a stock above the target is used before new charging
                anv = min(max(0.0, Sr - a["reserv_dagar"] * B0), QM)
                Sr -= anv
            if not blockad:
                Sr += min(capM - QM, a["reserv_dagar"] * B0 - Sr)   # spare capacity fills the stock
            QM += ut
        QU = min(capU, QU0 * v ** a["eta"])
        # --- build-out: one step at a time, decision when the year average of the need reaches 85 % of capacity ---
        if bygg:
            if bygg == "laddat":          # what Meridian wants to charge: fuel, saving and correction against the price
                matt_bygg.append(vill)
            elif bygg == "sparat":        # only fuel and saving, not the correction after a crisis
                matt_bygg.append(max(0.0, B_ig - QU_ig + Hf_ig))
            else:                         # 'bränt': only what is burned
                matt_bygg.append(max(0.0, B_ig - QU_ig))
            if bygge is not None and d >= bygge:
                capM += a["steg"]; steg += 1; bygge = None
            snitt = sum(matt_bygg[-a["bygg_snitt"]:]) / a["bygg_snitt"]
            if bygge is None and len(matt_bygg) >= a["bygg_snitt"] and snitt > a["bygg_vid"] * capM:
                bygge = d + a["byggtid"]
            elif (a["malpase"] and bygge is None and steg > 0 and d % a["bygg_snitt"] == 0
                  and snitt < a["bygg_vid"] * (capM - a["steg"])):
                capM -= a["steg"]; steg -= 1
        Cs += QM
        Cu += QU
        # --- consumption: unsealed is burned first (it cannot be deposited) ---
        # withdrawal from account if the cash is not enough
        brist = max(0.0, B_vill - (Cs + Cu))
        if brist > 0:
            w = min(brist, K, R)
            K -= w; R -= w; Cs += w
        B = min(B_vill, Cs + Cu)
        fran_u = min(Cu, B)
        Cu -= fran_u
        Cs -= B - fran_u
        # --- the ship, once a week ---
        skepp = 0.0
        if dag % 7 == 6:
            V = a["skepp_varde"]
            skepp = max(-a["skepp_sving"] * V, min(a["skepp_sving"] * V, a["skepp_svar"] * (1 - P) * V))
            if stress or ar == 2:
                skepp += a["skepp_netto"] * V
            skepp = max(skepp, -Cs)
            Cs += skepp
        # --- goods ---
        Ypot = (1 + m) * B0 * akt_y
        Y = Ypot * (B / (B0 * akt)) ** (1 / (1 + m)) if B > 0 else 0.0   # the energy's share of the cost: 1/1.3
        # --- hoarding: the players' saving is put in a pile as cells ---
        Hf = 0.0
        if uttag_ar and uttag_ar[0] <= ar <= uttag_ar[1]:
            if ar == uttag_ar[0] and dag == 0:
                H_uttag = H / ((uttag_ar[1] - uttag_ar[0] + 1) * L)
            ut_h = min(H, H_uttag)
            H -= ut_h; Cs += ut_h; Hf = -ut_h
        elif spar and spar_ar[0] <= ar <= spar_ar[1]:
            Hf = min(Cs + Cu, spar * g["spelar"] * P * Y)
            ta_u = min(Cu, Hf * Cu / (Cs + Cu)) if Cs + Cu else 0.0
            Cu -= ta_u; Cs -= Hf - ta_u; H += Hf
        # --- the bank: hold konto_andel of the money on account ---
        kontant = Cs + Cu
        mal = (1 - a["konto_andel"]) * (kontant + K)
        otackt = False
        if kontant < mal:
            w = min(mal - kontant, K, R)
            if w < mal - kontant - 1e-6:
                otackt = True
            K -= w; R -= w; Cs += w
        elif kontant > mal:
            dep = min(kontant - mal, Cs)                         # only sealed can be deposited
            Cs -= dep; K += dep; R += dep
        if R > a["tackning"] * K:                               # Meridian uses deposited cells beyond the backing
            Cs += R - a["tackning"] * K
            R = a["tackning"] * K
        # --- uptake: Meridian takes the surplus of cells into the stock ---
        if politik == "reserv" and a["upptag"]:
            ta = min(Cs, max(0.0, 0.15 * (Cs + Cu + K - h * Yref)))
            Cs -= ta; Sr += ta
        # --- price level ---
        Mc = Cs + Cu + K
        Yref += (Y - Yref) / a["varor_minne"]
        Pstj = Mc / (h * Yref)
        Ph.append(P)
        P += a["prisfart"] * (Pstj - P)
        logg.append(dict(d=d, ar=ar, s=s, P=P, QM=QM, QU=QU, B=B, skepp=skepp, Hf=Hf, Y=Y, Ypot=Ypot,
                         M=Mc, H=H, K=K, R=R, Cs=Cs, Cu=Cu, park=parkdag, otackt=otackt, akt=akt, Sr=Sr,
                         cap=capM, steg=steg))
        B_ig, QU_ig, Hf_ig = B, QU, Hf
    return g, logg


def matt(g, logg, L=56):
    y = [r for r in logg if r["ar"] == 1]
    f = [r for r in logg if r["ar"] == 0]
    Ps = [r["P"] for r in y]
    defl = 0.0
    for i in range(L, 2 * L):
        defl = max(defl, 1 - logg[i]["P"] / logg[i - 7]["P"])
    return dict(
        Pmin=min(Ps), Pmax=max(Ps), Pslut=y[-1]["P"], Pefter=logg[-1]["P"],
        forlust=1 - sum(r["Y"] for r in y) / sum(r["Ypot"] for r in y),
        defl=defl, park=sum(r["park"] for r in y), otackt=sum(r["otackt"] for r in y),
        laddat_s=sum(r["QM"] for r in y), laddat_u=sum(r["QU"] for r in y), bränt=sum(r["B"] for r in y),
        skepp=sum(r["skepp"] for r in y), hog=y[-1]["H"] - f[-1]["H"], M0=f[-1]["M"], M1=y[-1]["M"],
        Mmin=min(r["M"] for r in y), QMmax=max(r["QM"] for r in y) / g["QM0"] if g["QM0"] else 0,
        Rmin=min(r["R"] for r in y), K1=y[-1]["K"], R1=y[-1]["R"],
    )


def bedom(r):
    """Holds: P within 0.85-1.15 all year and no day when it pays to park.
    No: P under 0.70 or over 1.43, a parking day, or P more than 10 % from 1 at the end of the year after.
    Partly: everything in between."""
    if r["park"] > 0 or r["Pmin"] < 0.70 or r["Pmax"] > 1.43 or abs(r["Pefter"] - 1) > 0.10:
        return "No"
    if r["Pmin"] >= 0.85 and r["Pmax"] <= 1.15:
        return "Holds"
    return "Partly"


def pct(x):
    return "0%" if abs(x) < 0.005 else f"{x:.0%}"


def tal(x):
    return f"{x:,.0f}".replace(",", " ")


FALL = (
    ("a) base case: only the seasons", (), "pris", 0.0, {}),
    ("b) autumn double activity", ("dubbel",), "pris", 0.0, {}),
    ("c) siege: double fuel, no goods", ("belagring",), "pris", 0.0, {}),
    ("d) blockade: Meridian still 14 days", ("blockad",), "pris", 0.0, {}),
    ("e) hoarding: a third of the income", (), "pris", 1 / 3, {}),
    ("f) the ship takes out 20 % of the trade", (), "pris", 0.0, {"skepp_netto": -0.2}),
)


def del_a(a):
    rubrik("A. The starting position (P = 1, mean activity)")
    rad("concurrent players", *NS, bredd=14)
    gs = {N: grund(N, a) for N in NS}
    rad("cells burned per day", *[tal(gs[N]["B0"]) for N in NS], bredd=14)
    rad("  charged at Meridian (sealed)", *[tal(gs[N]["QM0"]) for N in NS], bredd=14)
    rad("  charged in player power plants (unsealed)", *[tal(gs[N]["QU0"]) for N in NS], bredd=14)
    rad("Meridian's capacity per day", *[tal(gs[N]["capM"]) for N in NS], bredd=14)
    rad("  utilized", *[pct(gs[N]["QM0"] / gs[N]["capM"]) for N in NS], bredd=14)
    rad("player power plants' capacity", *[tal(gs[N]["capU"]) for N in NS], bredd=14)
    rad("largest charging / consumption", *[f"{(gs[N]['capM'] + gs[N]['capU']) / gs[N]['B0']:.2f}x" for N in NS], bredd=14)
    rad("money supply (cells and accounts)", *[tal(gs[N]["M0"]) for N in NS], bredd=14)
    rad("  lasts this many days of consumption", *[f"{gs[N]['M0'] / gs[N]['B0']:.0f}" for N in NS], bredd=14)
    rad("the ship's largest net flow / day", *[tal(a["skepp_sving"] * a["skepp_varde"] / 7) for N in NS], bredd=14)
    rad("  as a share of consumption", *[pct(a["skepp_sving"] * a["skepp_varde"] / 7 / gs[N]["B0"]) for N in NS], bredd=14)
    rad("players' share of the energy", *[pct(gs[N]["spelar"]) for N in NS], bredd=14)


def del_b(a):
    rubrik("B. One year in the base case, season by season (cells per season; P at the end of the season)")
    for N in NS:
        g, logg = sim(N, a)
        print(f"\nN = {N}")
        rad("season", "activity", "charged seal.", "charged unseal.", "burned", "ship net", "money supply", "P", bredd=13, forsta=10)
        for s in range(4):
            rr = [r for r in logg if r["ar"] == 1 and r["s"] == s]
            rad(SASONG_NAMN[s], f"{rr[0]['akt']:.2f}", tal(sum(r["QM"] for r in rr)), tal(sum(r["QU"] for r in rr)),
                tal(sum(r["B"] for r in rr)), tal(sum(r["skepp"] for r in rr)), tal(rr[-1]["M"]),
                f"{rr[-1]['P']:.3f}", bredd=13, forsta=10)


def kor_fall(a, N, fall, politik, spar, extra):
    q = dict(a, **extra)
    g, logg = sim(N, q, fall, politik, spar)
    return matt(g, logg)


def del_c(a):
    rubrik("C. The strains, year 2 (Meridian charges more when the cell is worth more, with unsealed charging)")
    print("P min/max during the year; P end = the last day; P after = a year later; loss = goods that did not get made;\n"
          "deflation = largest price fall in a week; park = days when running gives a loss; charged max = Meridian's\n"
          "largest daily charging against the starting position.")
    for N in NS:
        print(f"\nN = {N}")
        rad("case", "P min", "P max", "P end", "P after", "loss", "deflation", "park", "charged max", "verdict",
            bredd=10, forsta=40)
        for namn, fall, pol, spar, extra in FALL:
            r = kor_fall(a, N, fall, pol, spar, extra)
            rad(namn, f"{r['Pmin']:.2f}", f"{r['Pmax']:.2f}", f"{r['Pslut']:.2f}", f"{r['Pefter']:.2f}",
                pct(r["forlust"]), pct(r["defl"]), r["park"], f"{r['QMmax']:.2f}x", bedom(r), bredd=10, forsta=40)
    rubrik("C2. Flows during the year that is tested (cells per year)")
    for N in NS:
        print(f"\nN = {N}")
        rad("case", "charged seal.", "charged unseal.", "burned", "ship net", "hoarded", "money start", "money end",
            bredd=13, forsta=40)
        for namn, fall, pol, spar, extra in FALL:
            r = kor_fall(a, N, fall, pol, spar, extra)
            rad(namn, tal(r["laddat_s"]), tal(r["laddat_u"]), tal(r["bränt"]), tal(r["skepp"]), tal(r["hog"]),
                tal(r["M0"]), tal(r["M1"]), bredd=13, forsta=40)


def del_d(a):
    rubrik("D. The anchor: does charging respond when the cell becomes worth more? (P min / P after a year / loss)")
    hog = E["e_skordare"] / (E["iso_per_dag"] * E["cell_per_iso"])
    lag = E["e_skordare"] / E["lag_brutto"]
    print(f"The energy it costs to charge a cell (economy_model.py): high-purity isotopes {hog:.0%}, low-grade fuel\n"
          f"{lag:.0%}, plus work and wear. A sealed cell thus costs a fraction of what it is worth: how much\n"
          "is charged is Meridian's decision, not a cost that anchors.\n"
          "price = charging follows the cell's value up to capacity (the concept's idea);\n"
          "monopoly = Meridian charges the same whatever happens; target price = Meridian charges to hold P = 1;\n"
          f"reserve = target price and a stock of {a['reserv_dagar']} days of consumption, filled with spare capacity;\n"
          "not fuel = comparison where what is burned is replaced the same day: what remains is the goods' own effect.")
    for N in NS:
        print(f"\nN = {N}")
        rad("case", "price", "price w/o unseal.", "monopoly", "monopoly w/o unseal.", "target price", "reserve", "not fuel",
            bredd=16, forsta=30)
        for namn, fall, _, spar, extra in FALL[1:5]:
            ut = []
            for pol, osig in (("pris", 1), ("pris", 0), ("monopol", 1), ("monopol", 0), ("malpris", 1),
                              ("reserv", 1), ("fiat", 1)):
                r = kor_fall(a, N, fall, pol, spar, dict(extra, osig_skala=osig))
                ut.append(f"{r['Pmin']:.2f}/{r['Pefter']:.2f}/{pct(r['forlust'])}")
            rad(namn[:30], *ut, bredd=16, forsta=30)


def del_e(a):
    rubrik("E. The account credits: the vault during the blockade (N = 5 000 and 50)")
    print("backing = cells in Meridian's vault per account credit. Days without backing = days when someone who wants to take out\n"
          "cells does not get them.")
    rad("backing", "N", "credits end", "cells in vault", "vault min", "days unbacked", "P min", bredd=16, forsta=12)
    for t in (1.0, 0.5, 0.2):
        for N in NS:
            q = dict(a, tackning=t)
            g, logg = sim(N, q, ("blockad",))
            r = matt(g, logg)
            rad(f"{t:.1f}", N, tal(r["K1"]), tal(r["R1"]), tal(r["Rmin"]), r["otackt"], f"{r['Pmin']:.2f}",
                bredd=16, forsta=12)


def del_f(a):
    rubrik("F. Does a player park their gear? The threshold against the largest price fall in a cycle")
    m = a["pasl"]
    print(f"Running pays as long as prices fall less than the markup per cycle: {m:.0%} in {a['cykel']} days,\n"
          f"that is, a price fall of {m / (1 + m):.0%} in a week. Largest weekly fall in the cases above:")
    rad("case", *[f"N = {N}" for N in NS], bredd=12, forsta=40)
    for namn, fall, pol, spar, extra in FALL:
        rad(namn, *[pct(kor_fall(a, N, fall, pol, spar, extra)["defl"]) for N in NS], bredd=12, forsta=40)
    for pol in ("monopol",):
        for namn, fall, _, spar, extra in FALL[1:5]:
            rad(namn[:30] + ", monopoly", *[pct(kor_fall(a, N, fall, pol, spar, dict(extra, osig_skala=0))["defl"])
                                            for N in NS], bredd=12, forsta=40)
    print("(the rows with monopoly are without unsealed charging)")


VARIERA = (
    ("kassa_dagar", "money held, days of turnover"),
    ("eps", "what is burned responds to the value"),
    ("eta", "charging responds to the value"),
    ("marginal", "Meridian's margin over the mean need"),
    ("hog_kap", "Meridian's capacity in a new world"),
    ("osig_skala", "player power plants' capacity"),
    ("pasl", "markup (profit per cycle)"),
    ("skepp_varde", "the ship's trade"),
    ("prisfart", "how fast prices move"),
    ("nat_andel", "share of energy via the power grid"),
    ("konto_andel", "share of money on account"),
    ("cykel", "days per cycle"),
    ("sasong", "the seasons' swing"),
    ("e_spel", "energy per hour played (economy model)"),
)
KOLL = (("50 double", 50, ("dubbel",), 0.0, "pris"), ("50 blockade", 50, ("blockad",), 0.0, "pris"),
        ("5000 double", 5000, ("dubbel",), 0.0, "pris"), ("5000 siege", 5000, ("belagring",), 0.0, "pris"),
        ("5000 blockade", 5000, ("blockad",), 0.0, "pris"), ("5000 hoard.", 5000, (), 1 / 3, "pris"),
        ("5000 d. reserve", 5000, ("dubbel",), 0.0, "reserv"), ("5000 b. reserve", 5000, ("blockad",), 0.0, "reserv"))


def del_g(a):
    rubrik("G. Sensitivity: each assumption halved and doubled (P min during the year and the verdict: H/P/N)")
    print("H = Holds, P = Partly, N = No (the rule in bedom()). 'reserve' is the proposal with a stock of charged cells.")
    rad("assumption", "factor", *[k[0] for k in KOLL], bredd=15, forsta=36)

    def en(q, e):
        ut = []
        for _, N, fall, spar, pol in KOLL:
            g, logg = sim(N, q, fall, pol, spar, e)
            r = matt(g, logg)
            ut.append(f"{r['Pmin']:.2f} {bedom(r)[0]}")
        return ut

    rad("base values", "1", *en(a, E), bredd=15, forsta=36)
    for k, namn in VARIERA:
        for f in (0.5, 2.0):
            q, e = dict(a), dict(E)
            if k == "sasong":
                q[k] = tuple(1 + (x - 1) * f for x in a[k])
            elif k == "e_spel":
                e[k] = E[k] * f
            elif k == "osig_skala":
                q[k] = a[k] * f
            elif k == "cykel":
                q[k] = max(1, round(a[k] * f))
            elif k in ("konto_andel",):
                q[k] = min(0.9, a[k] * f)
            else:
                q[k] = a[k] * f
            rad(namn, f"x{f:g}", *en(q, e), bredd=15, forsta=36)


# ---------------------------------------------------------------------------------------------
# H. Recount after the owner's decisions: price rule, stock, full backing, and build-out that counts the charging
# ---------------------------------------------------------------------------------------------
AR_H, SPAR_AR = 10, (1, 4)      # year 0 to get in step, saving years 1-4, years 5-9 after


def sparkorning(N, q, spar, bygg, uttag=None):
    g, logg = sim(N, q, (), "reserv", spar, ar_antal=AR_H, bygg=bygg, spar_ar=SPAR_AR, uttag_ar=uttag)
    L = q["ar"]
    rr = [r for r in logg if r["ar"] >= 1]
    sist = [r for r in logg if r["ar"] == AR_H - 1]
    return dict(
        bana=[sum(r["P"] for r in logg if r["ar"] == y) / L for y in range(AR_H)],
        Pmin=min(r["P"] for r in rr), Pmax=max(r["P"] for r in rr), under=sum(r["P"] < 0.95 for r in rr),
        stegmax=max(r["steg"] for r in logg), steg=logg[-1]["steg"],
        nyttj=sum(r["QM"] for r in sist) / sum(r["cap"] for r in sist),
        lager=min(r["Sr"] for r in rr) / (q["reserv_dagar"] * g["B0"]), park=sum(r["park"] for r in rr))


def del_h(a):
    rubrik("H. Recount after the owner's decisions: the build-out also counts what is charged to money")
    print("All four rules: Meridian charges to hold P = 1, a stock of 10 days of consumption, full backing\n"
          "of account credits, and a new reactor step (50 000 cells/day, 21 days, one at a time) when the year average of what\n"
          "Meridian wants to charge reaches 85 % of capacity. 'bränt' (burned) = the old rule, which counts only what is burned.\n"
          f"Year 0 gets in step, the players save in years {SPAR_AR[0]}-{SPAR_AR[1]} and then stop. The pile stays.")
    print("\nH1. The path of the price level: average P per year")
    rad("N, rule, saving ratio", *[f"year {y}" for y in range(AR_H)], "P min", "days<0.95", "steps", bredd=10, forsta=24)
    for N in NS:
        for bygg in ("bränt", "laddat"):
            for spar in (1 / 6, 1 / 3, 1 / 2):
                r = sparkorning(N, a, spar, bygg)
                rad(f"{N} {bygg} {spar:.2f}", *[f"{x:.2f}" for x in r["bana"]], f"{r['Pmin']:.2f}", r["under"],
                    r["stegmax"], bredd=10, forsta=24)
    print("\nH2. The build time, N = 5 000, new rule: P min / days under 0.95 / the stock's lowest (share of the target)")
    rad("build time", "save 1/6", "save 1/3", "save 1/2", bredd=20, forsta=12)
    for bt in (21, 42, 60):
        ut = []
        for spar in (1 / 6, 1 / 3, 1 / 2):
            r = sparkorning(5000, dict(a, byggtid=bt), spar, "laddat")
            ut.append(f"{r['Pmin']:.2f} / {r['under']} / {pct(r['lager'])}")
        rad(f"{bt} days", *ut, bredd=20, forsta=12)
    print("\nH3. Does the rule overbuild? N = 5 000. Steps built, steps left in year 9, capacity used in year 9 (before the saving: 85 %),\n"
          "and P max when the pile is taken out again during year 5. Alternatives: mothballing puts a step that is not needed in mothballs;\n"
          "uptake lets Meridian take the surplus of cells into the stock when prices rise. ('sparat', in H4, gives\n"
          "the same numbers here as the new rule.)")
    rad("variant", "saving ratio", "steps", "steps left", "used year 9", "P max, withdrawal", "P min", bredd=13, forsta=30)
    for namn, bygg, extra in (("new rule", "laddat", {}),
                              ("new rule + mothballing", "laddat", {"malpase": True}),
                              ("new rule + uptake", "laddat", {"upptag": True}),
                              ("new rule + mothballing + uptake", "laddat", {"malpase": True, "upptag": True})):
        for spar in (1 / 6, 1 / 3, 1 / 2):
            q = dict(a, **extra)
            r = sparkorning(5000, q, spar, bygg)
            ru = sparkorning(5000, q, spar, bygg, uttag=(5, 5))
            rad(namn, f"{spar:.2f}", r["stegmax"], r["steg"], pct(r["nyttj"]), f"{ru['Pmax']:.2f}", f"{r['Pmin']:.2f}",
                bredd=13, forsta=30)
    print("\nH4. Did nothing get worse? Ordinary year, siege, blockade and double harvest with the three decisions (fixed capacity)\n"
          "and with all four. P min / P max / P after a year / parking days / steps built / capacity used in year 5.\n"
          "'sparat' = all four, but the build-out measures fuel and saving without the correction after a crisis.")
    rad("case", "N", "three decisions", "all four", "all four, 'sparat'", "verdict", bredd=26, forsta=22)
    for N in NS:
        for namn, fall in (("ordinary year", ()), ("siege", ("belagring",)), ("blockade", ("blockad",)),
                           ("double harvest (intended)", ("dubbel",))):
            ut, uts = [], []
            for bygg in (None, "laddat", "sparat"):
                g, logg = sim(N, a, fall, "reserv", 0.0, ar_antal=6, bygg=bygg)
                r = matt(g, logg)
                s5 = [x for x in logg if x["ar"] == 5]
                ut.append(f"{r['Pmin']:.2f}/{r['Pmax']:.2f}/{r['Pefter']:.2f}/{r['park']}/{logg[-1]['steg']}/"
                          f"{pct(sum(x['QM'] for x in s5) / sum(x['cap'] for x in s5))}")
                uts.append(bedom(r))
            rad(namn, N, *ut, " / ".join(u[0] for u in uts), bredd=26, forsta=22)


if __name__ == "__main__":
    del_a(A)
    del_b(A)
    del_c(A)
    del_d(A)
    del_e(A)
    del_f(A)
    del_g(A)
    del_h(A)
    print("\ndone")
