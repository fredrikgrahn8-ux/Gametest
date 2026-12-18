# The scene frames — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The preset `two-close` drawn on GitHub's machine with Godot's movie writer, its checkpoint frames kept, five clean runs of one commit compared with reg-cli, so the owner can keep or strike the scene judge.

**Architecture:** The preset file gains a timeline (named input actions at named frames) and named checkpoints. The client gains the game's ordinary input map (WASD as actions), a small player of timelines that presses those actions, and a line printed at each checkpoint naming the movie frame. A script draws one run locally or in CI. CI runs five drawings in parallel and one job compares them; the job is **on trial**: it reports and is not in `judges`' needs.

**Tech Stack:** Godot 4.7.1 .NET (`--write-movie`, `--fixed-fps`), reg-cli 0.18.16 (MIT, Node.js 20), Docker Compose, GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-16-walking-skeleton-design.md` ("The scene frames", goal 9); `docs/ai-handover.md` 7.4 and section 11's rows on the movie writer and reg-cli. Owner's yes, 16 December 2026: the CI change, up to 3 fix pushes.

**Stacking:** branch `skeleton/frames` from `skeleton/renderer`; the pull request's base is `skeleton/renderer`.

## Global Constraints

- "Until the owner keeps it, the frames job runs and reports but is not one of the jobs `judges` needs, so a judge on trial blocks nothing." (spec) — the new jobs are NOT added to `judges.needs`.
- "The player of timelines … presses what a player can press and nothing else; it sets no state and listens to nothing. … It is some dozens of lines, and if it grows past pressing named actions at named frames it is struck." (hand-over 7.4)
- "No checkpoint waits on a hit, a lock, or anything else the server decides." Checkpoints are frame counts.
- "A fixed seed, written in the preset, for everything random" — the preset carries `"seed"`; nothing in the skeleton is random yet, so it is carried and unused.
- "The tolerance is a threshold: the owner puts the figure in `thresholds/` by hand once the runs are read." The AI writes nothing in `thresholds/` or `baselines/`.
- "The frames job's candidate images for *approve* go in the artifact `approve-candidates`, which `approve.yml` reads; only one job of a run makes that artifact." Path inside it: `baselines/scenes/two-close/<checkpoint>.png`.
- reg-cli pinned to `0.18.16`; Node.js 20 via `actions/setup-node` pinned by commit SHA.
- "The client has no mode that moves by itself: input comes from the keys, or from the player of timelines." The partner client in a drawing is a smoke client, which never moves.
- Frames are kept small: the movie runs at 1280 × 720, and only checkpoint frames are kept.

## Review Focus

1. **The timeline names an action the input map lacks** — the client refuses at start with a line in words naming the action, rather than pressing nothing. (Task 1, Task 2)
2. **A checkpoint frame never comes** (the client quits or the movie is too short) — the drawing script fails in words naming the missing checkpoint, rather than comparing fewer frames. (Task 3)
3. **The movie starts before the match** (frames of the menu) — checkpoints count frames from the Welcome, not from process start. (Task 2)
4. **Five runs disagree** — the compare job still finishes, prints the largest differing share per checkpoint, and is not red-to-block (it is not in `judges`). (Task 4)
5. **The partner client leaves before the drawing ends** — its stay covers the drawing (`--smoke-seconds`), and the script checks the cell server logged two joins. (Task 3)

---

### Task 1: The timeline in the preset, and the flags

**Files:**
- Create: `src/Gametest.Rules/Timeline.cs`
- Modify: `src/Gametest.Rules/CommandLine.cs`, `cluster/presets/two-close.json`
- Test: `tests/Gametest.Rules.Tests/TimelineTests.cs`, `tests/Gametest.Rules.Tests/CommandLineTests.cs`

**Interfaces:**
- Produces: `public sealed record Timeline(int Seed, IReadOnlyList<TimelineStep> Steps, IReadOnlyList<Checkpoint> Checkpoints)` with `public static Timeline Parse(string presetJson)` (reads the preset file's `seed`, `timeline`, `checkpoints`; a preset without them gives an empty timeline); `public sealed record TimelineStep(int Frame, string Action, bool Down)`; `public sealed record Checkpoint(int Frame, string Name)`; `public IEnumerable<TimelineStep> At(int frame)`; `public Checkpoint? CheckpointAt(int frame)`; `public int LastFrame { get; }` (the largest frame named). Throws `InvalidDataException` on a negative frame, an empty action or name, or two checkpoints with one name.
- Produces: `ClientOptions` gains `string? Timeline` (`--timeline=<path>`) and `int SmokeSeconds` (`--smoke-seconds=<n>`, 1 to 600, default 10; out of range → 10).
- `two-close.json` gains: `"seed": 1`, `"timeline": [ { "frame": 30, "action": "move_forward", "down": true }, { "frame": 90, "action": "move_forward", "down": false }, { "frame": 120, "action": "move_right", "down": true }, { "frame": 150, "action": "move_right", "down": false } ]`, `"checkpoints": [ { "frame": 20, "name": "after-loading" }, { "frame": 100, "name": "after-walking" }, { "frame": 170, "name": "after-strafing" } ]`. The cell server must still parse the file (Preset ignores these keys; add a test that the real file still parses as a Preset).

- [ ] **Step 1: Write the failing tests**: `TwoCloseHasItsTimeline` (reads the real file: 4 steps, 3 checkpoints, seed 1, LastFrame 170); `StepsAreFoundByFrame`; `ACheckpointIsFoundByFrame`; `APresetWithoutATimelineHasAnEmptyOne`; `ANegativeFrameIsRefused`; `TwoCheckpointsWithOneNameAreRefused`; `TwoCloseIsStillAPreset`; in CommandLineTests: `TimelineIsRead`, `SmokeSecondsIsRead`, `SmokeSecondsOutOfRangeIsTen`.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run them to see them pass**; full suite; strict build.
- [ ] **Step 5: Commit**: `git commit -m "The preset's timeline and checkpoints, and the flags that use them"`

### Task 2: The input map and the player of timelines

**Files:**
- Modify: `client/project.godot` (an `[input]` section), `client/Match.cs`
- Create: `client/TimelinePlayer.cs`

**Interfaces:**
- Consumes: `Timeline`, `ClientOptions.Timeline`, `ClientOptions.SmokeSeconds` (Task 1).
- Input actions in `project.godot`: `move_forward` (W), `move_back` (S), `move_left` (A), `move_right` (D), `hand_over` (F1), by physical key. `Match` reads movement with `Input.IsActionPressed`/`Input.GetAxis` and F1 through `hand_over`; behaviour for a player at the keys is unchanged.
- `TimelinePlayer` (a `Node`, added by `Match` when `--timeline` is given, after the Welcome): counts its own frames from 0 in `_Process`; at each step calls `Input.ActionPress(action)` or `Input.ActionRelease(action)`; at each checkpoint prints exactly `frames: checkpoint <name> at movie frame <Engine.GetFramesDrawn()>`; after `LastFrame + 10` frames prints `frames: done` and quits with exit code 0. At start, every action the timeline names must exist in `InputMap` (`InputMap.HasAction`); otherwise it prints `frames: unknown action <name>` and quits with exit code 1. Nothing else: no state set, no messages read.
- With `--timeline`, the timeline client holds the controls without focus (a movie run has no focus to follow).
- `--smoke-seconds` sets how long a smoke client sends before it quits (default 10).
- [ ] **Step 1: Build** strict (`-c Release -warnaserror` for the solution and the client) and Debug for Godot.
- [ ] **Step 2: Under xvfb-run with a local cluster**: one smoke partner (`--smoke --smoke-seconds=120`), then `godot --path client --write-movie <scratch>/frames/f.png --fixed-fps 30 --resolution 1280x720 -- --address=127.0.0.1 --timeline=<repo>/cluster/presets/two-close.json`; the three checkpoint lines and `frames: done` printed, exit 0; look at the three frames named by the lines (the AI's look; nothing pushed). A timeline with an unknown action exits 1 with its line.
- [ ] **Step 3: Commit**: `git commit -m "The input map, and the player of timelines that presses it"`

### Task 3: The drawing script

**Files:**
- Create: `tools/draw-frames.sh`

**Interfaces:**
- `tools/draw-frames.sh <cluster-dir> <out-dir> [preset]`: starts the cluster from `<cluster-dir>` (`docker compose up -d`, `PRESET` set), starts a smoke partner client (`--smoke --smoke-seconds=120`) in the background, waits until the cell server logged `client joined` once, runs the timeline client with the movie writer as in Task 2 into a temporary folder (`xvfb-run -a` when `DISPLAY` is unset), copies each checkpoint's frame to `<out-dir>/<name>.png` by the frame numbers the client printed, deletes the rest, checks the cell server logged two joins, stops the partner and the cluster (always, also on failure). Fails in words naming any checkpoint whose frame is missing, and when the timeline client exits non-zero. Godot is `$GODOT` if set, else `godot`. Builds the client (Debug) first.
- [ ] **Step 1: Run it twice on the development machine** into two scratch folders; report each checkpoint's file size and whether the two runs' frames are byte-identical (`cmp`), and run `npx reg-cli@0.18.16` between them if Node is installed (report if it is not). Nothing pushed.
- [ ] **Step 2: A missing checkpoint fails in words** (a temporary timeline whose checkpoint lies past the client's end; not committed).
- [ ] **Step 3: Commit**: `git commit -m "The drawing of a preset's checkpoint frames, on any machine with Docker and Godot"`

### Task 4: CI — five drawings and their comparison (locked path; the owner's yes of 16 December 2026)

**Files:**
- Modify: `.github/workflows/ci.yml` (written by the controller through the shell)

**Interfaces:**
- Job `frames`: `needs: [cluster]`, a matrix `run: [1, 2, 3, 4, 5]`, each: checkout, setup-dotnet, download `cluster-linux`, Godot from the shared cache (or HTTPS-only download as in `client`), `sudo apt-get install -y xvfb` if missing, `tools/draw-frames.sh out/cluster out/frames`, upload `frames-<run>`.
- Job `frames-compare`: `needs: [frames]`, `if: always()`; downloads `frames-1` … `frames-5`; setup-node 20 (pinned SHA); for runs 2–5: `npx reg-cli@0.18.16 frames-<n> frames-1 diff-<n> -J report-<n>.json -E` (no threshold: the share each differs by is what the owner reads); prints one table: checkpoint × run → differing share; uploads the reports and diffs as `frames-compare`; puts run 1's frames in `artifacts/approve/baselines/scenes/two-close/` and uploads `approve-candidates`; if a `baselines/scenes/two-close/` exists on the branch, also compares run 1 with it and prints the share. Never fails the workflow on a difference; fails only when a drawing is missing.
- `judges.needs` is unchanged.
- [ ] **Step 1: Write the jobs; validate** with `python3 -c "import yaml; yaml.safe_load(open('.github/workflows/ci.yml'))"`.
- [ ] **Step 2: Commit**: `git commit -m "CI: the scene frames on trial, five drawings and their comparison"`

### Task 5: The pull request

- [ ] **Step 1: Push** `skeleton/frames`, open the pull request with base `skeleton/renderer`, describing: what the trial shows and how the owner reads it (the table in the `frames-compare` job's log; the frames as artifacts); that the job is not in `judges` until the owner keeps it; that the tolerance goes in `thresholds/` by the owner's hand; the AI's own look at the frames on the development machine; push count against the 3 fix pushes.
- [ ] **Step 2: Wait for CI** and report each check and the comparison table.
