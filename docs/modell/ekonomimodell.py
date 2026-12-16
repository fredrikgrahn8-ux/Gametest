#!/usr/bin/env python3
"""Ekonomi- och skalmodell för spelkonceptet (docs/spelkoncept.md, avsnitt 15: punkt 2, 3, 8, 11, 12).

Körs med:  python3 docs/modell/ekonomimodell.py
Skriver sju tabeller (A-G) och slutar med raden "klar".

Alla tal i P är antaganden, inte mätningar. Modellen söker strukturella fel (dödlägen, skenande
tillväxt, storheter som inte skalar), inte balansvärden. Känslighetsanalysen (A3) visar vilka
slutsatser som överlever att ett antagande halveras eller fördubblas.

Enhet för pengar och energi: celler (1 cell = 1 laddad kWh-cell). N = samtidiga spelare vid topp.
"""
import math

P = dict(
    # --- befolkning ---
    konton_per_samtidig=6,      # aktiva konton per samtidig spelare vid topp
    timmar_per_samtidig=9,      # spelade timmar per dygn per samtidig spelare vid topp
    npc_prosp=300, npc_skordare_per=2, npc_akare=200, npc_ovriga=100,
    andel_agare=0.4,            # andel konton som äger skördare
    skordare_per_agare=2.5,     # taket är 2-3
    skotselgrad=0.7,            # andel av ägda skördare som hålls i drift
    # --- energi (celler/dygn) ---
    e_spel=12,                  # förbrukning per spelad timme (körning, verktyg, strid)
    e_skordare=20,              # per skördare i drift
    e_frakt_per_ton=0.2,
    e_del=10,                   # tillverkning av en "del" (all tillverkad utrustning räknas i delar)
    e_stad_bas=30000,           # megastadens egen grunddrift (patruller, industri, löner som förbrukas)
    e_npc_ovrig=40,             # per övrig NPC-aktör
    grundlast=20000,            # geotermi och reaktorreserv: kräver delar men inget bränsle
    hog_platser=150,            # skördarplatser på högrena isotoper (bergen)
    iso_per_dag=10, cell_per_iso=100, reaktor_tak_iso=2000,
    lag_brutto=60,              # celler/dygn ur en skördare på låggradigt bränsle (spelarkraftverk)
    lag_tathet=0.5,             # platser för låggradigt bränsle per km2
    # --- material (ton/dygn) ---
    ton_per_skordare=20, ton_per_del=5,
    slit_spel=0.02,             # delar per spelad timme
    slit_skordare=0.03,         # delar per skördare och dygn
    stad_bas_ton=2000, stad_bas_delar=100,
    bygg_ton_per_konto=0.3,     # byggande och underhåll av spelarbyggen
    skepp_ton_vecka=5000,       # Skytteldagens lastrum för bulk
    # --- värld ---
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
# A. Statisk dygnsbudget: vad världen förbrukar och hur många skördare som krävs för att täcka det
# ---------------------------------------------------------------------------------------------
def budget(N, p):
    Hs, Hn = skordare_tillgangliga(N, p)
    tim = N * p["timmar_per_samtidig"]
    konton = N * p["konton_per_samtidig"]
    netto_hog = p["iso_per_dag"] * p["cell_per_iso"] - p["e_skordare"]
    netto_lag = p["lag_brutto"] - p["e_skordare"]
    hog_tak = min(p["hog_platser"], p["reaktor_tak_iso"] / p["iso_per_dag"])
    H = 0.0
    for _ in range(60):  # skördarnas eget slitage beror på hur många som går: iterera till fixpunkt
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
    """Minsta N där megastadens egen energi (grundlast + högrena isotoper) inte längre räcker."""
    lo, hi = 0.0, 50000.0
    if budget(hi, p)["H_lag"] <= 1e-6:
        return float("inf")
    for _ in range(40):
        mid = (lo + hi) / 2
        if budget(mid, p)["H_lag"] > 1e-6:      # 1e-6: flyttalsrester räknas inte som behov
            hi = mid
        else:
            lo = mid
    return hi


def del_a(p):
    rubrik("A1. Dygnsbudget: energi (celler/dygn) och skördare som krävs")
    rad("samtidiga spelare", *NS)
    b = {N: budget(N, p) for N in NS}
    rad("energibehov totalt", *[f"{b[N]['energi']:,.0f}" for N in NS])
    rad("  varav spelande", *[f"{b[N]['spel_energi'] / b[N]['energi']:.0%}" for N in NS])
    rad("  varav megastadens grunddrift", *[f"{b[N]['stad_energi'] / b[N]['energi']:.0%}" for N in NS])
    rad("täcks av Meridian (sigillerat)", *[f"{b[N]['meridian'] / b[N]['energi']:.0%}" for N in NS])
    rad("täcks av spelarkraftverk (osig.)", *[f"{b[N]['osig'] / b[N]['energi']:.0%}" for N in NS])
    rad("skördare: på malm", *[f"{b[N]['H_malm']:,.0f}" for N in NS])
    rad("skördare: på högrena isotoper", *[f"{b[N]['H_hog']:,.0f}" for N in NS])
    rad("skördare: på låggradigt bränsle", *[f"{b[N]['H_lag']:,.0f}" for N in NS])
    rad("skördare som finns: spelare", *[f"{b[N]['Hs']:,.0f}" for N in NS])
    rad("skördare som finns: NPC", *[f"{b[N]['Hn']:,.0f}" for N in NS])
    rad("andel av alla skördare som behövs", *[f"{b[N]['utnyttjande']:.0%}" for N in NS])
    rad("NPC-skördare i arbete (spelare först)", *[f"{b[N]['npc_i_arbete']:.0%}" for N in NS])
    rad("platser för lågbränsle, radie 25 km", *[f"{b[N]['lag_platser']:,.0f}" for N in NS])
    print(f"\nBrytpunkt: megastadens egen energi räcker upp till N = {brytpunkt(p):,.0f} samtidiga spelare.")

    rubrik("A2. Dygnsbudget: malm (ton/dygn), kran mot avlopp")
    rad("samtidiga spelare", *NS)
    rad("malmbehov (alla avlopp)", *[f"{b[N]['malm']:,.0f}" for N in NS])
    kap = {N: (b[N]["Hs"] + b[N]["Hn"] - b[N]["H_hog"] - b[N]["H_lag"]) * p["ton_per_skordare"] for N in NS}
    rad("kapacitet (skördare ej på energi)", *[f"{kap[N]:,.0f}" for N in NS])
    rad("kapacitet / behov", *[f"{kap[N] / b[N]['malm']:.1f}x" for N in NS])
    sk_tim = (p["konton_per_samtidig"] * p["andel_agare"] * p["skordare_per_agare"] * p["skotselgrad"] * 24
              / p["timmar_per_samtidig"])
    print(f"\nSkördartimmar per spelad timme (oberoende av N): {sk_tim:.1f}")

    rubrik("A3. Känslighet: varje antagande halverat och fördubblat")
    print("(brytpunkt = N där megastadens energi tar slut; malm = kapacitet/behov vid N=500)")
    rad("antagande", "brytpunkt x0.5", "brytpunkt x2", "malm x0.5", "malm x2", bredd=16)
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
# B. Världens storlek: täthet på leder och i vildmark
# ---------------------------------------------------------------------------------------------
def del_b(p):
    rubrik("B. Världens storlek och täthet")
    d = p["fart"] * p["restid_min"] / 60
    leder = 3 * d + 3 * d * math.sqrt(3)
    print(f"Megastad till navstad: {d:.1f} km ({p['restid_min']} min i {p['fart']} km/h). "
          f"Huvudleder (tre ekrar och en ring): {leder:.0f} km.")
    npc_led = p["npc_akare"] * p["npc_pa_led"]
    rad("samtidiga spelare", *NS)
    moten = []
    for N in NS:
        tat = (N * p["andel_led"] + npc_led) / leder / 2
        moten.append(60 / (tat * 2 * p["fart"]) if tat else float("inf"))
    rad("möte på huvudled var (min)", *[f"{m:.2f}" for m in moten])
    rad("fordon per km huvudled", *[f"{(N * p['andel_led'] + npc_led) / leder:.1f}" for N in NS])
    for R in (25, 50, 80):
        q = dict(p, radie=R)
        A = yta(q)
        print(f"\nVildmark med radie {R} km ({A:,.0f} km2, {R / p['fart'] * 60:.0f} min från megastaden till kanten):")
        rad("  avstånd till närmaste spelare (km)",
            *[f"{0.5 / math.sqrt(N * p['andel_vild'] / A):.1f}" if N else "-" for N in NS])
        rad("  skördare som finns per km2",
            *[f"{sum(skordare_tillgangliga(N, q)) / A:.2f}" for N in NS])
        rad("  lågbränsleplatser som behövs/finns",
            *[f"{budget(N, q)['H_lag'] / (q['lag_tathet'] * A):.0%}" for N in NS])


# ---------------------------------------------------------------------------------------------
# C. Megastadens kassa: finns en spiral den inte kommer ur?
# ---------------------------------------------------------------------------------------------
def stadskassa(grundlast, konkurs_kapital, dagar=500):
    """Megastaden köper malm, tillverkar, säljer, tar tull och avgifter och har fasta kostnader.
    Dag 100-130: en blockad halverar leveranserna och kassan töms. Kommer handeln tillbaka?"""
    FAST = 30000.0                       # fasta kostnader (grunddrift)
    HYROR = 3000.0
    AVGIFT = 22000.0 if grundlast == 0 else 12000.0   # handelsberoende intäkt vid normal volym
    D, P_REF, C0, MARG, TULL = 4000.0, 3.0, 1.0, 0.6, 0.15
    T, V, mal = 300000.0, D, 300000.0
    serie, konkurser = [], 0
    for dag in range(dagar):
        blockad = 100 <= dag < 130
        if dag == 100:
            T = 0.0
        pris = min(P_REF * 1.5, max(0.0, T) / (10 * D))          # staden bjuder vad kassan tål
        vill = D * max(0.0, min(1.2, (pris - C0) / (P_REF - C0)))  # leverantörer kör om det bär sig
        if blockad:
            vill *= 0.5
        V += 0.15 * (vill - V)
        intakt = (MARG + TULL) * pris * V + AVGIFT * V / D + HYROR + grundlast
        T += intakt - FAST
        if T > mal:
            T -= 0.05 * (T - mal)                                  # överskott blir kontrakt och skottpengar
        if T < 0:
            T = 0.0
            if konkurs_kapital and not blockad:
                T = konkurs_kapital                                # maktskifte: en ny ägare skjuter till kapital
                konkurser += 1
        serie.append((T, V / D))
    aterh = next((d for d in range(130, dagar) if serie[d][1] > 0.9), None)
    return serie, aterh, konkurser


def del_c():
    rubrik("C. Megastadens kassa efter en blockad (dag 100-130: leveranser halverade, kassan tömd)")
    rad("fall", "handel dag 200", "handel dag 499", "kassa dag 499", "åter >90 % dag", "konkurser", bredd=16)
    for namn, gl, kap in (("a) all intäkt beror på handel", 0, 0),
                          ("b) a + maktskifte med nytt kapital", 0, 250000),
                          ("c) grundlast 20 000 (under fasta)", 20000, 0),
                          ("d) c + maktskifte", 20000, 250000),
                          ("e) grundlast = fasta kostnader", 30000, 0)):
        s, a, k = stadskassa(gl, kap)
        rad(namn, f"{s[200][1]:.0%}", f"{s[499][1]:.0%}", f"{s[499][0]:,.0f}", a if a else "aldrig", k, bredd=16)


# ---------------------------------------------------------------------------------------------
# D. Fredlösa lag: växer trycket ur ekonomin utan att ta över?
# ---------------------------------------------------------------------------------------------
def fredlosa(N, patrull_fast, patrull_andel, svar, gomda=False, dagar=728):
    V = 30000.0 + 200.0 * N            # värdet av gods i rörelse (celler/dygn)
    X, LMAX, C, U = 0.35, 0.5, 0.5, 0.03   # exponerad andel, största förlust, byte->kapital, kapitalets förbrukning
    TULL, BETA, LON, KAPPA = 0.15, 0.5, 15.0, 25.0
    jagare = 0.45 * N + 800.0          # jägartimmar per dygn som finns (spelare + NPC-legosoldater)
    K, obs, Lsn = 30000.0, 0.0, 0.0
    logg = []
    for dag in range(dagar):
        sasong = 1.3 if (dag % 56) // 14 == 2 else 1.0        # sommardimma: mer smuggling, sämre sikt
        x = X * sasong
        eskort = 0.0
        if svar:
            x *= 1 - min(0.6, 3 * obs)                          # riskminne: trafiken flyttar till skyddad led
            eskort = 0.3 * V * x * min(1.0, obs / 0.10)         # åkare köper eskort när förlusterna märks
        P = patrull_fast + patrull_andel * TULL * V * (1 - x)   # patruller: fast budget och/eller andel av tullen
        S = U * K
        L = LMAX * S / (S + P + eskort) * V * x
        Lsn += (L - Lsn) / 7
        jakt = 0.0
        if svar:
            pott = BETA * Lsn                                   # skottpengar följer förlusterna
            latt = K / (K + 2 * V) if gomda else 1.0             # få fredlösa i en stor värld är svåra att hitta
            jakt = min(K, KAPPA * latt * jagare * min(1.0, pott / (LON * jagare)))
        K = max(50.0, K + C * L - U * K - jakt)                 # 50: en handfull fredlösa finns alltid kvar
        obs += (L / V - obs) / 7
        logg.append((L / V, S / max(P, 1.0)))
    sist = logg[-112:]
    return (sum(a for a, _ in sist) / 112, max(a for a, _ in sist), max(b for _, b in logg),
            sum(1 for _, b in logg if b > 3) / len(logg))


def del_d():
    rubrik("D. Fredlösa lag: förlust som andel av all handel (medel och topp, sista två årscyklerna)")
    print("svar = riskminne, eskort och skottpengar. 'lätt jakt' = en jägartimme ger lika mycket hur få de\n"
          "fredlösa än är. 'gömda' = få fredlösa i en stor värld är svåra att hitta.")
    for namn, pf, pa, sv, go in (("1) fast patrullbudget, inget svar", 20000, 0.0, False, False),
                                 ("2) fast patrullbudget, svar, lätt jakt", 20000, 0.0, True, False),
                                 ("3) fast patrullbudget, svar, gömda", 20000, 0.0, True, True),
                                 ("4) patruller = halva tullen, inget svar", 0, 0.5, False, False),
                                 ("5) patruller = halva tullen, svar, lätt jakt", 0, 0.5, True, False),
                                 ("6) patruller = halva tullen, svar, gömda", 0, 0.5, True, True)):
        print(namn)
        rad("  samtidiga spelare", *NS)
        r = [fredlosa(N, pf, pa, sv, go) for N in NS]
        rad("  förlust medel", *[f"{a:.1%}" for a, _, _, _ in r])
        rad("  förlust topp", *[f"{b:.1%}" for _, b, _, _ in r])
        rad("  styrka/patrull som mest", *[f"{c:.1f}" for _, _, c, _ in r])
        rad("  andel tid starka nog att ta en nod", *[f"{d:.0%}" for _, _, _, d in r])


# ---------------------------------------------------------------------------------------------
# E. Verket och boet: överlever ett hot med hjärta sin första månad?
# ---------------------------------------------------------------------------------------------
def hot(N, K, g, timmar_per_spelad, efterfragan_per_spelad, pristak, antal=1, dagar=728):
    """Schaefer-modell: ett bestånd D (drönare, djur) växer logistiskt mot K och jagas.
    Jakten styrs av vad bytet är värt: priset stiger när efterfrågan överstiger fångsten, upp till
    ett tak (vad Skytteldagen säljer samma vara för). Fångst per timme faller när beståndet tunnas."""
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
        for _ in range(20):                                    # hitta den ansträngning där jakten precis lönar sig
            fangst = min(D, anstr * fangst_per_tim)
            pris = min(pristak, REF * (ef / fangst if fangst > 0 else pristak))
            lon = pris * fangst_per_tim / (REF * Q * 0.25)     # lönsamt om lika bra som vid kvartsfullt bestånd
            anstr = min(anstr_max, max(0.0, anstr * min(2.0, lon)))
        fangst = min(D, anstr * fangst_per_tim)
        D = max(0.0, D + g * D * (1 - D / Ktot) - fangst)
        if blottat is None and D < 0.1 * Ktot:
            blottat = dag
    return D / Ktot, blottat


def del_e():
    rubrik("E. Hot med hjärta: bestånd efter två år (andel av fullt) och dag då hjärtat ligger blottat (<10 %)")
    print("Varje bestånd börjar halvfullt. Gräns = det spelarantal där efterfrågan på bytet överstiger det\n"
          "beståndet som mest kan återväxa (g*K/4 per dygn).")
    fall = (("Verket: 1 st, 400 drönare", 400, 0.04, 0.03, 0.002, 3.0, 1),
            ("Verket: pristak x10 (ingen import)", 400, 0.04, 0.03, 0.002, 30.0, 1),
            ("Bon: 6 st om 300 djur", 300, 0.05, 0.04, 0.004, 3.0, 6),
            ("Bon: 60 st (värld med radie 80 km)", 300, 0.05, 0.04, 0.004, 3.0, 60))
    rad("samtidiga spelare", *NS[1:])
    for namn, K, g, t, ef, tak, n in fall:
        r = [hot(N, K, g, t, ef, tak, n) for N in NS[1:]]
        rad(namn, *[f"{a:.0%}" for a, _ in r])
        rad("  hjärtat blottat dag", *[b if b is not None else "aldrig" for _, b in r])
        print(f"  gräns: N = {g * K * n / 4 / (9 * ef):,.0f}")


# ---------------------------------------------------------------------------------------------
# F. Två världar: jämnar handeln ut priserna, och töms den fattigare världen?
# ---------------------------------------------------------------------------------------------
def tva_varldar(sA, sB, lastrum, veckor=1040):
    """Två varor (malm, komponenter). Utbud s*p, efterfrågan andel*omsättning*pengar/p i varje värld.
    Skeppet flyttar varje vecka gods från den billigare världen till den dyrare tills prisskillnaden
    är lika med fraktkostnaden, eller lastrummet är fullt. Betalningen går åt andra hållet."""
    M = {"A": 1e6, "B": 1e6}
    s = {"A": sA, "B": sB}
    q = [0.0, 0.0]                      # nettoimport till A av vara 0 och 1 (ton/vecka)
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
            flode += q[g] * (pa + pb) / 2            # A betalar B för sin nettoimport
        flode = max(-0.02 * M["B"], min(0.02 * M["A"], flode))
        M["A"] -= flode
        M["B"] += flode
    slut = [(pris("A", g, q[g]), pris("B", g, -q[g])) for g in (0, 1)]
    return aut, slut, frakt, q, M


def del_f():
    rubrik("F. Två världar: priser före och efter handel, och var pengarna hamnar (efter tjugo år, i jämvikt)")
    fall = (("1) A rik på malm, B på komponenter", {"A": (4.0, 0.5), "B": (1.0, 2.0)}, 400),
            ("2) samma, litet lastrum", {"A": (4.0, 0.5), "B": (1.0, 2.0)}, 40),
            ("3) B rikare på båda varorna", {"A": (1.0, 0.5), "B": (4.0, 2.0)}, 400),
            ("4) B rikare, men mest på komponenter", {"A": (2.0, 0.3), "B": (4.0, 2.0)}, 400))
    for namn, s, last in fall:
        aut, slut, frakt, q, M = tva_varldar(s["A"], s["B"], last)
        print(namn)
        for g, vara in enumerate(("malm", "komponenter")):
            print(f"   {vara:12s} prisgap utan handel {abs(aut[g][0] - aut[g][1]) / min(aut[g]):5.0%}"
                  f"   med handel {abs(slut[g][0] - slut[g][1]) / min(slut[g]):5.0%}"
                  f"   fraktkostnad {frakt[g] / min(slut[g]):4.0%}   import till A {q[g]:7.0f} t/v")
        print(f"   pengar: A {M['A'] / 1e6:.2f} M, B {M['B'] / 1e6:.2f} M")


# ---------------------------------------------------------------------------------------------
# G. Sparande: räcker Meridians intäkter när spelare lägger pengar på hög?
# ---------------------------------------------------------------------------------------------
def del_g(p):
    rubrik("G. Sparande: pengar som läggs på hög måste skapas som energi som aldrig förbrukas")
    print("Om spelare sparar en andel av det de tjänar måste lika många celler laddas utan att förbrukas,\n"
          "annars töms någon annans kassa. Tabellen visar hur många fler skördare på energi det kräver\n"
          "och vilken löpande avgift på förmögenhet (hyra, licens, arrende) som håller högarna stilla.")
    rad("samtidiga spelare", *NS[1:])
    for spar in (0.1, 0.3):
        extra, brytp = [], []
        for N in NS[1:]:
            b = budget(N, p)
            inkomst = b["spel_energi"] * 1.3            # spelarnas omsättning: energin de bränner plus påslag
            extra.append(spar * inkomst / b["energi"])
        q = dict(p, e_spel=p["e_spel"] * (1 + 1.3 * spar))   # sparandet räknat som extra energibehov
        rad(f"sparkvot {spar:.0%}: mer energi måste laddas", *[f"+{e:.0%}" for e in extra])
        print(f"  brytpunkten för megastadens energi flyttas från {brytpunkt(p):,.0f} till {brytpunkt(q):,.0f}")
    print("En hög på två månaders inkomst står still vid en löpande avgift på sparkvot/60 per dygn:\n"
          "0,17 % per dygn vid 10 % sparande, 0,5 % vid 30 %.")


if __name__ == "__main__":
    del_a(P)
    del_b(P)
    del_c()
    del_d()
    del_e()
    del_f()
    del_g(P)
    print("\nklar")
