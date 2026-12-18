# Batch 2, pull request 5: the trial — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Six candidate carbine generators are drawn on the development machine's own graphics, judged pair by pair by a blind AI judge against the owner's look sheet, and handed to the owner's telephone in three piles.

**Architecture:** A `CarbineStyle` (receiver profile, stock shape, magazine rake) lets `CarbineForm` build six candidates from the same recipe and frozen measures. The Godot drawer draws one candidate's page of four carbines (`--style`), locally on the Intel GPU through a headless Weston compositor, and in CI into the telephone pages when `trial/carbine/candidates.tsv` lists the candidates. Two scripts make the blind pairs and tally the judge's answers; the controller runs the judge as a fresh subagent per round and posts the piles beside CI's comment.

**Tech Stack:** .NET 10 (strict), xUnit, Godot 4.7.1 .NET (Forward+, Vulkan), Weston (headless, GL renderer) with Godot's Wayland display driver, bash/awk.

**Spec:** `docs/superpowers/specs/2026-12-18-batch-2-roadmap.md`, section "5. The trial"; `docs/ai-handover.md` section 7.3 (the AI's eye). Owner's yes to the roadmap on 18 December 2026; owner chose Weston for the GPU drawing on 18 December 2026 and installs it.

## Global Constraints

- **No locked path is touched** (the roadmap's table: none for this pull request). `ci.yml` is not changed: CI shows the candidates through the existing `sheets-review` job, because the drawer writes them into `phone/`.
- **The default style is today's form, byte for byte:** `CarbineForm.Build(recipe)` equals `CarbineForm.Build(recipe, CarbineStyle.Plain)`, and the sheets and `carbine.tsv` drawn without `--style` are byte for byte those of the base commit.
- **A style changes only shapes, never measures or attachments.** Every style, for every recipe of `recipes/carbine.tsv`, passes `CarbineChecks.FirstFailure` (null), keeps the form's x extent equal to `-StockMm` … `ReceiverMm + BarrelMm` within 1e-4 m, and keeps the grip, magazine, stock, barrel and sight post touching the receiver. `Extrude.Prism` takes only convex outlines, so every outline is convex.
- **The three shape options**, in mm, with `rec` = ReceiverMm, `top` = ReceiverHeightMm / 2, `s` = StockMm, `M` = MagazineMm, `front` = 0.85 rec:
  - receiver `Box`: `(0,-top) (rec,-top) (rec,top) (0,top)` (today's); `Chamfered`: the two top corners cut 12 mm: `(0,-top) (rec,-top) (rec,top-12) (rec-12,top) (12,top) (0,top-12)`; `Bevelled`: all four corners cut 6 mm.
  - stock `Wedge`: `(-s,-top-50) (-s,top) (0,top) (0,-top)` (today's); `Straight`: `(-s,-top) (-s,top) (0,top) (0,-top)`; `Tapered`: `(-s,-top-50) (-s,top+10) (0,top) (0,-top)`.
  - magazine `rake` (fraction of M the bottom moves forward): `0` (today's) or `0.15`: `(front-70,-top) (front,-top) (front+0.15M,-top-M) (front-70+0.15M,-top-M)`.
- **The six candidates** (`CarbineStyle.Candidates`, in this order, names verbatim): `c1` Box/Wedge/0 (= `Plain`), `c2` Chamfered/Wedge/0.15, `c3` Box/Straight/0.15, `c4` Chamfered/Tapered/0, `c5` Bevelled/Tapered/0.15, `c6` Bevelled/Straight/0.
- **A candidate's page** is one 800 × 1200 page in the layout of `PhoneLayout` without approved sheets, holding carbines **2, 6, 10 and 14** of `recipes/carbine.tsv` (1-based: barrel-long, receiver-long, stock-long, magazine-long) drawn in that style, lit over silhouette.
- **The drawer:** `--style=<name>` draws the sheets in that style; `--page-only` with it writes only `<out>/candidate-<name>.png` (the candidate's page). With `--trial=<file>` (header `style`, then one style per line; changed after the final review, which found that fixed letters collide with the sheet's own pages once a sheet is approved) it appends each listed candidate's page to `phone/`, lettered after the sheet's last page (`PhoneLayout.TrialLetters`), and `pages.tsv` gets one line per carbine on it with the name `<style>: <recipe name>`. Unknown style: fail in words.
- **`tools/draw-sheet.sh`:** passes `--trial=<repo>/trial/<kind>/candidates.tsv` when that file exists; `STYLE=<name>` passes `--style`; `PAGE_ONLY=1` passes `--page-only` and checks the one PNG; `DRAWER_DISPLAY=wayland` starts its own `weston --backend=headless --renderer=gl --socket=<unique>` (stopped on exit, by its own pid), runs Godot with `--display-driver wayland` and without xvfb, and prints the line of Godot's log that names the Vulkan device.
- **The GPU drawing counts only if Godot's log names the Intel device** (`Intel(R) UHD Graphics 630`), not `llvmpipe`. If Weston cannot give it, stop and report; do not fall back silently.
- **Blind pairs:** `tools/trial-pairs.sh <pages-dir> <round-dir>` takes `candidate-*.png` and, for every unordered pair, writes `ask-NN/A.png` and `ask-NN/B.png` twice, the second time swapped, numbering asks in a shuffled order from a fixed seed (`TRIAL_SEED`, default 1); the key `round-dir/key.tsv` (`ask	A	B`) is written beside, never inside, the ask folders. 6 candidates give 15 pairs, 30 asks.
- **The judge's answers:** `round-dir/answers.tsv`, header `ask	winner	line	evidence`; `winner` is `A` or `B`; `line` is a look-sheet number 1–8 that the loser breaks, or `none`; `evidence` is what in the picture shows it.
- **The tally:** `tools/trial-tally.sh <round-dir>` joins key and answers and writes `round-dir/tally.tsv` (`pair	winner	loser	line	label`): label `stable` when both asks name the same candidate, `turned` when they differ, `no visible ground` when both lines are `none`. A pair labelled `turned` has winner `-`. It also prints each candidate's stable wins, most first. Missing or malformed answers: fail in words naming the ask.
- **The judge's budget:** at most 100 pairs for the carbine, all rounds together; at most 6 rounds.
- **Records** are committed under `trial/carbine/`: `candidates.tsv`, and per round `round-N/` with `key.tsv`, `answers.tsv`, `tally.tsv`; the judge's pictures are not committed (they are drawn again from the code).

## Review Focus

1. **A style whose part stops touching the receiver for an extreme recipe** (shortest receiver 220 mm with 15 % rake on a 240 mm magazine): the shape checks over all 20 recipes × 6 styles must catch it.
2. **The default sheets drifting:** any change to `Build(recipe)` would change every approved sheet later; byte-identity with the base commit is checked.
3. **The judge seeing more than it should:** the key must never sit in or under an ask folder, and the folder names must not reveal which candidate is which.
4. **An odd answers file** (a missing ask, a winner of `C`, a line of `9`): the tally fails in words rather than inventing a pile.
5. **Weston left running** after a failed draw: the script must stop the compositor it started, and only that one.

---

### Task 1: the styles and the six candidates

**Files:**
- Create: `src/Gametest.Generators/CarbineStyle.cs`
- Modify: `src/Gametest.Generators/CarbineForm.cs`
- Test: `tests/Gametest.Generators.Tests/CarbineStyleTests.cs`

**Interfaces:**
- Produces: `public enum ReceiverProfile { Box, Chamfered, Bevelled }`, `public enum StockShape { Wedge, Straight, Tapered }`, `public sealed record CarbineStyle(string Name, ReceiverProfile Receiver, StockShape Stock, float MagazineRake)` with `public static CarbineStyle Plain` (= c1) and `public static IReadOnlyList<CarbineStyle> Candidates` and `public static CarbineStyle? Named(string name)`; `CarbineForm.Build(CarbineRecipe r, CarbineStyle style)`; `Build(r)` calls it with `Plain`.

- [ ] **Step 1: Failing tests**
  - `PlainIsTodaysForm` — for every recipe of the roadmap list already in `CarbineFormTests`, `Build(r)` and `Build(r, CarbineStyle.Plain)` give equal positions, normals and indices.
  - `EveryCandidatePassesTheShapeChecks` — for all 20 recipes × 6 candidates: `CarbineChecks.FirstFailure` is null; the x extent is `-StockMm/1000` … `(ReceiverMm+BarrelMm)/1000` within 1e-4.
  - `CandidatesAreSixInOrder` — names `c1`…`c6` and their options exactly as the Global Constraints list.
  - `ChamferedCutsTheTopCorners` — for one recipe, the receiver of `c2` has no vertex at `(0, top)` or `(rec, top)` and has one at `(12, top)` mm.
  - `RakedMagazineLeansForward` — for one recipe, the magazine of `c2` has its lowest points at x ≥ `front - 70 + 0.15 M - 0.5` mm.
  - `NamedFindsCandidatesOnly` — `Named("c4")` is c4; `Named("c7")` and `Named("")` are null.
- [ ] **Step 2: Run, see them fail.** `dotnet test tests/Gametest.Generators.Tests -c Release`
- [ ] **Step 3: Implement** per the Global Constraints.
- [ ] **Step 4: Strict build and all tests pass.** `dotnet build Gametest.slnx -c Release -warnaserror && dotnet test Gametest.slnx -c Release`
- [ ] **Step 5: Commit.**

### Task 2: the drawer draws a style, a candidate's page and the trial pages

**Files:**
- Modify: `client/SheetDrawer.cs`, `tools/draw-sheet.sh`
- Modify: `src/Gametest.Generators/PhoneLayout.cs` only if a helper is needed for the candidate page (it is the 4-carbine layout of `Pages(4, false)[0]`).

**Interfaces:**
- Consumes: `CarbineStyle.Named`, `CarbineForm.Build(r, style)`, `PhoneLayout`.
- Produces: the drawer options and `draw-sheet.sh` variables of the Global Constraints.

- [ ] **Step 1:** `--style`, `--page-only`, `--trial` in the drawer, failing in words on an unknown style or a malformed trial file. The candidate page is cut from that style's two sheets exactly as a phone page is.
- [ ] **Step 2:** `draw-sheet.sh`: `STYLE`, `PAGE_ONLY`, the trial file, and `DRAWER_DISPLAY=wayland` with its own Weston (trap stops it by pid). Print the device line.
- [ ] **Step 3: Verify locally:**
  - without options: sheets, `carbine.tsv` and `phone/` byte for byte those of the base commit (draw from the base first);
  - `STYLE=c2 PAGE_ONLY=1` → `candidate-c2.png`, 800 × 1200; Read it and say what you see;
  - with a scratch `trial/carbine/candidates.tsv` (`F c2`, `G c5`) → `phone/F.png`, `G.png` and 8 more lines in `pages.tsv`; remove the scratch file afterwards;
  - if `weston` is installed: `DRAWER_DISPLAY=wayland STYLE=c1 PAGE_ONLY=1` → the printed device line names the Intel GPU, and no `weston` process of yours is left after it (also after a forced failure, such as an unknown style). If `weston` is not installed, report that and skip this check.
- [ ] **Step 4:** strict client build, all tests, commit.

### Task 3: blind pairs and the tally

**Files:**
- Create: `tools/trial-pairs.sh`, `tools/trial-tally.sh`, `tools/trial.test.sh`

- [ ] **Step 1: `tools/trial.test.sh`** (bash only, no node; small fake PNGs may be any bytes): 3 candidates give 3 pairs and 6 asks, each pair asked in both orders; the key is outside every ask folder and ask folder names are `ask-NN` only; the same seed gives the same numbering, another seed another; the tally labels a consistent pair `stable`, a flipped pair `turned`, a pair with both lines `none` `no visible ground`; a missing ask, a winner `C` and a line `9` each fail with a message naming the ask.
- [ ] **Step 2:** see it fail; implement both scripts per the Global Constraints; see it pass (`bash tools/trial.test.sh` prints `trial: N of N`).
- [ ] **Step 3:** commit.

### Task 4: the trial (controller)

- [ ] **Step 1:** draw the six candidate pages on the GPU (`DRAWER_DISPLAY=wayland STYLE=cN PAGE_ONLY=1`), checking the device line each time.
- [ ] **Step 2:** round 1: `trial-pairs.sh` into a scratch round dir; dispatch **a fresh judge subagent** given only the look sheet text (from `main`'s `look/carbine.md`), the ask folders' `A.png`/`B.png` paths and the answer format; never the key, the code, the plan or the builder's report. Copy `key.tsv`, `answers.tsv` and the tally into `trial/carbine/round-1/`.
- [ ] **Step 3:** rounds 2–6 only if a candidate is mended: a mend changes that candidate's style values (within the Global Constraints), then that candidate is judged against the round's two best; stop at 6 rounds or 100 pairs.
- [ ] **Step 4:** the piles: the short list (three to five candidates with the most stable wins and no stable loss on line 1 or 2), the refused (the rest, each with the line it lost on most), the sample (one refused drawn at random with the round's seed, and every candidate of a `turned` pair). Write `trial/carbine/candidates.tsv` lettering the candidates after the sheet's pages (F onward) and commit the record.
- [ ] **Step 5:** after CI's comment shows the candidate pages, post the AI's comment beside it: each pile by letter, with the judge's line and label, no picture.
