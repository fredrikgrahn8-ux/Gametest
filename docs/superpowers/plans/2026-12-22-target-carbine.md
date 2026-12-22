# The Target Carbine Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** One carbine, detailed form and surface together, as finished as the generator can make it, that the owner turns around on the test bench on the target machine and answers: is this the right direction, and what disturbs most?

**Architecture:** Two new sub-generators, a loft between frames and a sweep along a path (concept 17.2), and a new grammar, `CarbineTarget`, that builds the detailed carbine from the same recipe and the same frozen measures as today's. Today's `CarbineForm` is not touched. The bench gets one button that opens a view of its own, with a free camera and a light like the game's.

**Tech Stack:** .NET 10 strict build, xUnit, Godot 4.7.1 .NET, Forward+.

**Spec:** `docs/game-concept.md` 7.7 (the blueprint's slots: barrel, receiver, stock, mechanism, sight), 17.1 to 17.4 and 17.10; `docs/ai-handover.md` 7.2; `look/carbine.md`; the owner's answer of 22 December 2026 to #129.

## Global Constraints

- A trial of where the generator can reach. Nothing here is approved, and A2 stays as played on 19 December 2026.
- Not touched: today's `CarbineForm.cs`, `CarbineStyle.cs`, `client/CarbineScene.cs`; `.github/`, `sentences/`, `recipes/`, `look/`, `measures/`, `baselines/`, `thresholds/`; every file the queue changes. The drills of `tools/standing-faults.txt` still apply.
- The frozen measures hold to the millimetre: overall length, butt, and the points for the grip hand, the support hand and the sight line. The weight is the recipe's number and is not worked out from the new form.
- At most 3,000 triangles, built in at most 100 ms on one thread (17.10: a whole character has 12,000).
- An original weapon: no real maker's model is copied, and no mark or text is put on it.
- Plain and true (`look/carbine.md`): every part has a use. No glow, pattern, wear or decoration.
- No textures and no ready-made models. No grain, so that CI's simpler renderer misleads less.
- A draft, stacked on #129, not merged before the queue is through. At most twelve pushes. No underscores in test names, no float `==`, 0 warnings.

**Stop and tell the owner if:** a frozen measure cannot be held; a file of the queue or a drill must be changed; or the owner says no twice. The second no is the stop rule of 17.2: ready-made parts (CC0) in the blueprint's slots, stretched by the item's numbers.

## Review Focus

1. Recipes at their ends (barrel 280 and 440 mm, sight 30 and 70 mm, grip 10 and 25 degrees): parts must neither float nor pass through each other visibly.
2. A sweep round a tight bend, as in the trigger guard, must not fold over itself.
3. Smooth shading across an edge that should be sharp, or facets on a surface that should be round.
4. The bench must free the view's meshes when the owner goes back or presses another button.

---

### Task 1: A loft and a sweep

**Files:**
- Create: `src/Gametest.Generators/Loft.cs`, `src/Gametest.Generators/Sweep.cs`, `src/Gametest.Generators/Profiles.cs`
- Test: `tests/Gametest.Generators.Tests/LoftTests.cs`, `SweepTests.cs`

**Interfaces:**
- Produces: `Profiles.RoundedRectangle(float width, float height, float radius, int cornerSegments)` returning `(float U, float V)[]`; `Loft.Between(IReadOnlyList<Frame> frames, float creaseDegrees)` where `Frame(Vector3 Centre, Vector3 Right, Vector3 Up, (float U, float V)[] Outline)`; `Sweep.Along(IReadOnlyList<Vector3> path, (float U, float V)[] outline, float creaseDegrees)`. All return `Mesh` with flat end caps.

- [ ] **Step 1:** Failing tests. Loft: closed; the volume of a straight box and of a frustum within 0.1 %; frames of different point counts refused; an edge sharper than the crease has two normals, a flatter one shares one. Sweep: closed; a straight sweep equals the loft; a right-angled path keeps its thickness; a bend tighter than the outline is refused.
- [ ] **Step 2:** Implement, run the generator tests, commit.

### Task 2: The carbine's detailed grammar

**Files:**
- Create: `src/Gametest.Generators/CarbineTarget.cs`
- Test: `tests/Gametest.Generators.Tests/CarbineTargetTests.cs`

**Interfaces:**
- Produces: `CarbineTarget.Build(CarbineRecipe r)` returning `IReadOnlyList<TargetPart>`, where `TargetPart(string Name, Mesh Mesh, TargetSurface Surface)` and `TargetSurface` is `Steel`, `Painted`, `Polymer`, `Rubber` or `Glass`.

| Slot | Parts | What it shows that today's lacks |
|---|---|---|
| Receiver | rounded upper and lower half with a seam, magazine well, ejection port, rail on top, two pins | a machine with an inside, not a block |
| Barrel | stepped barrel, gas block, muzzle brake with real gaps, handguard of rails between two collars, so that the barrel is seen through it | depth, and somewhere for the support hand |
| Stock | neck, body with a raised comb, rubber butt pad | a shoulder and a cheek |
| Mechanism | trigger, trigger guard, charging handle, fire selector, bolt | a use for the finger |
| Sight | tube with wider ends, glass at both ends, two rings on the rail | something to look through |
| Grip and magazine | oval grip leaning by the recipe's angle; magazine curved forward, with a base plate | a hand fits; the magazine reads as one |

- [ ] **Step 1:** Failing tests, for all twenty recipes: every part closed and of positive volume; every part touches the rest, so that nothing floats; overall length, front and butt equal `CarbineMeasures`; the grip hand's point lies inside the grip; the support hand's point is within 3 mm of the handguard's underside; the sight tube's axis passes the sight line's point; at most 3,000 triangles; the same recipe gives the same mesh.
- [ ] **Step 2:** A failing test at the recipes' ends (Review Focus 1): the magazine clears the trigger guard, and the sight clears the rail.
- [ ] **Step 3:** Implement. Radii of 3 mm and more are form; smaller edges use the rim of #129. Commit.

### Task 3: The view on the bench

**Files:**
- Create: `client/TargetView.cs`
- Modify: `client/Bench.cs` (one button and nothing else)

- [ ] **Step 1:** A button **Target** opens the detailed carbine of the sliders' recipe. Dragging turns it, the wheel zooms. One switch changes between **today's** carbine and the **target** in the same place; another between the sheet's flat light and **daylight**: one sun with a shadow, and sky light.
- [ ] **Step 2:** The five surfaces, from #129's shared surface without grain: dark matt steel, grey-green paint, near-black polymer, rubber, and dark glass.
- [ ] **Step 3:** Moving a slider rebuilds the carbine. Back, Middle, Sheet and Random work as before; the view's meshes are freed. Check by a scripted start (`--bench=target`) that prints the build time and the triangle count.
- [ ] **Step 4:** Commit.

### Task 4: Pages for the telephone

**Files:**
- Create: `client/TargetPages.cs`
- Modify: `client/SheetDrawer.cs` (one call), `tools/draw-sheet.sh`
- Delete: `trial/carbine/materials.tsv` (kept on #129; on ice)

- [ ] **Step 1:** Two pages of 800 × 1200 in daylight: the side with today's carbine above it at the same scale; and two views from obliquely in front and behind.
- [ ] **Step 2:** The three judged sheet files are byte for byte `main`'s. Commit.

### Task 5: Look, mend, hand over

- [ ] **Step 1:** Draw on the Intel card. A fresh session, given only the pictures and `look/carbine.md`, says what breaks which line and names the three things that look most wrong. Mend them. At most three rounds; what is left is written in the pull request.
- [ ] **Step 2:** Whole-branch review. Then the draft, with the start command, what to press, and the reply form:

```
Seen <date> on <machine>.
Right direction: yes / no
What disturbs most: …
```

## What an answer means

- **Yes** is a direction, not an approval. The next plan makes it the carbine's own form: new sheets, which the owner approves on the bench, and then blueprints with parts to choose between.
- **No** gives one more try, built on what disturbed most.
