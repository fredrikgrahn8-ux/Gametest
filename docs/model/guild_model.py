#!/usr/bin/env python3
"""The guild and the town's services on paper (game-concept.md section 10.1, 10.3, 10.4 and 10.6).

Run with:  python3 -I docs/model/guild_model.py > docs/model/output-guild.txt   (last line "done")

A. What the residents of a small town spend, and what it costs to keep the services open.
B. Services that a player runs alone: how often are they open when the customer comes?
C. The thresholds of five and twenty-five households: how often does a town fall below them in a month?
D. The guild's fee: does it pay to split a large guild into small ones?
E. Theft from the treasury: how often does another authorized member manage to stop a large withdrawal?
F. Siege: how large is the bond against what the attacker earns?
G. The harvester cap: how large a guild is needed to take all the sites of a scarce kind?

All numbers are assumptions. The numbers from the earlier models are given with their source. The model looks
for faults in the form of the rules, not balance values. It imports nothing from the other models, so that it
can be run in isolation.
"""

def rubrik(t): print("\n" + "=" * 100 + "\n" + t + "\n" + "=" * 100)

def binom_minst(n, k, p):
    """The probability that at least k of n remain, when each remains with probability p."""
    from math import comb
    return sum(comb(n, i) * p ** i * (1 - p) ** (n - i) for i in range(k, n + 1))

# --- Numbers from the earlier models -----------------------------------------------------------------
TIMMAR_PER_KONTO = 9 / 6     # economy_model.py: 9 hours played and 6 accounts per concurrent player
E_SPEL = 12                  # economy_model.py: cells burned per hour played
OMSATTNING = 1.3             # economy_model.py part G, money-supply.md: turnover = 1.3 x the energy that is burned
SPEND_TIMME = E_SPEL * OMSATTNING          # 15.6 cells per hour played
SPEND_HUSHALL = SPEND_TIMME * TIMMAR_PER_KONTO   # 23.4 cells per household and day
NATPRIS = 1 / 3              # game concept 10.3 (decision after the structure paper test): grid power costs a third of cassettes
STROM = {"klinik": 15, "neural terminal": 10, "verkstad": 10, "landningsfält": 10}   # structure_model.py, cells/day
NPC_DYGN = 40                # economy_model.py e_npc_ovrig: what one other NPC actor uses per day
ARSCYKEL = 56                # money-supply.md: four seasons of 14 days (game concept 4.4)
SKORDARTAK = (2, 3)          # game concept 5
HOGRENA_PLATSER = 150        # economy_model.py: harvester sites on high-purity isotopes

# --- New assumptions for this paper test ---------------------------------------------------------
ANDEL_TILL_TJANSTER = (0.05, 0.10, 0.20)   # share of the residents' spending that goes to the town's services
LONER = (20, 40, 80)                        # an NPC clerk's wage, cells/day (40 = what an NPC actor uses)
KVALLSFONSTER = 5                           # hours: most play within the same evening window
BORTA_MANAD = (0.05, 0.10, 0.20)            # the probability that a household does not visit its home in a month
NARVARO_DYGN = (0.3, 0.5, 0.8)              # the probability that an authorized member logs in on a given day


def del_a():
    rubrik("A. What the services cost to keep open around the clock, against what the residents spend")
    print(f"A household plays {TIMMAR_PER_KONTO:.1f} hours a day and spends {SPEND_TIMME:.1f} cells per hour:"
          f" {SPEND_HUSHALL:.1f} cells a day on everything.")
    print(f"A household that plays twice as much spends {2 * SPEND_HUSHALL:.1f}.\n")
    print("A1. Fixed cost per service and day, with and without an NPC clerk (wage 40):")
    print(f"{'service':18}{'grid power':>14}{'with clerk':>14}{'without clerk':>14}")
    for t, s in STROM.items():
        print(f"{t:18}{s * NATPRIS:>14.1f}{s * NATPRIS + NPC_DYGN:>14.1f}{s * NATPRIS:>14.1f}")
    alla_strom = sum(STROM.values()) * NATPRIS
    print(f"{'all four':18}{alla_strom:>14.1f}{alla_strom + 4 * NPC_DYGN:>14.1f}{alla_strom:>14.1f}")

    print("\nA2. Households needed to carry the cost, if the residents put a share of all they spend on the services")
    print("    (only the residents' money counts; visitors and customs are not included)")
    print(f"{'case':44}" + "".join(f"{f'{a:.0%} to services':>20}" for a in ANDEL_TILL_TJANSTER))
    for lon in LONER:
        for namn, F in ((f"clinic with clerk, wage {lon}", STROM["klinik"] * NATPRIS + lon),
                        (f"all four with clerk, wage {lon}", alla_strom + 4 * lon)):
            print(f"{namn:44}" + "".join(f"{F / (SPEND_HUSHALL * a):>20.0f}" for a in ANDEL_TILL_TJANSTER))
    for namn, F in (("clinic without clerk", STROM["klinik"] * NATPRIS), ("all four without clerk", alla_strom)):
        print(f"{namn:44}" + "".join(f"{F / (SPEND_HUSHALL * a):>20.1f}" for a in ANDEL_TILL_TJANSTER))

    print("\nA3. What wage a town can pay a clerk per service (four services), if 10 % goes to the services")
    print(f"{'households':>10}{'to services/day':>20}{'wage per clerk':>18}{'vs 40 an NPC uses':>30}")
    for H in (5, 10, 20, 25, 50, 100, 200):
        pott = H * SPEND_HUSHALL * 0.10
        lon = max(0.0, (pott - alla_strom) / 4)
        print(f"{H:>10}{pott:>20.0f}{lon:>18.1f}{lon / NPC_DYGN:>29.0%}")


def del_b():
    rubrik("B. Services that a player runs alone: open when the customer comes?")
    print(f"Each plays {TIMMAR_PER_KONTO:.1f} hours within an evening window of {KVALLSFONSTER} hours. The customer comes"
          " when they play themselves.")
    print("The probability that at least one of those who run the service is on when the customer comes:")
    print(f"{'those on duty':>14}" + "".join(f"{f'{t} h/day':>14}" for t in (1.5, 3.0)))
    for k in (1, 2, 3, 5, 10):
        rad = ""
        for t in (1.5, 3.0):
            p = min(1.0, t / KVALLSFONSTER)
            rad += f"{1 - (1 - p) ** k:>14.0%}"
        print(f"{k:>14}{rad}")


def del_c():
    rubrik("C. The thresholds: a home counts as a household only if the owner has been there in the last month (10.3)")
    print("The probability that the town stays at or above the threshold in a given month:")
    print(f"{'households':>9}{'thresh.':>9}" + "".join(f"{f'{q:.0%} away one month':>20}" for q in BORTA_MANAD))
    for H, T in ((5, 5), (6, 5), (7, 5), (8, 5), (10, 5), (25, 25), (27, 25), (30, 25), (33, 25), (40, 25)):
        print(f"{H:>9}{T:>9}" + "".join(f"{binom_minst(H, T, 1 - q):>20.0%}" for q in BORTA_MANAD))
    print("\nHouseholds needed to stay above the threshold at least eleven months out of twelve (92 %):")
    for T in (5, 25):
        rad = []
        for q in BORTA_MANAD:
            H = T
            while binom_minst(H, T, 1 - q) < 11 / 12:
                H += 1
            rad.append(f"{q:.0%} away: {H}")
        print(f"  threshold {T:>2}: " + ", ".join(rad))


def del_d():
    rubrik("D. The guild's fee: grows per member, steeper the larger it is (10.6). Fee = a x n^k")
    print("a is set so that a member of a guild of five pays 1 % of what they spend.")
    a_per = 0.01 * SPEND_HUSHALL           # fee per member in a guild of five
    print(f"{'k':>4}{'':4}" + "".join(f"{f'n={n}':>12}" for n in (3, 5, 20, 50, 200)) + "   (fee per member, share of spending)")
    for k in (1.0, 1.5, 2.0):
        a = a_per * 5 / 5 ** k
        print(f"{k:>4.1f}{'':4}" + "".join(f"{a * n ** k / n / SPEND_HUSHALL:>12.1%}" for n in (3, 5, 20, 50, 200)))
    print("\n200 players, organized in four ways. Total fee per day in cells:")
    print(f"{'k':>4}{'one guild of 200':>20}{'ten guilds of 20':>20}{'40 guilds of 5':>20}{'50 guilds of 4':>20}")
    for k in (1.0, 1.5, 2.0):
        a = a_per * 5 / 5 ** k
        f = lambda n, m: m * a * n ** k
        print(f"{k:>4.1f}{f(200, 1):>20.1f}{f(20, 10):>20.1f}{f(5, 40):>20.1f}{f(4, 50):>20.1f}")


def del_e():
    rubrik("E. Theft from the treasury: a large withdrawal is delayed a day and can be stopped by another authorized member (10.6)")
    print("The probability that at least one other authorized member logs in during the day (and sees the withdrawal, if they are told):")
    print(f"{'other members':>15}" + "".join(f"{f'present {d:.0%} of days':>22}" for d in NARVARO_DYGN))
    for k in (0, 1, 2, 4, 10):
        print(f"{k:>15}" + "".join(f"{1 - (1 - d) ** k:>22.0%}" for d in NARVARO_DYGN))


def del_f():
    rubrik("F. Siege: the bond is a share of the town's income over a year cycle (10.4)")
    print("Upper limit: the town's whole income comes from the residents and the bond is the whole annual income.")
    print("The table shows the bond in days of what the attacker's members spend together.")
    print(f"{'town households':>16}{'attacker':>11}{"10 % of residents' money":>28}{"all residents' money":>25}")
    for H in (25, 50, 100):
        for n in (20, 200):
            for_dygn = lambda f: ARSCYKEL * f * H * SPEND_HUSHALL / (n * SPEND_HUSHALL)
            print(f"{H:>16}{n:>11}{for_dygn(0.10):>28.1f}{for_dygn(1.0):>25.1f}")


def del_g():
    rubrik("G. The harvester cap: 2-3 per player (5). How large a guild is needed to take all the sites of a scarce kind?")
    for platser, namn in ((HOGRENA_PLATSER, "high-purity isotopes (the economy model's 150)"), (20, "rich pockets in an area (20)")):
        print(f"  {namn}: " + ", ".join(f"{-(-platser // t)} members with cap {t}" for t in SKORDARTAK))


if __name__ == "__main__":
    del_a(); del_b(); del_c(); del_d(); del_e(); del_f(); del_g()
    print("\ndone")
