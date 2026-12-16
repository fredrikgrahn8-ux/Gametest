#!/usr/bin/env python3
"""Economy and scale model for the game concept (docs/game-concept.md, section 15: items 2, 3, 8, 11, 12).

Run with:  python3 docs/model/economy_model.py
Writes seven tables (A-G) and ends with the line "done".

All numbers in P are assumptions, not measurements. The model looks for structural faults (deadlocks,
runaway growth, quantities that do not scale), not balance values. The sensitivity analysis (A3) shows which
conclusions survive when an assumption is halved or doubled.

Unit for money and energy: cells (1 cell = 1 charged kWh cell). N = concurrent players at peak.
"""
import math

P = dict(
    # --- population ---
    konton_per_samtidig=6,      # active accounts per concurrent player at peak
    timmar_per_samtidig=9,      # hours played per day per concurrent player at peak
    npc_prosp=300, npc_skordare_per=2, npc_akare=200, npc_ovriga=100,
    andel_agare=0.4,            # share of accounts that own harvesters
    skordare_per_agare=2.5,     # the cap is 2-3
    skotselgrad=0.7,            # share of owned harvesters that are kept running
    # --- energy (cells/day) ---
    e_spel=12,                  # use per hour played (driving, tools, combat)
    e_skordare=20,              # per harvester in operation
    e_frakt_per_ton=0.2,
    e_del=10,                   # making one "part" (all manufactured gear is counted in parts)
    e_stad_bas=30000,           # the megacity's own base operation (patrols, industry, wages that are consumed)
    e_npc_ovrig=40,             # per other NPC actor
    grundlast=20000,            # geothermal and reactor reserve: needs parts but no fuel
    hog_platser=150,            # harvester sites on high-purity isotopes (the mountains)
    iso_per_dag=10, cell_per_iso=100, reaktor_tak_iso=2000,
    lag_brutto=60,              # cells/day from a harvester on low-grade fuel (player power plant)
    lag_tathet=0.5,             # sites for low-grade fuel per km2
    # --- material (tons/day) ---
    ton_per_skordare=20, ton_per_del=5,
    slit_spel=0.02,             # parts per hour played
    slit_skordare=0.03,         # parts per harvester per day
    stad_bas_ton=2000, stad_bas_delar=100,
    bygg_ton_per_konto=0.3,     # building and maintenance of player builds
    skepp_ton_vecka=5000,       # the shuttle day's hold for bulk
    # --- world ---
    fart=70, restid_min=12.5, radie=25,
    andel_stad=0.3, andel_led=0.3, andel_vild=0.4, npc_pa_led=0.5,
)

NS = (0, 50, 500, 1500, 5000)


def rad(*celler, bredd=13):
    print("".join(str(c).rjust(bredd) if i else str(c).ljust(34) for i, c in enumerate(celler)))


def rubrik(t):
    print("\n" + "=" * 100 + "\n" + t + "\n" + "=" * 100)


def skordare_tillgangliga(N, p):
    spelare = N * p["konton_per_samtidig"] * p["andel_agare"] * p["skordare_per_agare"] * p["skotselgrad"]
    return spelare, p["npc_prosp"] * p["npc_skordare_per"]


def yta(p):
    return math.pi * p["radie"] ** 2


# ---------------------------------------------------------------------------------------------
# A. Static daily budget: what the world consumes and how many harvesters are needed to cover it
# ---------------------------------------------------------------------------------------------
def budget(N, p):
    Hs, Hn = skordare_tillgangliga(N, p)
    tim = N * p["timmar_per_samtidig"]
    konton = N * p["konton_per_samtidig"]
    netto_hog = p["iso_per_dag"] * p["cell_per_iso"] - p["e_skordare"]
    netto_lag = p["lag_brutto"] - p["e_skordare"]
    hog_tak = min(p["hog_platser"], p["reaktor_tak_iso"] / p["iso_per_dag"])
    H = 0.0
    for _ in range(60):  # the harvesters' own wear depends on how many run: iterate to a fixed point
        delar = tim * p["slit_spel"] + p["stad_bas_delar"] + p["slit_skordare"] * H
        malm = (p["ton_per_del"] * delar + p["stad_bas_ton"] + p["bygg_ton_per_konto"] * konton
                + p["skepp_ton_vecka"] / 7)
        H_malm = malm / p["ton_per_skordare"]
        behov = (tim * p["e_spel"] + p["e_stad_bas"] + p["npc_ovriga"] * p["e_npc_ovrig"]
                 + p["e_del"] * delar + p["e_frakt_per_ton"] * malm + p["e_skordare"] * H_malm)
        rest = max(0.0, behov - p["grundlast"])
        H_hog = min(hog_tak, rest / netto_hog)
        rest -= H_hog * netto_hog
        H_lag = rest / netto_lag
        H = H_malm + H_hog + H_lag
    meridian = min(p["grundlast"], behov) + H_hog * p["iso_per_dag"] * p["cell_per_iso"]
    osig = H_lag * p["lag_brutto"]
    return dict(
        Hs=Hs, Hn=Hn, H=H, H_malm=H_malm, H_hog=H_hog, H_lag=H_lag, malm=malm, delar=delar,
        energi=meridian + osig, meridian=meridian, osig=osig,
        spel_energi=tim * p["e_spel"], stad_energi=p["e_stad_bas"],
        utnyttjande=H / (Hs + Hn),
        npc_i_arbete=max(0.0, min(Hn, H - Hs)) / Hn,
        lag_platser=p["lag_tathet"] * yta(p),
    )


def brytpunkt(p):
    """The smallest N where the megacity's own energy (base load + high-purity isotopes) no longer suffices."""
    lo, hi = 0.0, 50000.0
    if budget(hi, p)["H_lag"] <= 1e-6:
        return float("inf")
    for _ in range(40):
        mid = (lo + hi) / 2
        if budget(mid, p)["H_lag"] > 1e-6:      # 1e-6: floating-point remainders do not count as demand
            hi = mid
        else:
            lo = mid
    return hi


def del_a(p):
    rubrik("A1. Daily budget: energy (cells/day) and harvesters required")
    rad("concurrent players", *NS)
    b = {N: budget(N, p) for N in NS}
    rad("total energy demand", *[f"{b[N]['energi']:,.0f}" for N in NS])
    rad("  of which play", *[f"{b[N]['spel_energi'] / b[N]['energi']:.0%}" for N in NS])
    rad("  of which megacity baseline", *[f"{b[N]['stad_energi'] / b[N]['energi']:.0%}" for N in NS])
    rad("met by Meridian (sealed)", *[f"{b[N]['meridian'] / b[N]['energi']:.0%}" for N in NS])
    rad("met by player plants (unsealed)", *[f"{b[N]['osig'] / b[N]['energi']:.0%}" for N in NS])
    rad("harvesters: on ore", *[f"{b[N]['H_malm']:,.0f}" for N in NS])
    rad("harvesters: high-purity isotopes", *[f"{b[N]['H_hog']:,.0f}" for N in NS])
    rad("harvesters: low-grade fuel", *[f"{b[N]['H_lag']:,.0f}" for N in NS])
    rad("harvesters that exist: players", *[f"{b[N]['Hs']:,.0f}" for N in NS])
    rad("harvesters that exist: NPC", *[f"{b[N]['Hn']:,.0f}" for N in NS])
    rad("share of all harvesters needed", *[f"{b[N]['utnyttjande']:.0%}" for N in NS])
    rad("NPC harvesters (players first)", *[f"{b[N]['npc_i_arbete']:.0%}" for N in NS])
    rad("low-fuel sites, radius 25 km", *[f"{b[N]['lag_platser']:,.0f}" for N in NS])
    print(f"\nBreak point: the megacity's own energy lasts up to N = {brytpunkt(p):,.0f} concurrent players.")

    rubrik("A2. Daily budget: ore (tons/day), faucet against drain")
    rad("concurrent players", *NS)
    rad("ore demand (all drains)", *[f"{b[N]['malm']:,.0f}" for N in NS])
    kap = {N: (b[N]["Hs"] + b[N]["Hn"] - b[N]["H_hog"] - b[N]["H_lag"]) * p["ton_per_skordare"] for N in NS}
    rad("capacity (non-energy harvesters)", *[f"{kap[N]:,.0f}" for N in NS])
    rad("capacity / demand", *[f"{kap[N] / b[N]['malm']:.1f}x" for N in NS])
    sk_tim = (p["konton_per_samtidig"] * p["andel_agare"] * p["skordare_per_agare"] * p["skotselgrad"] * 24
              / p["timmar_per_samtidig"])
    print(f"\nHarvester hours per hour played (independent of N): {sk_tim:.1f}")

    rubrik("A3. Sensitivity: each assumption halved and doubled")
    print("(break point = N where the megacity's energy runs out; ore = capacity/demand at N=500)")
    rad("assumption", "break pt x0.5", "break pt x2", "ore x0.5", "ore x2", bredd=16)
    for k in ("e_spel", "grundlast", "hog_platser", "lag_brutto", "ton_per_skordare", "slit_spel",
              "bygg_ton_per_konto", "andel_agare", "e_stad_bas", "stad_bas_ton"):
        ut = []
        for f in (0.5, 2.0):
            q = dict(p)
            q[k] = p[k] * f
            bb = budget(500, q)
            kk = (bb["Hs"] + bb["Hn"] - bb["H_hog"] - bb["H_lag"]) * q["ton_per_skordare"] / bb["malm"]
            ut.append((brytpunkt(q), kk))
        rad(k, f"{ut[0][0]:,.0f}", f"{ut[1][0]:,.0f}", f"{ut[0][1]:.1f}x", f"{ut[1][1]:.1f}x", bredd=16)


# ---------------------------------------------------------------------------------------------
# B. The size of the world: density on routes and in the wilderness
# ---------------------------------------------------------------------------------------------
def del_b(p):
    rubrik("B. The size and density of the world")
    d = p["fart"] * p["restid_min"] / 60
    leder = 3 * d + 3 * d * math.sqrt(3)
    print(f"Megacity to hub town: {d:.1f} km ({p['restid_min']} min at {p['fart']} km/h). "
          f"Main routes (three spokes and a ring): {leder:.0f} km.")
    npc_led = p["npc_akare"] * p["npc_pa_led"]
    rad("concurrent players", *NS)
    moten = []
    for N in NS:
        tat = (N * p["andel_led"] + npc_led) / leder / 2
        moten.append(60 / (tat * 2 * p["fart"]) if tat else float("inf"))
    rad("meeting on main route every (min)", *[f"{m:.2f}" for m in moten])
    rad("vehicles per km of main route", *[f"{(N * p['andel_led'] + npc_led) / leder:.1f}" for N in NS])
    for R in (25, 50, 80):
        q = dict(p, radie=R)
        A = yta(q)
        print(f"\nWilderness of radius {R} km ({A:,.0f} km2, {R / p['fart'] * 60:.0f} min from the megacity to the edge):")
        rad("  distance to nearest player (km)",
            *[f"{0.5 / math.sqrt(N * p['andel_vild'] / A):.1f}" if N else "-" for N in NS])
        rad("  harvesters that exist per km2",
            *[f"{sum(skordare_tillgangliga(N, q)) / A:.2f}" for N in NS])
        rad("  low-fuel sites needed/available",
            *[f"{budget(N, q)['H_lag'] / (q['lag_tathet'] * A):.0%}" for N in NS])


# ---------------------------------------------------------------------------------------------
# C. The megacity's treasury: is there a spiral it cannot leave?
# ---------------------------------------------------------------------------------------------
def stadskassa(grundlast, konkurs_kapital, dagar=500):
    """The megacity buys ore, manufactures, sells, takes customs and fees and has fixed costs.
    Day 100-130: a blockade halves the deliveries and the treasury is emptied. Does trade come back?"""
    FAST = 30000.0                       # fixed costs (base operation)
    HYROR = 3000.0
    AVGIFT = 22000.0 if grundlast == 0 else 12000.0   # trade-dependent income at normal volume
    D, P_REF, C0, MARG, TULL = 4000.0, 3.0, 1.0, 0.6, 0.15
    T, V, mal = 300000.0, D, 300000.0
    serie, konkurser = [], 0
    for dag in range(dagar):
        blockad = 100 <= dag < 130
        if dag == 100:
            T = 0.0
        pris = min(P_REF * 1.5, max(0.0, T) / (10 * D))          # the city bids what the treasury can bear
        vill = D * max(0.0, min(1.2, (pris - C0) / (P_REF - C0)))  # suppliers run if it pays
        if blockad:
            vill *= 0.5
        V += 0.15 * (vill - V)
        intakt = (MARG + TULL) * pris * V + AVGIFT * V / D + HYROR + grundlast
        T += intakt - FAST
        if T > mal:
            T -= 0.05 * (T - mal)                                  # a surplus becomes contracts and bounties
        if T < 0:
            T = 0.0
            if konkurs_kapital and not blockad:
                T = konkurs_kapital                                # change of power: a new owner adds capital
                konkurser += 1
        serie.append((T, V / D))
    aterh = next((d for d in range(130, dagar) if serie[d][1] > 0.9), None)
    return serie, aterh, konkurser


def del_c():
    rubrik("C. The megacity's treasury after a blockade (day 100-130: deliveries halved, treasury emptied)")
    rad("case", "trade day 200", "trade day 499", "treasury d. 499", "back >90 % day", "bankruptcies", bredd=16)
    for namn, gl, kap in (("a) all income depends on trade", 0, 0),
                          ("b) a + change of power, new capital", 0, 250000),
                          ("c) base load 20,000 (below fixed)", 20000, 0),
                          ("d) c + change of power", 20000, 250000),
                          ("e) base load = fixed costs", 30000, 0)):
        s, a, k = stadskassa(gl, kap)
        rad(namn, f"{s[200][1]:.0%}", f"{s[499][1]:.0%}", f"{s[499][0]:,.0f}", a if a else "never", k, bredd=16)


# ---------------------------------------------------------------------------------------------
# D. Outlaw Crews: does the pressure outgrow the economy without taking over?
# ---------------------------------------------------------------------------------------------
def fredlosa(N, patrull_fast, patrull_andel, svar, gomda=False, dagar=728):
    V = 30000.0 + 200.0 * N            # value of goods in motion (cells/day)
    X, LMAX, C, U = 0.35, 0.5, 0.5, 0.03   # exposed share, largest loss, loot->capital, capital's consumption
    TULL, BETA, LON, KAPPA = 0.15, 0.5, 15.0, 25.0
    jagare = 0.45 * N + 800.0          # hunter hours per day that exist (players + NPC mercenaries)
    K, obs, Lsn = 30000.0, 0.0, 0.0
    logg = []
    for dag in range(dagar):
        sasong = 1.3 if (dag % 56) // 14 == 2 else 1.0        # summer haze: more smuggling, worse visibility
        x = X * sasong
        eskort = 0.0
        if svar:
            x *= 1 - min(0.6, 3 * obs)                          # risk memory: traffic moves to a protected route
            eskort = 0.3 * V * x * min(1.0, obs / 0.10)         # haulers buy escort when the losses are noticed
        P = patrull_fast + patrull_andel * TULL * V * (1 - x)   # patrols: fixed budget and/or share of the customs
        S = U * K
        L = LMAX * S / (S + P + eskort) * V * x
        Lsn += (L - Lsn) / 7
        jakt = 0.0
        if svar:
            pott = BETA * Lsn                                   # bounties follow the losses
            latt = K / (K + 2 * V) if gomda else 1.0             # few outlaws in a big world are hard to find
            jakt = min(K, KAPPA * latt * jagare * min(1.0, pott / (LON * jagare)))
        K = max(50.0, K + C * L - U * K - jakt)                 # 50: a handful of outlaws always remain
        obs += (L / V - obs) / 7
        logg.append((L / V, S / max(P, 1.0)))
    sist = logg[-112:]
    return (sum(a for a, _ in sist) / 112, max(a for a, _ in sist), max(b for _, b in logg),
            sum(1 for _, b in logg if b > 3) / len(logg))


def del_d():
    rubrik("D. Outlaw Crews: loss as a share of all trade (mean and peak, last two year cycles)")
    print("response = risk memory, escort and bounties. 'easy hunt' = a hunter hour yields the same however few\n"
          "the outlaws are. 'hidden' = few outlaws in a big world are hard to find.")
    for namn, pf, pa, sv, go in (("1) fixed patrol budget, no response", 20000, 0.0, False, False),
                                 ("2) fixed patrol budget, response, easy hunt", 20000, 0.0, True, False),
                                 ("3) fixed patrol budget, response, hidden", 20000, 0.0, True, True),
                                 ("4) patrols = half the customs, no response", 0, 0.5, False, False),
                                 ("5) patrols = half the customs, resp., easy", 0, 0.5, True, False),
                                 ("6) patrols = half the customs, resp., hidden", 0, 0.5, True, True)):
        print(namn)
        rad("  concurrent players", *NS)
        r = [fredlosa(N, pf, pa, sv, go) for N in NS]
        rad("  loss, mean", *[f"{a:.1%}" for a, _, _, _ in r])
        rad("  loss, peak", *[f"{b:.1%}" for _, b, _, _ in r])
        rad("  strength/patrol at most", *[f"{c:.1f}" for _, _, c, _ in r])
        rad("  share of time strong enough for a node", *[f"{d:.0%}" for _, _, _, d in r])


# ---------------------------------------------------------------------------------------------
# E. The Works and the nest: does a threat with a heart survive its first month?
# ---------------------------------------------------------------------------------------------
def hot(N, K, g, timmar_per_spelad, efterfragan_per_spelad, pristak, antal=1, dagar=728):
    """Schaefer model: a stock D (drones, animals) grows logistically toward K and is hunted.
    The hunt is steered by what the prey is worth: the price rises when demand exceeds the catch, up to
    a cap (what the shuttle day sells the same good for). Catch per hour falls as the stock thins."""
    tim = N * 9
    Q, REF = 0.25, 1.0
    D = 0.5 * K * antal
    Ktot = K * antal
    blottat = None
    for dag in range(dagar):
        ef = tim * efterfragan_per_spelad
        anstr_max = tim * timmar_per_spelad
        fangst_per_tim = Q * D / Ktot
        anstr = anstr_max
        for _ in range(20):                                    # find the effort at which the hunt just pays
            fangst = min(D, anstr * fangst_per_tim)
            pris = min(pristak, REF * (ef / fangst if fangst > 0 else pristak))
            lon = pris * fangst_per_tim / (REF * Q * 0.25)     # profitable if as good as at a quarter-full stock
            anstr = min(anstr_max, max(0.0, anstr * min(2.0, lon)))
        fangst = min(D, anstr * fangst_per_tim)
        D = max(0.0, D + g * D * (1 - D / Ktot) - fangst)
        if blottat is None and D < 0.1 * Ktot:
            blottat = dag
    return D / Ktot, blottat


def del_e():
    rubrik("E. Threat with a heart: stock after two years (share of full) and day the heart lies exposed (<10 %)")
    print("Each stock starts half full. Limit = the number of players where demand for the prey exceeds what\n"
          "the stock can regrow at most (g*K/4 per day).")
    fall = (("The Works: 1, 400 drones", 400, 0.04, 0.03, 0.002, 3.0, 1),
            ("The Works: price cap x10 (no import)", 400, 0.04, 0.03, 0.002, 30.0, 1),
            ("Nests: 6 of 300 animals", 300, 0.05, 0.04, 0.004, 3.0, 6),
            ("Nests: 60 (world of radius 80 km)", 300, 0.05, 0.04, 0.004, 3.0, 60))
    rad("concurrent players", *NS[1:])
    for namn, K, g, t, ef, tak, n in fall:
        r = [hot(N, K, g, t, ef, tak, n) for N in NS[1:]]
        rad(namn, *[f"{a:.0%}" for a, _ in r])
        rad("  heart exposed day", *[b if b is not None else "never" for _, b in r])
        print(f"  limit: N = {g * K * n / 4 / (9 * ef):,.0f}")


# ---------------------------------------------------------------------------------------------
# F. Two worlds: does trade even out the prices, and is the poorer world drained?
# ---------------------------------------------------------------------------------------------
def tva_varldar(sA, sB, lastrum, veckor=1040):
    """Two goods (ore, components). Supply s*p, demand share*turnover*money/p in each world.
    The ship moves goods each week from the cheaper world to the dearer until the price difference
    equals the freight cost, or the hold is full. Payment goes the other way."""
    M = {"A": 1e6, "B": 1e6}
    s = {"A": sA, "B": sB}
    q = [0.0, 0.0]                      # net import to A of good 0 and 1 (tons/week)
    OMS, ANDEL = 0.1, 0.5

    def pris(w, g, imp):
        d = ANDEL * OMS * M[w]
        return (-imp + math.sqrt(imp * imp + 4 * s[w][g] * d)) / (2 * s[w][g])

    aut = [(pris("A", g, 0), pris("B", g, 0)) for g in (0, 1)]
    frakt = [0.1 * (a + b) / 2 for a, b in aut]
    for _ in range(veckor):
        flode = 0.0
        for g in (0, 1):
            pa, pb = pris("A", g, q[g]), pris("B", g, -q[g])
            gap = pa - pb
            steg = 0.0
            if abs(gap) > frakt[g]:
                steg = 0.05 * lastrum * (1 if gap > 0 else -1)
            elif abs(q[g]) > 0:
                steg = -0.05 * lastrum * (1 if q[g] > 0 else -1) * (1 - abs(gap) / frakt[g])
            q[g] = max(-lastrum, min(lastrum, q[g] + steg))
            flode += q[g] * (pa + pb) / 2            # A pays B for its net import
        flode = max(-0.02 * M["B"], min(0.02 * M["A"], flode))
        M["A"] -= flode
        M["B"] += flode
    slut = [(pris("A", g, q[g]), pris("B", g, -q[g])) for g in (0, 1)]
    return aut, slut, frakt, q, M


def del_f():
    rubrik("F. Two worlds: prices before and after trade, and where the money ends up (after twenty years, in equilibrium)")
    fall = (("1) A rich in ore, B in components", {"A": (4.0, 0.5), "B": (1.0, 2.0)}, 400),
            ("2) same, small hold", {"A": (4.0, 0.5), "B": (1.0, 2.0)}, 40),
            ("3) B richer in both goods", {"A": (1.0, 0.5), "B": (4.0, 2.0)}, 400),
            ("4) B richer, but mostly in components", {"A": (2.0, 0.3), "B": (4.0, 2.0)}, 400))
    for namn, s, last in fall:
        aut, slut, frakt, q, M = tva_varldar(s["A"], s["B"], last)
        print(namn)
        for g, vara in enumerate(("ore", "components")):
            print(f"   {vara:12s} price gap without trade {abs(aut[g][0] - aut[g][1]) / min(aut[g]):5.0%}"
                  f"   with trade {abs(slut[g][0] - slut[g][1]) / min(slut[g]):5.0%}"
                  f"   freight cost {frakt[g] / min(slut[g]):4.0%}   import to A {q[g]:7.0f} t/w")
        print(f"   money: A {M['A'] / 1e6:.2f} M, B {M['B'] / 1e6:.2f} M")


# ---------------------------------------------------------------------------------------------
# G. Saving: do Meridian's revenues suffice when players pile up money?
# ---------------------------------------------------------------------------------------------
def del_g(p):
    rubrik("G. Saving: money piled up must be created as energy that is never consumed")
    print("If players save a share of what they earn, as many cells must be charged without being consumed,\n"
          "or someone else's treasury is emptied. The table shows how many more harvesters on energy this\n"
          "takes and what running fee on wealth (rent, license, lease) keeps the piles still.")
    rad("concurrent players", *NS[1:])
    for spar in (0.1, 0.3):
        extra, brytp = [], []
        for N in NS[1:]:
            b = budget(N, p)
            inkomst = b["spel_energi"] * 1.3            # the players' turnover: the energy they burn plus a markup
            extra.append(spar * inkomst / b["energi"])
        q = dict(p, e_spel=p["e_spel"] * (1 + 1.3 * spar))   # the saving counted as extra energy demand
        rad(f"savings rate {spar:.0%}: more energy must be charged", *[f"+{e:.0%}" for e in extra])
        print(f"  the break point for the megacity's energy moves from {brytpunkt(p):,.0f} to {brytpunkt(q):,.0f}")
    print("A pile of two months' income stands still at a running fee of savings rate/60 per day:\n"
          "0.17 % per day at 10 % saving, 0.5 % at 30 %.")


if __name__ == "__main__":
    del_a(P)
    del_b(P)
    del_c()
    del_d()
    del_e()
    del_f()
    del_g(P)
    print("\ndone")
