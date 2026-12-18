# Batch 5: The Ground Drawn — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Terrain3D draws batch 4's small world at 1 m, 1.5 m or 2.3 m between points, in a "Walk the ground" scene the owner plays, so the owner can say whether 2.3 m holds (measurement 9).

**Architecture:**
- The rule library gives the heights as a grid of whole centimetres at a chosen spacing (`GroundSamples`, in Logic, tested).
- The client turns that grid into a 32-bit float Godot `Image` in metres. It hands the image to Terrain3D's data import at the spacing as `vertex_spacing`.
- Terrain3D draws the ground and gives it collision. A capsule `CharacterBody3D` walks on it.
- The test match is untouched.

**Tech Stack:** Godot 4.7.1 .NET, Terrain3D v1.1.0-stable (GDExtension, MIT, "Supports Godot 4.5-4.8+"), .NET 10, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-18-batches-3-5-roadmap.md` (branch `batch3/pr1-load`), section "Batch 5", approved in full by the owner on 18 December 2026, including Terrain3D as a component.

## Global Constraints

- Terrain3D's files go in `client/addons/terrain_3d/` **unchanged**, with their licence. Its version and source go in `client/addons/terrain_3d/SOURCE.md` (release tag, zip name, SHA-256 of the zip).
- Only the Windows x86_64 and Linux x86_64 binaries are kept: CI exports Windows and draws frames on Linux. *Ruling:* drop the other platforms' binaries. *Cost if wrong:* a later platform needs them added back.
- **If Terrain3D v1.1.0 does not load in Godot 4.7.1 .NET**, or the Windows export does not carry it, stop. Record it, and tell the owner. Nothing is built around it.
- **C# access is by reflection** (`ClassDB.Instantiate("Terrain3D")`, `Call`/`Get`/`Set` with snake_case names), not through the generated C# bindings.
  - *Ruling:* if the bindings are `.cs` files under the addon, they are not brought in. They would compile under the strict build and the analyzers, and the files may not be edited. That is the same reason FastNoiseLite went in as `.generated.cs`.
  - *Cost if wrong:* string names instead of types.
- The CI `client` job fails on any "ERROR" in Godot's import or export log. Terrain3D must import and export with no such line.
- Spacings: **100, 150 and 230 cm**. The grid covers x and z from −200 000 to +200 000 cm. Its size per side is `400000 / spacing + 1`, rounded down: 4001, 2667 and 1740.
- The scene "Walk the ground" uses no server. A start-menu button `%Walk` reads "Walk the ground". The command-line flag is `--walk-ground[=100|150|230]`.
- The frames a second are shown in a corner: `fps <now>, lowest <min of the last 10 s>`, as whole numbers.
- Strict build, CA1707, no float `==`, no `System.Random`, new-code coverage ≥ 80 % (`client/**` is excluded).
- The test match's scene frames, approved on 18 December 2026, must stay valid: `frames-compare` stays green.
- Commits end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **The CI `client` job imports the project headless.** Terrain3D printing "ERROR" at import (for example a missing editor-only resource) would turn the Windows client red. Run the same import locally and grep it.
2. **The 1 m grid is 4001 × 4001 = 16 M heights.** Building it must not freeze the window without a word. Show "Baking the ground…" and build it off the main thread. `Ground.SmallWorld` is read-only after baking, so parallel reads are safe.
3. **Heights near the edge:** at 2.3 m the last row and column fall 30 cm short of +200 000. Nothing may index past the grid.
4. **The capsule falls through:** collision must exist under the start point before physics runs. Start the body frozen until Terrain3D reports collision ready, or at most 2 s, then release it.
5. **The scene frames of the test match** must stay the same. The addon must not change the default environment, the renderer or the project settings that the frames depend on. Diff `project.godot` and look at each line.

---

## Pull request 5.1: Terrain3D brought in

Branch `batch5/pr1-terrain3d`, on `batch4/pr3-ground-same`.

### Task 1: the release, its licence, the 4.7.1 load and the Windows export

**Files:**
- Create:
  - `client/addons/terrain_3d/**` (from the release zip);
  - `client/addons/terrain_3d/SOURCE.md`;
  - `client/Terrain3DCheck.cs` (a tiny node).
- Modify: `client/project.godot`, only what enabling the extension needs (`.gdextension` files are found by Godot; no plugin enable is needed for runtime).

- [ ] **Step 1: download.**
  - `curl` the release zip from `https://github.com/TokisanGames/Terrain3D/releases/download/v1.1.0-stable/Terrain3D_v1.1.0-stable.zip` into a new, empty directory under the scratchpad.
  - Record its SHA-256. Unzip it there and read its `LICENSE.txt` (MIT, or stop).
  - Copy `addons/terrain_3d/` into `client/addons/`, leaving out:
    - binaries for other platforms;
    - any C# bindings (see Global Constraints).

    List what was left out in `SOURCE.md`.
- [ ] **Step 2: does it load in 4.7.1?**
  - `Terrain3DCheck.cs`, run with `--terrain3d-check`, instantiates `Terrain3D` through `ClassDB` and prints `terrain3d: <version>`, then quits. Read the version with `Call("get_version")` if it exists, else print "loaded".
  - Run it headless with this machine's Godot 4.7.1 .NET: `godot --headless --path client -- --terrain3d-check`.
  - Expected: the line, and no "ERROR".
- [ ] **Step 3: the CI import and export, locally.**
  - Use `XDG_DATA_HOME` pointed at the scratchpad, so the owner's own Godot settings are not touched.
  - Fetch the 4.7.1 mono export templates as CI does (`.github/workflows/ci.yml` lines 133–144).
  - Run CI's import and its `--export-release Windows` exactly.
  - Expected: no "ERROR" in either log, and the export folder holds the Terrain3D Windows DLL beside `Gametest.exe`. List that folder in the report.
- [ ] **Step 4: the frames.**
  - Run `tools/draw-frames.sh` (GPU Weston) and `tools/frames-judge.sh` against the approved baselines.
  - Expected: within tolerance.
- [ ] **Step 5:** run the strict build and all tests. Commit "Terrain3D v1.1.0 comes in unchanged, loads in Godot 4.7.1 and goes with the Windows client".

**If Step 2 or Step 3 fails:** commit nothing of the addon. Write the evidence to the report and return BLOCKED. The controller tells the owner.

## Pull request 5.2: the ground drawn, "Walk the ground"

Branch `batch5/pr2-walk`, on `batch5/pr1-terrain3d`.

### Task 2: `GroundSamples` in Logic

**Files:**
- Create: `src/Gametest.Logic/Ground/GroundSamples.cs`
- Test: `tests/Gametest.Logic.Tests/Ground/GroundSamplesTests.cs`

**Interfaces (Produces):**
```csharp
public static class GroundSamples
{
    public static readonly int[] Spacings = [100, 150, 230];
    public static int SizeFor(int spacingCm);                       // 400000 / spacing + 1
    public static int[] HeightsCm(Ground ground, int spacingCm);    // row-major, z rows from -200000, x columns from -200000
}
```

- [ ] **Step 1: failing tests.**
  - `SizesAreFortyHundredAndOneTwentySixSixtySevenAndSeventeenForty`
  - `EverySampleIsTheGroundsHeightAtItsPoint`: about 50 spread indices per spacing, each equal to `ground.HeightCm(-200000 + i*s, -200000 + j*s)`.
  - `TheLastSampleIsInsideTheWorld` (Review Focus 3)
  - `AnUnknownSpacingIsRefused`: `ArgumentOutOfRangeException`.
  - `ParallelAndSequentialGiveTheSame`: the implementation uses `Parallel.For` over rows; compare it with a plain loop at 230 cm.
- [ ] **Step 2:** implement. Run the tests and the strict build. Stryker on the file must be at least 80 % (`tools/mutation.sh`).
- [ ] **Step 3:** commit "The ground's heights as a grid at 1, 1.5 or 2.3 m".

### Task 3: the scene "Walk the ground"

**Files:**
- Create: `client/WalkGround.cs`, `client/WalkGround.tscn`.
- Modify: `client/StartMenu.cs` and `client/StartMenu.tscn` (button `%Walk`, flag `--walk-ground[=…]`).

What it does:
- It bakes on a background thread, showing "Baking the ground…".
- It builds an `Image` (`Image.Format.Rf`, metres = cm / 100f).
- It creates `Terrain3D` by reflection and sets `vertex_spacing` = spacing / 100f. It imports the image at position (−2000, 0, −2000) through the data's import method (`import_images`, or whatever v1.1.0 names it; read its class reference from `ClassDB` at run time and record the name in the report). It turns on collision.
- A capsule `CharacterBody3D` (radius 0.4 m, height 1.8 m) with gravity and WASD plus mouse look. It reuses the client's existing input map if one exists.
- It starts at x = +1200 m, z = 0, on the ground's height plus 2 m, frozen until collision is ready (Review Focus 4).
- A spacing choice (three buttons: 1 m, 1.5 m, 2.3 m) re-bakes and re-imports.
- The corner line `fps <n>, lowest <m>` gives the lowest over the last 10 s.

- [ ] **Step 1:**
  - Build the client strictly.
  - Run it headless with `--walk-ground=230 --quit-after 600`, or the client's own way of quitting after N frames (check `Bench.cs` for the pattern).
  - Expected: no "ERROR", and a printed line `walk-ground: 230 cm, 1740 x 1740, baked in <t> ms, standing at <h> m`, where `<h>` is within 2 m of `Ground.SmallWorld.HeightCm(120000, 0) / 100`.
- [ ] **Step 2: on the GPU (Weston).**
  - Take three screenshots, one per spacing, from the start point looking west toward the valley. Save them to the scratchpad and look at them: the ridge and the valley are visible.
  - Print the fps line after 10 s at each spacing.
- [ ] **Step 3:** run the CI import and export again (as in Task 1, Step 3): no "ERROR". Run the frames judge: within tolerance.
- [ ] **Step 4:** commit "Walk the ground: the small world drawn by Terrain3D at 1, 1.5 or 2.3 m".

### After the tasks (controller)

- **Open two pull requests:** 5.1 on `batch4/pr3-ground-same`, and 5.2 on 5.1.
- **5.1's body:** "Nothing to play:", the version, the SHA and the export listing.
- **5.2's body:**
  - the owner's sentence from the roadmap and the reply form, with "holds / does not hold" per line, and a free line: "At 2.3 m the ground up close looks like: …";
  - the AI's screenshots and fps figures, marked as the AI's.
- Tell the owner that the answer at 2.3 m decides 150 by 150 km. Only the owner changes the concept.
