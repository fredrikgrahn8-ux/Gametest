#!/usr/bin/env python3
"""Stridsmodell på papper för spelkonceptet (avsnitt 3.7, 7.1 och 7.3; punkt 15 och 16 i avsnitt 15).

Körs med:  python3 docs/modell/stridsmodell.py      (bara standardbiblioteket; sista raden är "klar")

Alla tal är antaganden. Modellen prövar strukturen: hur länge en strid varar, om någon uppsättning vinner
överallt, om något vapen aldrig är rätt val, vad hjälmen, klungan och 50 % bättre utrustning gör.
Den räknar med väntevärden (ingen slump), ett enda avstånd mellan två sidor och ingen terräng utöver skydd.
"""
import itertools, math

DT = 0.25
VADER = {"klart": (1.0, 800), "dimma": (0.5, 200), "storm": (0.3, 100)}   # låsfart, längsta låsavstånd (m)
KLASS = {"lätt": dict(drakt=50, fart=6.0, sig=0.6), "medel": dict(drakt=90, fart=5.0, sig=1.0),
         "tung": dict(drakt=150, fart=3.5, sig=1.5)}
KROPP = 50
LASFART = 0.20            # lås per sekund mot signatur 1 inom 150 m i klart väder
# vapen: skada/s, bästa avstånd lo-hi, längsta, signatur vid skott, särart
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
        s.drakt = s.drakt0 = k["drakt"] * bonus_drakt
        s.kropp = KROPP + (25 if "adrenal" in stil["chip"] else 0)
        s.bonus = bonus_dps
        s.las, s.spik, s.cd = 0.0, 0.0, {}
        s.ror, s.slack, s.rus, s.oppen, s.markt, s.sovd = False, 0.0, 0.0, 0.0, 0.0, 0.0
        s.alfa_kvar = True
    def lever(s): return s.kropp > 0
    def redo(s, c, t): return c in s.stil["chip"] and s.cd.get(c, -1) <= t
    def sig(s):
        v = s.k["sig"] * s.stil.get("kappa", 1.0) * (1 + s.spik) + (0.3 if s.ror else 0)
        return v * (0.05 if s.slack > 0 else 1)

def rf(w, d):
    if d > w["mx"]: return 0.0
    if d < w["lo"]: return 0.6
    if d <= w["hi"]: return 1.0
    return (w["mx"] - d) / (w["mx"] - w["hi"])

def dps_mot(a, b, d):
    """Bästa vapnets väntade skada per sekund från a mot b på avstånd d."""
    bast, vb = 0.0, None
    for n in a.stil["vapen"]:
        w = VAPEN[n]
        if w.get("utanlas"): tr = 1.0
        elif "troskel" in w: tr = 1.0 if a.las >= w["troskel"] else 0.0
        else: tr = max(a.las, w.get("golv", 0.0))
        v = w["dps"] * rf(w, d) * tr * a.bonus
        if a.ror and not w.get("rorlig"): v *= 0.5 if w.get("stod") else 0.7
        if not b.ror and b.oppen <= 0 and not w.get("genomskydd"): v *= 0.5      # målet står i skydd
        if "svagpunkt" in a.stil["chip"] and b.stil["klass"] == "tung": v *= 1.15
        if v > bast: bast, vb = v, n
    return bast, vb

def strid(A, B, d, vader, tmax=240):
    """Två sidor på ett gemensamt avstånd. Ger (vinnare, tid, vinnarens kvarvarande andel, vapen som användes)."""
    wf, tak = VADER[vader]
    t, anv = 0.0, set()
    tot = lambda S: sum(max(f.drakt, 0) + max(f.kropp, 0) for f in S)
    startA, startB = tot(A), tot(B)
    while t < tmax:
        a_l = [f for f in A if f.lever()]; b_l = [f for f in B if f.lever()]
        if not a_l or not b_l: break
        # rörelse: varje sida vill till sitt huvudvapens bästa avstånd, och inom låsbart avstånd
        vill = []
        for S in (a_l, b_l):
            f = S[0]; w = VAPEN[f.stil["vapen"][0]]
            hi = min(w["hi"], tak * 0.9); lo = min(w["lo"], hi)
            r = -1 if d > hi else (1 if d < lo else 0)          # -1 närma sig, +1 backa
            fart = f.k["fart"] * (1.5 if f.rus > 0 else 1) * (0.6 if f.sovd > 0 else 1) * (0.7 if r > 0 else 1)
            vill.append((r, fart))
            for g in S: g.ror = r != 0
            if r < 0 and f.redo("rusning", t): f.rus, f.cd["rusning"] = 4.0, t + 20
        d = max(0.0, d + sum(r * v for r, v in vill) * DT)
        for S, T in ((a_l, b_l), (b_l, a_l)):
            for f in S:
                m = T[0]                                        # alla tar första levande målet
                # lås
                fart = LASFART * m.sig() * min(1.0, 150 / max(d, 1))
                w0 = VAPEN[f.stil["vapen"][0]]
                if d < 50: fart *= w0.get("nara_las", 1.0)
                puls = f.cd.get("pulsaktiv", -1) > t
                nara_seismik = "seismik" in f.stil["chip"] and d <= 80
                if not (puls or nara_seismik):
                    fart *= wf
                    if d > tak: fart *= 0.5 if m.spik > 0.5 else 0.0
                for g in T:                                      # nedhållande eld och pulsvapen sänker låsfarten
                    _, vn = dps_mot(g, f, d)
                    if vn and "nedhall" in VAPEN[vn] and g.las > 0.3: fart *= VAPEN[vn]["nedhall"]
                if f.sovd > 0: fart *= 0.7
                if m.rus > 0 or m.slack > 0: fart = 0.0
                f.las = min(1.0, f.las + fart * DT)
                if fart == 0 and d > tak and f.redo("puls", t):
                    f.cd["pulsaktiv"], f.cd["puls"], f.spik = t + 5, t + 30, f.spik + 1.0
                if "mark" in f.stil["chip"] and f.las > 0.3 and f.redo("mark", t):
                    m.markt, f.cd["mark"] = 30.0, t + 60
                if f.redo("laddning", t) and d < 60 and not m.ror:
                    m.oppen, f.cd["laddning"] = 10.0, t + 40
            for f in S:                                          # motåtgärder mot lås på mig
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
                    anv.add((f.namn, vn)); f.spik = max(f.spik, VAPEN[vn]["sig"])
                    if "alfa" in VAPEN[vn] and f.alfa_kvar:
                        x += VAPEN[vn]["alfa"] * (0.5 if (not m.ror and m.oppen <= 0) else 1); f.alfa_kvar = False
                    if VAPEN[vn].get("sov"): m.sovd = 3.0
                skador.append((m, x))
        for m, x in skador:
            tar = min(m.drakt, x); m.drakt -= tar; m.kropp -= (x - tar)
            if m.drakt < 0.3 * m.drakt0 and m.redo("nodlag", t):
                m.drakt += 40; m.cd["nodlag"] = t + 90
        for f in A + B:
            f.spik *= 0.5 ** (DT / 3); f.slack -= DT; f.rus -= DT; f.oppen -= DT; f.markt -= DT; f.sovd -= DT
        t += DT
    ka, kb = tot([f for f in A if f.lever()]) / startA, tot([f for f in B if f.lever()]) / startB
    al, bl = any(f.lever() for f in A), any(f.lever() for f in B)
    if al and bl: return (None, t, 0, anv)
    return ("A", t, ka, anv) if al else ("B", t, kb, anv)

def del_a():
    print("== A. Åtta spelstilar mot varandra, en mot en, tre avstånd, tre väder ==")
    namn = list(STILAR); avst = [20, 100, 300]
    vinst = {n: 0 for n in namn}; per = {(n, d, v): 0 for n in namn for d in avst for v in VADER}
    tider, anvanda, oavgj, n_strid = [], set(), 0, 0
    for a, b in itertools.combinations(namn, 2):
        for d in avst:
            for v in VADER:
                w, t, kvar, anv = strid([F(a, STILAR[a])], [F(b, STILAR[b])], d, v)
                n_strid += 1; anvanda |= anv
                if w is None: oavgj += 1; continue
                vn = a if w == "A" else b
                vinst[vn] += 1; per[(vn, d, v)] += 1; tider.append(t)
    tider.sort()
    print(f"strider: {n_strid}, oavgjorda efter 240 s: {oavgj}")
    print(f"stridens längd: median {tider[len(tider)//2]:.0f} s, kortast {tider[0]:.0f} s, "
          f"10:e percentilen {tider[len(tider)//10]:.0f} s, 90:e {tider[len(tider)*9//10]:.0f} s, längst {tider[-1]:.0f} s")
    print(f"andel mellan 30 och 90 s: {sum(30 <= x <= 90 for x in tider)/len(tider):.0%}")
    print("\nvinster av 63 möjliga, och per läge (av 7):")
    print(f"{'':14}{'totalt':>7} " + " ".join(f"{d}m/{v[:3]}" for d in avst for v in VADER))
    for n in sorted(namn, key=lambda x: -vinst[x]):
        print(f"{n:14}{vinst[n]:>7} " + " ".join(f"{per[(n, d, v)]:>7}" for d in avst for v in VADER))
    print("\nbäst per läge:")
    for d in avst:
        for v in VADER:
            m = max(per[(n, d, v)] for n in namn)
            print(f"  {d:>3} m, {v:6}: " + ", ".join(n for n in namn if per[(n, d, v)] == m) + f" ({m}/7)")
    alla = {(n, w) for n in namn for w in STILAR[n]["vapen"]}
    print("\nvapen som aldrig avfyrades:", ", ".join(f"{n}: {w}" for n, w in sorted(alla - anvanda)) or "inga")

def del_b():
    print("\n== B. Hjälmen och bakhållet: prickskytt i bakhåll mot ett mål i det öppna, klart väder ==")
    for d in (200, 300, 500):
        for klass in ("lätt", "medel", "tung"):
            fart = LASFART * KLASS[klass]["sig"] * min(1, 150 / d)
            t_las = 0.85 / fart
            dr = KLASS[klass]["drakt"]
            enkel = 45 + 18 * 3              # första skottet i det öppna, sedan tre sekunder till skydd
            sensor = 45 * 0.5 if t_las > 3 else 45   # hinner i skydd om låset tar mer än tre sekunder
            print(f"  {d} m mot {klass:5}: fullt lås på {t_las:4.1f} s | enkel hjälm: {enkel:.0f} skada "
                  f"({enkel/(dr+KROPP):.0%} av allt) | sensorhjälm: {sensor:.0f} ({sensor/(dr+KROPP):.0%})")

def klunga(nA, nB, regler):
    """regler: mängd av 'sig' (klungan syns), 'delat' (delat lås sämre), 'yta' (ytvapen)."""
    """A står i en klunga, B i grupper om fem. Alla har karbin och medeldräkt. Väntevärden."""
    hp, dps, a, b, t = 140.0, 16.0, float(nA), float(nB), 0.0
    while a > 0.5 and b > 0.5 and t < 600:
        tau_pa_A = tau_pa_B = 1 / LASFART
        kA, qA, kB, qB = a, 1.0, b, 1.0                           # alla delar ett fullt lås
        yta_pa_A = yta_pa_B = 0.0
        if "sig" in regler: tau_pa_A = 1 / (LASFART * (1 + min(a, 30) / 10))   # klungan syns: fortare lås
        if "delat" in regler: kA, qA, kB, qB = 5, 0.7, 5, 0.7     # fem i taget, sämre kvalitet
        if "yta" in regler:                                       # var tionde har granatkastare
            yta_pa_A = 0.1 * b * 20 * min(a, 8); yta_pa_B = 0.1 * a * 20 * min(b, 2)
        def eld(n, k, q, tau):
            k = max(min(k, n), 1); ttk = hp / (k * dps * q)
            return n * dps * q * ttk / (ttk + tau)                # tid som går åt till nya lås
        sA = eld(b, kB, qB, tau_pa_A) + yta_pa_A
        sB = eld(a, kA, qA, tau_pa_B) + yta_pa_B
        a -= sA * DT / hp; b -= sB * DT / hp; t += DT
    return max(a, 0), max(b, 0), t

def del_c():
    print("\n== C. Klungan: 30 i klunga mot färre i spridda grupper om fem ==")
    fall = [("utan regler", set()), ("bara: klungan syns", {"sig"}), ("bara: delat lås sämre", {"delat"}),
            ("bara: ytvapen", {"yta"}), ("syns + delat lås", {"sig", "delat"}), ("alla tre", {"sig", "delat", "yta"})]
    for txt, regler in fall:
        rad = []
        for nB in (24, 20, 15):
            x, y, s = klunga(30, nB, regler)
            rad.append(f"mot {nB}: {'klungan' if x > y else 'de spridda'} {max(x, y):.0f} kvar, {s:.0f} s")
        print(f"  {txt:22} " + " | ".join(rad))

def del_d():
    print("\n== D. Hälften bättre utrustning: lika uppsättning (medel, karbin) på 100 m i klart väder ==")
    S = STILAR["Sjukvårdare"]
    fall = [("standard mot standard", 1, 1, 1), ("veteran +50 % vapen", 1.5, 1, 1),
            ("veteran +50 % vapen och dräkt", 1.5, 1.5, 1), ("veteran +50 % vapen och dräkt mot två nybörjare", 1.5, 1.5, 2),
            ("veteran +50 % vapen och dräkt mot tre nybörjare", 1.5, 1.5, 3)]
    for txt, bd, bk, n in fall:
        w, t, kvar, _ = strid([F("V", S, bd, bk)], [F(f"N{i}", S) for i in range(n)], 100, "klart")
        vem = {"A": "veteranen", "B": "nybörjarna", None: "ingen"}[w]
        if kvar == 0: print(f"  {txt:50}: jämnt, båda går ner efter {t:.0f} s")
        else: print(f"  {txt:50}: {vem} vinner efter {t:.0f} s med {kvar:.0%} kvar")

def del_e():
    print("\n== E. Känslighet: stridens längd och vinnare när låsfart och skada ändras ==")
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
        print(f"  låsfart x{lf}, skada x{sk}: median {tider[len(tider)//2]:.0f} s, 30-90 s: "
              f"{sum(30 <= x <= 90 for x in tider)/len(tider):.0%}, flest vinster {topp[0]} ({vinst[topp[0]]}), "
              f"minst {topp[-1]} ({vinst[topp[-1]]})")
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
    print("\n== F. Varför vinner Anfallaren och Bålverket? En sak tas bort i taget (vinster av 63) ==")
    def utan(stil, chip=(), klass=None):
        s = {k: dict(v, chip=set(v["chip"])) for k, v in STILAR.items()}
        s[stil]["chip"] -= set(chip)
        if klass: s[stil]["klass"] = klass
        return s
    g = vinster(STILAR)
    print(f"  grund: Anfallare {g['Anfallare']}, Bålverk {g['Bålverk']}")
    for txt, c in (("Rusning", ["rusning"]), ("Riktad laddning", ["laddning"]), ("Nödlagning", ["nodlag"]),
                   ("Adrenalstyrning", ["adrenal"]), ("Nödlagning och Adrenalstyrning", ["nodlag", "adrenal"])):
        print(f"  Anfallare utan {txt:31}: {vinster(utan('Anfallare', c))['Anfallare']}")
    for txt, c in (("Nödlagning", ["nodlag"]), ("Nödlagning och Adrenalstyrning", ["nodlag", "adrenal"])):
        print(f"  Bålverk utan {txt:33}: {vinster(utan('Bålverk', c))['Bålverk']}")
    print(f"  Bålverk i medeldräkt{'':27}: {vinster(utan('Bålverk', klass='medel'))['Bålverk']}")
    for w, ny in (("kpist", 16), ("hagel", 20)):
        gammal = VAPEN[w]["dps"]; VAPEN[w]["dps"] = ny
        print(f"  {w} med skada {ny} i stället för {gammal}{'':22}: Anfallare {vinster(STILAR)['Anfallare']}")
        VAPEN[w]["dps"] = gammal
    gk, gh = VAPEN["kpist"]["dps"], VAPEN["hagel"]["dps"]; VAPEN["kpist"]["dps"], VAPEN["hagel"]["dps"] = 16, 20
    v = vinster(utan("Anfallare", ["nodlag"]))
    print(f"  korta vapen sänkta och Anfallare utan Nödlagning : " + ", ".join(f"{n} {x}" for n, x in sorted(v.items(), key=lambda p: -p[1])))
    VAPEN["kpist"]["dps"], VAPEN["hagel"]["dps"] = gk, gh

if __name__ == "__main__":
    del_a(); del_b(); del_c(); del_d(); del_e(); del_f()
    print("\nklar")
