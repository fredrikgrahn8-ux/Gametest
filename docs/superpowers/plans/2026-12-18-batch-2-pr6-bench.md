# Batch 2 PR6: the carbine's test bench, Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A test bench in the client where the owner moves the carbine's eight numbers on sliders, picks one of the
four go-on forms (c1, c2, c4, c5), shows the twenty locked recipes, and stands a hundred random carbines side by side,
so the three sentences of `sentences/carbine-bench.feature` can be played.

**Architecture:** Everything that can be decided without the engine (slider ranges, the middle recipe, one slider's
change, a hundred seeded random recipes, the grid, the embedded recipe list) lives in `src/Gametest.Generators` as
`CarbineBench`, with tests. The client gets a thin `Bench` node, built in code, reached from a new start-menu button
and from a `--bench` start option; it draws with the same `MeshAdapter` path the sheet drawer uses.

**Tech Stack:** .NET 10 strict build (warnings are errors, CA1707: no underscores in test names, S1244: no float ==),
xUnit, Godot 4.7.1 .NET.

**Spec:** the roadmap of batch 2 (approved 18 December 2026), section 6, and `sentences/carbine-bench.feature` on
main (the owner's three sentences).

## Global Constraints

- Sentence 1: with every slider at the middle, barrel length from shortest to longest changes only the barrel; the
  overall length shown beside it goes 78 → 94 cm (stock 240 + receiver 260 + barrel 280 → 440 mm).
- Sentence 2: "Sheet" shows the twenty recipes of `recipes/carbine.tsv`, in file order, in the sheet's 5 × 4 order
  (`SheetLayout.CellCentre(index)`), in the style chosen on the bench.
- Sentence 3: "Random" stands a hundred carbines side by side within five seconds; the time it took is shown on
  screen; every one passes `CarbineChecks.FirstFailure(parts) == null` (nothing floating).
- The bench's forms are exactly c1, c2, c4 and c5 (`CarbineStyle.Named`), labelled with the trial letters the owner
  answered on #43: "F (c1)", "G (c2)", "I (c4)", "J (c5)"; c1 is chosen at start.
- Slider ranges are the recipe's own (`CarbineRecipe`): barrel 280–440 mm, barrel diameter 16.0–26.0 mm, receiver
  220–300 mm, receiver height 50–80 mm, stock 200–280 mm, grip angle 10.0–25.0°, magazine 120–240 mm, sight height
  30–70 mm. The middle is the midpoint of each (360, 210, 260, 65, 240, 175, 180, 50; seed 0).
- Slider labels use the owner's words: "barrel length", "barrel diameter", "receiver length", "receiver height",
  "stock length", "grip angle", "magazine length", "sight height".
- Beside the sliders, live: overall length in cm with one decimal and weight in g, from `CarbineMeasures.Of`.
- `recipes/carbine.tsv` is locked: it is read, never written; the client embeds it from `../recipes/carbine.tsv`.
- No locked path is changed by Tasks 1–2. Tasks 3–5 are not run until the owner has approved the sheets (see Part 2).
- Commits end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

- A slider dragged quickly: the carbine and the measures follow without piling up meshes (old carbine freed each time).
- "Random" pressed twice: the second hundred replace the first; the shown time is the second press's.
- "Sheet" after the style is changed: the twenty are redrawn in the new style, same order.
- The style changed while sliders are off-middle: the slider recipe is kept, only the form changes.
- The bench left with "Back" and opened again: it starts at the middle and c1 again, and the start menu works.

---

## Part 1: the bench (built now)

### Task 1: CarbineBench, the engine-free bench

**Files:**
- Create: `src/Gametest.Generators/CarbineBench.cs`
- Test: `tests/Gametest.Generators.Tests/CarbineBenchTests.cs` (follow the existing test project's folder name)

**Interfaces:**
- Consumes: `CarbineRecipe`, `CarbineMeasures.Of`, `CarbineRecipeLine.IsHeader/Parse`, `CarbineForm.Build(r, style)`,
  `CarbineChecks.FirstFailure`, `CarbineStyle.Named`.
- Produces:
  - `public sealed record BenchSlider(string Key, string Label, int Min, int Max, int Scale, string Unit)` —
    `Scale` 10 for the tenth-unit numbers (diameter, grip angle), 1 otherwise; values are in recipe units.
  - `public static class CarbineBench` with
    - `IReadOnlyList<BenchSlider> Sliders` (eight, in the recipe's order; keys `barrel`, `barrel-diameter`,
      `receiver`, `receiver-height`, `stock`, `grip-angle`, `magazine`, `sight-height`);
    - `CarbineRecipe Middle()`;
    - `int ValueOf(CarbineRecipe r, string key)`;
    - `CarbineRecipe With(CarbineRecipe r, string key, int value)` (throws `ArgumentException` naming the key for
      an unknown key; out-of-range values are refused by `CarbineRecipe` itself);
    - `IReadOnlyList<(string Label, CarbineStyle Style)> Styles` (F c1, G c2, I c4, J c5, in that order);
    - `IReadOnlyList<CarbineRecipe> Random(int seed, int count)` — uniform inside each range, deterministic for a
      seed (use `new System.Random(seed)`), seed field = index;
    - `IReadOnlyList<(string Name, CarbineRecipe Recipe)> ReadRecipes(string tsvText)` (skips the header and empty
      lines; errors from `CarbineRecipeLine.Parse` pass through);
    - `(float X, float Y) GridCentre(int index, int columns, float spacingX, float spacingY)` — row-major, row 0 at
      the top, centred on the origin.
  - `public const int RandomCount = 100;`

- [ ] **Step 1: Write the failing tests**
  - `MiddleIsTheMidpointOfEveryRange`: `Middle()` equals `new CarbineRecipe(360, 210, 260, 65, 240, 175, 180, 50, 0)`.
  - `BarrelSliderTakesTheOverallLengthFrom780To940`: `CarbineMeasures.Of(With(Middle(), "barrel", 280)).OverallLengthMm == 780`
    and with 440 `== 940`.
  - `BarrelSliderChangesOnlyTheBarrel`: build `Middle()` with barrel 280 and 440 in each of the four styles; every
    part whose name is not `barrel` has identical vertices and indices; the barrel's x-extent grows by 0.16 m
    (compare with a tolerance, never `==` on floats).
  - `SlidersSpanTheRecipeRanges`: for each slider, `With(Middle(), key, Min)` and `Max` succeed, `Min - 1` and
    `Max + 1` throw `ArgumentOutOfRangeException`; `ValueOf(With(m, key, v), key) == v`.
  - `UnknownSliderIsRefusedByName`: `With(Middle(), "nose", 1)` throws `ArgumentException` whose message contains `nose`.
  - `StylesAreTheFourGoOnForms`: labels `F (c1)`, `G (c2)`, `I (c4)`, `J (c5)` with styles named c1, c2, c4, c5.
  - `RandomGivesAHundredValidCarbinesInEveryStyle`: `Random(1, 100)` has 100 recipes; every one built in each of the
    four styles has `CarbineChecks.FirstFailure == null`; `Random(1, 100)` equals itself on a second call and differs
    from `Random(2, 100)`.
  - `RandomReachesBothEndsOfTheBarrelRange`: across `Random(1, 1000)` the barrel minimum is ≤ 290 and maximum ≥ 430
    (pins that the range is used, not a constant).
  - `ReadRecipesReadsTheLockedList`: reading the repository's `recipes/carbine.tsv` (path found by walking up from
    `AppContext.BaseDirectory` to the folder holding `recipes/`) gives 20 recipes whose first name is `barrel-short`.
  - `GridCentreIsRowMajorAndCentred`: with 10 columns and spacing (1, 0.5): index 0 and index 9 are mirror images
    in x; index 0 has y > 0 and index 99 y < 0; index 10 is directly below index 0.

- [ ] **Step 2: Run them and see them fail** — `dotnet test tests/Gametest.Generators.Tests` → compile failure
  (CarbineBench missing).

- [ ] **Step 3: Implement `CarbineBench`** with the signatures above and XML comments on every public member.

- [ ] **Step 4: Run** `dotnet build -warnaserror` for the solution and `dotnet test` for the Generators tests → all pass.

- [ ] **Step 5: Commit** — `git add src/Gametest.Generators/CarbineBench.cs <test file>`;
  message "The test bench's sliders, forms and random carbines are decided without the engine".

### Task 2: the Bench node in the client

**Files:**
- Create: `client/Bench.cs` (a `Node3D` or `Control` built entirely in code, like `SheetDrawer`)
- Modify: `client/StartMenu.cs`, `client/StartMenu.tscn` (a button `%Bench` with the text "Test bench: carbine",
  in the same container as the measure buttons), `client/Gametest.Client.csproj`
  (`<EmbeddedResource Include="..\recipes\carbine.tsv" LogicalName="carbine.tsv" />`),
  `src/Gametest.Rules/CommandLine.cs` and its tests if `--bench` is parsed there (follow how `SheetDrawer.Asked`
  routes instead if that is simpler; state the choice in the report).

**Interfaces:**
- Consumes: everything Task 1 produces; `MeshAdapter`; the camera, light and material set-up of `SheetDrawer`
  (extract it into a shared internal static helper rather than copying it, if it is private today).
- Produces: `Bench` scene opened by the start-menu button and by the start option `--bench`; with `--bench=random`
  it also presses "Random" once at start and prints one line to standard output:
  `bench: 100 carbines in <ms> ms, <n> floating` (n from `CarbineChecks`).

The screen:

```
┌─ sliders ───────────────┐┌──────────────── 3D view, orthographic, from the side ────────────────┐
│ form  [F (c1) ▾]        ││                                                                       │
│ barrel length   ──●── 36.0 cm ││            (one carbine, or the twenty, or the hundred)        │
│ ... eight sliders ...   ││                                                                       │
│ overall length 86.0 cm  ││                                                                       │
│ weight 3 412 g          ││                                                                       │
│ [Middle] [Sheet] [Random] [Back]                                                                  │
│ 100 carbines in 1.8 s   │└───────────────────────────────────────────────────────────────────────┘
```

- Slider values show in the owner's units: lengths in cm with one decimal, diameter in mm with one decimal, angle in
  degrees with one decimal.
- Moving a slider or the form shows the single carbine again (leaving Sheet or Random view) and updates the measures.
- "Sheet": the twenty from the embedded list, placed at `SheetLayout.CellCentre(i)` scaled to the view, in the
  chosen form. "Random": `CarbineBench.Random(seed, 100)` with a new seed per press (seed shown beside the time),
  placed with `GridCentre(i, 10, …)`; the time is measured with a `Stopwatch` from the press until the hundredth mesh
  is in the tree, and shown as "100 carbines in X.X s" (red text if over 5.0 s).
- The camera fits what is shown (one carbine, 5 × 4, or 10 × 10).
- "Back" frees the bench and returns to the start menu.

- [ ] **Step 1: Write the failing test** for whatever is added to `Gametest.Rules` (if `--bench` goes into
  `CommandLine`): `--bench` and `--bench=random` parse; `--bench=nonsense` is refused in words.
- [ ] **Step 2: Implement** the csproj line, the helper extraction, `Bench.cs`, the menu button and the routing.
- [ ] **Step 3: Build** the solution with `-warnaserror` and run all tests → green, counts reported.
- [ ] **Step 4: Run the bench headless once** under the GPU Weston set-up the sheet drawer uses
  (`weston --backend=headless --renderer=gl --socket=<name> &`, then
  `WAYLAND_DISPLAY=<name> godot --display-driver wayland --path client -- --bench=random`), read the printed
  `bench:` line, stop Godot and Weston by their pids. Expected: `bench: 100 carbines in <ms> ms, 0 floating`, with
  ms < 5000. Put the line in the report. (This is the implementer's check, not the owner's evidence.)
- [ ] **Step 5: Commit** the touched files by path; message "The test bench: eight sliders, four forms, the sheet's
  twenty and a hundred at random".

### After Part 1 (controller)

- Push `batch2/pr6-bench`, open the pull request into `batch2/pr5-trial` with the owner-plays body: how to start it
  (`play <N>` then the start-menu button "Test bench: carbine"), the three sentences numbered, the reply form, and
  one question: **which form becomes the carbine's: F (c1), G (c2), I (c4) or J (c5)?**

## Part 2: after the owner's answers (not built until then)

### Task 3: the chosen form becomes the carbine's

- If the owner picks a form other than c1: `CarbineStyle.Plain` becomes that form (the default the sheet drawer,
  the bench and the measures use); the frozen hashes test for `Plain` is updated in the same commit, and the PR body
  says the sheets on the telephone will change.
- Then the AI tells the owner, in words, to start *approve* with the pull request's CI run id, and names what it
  carries: the frames, the sheets (`baselines/sheets/carbine`), the measures (`measures/carbine.tsv`).

### Task 4 (controller, locked paths with the owner's yes of 18 December 2026)

- `ci.yml`: `sheets` and `sheets-compare` into `judges` needs; `sheets-compare` red when `baselines/sheets/carbine`
  exists and a drawing or `measures/carbine.tsv` differs from it.
- `weekly.yml`: Godot and the sheet drawing in the standing-faults job.
- `tools/standing-fault.sh`: a `sheets` judge (draw, compare against the baseline; caught only by a named
  difference).

### Task 5 (controller): the drill branches

- `drill/18-longer-form`, `drill/19-material`, `drill/20-measure-moved`, `drill/22-five-times` from main after the
  approve, and their lines in `tools/standing-faults.txt`; a weekly dispatch shows "caught N of N".
