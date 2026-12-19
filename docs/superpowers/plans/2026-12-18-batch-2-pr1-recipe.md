# Batch 2, pull request 1: the carbine's recipe and frozen measures — implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** a carbine recipe (eight numbers and a seed) is checked against its ranges and gives its frozen measures:
length, weight and four attachment points. Everything is in the rule library, where Stryker judges it.

**Architecture:**
- **The rule library** gets three files in `src/Gametest.Logic`: `CarbineRecipe.cs`, `CarbineMeasures.cs` and
  `CarbineRecipeLine.cs`, the reader of one line of the owner's recipe list.
- **There is no engine and no form.** The form is pull request 2.

**Tech Stack:** .NET 10, xunit, Stryker.NET (weekly).

**Spec:** `docs/superpowers/specs/2026-12-18-batch-2-roadmap.md`, pull request 1 and "What a carbine is, here".
The owner approved it on 18 December 2026.

## Global Constraints

- **Units inside the library are integers.**
  - Lengths are in millimetres.
  - The barrel diameter is in tenths of a millimetre.
  - The grip angle is in tenths of a degree.
  - Weight is in grams.
  - The recipe list's decimals are turned into these units when read, rounded half away from zero.
- **The ranges, inclusive, from the roadmap:**
  - barrel 280–440 mm;
  - barrel diameter 160–260 tenths of a mm;
  - receiver 220–300 mm;
  - receiver height 50–80 mm;
  - stock 200–280 mm;
  - grip angle 100–250 tenths of a degree;
  - magazine 120–240 mm;
  - sight height 30–70 mm;
  - seed any non-negative int.

  A value outside its range throws `ArgumentOutOfRangeException` whose message names the field, for example
  `barrel_cm`.
- **The axes.** x runs along the bore, positive forward; y runs up. The origin is the rear face of the receiver, on
  the bore axis. The receiver spans x 0..R and y −H/2..+H/2. The stock spans x −S..0, the barrel x R..R+B.
- **The frozen measures**, each rounded half away from zero to a whole mm or g. B, R, H, S, M and h are in mm; d is
  the barrel diameter in mm; θ is the grip angle.
  - **Overall length:** `S + R + B`.
  - **Weight**, the sum of the parts:
    - barrel: steel tube, outer diameter d, bore 0.4·d, length B, at 7.85 g/cm³;
    - receiver: steel box R × H × 30 mm, filled to 35 %, at 7.85 g/cm³;
    - stock: polymer, S × 110 mm × 40 mm, filled to 30 %, at 1.2 g/cm³;
    - grip: 60 g;
    - magazine: polymer, M × 70 mm × 25 mm, filled to 35 %, at 1.2 g/cm³;
    - sight: 120 g + 2 g per mm of sight height.
  - **Attachment points**, as (x, y) in mm:
    - butt: (−S, 0);
    - grip hand: (0.25·R − 60·sin θ, −H/2 − 60·cos θ);
    - support hand: (R + 0.3·B, −d/2 − 20);
    - sight line: (0.5·R, H/2 + h).
- **The recipe-list line:**
  - The columns are in the roadmap's order: `name`, the eight numbers, then `seed`.
  - Fields are separated by one tab, or by one or more spaces (the roadmap promises both).
  - The header line is recognised and skipped.
  - A line with the wrong number of fields, or a field that is not a number, throws `FormatException`. The message
    names the line's `name` and the field.
- **Measures come from the recipe alone.** Every type is a value, without mutable state.
- **Tests:** test-first. Stryker's mutation score is green (80+) on every new file.
- Commit messages are in English and end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

- **Every range is checked at both ends,** including the exact limit, which is allowed.
- **Rounding of .5 values:** 24.5 mm gives 245 tenths, and 17.5° gives 175 tenths of a degree.
- **The 20 recipes of the roadmap** each read and measure without an error. A test holds them as a string, copied
  from the roadmap.
- **The middle carbine** (36, 21, 26, 6.5, 24, 17.5, 18, 5) is 860 mm long. The roadmap's shortest is 780 mm and its
  longest 940 mm.
- **Spaces in place of tabs** read the same.

---

### Task 1: The recipe, its measures and the recipe line

**Files:**
- Create: `src/Gametest.Logic/CarbineRecipe.cs`, `CarbineMeasures.cs` and `CarbineRecipeLine.cs`
- Test: `tests/Gametest.Logic.Tests/CarbineRecipeTests.cs`, `CarbineMeasuresTests.cs` and
  `CarbineRecipeLineTests.cs`

**Interfaces (produces):**
- `public sealed record CarbineRecipe`:
  - properties `BarrelMm`, `BarrelDiameterTenthMm`, `ReceiverMm`, `ReceiverHeightMm`, `StockMm`,
    `GripAngleTenthDeg`, `MagazineMm`, `SightHeightMm` and `Seed`, all `int`;
  - the constructor validates every field.
- `public readonly record struct Point2(int X, int Y)`.
- `public sealed record CarbineMeasures(int OverallLengthMm, int WeightG, Point2 Butt, Point2 GripHand, Point2 SupportHand, Point2 SightLine)`
  - with `static CarbineMeasures Of(CarbineRecipe r)`;
  - and `string ToLine(string name)`: one tab-separated line `name length weight buttX buttY gripX gripY supportX supportY sightX sightY`,
    which pull request 3 writes to `measures/carbine.tsv`.
- `public static class CarbineRecipeLine`:
  - `bool IsHeader(string line)`;
  - `(string Name, CarbineRecipe Recipe) Parse(string line)`.

- [ ] **Write the failing tests:**
  - each range at both ends, and one past each end;
  - the rounding cases;
  - the middle carbine's measures, every value worked out by hand in the test's comment;
  - the shortest and longest lengths;
  - all 20 roadmap recipes;
  - tabs and spaces;
  - the header;
  - the bad lines.
- [ ] Run them, and see them fail.
- [ ] Implement.
- [ ] Run the strict build and all tests, and the mutation check (`tools/mutation.sh src/Gametest.Logic`, then
  `tools/mutation-summary.sh`): every file green.
- [ ] Commit.

### Task 2: The pull request

- [ ] Push `batch2/pr1-recipe`, based on `batch1/pr6-frames`, and open a pull request into `batch1/pr6-frames`.
- [ ] **Body:** a line "Nothing to play: …", what it does, the mutation lines, and the rulings.
- [ ] Watch CI. At most 12 pushes.
