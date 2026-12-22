# The Precision Rifle Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A second weapon on the test bench, built on the carbine's joints and from the same open library, that nobody takes for a carbine. It proves that the library carries more than one weapon.

**Architecture:** What the slots hang on (receiver, barrel, bolt, trigger group, magazine) is a *frame*. The carbine's frame is today's common bodies; the rifle's frame is new. The joints and the parts are shared: every stock, handguard, sight and muzzle that exists fits the rifle, and the rifle's new parts fit the carbine.

**Tech Stack:** .NET 10 strict build, xUnit, Godot 4.7.1 .NET, Forward+.

**Spec:** the owner's yes of 22 December 2026 to "one more weapon" from the same parts; `docs/game-concept.md` 7.3 (precision rifle: best at 150 to 600 m, needs nearly a full lock, the first shot decides; heavy and slow against the carbine's "good enough for everything"), 7.7 (slots), 17.1 to 17.5, 17.10. No recipe, look or measure of a rifle exists. **Every number below is the AI's proposal, for the bench only**, and is not put in `recipes/`, `look/` or `measures/`.

## Global Constraints

- The carbine does not change: each of its mixes gives the same mesh, bit for bit, as before this plan. The frozen measures are the carbine's only.
- No faction owns a part, and nothing counts on how many parts, examples or weapons there are. A part has a permanent key and a name for what it is.
- Told from the carbine by its outline alone, in one grey, at 30 m: longer, slimmer to the front, a long sight, a short straight magazine, and a bolt handle.
- At most 5,000 triangles a rifle (17.10 leaves 7,000 of a character's 12,000); a rebuild within 100 ms.
- Original designs, no real maker's model is copied. No mark, no text, no glow. Every part has a use. No texture files, no ready-made models.
- On the bench only: no game rule, no ability, no signature, no `Match.cs`. No locked path. Today's sheets byte for byte; the weekly drills still apply.
- A draft, stacked on the carbine family. No underscores in test names, no float `==`, 0 warnings.

## The rifle's measures (a proposal)

| Measure | Standard | Range asked by the tests |
|---|---|---|
| Whole length | 1,190 mm (the carbine: 860) | follows |
| Barrel, from the receiver to the muzzle | 620 mm | 540 to 700 |
| Barrel's diameter | 24 mm, narrowing to the front | 21 to 27 |
| Receiver, length and height | 270 x 60 mm | 250 to 300, 54 to 66 |
| Stock | 300 mm | 270 to 330 |
| Sight's axis over the receiver's top | 45 mm | 38 to 55 |
| Magazine | 85 mm, straight, 5 rounds of a longer cartridge | 70 to 110 |

## What is new

| Slot | New part | What is seen |
|---|---|---|
| frame | the rifle's | a round, closed receiver with a small port on the right; a bolt with a handle turned down, worked by hand; a trigger with a wide guard, for gloves; the short magazine |
| stock | a precise stock | a cheek piece on two pillars and a butt that can be drawn out, each with a wheel to lock it; open under the cheek |
| handguard | a long, free handguard | slim and eight-sided, with slots to cool; a two-legged support folded along its underside |
| sight | a telescope | a long tube with a wide front, two wheels to set it, in two rings; caps folded up |
| muzzle | a long brake | three chambers with slanting walls that turn the gas to the sides |

Two examples: **precise** (all four new parts, dark grey over treated steel) and **hunter's** (the wooden stock and handguard of the family, the telescope, the slim muzzle, sand and oiled wood).

## Review Focus

1. A part made for the carbine that floats, gapes or pokes through on the rifle, and the other way round: a telescope on a short carbine receiver, a long handguard on a short barrel.
2. A hidden belief that there is one frame: names, limits and rules written with the carbine's numbers.
3. The bolt handle against the hand, the cheek and the sight's wheels: it must have room to be opened.
4. A telescope that is looked into: its glass, both ends, and no wall across the line of sight.

---

### Task 1: The frame is a choice

**Files:** Create `CarbineFrame.cs`; modify `CarbineTarget*.cs`, `CarbineLayout.cs`, `CarbineJoint.cs` as little as can be; tests beside the family's.

- [ ] **Step 1:** Failing tests: the carbine's mixes give the same meshes as before, hashed; a frame made only in a test is built with any parts.
- [ ] **Step 2:** `WeaponFrame(string Key, string Name, …)` holds the common bodies, their wear places, what must be kept free, and the triangle limit. The layout takes its numbers from a frame's own measures and no longer straight from `CarbineRecipe`. An example names its frame. Commit.

### Task 2: The rifle's frame

- [ ] **Step 1:** The frame from the tables, with wear places by cause: the bolt handle rubbed bright, the port's edge, the magazine's edges. Room to open the bolt is a kept-free space. The rules of the family hold for the rifle with **every existing part**, over its ranges.
- [ ] **Step 2:** Drawn beside the carbine in one grey, from the side, in front and behind, at least three times. Commit.

### Task 3: The four new parts

- [ ] **Step 1:** Each a file of its own with a permanent key. They keep the rules on the rifle and on the carbine. Where a part cannot fit a frame at some measure (a telescope longer than a short rail), it is made to fit by its own length, and never refused.
- [ ] **Step 2:** Looked at in grey and in colour, at least three times. Commit.

### Task 4: On the bench, and handed over

- [ ] **Step 1:** The bench's picker **weapon** ahead of the examples; the family view shows all examples of all weapons to one scale. Commit.
- [ ] **Step 2:** A fresh eye gets the outlines of both weapons at 30 m's size, in one grey, and says what each is for. At most two rounds. Whole-branch review; then the draft, with the reply form:

```
Seen <date> on <machine>.
I tell the rifle from the carbine at a glance: yes / no
It looks like a weapon for long range: yes / no
The rifle: right direction yes / no
What disturbs most: …
```

## Left for later, each with a yes of its own

- A recipe, a look sheet and frozen measures for the rifle: the owner's, when it is to be in the game.
- The telescope looked through, the bolt worked, the support unfolded.
- The rifle's rules: lock, range, signature, abilities (7.3).
- A pistol, for the sidearm's place.
