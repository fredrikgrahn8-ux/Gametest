# The Carbine Family Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** From one carbine to a family: on the test bench the owner puts together carbines from parts of four makers, sees that each maker can be told by eye, and that all are still the same kind of weapon with the same measures and wear.

**Architecture:** The grammar of #131 gets a second input beside the recipe: which part sits in each slot. A maker is nothing but a named choice of parts and finish (concept 17.4, the style template). Every part, old and new, fits the same joints, so any mix works. Wear follows by itself, since it is worked out from the form (#133).

**Tech Stack:** .NET 10 strict build, xUnit, Godot 4.7.1 .NET, Forward+.

**Spec:** the owner's words on #133, 22 December 2026 ("looks very good … how do we take it further?"); `docs/game-concept.md` 7.7 (slots of the blueprint; what sets two carbines apart is what was put in them), 11.1 to 11.3 (the makers' looks), 14.6, 17.2 (grammar), 17.4 (choice among parts, finish, style template; what carries legibility cannot be changed), 17.10; `look/carbine.md`.

## Global Constraints

- The frozen measures hold to the millimetre for every mix: length, butt, both hands, the sight line. A part changes the look, never what the weapon can do. The weight shown is still the recipe's number.
- Every mix reads as a carbine from its outline alone.
- At most 4,500 triangles a carbine, raised from 3,000: the owner's machine draws one in 1.1 to 1.3 ms. A whole character keeps its 12,000 (17.10), so 7,500 are left for the body and the rest.
- Original designs. No real maker's model is copied. No mark, text or stamp in this round.
- Plain and true: every part has a use. No texture files, no ready-made models.
- The standard carbine of #133 stays as one of the four, unchanged but for rounder outlines.
- Not touched: `CarbineForm.cs`, `CarbineScene.cs`, `.github/`, `sentences/`, `recipes/`, `look/`, `measures/`, `baselines/`, `thresholds/`, and every file the queue changes. The weekly drills still apply; today's sheets stay byte for byte.
- A draft, stacked on #133, not merged before the queue is through. No underscores in test names, no float `==`, 0 warnings.

**Stop and tell the owner if:** a mix cannot hold a frozen measure; the time limits of 17.10 cannot be held; or the owner says no twice to the same maker.

## The makers

| Maker | What the concept says | What is seen on the carbine |
|---|---|---|
| **Standard** | the blueprint as it is | today's: green spine, dark bands, open hook stock |
| **The Iron Union** | down-to-earth, heavy, welded; soot-blackened | thick solid stock, closed handguard with cooling ribs, heavy square muzzle brake, a simple sturdy sight behind a guard; dark grey paint over raw steel, visible weld seams at the joints |
| **Meridian** | cold, efficient, smooth, full of sensors | smooth closed shells without visible fasteners, a flat enclosed sight with a sensor window, a flush muzzle; pale grey, satin |
| **The Outland League** | practical expedition gear, local craft, timber and hide | light frame, stock and handguard of worked wood, a small low sight, a slim muzzle; sand paint on the metal |

The Strait Guild waits: its mark is the suppressor, which changes the length, a frozen measure.

## Review Focus

1. Mixes nobody drew: 256 in all, with recipes at their ends. Parts must meet, not float and not poke through.
2. Wear on parts it was not made for: wood, ribs, a closed handguard, a sight without rims.
3. A maker told apart only by colour. Shown in one grey, the four must still be told apart.
4. Times: building a new mix while the owner clicks.

---

### Task 1: Slots and joints

**Files:**
- Create: `src/Gametest.Generators/CarbineParts.cs`
- Modify: `src/Gametest.Generators/CarbineTarget*.cs`, `CarbineTarget.Wear.cs`
- Test: `tests/Gametest.Generators.Tests/CarbinePartsTests.cs`, `CarbineTargetTests.cs`, `CarbineTargetWearTests.cs`

**Interfaces:**
- Produces: `CarbineParts(StockKind Stock, HandguardKind Handguard, SightKind Sight, MuzzleKind Muzzle)`, each with four kinds; `CarbineParts.Of(Maker maker)`; `CarbineTarget.Build(recipe, parts)`; `WearPlaces(recipe, parts)`; and one documented joint for each slot: where the part begins, its cross-section there, and what it may not reach.

- [ ] **Step 1:** Failing tests: the standard choice gives the form of #133, point for point; every existing rule of the form is asked of every mix that exists, for the twenty recipes, and of a seeded sample of mixes at the recipes' ends.
- [ ] **Step 2:** Split the form into slots without changing it. Commit.
- [ ] **Step 3:** Rounder outlines on the standard's sight, grip, magazine and knobs, within the new limit. The hashes are pinned anew. Commit.

### Task 2: The Iron Union's parts

- [ ] **Step 1:** Stock, handguard, sight and muzzle from the table, with their wear places. The rules of Task 1 hold for all mixes with them.
- [ ] **Step 2:** Drawn and looked at from the side, in front and behind, in one grey and in colour, at least three times. Commit.

### Task 3: Meridian's parts

- [ ] The same two steps. Commit.

### Task 4: The Outland League's parts

- [ ] The same two steps. Commit.

### Task 5: Finishes, wood, and wear with depth

**Files:**
- Modify: `client/materials/worn.gdshader`, `client/WornSurfaces.cs`, `client/TargetScene.cs`

- [ ] **Step 1:** Finish is a choice of its own: four paints (green, dark grey, pale grey, sand) and two steels (treated, raw). At most sixteen numbers for each copy.
- [ ] **Step 2:** Wood: grain along the part, oiled; it wears darker and smoother in the hands, paler and dented at the corners.
- [ ] **Step 3:** Depth, drawn in the light and not in the form: paint has a thickness at the edge of a chip, and a few shallow dents and gouges come with hard use.
- [ ] **Step 4:** The cost on the Intel card is given for the whole weapon and close up. Commit.

### Task 6: The family on the bench

**Files:**
- Modify: `client/TargetView.cs`, `client/TargetPages.cs`

- [ ] **Step 1:** A row **maker** with four buttons; four pickers (stock, handguard, sight, muzzle) and a finish, so that the owner can mix; a button **surprise me** that mixes at random.
- [ ] **Step 2:** A button **family**: the four makers side by side, each turned the same way, with the condition slider for all.
- [ ] **Step 3:** The telephone's pages: the four from the side in one grey above and in colour below; and the four from behind. Commit.

### Task 7: Look, mend, hand over

- [ ] **Step 1:** A fresh session gets the four in one grey, without names, and the makers' lines from the concept. It pairs them, and says what gave them away or misled it. Then what looks least finished on each. At most three rounds.
- [ ] **Step 2:** Whole-branch review; then the draft with the start line and the reply form:

```
Seen <date> on <machine>.
I can tell the makers apart: yes / no, and which not
One family, all of them carbines: yes / no
Best and weakest maker: …
A mix of my own that I liked: …
What disturbs most: …
```

## Left for later, each with a yes of its own

- After the queue: this form becomes the carbine's own, with new sheets approved on the bench; it is put in a character's hands in the valley; and the crate and the silo get the same materials and wear.
- The maker's stamp and patterns (17.4); the Strait Guild with its suppressor.
- Other weapons from the same joints and parts.
- Repairs, rust, mud and weather.
- What the materials in the slots do to colour and grain (8.6).
