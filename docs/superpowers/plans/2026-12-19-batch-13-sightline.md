# Batch 13: line of sight (B3) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A sense needs a clear line to what it notices.
- The line from a sensor to a mover is tested against the coarse height map.
- Heat and light need the line clear. Sound and vibration go around the ground, weakened.
- A sensor keeps what it noticed for two seconds, so nothing blinks at a crest.
- A second test buoy stands just below the ridge's crest on the plain's side. Walking over the crest, the owner leaves
  its sight.

**Architecture:**
- **Pure rules in `Gametest.Logic`:**
  - `Sightline.Clear`, which works over `Ground.CoarseHeightCm`;
  - `Sensing.Notices` gets the line;
  - a pure `SenseMemory` keeps a channel noticed for `MemoryTurns` after it was last noticed.
- **The cell server keeps one `SenseMemory` per member and sensor.** A hand-over starts it afresh on the new cell
  server: a short blink at a cell border is accepted and stated in the PR body.
- **Nothing changes on the wire.** `You.Sensors` already carries one entry per sensor. The client draws a second
  post.

**Tech Stack:** .NET 10, Godot 4.7.1 .NET, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-19-batches-7-20-roadmap.md`, batch 13 (approved 19 December 2026); concept
16.4; `docs/steps.md` B3. It builds on batch 12's plan: `Sensor`, `Sense`, `Sensing`, `Buoy.InWorld`, `You.Sensors`.

**Why a second buoy.** The roadmap's sentence is "behind the ridge the buoy loses me". The valley buoy of batch 12
stands 2.4 km from the ridge and hears out to 72 m, so the ridge can never come between it and a player it could
notice. A buoy that sees heat far, standing just below the crest, makes the sentence playable. The valley buoy stays
as it is.

## Global Constraints

- **Branch.** PR 13.1 = Tasks 1–3, on branch `batch13/pr1-sight`, stacked on `batch12/pr2-buoy`.
- **`Ground.CoarseHeightCm(int xCm, int zCm)`.** The existing private `CoarseCm`, made public under that name. It
  takes the same bilinear integer reading and refuses a point outside the world, as `HeightCm` does.
- **The sightline.**
  - The eye is 200 cm above the coarse ground at the sensor. The target is 150 cm above the coarse ground at the
    mover.
  - The line is sampled every `Sightline.StepCm = 400` cm, from the first step after the sensor to the last step
    before the mover.
  - It is blocked if the coarse ground at any sample is higher than the line's height there.
  - It uses integer arithmetic. The line's height at a sample is interpolated with `long` and rounded half away from
    zero.
  - A distance under one step is always clear.
- **Through the ground** (the AI's first figures):
  - heat and light are not noticed on a blocked line;
  - sound keeps 50 % and vibration keeps 70 % of their strength on a blocked line. Round half away from zero before
    the reach is worked out.
- **Memory.**
  - `SenseMemory.MemoryTurns = 20` (two seconds at 10 server turns a second).
  - A channel noticed at a decision stays in the verdict until `MemoryTurns` turns have passed with no decision
    noticing it.
  - Decisions still come every `Buoy.DecideEveryTurns = 5` turns.
- **The ridge buoy** (the AI's first figures):
  - `Sensor` id 2 at x = 118 000, z = 0: 20 m west of the crest at x = 120 000.
  - Its senses: `Heat` at acuity 2000 (a walker, heat 25, out to 500 m), `Sound` at 100 and `Vibration` at 150.
  - **Check the slope at the arrange step of its test:** from the ridge buoy, a point 150 m west on the plain side must
    be in clear sight, and a point 150 m east of the crest must be blocked. If the coarse map does not give that, move
    the buoy's x and record why. The figures above do not move.
- **The client** draws post 2 like post 1. A preset `ridge-buoy.json` has two places 100 m west of the ridge buoy:
  x = 108 000 and 108 500, z = 0, both heading east; no timeline (the frames use a scratch preset in the controller's kit).
- **Unchanged from batch 12:** strict build, coverage, Stryker ≥ 80 % on the new Logic files; no locked path; no
  `sentences/` file; the frames stay byte-identical (the two-close frames are far from both buoys).

## Review Focus

1. **Standing exactly on the crest**, where the line grazes the ground: a sample exactly at the line's height does
   not block; only higher ground blocks. Test it.
2. **A mover beside the sensor** (distance under one step) is always in clear sight.
3. **A mover outside the small world** cannot happen, because the cell clamps it. `Sightline` still refuses points
   outside, with a test.
4. **Memory does not hold a channel the line never allowed.** A channel that was never noticed is never in the
   verdict.
5. **A player who joins between decisions** gets the current verdict with empty memory, never a stale one from an
   earlier player with the same id.

---

### Task 1: the sightline and the ground in between (rules)

**Files:**
- Modify: `src/Gametest.Logic/Ground/Ground.cs` to make `CoarseHeightCm` public.
- Create: `src/Gametest.Logic/Signature/Sightline.cs`:
  - `public static class Sightline { public const int StepCm = 400; public static bool Clear(Ground ground, int fromXCm, int fromZCm, int toXCm, int toZCm) }`.
- Modify: `src/Gametest.Logic/Signature/Sensing.cs`:
  - `Notices(Sensor sensor, ChannelStrengths strengths, int distanceCm, bool clearLine)`;
  - batch 12's overload stays, meaning a clear line.
- Test: `SightlineTests`, `SensingTests` (new cases).
- [ ] **Failing tests first:**
  - Flat-ground lines are clear. Build a `Ground` over a `CoarseMap` test double if one exists; otherwise use the
    small world's plain near x = 0, where the coarse map is level.
  - In the small world, a line across the ridge crest from 150 m west to 150 m east is blocked.
  - Review Focus 1–3.
  - A blocked line: heat and light give `None` at any distance. A runner on `Soft` behind the line is heard to
    36 m (72 × 0.5) and felt to 25 m (24 × 0.7 = 16.8 → 17; 17 × 150 % = 25.5 → reach 2550 cm).
- [ ] **Implement, run, Stryker, commit:** "A sense needs a clear line over the ground; sound and vibration go around
  it, weakened".

### Task 2: memory, the ridge buoy, and the server (rules and cell)

**Files:**
- Create: `src/Gametest.Logic/Signature/SenseMemory.cs`:
  - `public sealed class SenseMemory { public const int MemoryTurns = 20; public Channels Decide(uint turn, Channels noticedNow) }`.
- Modify: `src/Gametest.Logic/Signature/Buoy.cs`: `Ridge` and `InWorld` = [`Test`, `Ridge`].
- Modify: `src/Gametest.Rules/Cell.cs`:
  - one `SenseMemory` per (member, sensor), dropped when the member leaves;
  - `Sightline.Clear` from the sensor to the member;
  - the verdict is `memory.Decide(...)`.
- Test: `SenseMemoryTests`; `BuoyTests` (the ridge buoy's arrange checks); cell tests:
  - a walker 150 m west of the ridge buoy is noticed on `Heat`;
  - after the walker moves 150 m east of the crest, `Heat` is still in the verdict for 20 turns, then gone;
  - Review Focus 4–5.
- [ ] **Failing tests, implement, run** the suites and the strict build. Run the small-form bot check once on
  `full11`.
- [ ] **Commit:** "The ridge buoy sees heat far and loses a player behind the crest two seconds later".

### Task 3: the second post (client)

**Files:**
- Modify: `client/BuoyView.cs` only if batch 12's view does not already draw every sensor in `Buoy.InWorld`.
- Create: `cluster/presets/ridge-buoy.json`.
- [ ] **Run the GPU frames kit.** The two-close frames must stay byte-identical.
  - Run it once with `ridge-buoy` and a scratch timeline:
    - walk east, over the crest and down the far side;
    - take a frame before the crest with the top orange, one 1 s past it with it still orange, and one 3 s past it
      with it grey.
  - Put the three in the PR body.
- [ ] **Commit:** "A second post stands below the ridge's crest".

**PR 13.1 ends here.** The owner plays with `PRESET=ridge-buoy`:
1. "Walking east over the crest, the post behind me goes dark a moment after I am over, and it does not blink while I
   walk along the crest."
