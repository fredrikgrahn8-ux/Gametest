# The Crate and the Silo Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The two things the owner sees in every play test, a brown box and a grey box, get a form, materials and wear like the carbine's, shown on the test bench as a draft. The silo's form also shows where its job stands, so that the thing itself says what is to be done.

**Architecture:** Two grammars built with the generators that exist (loft, sweep, extrusion, lathe) from the same frozen measures as today's boxes. Edges, crevices, wear and treatments are those of #133 and of the library of parts. The bench gets one view for things, with a picker.

**Tech Stack:** .NET 10 strict build, xUnit, Godot 4.7.1 .NET, Forward+.

**Spec:** the owner's yes of 22 December 2026 to the night's work; `docs/game-concept.md` 3.8 (the silo's four steps: casing, lock, vessel, lift; one or two anchor points), 5 (harvesters), 11.2 and 14.6 (worn, industrial), 17.1 to 17.5; the measures in `CrateRecipe` and `Silo`.

## Global Constraints

- The measures are frozen: a crate of a recipe fills exactly its box (500 x 350 x 300 mm for the common one, 900 x 400 x 180 for the heavy one), the silo exactly 3 x 3 x 6 m at its place. Nothing sticks out, and hands, reach and collision are untouched.
- On the bench only. `Match.cs`, `CrateView.cs` and `SiloView.cs` are not changed: putting the forms into the game is a decision and a pull request of its own, after the queue is played.
- What carries meaning is seen from afar: a crate reads as something to lift, a silo as something to open, and its state from ten metres without a text.
- Every part has a use. No glow, no text, no marks. Wear has a cause.
- At most 900 triangles a crate and 8,000 the silo (6,000 until the second fresh eye; raised for the hole, 22 December 2026), built within the 100 ms of 17.10.
- No texture files, no ready-made models. No locked path; today's sheets byte for byte; the weekly drills still apply.
- A draft, stacked on the carbine family. No underscores in test names, no float `==`, 0 warnings.

## The silo's four states

The job's steps are parts of the thing. Each state is the same form with parts moved or gone:

| State | What is seen |
|---|---|
| closed | a riveted casing of bolted plates round a drum, a hatch with a lock on the side the player works on, lugs on the vessel's top behind a grille |
| casing open | the front plates cut away along a burnt edge and leaning beside it; the lock's box and its bar bare |
| lock open or broken | the lever swung up and the yellow yoke down; or the lever cut off, the box broken open and the yoke crooked |
| vessel free, then gone | the inner vessel turned out a hand's breadth on its rails, its lugs bare: two for a careful lift, one used for a fast one; then an empty cradle |

## Review Focus

1. Parts that pass outside the frozen box in one of the states.
2. A state that cannot be told from the next at ten metres.
3. Big flat sides: they need plate seams, weld lines and wear with a cause, or they look like a box again.
4. Scale: the wear's grain and scratches are in millimetres and must not grow with the thing.

---

### Task 1: The crate
- [x] A crate from its recipe: boards or plates on a frame, corner fittings, two handles a hand fits in, a lid with a latch, feet that let another crate stand on it. Tests: fills its box exactly, closed parts, stacking, both recipes and random ones. Wear places. Commit.

### Task 2: The silo and its states
- [x] `SiloForm.Build(SiloState state)` with the parts of the table; tests for the box, the states, what is bare in which. Wear places: feet and lower plates dirtied from the ground, rain streaks under seams and bolts as dirt without rust, the ladder's rungs rubbed, the hatch's edge worn. Commit.

### Task 3: Things on the bench
- [x] A button **Things** with a picker (crate, heavy crate, silo, and today's plain box for comparison), a slider for the condition, and for the silo a row for its four states. A figure of the player's height stands beside for scale. The camera starts where a player would stand. Commit.

### Task 4: Look, mend, hand over
- [x] At least three looks at each; a fresh eye that does not know the work is shown the silo's four states without names, says what one can do with it in each, and what looks false. At most two rounds. Whole-branch review; then the draft, with the reply form:

```
Seen <date> on <machine>.
The crate: right direction yes / no
The silo: right direction yes / no
I see what state the silo is in without reading: yes / no
What disturbs most: …
```

## Left for later, each with a yes of its own
- The forms in the game, in place of the boxes; the cut, the lock and the lift as movements.
- The cell pack, the cassette, the tools and the suit, which are boxes too.
- The rest of the abandoned harvester that the silo sits in.

## Added on 22 December 2026, after the second fresh eye

The hole in the front was what disturbed most, and how the lock is could hardly be told at ten metres. So the front is now cut by a hand in a hurry: the piece with the hatch has fallen and
stands on a corner in the sand, the piece with the outer lock hangs by what was not cut. And the lock has something to hold: a yoke across the vessel on each worked side, on two rods outside
the casing. It is up while the lock is shut, down at the casing when it is opened, and askew when it is broken.

After the third: the lever is seen to move the yoke, by a link to the toe that the left rod stands on, and all of that has a dull yellow of its own. An opened yoke is outside the way that the
vessel is lifted; what a broken one still blocks has to be forced aside.
