# Batch 9: the camera in third person, on keyboard and mouse and on a gamepad (A6) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The test match's camera sits behind the character with free rotation and zoom, never goes into the
ground, and every action of the match works the same from keyboard and mouse and from a gamepad.

**Architecture:**
- **Rule library (`Gametest.Rules`):** a pure `CameraRig` that turns the feet, the heading and the camera's own
  yaw offset, pitch and distance into a camera position and a look-at point, and lifts the position above a
  height the caller gives. Pure, so it is tested and counts for coverage.
- **Client:** `Match` keeps the rig's state (yaw offset, pitch, distance), feeds it from the mouse and the right
  stick, and places `Camera` from the rig. The settings are constants in `client/CameraSettings.cs`.
- **Input map (`client/project.godot`):** every action has a key or mouse button and a gamepad button or axis.
  A test reads the file and fails if an action lacks either.
- **Start menu:** usable with the gamepad through Godot's built-in `ui_*` actions and a focused first button.

**Tech Stack:** .NET 10, Godot 4.7.1 .NET, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-19-batches-7-20-roadmap.md`, batch 9 (approved 19 December 2026). Also
concept 2.5 and `docs/steps.md` step A6.

## Global Constraints

- **The default camera is today's camera, to the centimetre.** At yaw offset 0, the default pitch and the default
  distance, the rig gives exactly what `Match.PlaceCamera` gives on 19 December 2026:
  - position = feet − facing × 4 m + up × 2 m;
  - look-at = feet + up × 1.2 m + facing × 2 m;
  - facing = (sin h, 0, −cos h) for heading h.
  So the scene frames do not change, and batch 9 asks for no *approve*. The roadmap promised only two approves
  (batches 8 and 10).
- **Settings are constants in `client/CameraSettings.cs`** (the roadmap: "its settings are constants in the
  client"). These are the AI's first figures, labelled as such, and the owner changes them by playing:
  - `MinDistanceMetres = 2`, `MaxDistanceMetres = 12`, `ZoomStepMetres = 0.5`;
  - `MinPitchDegrees = -30`, `MaxPitchDegrees = 60`, the default pitch being today's angle (about 26.6°, from
    atan(2/4));
  - `MouseDegreesPerPixel = 0.2` (moved from `Match`, unchanged), `StickDegreesPerSecond = 150`;
  - `GroundClearanceMetres = 0.3`;
  - `FreeLookReturnDegreesPerSecond = 360`.
- **Rotation:**
  - mouse X and right stick X turn the character, as mouse X does today;
  - mouse Y and right stick Y tilt the camera (pitch);
  - while `free_look` is held, mouse X and right stick X turn the camera around the character (the yaw offset),
    and the character keeps its heading;
  - when `free_look` is let go, the yaw offset returns to 0 at `FreeLookReturnDegreesPerSecond`.
- **Zoom:** `zoom_in` and `zoom_out` change the distance by `ZoomStepMetres`, clamped to the limits.
- **The camera never goes into the ground:** its height is at least the drawn ground under it plus
  `GroundClearanceMetres`. The height comes from the same source the match draws the ground with
  (`GroundView.DrawnHeight`).
- **The input map:** actions and their bindings (Godot 4.7 event types; `device: -1` means any device):

  | Action | Keyboard and mouse | Gamepad |
  |---|---|---|
  | `move_forward`, `move_back` | W, S (today) | left stick Y −, + (axis 1) |
  | `move_left`, `move_right` | A, D (today) | left stick X −, + (axis 0) |
  | `run` | Shift (today) | left stick click (button 7) |
  | `hand_over` | F1 (today) | Back (button 4) |
  | `mark` | Tab (today) | left trigger (axis 4 +) |
  | `fire` | 1 (today) | right trigger (axis 5 +) |
  | `look_left`, `look_right` (new) | (mouse motion, see below) | right stick X −, + (axis 2) |
  | `look_up`, `look_down` (new) | (mouse motion, see below) | right stick Y −, + (axis 3) |
  | `zoom_in`, `zoom_out` (new) | wheel up, wheel down (mouse buttons 4, 5) | d-pad up, down (buttons 11, 12) |
  | `free_look` (new) | right mouse button held (mouse button 2) | right shoulder (button 10) |
  | `release_mouse` (new) | Escape | Start (button 6) |

  Mouse motion has no action in Godot. So the four `look_*` actions are tested as "has a gamepad axis", and mouse
  motion is the keyboard-and-mouse side of them. The test names this exception in one list, and only these four.
- **The gamepad needs no mouse.** Today, movement waits for a captured mouse. A gamepad event (a button, or an
  axis beyond the dead zone) gives the window its controls exactly as a mouse click does today. `release_mouse`
  releases them on both.
- **The start menu works on a gamepad:**
  - the first button has the focus when the menu opens;
  - Godot's own `ui_up`, `ui_down` and `ui_accept` (d-pad and A, in Godot's defaults) move and press;
  - no `ui_*` action is redefined.
- **Build and analyzers:** the strict build gives 0 warnings. CA1707 means no underscores in test names. Sonar:
  no float `==`, no `System.Random`. Coverage of new code must be at least 80 % (`client/**` and `tools/**` are
  excluded).
- **No locked path is touched.** The scene frames must not change. Check this on this machine before and after,
  byte for byte, with the batch 8 frames kit (`scratchpad/b8-t4/`, Weston and its own bridge network).
- **Live runs only on the AI's own Docker bridge networks**, never host networking. None while the owner plays.
- **Commits** end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Never `git add -A`. The untracked
  `client/*.cs.uid` files are left alone.

## Review Focus

- **A pitch at its limit and a zoom at its limit stay at the limit.** Repeated input does not wind past it and
  then need unwinding.
- **Behind a ridge, the camera is lifted, not pushed through.** At a short distance on a steep slope, the lift
  must not put the camera above the look-at point so far that the character leaves the picture. The rig lifts the
  position only; the look-at point stays.
- **A gamepad on its own can start a match and play it.** No step on the way needs the mouse: the menu, the
  controls, movement and looking.
- **A stick resting off centre** (drift below the dead zone) neither turns the character nor gives the window
  its controls.
- **A timeline (the frames run) presses only its own actions.** The new actions are absent from the timelines,
  so the camera stays at the default and the frames do not change.

---

### Task 1: `CameraRig` in the rule library

**Files:**
- Create: `src/Gametest.Rules/Camera/CameraRig.cs`
- Test: `tests/Gametest.Rules.Tests/CameraRigTests.cs`

**Interfaces:**
- Produces:
  - `public readonly record struct CameraPose(double X, double Y, double Z, double LookX, double LookY, double LookZ)`;
  - `public static class CameraRig`:
    - `public static double DefaultPitchDegrees { get; }` = atan2(2, 4) in degrees;
    - `public static double DefaultDistanceMetres { get; }` = √20;
    - `public static CameraPose Pose(double feetX, double feetY, double feetZ, double headingDegrees,
      double yawOffsetDegrees, double pitchDegrees, double distanceMetres, Func<double, double, double> groundAt,
      double clearanceMetres)`;
    - `public static double Clamp(double value, double min, double max)`;
    - `public static double ReturnTowardZero(double yawOffsetDegrees, double degreesPerSecond, double seconds)`.

The rig's geometry: the look-at point is feet + up × 1.2 + facing × 2, where facing comes from heading + yaw
offset. The camera sits at the look-at point's pivot (feet + up × 1.2) moved back along −facing and up by pitch,
by a length chosen so that the default reproduces today's position exactly. Work out the pivot and length so that
pitch = `DefaultPitchDegrees` and distance = `DefaultDistanceMetres` give feet − facing × 4 + up × 2. Then lift Y
to at least `groundAt(x, z) + clearanceMetres`.

- [ ] **Step 1: Write the failing tests**
  - `DefaultPoseIsTodaysCamera`: for headings 0, 90, −135 and 179.99 and feet (10, 3, −7), the pose equals
    feet − facing × 4 + up × 2 and the look-at equals feet + up × 1.2 + facing × 2, within 1e-9 (no float `==`).
  - `YawOffsetTurnsCameraNotHeading`: heading 0 with offset 90 equals heading 90 with offset 0.
  - `LongerDistanceMovesCameraAway`: the distance from look-at to camera grows with `distanceMetres`.
  - `HigherPitchRaisesCamera`.
  - `CameraIsLiftedAboveGround`: `groundAt` returns 50 everywhere; the pose's Y is at least 50.3; the look-at is
    unchanged.
  - `CameraAboveGroundIsNotMoved`: `groundAt` returns −100; the pose equals the unlifted pose.
  - `ClampHoldsAtLimits`: values below, at and above both limits.
  - `ReturnTowardZeroStopsAtZero`: from 30 at 360 °/s, 0.05 s gives 12; 1 s gives 0, not −330. The same from −30.
- [ ] **Step 2: Run them and see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter CameraRig`
- [ ] **Step 3: Implement `CameraRig`.**
- [ ] **Step 4: Run them and see them pass**, then run the strict build of the solution (0 warnings).
- [ ] **Step 5: Commit:** "The camera's place is worked out by a rig, and its default is today's camera".

### Task 2: the match's camera turns, tilts and zooms, and stays out of the ground

**Files:**
- Create: `client/CameraSettings.cs`, with the constants of Global Constraints.
- Modify: `client/Match.cs`:
  - the fields `cameraYawOffset`, `cameraPitch` (default `CameraRig.DefaultPitchDegrees`) and `cameraDistance`
    (default `CameraRig.DefaultDistanceMetres`);
  - `PlaceCamera` calls `CameraRig.Pose` with `GroundView.DrawnHeight` as `groundAt`;
  - mouse motion: X turns the heading, or the yaw offset while `free_look` is held; Y changes the pitch, clamped;
  - `zoom_in` and `zoom_out` change the distance, clamped;
  - each frame without `free_look`, the yaw offset returns toward 0;
  - `MouseDegreesPerPixel` moves to `CameraSettings`.
- Modify: `client/project.godot`: add `zoom_in`, `zoom_out`, `free_look` and `release_mouse` with their keyboard
  and mouse events only. The gamepad comes in Task 3. Escape moves from the hard-coded `Key.Escape` case to
  `release_mouse`.

Verify on the GPU, in the AI's Weston set-up:
- the scene frames of `two-close` on this branch are byte-identical to those of the commit before this task, on
  this machine. Draw both with the batch 8 kit.
- `WalkGround` is untouched.

- [ ] Commit: "The camera turns, tilts and zooms behind the character, and stays above the ground".

**PR 9.1 ends here** (Tasks 1 and 2), stacked on batch 8's last pull request. The owner plays:
1. "With the mouse I tilt the camera and zoom with the wheel, and it does not go into the hill."
2. "Holding the right mouse button I look around me, and when I let go the camera comes back behind me."

### Task 3: every action has a key and a button; the test that says so

**Files:**
- Modify: `client/project.godot`: the gamepad events of the table in Global Constraints. Add the actions
  `look_left`, `look_right`, `look_up` and `look_down` (gamepad axes only). Dead zone 0.2 on every action, as today.
- Create: `tests/Gametest.Rules.Tests/InputMapTests.cs`. It reads `client/project.godot` as text from the
  repository root, found the same way the other tests find `presets/`. It parses the `[input]` section.
- Test:
  - `EveryActionHasAKeyOrMouseButton`: every action except the four `look_*` has an `InputEventKey` or an
    `InputEventMouseButton`;
  - `EveryActionHasAGamepadControl`: every action has an `InputEventJoypadButton` or an `InputEventJoypadMotion`;
  - `TheLookExceptionIsOnlyTheFourLookActions`: the exception list is exactly the four `look_*` actions, and each
    of them exists;
  - `NoTwoActionsShareAGamepadControl`: no two actions share the same button, or the same axis and direction;
  - `TimelinesUseOnlyKnownActions`: every action in `presets/` timelines exists in the map. This may already be
    covered; if so, it is not duplicated.
- [ ] Failing test first (the gamepad test fails before the events are added), then the map, then green.
- [ ] Commit: "Every action of the match has a key and a gamepad button, and a test holds it so".

### Task 4: the gamepad plays the match and opens it

**Files:**
- Modify: `client/Match.cs`:
  - a `JoypadButton` or `JoypadMotion` event beyond the dead zone gives the window its controls (as a mouse
    click does);
  - `Wish()` no longer waits for a captured mouse when the controls came from the gamepad;
  - each frame, `look_left`/`look_right` turn the heading (or the yaw offset while `free_look` is held) at
    `StickDegreesPerSecond` × the axis strength, and `look_up`/`look_down` tilt the pitch the same way;
  - `zoom_in` and `zoom_out` work from the d-pad (the same actions as Task 2);
  - `release_mouse` from Start releases the controls.
- Modify: `client/StartMenu.cs`: the first enabled button grabs the focus in `_Ready` and when the menu is shown
  again. The focus order follows the buttons' order (Godot's default for a `VBoxContainer`; check it).
- Modify: `client/Match.cs`: the HUD line that says "click to play" also says "or press a button on the gamepad".

Verify on the GPU, in the AI's Weston set-up:
- the scene frames are byte-identical to Task 2's;
- a scratchpad timeline that presses `look_right` for 30 frames turns the heading. Use a scratchpad copy; no
  timeline in `presets/` changes. This is shown by the `heading` the match already prints, or by a status line
  added for it.

There is no gamepad on this machine. The PR says so, and the owner's sentence waits for theirs.

- [ ] Commit: "A gamepad alone opens the match, walks, looks around and zooms".

**PR 9.2 ends here** (Tasks 3 and 4), stacked on 9.1. The owner plays:
3. "With only the gamepad I start a match from the menu, walk, run, look around and zoom, and nothing is missing."
4. "With keyboard and mouse the same things work, and nothing is missing either."
