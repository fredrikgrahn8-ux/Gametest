#!/usr/bin/env python3
"""Penningmodell: pengar som är bränsle (spelkoncept.md avsnitt 15, punkt 17; avsnitt 8.2 och 8.4).

Körs med:  python3 -I docs/modell/penningmodell.py > docs/modell/utdata-pengar.txt   (sista raden "klar")

Frågan: tar pengarna slut när världen arbetar hårt, och sparar spelare celler i stället för att använda sin
utrustning? Modellen stegar dygn för dygn genom tre årscykler: ett år att komma i takt, året som prövas och
ett år efter. Den följer laddade celler (sigillerade hos Meridian, osigillerade i spelarkraftverk), celler som
eldas upp, kontokrediter och valvet bakom dem, skeppets nettoflöde på Skytteldagen, hamstrade celler, varor
som tillverkas och en prisnivå ur penningmängden mot varorna.

Alla tal är antaganden, inte mätningar. Energibehovet och kapaciteterna läses ur ekonomimodell.py.
Modellen söker fel i reglernas form, inte balansvärden.

Enhet: celler (1 cell = 1 laddad kWh). Prisnivå P = 1,00 i utgångsläget. P under 1 är deflation (en cell
köper mer), P över 1 är inflation. Cellens värde i varor är 1/P.
"""
import os
import sys

sys.dont_write_bytecode = True                                   # ingen __pycache__ bredvid modellerna
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # så att python3 -I hittar ekonomimodell.py
from ekonomimodell import P as E, budget, yta  # noqa: E402

A = dict(
    # --- tid ---
    ar=56,                  # dygn per årscykel: åtta veckor, två per årstid (spelkoncept 4.4)
    sasong=(0.85, 1.05, 1.00, 1.10),  # aktivitet vinter, vår, sommar, höst; medel 1,0. Mitt antagande ur 4.4:
                            # vintern stänger pass, våren och hösten är dyr frakt och "sista chansen att fylla lagren"
    # --- förbrukning ---
    nat_andel=0.10,         # andel av energin som går genom byars elnät och inte som celler (10.3). Mitt antagande
    pasl=0.30,              # omsättning = 1,3 x energin som bränns (ekonomimodell.py del G: "energin plus påslag")
    eps=0.30,               # bränt svarar på cellens värde: 1 % dyrare energi ger 0,3 % mindre bränt.
                            # Mitt antagande (verklig energi på kort sikt: 0,1-0,3)
    cykel=7,                # dygn från bränsle till såld vara (kassett 1,5 dygn, sedan frakt och försäljning). Mitt antagande
    parkera=0.5,            # andel utrustning som parkeras de dygn då drift ger förlust. Mitt antagande
    # --- pengar ---
    kassa_dagar=21,         # alla håller tillsammans pengar för så här många dygns omsättning. Mitt antagande
                            # (del G i ekonomimodell.py räknar med en hög på två månaders inkomst för den som sparar)
    konto_andel=0.5,        # andel av pengarna som är kontokrediter (8.2: staden betalar med konto). Mitt antagande
    tackning=1.0,           # celler i Meridians valv per kontokredit. Konceptet säger det inte uttryckligen (se texten)
    prisfart=0.3,           # priserna går 30 % av vägen mot jämvikt per dygn. Mitt antagande
    varor_minne=14,         # pengarna mäts mot varorna i snitt över en årstid (14 dygn), inte mot dagens. Mitt antagande:
                            # ingen håller mindre pengar för att vintern är lugn
    # --- laddning ---
    eta=2.0,                # laddningen svarar på cellens värde: 1 % mer värd cell ger 2 % mer laddat, upp till
                            # kapaciteten (isotopbrytare och kraftverk kör mer när det lönar sig). Mitt antagande
    hog_kap=min(E["hog_platser"], E["reaktor_tak_iso"] / E["iso_per_dag"]) * E["iso_per_dag"] * E["cell_per_iso"],
                            # Meridians laddning i en ny värld: 150 platser x 10 isotoper x 100 celler = 150 000/dygn
                            # (ekonomimodell.py: hog_platser, iso_per_dag, cell_per_iso)
    marginal=1 / 0.85 - 1,  # utbyggd megastad har 18 % mer kapacitet än medelbehovet: nytt reaktorsteg vid 85 %
                            # utnyttjande (ekonomimodell2.py, UTLOSARE)
    osig_platser=E["lag_tathet"] * yta(E),   # 982 platser för låggradigt bränsle, radie 25 km (ekonomimodell.py)
    osig_netto=E["lag_brutto"] - E["e_skordare"],  # 40 celler/dygn per plats (ekonomimodell.py)
    navstad_vid=1500, navstad_yta=0.35,      # varje 1 500:e spelare ger en navstad som vidgar ytan (ekonomimodell2.py)
    osig_fullt_vid=1000,    # spelarkraftverken är fullt utbyggda vid 1 000 samtidiga, i proportion under. Mitt antagande
    osig_nyttj=0.5,         # spelarkraftverk går till hälften vid normalt cellvärde (dyrare att ladda). Mitt antagande
    osig_skala=1.0,         # 1 = med osigillerad laddning, 0 = utan
    # --- skeppet ---
    skepp_varde=30000,      # Skytteldagens handel åt vardera hållet, celler/vecka: 5 000 ton bulk (ekonomimodell.py)
                            # x 3 celler/ton (ekonomimodell.py del C), gånger två för gods som inte är bulk. Mitt antagande
    skepp_sving=0.5,        # största nettoflöde av celler med skeppet, andel av handeln. Mitt antagande
    skepp_svar=2.5,         # taket nås vid 20 % prisskillnad mot klustret (8.4: "priserna lutar mot obalansen")
    skepp_netto=0.0,        # fast nettoflöde per vecka, andel av handeln (negativt = pengar lämnar världen)
    # --- förslag som prövas (inte i konceptet) ---
    reserv_dagar=10,        # politik 'reserv': Meridian lagrar laddade celler för så här många dygns förbrukning,
                            # laddade med ledig kapacitet under lugna årstider. Ägarens beslut (spelkoncept 8.2)
    # --- utbyggnad (del H) ---
    steg=50000,             # ett reaktorsteg: celler/dygn (ekonomimodell2.py, PROJEKT_CELLER)
    byggtid=21,             # dygn från beslut till drift (ekonomimodell2.py, BYGGTID_MIN); ett steg i taget (4.5)
    bygg_vid=0.85,          # nytt steg när behovet är 85 % av kapaciteten (ekonomimodell2.py, UTLOSARE)
    bygg_snitt=56,          # behovet mäts som snitt över en årscykel, så att årstiderna inte bygger. Mitt antagande
    malpase=False,          # alternativ: ett steg som inte behövs (snittet under 85 % utan det) läggs i malpåse,
                            # prövas en gång per årscykel; att ta det i drift igen tar byggtiden. Inte i konceptet
    upptag=False,           # alternativ: när pengarna är fler än priset behöver tar Meridian celler till lagret
                            # (betalar ut mindre), och lagret används före ny laddning. Inte i konceptet
)

NS = (50, 5000)
SASONG_NAMN = ("vinter", "vår", "sommar", "höst")


def rubrik(t):
    print("\n" + "=" * 100 + "\n" + t + "\n" + "=" * 100)


def rad(*celler, bredd=11, forsta=36):
    print("".join(str(c).rjust(bredd) if i else str(c).ljust(forsta) for i, c in enumerate(celler)))


def grund(N, a, e=E):
    """Utgångsläget vid N samtidiga spelare och P = 1."""
    b = budget(N, e)
    B0 = max(0.0, b["energi"] - e["grundlast"]) * (1 - a["nat_andel"])   # grundlasten är ström direkt, inga celler
    nav = int(N // a["navstad_vid"])
    capU = (a["osig_platser"] * a["osig_netto"] * (1 + a["navstad_yta"] * nav)
            * min(1.0, N / a["osig_fullt_vid"]) * a["osig_skala"])
    QU0 = a["osig_nyttj"] * capU
    QM0 = B0 - QU0
    capM = max(a["hog_kap"], QM0 * (1 + a["marginal"]))
    return dict(B0=B0, QU0=QU0, QM0=QM0, capU=capU, capM=capM, M0=a["kassa_dagar"] * (1 + a["pasl"]) * B0,
                spelar=b["spel_energi"] / b["energi"])


def sim(N, a, fall=(), politik="pris", spar=0.0, e=E, ar_antal=3, bygg=None, spar_ar=None, uttag_ar=None):
    """Tre årscykler. fall: 'dubbel' (hösten dubbel aktivitet: dubbelt bränsle och dubbelt med varor),
    'belagring' (hösten dubbelt bränsle, inga fler varor), 'blockad' (Meridian laddar inget dygn 14-27).
    politik: 'pris' (laddningen svarar på cellens värde), 'monopol' (Meridian laddar lika mycket vad som händer),
    'malpris' (Meridian laddar för att hålla P = 1), 'reserv' (malpris och ett lager laddade celler),
    'fiat' (jämförelse: det som eldas ersätts samma dygn, som om pengarna inte vore bränsle).
    spar: andel av spelarnas inkomst som läggs på hög som celler.
    Fallen och sparandet gäller år 2 (dygn 56-111) och, för sparandet, även år 3.
    bygg: None (fast kapacitet), 'bränt' (nytt reaktorsteg när det som eldas når 85 % av kapaciteten),
    'laddat' (när det Meridian vill ladda, sparande och rättelse mot priset inräknat, når 85 %) eller
    'sparat' (det som eldas plus det som sparas, utan rättelsen). spar_ar = (första, sista) år med
    sparande; uttag_ar = (första, sista) år då högen tas ut igen, jämnt fördelat."""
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
    Sr = 0.0                                                    # Meridians lager av laddade celler (inga pengar)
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
        # --- parkera: lönar det sig att köra en cykel om prisfallet fortsätter som senaste cykeln? ---
        park, parkdag = 0.0, False
        if d >= a["cykel"]:
            avk = (1 + m) * P / Ph[d - a["cykel"]] - 1
            if avk < 0:
                park, parkdag = a["parkera"], True
        B_vill = B0 * akt * P ** a["eps"] * (1 - park)
        # --- laddning ---
        if politik == "fiat":   # jämförelse: pengar som inte är bränsle (bränslet köps, pengarna går runt)
            QM = max(0.0, B_vill - min(capU, QU0 * v ** a["eta"]))
        elif politik == "pris":
            QM = min(capM, QM0 * v ** a["eta"])
        elif politik == "monopol":
            QM = QM0
        else:  # malpris: ersätt gårdagens bränsle och rätta mot pengamängden som behövs vid P = 1
            vill = max(0.0, B_ig - QU_ig + Hf_ig + 0.15 * (h * Yref - (Cs + Cu + K)))
            QM = min(capM, vill)
        blockad = stress and "blockad" in fall and 14 <= dag < 28
        if blockad and politik != "fiat":
            QM = 0.0
        if politik == "reserv":
            ut = min(Sr, vill - QM)                              # lagret släpps när reaktorerna inte räcker
            Sr -= ut
            if a["upptag"]:                                      # ett lager över målet används före ny laddning
                anv = min(max(0.0, Sr - a["reserv_dagar"] * B0), QM)
                Sr -= anv
            if not blockad:
                Sr += min(capM - QM, a["reserv_dagar"] * B0 - Sr)   # ledig kapacitet fyller lagret
            QM += ut
        QU = min(capU, QU0 * v ** a["eta"])
        # --- utbyggnad: ett steg i taget, beslut när årssnittet av behovet når 85 % av kapaciteten ---
        if bygg:
            if bygg == "laddat":          # det Meridian vill ladda: bränsle, sparande och rättelse mot priset
                matt_bygg.append(vill)
            elif bygg == "sparat":        # bara bränsle och sparande, inte rättelsen efter en kris
                matt_bygg.append(max(0.0, B_ig - QU_ig + Hf_ig))
            else:                         # 'bränt': bara det som eldas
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
        # --- förbrukning: osigillerat eldas först (det går inte att sätta in) ---
        # uttag från konto om kontanterna inte räcker
        brist = max(0.0, B_vill - (Cs + Cu))
        if brist > 0:
            w = min(brist, K, R)
            K -= w; R -= w; Cs += w
        B = min(B_vill, Cs + Cu)
        fran_u = min(Cu, B)
        Cu -= fran_u
        Cs -= B - fran_u
        # --- skeppet, en gång i veckan ---
        skepp = 0.0
        if dag % 7 == 6:
            V = a["skepp_varde"]
            skepp = max(-a["skepp_sving"] * V, min(a["skepp_sving"] * V, a["skepp_svar"] * (1 - P) * V))
            if stress or ar == 2:
                skepp += a["skepp_netto"] * V
            skepp = max(skepp, -Cs)
            Cs += skepp
        # --- varor ---
        Ypot = (1 + m) * B0 * akt_y
        Y = Ypot * (B / (B0 * akt)) ** (1 / (1 + m)) if B > 0 else 0.0   # energins andel av kostnaden: 1/1,3
        # --- hamstring: spelarnas sparande läggs på hög som celler ---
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
        # --- banken: håll konto_andel av pengarna på konto ---
        kontant = Cs + Cu
        mal = (1 - a["konto_andel"]) * (kontant + K)
        otackt = False
        if kontant < mal:
            w = min(mal - kontant, K, R)
            if w < mal - kontant - 1e-6:
                otackt = True
            K -= w; R -= w; Cs += w
        elif kontant > mal:
            dep = min(kontant - mal, Cs)                         # bara sigillerat kan sättas in
            Cs -= dep; K += dep; R += dep
        if R > a["tackning"] * K:                               # Meridian använder insatta celler utöver täckningen
            Cs += R - a["tackning"] * K
            R = a["tackning"] * K
        # --- upptag: Meridian tar överskottet av celler till lagret ---
        if politik == "reserv" and a["upptag"]:
            ta = min(Cs, max(0.0, 0.15 * (Cs + Cu + K - h * Yref)))
            Cs -= ta; Sr += ta
        # --- prisnivå ---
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
    """Håller: P inom 0,85-1,15 hela året och ingen dag då det lönar sig att parkera.
    Nej: P under 0,70 eller över 1,43, en parkeringsdag, eller P mer än 10 % från 1 vid slutet av året efter.
    Delvis: allt däremellan."""
    if r["park"] > 0 or r["Pmin"] < 0.70 or r["Pmax"] > 1.43 or abs(r["Pefter"] - 1) > 0.10:
        return "Nej"
    if r["Pmin"] >= 0.85 and r["Pmax"] <= 1.15:
        return "Håller"
    return "Delvis"


def pct(x):
    return "0%" if abs(x) < 0.005 else f"{x:.0%}"


def tal(x):
    return f"{x:,.0f}".replace(",", " ")


FALL = (
    ("a) grundfall: bara årstiderna", (), "pris", 0.0, {}),
    ("b) hösten dubbel aktivitet", ("dubbel",), "pris", 0.0, {}),
    ("c) belägring: dubbelt bränsle, inga varor", ("belagring",), "pris", 0.0, {}),
    ("d) blockad: Meridian stilla 14 dygn", ("blockad",), "pris", 0.0, {}),
    ("e) hamstring: en tredjedel av inkomsten", (), "pris", 1 / 3, {}),
    ("f) skeppet tar ut 20 % av handeln", (), "pris", 0.0, {"skepp_netto": -0.2}),
)


def del_a(a):
    rubrik("A. Utgångsläget (P = 1, medelaktivitet)")
    rad("samtidiga spelare", *NS, bredd=14)
    gs = {N: grund(N, a) for N in NS}
    rad("celler som eldas upp per dygn", *[tal(gs[N]["B0"]) for N in NS], bredd=14)
    rad("  laddas hos Meridian (sigillerat)", *[tal(gs[N]["QM0"]) for N in NS], bredd=14)
    rad("  laddas i spelarkraftverk (osig.)", *[tal(gs[N]["QU0"]) for N in NS], bredd=14)
    rad("Meridians kapacitet per dygn", *[tal(gs[N]["capM"]) for N in NS], bredd=14)
    rad("  utnyttjad", *[pct(gs[N]["QM0"] / gs[N]["capM"]) for N in NS], bredd=14)
    rad("spelarkraftverkens kapacitet", *[tal(gs[N]["capU"]) for N in NS], bredd=14)
    rad("största laddning / förbrukning", *[f"{(gs[N]['capM'] + gs[N]['capU']) / gs[N]['B0']:.2f}x" for N in NS], bredd=14)
    rad("penningmängd (celler och konton)", *[tal(gs[N]["M0"]) for N in NS], bredd=14)
    rad("  räcker så många dygns förbrukning", *[f"{gs[N]['M0'] / gs[N]['B0']:.0f}" for N in NS], bredd=14)
    rad("skeppets största nettoflöde / dygn", *[tal(a["skepp_sving"] * a["skepp_varde"] / 7) for N in NS], bredd=14)
    rad("  som andel av förbrukningen", *[pct(a["skepp_sving"] * a["skepp_varde"] / 7 / gs[N]["B0"]) for N in NS], bredd=14)
    rad("spelarnas andel av energin", *[pct(gs[N]["spelar"]) for N in NS], bredd=14)


def del_b(a):
    rubrik("B. Ett år i grundfallet, årstid för årstid (celler per årstid; P vid årstidens slut)")
    for N in NS:
        g, logg = sim(N, a)
        print(f"\nN = {N}")
        rad("årstid", "aktivitet", "laddat sig.", "laddat osig.", "eldat", "skepp netto", "penningmängd", "P", bredd=13, forsta=10)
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
    rubrik("C. Påfrestningarna, år 2 (Meridian laddar mer när cellen är värd mer, med osigillerad laddning)")
    print("P min/max under året; P slut = sista dygnet; P efter = ett år senare; förlust = varor som inte blev av;\n"
          "deflation = största prisfall på en vecka; parkera = dygn då drift ger förlust; laddat max = Meridians\n"
          "största dygnsladdning mot utgångsläget.")
    for N in NS:
        print(f"\nN = {N}")
        rad("fall", "P min", "P max", "P slut", "P efter", "förlust", "deflation", "parkera", "laddat max", "utslag",
            bredd=10, forsta=40)
        for namn, fall, pol, spar, extra in FALL:
            r = kor_fall(a, N, fall, pol, spar, extra)
            rad(namn, f"{r['Pmin']:.2f}", f"{r['Pmax']:.2f}", f"{r['Pslut']:.2f}", f"{r['Pefter']:.2f}",
                pct(r["forlust"]), pct(r["defl"]), r["park"], f"{r['QMmax']:.2f}x", bedom(r), bredd=10, forsta=40)
    rubrik("C2. Flöden under året som prövas (celler per år)")
    for N in NS:
        print(f"\nN = {N}")
        rad("fall", "laddat sig.", "laddat osig.", "eldat", "skepp netto", "hamstrat", "pengar start", "pengar slut",
            bredd=13, forsta=40)
        for namn, fall, pol, spar, extra in FALL:
            r = kor_fall(a, N, fall, pol, spar, extra)
            rad(namn, tal(r["laddat_s"]), tal(r["laddat_u"]), tal(r["bränt"]), tal(r["skepp"]), tal(r["hog"]),
                tal(r["M0"]), tal(r["M1"]), bredd=13, forsta=40)


def del_d(a):
    rubrik("D. Ankaret: svarar laddningen när cellen blir mer värd? (P min / P efter ett år / förlust)")
    hog = E["e_skordare"] / (E["iso_per_dag"] * E["cell_per_iso"])
    lag = E["e_skordare"] / E["lag_brutto"]
    print(f"Energin det kostar att ladda en cell (ekonomimodell.py): högrena isotoper {hog:.0%}, låggradigt bränsle\n"
          f"{lag:.0%}, plus arbete och slitage. En sigillerad cell kostar alltså en bråkdel av vad den är värd: hur mycket\n"
          "som laddas är Meridians beslut, inte en kostnad som ankrar.\n"
          "pris = laddningen följer cellens värde upp till kapaciteten (konceptets tanke);\n"
          "monopol = Meridian laddar lika mycket vad som händer; malpris = Meridian laddar för att hålla P = 1;\n"
          f"reserv = malpris och ett lager på {a['reserv_dagar']} dygns förbrukning, fyllt med ledig kapacitet;\n"
          "ej bränsle = jämförelse där det som eldas ersätts samma dygn: det som återstår är varornas egen effekt.")
    for N in NS:
        print(f"\nN = {N}")
        rad("fall", "pris", "pris utan osig", "monopol", "monopol u. osig", "malpris", "reserv", "ej bränsle",
            bredd=16, forsta=30)
        for namn, fall, _, spar, extra in FALL[1:5]:
            ut = []
            for pol, osig in (("pris", 1), ("pris", 0), ("monopol", 1), ("monopol", 0), ("malpris", 1),
                              ("reserv", 1), ("fiat", 1)):
                r = kor_fall(a, N, fall, pol, spar, dict(extra, osig_skala=osig))
                ut.append(f"{r['Pmin']:.2f}/{r['Pefter']:.2f}/{pct(r['forlust'])}")
            rad(namn[:30], *ut, bredd=16, forsta=30)


def del_e(a):
    rubrik("E. Kontokrediterna: valvet under blockaden (N = 5 000 och 50)")
    print("täckning = celler i Meridians valv per kontokredit. Dygn utan täckning = dygn då någon som vill ta ut\n"
          "celler inte får dem.")
    rad("täckning", "N", "krediter slut", "celler i valv", "valv min", "dygn utan täckn.", "P min", bredd=16, forsta=12)
    for t in (1.0, 0.5, 0.2):
        for N in NS:
            q = dict(a, tackning=t)
            g, logg = sim(N, q, ("blockad",))
            r = matt(g, logg)
            rad(f"{t:.1f}", N, tal(r["K1"]), tal(r["R1"]), tal(r["Rmin"]), r["otackt"], f"{r['Pmin']:.2f}",
                bredd=16, forsta=12)


def del_f(a):
    rubrik("F. Parkerar en spelare sin utrustning? Tröskeln mot det största prisfallet på en cykel")
    m = a["pasl"]
    print(f"Drift lönar sig så länge priserna faller mindre än påslaget per cykel: {m:.0%} på {a['cykel']} dygn,\n"
          f"det vill säga ett prisfall på {m / (1 + m):.0%} på en vecka. Största veckofall i fallen ovan:")
    rad("fall", *[f"N = {N}" for N in NS], bredd=12, forsta=40)
    for namn, fall, pol, spar, extra in FALL:
        rad(namn, *[pct(kor_fall(a, N, fall, pol, spar, extra)["defl"]) for N in NS], bredd=12, forsta=40)
    for pol in ("monopol",):
        for namn, fall, _, spar, extra in FALL[1:5]:
            rad(namn[:30] + ", monopol", *[pct(kor_fall(a, N, fall, pol, spar, dict(extra, osig_skala=0))["defl"])
                                            for N in NS], bredd=12, forsta=40)
    print("(raderna med monopol är utan osigillerad laddning)")


VARIERA = (
    ("kassa_dagar", "pengar som hålls, dygns omsättning"),
    ("eps", "bränt svarar på värdet"),
    ("eta", "laddning svarar på värdet"),
    ("marginal", "Meridians marginal över medelbehov"),
    ("hog_kap", "Meridians kapacitet i ny värld"),
    ("osig_skala", "spelarkraftverkens kapacitet"),
    ("pasl", "påslag (vinst per cykel)"),
    ("skepp_varde", "skeppets handel"),
    ("prisfart", "hur fort priserna rör sig"),
    ("nat_andel", "andel energi via elnät"),
    ("konto_andel", "andel pengar på konto"),
    ("cykel", "dygn per cykel"),
    ("sasong", "årstidernas utslag"),
    ("e_spel", "energi per spelad timme (ekonomimodell)"),
)
KOLL = (("50 dubbel", 50, ("dubbel",), 0.0, "pris"), ("50 blockad", 50, ("blockad",), 0.0, "pris"),
        ("5000 dubbel", 5000, ("dubbel",), 0.0, "pris"), ("5000 belägr.", 5000, ("belagring",), 0.0, "pris"),
        ("5000 blockad", 5000, ("blockad",), 0.0, "pris"), ("5000 hamstr.", 5000, (), 1 / 3, "pris"),
        ("5000 d. reserv", 5000, ("dubbel",), 0.0, "reserv"), ("5000 b. reserv", 5000, ("blockad",), 0.0, "reserv"))


def del_g(a):
    rubrik("G. Känslighet: varje antagande halverat och fördubblat (P min under året och utslaget: H/D/N)")
    print("H = Håller, D = Delvis, N = Nej (regeln i bedom()). 'reserv' är förslaget med ett lager laddade celler.")
    rad("antagande", "faktor", *[k[0] for k in KOLL], bredd=15, forsta=36)

    def en(q, e):
        ut = []
        for _, N, fall, spar, pol in KOLL:
            g, logg = sim(N, q, fall, pol, spar, e)
            r = matt(g, logg)
            ut.append(f"{r['Pmin']:.2f} {bedom(r)[0]}")
        return ut

    rad("grundvärden", "1", *en(a, E), bredd=15, forsta=36)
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
# H. Omräkning efter ägarens beslut: prisregel, lager, full täckning, och utbyggnad som räknar laddningen
# ---------------------------------------------------------------------------------------------
AR_H, SPAR_AR = 10, (1, 4)      # år 0 att komma i takt, sparande år 1-4, år 5-9 efter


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
    rubrik("H. Omräkning efter ägarens beslut: utbyggnaden räknar också det som laddas till pengar")
    print("Alla fyra reglerna: Meridian laddar för att hålla P = 1, ett lager på 10 dygns förbrukning, full täckning\n"
          "av kontokrediter, och nytt reaktorsteg (50 000 celler/dygn, 21 dygn, ett i taget) när årssnittet av det\n"
          "Meridian vill ladda når 85 % av kapaciteten. 'bränt' = den gamla regeln, som bara räknar det som eldas.\n"
          f"År 0 kommer i takt, spelarna sparar år {SPAR_AR[0]}-{SPAR_AR[1]} och slutar sedan. Högen ligger kvar.")
    print("\nH1. Prisnivåns bana: snitt-P per år")
    rad("N, regel, sparkvot", *[f"år {y}" for y in range(AR_H)], "P min", "dygn<0,95", "steg", bredd=10, forsta=24)
    for N in NS:
        for bygg in ("bränt", "laddat"):
            for spar in (1 / 6, 1 / 3, 1 / 2):
                r = sparkorning(N, a, spar, bygg)
                rad(f"{N} {bygg} {spar:.2f}", *[f"{x:.2f}" for x in r["bana"]], f"{r['Pmin']:.2f}", r["under"],
                    r["stegmax"], bredd=10, forsta=24)
    print("\nH2. Byggtiden, N = 5 000, ny regel: P min / dygn under 0,95 / lagrets lägsta (andel av målet)")
    rad("byggtid", "spar 1/6", "spar 1/3", "spar 1/2", bredd=20, forsta=12)
    for bt in (21, 42, 60):
        ut = []
        for spar in (1 / 6, 1 / 3, 1 / 2):
            r = sparkorning(5000, dict(a, byggtid=bt), spar, "laddat")
            ut.append(f"{r['Pmin']:.2f} / {r['under']} / {pct(r['lager'])}")
        rad(f"{bt} dygn", *ut, bredd=20, forsta=12)
    print("\nH3. Överbygger regeln? N = 5 000. Steg byggda, steg kvar år 9, kapacitet använd år 9 (före sparandet: 85 %),\n"
          "och P max när högen tas ut igen under år 5. Alternativ: malpåse lägger ett steg som inte behövs i malpåse;\n"
          "upptag låter Meridian ta överskottet av celler till lagret när priserna stiger. ('sparat', i H4, ger\n"
          "samma tal här som den nya regeln.)")
    rad("variant", "sparkvot", "steg", "steg kvar", "använd år 9", "P max, uttag", "P min", bredd=13, forsta=30)
    for namn, bygg, extra in (("ny regel", "laddat", {}),
                              ("ny regel + malpåse", "laddat", {"malpase": True}),
                              ("ny regel + upptag", "laddat", {"upptag": True}),
                              ("ny regel + malpåse + upptag", "laddat", {"malpase": True, "upptag": True})):
        for spar in (1 / 6, 1 / 3, 1 / 2):
            q = dict(a, **extra)
            r = sparkorning(5000, q, spar, bygg)
            ru = sparkorning(5000, q, spar, bygg, uttag=(5, 5))
            rad(namn, f"{spar:.2f}", r["stegmax"], r["steg"], pct(r["nyttj"]), f"{ru['Pmax']:.2f}", f"{r['Pmin']:.2f}",
                bredd=13, forsta=30)
    print("\nH4. Inget blev sämre? Vanligt år, belägring, blockad och dubbel skörd med de tre besluten (fast kapacitet)\n"
          "och med alla fyra. P min / P max / P efter ett år / parkeringsdygn / steg byggda / kapacitet använd år 5.\n"
          "'sparat' = alla fyra, men utbyggnaden mäter bränsle och sparande utan rättelsen efter en kris.")
    rad("fall", "N", "tre beslut", "alla fyra", "alla fyra, 'sparat'", "utslag", bredd=26, forsta=22)
    for N in NS:
        for namn, fall in (("vanligt år", ()), ("belägring", ("belagring",)), ("blockad", ("blockad",)),
                           ("dubbel skörd (avsedd)", ("dubbel",))):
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
    print("\nklar")
