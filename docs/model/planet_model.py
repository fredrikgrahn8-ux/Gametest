#!/usr/bin/env python3
"""Planetens storlek på papper (spelkoncept.md 17.6, risk 10 i 18.1, punkt 8 i avsnitt 15).

Körs med:  python3 docs/modell/planetmodell.py > docs/modell/utdata-planet.txt   (sista raden "klar")

A. Geometri och restider: megastad och tre navstäder i en kvadrat, hur djup blir vildmarken?
B. Ytbudget: vad tar städer, korridorer, ruiner, småfraktioner och spelarnas bosättningar?
C. Lederna: fordon per km huvudled och möten. Lederna beror på minuterna, inte på kartan.
D. Vildmarken: täthet, möten inom signaturavstånd och platser där ingen annan har byggt.
E. Vilken sida behövs vid 50, 500, 1 500 och 5 000, om navstäderna blir fler med spelarna (4.5)?

Alla tal är antaganden. K = konceptet säger det, E = ekonomimodellen (läses därifrån), A = mitt antagande.
Ingen slump: ytor räknas på ett rutnät, möten med väntevärden.
"""
import functools
import math

from ekonomimodell import P as E

# --- konceptet (K) ---
CRAWLER = 60            # km/h, lastad crawler (17.6)
RESTID = (10, 12.5, 15) # minuter megastad till navstad (4, 14.2); 12,5 är mitten
CELL = 2.0              # km, största ruta (16.3)
BYGG_SYNS = 1.0         # km, det byggda skickas till alla inom 1 km (16.4)
T3D_MAX = 65.5          # km, Terrain3D:s största värld vid 1 m mellan hörnen (docs/underlag)
NS = (50, 500, 1500, 5000)

# --- mina antaganden (A) ---
TERRANG = 30            # km/h, fordon utanför led
OBEBYGGBAR = 0.15       # andel vatten och brant
NARA = 15.0             # km: inom en kvart med crawler från en stad = nära zon; bortom = fjärran vildmark
GRADIENT = 0.25         # täthet i fjärran vildmark mot nära zon ("ju längre ut, desto mer fri mark", 4.5)
SALLSKAP = 2            # spelare per sällskap i vildmarken
NPC_VILD = 100          # NPC-sällskap ute i vildmarken samtidigt
I_RORELSE = 0.5         # andel sällskap som rör sig
SIG = {"tyst": 0.5, "fordon": 2.0, "högljudd": 4.0}   # km, avstånd där två sällskap märker varandra
MEGA_R, MEGA_SPARR = 2.5, 2.0          # km, bebyggd radie och spärrad mark runt
NAV_R = 4.0             # km, navstad med charterland
KORRIDOR = 2.0          # km, bredd på patrullerad korridor med spärr längs leden
RUIN_PER_KM2, RUIN_R = 1 / 90, 0.5
FRAKT_PER_BIOM, FRAKT_YTA, BIOMER = 3, 20.0, 4
BO_YTA = 15.0           # km², revir per bo
HUSHALL_PER_KONTO = 0.5 # andel konton med bostad i vildmarken
ENSAM, BY, STAD = 0.5, 0.25, 0.25      # hur hushållen bor
BY_STORLEK, STAD_STORLEK = 8, 40
GARD_YTA, BY_R, SPSTAD_R, SKORD_YTA = 0.05, 0.5, 1.5, 0.02
SKORD_FRISTAENDE, SKORD_PER_ADRA = 0.5, 3
LED_MAL = 2.5           # fordon per km huvudled; punkt 8 kallade 2,1 "tätt men rimligt"
LUGNT = 0.7             # möten per kvart i fjärran vildmark: en kvart utan möte minst varannan gång
ENSAM_MAL = 0.25        # andel av fjärran vildmark utan byggd plats inom 1 km
DJUP_MAL = 30.0         # km från närmaste stad: en timme i terräng


def rad(*c, b=11, f=40):
    print("".join(str(x).rjust(b) if i else str(x).ljust(f) for i, x in enumerate(c)))


def rubrik(t):
    print("\n" + "=" * 100 + "\n" + t + "\n" + "=" * 100)


def d_km(minuter, fart=CRAWLER):
    return fart * minuter / 60


# ---------------------------------------------------------------------------------------------
# Städernas lägen
# ---------------------------------------------------------------------------------------------
def solfjader(L, lage, d):
    """Megastad och tre navstäder. 'kust': megastaden vid djuphamnen, 3 km från kanten (hav runt om, 17.6)."""
    if lage == "kust":
        m, vinklar = (L / 2, 3.0), (30, 90, 150)
    else:
        m, vinklar = (L / 2, L / 2), (90, 210, 330)
    s = [m] + [(m[0] + d * math.cos(math.radians(v)), m[1] + d * math.sin(math.radians(v))) for v in vinklar]
    return s if all(0 <= x <= L and 0 <= y <= L for x, y in s) else None


def ledlangd(stader, d):
    """Fyra städer: tre ekrar och en ring. Fler: grannar på ett sexkantsnät, en led mellan varje par."""
    if len(stader) == 4:
        m, a = stader[0], stader[1:]
        ekrar = sum(math.dist(m, x) for x in a)
        return ekrar + math.dist(a[0], a[1]) + math.dist(a[1], a[2]) + math.dist(a[2], a[0])
    par = sum(1 for i in range(len(stader)) for j in range(i) if math.dist(stader[i], stader[j]) <= 1.01 * d)
    return par * d


def natet(L, n, d):
    """n städer på ett sexkantsnät med avståndet d, de n närmast megastaden vid kusten. None om de inte får plats."""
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
    """Avstånd till närmaste stad över kartan: (längsta, yta nära, yta fjärran, yta bortom 30 km)."""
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
# Befolkning: byggda platser och sällskap
# ---------------------------------------------------------------------------------------------
def befolkning(N, skala=1.0):
    """skala: hur mycket spelarna bygger, mot antagandet (1,0)."""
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
    """Möten per timme för ett sällskap i rörelse: halva de andra rör sig (relativ fart 4v/pi), halva står."""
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
        mote_f={k: motesfrekvens(p_f, r) / 4 for k, r in SIG.items()},      # per kvart
        mote_n=motesfrekvens(p_n, SIG["fordon"]) / 4,
        ensam1=math.exp(-lam_f * math.pi * BYGG_SYNS ** 2),
        ensam2=math.exp(-lam_f * math.pi * 2.0 ** 2),
        ensam_n=math.exp(-lam_n * math.pi * BYGG_SYNS ** 2),
    )


def leder(N, langd, fart=CRAWLER):
    npc = E["npc_akare"] * E["npc_pa_led"]
    per_km = (N * E["andel_led"] + npc) / langd
    mote_s = 3600 / (per_km / 2 * 2 * fart)    # mötande trafik: halva fordonen, relativ fart 2v
    return per_km, mote_s


@functools.lru_cache(maxsize=None)
def stader_som_behovs(N, d):
    """Minsta antal städer vars huvudleder håller trafiken under LED_MAL fordon per km."""
    krav = (N * E["andel_led"] + E["npc_akare"] * E["npc_pa_led"]) / LED_MAL
    n = 4
    while ledlangd(stader_for(n, 600, d), d) < krav:
        n += 1
    return n


# ---------------------------------------------------------------------------------------------
def del_a():
    rubrik("A. Geometri och restider (megastad och tre navstäder, en kvart i 60 km/h = 12,5 km)")
    d = d_km(RESTID[1])
    print(f"Navstäderna ligger {d_km(RESTID[0]):.1f}-{d_km(RESTID[2]):.1f} km från megastaden i {CRAWLER} km/h, "
          f"{d_km(RESTID[0], E['fart']):.1f}-{d_km(RESTID[2], E['fart']):.1f} km i ekonomimodellens "
          f"{E['fart']} km/h. Mitten {d:.1f} km används nedan.")
    for lage in ("kust", "mitt"):
        print(f"\nMegastaden {'vid kusten (djuphamn, 3 km från kanten)' if lage == 'kust' else 'mitt på kartan'}:")
        rad("sida (km)", *[f"{L}" for L in (40, 60, 100, 150)])
        res = {}
        for L in (40, 60, 100, 150):
            s = solfjader(L, lage, d)
            res[L] = (falt(L, s), max(math.dist(s[0], (x, y)) for x in (0, L) for y in (0, L)))
        rad("yta (km²)", *[f"{L * L:,}".replace(",", " ") for L in res])
        rad("korsa kartan i 60 km/h (min)", *[f"{L / CRAWLER * 60:.0f}" for L in res])
        rad("megastad till kartans bortersta hörn (km)", *[f"{res[L][1]:.0f}" for L in res])
        rad("  samma, i 60 km/h (min)", *[f"{res[L][1] / CRAWLER * 60:.0f}" for L in res])
        rad("djupaste punkt från närmaste stad (km)", *[f"{res[L][0][0]:.0f}" for L in res])
        rad("  samma, i terräng 30 km/h (min)", *[f"{res[L][0][0] / TERRANG * 60:.0f}" for L in res])
        rad("  tur och retur dit i terräng (h)", *[f"{2 * res[L][0][0] / TERRANG:.1f}" for L in res])
        rad("andel mark > 15 km från en stad", *[f"{res[L][0][2] / L ** 2:.0%}" for L in res])
        rad("andel mark > 30 km från en stad", *[f"{res[L][0][3] / L ** 2:.0%}" for L in res])
    print("\nTeknik:")
    rad("sida (km)", *[f"{L}" for L in (40, 60, 100, 150)])
    rad("rutor om 2 km", *[f"{(L / CELL) ** 2:,.0f}".replace(",", " ") for L in (40, 60, 100, 150)])
    rad("Terrain3D vid 1 m mellan hörnen", *["ryms" if L <= T3D_MAX else "ryms inte" for L in (40, 60, 100, 150)])
    rad("  avstånd mellan hörnen som krävs (m)", *[f"{max(1, L / T3D_MAX):.2f}" for L in (40, 60, 100, 150)])


def del_b():
    rubrik("B. Ytbudget, megastaden vid kusten, fyra städer (km²)")
    d = d_km(RESTID[1])
    rad("sida (km)", "40", "60", "60", "60", "100", "150", b=10)
    rad("samtidiga spelare", "500", "50", "500", "5000", "5000", "5000", b=10)
    fall = ((40, 500), (60, 50), (60, 500), (60, 5000), (100, 5000), (150, 5000))
    rader, fria = {}, []
    for L, N in fall:
        s = solfjader(L, "kust", d)
        b = befolkning(N)
        p = b["platser"]
        bon = max(6, N / 105)                              # ekonomimodellen, fynd 6: N = 105 per bo
        poster = {
            "vatten och brant (15 %)": OBEBYGGBAR * L * L,
            "megastad med spärrad mark": math.pi * (MEGA_R + MEGA_SPARR) ** 2,
            "tre navstäder med charterland": 3 * math.pi * NAV_R ** 2,
            "korridorer längs huvudlederna": KORRIDOR * ledlangd(s, d),
            "ruiner med spärr": RUIN_PER_KM2 * L * L * math.pi * RUIN_R ** 2,
            "småfraktioners områden": FRAKT_PER_BIOM * BIOMER * FRAKT_YTA,
            "bonas revir": bon * BO_YTA,
            "spelarstäder med charterland": p["spelarstäder"] * math.pi * SPSTAD_R ** 2,
            "byar inom elnätet": p["byar"] * math.pi * BY_R ** 2,
            "ensamma gårdar och depåer": p["ensamma gårdar och depåer"] * GARD_YTA,
            "skördare på egna tomter": b["skord"] * SKORD_YTA,
        }
        for k, v in poster.items():
            rader.setdefault(k, []).append(v)
        upptaget = sum(poster.values())
        fria.append((L, N, upptaget, upptaget - sum(list(poster.values())[-4:]), L * L))
    for k, v in rader.items():
        rad(k, *[f"{x:,.0f}".replace(",", " ") for x in v], b=10)
    rad("upptaget", *[f"{u:,.0f}".replace(",", " ") for _, _, u, _, _ in fria], b=10)
    rad("fri mark kvar", *[f"{1 - u / a:.0%}" for _, _, u, _, a in fria], b=10)
    rad("  om spelarnas ytor är hälften", *[f"{1 - (f + (u - f) / 2) / a:.0%}" for _, _, u, f, a in fria], b=10)
    rad("  om spelarnas ytor är dubbla", *[f"{1 - (f + (u - f) * 2) / a:.0%}" for _, _, u, f, a in fria], b=10)
    print("Överlapp är inte avdraget: skördare inom en stads charterland räknas två gånger. Bonas revir räknas"
          "\nsom upptaget fast det är fri mark, eftersom ett bo inte ska ligga i någons trädgård.")
    print("\nPer underbiom (fyra), 60 km: {:.0f} km² byggbar mark; som en sammanhängande fläck {:.0f} km bred,"
          " {:.0f} min i terräng;\nsom tre fläckar {:.0f} km bred, {:.0f} min.".format(
              0.85 * 3600 / 4, math.sqrt(0.85 * 900), math.sqrt(0.85 * 900) / TERRANG * 60,
              math.sqrt(0.85 * 300), math.sqrt(0.85 * 300) / TERRANG * 60))


def del_c():
    rubrik("C. Huvudlederna: beror på minuterna mellan städerna, inte på kartans storlek")
    rad("samtidiga spelare", *NS)
    for fart, namn in ((E["fart"], "ekonomimodellen 70 km/h, mitt"), (CRAWLER, "17.6: 60 km/h, kust"),
                       (CRAWLER, "17.6: 60 km/h, mitt")):
        d = d_km(RESTID[1], fart)
        s = solfjader(400, "mitt" if "mitt" in namn else "kust", d)
        langd = ledlangd(s, d)
        print(f"{namn}: {langd:.0f} km huvudled")
        rad("  fordon per km huvudled", *[f"{leder(N, langd, fart)[0]:.1f}" for N in NS])
        rad("  mötande fordon var (s)", *[f"{leder(N, langd, fart)[1]:.0f}" for N in NS])
    d = d_km(RESTID[1])
    print(f"\nStäder som behövs för högst {LED_MAL} fordon per km (sexkantsnät, {d:.1f} km mellan grannar):")
    rad("  städer (megastad + navstäder)", *[stader_som_behovs(N, d) for N in NS])
    rad("  huvudled (km)", *[f"{ledlangd(stader_for(stader_som_behovs(N, d), 600, d), d):.0f}" for N in NS])


def del_d():
    rubrik("D. Vildmarken med fyra städer (megastaden vid kusten)")
    d = d_km(RESTID[1])
    print(f"Fjärran vildmark = mer än {NARA:.0f} km från en stad. Täthet där = {GRADIENT} av den nära zonen.\n"
          f"Möten = två sällskap kommer inom signaturavstånd; ett sällskap i rörelse i {TERRANG} km/h.")
    for L in (40, 60, 100, 150):
        s = solfjader(L, "kust", d)
        _, a_n, a_f, _ = falt(L, s)
        print(f"\nSida {L} km: nära zon {a_n:,.0f} km², fjärran vildmark {a_f:,.0f} km²".replace(",", " "))
        rad("  samtidiga spelare", *NS)
        v = [vildmark(N, a_n, a_f) for N in NS]
        rad("  byggda platser totalt", *[f"{befolkning(N)['n_platser']:,.0f}".replace(",", " ") for N in NS])
        rad("  nära: möten per kvart (fordon, 2 km)", *[f"{x['mote_n']:.2f}" for x in v])
        rad("  nära: ingen byggd plats inom 1 km", *[f"{x['ensam_n']:.0%}" for x in v])
        rad("  fjärran: skördare per km²", *[f"{x['skord_f']:.2f}" for x in v])
        rad("  fjärran: närmaste sällskap (km)", *[f"{x['nst_f']:.1f}" for x in v])
        for k in SIG:
            rad(f"  fjärran: möten per kvart ({k}, {SIG[k]} km)", *[f"{x['mote_f'][k]:.2f}" for x in v])
        rad("  fjärran: sällskap inom 3 km av fort jobb", *[f"{x['p_f'] * math.pi * 9:.1f}" for x in v])
        rad("  fjärran: kvart utan möte (fordon)", *[f"{math.exp(-x['mote_f']['fordon']):.0%}" for x in v])
        rad("  fjärran: ingen byggd plats inom 1 km", *[f"{x['ensam1']:.0%}" for x in v])
        rad("  fjärran: ingen byggd plats inom 2 km", *[f"{x['ensam2']:.0%}" for x in v])
    print("\nKänslighet, 60 km: jämn täthet i stället för gradient (värsta fall för den fjärran vildmarken)")
    s = solfjader(60, "kust", d)
    _, a_n, a_f, _ = falt(60, s)
    v = [vildmark(N, a_n, a_f, g=1.0) for N in NS]
    rad("  samtidiga spelare", *NS)
    rad("  möten per kvart (fordon)", *[f"{x['mote_f']['fordon']:.2f}" for x in v])
    rad("  ingen byggd plats inom 1 km", *[f"{x['ensam1']:.0%}" for x in v])
    print("\nJämförelse, punkt 8 (ekonomimodellen): vildmark som cirkel med radie 25 km = 1 963 km², 80 km = 20 106 km².\n"
          "60 x 60 km = 3 600 km² ligger mellan dem, som en cirkel med radie 34 km.")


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
    rubrik("E. Minsta sida som håller, när navstäderna blir fler med spelarna (megastaden vid kusten)")
    print(f"Krav: huvudled <= {LED_MAL} fordon/km (fler städer), djupaste punkt >= {DJUP_MAL:.0f} km från närmaste "
          f"stad,\nfjärran vildmark <= {LUGNT} möten per kvart och >= {ENSAM_MAL:.0%} utan byggd plats inom 1 km. "
          "Sidan prövas i steg om 5 km.")
    d = d_km(RESTID[1])
    rad("samtidiga spelare", *NS)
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
    rad("städer som behövs", *[stader_som_behovs(N, d) for N in NS])
    for k, namn in (("djup", "djup vildmark från sida"), ("lugnt", "lugna sträckor från sida"),
                    ("ensam", "ensam plats från sida"), ("alla", "allt håller från sida")):
        rad(namn, *[svar[N][1][k] or ">300" for N in NS])
    rad("  möten per kvart där", *[f"{svar[N][0][1]['mote']:.2f}" if svar[N][0][1] else "-" for N in NS])
    rad("  utan byggd plats inom 1 km där", *[f"{svar[N][0][1]['ens']:.0%}" if svar[N][0][1] else "-" for N in NS])
    print("\nSamma prövning med 60 km och fyra städer, oavsett trafik:")
    s = solfjader(60, "kust", d)
    langst, a_n, a_f, _ = falt(60, s)
    for N in NS:
        v = vildmark(N, a_n, a_f)
        per_km, _ = leder(N, ledlangd(s, d))
        print(f"  {N:>5}: led {per_km:4.1f} fordon/km, djup {langst:.0f} km, möten {v['mote_f']['fordon']:.2f}/kvart, "
              f"ensam {v['ensam1']:.0%}")


def del_f():
    rubrik("F. Hur många samtidiga spelare bär varje sida? (navstäderna blir fler med spelarna, megastaden vid kusten)")
    print("Största N i steg om 50 där kravet håller. Lederna hålls alltid under målet genom fler städer;\n"
          "'städer ryms' är största N där de städerna får plats på kartan.")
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
        "städer ryms": lambda N, f: True,
        "djup vildmark (>= 30 km)": lambda N, f: f[0] >= DJUP_MAL,
        "lugna sträckor (fordon, <= 0,7/kvart)": lambda N, f: vild(N, f) and vild(N, f)["mote_f"]["fordon"] <= LUGNT,
        "  om man kör tyst (0,5 km)": lambda N, f: vild(N, f) and vild(N, f)["mote_f"]["tyst"] <= LUGNT,
        "  om kravet är 1,5/kvart": lambda N, f: vild(N, f) and vild(N, f)["mote_f"]["fordon"] <= 1.5,
        "  om terrängfarten är 15 km/h": lambda N, f: vild(N, f) and vild(N, f)["mote_f"]["fordon"] / 2 <= LUGNT,
        "ensam plats (>= 25 % utan bygge inom 1 km)": lambda N, f: vild(N, f) and vild(N, f)["ensam1"] >= ENSAM_MAL,
        "  om spelarna bygger hälften": lambda N, f: f[2] > 0 and vildmark(N, f[1], f[2], skala=0.5)["ensam1"] >= ENSAM_MAL,
    }
    rad("sida (km)", *sidor, f=46)
    res = {k: [tal(L, fn) for L in sidor] for k, fn in krav.items()}
    for k, v in res.items():
        rad(k, *[f"{x:,}".replace(",", " ") if x < 6000 else ">6 000" for x in v], f=46)
    alla = [min(res[k][i] for k in res if not k.startswith("  ")) for i in range(len(sidor))]
    rad("allt håller (huvudkraven)", *[f"{x:,}".replace(",", " ") if x < 6000 else ">6 000" for x in alla], f=46)
    print("\nAndel spelare bland sällskapen i vildmarken (resten är NPC):",
          ", ".join(f"{N}: {N * E['andel_vild'] / SALLSKAP / befolkning(N)['sallskap']:.0%}" for N in NS))


if __name__ == "__main__":
    del_a()
    del_b()
    del_c()
    del_d()
    del_e()
    del_f()
    print("\nklar")
