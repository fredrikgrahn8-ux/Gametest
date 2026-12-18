# Batch 4: the ground's numbers, Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The small world's ground (4 by 4 km, a ridge, a valley, a fjord's arm, the border at x = 0) as numbers in
the rule library, the same to the centimetre on Windows and Linux, shown as one picture on the telephone.

**Architecture:**
- **FastNoiseLite** comes in unchanged, as a project of its own: `src/ThirdParty.FastNoiseLite`.
- **The ground** lives in `Gametest.Logic` under `Ground/`. That keeps it under Stryker, because terrain height is
  on the hand-over's list as "the rule library".
- **The coarse map** is baked once from the seed: an 8 m grid of whole centimetres.
- **The height at a point** is the coarse map read between its grid points with integer arithmetic, plus FastNoiseLite
  detail rounded to whole centimetres.
- **The known answers** are a TSV file of 1,000 points. CI's job `ground-same` compares them on Windows and Linux.
- **The picture** is a page `ground.png` written by the sheet drawer into the telephone pages. Batch 2's comment
  already shows every page found there.

**Tech Stack:** .NET 10 strict build (warnings are errors, CA1707, S1244: no float ==, S2245: no System.Random),
xUnit, FastNoiseLite (C#, MIT, unchanged), Godot 4.7.1 .NET for the picture.

**Spec:** `docs/superpowers/specs/2026-12-18-batches-3-5-roadmap.md` (on branch `batch3/pr1-load`), section
"Batch 4". The owner approved it in full on 18 December 2026, including the job `ground-same` in `ci.yml` and
FastNoiseLite.

## Global Constraints

**The small world:**
- x and z both run from −200 000 cm to +200 000 cm, in the same coordinates as `State` and `Partition`;
- the border between the two cell servers is x = 0.

**The landscape:**
- A ridge runs north to south in the east half, its crest about 1.2 km east of the border and 180 to 220 m above
  sea level.
- A valley runs north to south in the west half, its floor about 1.2 km west of the border and 20 to 40 m above sea
  level.
- A fjord's arm comes in from the south-west corner, its water surface at 0. The bottom is below 0 and is not drawn.
- The heights come only from the rules and the seed. The seed of the small world is 1.

**The coarse map:** a grid point every 800 cm, so 501 × 501 points. Each height is an `int` in centimetres.

**`Ground.HeightCm(int xCm, int zCm) -> int`:**
- the coarse map is read between grid points with integer arithmetic only, rounded half away from zero;
- the detail is FastNoiseLite `OpenSimplex2` fractal FBm, 3 octaves, frequency 1/64 per metre, with an amplitude
  of ±150 cm;
- the result is rounded to whole centimetres;
- a point outside the small world throws `ArgumentOutOfRangeException`.

**`Ground.Passable(int xCm, int zCm) -> bool`:**
- the slope is measured over 100 cm in x and in z;
- the point is passable when both height differences are at most 100 cm, which is 45°;
- integer comparison only.

**Floating point:**
- No `Math.Sin`, `Cos`, `Tan`, `Pow`, `Exp` or `Log` (or the `MathF` kin) in `Ground/`.
- FastNoiseLite's own source uses only `Math.Sqrt`. It is correctly rounded by IEEE 754, so it is allowed. Task 1
  re-checks this on the file as brought in.

**The known answers:**
- the file is `tests/ground/known-heights.tsv`, with the header `x_cm	z_cm	height_cm	passable` and 1,000 rows;
- the points come from a fixed integer sequence (SplitMix64, seed 2026), never System.Random;
- the file is written on Linux by the AI;
- the test fails on any difference, reading as `ground: <k> of 1000 points differ, first at x=<x> z=<z>: <a> here,
  <b> in the file`.

**The job `ground-same`:**
- it runs the known-answers test on `windows-latest` and on `ubuntu-latest`;
- its last line is `ground: 1000 of 1000 points the same on <os>`;
- it is among the jobs `judges` needs.

**The picture `ground.png`:**
- 800 × 800 px, the small world from above, north up;
- grey by height (0 m black, 250 m white), shaded from the west;
- water at height ≤ 0 is blue;
- the border at x = 0 is a thin red line;
- "ridge" and "valley" are written at their crests and floors;
- it is written to the sheet drawer's `phone/` folder, never into the approve candidates.

**FastNoiseLite:**
- `src/ThirdParty.FastNoiseLite/FastNoiseLite.cs` is byte-for-byte the upstream file, SHA-256
  `605090835008f4ef58fc39cdfa15df5051a4f5575d5e01fd7d355b9f67b0160e`;
- its `LICENSE` sits beside it, and a `SOURCE.md` names the upstream URL, the commit and the date;
- it is never edited.

**Locked paths and the build:**
- no locked path is touched, except `.github/workflows/ci.yml` for `ground-same` (the controller edits it, Task 3);
- the strict build is green with the vendored file in it, without editing the file and without changing a locked
  path to do so.

**Commits** end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

- **Points exactly on a grid line or corner,** and the four corners of the small world (±200 000): no index out of
  range, and the same height whichever side the point is approached from.
- **Negative coordinates:** integer division and rounding must not shift the west and south halves by one grid
  step. C# `/` truncates toward zero, so the floor must be used.
- **The fjord arm:** points in the water give heights ≤ 0, and `Passable` treats water as not passable on foot.
- **Determinism inside one run:** the same point asked twice, or in a different order, gives the same answer. The
  noise object holds no state between calls.
- **Stryker:** `Ground/` code is mutated, and its tests kill mutants in the interpolation and slope edges (≤ against <).

---

## Pull request 4.1: FastNoiseLite and the coarse map

### Task 1: FastNoiseLite brought in; the planet's numbers and the coarse map

**Files:**
- Create: `src/ThirdParty.FastNoiseLite/ThirdParty.FastNoiseLite.csproj`, `FastNoiseLite.cs` (copied from
  `/tmp/claude-1000/-home-fredrik-Gametest/3293736e-db7e-50b6-97ae-3c0d00149f23/scratchpad/dl-fnl/FastNoiseLite.cs`,
  checked against the SHA-256), `LICENSE` (from the same folder), `SOURCE.md`
- Create: `src/Gametest.Logic/Ground/PlanetBase.cs`, `src/Gametest.Logic/Ground/CoarseMap.cs`
- Modify: `src/Gametest.Logic/Gametest.Logic.csproj` (a reference to the new project), and the solution file
- Test: `tests/Gametest.Logic.Tests/Ground/CoarseMapTests.cs`

**Interfaces:**
- Produces:
  - `public sealed record PlanetBase(int Seed)`, with `public static PlanetBase SmallWorld { get; }` (seed 1).
    Only the seed for now; the other base numbers of 14.2 come with layers 2 and on.
  - `public sealed class CoarseMap`:
    - `public const int StepCm = 800`, `public const int HalfSizeCm = 200_000`, `public const int Points = 501`;
    - `public static CoarseMap Bake(PlanetBase planet)`;
    - `public int HeightAtGridCm(int i, int j)`, where i is along x and j along z, 0..500, and i = 0 is
      x = −200 000.
  - The landscape rules are private, and each is named for what it makes: `Ridge`, `Valley`, `FjordArm`. They use
    FastNoiseLite only for gentle unevenness along the crest and the floor. Each is commented with the concept
    section it reads (14.2, layer 1).

**How the strict build stays green with an unedited third-party file.** This is the task's first job; report which
way worked.
1. Try first: the csproj marks the file as generated without editing it. Use
   `<Compile Update="FastNoiseLite.cs" ... />` metadata if the compiler honours it, or include it under a link
   name ending in `.generated.cs`. Analyzers and SonarCloud skip generated code by default.
2. Look up the `Directory.Build.*` and `.editorconfig` rules that bind it, without changing either: they are locked.
3. If no way keeps the strict build and SonarCloud quiet without touching a locked path or the file, stop with
   status BLOCKED and say exactly which warnings or rules remain. The controller then asks the owner.

- [ ] **Step 1:** Bring the file in and check its SHA-256 (`sha256sum`). Re-check that its only `Math`/`MathF` use is
  `Math.Sqrt`. Build strictly. Settle the generated-code question above.
- [ ] **Step 2: Write the failing tests:**
  - **`SameSeedSameMap`:** two `Bake(SmallWorld)` give equal heights at every grid point.
  - **`OtherSeedOtherMap`:** seed 2 differs at more than half the points.
  - **`RidgeCrestStandsBetween180And220Metres`:** the highest point of the column at x ≈ +120 000 is
    18 000..22 000 cm.
  - **`ValleyFloorLiesBetween20And40Metres`:** the lowest point of the column at x ≈ −120 000, outside the fjord's
    arm, is 2 000..4 000 cm.
  - **`FjordArmIsWaterInTheSouthWestCorner`:** the grid points within 300 m of (−200 000, −200 000) are ≤ 0.
  - **`MapHas501By501Points`**, and indices −1 and 501 throw.
- [ ] **Step 3: Implement** `PlanetBase` and `CoarseMap`.
- [ ] **Step 4: Run** the strict build and all tests. Run the Stryker command of `tools/mutation.sh` on the Logic
  project, if it runs in under 15 minutes, and report the score for `Ground/`.
- [ ] **Step 5: Commit:** "FastNoiseLite comes in unchanged, and the small world's coarse map is baked from its seed".

---

## Pull request 4.2: height and passability at a point; the known answers

### Task 2: Ground.HeightCm, Ground.Passable, the known answers

**Files:**
- Create: `src/Gametest.Logic/Ground/Ground.cs`
- Create: `tests/ground/known-heights.tsv` (written by the test's write mode, on Linux)
- Test: `tests/Gametest.Logic.Tests/Ground/GroundTests.cs`, `tests/Gametest.Logic.Tests/Ground/KnownHeightsTests.cs`

**Interfaces:**
- Consumes: `CoarseMap`, `PlanetBase.SmallWorld`.
- Produces:
  - `public sealed class Ground`:
    - `Ground(CoarseMap map, int seed)`;
    - `public static Ground SmallWorld { get; }`: lazily baked, then shared;
    - `int HeightCm(int xCm, int zCm)`;
    - `bool Passable(int xCm, int zCm)`.
  - `KnownHeightsTests.TheSmallWorldIsTheSameAsTheFile`. Its failure message has exactly the form in the Global
    Constraints. When the environment variable `GROUND_WRITE_KNOWN` names a path, it writes the file there and is
    skipped instead of compared. Its last output line (via `ITestOutputHelper`) is
    `ground: 1000 of 1000 points the same on <RuntimeInformation.OSDescription's first word>`.

- [ ] **Step 1: Write the failing tests:**
  - **`HeightOnAGridPointIsTheMapsPlusDetail`:** with detail amplitude 0 (an internal constructor overload for
    tests), heights on grid points equal `HeightAtGridCm`.
  - **`HeightBetweenGridPointsIsInterpolatedWithIntegers`:** with amplitude 0, the middle of four known corners is
    their rounded mean.
  - **`NegativeCoordinatesUseTheFloorCell`:** with amplitude 0, x = −1 is interpolated between grid i = 249 and
    250, not between 250 and 251.
  - **`CornersAndEdgesOfTheSmallWorldAnswer`:** (±200 000, ±200 000) do not throw; ±200 001 throws.
  - **`DetailStaysWithinItsAmplitude`:** over 10 000 seeded points, |height − amplitude-0 height| ≤ 150.
  - **`SlopeOfExactly45DegreesIsPassable`** and **`SlopeJustOver45IsNot`**, using a test map built from a given grid.
  - **`WaterIsNotPassableOnFoot`:** a height ≤ 0 is not passable.
  - **`TheSmallWorldIsTheSameAsTheFile`.**
- [ ] **Step 2: Implement** `Ground`. Write the file with `GROUND_WRITE_KNOWN=$PWD/tests/ground/known-heights.tsv
  dotnet test --filter TheSmallWorldIsTheSameAsTheFile`. Then run the test again without the variable: it must pass.
- [ ] **Step 3: Run** the strict build, all tests, and Stryker as in Task 1.
- [ ] **Step 4: Commit:** "Height and passability at any point of the small world, and a thousand known answers".

---

## Pull request 4.3: the check on Windows and Linux, and the picture

### Task 3: `ground-same` (controller edits ci.yml) and `ground.png`

**Files:**
- Modify (controller only, with the owner's yes of 18 December 2026): `.github/workflows/ci.yml`
  - a new job `ground-same` with `strategy.matrix.os: [ubuntu-latest, windows-latest]`. It checks out, sets up
    .NET as the `build` job does, and runs
    `dotnet test tests/Gametest.Logic.Tests --filter TheSmallWorldIsTheSameAsTheFile --logger "console;verbosity=detailed"`.
    Its last step prints the test's `ground:` line, and it has `timeout-minutes: 15`;
  - `ground-same` added to the jobs `judges` needs;
  - one line for it in the file's header comment.
- Modify (implementer): `client/SheetDrawer.cs` (or a new `client/GroundPicture.cs` used by it) and
  `tools/draw-sheet.sh`:
  - after the carbine's pages, the drawer writes `phone/ground.png` and a row `ground	-	small-world` in
    `phone/pages.tsv`;
  - it reads heights from `Ground.SmallWorld` through the client's existing reference path to `Gametest.Logic`.
    Add the reference if the client lacks it.

- [ ] **Step 1 (controller):** edit ci.yml. Check it with `actionlint` if installed, else with a YAML parse.
- [ ] **Step 2 (implementer): Write the picture.** It is drawn on the CPU into a Godot `Image` (no 3D), pixel by
  pixel from `HeightCm` at 5 m a pixel. The shading is the difference to the western neighbour. Draw it twice on the
  GPU Weston set-up of `tools/draw-sheet.sh` and `cmp` the two runs: they must be byte-identical. The carbine's
  pages and sheets must be byte-identical to before (`cmp`).
- [ ] **Step 3:** Run the strict build and all tests, then commit: "The ground is checked on Windows and Linux, and
  drawn for the telephone".

### After the tasks (controller)

- **Open three pull requests,** stacked on `batch2/pr6-bench` (#44): 4.1, then 4.2 on it, then 4.3 on 4.2.
  - *Ruling:* not from `main` as the roadmap said, because the picture needs batch 2's telephone pages.
  - What it costs: batch 4 merges after batch 2.
- **4.3's body** carries the owner's two sentences from the roadmap and the reply form. It also says that the
  scene frames and the carbine's sheets are unchanged.
