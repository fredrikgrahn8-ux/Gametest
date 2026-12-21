# Material Round 1 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Three surface candidates for shared steel, polymer and painted metal, drawn on the approved carbine form (J, c5) as telephone pictures in one draft pull request, for the owner to answer *refuse* or *go on*.

**Architecture:** One shared surface shader and a list of named material sets, chosen only by name; without a name everything draws as today. Softened edges come from a narrow rim on extruded parts whose outer normals are bent, with every point staying in today's planes, so the silhouette cannot move. The sheet drawer appends one close page a candidate when `trial/carbine/materials.tsv` exists.

**Tech Stack:** .NET 10 strict build, xUnit, Godot 4.7.1 .NET (Forward+), the existing `tools/draw-sheet.sh`.

**Spec:** `docs/game-concept.md` 17.1 to 17.3, `docs/ai-handover.md` 7.2 and 7.3, `look/carbine.md`, and the owner's limits of 21 December 2026.

## Global Constraints

- A2 is done and stays as played on 19 December 2026. Nothing here is approved, or counts toward any step.
- Without a material name, `carbine-silhouette.png`, `carbine-lit.png` and `carbine.tsv` are byte for byte what `main` draws.
- Not touched: `.github/`, `sentences/`, `recipes/`, `look/`, `measures/`, `baselines/`, `thresholds/`, `tools/sentences-missing.sh`, and every file the queue #82 to #126 changes (among them `client/Match.cs`, `client/CrateView.cs`, `client/project.godot`).
- No change to frozen measures, silhouette, on-screen texts, signature, collisions or sound.
- No texture files. No wear, stamp, pattern or decoration (`look/carbine.md`, line 8).
- One draft pull request, not merged before the queue is through. At most twelve pushes.
- No underscores in test names, no float `==`, 0 warnings.

**Stop at once, close the draft and tell the owner, if:** a merge with `main` needs a conflict resolved by hand; one of the three files above differs; a file of the queue must be touched; or the owner refuses every candidate in two rounds.

## Review Focus

1. A rim wider than half a short edge (a thin sight post) must not fold over itself: it is refused with an exception, or the part keeps today's prism.
2. A rimmed part must have no hole and no triangle of zero area: the existing shape checks pass for all twenty recipes.
3. An unknown name in `materials.tsv` ends the drawer with a message, never a silent default.
4. The grain must follow the part and not the world, or it swims when the thing moves.

---

### Task 1: A prism with softened edges

**Files:**
- Modify: `src/Gametest.Generators/Extrude.cs`, `src/Gametest.Generators/CarbineForm.cs`
- Test: `tests/Gametest.Generators.Tests/ExtrudeTests.cs`, `tests/Gametest.Generators.Tests/CarbineFormTests.cs`

**Interfaces:**
- Produces: `Extrude.RimmedPrism(IReadOnlyList<(float X, float Y)> outline, float halfWidth, float rim)` returning `Mesh`; `CarbineForm.Build(recipe, style, float rim = 0f)`.

- [ ] **Step 1:** Write failing tests: `RimmedPrismKeepsThePrismsBounds`; `RimmedPrismHasNoPointOutsideThePrismsPlanes` (every vertex lies on a face plane of the plain prism); `RimmedPrismHasNoHole` (the existing `MeshAssert` checks); `RimmedPrismBendsOnlyItsOuterNormals` (inner cap vertices keep (0, 0, ±1), outer ones are the unit mean of the faces that meet there); `ARimWiderThanTheShortestEdgeAllowsIsRefused` (`ArgumentOutOfRangeException`, parameter `rim`).
- [ ] **Step 2:** Write failing tests on the form: `NoRimIsTodaysForm` (same arrays as `Build(recipe, style)`), `EveryListedCarbinePassesTheShapeChecksWithARim` (rim 0.002).
- [ ] **Step 3:** Implement. `rim == 0` takes today's `Prism` path. A part too thin for the rim keeps `Prism`.
- [ ] **Step 4:** Run all generator tests; commit.

### Task 2: The shared surface and three material sets

**Files:**
- Create: `client/materials/surface.gdshader`, `client/SurfaceSets.cs`
- Modify: `client/CarbineScene.cs`

**Interfaces:**
- Produces: `SurfaceSets.Named(string name)` returning a set or null; `SurfaceSets.All`; `CarbineScene.ShowLit(environment, light, instances, SurfaceSet set)` beside today's method, which is unchanged.

- [ ] **Step 1:** The shader takes colour, metallic, roughness, grain size in metres and grain strength. The grain is worked out from the part's own coordinates; no texture.
- [ ] **Step 2:** The sets, rim 2 mm in all:

| Set | Receiver | Barrel, sight | Stock, grip, magazine | What it tries |
|---|---|---|---|---|
| `m1` | today's steel | today's steel | today's polymer | softened edges alone |
| `m2` | dark matt steel, fine grain | the same | polymer with a fine grain | grain and matt metal |
| `m3` | painted metal, grey-green | steel as `m2` | polymer as `m2` | a third material, told apart from the steel |

- [ ] **Step 3:** Build strictly with 0 warnings; commit.

### Task 3: One close page a candidate

The sheet's scale is 380 pixels a metre, 2.6 mm a pixel, so a 2 mm rim cannot be seen on it. A material page is drawn closer; the sheets keep their camera.

**Files:**
- Create: `trial/carbine/materials.tsv` (header `set`, then `m1`, `m2`, `m3`)
- Modify: `client/SheetDrawer.cs`, `tools/draw-sheet.sh`, `src/Gametest.Generators/PhoneLayout.cs`
- Test: `tests/Gametest.Generators.Tests/PhoneLayoutTests.cs`

**Interfaces:**
- Consumes: `CarbineForm.Build(…, rim)`, `SurfaceSets.Named`.
- Produces: the drawer option `--materials=<file>`; `tools/draw-sheet.sh` passes it when the file exists.

- [ ] **Step 1:** A failing test for the page's three areas on 800 × 1200: the whole `barrel-long` lit on top, the receiver and grip at 2.5 pixels a millimetre in the middle, the silhouette below; none overlaps another.
- [ ] **Step 2:** Implement. Pages are lettered after the last page, listed in `pages.tsv` as `m1: barrel-long`. An unknown or repeated set name fails the drawer with a message, as the style trial does.
- [ ] **Step 3:** Draw on `main` and on this branch; `cmp` the three sheet files: identical. Commit.

### Task 4: A list of free surfaces

**Files:**
- Create: `docs/research/cc0-surfaces.md`

- [ ] **Step 1:** At most twelve surfaces from ambientCG and Poly Haven for steel, painted metal, polymer, wood and rock: name, page address, licence as read on the page, the date read, and what it would be used for. No file is downloaded into the repository. A surface whose licence was not read on its own page is left out. Commit.

### Task 5: The round, and the draft

- [ ] **Step 1:** Draw the pages on the development machine's own graphics (`DRAWER_DISPLAY=wayland`).
- [ ] **Step 2:** The blind judge of 7.3, in a fresh session, with only the pictures and `look/carbine.md`: three pairs, each asked twice with the order swapped. Its answers go in `trial/carbine/materials-round-1/`.
- [ ] **Step 3:** Open the draft pull request into `main`. CI's own comment shows the pages; the description says which letter is which, what the judge held against each, and that every candidate is shown whatever the judge said. It holds a `Nothing to play:` line and the reply form:

```
<letter>: refuse / go on: <why>
```

## What the pictures do not show

Movement, wear, daylight, dusk and fog, distance, frame rate, memory, the time a shader takes to load, and the target machine's own graphics. A *go on* is therefore not an approval: that is given on the test bench on the target machine, in a later pull request of its own.

## Left for later, each with a yes of its own

- A picker for the materials on the test bench.
- Dirt in crevices, which needs a map worked out for every form (17.1).
- Making a material the carbine's own, which replaces the locked lit sheet.
- The ground, the crate and the silo, after the queue is through.

## The note in `docs/steps.md`

One line under *Asked first* in stage A, outside the table, in the next status pull request:

> *Visual preparation, not a step:* surface candidates for the carbine are drawn as stills in draft #NNN. A2 stands as played on 19 December 2026; nothing here is approved or counts toward any step.
