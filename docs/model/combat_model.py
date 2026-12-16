#!/usr/bin/env python3
"""Combat model on paper for the game concept (sections 3.7, 7.1 and 7.3; items 15 and 16 in section 15).

Run with:  python3 docs/model/combat_model.py      (standard library only; the last line is "done")

All numbers are assumptions. The model tests the structure: how long a battle lasts, whether any set wins
everywhere, whether any weapon is never the right choice, and what the helmet, the clump and 50 % better gear do.
It works with expected values (no chance), a single distance between two sides and no terrain beyond cover.
"""
import itertools, math

DT = 0.25
VADER = {"klart": (1.0, 800), "dimma": (0.5, 200), "storm": (0.3, 100)}   # lock rate, longest lock distance (m)
KLASS = {"lätt": dict(drakt=50, fart=6.0, sig=0.6), "medel": dict(drakt=90, fart=5.0, sig=1.0),
         "tung": dict(drakt=150, fart=3.5, sig=1.5)}
KROPP = 50
LASFART = 0.20            # lock per second against signature 1 within 150 m in clear weather
# The nine decisions after the first paper test, which can be switched on and off one at a time:
#  talig   the suit takes more and cover protects more (medium: about 27 s in cover, 10 s in the open vs a carbine)
#  tak     the signature sets the lock's ceiling   salva  shots at one who has not locked back do 50 % more
#  tapp    one who is hit loses lock               stopp  suppressing fire (carbine, machine gun) stops Rush
#  oppen   open ground under full lock costs       avstand  short weapons do nothing beyond their distance
TALIG = 3.0               # the suit's measure after the second decision: medium takes about 55 s in cover, 20 s in the open (was 1.22)
VARN_ENKEL = 0.50         # basic helmet warns at 50 % lock (was 0.80)
ALLA = {"talig", "tak", "salva", "tapp", "stopp", "oppen", "avstand"}
REGLER = set()
KORTA = {"pistol", "kpist", "hagel", "puls", "pilgevar"}
# Proposed counterweights that are rules for everyone, not exceptions on single abilities (tested in part K):
#  varme      everything fired and every rush heats the suit; heat is signature, and an overheated suit must cool
#  hantering  every weapon has a handling time from the wearer stopping to full effect
#  rorelse    one who moves in the open is locked 2.5 times faster and the lock's ceiling is raised
#  narzon     within 3 m trackers follow badly: all firearms except the pistol get at most 30 % lock
# The decisions after the second rerun (tested in part L):
#  varme      as above, with VARMESKALA softening the numbers
#  beredskap  one who has stood still for two seconds holds a prepared lock (60 %) against one who moves into the
#             weapon's range, and Rush does not break that lock
#  skarande   blade and power tool: 40 % of the damage goes past the suit
#  samverkan  what a mixed group has according to the concept: the Medic repairs 8 suit/s on the most damaged,
#             and one who has Mark shares 70 % of their lock with the group
#  gradvis    heat does not stop the weapon but lowers its effect gradually, down to 40 % at full heat (tested in part M)
VARMESKALA = 1.0
FORBI = 0.4               # share of cutting damage that goes past the suit
VARME = dict(klinga=0, kraftverktyg=.03, pistol=.04, kpist=.10, hagel=.06, karbin=.06, precision=.03,
             kulspruta=.15, robot=.2, puls=.10, pilgevar=0, stralkarbin=.12)
KYLNING = {"lätt": .08, "medel": .06, "tung": .045}
HANTERING = dict(klinga=0, kraftverktyg=1, pistol=.3, kpist=.7, hagel=.7, karbin=1.2, precision=3, kulspruta=4,
                 robot=4, puls=1, pilgevar=1, stralkarbin=1.2)
# weapon: damage/s, best distance lo-hi, longest, signature when fired, special trait
VAPEN = {
 "klinga":     dict(dps=32, lo=0, hi=3, mx=3, sig=0.1, utanlas=True),
 "kraftverktyg": dict(dps=30, lo=0, hi=3, mx=3, sig=0.8, utanlas=True, genomskydd=True),
 "pistol":     dict(dps=12, lo=5, hi=30, mx=60, sig=0.8),
 "kpist":      dict(dps=20, lo=5, hi=50, mx=100, sig=1.0, nara_las=1.5, rorlig=True),
 "hagel":      dict(dps=26, lo=0, hi=20, mx=40, sig=1.2, golv=0.6),
 "karbin":     dict(dps=16, lo=50, hi=200, mx=350, sig=1.0),
 "precision":  dict(dps=18, lo=150, hi=600, mx=900, sig=1.2, troskel=0.85, alfa=45),
 "kulspruta":  dict(dps=24, lo=50, hi=300, mx=450, sig=1.5, stod=True, nedhall=0.7),
 "robot":      dict(dps=5, lo=100, hi=800, mx=900, sig=1.5, troskel=1.0),
 "puls":       dict(dps=9, lo=10, hi=80, mx=120, sig=0.8, nedhall=0.6),
 "pilgevar":   dict(dps=10, lo=10, hi=60, mx=90, sig=0.15, sov=True),
 "stralkarbin": dict(dps=17, lo=50, hi=250, mx=400, sig=0.9),
}
STILAR = {
 "Prickskytt":   dict(klass="lätt", kappa=0.8, vapen=["precision", "pistol"], chip={"bana", "slack", "mark", "puls"}),
 "Anfallare":    dict(klass="medel", vapen=["kpist", "hagel"], chip={"rusning", "adrenal", "laddning", "nodlag"}),
 "Bålverk":      dict(klass="tung", vapen=["kulspruta", "kraftverktyg"], chip={"adrenal", "nodlag"}),
 "Skugga":       dict(klass="lätt", vapen=["pilgevar", "klinga"], chip={"slack", "storning", "puls"}),
 "Störare":      dict(klass="medel", vapen=["puls", "pistol"], chip={"storning", "dronare", "puls"}),
 "Sjukvårdare":  dict(klass="medel", vapen=["karbin"], chip={"rusning"}),
 "Pansarjägare": dict(klass="medel", vapen=["robot", "karbin"], chip={"bana", "laddning", "svagpunkt"}),
 "Prospektör":   dict(klass="medel", vapen=["karbin", "kraftverktyg"], chip={"seismik", "svagpunkt", "nodlag"}),
}

class F:
    def __init__(s, namn, stil, bonus_dps=1.0, bonus_drakt=1.0):
        k = KLASS[stil["klass"]]
        s.namn, s.stil, s.k = namn, stil, k
        s.drakt = s.drakt0 = k["drakt"] * bonus_drakt * (TALIG if "talig" in REGLER else 1)
        s.kropp = KROPP + (25 if "adrenal" in stil["chip"] else 0)
        s.bonus = bonus_dps
        s.las, s.spik, s.cd = 0.0, 0.0, {}
        s.ror, s.slack, s.rus, s.oppen, s.markt, s.sovd = False, 0.0, 0.0, 0.0, 0.0, 0.0
        s.alfa_kvar = True
        s.varme, s.het, s.stilla = 0.0, False, 2.0
    def lever(s): return s.kropp > 0
    def redo(s, c, t): return c in s.stil["chip"] and s.cd.get(c, -1) <= t
    def sig(s):
        v = s.k["sig"] * s.stil.get("kappa", 1.0) * (1 + s.spik + (s.varme if "varme" in REGLER else 0)) + (0.3 if s.ror else 0)
        return v * (0.05 if s.slack > 0 else 1)

def rf(w, d):
    if d > w["mx"]: return 0.0
    if d < w["lo"]: return 0.6
    if d <= w["hi"]: return 1.0
    return (w["mx"] - d) / (w["mx"] - w["hi"])

def dps_mot(a, b, d):
    """The best weapon's expected damage per second from a against b at distance d."""
    bast, vb = 0.0, None
    for n in a.stil["vapen"]:
        w = VAPEN[n]
        if w.get("utanlas"): tr = 1.0
        elif "troskel" in w: tr = 1.0 if a.las >= w["troskel"] else 0.0
        else: tr = max(a.las, w.get("golv", 0.0))
        if "narzon" in REGLER and d <= 3 and not w.get("utanlas") and n != "pistol": tr = min(tr, 0.3)
        v = w["dps"] * rf(w, d) * tr * a.bonus
        if "varme" in REGLER and VARME[n] > 0:
            if "gradvis" in REGLER: v *= 1 - 0.6 * min(1.0, a.varme)
            elif a.het: v = 0.0
        if "hantering" in REGLER and not w.get("rorlig") and a.stilla < HANTERING[n]: v = 0.0
        if "avstand" in REGLER:
            if n in KORTA and d > w["hi"]: v = 0.0
            if n == "precision" and d >= w["lo"]: v *= 1.22
        if "salva" in REGLER and b.las < 0.2: v *= 1.5
        if "oppen" in REGLER and b.ror and a.las >= 0.9: v *= 1.3
        if a.ror and not w.get("rorlig"): v *= 0.5 if w.get("stod") else 0.7
        if not b.ror and b.oppen <= 0 and not w.get("genomskydd"):               # the target is in cover
            v *= 0.37 if "talig" in REGLER else 0.5
        if "svagpunkt" in a.stil["chip"] and b.stil["klass"] == "tung": v *= 1.15
        if v > bast: bast, vb = v, n
    return bast, vb

def strid(A, B, d, vader, tmax=240):
    """Two sides at a shared distance. Gives (winner, time, winner's remaining share, weapons that were used)."""
    wf, tak = VADER[vader]
    t, anv = 0.0, set()
    tot = lambda S: sum(max(f.drakt, 0) + max(f.kropp, 0) for f in S)
    startA, startB = tot(A), tot(B)
    while t < tmax:
        a_l = [f for f in A if f.lever()]; b_l = [f for f in B if f.lever()]
        if not a_l or not b_l: break
        # movement: each side wants its main weapon's best distance, and within lockable distance
        vill = []
        for S, T in ((a_l, b_l), (b_l, a_l)):
            f = S[0]; w = VAPEN[f.stil["vapen"][0]]
            hi = min(w["hi"], tak * 0.9); lo = min(w["lo"], hi)
            r = -1 if d > hi else (1 if d < lo else 0)          # -1 close in, +1 back off
            if d <= 3 and any(VAPEN[n].get("utanlas") for n in f.stil["vapen"]): r = 0   # melee weapon: stay
            fart = f.k["fart"] * (1.5 if f.rus > 0 else 1) * (0.6 if f.sovd > 0 else 1) * (0.7 if r > 0 else 1)
            vill.append((r, fart))
            for g in S:
                g.ror = r != 0
                g.stilla = 0.0 if g.ror else g.stilla + DT
            if r < 0 and f.redo("rusning", t):
                f.cd["rusning"] = t + 20
                vakt = [g for g in T if {"karbin", "kulspruta"} & set(g.stil["vapen"]) and g.las > 0.3
                        and g.cd.get("tack", -1) <= t and d <= 450] if "stopp" in REGLER else []
                if vakt: vakt[0].cd["tack"] = t + 20
                else:
                    f.rus = 4.0
                    if "varme" in REGLER: f.varme += 0.3
        d = max(0.0, d + sum(r * v for r, v in vill) * DT)
        for S, T in ((a_l, b_l), (b_l, a_l)):
            for f in S:
                m = T[0]                                        # everyone takes the first living target
                # lock
                fart = LASFART * m.sig() * min(1.0, 150 / max(d, 1))
                w0 = VAPEN[f.stil["vapen"][0]]
                if d < 50: fart *= w0.get("nara_las", 1.0)
                puls = f.cd.get("pulsaktiv", -1) > t
                nara_seismik = "seismik" in f.stil["chip"] and d <= 80
                if not (puls or nara_seismik):
                    fart *= wf
                    if d > tak: fart *= 0.5 if m.spik > 0.5 else 0.0
                for g in T:                                      # suppressing fire and pulse weapons lower the lock rate
                    _, vn = dps_mot(g, f, d)
                    if vn and "nedhall" in VAPEN[vn] and g.las > 0.3: fart *= VAPEN[vn]["nedhall"]
                if f.sovd > 0: fart *= 0.7
                if "rorelse" in REGLER and m.ror: fart *= 2.5
                bered = "beredskap" in REGLER and f.stilla >= 2 and m.ror and d <= w0["mx"] and m.slack <= 0
                if (m.rus > 0 and not bered) or m.slack > 0: fart = 0.0
                tak_las = 1.0
                if "tak" in REGLER:
                    tak_las = min(1.0, 0.5 + 0.5 * m.sig() * min(1.0, 150 / max(d, 1))
                                  + (0.25 if "precision" in f.stil["vapen"] else 0)
                                  + (0.3 if "rorelse" in REGLER and m.ror else 0))
                f.las = min(tak_las, f.las + fart * DT)
                if bered: f.las = max(f.las, 0.6)
                if "samverkan" in REGLER:
                    delat = max((g.las for g in S if "mark" in g.stil["chip"] and g is not f), default=0) * 0.7
                    f.las = max(f.las, delat)
                if fart == 0 and d > tak and f.redo("puls", t):
                    f.cd["pulsaktiv"], f.cd["puls"], f.spik = t + 5, t + 30, f.spik + 1.0
                if "mark" in f.stil["chip"] and f.las > 0.3 and f.redo("mark", t):
                    m.markt, f.cd["mark"] = 30.0, t + 60
                if f.redo("laddning", t) and d < 60 and not m.ror:
                    m.oppen, f.cd["laddning"] = 10.0, t + 40
            for f in S:                                          # countermeasures against a lock on me
                hot = max(g.las for g in T)
                if hot > 0.6 and f.redo("slack", t) and f.markt <= 0:
                    f.slack, f.cd["slack"] = 5.0, t + 45
                    for g in T:
                        if g.redo("bana", t): g.cd["bana"] = t + 30
                        else: g.las = 0.0
                elif hot > 0.7 and f.redo("storning", t):
                    f.cd["storning"] = t + 30
                    g = max(T, key=lambda x: x.las)
                    if g.redo("bana", t): g.cd["bana"] = t + 30
                    else: g.las = 0.0
        skador = []
        for S, T in ((a_l, b_l), (b_l, a_l)):
            for f in S:
                m = T[0]
                v, vn = dps_mot(f, m, d)
                if "dronare" in f.stil["chip"] and d <= 100: v += 6 * f.las
                x = v * DT
                if vn and v > 0:
                    anv.add((f.namn, vn)); f.spik = max(f.spik, VAPEN[vn]["sig"]); f.varme += VARME[vn] * VARMESKALA * DT
                    if "alfa" in VAPEN[vn] and f.alfa_kvar:
                        x += VAPEN[vn]["alfa"] * (0.5 if (not m.ror and m.oppen <= 0) else 1); f.alfa_kvar = False
                    if VAPEN[vn].get("sov"): m.sovd = 3.0
                forbi = FORBI if "skarande" in REGLER and vn in ("klinga", "kraftverktyg") else 0.0
                skador.append((m, x, forbi))
            if "samverkan" in REGLER and any(f.namn.startswith("Sjukv") for f in S):
                g = min(S, key=lambda q: q.drakt / q.drakt0); g.drakt = min(g.drakt0, g.drakt + 8 * DT)
        for m, x, forbi in skador:
            m.kropp -= x * forbi; x *= 1 - forbi
            tar = min(m.drakt, x); m.drakt -= tar; m.kropp -= (x - tar)
            if "tapp" in REGLER: m.las = max(0.0, m.las - 0.006 * x)
            if m.drakt < 0.3 * m.drakt0 and m.redo("nodlag", t):
                m.drakt += 40; m.cd["nodlag"] = t + 90
        for f in A + B:
            f.varme = max(0.0, f.varme - KYLNING[f.stil["klass"]] * DT)
            if f.varme >= 1.0: f.het = True
            elif f.varme <= 0.5: f.het = False
            f.spik *= 0.5 ** (DT / 3); f.slack -= DT; f.rus -= DT; f.oppen -= DT; f.markt -= DT; f.sovd -= DT
        t += DT
    ka, kb = tot([f for f in A if f.lever()]) / startA, tot([f for f in B if f.lever()]) / startB
    al, bl = any(f.lever() for f in A), any(f.lever() for f in B)
    if al and bl: return (None, t, 0, anv)
    return ("A", t, ka, anv) if al else ("B", t, kb, anv)

def rutnat(avst=(20, 100, 300), stilar=None):
    stilar = stilar or STILAR
    namn = list(stilar); vinst = {n: 0 for n in namn}; per = {(n, d, v): 0 for n in namn for d in avst for v in VADER}
    tider, anvanda, oavgj = [], set(), 0
    for a, b in itertools.combinations(namn, 2):
        for d in avst:
            for v in VADER:
                w, s, kvar, anv = strid([F(a, stilar[a])], [F(b, stilar[b])], d, v)
                anvanda |= anv
                if w is None: oavgj += 1; continue
                vn = a if w == "A" else b
                vinst[vn] += 1; per[(vn, d, v)] += 1; tider.append(s)
    tider.sort()
    return dict(vinst=vinst, per=per, tider=tider, anv=anvanda, oavgj=oavgj)

def med(x): return x[len(x) // 2] if x else float("nan")
def andel(x): return sum(30 <= s <= 90 for s in x) / len(x) if x else 0

def skriv_rutnat(r, avst=(20, 100, 300)):
    namn = list(STILAR); tider = r["tider"]
    print(f"undecided after 240 s: {r['oavgj']}")
    print(f"battle length: median {med(tider):.0f} s, shortest {tider[0]:.0f} s, "
          f"10th percentile {tider[len(tider)//10]:.0f} s, 90th {tider[len(tider)*9//10]:.0f} s, longest {tider[-1]:.0f} s")
    print(f"share between 30 and 90 s: {andel(tider):.0%}")
    print(f"{'':14}{'total':>7} " + " ".join(f"{d}m/{v[:3]}" for d in avst for v in VADER))
    for n in sorted(namn, key=lambda x: -r["vinst"][x]):
        print(f"{n:14}{r['vinst'][n]:>7} " + " ".join(f"{r['per'][(n, d, v)]:>7}" for d in avst for v in VADER))
    print("best per case:")
    for d in avst:
        for v in VADER:
            m = max(r["per"][(n, d, v)] for n in namn)
            print(f"  {d:>3} m, {v:6}: " + ", ".join(n for n in namn if r["per"][(n, d, v)] == m) + f" ({m}/7)")
    alla = {(n, w) for n in namn for w in STILAR[n]["vapen"]}
    print("weapons that were never fired:", ", ".join(f"{n}: {w}" for n, w in sorted(alla - r["anv"])) or "none")

def del_a():
    print("== A. Eight play styles against each other, one on one, three distances, three kinds of weather (252 battles) ==")
    skriv_rutnat(rutnat())

def del_b():
    print("\n== B. The helmet and the ambush: gunner in ambush against a target in the open, clear weather ==")
    for d in (200, 300, 500):
        for klass in ("lätt", "medel", "tung"):
            fart = LASFART * KLASS[klass]["sig"] * min(1, 150 / d)
            t_las = 0.85 / fart
            dr = KLASS[klass]["drakt"]
            enkel = 45 + 18 * 3              # the first shot in the open, then three seconds to cover
            sensor = 45 * 0.5 if t_las > 3 else 45   # reaches cover if the lock takes more than three seconds
            print(f"  {d} m vs {klass:5}: full lock in {t_las:4.1f} s | basic helmet: {enkel:.0f} damage "
                  f"({enkel/(dr+KROPP):.0%} of all) | sensor helmet: {sensor:.0f} ({sensor/(dr+KROPP):.0%})")

def klunga(nA, nB, regler):
    """regler: set of 'sig' (the clump shows), 'delat' (shared lock worse), 'yta' (area weapons)."""
    """A stands in a clump, B in groups of five. All have carbine and medium suit. Expected values."""
    hp, dps, a, b, t = 140.0, 16.0, float(nA), float(nB), 0.0
    while a > 0.5 and b > 0.5 and t < 600:
        tau_pa_A = tau_pa_B = 1 / LASFART
        kA, qA, kB, qB = a, 1.0, b, 1.0                           # all share one full lock
        yta_pa_A = yta_pa_B = 0.0
        if "sig" in regler: tau_pa_A = 1 / (LASFART * (1 + min(a, 30) / 10))   # the clump shows: faster lock
        if "delat" in regler: kA, qA, kB, qB = 5, 0.7, 5, 0.7     # five at a time, worse quality
        if "yta" in regler:                                       # every tenth has a grenade launcher
            yta_pa_A = 0.1 * b * 20 * min(a, 8); yta_pa_B = 0.1 * a * 20 * min(b, 2)
        if "yta2" in regler:                                      # long reload: a third of the damage
            yta_pa_A = 0.1 * b * 6.5 * min(a, 8); yta_pa_B = 0.1 * a * 6.5 * min(b, 2)
        if "delat2" in regler:                                    # the clump shares one lock on everyone, the spread ones five and five
            kA, qA = a, max(0.3, 1 - 0.04 * max(0, a - 5)); kB, qB = 5, 1.0
        def eld(n, k, q, tau):
            k = max(min(k, n), 1); ttk = hp / (k * dps * q)
            return n * dps * q * ttk / (ttk + tau)                # time spent on new locks
        sA = eld(b, kB, qB, tau_pa_A) + yta_pa_A
        sB = eld(a, kA, qA, tau_pa_B) + yta_pa_B
        a -= sA * DT / hp; b -= sB * DT / hp; t += DT
    return max(a, 0), max(b, 0), t

def del_c():
    print("\n== C. The clump: 30 in a clump against fewer in spread groups of five ==")
    fall = [("no rules", set()), ("only: the clump shows", {"sig"}), ("only: shared lock worse", {"delat"}),
            ("only: area weapons", {"yta"}), ("shows + shared lock", {"sig", "delat"}), ("all three", {"sig", "delat", "yta"})]
    for txt, regler in fall:
        rad = []
        for nB in (24, 20, 15):
            x, y, s = klunga(30, nB, regler)
            rad.append(f"vs {nB}: {'the clump' if x > y else 'the spread ones'} {max(x, y):.0f} left, {s:.0f} s")
        print(f"  {txt:22} " + " | ".join(rad))

def del_d():
    print("\n== D. Half again better gear: equal set (medium, carbine) at 100 m in clear weather ==")
    del_d_kor()

def del_d_kor():
    S = STILAR["Sjukvårdare"]
    fall = [("standard vs standard", 1, 1, 1), ("veteran +50 % weapon", 1.5, 1, 1),
            ("veteran +50 % weapon and suit", 1.5, 1.5, 1), ("veteran +50 % weapon and suit vs two beginners", 1.5, 1.5, 2),
            ("veteran +50 % weapon and suit vs three beginners", 1.5, 1.5, 3)]
    for txt, bd, bk, n in fall:
        w, t, kvar, _ = strid([F("V", S, bd, bk)], [F(f"N{i}", S) for i in range(n)], 100, "klart")
        vem = {"A": "the veteran", "B": "the beginners", None: "no one"}[w]
        if kvar == 0: print(f"  {txt:50}: even, both go down after {t:.0f} s")
        else: print(f"  {txt:50}: {vem} wins after {t:.0f} s with {kvar:.0%} left")

def del_e():
    print("\n== E. Sensitivity: battle length and winner when lock rate and damage change ==")
    del_e_kor()

def del_e_kor():
    global LASFART
    grund = LASFART
    for lf, sk in ((0.5, 1), (2, 1), (1, 0.5), (1, 2)):
        LASFART = grund * lf
        for w in VAPEN.values(): w["dps"] *= sk
        namn = list(STILAR); vinst = {n: 0 for n in namn}; tider = []
        for a, b in itertools.combinations(namn, 2):
            for d in (20, 100, 300):
                for v in VADER:
                    r, t, _, _ = strid([F(a, STILAR[a])], [F(b, STILAR[b])], d, v)
                    if r: vinst[a if r == "A" else b] += 1; tider.append(t)
        for w in VAPEN.values(): w["dps"] /= sk
        tider.sort(); topp = sorted(namn, key=lambda x: -vinst[x])
        print(f"  lock rate x{lf}, damage x{sk}: median {tider[len(tider)//2]:.0f} s, 30-90 s: "
              f"{sum(30 <= x <= 90 for x in tider)/len(tider):.0%}, most wins {topp[0]} ({vinst[topp[0]]}), "
              f"fewest {topp[-1]} ({vinst[topp[-1]]})")
    LASFART = grund

def vinster(stilar):
    namn = list(stilar); vinst = {n: 0 for n in namn}
    for a, b in itertools.combinations(namn, 2):
        for d in (20, 100, 300):
            for v in VADER:
                r, _, _, _ = strid([F(a, stilar[a])], [F(b, stilar[b])], d, v)
                if r: vinst[a if r == "A" else b] += 1
    return vinst

def del_f():
    print("\n== F. Why do the Assaulter and the Bulwark win? One thing is removed at a time (wins out of 63) ==")
    def utan(stil, chip=(), klass=None):
        s = {k: dict(v, chip=set(v["chip"])) for k, v in STILAR.items()}
        s[stil]["chip"] -= set(chip)
        if klass: s[stil]["klass"] = klass
        return s
    g = vinster(STILAR)
    print(f"  base: Anfallare {g['Anfallare']}, Bålverk {g['Bålverk']}")
    for txt, c in (("Rush", ["rusning"]), ("Shaped Charge", ["laddning"]), ("Emergency Repair", ["nodlag"]),
                   ("Adrenal Control", ["adrenal"]), ("Emergency Repair and Adrenal Control", ["nodlag", "adrenal"])):
        print(f"  Anfallare without {txt:31}: {vinster(utan('Anfallare', c))['Anfallare']}")
    for txt, c in (("Emergency Repair", ["nodlag"]), ("Emergency Repair and Adrenal Control", ["nodlag", "adrenal"])):
        print(f"  Bålverk without {txt:33}: {vinster(utan('Bålverk', c))['Bålverk']}")
    print(f"  Bålverk in medium suit{'':25}: {vinster(utan('Bålverk', klass='medel'))['Bålverk']}")
    for w, ny in (("kpist", 16), ("hagel", 20)):
        gammal = VAPEN[w]["dps"]; VAPEN[w]["dps"] = ny
        print(f"  {w} with damage {ny} instead of {gammal}{'':22}: Anfallare {vinster(STILAR)['Anfallare']}")
        VAPEN[w]["dps"] = gammal
    gk, gh = VAPEN["kpist"]["dps"], VAPEN["hagel"]["dps"]; VAPEN["kpist"]["dps"], VAPEN["hagel"]["dps"] = 16, 20
    v = vinster(utan("Anfallare", ["nodlag"]))
    print(f"  short weapons lowered and Anfallare without Emergency Repair: " + ", ".join(f"{n} {x}" for n, x in sorted(v.items(), key=lambda p: -p[1])))
    VAPEN["kpist"]["dps"], VAPEN["hagel"]["dps"] = gk, gh

def del_g():
    global REGLER
    print("\n\n######## RERUN WITH THE NINE DECISIONS ########")
    REGLER = set(ALLA)
    print("\n== G1. The same 252 battles with all decisions ==")
    skriv_rutnat(rutnat())
    print("\n== G2. One decision at a time, and all but one (most wins out of 63, median, share 30-90 s) ==")
    def rad(txt, regler):
        global REGLER
        REGLER = set(regler); r = rutnat(); v = r["vinst"]; o = sorted(v, key=lambda x: -v[x])
        print(f"  {txt:22} 1: {o[0]:12} {v[o[0]]:>2}  2: {o[1]:12} {v[o[1]]:>2}  last: {o[-1]:12} {v[o[-1]]:>2}  "
              f"median {med(r['tider']):>3.0f} s  30-90 s: {andel(r['tider']):>4.0%}  undecided {r['oavgj']}")
    rad("no decisions", set()); rad("all decisions", ALLA)
    for x in sorted(ALLA): rad(f"only {x}", {x})
    for x in sorted(ALLA): rad(f"all but {x}", ALLA - {x})
    REGLER = set(ALLA)
    print("\n== G3. Close quarters: the battle starts at 3 m (tunnel, ruin, aboard), with all decisions ==")
    r = rutnat(avst=(3,)); v = r["vinst"]
    print("  wins out of 21: " + ", ".join(f"{n} {v[n]}" for n in sorted(v, key=lambda x: -v[x])))
    print("  weapons that were used: " + ", ".join(sorted({w for _, w in r["anv"]})))
    print(f"  median {med(r['tider']):.0f} s")
    print("\n== G4. The helmet, graded warning: gunner in ambush against a target in the open, clear weather, 300 m ==")
    for klass in ("lätt", "medel", "tung"):
        k = KLASS[klass]; allt = k["drakt"] * TALIG + KROPP
        for hj, varn, sigplus in (("enkel", VARN_ENKEL, 0.0), ("sensor", 0.30, 0.3)):
            sig = k["sig"] + sigplus
            tak_las = min(1.0, 0.5 + 0.5 * sig * 0.5 + 0.25)
            fart = LASFART * sig * 0.5
            if tak_las < 0.85: print(f"  {klass:5} {hj:6}: the lock reaches only {tak_las:.0%}, the gunner cannot fire"); continue
            t_skott = 0.85 / fart; t_varn = varn / fart; frist = t_skott - t_varn
            iskydd = frist >= 3
            forsta = 45 * 1.5 * (0.37 if iskydd else 1)
            sedan = 22 * 1.5 * (0.37 * 3 if iskydd else min(3, 3 - frist) + 0.37 * max(0, frist))
            print(f"  {klass:5} {hj:6}: lock in {t_skott:4.1f} s, warning {frist:4.1f} s before the shot, "
                  f"damage in the first three seconds {forsta + sedan:4.0f} ({(forsta + sedan) / allt:.0%} of all)")
    print("\n== G5. The clump with the changed rules: 30 in a clump against fewer in groups of five ==")
    for txt, regler in (("no rules", set()), ("the clump shows", {"sig"}), ("shows + area weapons (weaker)", {"sig", "yta2"}),
                        ("shows + area weapons + the clump shares one lock", {"sig", "yta2", "delat2"})):
        rad_ = []
        for nB in (24, 20, 15):
            x, y, s = klunga(30, nB, regler)
            rad_.append(f"vs {nB}: {'the clump' if x > y else 'the spread ones'} {max(x, y):.0f} left, {s:.0f} s")
        print(f"  {txt:40} " + " | ".join(rad_))
    print("\n== G6. Half again better gear, with all decisions ==")
    del_d_kor()
    print("\n== G7. Sensitivity with all decisions ==")
    del_e_kor()
    print("\n== G8. Three against three with all decisions, 100 m, clear: mixed group against three of the same ==")
    blandad = ["Prickskytt", "Bålverk", "Sjukvårdare"]
    for n in STILAR:
        w, s, kvar, _ = strid([F(x, STILAR[x]) for x in blandad], [F(f"{n}{i}", STILAR[n]) for i in range(3)], 100, "klart")
        print(f"  mixed vs three {n:13}: {'mixed' if w == 'A' else ('three ' + n if w else 'undecided')} wins, {s:.0f} s, {kvar:.0%} left")

def del_h():
    global REGLER
    REGLER = set(ALLA)
    print("\n== G9. Why does the Bulwark win now? One thing changes at a time, all decisions (wins out of 63) ==")
    def variant(**andr):
        s = {k: dict(v, chip=set(v["chip"]), vapen=list(v["vapen"])) for k, v in STILAR.items()}
        s["Bålverk"].update(andr); return s
    def topp(stilar):
        v = rutnat(stilar=stilar)["vinst"]; return ", ".join(f"{n} {v[n]}" for n in sorted(v, key=lambda x: -v[x])[:4])
    print(f"  base                           : {topp(STILAR)}")
    print(f"  Bålverk with carbine           : {topp(variant(vapen=['karbin', 'kraftverktyg']))}")
    print(f"  Bålverk in medium suit         : {topp(variant(klass='medel'))}")
    print(f"  Bålverk without chip           : {topp(variant(chip=set()))}")
    g = VAPEN["kulspruta"]["dps"]
    for ny in (20, 18):
        VAPEN["kulspruta"]["dps"] = ny; print(f"  kulspruta with damage {ny}       : {topp(STILAR)}")
    VAPEN["kulspruta"]["dps"] = g
    g = VAPEN["kulspruta"]["lo"]; VAPEN["kulspruta"]["lo"] = 100
    print(f"  kulspruta best only from 100 m : {topp(STILAR)}"); VAPEN["kulspruta"]["lo"] = g

def del_k():
    global REGLER
    print("\n\n######## K. PROPOSED COUNTERWEIGHTS THAT APPLY TO EVERYONE ########")
    print(f"{'rules beyond the decisions':34}" + "".join(f"{n[:8]:>9}" for n in STILAR) + f"{'median':>8}{'30-90':>7}{'close quarters: 1st and blade-Skugga':>34}")
    fall = [("none", set()), ("heat", {"varme"}), ("handling time", {"hantering"}), ("movement shows", {"rorelse"}),
            ("near zone", {"narzon"}), ("heat + handling", {"varme", "hantering"}),
            ("handling + movement", {"hantering", "rorelse"}), ("heat + movement", {"varme", "rorelse"}),
            ("all four", {"varme", "hantering", "rorelse", "narzon"})]
    for txt, extra in fall:
        REGLER = set(ALLA) | extra
        r = rutnat(); v = r["vinst"]; r3 = rutnat(avst=(3,))["vinst"]; o = max(r3, key=lambda x: r3[x])
        print(f"{txt:34}" + "".join(f"{v[n]:>9}" for n in STILAR) + f"{med(r['tider']):>7.0f}s{andel(r['tider']):>7.0%}"
              f"{o + ' ' + str(r3[o]) + ', Skugga ' + str(r3['Skugga']):>34}")
    REGLER = set(ALLA) | {"varme", "hantering", "rorelse", "narzon"}
    print("\nWith all four, best per case:")
    r = rutnat()
    for d in (20, 100, 300):
        for vd in VADER:
            m = max(r["per"][(n, d, vd)] for n in STILAR)
            print(f"  {d:>3} m, {vd:6}: " + ", ".join(n for n in STILAR if r["per"][(n, d, vd)] == m) + f" ({m}/7)")
    blandad = ["Prickskytt", "Bålverk", "Sjukvårdare"]
    w, s, kvar, _ = strid([F(x, STILAR[x]) for x in blandad], [F(f"B{i}", STILAR["Bålverk"]) for i in range(3)], 100, "klart")
    print(f"  mixed group vs three Bålverk: {'mixed' if w == 'A' else 'three Bålverk'} wins, {s:.0f} s, {kvar:.0%} left")

def del_l():
    global REGLER, VARMESKALA
    print("\n\n######## L. THIRD RERUN: HEAT, READINESS, CUTTING DAMAGE ########")
    print(f"{'rules beyond the decisions':34}" + "".join(f"{n[:8]:>9}" for n in STILAR) + f"{'median':>8}{'30-90':>7}{'close 3 m: Anf, Skugga, Bålv':>32}{'Anf 20 m':>9}")
    fall = [("none", set(), 1), ("heat 100 %", {"varme"}, 1), ("heat 60 %", {"varme"}, .6), ("heat 40 %", {"varme"}, .4),
            ("readiness", {"beredskap"}, 1), ("cutting", {"skarande"}, 1),
            ("all three, heat 60 %", {"varme", "beredskap", "skarande"}, .6),
            ("all three, heat 40 %", {"varme", "beredskap", "skarande"}, .4)]
    for txt, extra, sk in fall:
        REGLER = set(ALLA) | extra; VARMESKALA = sk
        r = rutnat(); v = r["vinst"]; r3 = rutnat(avst=(3,))["vinst"]
        a20 = sum(r["per"][("Anfallare", 20, vd)] for vd in VADER)
        print(f"{txt:34}" + "".join(f"{v[n]:>9}" for n in STILAR) + f"{med(r['tider']):>7.0f}s{andel(r['tider']):>7.0%}"
              f"{str(r3['Anfallare']) + ', ' + str(r3['Skugga']) + ', ' + str(r3['Bålverk']):>32}{a20:>6}/21")
    for sk in (.6, .4):
        REGLER = set(ALLA) | {"varme", "beredskap", "skarande"}; VARMESKALA = sk
        print(f"\nWith all three and heat {sk:.0%}, best per case:")
        r = rutnat()
        for d in (20, 100, 300):
            for vd in VADER:
                m = max(r["per"][(n, d, vd)] for n in STILAR)
                print(f"  {d:>3} m, {vd:6}: " + ", ".join(n for n in STILAR if r["per"][(n, d, vd)] == m) + f" ({m}/7)")
        print("  weapons that are never used:", ", ".join(sorted(set(VAPEN) - {vn for _, vn in r["anv"]} - {vn for _, vn in rutnat(avst=(3,))["anv"]})) or "none")
    print("\nThree against three, 100 m, clear, all three and heat 60 %: mixed group (Bålverk first, Prickskytt, Sjukvårdare) against three of the same")
    blandad = ["Bålverk", "Prickskytt", "Sjukvårdare"]
    for txt, extra in (("without teamwork", set()), ("with teamwork", {"samverkan"})):
        REGLER = set(ALLA) | {"varme", "beredskap", "skarande"} | extra; VARMESKALA = .6
        ut = []
        for n in STILAR:
            w, s, kvar, _ = strid([F(x, STILAR[x]) for x in blandad], [F(f"{n}{i}", STILAR[n]) for i in range(3)], 100, "klart")
            ut.append(f"{n[:8]} {'B' if w == 'A' else ('S' if w else '-')} {s:.0f}s")
        print(f"  {txt:15}: " + ", ".join(ut) + "   (B = mixed wins, S = three of the same)")

def del_m():
    global REGLER, VARMESKALA, FORBI
    print("\n\n######## M. FOURTH RERUN: GRADUAL HEAT, CUTTING 12 %, NO READINESS ########")
    print(f"{'heat strength':20}" + "".join(f"{n[:8]:>9}" for n in STILAR) + f"{'median':>8}{'30-90':>7}{'close: Anf, Skugga, Bålv':>28}{'shortest close':>16}")
    FORBI = 0.12
    for sk in (.6, 1, 1.5, 2, 3):
        REGLER = set(ALLA) | {"varme", "gradvis", "skarande"}; VARMESKALA = sk
        r = rutnat(); v = r["vinst"]; q = rutnat(avst=(3,)); r3 = q["vinst"]
        print(f"{sk:<20.0%}" + "".join(f"{v[n]:>9}" for n in STILAR) + f"{med(r['tider']):>7.0f}s{andel(r['tider']):>7.0%}"
              f"{str(r3['Anfallare']) + ', ' + str(r3['Skugga']) + ', ' + str(r3['Bålverk']):>28}{q['tider'][0]:>14.0f} s")
    VARMESKALA = 1.5
    print("\nWith heat 150 %, best per case:")
    r = rutnat()
    for d in (20, 100, 300):
        for vd in VADER:
            m = max(r["per"][(n, d, vd)] for n in STILAR)
            print(f"  {d:>3} m, {vd:6}: " + ", ".join(n for n in STILAR if r["per"][(n, d, vd)] == m) + f" ({m}/7)")
    FORBI, VARMESKALA = 0.4, 1.0

if __name__ == "__main__":
    del_a(); del_b(); del_c(); del_d(); del_e(); del_f(); del_g(); del_h(); del_k(); del_l(); del_m()
    print("\ndone")
