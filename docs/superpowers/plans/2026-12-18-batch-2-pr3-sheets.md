# Batch 2, pull request 3: the sheet drawer — implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** the owner's twenty carbine recipes are drawn as two images (a silhouette and a lit sheet), and their
frozen measures are written as text, on GitHub's machines, five times a run, and compared.

**Architecture:**
- **The client** gets a scene of its own, `SheetDrawer`.
  - It reads `recipes/carbine.tsv`, builds each form with `Gametest.Generators` on one thread, and lays the forms in a
    grid.
  - It writes two PNGs and `carbine.tsv` of measures.
- **`tools/draw-sheet.sh`** runs it headless with Godot's movie writer, in the same way `tools/draw-frames.sh` draws
  the scene frames.
- **CI gets `sheets` (five runs) and `sheets-compare`**, which only report in this pull request. The controller makes
  the `ci.yml` change, with the owner's yes (batch 2 roadmap, item 3).

**Tech Stack:** Godot 4.7.1 .NET, C#, bash, reg-cli 0.18.16 (as `frames-compare` uses).

**Spec:** `docs/superpowers/specs/2026-12-18-batch-2-roadmap.md`, pull request 3; hand-over 7.2, "The sheets".

## Global Constraints

- **The sheet:**
  - five columns and four rows, in the list's order, left to right and then top to bottom;
  - one cell is 400 × 300 px, so an image is 2000 × 1200 px.
- **The scene:**
  - an empty scene with an orthographic camera looking along −z from the carbine's right side (+z), with the bore
    horizontal and the muzzle to the right;
  - every carbine at the same scale: 1 m = 380 px;
  - nothing else in it: no terrain, no weather, no server.
- **The silhouette:** black, unshaded, on white.
- **The lit sheet:**
  - one directional light of energy 1.5, without shadows, fixed at 45° from above and in front (from the camera's
    side, along (0, −1, −1)), and a grey ambient of 0.8;
  - steel parts (receiver, barrel, sight, sight post) are grey `#6b6e72`, metallic 0.2, roughness 0.6. The first
    values (metallic 0.8, roughness 0.4, ambient 0.4, energy 1) drew the steel near-black, with nothing for it to
    reflect; the controller ruled to brighten it on 18 December 2026;
  - polymer parts (stock, grip, magazine) are `#2b2d2f`, metallic 0, roughness 0.8;
  - the background is a flat light grey `#d8d8d8`.
- **Godot's winding.** Each triangle is reversed when a `Mesh` becomes an `ArrayMesh`. Godot's front face is clockwise,
  and the library's is counter-clockwise outward.
- **One thread.** Every form is built and put in before the frame is drawn. Nothing is built in the background.
- **The shape checks run on every recipe before drawing.** A recipe that fails one stops the drawer. It prints the
  recipe's name and the check that failed, and exits with code 1.
- **The measures file** `carbine.tsv`:
  - a header line `name	length_mm	weight_g	butt_x	butt_y	grip_x	grip_y	support_x	support_y	sight_x	sight_y`;
  - then one `CarbineMeasures.ToLine(name)` line per recipe, in the list's order;
  - LF line ends, and a final newline.
- **The outputs:** `<out>/carbine-silhouette.png`, `<out>/carbine-lit.png` and `<out>/carbine.tsv`.
- **`tools/draw-sheet.sh <out-dir> [kind]`:**
  - it imports the client first, as `draw-frames.sh` does;
  - it needs no cluster;
  - it fails in words, with the drawer's log, when an output is missing.
- **CI:**
  - **`sheets`,** with `needs: [build]`, a matrix of runs 1 to 5, and the same Godot cache and `xvfb-run` as
    `frames`. It uploads `sheets-N`.
  - **`sheets-compare`,** with `needs: [sheets]`.
    - It prints the ladder table, as `frames-compare` does, for runs 2 to 5 against run 1.
    - It does the same for run 1 against `baselines/sheets/carbine/` if that exists.
    - It compares run 1's `carbine.tsv` exactly with `measures/carbine.tsv` if that exists. A difference prints a
      `diff`.
    - **It does not judge in this pull request:** it is red only when a drawing or the measures file is missing.
  - **The candidates for *approve*.** The *approve* workflow fetches a single artifact named `approve-candidates`.
    - `frames-compare` uploads `approve-candidates-frames`, and `sheets-compare` uploads `approve-candidates-sheets`.
    - A new job `approve-candidates` (`needs: [frames-compare, sheets-compare]`, `if: always()`) merges them with
      `actions/upload-artifact/merge`, pinned like the others, into `approve-candidates`.
    - The sheets go to `baselines/sheets/carbine/` and the measures to `measures/carbine.tsv`.
  - **`judges`' needs are unchanged in this pull request:** the sheets join in pull request 6.
- **The recipe list is the owner's `recipes/carbine.tsv` on `main`.** `main` is merged into this branch once the
  owner has put it there. Until then, the drawer is tried on a copy in a temporary directory, never in `recipes/`.
- **Locked paths:** only `.github/workflows/ci.yml` is touched. The AI never writes in `recipes/`, `baselines/` or
  `measures/`.
- Commit messages are in English and end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

- **The winding.** On the lit sheet the carbines are lit on the side that faces the light, and not seen from
  inside. Look at one drawn image; do not rely on a test alone.
- **Drawn five times, the images are identical:** drill row 22, seen once in this pull request's run.
- **The longest carbine (94 cm) fits in its 400 px cell,** with a margin.
- **A recipe that fails a shape check** stops the drawer with its name. Pass `--recipes` pointing at a bad list in a
  temporary directory.
- **The measures file** is byte-identical across the five runs.

---

### Task 1: The parked grip test, and the drawer in the client

**Files:**
- Modify: `tests/Gametest.Generators.Tests/CarbineFormTests.cs`. This is the parked finding of pull request 2: the
  grip leg of `TheFormSitsAtTheFrozenAttachmentPoints` derives the grip axis from the grip mesh itself, using its x
  extents at its top and bottom y.
- Modify: `client/Gametest.Client.csproj`, with a ProjectReference to `src/Gametest.Generators`.
- Create: `client/SheetDrawer.cs` and `client/SheetDrawer.tscn`, and `client/MeshAdapter.cs`
  (`static ArrayMesh ToArrayMesh(Gametest.Generators.Mesh)`, which reverses the winding).
- Create: `src/Gametest.Generators/SheetLayout.cs`, so that it is tested and covered:
  - `static (float X, float Y) CellCentre(int index)`;
  - `static string MeasuresFile(IEnumerable<(string Name, CarbineRecipe Recipe)>)`.
- Test: `tests/Gametest.Generators.Tests/SheetLayoutTests.cs`.

- [ ] **Write the failing tests:**
  - the grip axis is read from the mesh;
  - `CellCentre` for 0, 4, 5 and 19;
  - `MeasuresFile`'s header, its line order and its final newline.

  Implement.
- [ ] **Write the drawer.**
  - It is started by `--sheet=carbine --recipes=<path> --out=<dir>`.
  - It draws one frame for the silhouette and one for the lit sheet, saved with `Image.SavePng`, then quits with code
    0.
  - It prints `sheet: <file>` for each output.
- [ ] **Try it on the development machine** with a copy of the roadmap's 20 lines in a temporary directory.
  - Use `xvfb-run` and Godot's own rendering. Do not set Forward+ or Mobile beyond what the project already chooses.
  - Look at both images. Report their sizes, and whether the carbines face the light.
- [ ] Run the strict build, `dotnet test` and Godot `--headless --import`. Commit.

### Task 2: `tools/draw-sheet.sh`

- [ ] Write it as specified in Global Constraints, in the style of `tools/draw-frames.sh`.
- [ ] Run it twice into two temporary directories, and compare the outputs: the images byte for byte, and the
  measures.
- [ ] Commit.

### Task 3: `ci.yml` (the controller)

- [ ] Add `sheets`, `sheets-compare` and `approve-candidates` as specified.
- [ ] Rename the frames' upload to `approve-candidates-frames`.
- [ ] Commit.

### Task 4: The recipe list from `main`, and the pull request

- [ ] When `recipes/carbine.tsv` is on `main`, merge `main` into this branch.
- [ ] Push `batch2/pr3-sheets` and open a pull request into `batch2/pr2-form`.
- [ ] **Body:**
  - a line "Nothing to play: …";
  - what the owner looks at: the two images, in the `sheets-1` artifact. In this pull request they are a first look,
    not an approval: the telephone comment is pull request 4, and the approval is pull request 6;
  - the rulings.
- [ ] Watch CI. At most 12 pushes.
