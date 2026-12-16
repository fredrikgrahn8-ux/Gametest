#!/usr/bin/env python3
"""The size of the planet on paper (game-concept.md 17.6, risk 10 in 18.1, item 8 in section 15).

Run with:  python3 docs/model/planet_model.py > docs/model/output-planet.txt   (last line "done")

A. Geometry and travel times: megacity and three hub towns in a square, how deep does the wilderness get?
B. Area budget: what do towns, corridors, ruins, minor factions and the players' settlements take?
C. The routes: vehicles per km of main route and meetings. The routes depend on the minutes, not on the map.
D. The wilderness: density, meetings within signature distance and places where no one else has built.
E. Which side is needed at 50, 500, 1,500 and 5,000, if the hub towns grow more numerous with the players (4.5)?

All numbers are assumptions. K = the concept says so, E = the economy model (read from there), A = my assumption.
No randomness: areas are counted on a grid, meetings with expected values.
"""
import functools
import math

from economy_model import P as E

# --- the concept (K) ---
CRAWLER = 60            # km/h, loaded crawler (17.6)
RESTID = (10, 12.5, 15) # minutes megacity to hub town (4, 14.2); 12.5 is the middle
CELL = 2.0              # km, largest cell (16.3)
BYGG_SYNS = 1.0         # km, what is built is sent to everyone within 1 km (16.4)
T3D_MAX = 65.5          # km, Terrain3D's largest world at 1 m between corners (docs/research)
NS = (50, 500, 1500, 5000)

# --- my assumptions (A) ---
TERRANG = 30            # km/h, vehicle off route
OBEBYGGBAR = 0.15       # share of water and steep ground
NARA = 15.0             # km: within a quarter hour by crawler from a town = near zone; beyond = far wilderness
GRADIENT = 0.25         # density in far wilderness against near zone ("the farther out, the more free land", 4.5)
SALLSKAP = 2            # players per party in the wilderness
NPC_VILD = 100          # NPC parties out in the wilderness at once
I_RORELSE = 0.5         # share of parties that are moving
SIG = {"tyst": 0.5, "fordon": 2.0, "högljudd": 4.0}   # km, distance at which two parties notice each other
MEGA_R, MEGA_SPARR = 2.5, 2.0          # km, built-up radius and closed land around
NAV_R = 4.0             # km, hub town with charter land
KORRIDOR = 2.0          # km, width of patrolled corridor with a barrier along the route
RUIN_PER_KM2, RUIN_R = 1 / 90, 0.5
FRAKT_PER_BIOM, FRAKT_YTA, BIOMER = 3, 20.0, 4
BO_YTA = 15.0           # km², territory per nest
HUSHALL_PER_KONTO = 0.5 # share of accounts with a home in the wilderness
ENSAM, BY, STAD = 0.5, 0.25, 0.25      # how the households live
BY_STORLEK, STAD_STORLEK = 8, 40
GARD_YTA, BY_R, SPSTAD_R, SKORD_YTA = 0.05, 0.5, 1.5, 0.02
SKORD_FRISTAENDE, SKORD_PER_ADRA = 0.5, 3
LED_MAL = 2.5           # vehicles per km of main route; item 8 called 2.1 "dense but reasonable"
LUGNT = 0.7             # meetings per quarter hour in far wilderness: a quarter hour without a meeting at least every other time
ENSAM_MAL = 0.25        # share of far wilderness with no built place within 1 km
DJUP_MAL = 30.0         # km from the nearest town: an hour in terrain


def rad(*c, b=11, f=40):
    print("".join(str(x).rjust(b) if i else str(x).ljust(f) for i, x in enumerate(c)))


def rubrik(t):
    print("\n" + "=" * 100 + "\n" + t + "\n" + "=" * 100)


def d_km(minuter, fart=CRAWLER):
    return fart * minuter / 60


# ---------------------------------------------------------------------------------------------
# The positions of the towns
# ---------------------------------------------------------------------------------------------
def solfjader(L, lage, d):
    """Megacity and three hub towns. 'kust': the megacity at the deep harbor, 3 km from the edge (sea all around, 17.6)."""
    if lage == "kust":
        m, vinklar = (L / 2, 3.0), (30, 90, 150)
    else:
        m, vinklar = (L / 2, L / 2), (90, 210, 330)
    s = [m] + [(m[0] + d * math.cos(math.radians(v)), m[1] + d * math.sin(math.radians(v))) for v in vinklar]
    return s if all(0 <= x <= L and 0 <= y <= L for x, y in s) else None


def ledlangd(stader, d):
    """Four towns: three spokes and a ring. More: neighbors on a hexagonal grid, a route between each pair."""
    if len(stader) == 4:
        m, a = stader[0], stader[1:]
        ekrar = sum(math.dist(m, x) for x in a)
        return ekrar + math.dist(a[0], a[1]) + math.dist(a[1], a[2]) + math.dist(a[2], a[0])
    par = sum(1 for i in range(len(stader)) for j in range(i) if math.dist(stader[i], stader[j]) <= 1.01 * d)
    return par * d


def natet(L, n, d):
    """n towns on a hexagonal grid with spacing d, the n nearest the megacity on the coast. None if they do not fit."""
    m, K = (L / 2, 3.0), int(L / d) + 3
    pkt = []
    for i in range(-K, K + 1):
        for j in range(0, K + 1):
            x, y = m[0] + d * (i + 0.5 * j), m[1] + d * j * math.sqrt(3) / 2
            if (i, j) == (0, 0) or (3 <= x <= L - 3 and 3 <= y <= L - 3):
                pkt.append((round(math.dist(m, (x, y)), 6), round(x, 6), round(y, 6)))
    pkt.sort()
    return [(x, y) for _, x, y in pkt[:n]] if len(pkt) >= n else None


def stader_for(n, L, d):
    return solfjader(L, "kust", d) if n == 4 else natet(L, n, d)


def falt(L, stader, h=0.5):
    """Distance to the nearest town across the map: (longest, area near, area far, area beyond 30 km)."""
    k = int(round(L / h))
    langst, nara, bortom30 = 0.0, 0, 0
    for i in range(k):
        x = (i + 0.5) * h
        for j in range(k):
            y = (j + 0.5) * h
            r = min(math.hypot(x - sx, y - sy) for sx, sy in stader)
            langst = max(langst, r)
            nara += r <= NARA
            bortom30 += r > 30
    a = h * h
    return langst, nara * a, (k * k - nara) * a, bortom30 * a


# ---------------------------------------------------------------------------------------------
# Population: built places and parties
# ---------------------------------------------------------------------------------------------
def befolkning(N, skala=1.0):
    """skala: how much the players build, against the assumption (1.0)."""
    konton = N * E["konton_per_samtidig"]
    hushall = konton * HUSHALL_PER_KONTO * skala
    skord_sp = konton * E["andel_agare"] * E["skordare_per_agare"] * E["skotselgrad"] * skala
    skord_npc = E["npc_prosp"] * E["npc_skordare_per"]
    platser = {
        "ensamma gårdar och depåer": hushall * ENSAM,
        "byar": hushall * BY / BY_STORLEK,
        "spelarstäder": hushall * STAD / STAD_STORLEK,
        "ådror med skördare": (skord_sp * SKORD_FRISTAENDE + skord_npc) / SKORD_PER_ADRA,
    }
    sallskap = N * E["andel_vild"] / SALLSKAP + NPC_VILD
    return dict(konton=konton, hushall=hushall, skord=skord_sp + skord_npc, platser=platser,
                n_platser=sum(platser.values()), sallskap=sallskap)


def motesfrekvens(tathet, r, v=TERRANG):
    """Meetings per hour for a party on the move: half of the others move (relative speed 4v/pi), half stand still."""
    return tathet * 2 * r * v * (I_RORELSE * 4 / math.pi + (1 - I_RORELSE))


def vildmark(N, a_nara, a_fjarr, g=GRADIENT, skala=1.0):
    b = befolkning(N, skala)
    bygg = 1 - OBEBYGGBAR
    lam_n = b["n_platser"] / (bygg * (a_nara + g * a_fjarr))
    p_n = b["sallskap"] / (a_nara + g * a_fjarr)
    lam_f, p_f = g * lam_n, g * p_n
    skord_f = g * b["skord"] / (bygg * (a_nara + g * a_fjarr))
    return dict(
        lam_n=lam_n, lam_f=lam_f, p_n=p_n, p_f=p_f, skord_f=skord_f,
        nst_f=0.5 / math.sqrt(p_f) if p_f else float("inf"),
        mote_f={k: motesfrekvens(p_f, r) / 4 for k, r in SIG.items()},      # per quarter hour
        mote_n=motesfrekvens(p_n, SIG["fordon"]) / 4,
        ensam1=math.exp(-lam_f * math.pi * BYGG_SYNS ** 2),
        ensam2=math.exp(-lam_f * math.pi * 2.0 ** 2),
        ensam_n=math.exp(-lam_n * math.pi * BYGG_SYNS ** 2),
    )


def leder(N, langd, fart=CRAWLER):
    npc = E["npc_akare"] * E["npc_pa_led"]
    per_km = (N * E["andel_led"] + npc) / langd
    mote_s = 3600 / (per_km / 2 * 2 * fart)    # meeting traffic: half the vehicles, relative speed 2v
    return per_km, mote_s


@functools.lru_cache(maxsize=None)
def stader_som_behovs(N, d):
    """The smallest number of towns whose main routes keep the traffic under LED_MAL vehicles per km."""
    krav = (N * E["andel_led"] + E["npc_akare"] * E["npc_pa_led"]) / LED_MAL
    n = 4
    while ledlangd(stader_for(n, 600, d), d) < krav:
        n += 1
    return n


# ---------------------------------------------------------------------------------------------
def del_a():
    rubrik("A. Geometry and travel times (megacity and three hub towns, a quarter hour at 60 km/h = 12.5 km)")
    d = d_km(RESTID[1])
    print(f"The hub towns lie {d_km(RESTID[0]):.1f}-{d_km(RESTID[2]):.1f} km from the megacity at {CRAWLER} km/h, "
          f"{d_km(RESTID[0], E['fart']):.1f}-{d_km(RESTID[2], E['fart']):.1f} km at the economy model's "
          f"{E['fart']} km/h. The middle, {d:.1f} km, is used below.")
    for lage in ("kust", "mitt"):
        print(f"\nThe megacity {'on the coast (deep harbor, 3 km from the edge)' if lage == 'kust' else 'in the middle of the map'}:")
        rad("side (km)", *[f"{L}" for L in (40, 60, 100, 150)])
        res = {}
        for L in (40, 60, 100, 150):
            s = solfjader(L, lage, d)
            res[L] = (falt(L, s), max(math.dist(s[0], (x, y)) for x in (0, L) for y in (0, L)))
        rad("area (km²)", *[f"{L * L:,}".replace(",", " ") for L in res])
        rad("cross the map at 60 km/h (min)", *[f"{L / CRAWLER * 60:.0f}" for L in res])
        rad("megacity to farthest corner (km)", *[f"{res[L][1]:.0f}" for L in res])
        rad("  same, at 60 km/h (min)", *[f"{res[L][1] / CRAWLER * 60:.0f}" for L in res])
        rad("deepest point from nearest town (km)", *[f"{res[L][0][0]:.0f}" for L in res])
        rad("  same, in terrain at 30 km/h (min)", *[f"{res[L][0][0] / TERRANG * 60:.0f}" for L in res])
        rad("  round trip there in terrain (h)", *[f"{2 * res[L][0][0] / TERRANG:.1f}" for L in res])
        rad("share of land > 15 km from a town", *[f"{res[L][0][2] / L ** 2:.0%}" for L in res])
        rad("share of land > 30 km from a town", *[f"{res[L][0][3] / L ** 2:.0%}" for L in res])
    print("\nTechnology:")
    rad("side (km)", *[f"{L}" for L in (40, 60, 100, 150)])
    rad("cells of 2 km", *[f"{(L / CELL) ** 2:,.0f}".replace(",", " ") for L in (40, 60, 100, 150)])
    rad("Terrain3D at 1 m between corners", *["fits" if L <= T3D_MAX else "no fit" for L in (40, 60, 100, 150)])
    rad("  spacing between corners needed (m)", *[f"{max(1, L / T3D_MAX):.2f}" for L in (40, 60, 100, 150)])


def del_b():
    rubrik("B. Area budget, the megacity on the coast, four towns (km²)")
    d = d_km(RESTID[1])
    rad("side (km)", "40", "60", "60", "60", "100", "150", b=10)
    rad("concurrent players", "500", "50", "500", "5000", "5000", "5000", b=10)
    fall = ((40, 500), (60, 50), (60, 500), (60, 5000), (100, 5000), (150, 5000))
    rader, fria = {}, []
    for L, N in fall:
        s = solfjader(L, "kust", d)
        b = befolkning(N)
        p = b["platser"]
        bon = max(6, N / 105)                              # economy model, finding 6: N = 105 per nest
        poster = {
            "water and steep ground (15 %)": OBEBYGGBAR * L * L,
            "megacity with closed land": math.pi * (MEGA_R + MEGA_SPARR) ** 2,
            "three hub towns with charter land": 3 * math.pi * NAV_R ** 2,
            "corridors along the main routes": KORRIDOR * ledlangd(s, d),
            "ruins with a barrier": RUIN_PER_KM2 * L * L * math.pi * RUIN_R ** 2,
            "minor factions' areas": FRAKT_PER_BIOM * BIOMER * FRAKT_YTA,
            "the nests' territory": bon * BO_YTA,
            "player towns with charter land": p["spelarstäder"] * math.pi * SPSTAD_R ** 2,
            "villages within the power grid": p["byar"] * math.pi * BY_R ** 2,
            "lone farms and depots": p["ensamma gårdar och depåer"] * GARD_YTA,
            "harvesters on their own plots": b["skord"] * SKORD_YTA,
        }
        for k, v in poster.items():
            rader.setdefault(k, []).append(v)
        upptaget = sum(poster.values())
        fria.append((L, N, upptaget, upptaget - sum(list(poster.values())[-4:]), L * L))
    for k, v in rader.items():
        rad(k, *[f"{x:,.0f}".replace(",", " ") for x in v], b=10)
    rad("taken", *[f"{u:,.0f}".replace(",", " ") for _, _, u, _, _ in fria], b=10)
    rad("free land left", *[f"{1 - u / a:.0%}" for _, _, u, _, a in fria], b=10)
    rad("  if the players' areas are half", *[f"{1 - (f + (u - f) / 2) / a:.0%}" for _, _, u, f, a in fria], b=10)
    rad("  if the players' areas are double", *[f"{1 - (f + (u - f) * 2) / a:.0%}" for _, _, u, f, a in fria], b=10)
    print("Overlap is not deducted: harvesters within a town's charter land are counted twice. The nests' territory is counted"
          "\nas taken although it is free land, because a nest should not lie in anyone's garden.")
    print("\nPer sub-biome (four), 60 km: {:.0f} km² of buildable land; as one connected patch {:.0f} km wide,"
          " {:.0f} min in terrain;\nas three patches {:.0f} km wide, {:.0f} min.".format(
              0.85 * 3600 / 4, math.sqrt(0.85 * 900), math.sqrt(0.85 * 900) / TERRANG * 60,
              math.sqrt(0.85 * 300), math.sqrt(0.85 * 300) / TERRANG * 60))


def del_c():
    rubrik("C. The main routes: depend on the minutes between the towns, not on the size of the map")
    rad("concurrent players", *NS)
    for fart, namn in ((E["fart"], "economy model 70 km/h, centre (mitt)"), (CRAWLER, "17.6: 60 km/h, coast"),
                       (CRAWLER, "17.6: 60 km/h, centre (mitt)")):
        d = d_km(RESTID[1], fart)
        s = solfjader(400, "mitt" if "mitt" in namn else "kust", d)
        langd = ledlangd(s, d)
        print(f"{namn}: {langd:.0f} km of main route")
        rad("  vehicles per km of main route", *[f"{leder(N, langd, fart)[0]:.1f}" for N in NS])
        rad("  meeting vehicles every (s)", *[f"{leder(N, langd, fart)[1]:.0f}" for N in NS])
    d = d_km(RESTID[1])
    print(f"\nTowns needed for at most {LED_MAL} vehicles per km (hexagonal grid, {d:.1f} km between neighbors):")
    rad("  towns (megacity + hub towns)", *[stader_som_behovs(N, d) for N in NS])
    rad("  main route (km)", *[f"{ledlangd(stader_for(stader_som_behovs(N, d), 600, d), d):.0f}" for N in NS])


def del_d():
    rubrik("D. The wilderness with four towns (the megacity on the coast)")
    d = d_km(RESTID[1])
    print(f"Far wilderness = more than {NARA:.0f} km from a town. Density there = {GRADIENT} of the near zone.\n"
          f"Meetings = two parties come within signature distance; a party on the move at {TERRANG} km/h.")
    for L in (40, 60, 100, 150):
        s = solfjader(L, "kust", d)
        _, a_n, a_f, _ = falt(L, s)
        print(f"\nSide {L} km: near zone {a_n:,.0f} km², far wilderness {a_f:,.0f} km²".replace(",", " "))
        rad("  concurrent players", *NS)
        v = [vildmark(N, a_n, a_f) for N in NS]
        rad("  built places in total", *[f"{befolkning(N)['n_platser']:,.0f}".replace(",", " ") for N in NS])
        rad("  near: meetings/quarter hr (vehicle, 2 km)", *[f"{x['mote_n']:.2f}" for x in v])
        rad("  near: no built place within 1 km", *[f"{x['ensam_n']:.0%}" for x in v])
        rad("  far: harvesters per km²", *[f"{x['skord_f']:.2f}" for x in v])
        rad("  far: nearest party (km)", *[f"{x['nst_f']:.1f}" for x in v])
        for k in SIG:
            rad(f"  far: meetings/quarter hr ({k}, {SIG[k]} km)", *[f"{x['mote_f'][k]:.2f}" for x in v])
        rad("  far: parties within 3 km of fast work", *[f"{x['p_f'] * math.pi * 9:.1f}" for x in v])
        rad("  far: quarter hr without meeting (vehicle)", *[f"{math.exp(-x['mote_f']['fordon']):.0%}" for x in v])
        rad("  far: no built place within 1 km", *[f"{x['ensam1']:.0%}" for x in v])
        rad("  far: no built place within 2 km", *[f"{x['ensam2']:.0%}" for x in v])
    print("\nSensitivity, 60 km: even density instead of gradient (worst case for the far wilderness)")
    s = solfjader(60, "kust", d)
    _, a_n, a_f, _ = falt(60, s)
    v = [vildmark(N, a_n, a_f, g=1.0) for N in NS]
    rad("  concurrent players", *NS)
    rad("  meetings/quarter hr (vehicle)", *[f"{x['mote_f']['fordon']:.2f}" for x in v])
    rad("  no built place within 1 km", *[f"{x['ensam1']:.0%}" for x in v])
    print("\nComparison, item 8 (the economy model): wilderness as a circle of radius 25 km = 1,963 km², 80 km = 20,106 km².\n"
          "60 by 60 km = 3,600 km² lies between them, like a circle of radius 34 km.")


def provning(N, L, d, h=1.0):
    n = stader_som_behovs(N, d)
    s = stader_for(n, L, d)
    if s is None:
        return None
    langst, a_n, a_f, _ = falt(L, s, h)
    if a_f <= 0:
        return dict(n=n, djup=langst, lugnt=False, ensam=False, mote=float("inf"), ens=0.0)
    v = vildmark(N, a_n, a_f)
    return dict(n=n, djup=langst, mote=v["mote_f"]["fordon"], ens=v["ensam1"],
                lugnt=v["mote_f"]["fordon"] <= LUGNT, ensam=v["ensam1"] >= ENSAM_MAL)


def del_e():
    rubrik("E. The smallest side that holds, when the hub towns grow more numerous with the players (the megacity on the coast)")
    print(f"Requirement: main route <= {LED_MAL} vehicles/km (more towns), deepest point >= {DJUP_MAL:.0f} km from the nearest "
          f"town,\nfar wilderness <= {LUGNT} meetings per quarter hour and >= {ENSAM_MAL:.0%} with no built place within 1 km. "
          "The side is tested in steps of 5 km.")
    d = d_km(RESTID[1])
    rad("concurrent players", *NS)
    svar = {}
    for N in NS:
        forsta = {"djup": None, "lugnt": None, "ensam": None, "alla": None}
        for L in range(30, 305, 5):
            r = provning(N, L, d)
            if r is None:
                continue
            ok = {"djup": r["djup"] >= DJUP_MAL, "lugnt": r["lugnt"], "ensam": r["ensam"]}
            for k in ok:
                if ok[k] and forsta[k] is None:
                    forsta[k] = L
            if all(ok.values()) and forsta["alla"] is None:
                forsta["alla"] = L
                svar[N] = (L, r)
                break
        svar.setdefault(N, (None, None))
        svar[N] = (svar[N], forsta)
    rad("towns needed", *[stader_som_behovs(N, d) for N in NS])
    for k, namn in (("djup", "deep wilderness from side"), ("lugnt", "calm stretches from side"),
                    ("ensam", "lone place from side"), ("alla", "everything holds from side")):
        rad(namn, *[svar[N][1][k] or ">300" for N in NS])
    rad("  meetings/quarter hr there", *[f"{svar[N][0][1]['mote']:.2f}" if svar[N][0][1] else "-" for N in NS])
    rad("  no built place within 1 km there", *[f"{svar[N][0][1]['ens']:.0%}" if svar[N][0][1] else "-" for N in NS])
    print("\nThe same test with 60 km and four towns, regardless of traffic:")
    s = solfjader(60, "kust", d)
    langst, a_n, a_f, _ = falt(60, s)
    for N in NS:
        v = vildmark(N, a_n, a_f)
        per_km, _ = leder(N, ledlangd(s, d))
        print(f"  {N:>5}: route {per_km:4.1f} vehicles/km, depth {langst:.0f} km, meetings {v['mote_f']['fordon']:.2f}/quarter hr, "
              f"lone {v['ensam1']:.0%}")


def del_f():
    rubrik("F. How many concurrent players does each side carry? (the hub towns grow more numerous with the players, the megacity on the coast)")
    print("Largest N in steps of 50 where the requirement holds. The routes are always kept under the target by more towns;\n"
          "'towns fit' is the largest N where those towns fit on the map.")
    d = d_km(RESTID[1])
    sidor = (40, 60, 80, 100, 120, 150)
    cache = {}

    def lage(N, L):
        n = stader_som_behovs(N, d)
        if (L, n) not in cache:
            s = stader_for(n, L, d)
            cache[(L, n)] = (n, falt(L, s, 1.0) if s else None)
        return cache[(L, n)]

    def tal(L, krav):
        bast = 0
        for N in range(50, 6001, 50):
            n, f = lage(N, L)
            if f is None or not krav(N, f):
                break
            bast = N
        return bast

    def vild(N, f):
        return vildmark(N, f[1], f[2]) if f[2] > 0 else None

    krav = {
        "towns fit": lambda N, f: True,
        "deep wilderness (>= 30 km)": lambda N, f: f[0] >= DJUP_MAL,
        "calm stretches (vehicle, <= 0.7/quarter hr)": lambda N, f: vild(N, f) and vild(N, f)["mote_f"]["fordon"] <= LUGNT,
        "  if driving quietly (0.5 km)": lambda N, f: vild(N, f) and vild(N, f)["mote_f"]["tyst"] <= LUGNT,
        "  if the requirement is 1.5/quarter hr": lambda N, f: vild(N, f) and vild(N, f)["mote_f"]["fordon"] <= 1.5,
        "  if the terrain speed is 15 km/h": lambda N, f: vild(N, f) and vild(N, f)["mote_f"]["fordon"] / 2 <= LUGNT,
        "lone place (>= 25 % without building within 1 km)": lambda N, f: vild(N, f) and vild(N, f)["ensam1"] >= ENSAM_MAL,
        "  if the players build half": lambda N, f: f[2] > 0 and vildmark(N, f[1], f[2], skala=0.5)["ensam1"] >= ENSAM_MAL,
    }
    rad("side (km)", *sidor, f=46)
    res = {k: [tal(L, fn) for L in sidor] for k, fn in krav.items()}
    for k, v in res.items():
        rad(k, *[f"{x:,}".replace(",", " ") if x < 6000 else ">6 000" for x in v], f=46)
    alla = [min(res[k][i] for k in res if not k.startswith("  ")) for i in range(len(sidor))]
    rad("everything holds (the main requirements)", *[f"{x:,}".replace(",", " ") if x < 6000 else ">6 000" for x in alla], f=46)
    print("\nShare of players among the parties in the wilderness (the rest are NPC):",
          ", ".join(f"{N}: {N * E['andel_vild'] / SALLSKAP / befolkning(N)['sallskap']:.0%}" for N in NS))


if __name__ == "__main__":
    del_a()
    del_b()
    del_c()
    del_d()
    del_e()
    del_f()
    print("\ndone")
