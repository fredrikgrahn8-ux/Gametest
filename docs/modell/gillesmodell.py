#!/usr/bin/env python3
"""Gillet och stadens tjänster på papper (spelkoncept.md avsnitt 10.1, 10.3, 10.4 och 10.6).

Körs med:  python3 -I docs/modell/gillesmodell.py > docs/modell/utdata-gille.txt   (sista raden "klar")

A. Vad en liten stads invånare spenderar, och vad tjänsterna kostar att hålla öppna.
B. Tjänster som en spelare sköter själv: hur ofta är de öppna när kunden kommer?
C. Trösklarna fem och tjugofem hushåll: hur ofta faller en stad under dem på en månad?
D. Gillets avgift: lönar det sig att dela ett stort gille i små?
E. Stöld ur kassan: hur ofta hinner en annan behörig stoppa ett stort uttag?
F. Belägring: hur stor är panten mot det angriparen tjänar?
G. Skördartaket: hur stort gille behövs för att ta alla platser av ett knappt slag?

Alla tal är antaganden. Talen ur de tidigare modellerna står med källa. Modellen söker fel i reglernas form,
inte balansvärden. Den importerar inget ur de andra modellerna, så att den går att köra isolerad.
"""

def rubrik(t): print("\n" + "=" * 100 + "\n" + t + "\n" + "=" * 100)

def binom_minst(n, k, p):
    """Sannolikheten att minst k av n är kvar, när var och en är kvar med sannolikheten p."""
    from math import comb
    return sum(comb(n, i) * p ** i * (1 - p) ** (n - i) for i in range(k, n + 1))

# --- Tal ur de tidigare modellerna -----------------------------------------------------------------
TIMMAR_PER_KONTO = 9 / 6     # ekonomimodell.py: 9 spelade timmar och 6 konton per samtidig spelare
E_SPEL = 12                  # ekonomimodell.py: celler som eldas per spelad timme
OMSATTNING = 1.3             # ekonomimodell.py del G, penningmangd.md: omsättning = 1,3 x energin som eldas
SPEND_TIMME = E_SPEL * OMSATTNING          # 15,6 celler per spelad timme
SPEND_HUSHALL = SPEND_TIMME * TIMMAR_PER_KONTO   # 23,4 celler per hushåll och dygn
NATPRIS = 1 / 3              # spelkoncept 10.3 (beslut efter strukturprövningen): nätström kostar en tredjedel av kassetter
STROM = {"klinik": 15, "neural terminal": 10, "verkstad": 10, "landningsfält": 10}   # strukturmodell.py, celler/dygn
NPC_DYGN = 40                # ekonomimodell.py e_npc_ovrig: vad en övrig NPC-aktör förbrukar per dygn
ARSCYKEL = 56                # penningmangd.md: fyra årstider à 14 dygn (spelkoncept 4.4)
SKORDARTAK = (2, 3)          # spelkoncept 5
HOGRENA_PLATSER = 150        # ekonomimodell.py: skördarplatser på högrena isotoper

# --- Nya antaganden för den här prövningen ---------------------------------------------------------
ANDEL_TILL_TJANSTER = (0.05, 0.10, 0.20)   # andel av invånarnas spenderande som går till stadens tjänster
LONER = (20, 40, 80)                        # en NPC-expedits lön, celler/dygn (40 = vad en NPC-aktör förbrukar)
KVALLSFONSTER = 5                           # timmar: de flesta spelar inom samma kvällsfönster
BORTA_MANAD = (0.05, 0.10, 0.20)            # sannolikheten att ett hushåll inte besöker sin bostad på en månad
NARVARO_DYGN = (0.3, 0.5, 0.8)              # sannolikheten att en behörig loggar in ett visst dygn


def del_a():
    rubrik("A. Vad tjänsterna kostar att hålla öppna dygnet runt, mot vad invånarna spenderar")
    print(f"Ett hushåll spelar {TIMMAR_PER_KONTO:.1f} timmar om dygnet och spenderar {SPEND_TIMME:.1f} celler per timme:"
          f" {SPEND_HUSHALL:.1f} celler om dygnet på allt.")
    print(f"Ett hushåll som spelar dubbelt så mycket spenderar {2 * SPEND_HUSHALL:.1f}.\n")
    print("A1. Fast kostnad per tjänst och dygn, med och utan NPC-expedit (lön 40):")
    print(f"{'tjänst':18}{'ström på nät':>14}{'med expedit':>14}{'utan expedit':>14}")
    for t, s in STROM.items():
        print(f"{t:18}{s * NATPRIS:>14.1f}{s * NATPRIS + NPC_DYGN:>14.1f}{s * NATPRIS:>14.1f}")
    alla_strom = sum(STROM.values()) * NATPRIS
    print(f"{'alla fyra':18}{alla_strom:>14.1f}{alla_strom + 4 * NPC_DYGN:>14.1f}{alla_strom:>14.1f}")

    print("\nA2. Hushåll som behövs för att bära kostnaden, om invånarna lägger en andel av allt de spenderar på tjänsterna")
    print("    (bara invånarnas pengar räknas; besökare och tull är inte med)")
    print(f"{'fall':44}" + "".join(f"{f'{a:.0%} till tjänster':>20}" for a in ANDEL_TILL_TJANSTER))
    for lon in LONER:
        for namn, F in ((f"klinik med expedit, lön {lon}", STROM["klinik"] * NATPRIS + lon),
                        (f"alla fyra med expedit, lön {lon}", alla_strom + 4 * lon)):
            print(f"{namn:44}" + "".join(f"{F / (SPEND_HUSHALL * a):>20.0f}" for a in ANDEL_TILL_TJANSTER))
    for namn, F in (("klinik utan expedit", STROM["klinik"] * NATPRIS), ("alla fyra utan expedit", alla_strom)):
        print(f"{namn:44}" + "".join(f"{F / (SPEND_HUSHALL * a):>20.1f}" for a in ANDEL_TILL_TJANSTER))

    print("\nA3. Vilken lön en stad kan betala en expedit per tjänst (fyra tjänster), om 10 % går till tjänsterna")
    print(f"{'hushåll':>10}{'till tjänster/dygn':>20}{'lön per expedit':>18}{'mot 40 som en NPC förbrukar':>30}")
    for H in (5, 10, 20, 25, 50, 100, 200):
        pott = H * SPEND_HUSHALL * 0.10
        lon = max(0.0, (pott - alla_strom) / 4)
        print(f"{H:>10}{pott:>20.0f}{lon:>18.1f}{lon / NPC_DYGN:>29.0%}")


def del_b():
    rubrik("B. Tjänster som en spelare sköter själv: öppet när kunden kommer?")
    print(f"Var och en spelar {TIMMAR_PER_KONTO:.1f} timmar inom ett kvällsfönster på {KVALLSFONSTER} timmar. Kunden kommer"
          " när hen själv spelar.")
    print("Sannolikheten att minst en av dem som sköter tjänsten är inne när kunden kommer:")
    print(f"{'de som sköter':>14}" + "".join(f"{f'{t} tim/dygn':>14}" for t in (1.5, 3.0)))
    for k in (1, 2, 3, 5, 10):
        rad = ""
        for t in (1.5, 3.0):
            p = min(1.0, t / KVALLSFONSTER)
            rad += f"{1 - (1 - p) ** k:>14.0%}"
        print(f"{k:>14}{rad}")


def del_c():
    rubrik("C. Trösklarna: en bostad räknas som hushåll bara om ägaren varit där den senaste månaden (10.3)")
    print("Sannolikheten att platsen ligger kvar på eller över tröskeln en viss månad:")
    print(f"{'hushåll':>9}{'tröskel':>9}" + "".join(f"{f'{q:.0%} borta en månad':>20}" for q in BORTA_MANAD))
    for H, T in ((5, 5), (6, 5), (7, 5), (8, 5), (10, 5), (25, 25), (27, 25), (30, 25), (33, 25), (40, 25)):
        print(f"{H:>9}{T:>9}" + "".join(f"{binom_minst(H, T, 1 - q):>20.0%}" for q in BORTA_MANAD))
    print("\nHushåll som behövs för att ligga kvar över tröskeln minst elva månader av tolv (92 %):")
    for T in (5, 25):
        rad = []
        for q in BORTA_MANAD:
            H = T
            while binom_minst(H, T, 1 - q) < 11 / 12:
                H += 1
            rad.append(f"{q:.0%} borta: {H}")
        print(f"  tröskel {T:>2}: " + ", ".join(rad))


def del_d():
    rubrik("D. Gillets avgift: växer per medlem, brantare ju större (10.6). Avgift = a x n^k")
    print("a är satt så att en medlem i ett gille på fem betalar 1 % av vad hen spenderar.")
    a_per = 0.01 * SPEND_HUSHALL           # avgift per medlem i ett gille på fem
    print(f"{'k':>4}{'':4}" + "".join(f"{f'n={n}':>12}" for n in (3, 5, 20, 50, 200)) + "   (avgift per medlem, andel av spenderandet)")
    for k in (1.0, 1.5, 2.0):
        a = a_per * 5 / 5 ** k
        print(f"{k:>4.1f}{'':4}" + "".join(f"{a * n ** k / n / SPEND_HUSHALL:>12.1%}" for n in (3, 5, 20, 50, 200)))
    print("\n200 spelare, organiserade på fyra sätt. Total avgift per dygn i celler:")
    print(f"{'k':>4}{'ett gille på 200':>20}{'tio gillen på 20':>20}{'40 gillen på 5':>20}{'50 gillen på 4':>20}")
    for k in (1.0, 1.5, 2.0):
        a = a_per * 5 / 5 ** k
        f = lambda n, m: m * a * n ** k
        print(f"{k:>4.1f}{f(200, 1):>20.1f}{f(20, 10):>20.1f}{f(5, 40):>20.1f}{f(4, 50):>20.1f}")


def del_e():
    rubrik("E. Stöld ur kassan: ett stort uttag dröjer ett dygn och kan stoppas av en annan behörig (10.6)")
    print("Sannolikheten att minst en annan behörig loggar in under dygnet (och ser uttaget, om hen får veta):")
    print(f"{'andra behöriga':>15}" + "".join(f"{f'inne {d:.0%} av dygnen':>22}" for d in NARVARO_DYGN))
    for k in (0, 1, 2, 4, 10):
        print(f"{k:>15}" + "".join(f"{1 - (1 - d) ** k:>22.0%}" for d in NARVARO_DYGN))


def del_f():
    rubrik("F. Belägring: panten är en andel av stadens inkomst under en årscykel (10.4)")
    print("Övre gräns: stadens hela inkomst kommer från invånarna och panten är hela årsinkomsten.")
    print("Tabellen visar panten i dygn av vad angriparens medlemmar tillsammans spenderar.")
    print(f"{'stadens hushåll':>16}{'angripare':>11}{'10 % av invånarnas pengar':>28}{'alla invånarnas pengar':>25}")
    for H in (25, 50, 100):
        for n in (20, 200):
            for_dygn = lambda f: ARSCYKEL * f * H * SPEND_HUSHALL / (n * SPEND_HUSHALL)
            print(f"{H:>16}{n:>11}{for_dygn(0.10):>28.1f}{for_dygn(1.0):>25.1f}")


def del_g():
    rubrik("G. Skördartaket: 2-3 per spelare (5). Hur stort gille behövs för att ta alla platser av ett knappt slag?")
    for platser, namn in ((HOGRENA_PLATSER, "högrena isotoper (ekonomimodellens 150)"), (20, "rika fickor i ett område (20)")):
        print(f"  {namn}: " + ", ".join(f"{-(-platser // t)} medlemmar med tak {t}" for t in SKORDARTAK))


if __name__ == "__main__":
    del_a(); del_b(); del_c(); del_d(); del_e(); del_f(); del_g()
    print("\nklar")
