# Carbine trial, round 1: the three piles

Round 1 of at most 6; 15 of the carbine's budget of 100 pairs used. **Handed over unfinished:** no candidate was mended after the judge's answers, and the judge's grounds against the short list are below.

## How the judge was run

- **The judge:** a fresh session of its own, given only `look/carbine.md` and pairs of pictures named A and B. It was not given the code, the builder's report, the key, or which picture is newer.
- **The pairs:** 15, each asked twice with the order swapped (30 asks, `TRIAL_SEED=1`).
- **The pictures:** drawn on the development machine's Intel UHD Graphics 630 through Weston, with the game's renderer (Forward+).

**Where this departs from hand-over 7.3:**
- The judge was given all eight look-sheet lines at once and asked to go through them one at a time. 7.3 says one question is put at a time.
- Each candidate's picture shows 4 of the 20 carbines (numbers 2, 6, 10 and 14: barrel-long, receiver-long, stock-long, magazine-long). The judge saw no others.
- The owner's pictures in CI's comment are drawn by GitHub's software renderer from the same code. The judge's were drawn on the GPU. They are not the same files.

If the judge's brief is changed to fix the first two, the bank's figure has to be measured again (7.3).

**Stable wins:** c4 5, c6 4, c2 2, c5 2, c1 1, c3 0. No pair turned. c2–c5 had no visible ground.

| Candidate | Letter today | Receiver | Stock | Magazine |
|---|---|---|---|---|
| c1 | F | square corners (today's form) | wedge | straight |
| c2 | G | top corners cut | wedge | raked forward |
| c3 | H | square corners | straight | raked forward |
| c4 | I | top corners cut | tapered | straight |
| c5 | J | all corners cut | tapered | raked forward |
| c6 | K | all corners cut | straight | straight |

The letters follow the sheet's own pages in CI's comment, so they move once a sheet is approved. The candidate names do not move.

## 1. The short list

The plan's rule: the candidates with no stable loss on line 1 or 2, filled up to three by the most stable wins.

- **c4 (I):** won all five.
  - Against c1 and c3 on line 5: their receivers have square corners.
  - Against c2 and c5 on line 1: their raked magazine reads as a second grip.
  - Against c6 on line 1: its flat, straight stock reads as a tube.
- **c1 (F):** today's form.
  - Lost four, all on line 5: its square receiver corners against cut ones.
  - Won one, against c3.
  - No loss on line 1 or 2.
- **c6 (K),** added to make three: won four. Its one loss, to c4, is on line 1: its flat, straight stock reads as a tube.

## 2. The refused

- **c2 (G):** lost to c4 and c6 on line 1, raked magazine. Won against c1 and c3. c2–c5 had no visible ground.
- **c3 (H):** lost all five.
  - Line 5: square corners.
  - Line 1: its straight stock reads as a tube and its raked magazine as a grip.
- **c5 (J):** lost to c4 and c6 on line 1, raked magazine. Won against c1 and c3.

## 3. The sample of the refused

- **c2 (G).** How it was drawn:
  - the refused, sorted by name, are c2, c3, c5;
  - the index is the first hex digit of `sha256("1:sample")`, 12, taken mod 3, which is 0.
- No pair turned, so no turned candidate is added.

## What the owner should weigh

- **The judge describes the raked magazine wrongly.** In asks 03, 05, 16, 20, 21, 24, 27, 29 and 30 it calls the magazine "raked back like a pistol grip". In the pictures it is raked *forward*, toward the muzzle. Its verdict that the magazine reads as a second grip may still hold, but the evidence misdescribes the picture.
- **A ruling, corrected before hand-over.** A first reading of the piles short-listed c2 and c5 and refused c1. The final review caught that this broke the plan's own rule, and the piles above follow the rule.
- **The tally's line column** holds `5/1` where the two asks named different lines (c3–c6).
