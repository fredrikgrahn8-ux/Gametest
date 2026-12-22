# The Carbine in Hands Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The owner presses **In hands** on the test bench and sees the generated carbine as a player does: held by the game's figure, on the game's own ground, by day and at dusk, and walks the camera round it.

**Architecture:** A view of its own beside the target view. The figure, the ground, the sun's day and the camera's rig are the game's own, read and not changed. A pose says where the carbine is against the chest and how the chest, the neck and the head stand; Godot's own two-bone IK then takes each wrist to where the palm lies on the frozen point, and the fingers are closed on the form itself, whatever form it is. So a longer barrel, another grip or a new part needs no new pose.

**Tech Stack:** .NET 10 strict build, xUnit, Godot 4.7.1 .NET, Forward+, Terrain3D.

**Spec:** the owner's words on #133, 22 December 2026 ("looks very good … how do we take it further?"), and his choice that night: "the carbine in the hands". `docs/game-concept.md` 17.6 and 17.10; the frozen measures of `CarbineMeasures`.

## Global Constraints

- Nothing of the game changes: `Match.cs`, `CarbineForm.cs`, `CarbineScene.cs` and `PlaceholderBody.cs` are read only. Today's sheets stay byte for byte and the weekly drills still apply.
- No locked path. `src/Gametest.Generators` and `client/WornSurfaces.cs` are not touched: a library of parts is being built there at the same time. The view takes its carbine through one small file, `client/HandsCarbine.cs`.
- `Bench.cs` gets the button and the option, and nothing else.
- The hands hold the frozen points, for every recipe the sliders can give and in every pose: the left palm within 5 mm of its point on the handguard's underside, the right palm on the grip's side with its point, which is inside the grip, straight under it. Where an arm is too short the check says so.
- The figure, its skeleton and its movements are the placeholder's. Nothing is downloaded and nothing is animated by hand.
- 30 frames a second with everything in the picture, 1920 x 1080, on the Intel card: at most 33 ms.
- A draft, stacked on #133. No underscores in test names, no float `==`, 0 warnings.

**Stop and tell the owner if:** the placeholder's body cannot hold the carbine without looking broken; or the ground and the carbine cannot be drawn together within the time.

## Review Focus

1. Hands beside the weapon, or fingers through it.
2. Elbows through the body, the stock through the shoulder, the magazine through the thigh.
3. A figure that floats, or whose feet slide when it walks.
4. Recipes at the ends of the sliders: the longest barrel on the longest stock is held by the same arms.
5. What the view leaves behind when it is closed: nodes, the day's light, the shadow setting.

---

### Task 1: The arithmetic of a hold

**Files:**
- Create: `src/Gametest.Rules/Bodies/HandClosing.cs`, `src/Gametest.Rules/Bodies/WeaponHold.cs`
- Test: `tests/Gametest.Rules.Tests/HandClosingTests.cs`, `tests/Gametest.Rules.Tests/WeaponHoldTests.cs`

- [x] **Step 1:** Failing tests: a finger closed on a tube touches it and does not go into it; with nothing to hold it closes to its limit; a palm set on a point has its middle there and its wrist behind; the chest turns just as far as the support arm needs, not farther, and never past its limit; the eye is brought to the sight's line as near as the neck reaches.
- [x] **Step 2:** Implement in plain arithmetic. Commit.

### Task 2: The carbine in the hands

**Files:**
- Create: `client/HandsCarbine.cs`, `client/WeaponHands.cs`

| Pose | The carbine | The figure |
|---|---|---|
| **at rest** | across the body, muzzle down to the left | upright, looks ahead, finger along the side |
| **ready** | butt in the shoulder, muzzle down in front | the left shoulder forward, looks over the sight, finger along the side |
| **aiming** | level, butt in the shoulder | leans in, cheek at the stock, the right eye on the sight's axis, finger on the trigger |

- [x] **Step 1:** Modifiers on the placeholder's skeleton after its own: the pose, Godot's `TwoBoneIK3D` for both arms, then the hands' turn and the fingers.
- [x] **Step 2:** Going from one pose to another takes a moment and never lets go of the carbine.
- [x] **Step 3:** A check that prints, for each pose and for recipes at the sliders' ends, how far each palm is from its point. Commit.

### Task 3: The view on the bench

**Files:**
- Create: `client/HandsView.cs`, `client/HandsPlace.cs`, `client/WearSlider.cs`, `client/FrameTime.cs`
- Modify: `client/Bench.cs`, `client/TargetView.cs` (gives the slider and the time's line to the files above, and uses them)

- [x] **Step 1:** The ground baked as the match bakes it, the figure on the valley's floor with the valley's side behind (the great ridge is two kilometres off and only a horizon), the match's sky, fog and sun. What the ground costs and nobody sees is taken away in this view alone.
- [x] **Step 2:** Poses, stand and walk, day and dusk with a slider for the hours between, the condition and the copy, the time for a frame.
- [x] **Step 3:** The camera starts in front of the figure, a little to its right, so that the weapon is seen. Dragging goes round, the wheel comes nearer, down to the hands; **as a player sees it** goes back.
- [x] **Step 4:** `--bench=hands`, and options for a picture. Commit.

### Task 4: Look and mend

- [x] **Step 1:** Pictures on the Intel card: each pose, day and dusk, from a player's distance and close on both hands. At least five rounds.
- [x] **Step 2:** The time for a frame at 1920 x 1080, standing and walking, day and dusk.
- [x] **Step 3:** All tests, the strict build, the sheets drawn and compared. Hand over:

```
Seen <date> on <machine>.
Looks held, not glued on: yes / no
The best pose: at rest / ready / aiming
What disturbs most: …
Time a frame, as a player sees it: … ms
```

## Left for later

- The match itself: which pose a player is in, and the others seen with it. It needs the state sent, which is a task of its own.
- Recoil, reloading, changing hands, running with the weapon.
- MPFB2's body in place of the placeholder. The holds are bound to the humanoid profile's bones, not to this body, but its measures are read from this one.
- Makers' parts: every stock, handguard, sight and muzzle of the library is held by the same code. A grip of another form is met when there is one.
