#!/usr/bin/env python3
"""Strukturer och hantverk på papper (spelkoncept.md avsnitt 10.3 och 7.7).

Körs med:  python3 docs/modell/strukturmodell.py > docs/modell/utdata-struktur.txt   (sista raden "klar")

A. Räcker tio tomträtter till en by på fem hushåll och en stad på tjugofem?
B. Vad kostar elnät mot kassetter, och vad gör elnätet med kassetternas gräns för malmen?
C. Vad håller massproduktionen i schack: verktygsslitage, material, kraft eller efterfrågan?
Alla tal är antaganden. De som finns i ekonomimodell.py läses därifrån. Modellen söker fel i reglernas form.
"""
from ekonomimodell import P, budget

def rubrik(t): print("\n" + "=" * 100 + "\n" + t + "\n" + "=" * 100)

# tomträtter och ström (celler/dygn i drift) per struktur
S = {  # namn: (tomträtter, ström)
 "bostad": (1, 2), "depå": (1, 3), "skördare": (1, P["e_skordare"]), "odling": (1, 5), "vattenverk": (1, 8),
 "verkstad": (2, 10), "fabrik": (3, 0), "laboratorium": (2, 15), "butik": (1, 3), "lager": (1, 2),
 "klinik": (2, 15), "terminal": (1, 10), "kraftverk": (3, 0), "landningsplatta": (2, 10), "kontrollkärna": (2, 20),
 "cantina": (1, 5), "torn": (1, 6),
}
TAK, SKORDARTAK = 10, 3
LINJE_DELAR = 24            # delar per dygn ur en fabrikslinje (en del är ekonomimodellens enhet: 5 ton, 10 celler)
KASSETT = 10                # celler
SILO_DYGN = 1.5             # skördarens silo rymmer så här många dygns uttag
NETTO_BRANSLE = P["lag_brutto"] - P["e_skordare"]   # celler/dygn ur en skördare på låggradigt bränsle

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
    rubrik("A. TOMTRÄTTER: räcker tio per spelare?")
    print(f"{'hushåll':34}{'tomträtter':>11}{'kvar av 10':>12}{'ström/dygn':>12}")
    for n, d in HUSHALL.items():
        print(f"{n:34}{ratt(d):>11}{TAK - ratt(d):>12}{strom(d):>12.0f}")
    by = ["Prospektör", "Bonde", "Hantverkare", "Handlare", "Stridsfolk"]
    eget = sum(ratt(HUSHALL[n]) for n in by)
    print(f"\nBy på fem hushåll, ett av varje: egna strukturer {eget} av {5 * TAK} tomträtter, gemensamt {ratt(BY_GEMENSAMT)}"
          f" -> {eget + ratt(BY_GEMENSAMT)} av {5 * TAK} ({5 * TAK - eget - ratt(BY_GEMENSAMT)} kvar)")
    eget25 = eget * 5
    print(f"Stad på tjugofem hushåll, fem av varje: egna {eget25}, gemensamt {ratt(STAD_GEMENSAMT)}"
          f" -> {eget25 + ratt(STAD_GEMENSAMT)} av {25 * TAK} ({25 * TAK - eget25 - ratt(STAD_GEMENSAMT)} kvar)")
    print("\nMegastadens lokaler räknas mot samma tio: den som har butik (1) och verkstad (2) i megastaden har 7 kvar i vildmarken.")
    print("\nEn person med flera konton:")
    for k in (1, 2, 5):
        print(f"  {k} konton: {k * TAK} tomträtter, {k} hushåll" + ("  -> en by, ensam" if k >= 5 else ""))
    k = P["konton_per_samtidig"]
    for N in (50, 500, 5000):
        konton = N * k
        print(f"  {N:>5} samtidiga = {konton:>6} konton: högst {konton // 5:>5} byar eller {konton // 25:>4} städer om alla bor i en")

def del_b():
    rubrik("B. ELNÄT MOT KASSETTER")
    by = {}
    for n in ("Prospektör", "Bonde", "Hantverkare", "Handlare", "Stridsfolk"):
        for k_, v in HUSHALL[n].items(): by[k_] = by.get(k_, 0) + v
    for k_, v in BY_GEMENSAMT.items(): by[k_] = by.get(k_, 0) + v
    for drift, txt in ((1.0, "fabrikerna går dygnet runt"), (0.33, "fabrikerna går en tredjedel av tiden"), (0.0, "fabrikerna står")):
        last = strom(by, drift)
        kass = last / KASSETT
        bransle = last / NETTO_BRANSLE
        print(f"\nByn på fem hushåll, {txt}: last {last:.0f} celler/dygn")
        print(f"  på kassetter: {kass:.0f} kassetter om dygnet, {last * 7:.0f} celler i veckan till fullt pris, och någon bär dit dem")
        print(f"  på eget kraftverk med låggradigt bränsle ({NETTO_BRANSLE} celler netto per bränsleskördare): {bransle:.1f} bränsleskördare")
        print(f"    byns skördartak: 5 hushåll x {SKORDARTAK} = {5 * SKORDARTAK}; malmskördare i byn: {by['skördare']}; "
              f"kvar till bränsle: {5 * SKORDARTAK - by['skördare']}  -> {'räcker' if bransle <= 5 * SKORDARTAK - by['skördare'] else 'RÄCKER INTE'}")
    delar_dygn = P["slit_skordare"]
    print(f"\nVad strömmen kostar byn per cell:")
    print(f"  kassett: 1,00 cell per cell, plus rundan")
    kost = delar_dygn * (P["e_del"] + 0) / NETTO_BRANSLE
    print(f"  eget kraftverk: {delar_dygn} delar per bränsleskördare och dygn = {delar_dygn * P['e_del']:.1f} celler i tillverkning"
          f" -> {kost:.3f} cell per cell, plus arrende och en tomträtt per bränsleskördare")
    print(f"  -> elnätet kostar omkring {kost:.0%} av kassetterna. Byn tillverkar i praktiken sina egna celler.")

    print("\nElnätet och kassetternas gräns för malmen (ekonomi-och-skala, fynd 11):")
    print(f"{'ägaren besöker var':22}{'drifttid på kassetter':>24}{'på elnät, silon som gräns':>28}{'på elnät med NPC-runda':>26}")
    for besok in (1.5, 3, 7, 14):
        kas = min(1.0, 1.5 / besok); silo = min(1.0, SILO_DYGN / besok)
        print(f"{str(besok) + ' dygn':22}{kas:>24.0%}{silo:>28.0%}{1.0:>26.0%}")
    print("  Kassetten och silon ger samma gräns så länge silon rymmer lika många dygn som kassetterna räcker.")
    print("  En anställd NPC som tömmer silon tar bort gränsen helt: skördaren går jämt.")
    for N in (500, 5000):
        b = budget(N, P)
        full = (b["Hs"] / P["skotselgrad"] + b["Hn"]) * P["ton_per_skordare"] / b["malm"]
        print(f"  {N} samtidiga, alla spelarskördare i jämn drift: malmkapacitet {full:.1f} gånger behovet")

def del_c():
    rubrik("C. MASSPRODUKTION: vad håller den i schack?")
    print(f"En fabrikslinje: {LINJE_DELAR} delar/dygn, {LINJE_DELAR * P['e_del']} celler/dygn, {LINJE_DELAR * P['ton_per_del']} ton/dygn"
          f" (= {LINJE_DELAR * P['ton_per_del'] / P['ton_per_skordare']:.0f} skördares uttag)")
    print(f"\n{'samtidiga':>10}{'behov delar/dygn':>18}{'linjer som behövs':>19}{'hantverkare (5 % av konton)':>29}{'linjer de kan äga (2)':>23}{'överkapacitet':>15}")
    for N in (50, 500, 1500, 5000):
        b = budget(N, P)
        behov = b["delar"]; linjer = behov / LINJE_DELAR
        hv = N * P["konton_per_samtidig"] * 0.05
        print(f"{N:>10}{behov:>18.0f}{linjer:>19.1f}{hv:>29.0f}{hv * 2:>23.0f}{hv * 2 / linjer:>14.0f}x")
    print("\nVerktygsslitaget som broms: en verktygssats kostar 3 delar och räcker K exemplar")
    print(f"{'K':>6}{'påslag på varje exemplar':>28}{'verktygsdelar/dygn vid 500 samtidiga':>40}")
    b = budget(500, P)
    for K in (20, 50, 100, 300):
        print(f"{K:>6}{3 / K:>28.1%}{b['delar'] * 3 / K:>40.0f}")
    print("\nVad en del kostar att göra (celler), med malm till 1 cell per ton:")
    for txt, el in (("på kassetter", 1.0), ("på byns elnät", 0.01)):
        kraft = P["e_del"] * el; malm = P["ton_per_del"] * 1.0; verktyg = (kraft + malm) * 3 / 100
        print(f"  {txt:14}: kraft {kraft:.1f} + malm {malm:.1f} + verktyg {verktyg:.2f} = {kraft + malm + verktyg:.1f}")
    print("\nSpetsen: smalt toleransband mot en ådra som sinar")
    for ton in (2000, 10000, 50000):
        ex = ton * 0.3 / 0.02          # 30 % av ådran håller bandet; ett vapen tar 20 kg av det fina materialet
        print(f"  ådra på {ton:>6} ton, 30 % inom bandet, 20 kg per föremål: {ex:>9.0f} exemplar innan mallen dör")

if __name__ == "__main__":
    del_a(); del_b(); del_c()
    print("\nklar")
