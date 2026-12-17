# Measurement 11, the renderer — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Two buttons on the start menu that each open one test scene in Godot's Forward+ or Mobile renderer, with the frame rate and the renderer's name on screen, so the owner can choose the renderer on the target machine.

**Architecture:** Each button starts a new client process of the same build with Godot's own `--rendering-method` argument and the client's flag `--measure-renderer`; that process opens the test scene instead of the menu. The frame-rate figures are computed by a small pure class in the rule library (tested); the scene itself is Godot glue. No server, no network, no CI change.

**Tech Stack:** Godot 4.7.1 .NET, C# on .NET 10, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-16-walking-skeleton-design.md` (goal 8, "Measurement 11", "Order of pull requests" item 2). Approved by the owner on 16 December 2026.

**Stacking:** branch `skeleton/renderer` from `skeleton/smoke`; the pull request's base is `skeleton/smoke` (PR #14), per the owner's decision of 16 December 2026.

## Global Constraints

- The start-menu copy, exactly: `[ Measure renderer: Forward+ ]  [ Measure renderer: Mobile ]` — buttons `Measure renderer: Forward+` and `Measure renderer: Mobile`, on a row of their own under the test-match row.
- The test scene, from the spec: "sun, sky, one shadow at close range, a few hundred boxes and the two capsules, the frame rate and the renderer's name on screen."
- "The owner reads the rate and looks at both on the target machine, and chooses; the choice is written into the concept's 17.10 by the owner." The AI writes nothing into `docs/game-concept.md`.
- No CI change: `.github/` is not touched.
- Each window is its own process (spec anti-goal: no shared state); a measure window never connects to a cluster.
- Everything in the earlier plan's Global Constraints still holds (warnings as errors, analyzers, no silencing, locked paths, English in code and commits).

## Review Focus

1. **The requested renderer is not the one running** (Godot falls back, e.g. no Vulkan for Mobile on the target machine) — the screen must show the renderer actually running, read from the engine, not the button's label. (Task 2)
2. **Vsync caps both renderers at the monitor's rate**, hiding the difference the owner is to see — vsync is off in the test scene, and the screen says so. (Task 2)
3. **Different window sizes give different rates** — the measure window has a fixed size, 1280 × 720, in both renderers. (Task 2)
4. **No cluster on the network** — the measure buttons work without one (enabled from the start). (Task 2)
5. **An odd frame time** (zero, negative, a hitch of seconds) — the figures stay finite and the hitch shows as the worst frame, not as a broken average. (Task 1)

---

### Task 1: The frame-rate figures and the flag

**Files:**
- Create: `src/Gametest.Rules/FrameRate.cs`
- Modify: `src/Gametest.Rules/CommandLine.cs`
- Test: `tests/Gametest.Rules.Tests/FrameRateTests.cs`, `tests/Gametest.Rules.Tests/CommandLineTests.cs`

**Interfaces:**
- Produces: `public sealed class FrameRate { public FrameRate(double windowSeconds = 5.0); public void Add(double frameSeconds); public double AverageFps { get; } public double WorstFrameMs { get; } public int Frames { get; } }` — over the frames of the last `windowSeconds` (by summed frame time): average frames per second = frames ÷ summed seconds; worst = the longest frame in the window, in milliseconds. A frame time ≤ 0 or not finite is ignored. Before any frame both figures are 0.
- Produces: `ClientOptions` gains `bool MeasureRenderer`, parsed from `--measure-renderer` (record: `ClientOptions(int? TestMatchSlot, string? Address, bool Smoke, bool MeasureRenderer)`). Update every existing construction site.

- [ ] **Step 1: Write the failing tests**: `NothingBeforeTheFirstFrame` (both figures 0); `SixtyFramesOfOneSixtiethAreSixtyFps` (AverageFps within 0.001 of 60); `TheWorstFrameIsTheLongest` (frames 0.010, 0.050, 0.010 → WorstFrameMs 50); `OldFramesLeaveTheWindow` (window 1 s: 100 frames of 0.02 s then 10 of 0.1 s → AverageFps 10, WorstFrameMs 100); `BadFrameTimesAreIgnored` (0, −1, NaN, +∞ add nothing); `AHitchShowsAsTheWorstFrame` (59 frames of 1/60 and one of 2.0 s in a 5 s window → WorstFrameMs 2000, AverageFps finite and > 0); in CommandLineTests: `MeasureRendererIsRead` and `MeasureRendererIsOffByDefault`.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement** `FrameRate` (a queue of frame times and their running sum) and the flag.
- [ ] **Step 4: Run them to see them pass**; full suite and `dotnet build Gametest.slnx -c Release -warnaserror` clean.
- [ ] **Step 5: Commit**: `git commit -m "The frame-rate figures of the renderer measurement, and its flag"`

### Task 2: The buttons and the test scene

**Files:**
- Create: `client/RendererTest.tscn`, `client/RendererTest.cs`, `client/Measure.cs`
- Modify: `client/StartMenu.tscn`, `client/StartMenu.cs`

**Interfaces:**
- Consumes: `FrameRate`, `ClientOptions.MeasureRenderer` (Task 1); the capsule scene `client/Player.tscn` (as the earlier tasks left it).
- Produces: `public static class Measure { public static bool Start(string renderingMethod); }` in `client/Measure.cs` — starts a new process of the same executable with the arguments before `--` carried over **minus any existing `--rendering-method <x>` pair**, then `--rendering-method <renderingMethod>`, then `--`, `--measure-renderer`. `renderingMethod` is `forward_plus` or `mobile`. Returns false if the process could not be started (the menu then shows a red line in words, as the test-match button does).
- The start menu: with `MeasureRenderer` set, it goes straight to `RendererTest.tscn` (no discovery). Otherwise the two buttons are shown and enabled from the start; each calls `Measure.Start`.
- The test scene (`RendererTest.tscn`, fixed and identical in both renderers):
  - a `WorldEnvironment` with a procedural sky; a `DirectionalLight3D` sun with shadows on;
  - a flat ground plane; 400 boxes of 1 m in a 20 × 20 grid, 2 m apart, each its own `MeshInstance3D` (no MultiMesh: draw calls are part of what is measured), all casting shadows;
  - the two capsules (instances of `Player.tscn`) standing 5 m apart in front of the camera, one of them 1.5 m from the camera's line so its shadow falls close to the viewer ("one shadow at close range");
  - a fixed `Camera3D` (no movement), looking across the grid;
  - an on-screen label, top left, updated twice a second: the line `Renderer: <actual>` where `<actual>` is read from the engine (`RenderingServer.GetCurrentRenderingMethod()` if Godot 4.7.1 has it, else `ProjectSettings.GetSetting("rendering/renderer/rendering_method")` with the command-line override applied — say in the report which), and the lines `<AverageFps:0> fps (5 s average)`, `worst frame <WorstFrameMs:0.0> ms`, `vsync off, 1280 × 720`, and the GPU's name (`RenderingServer.GetVideoAdapterName()`);
  - on `_Ready`: vsync off (`DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled)`), window size 1280 × 720, window title `Gametest — renderer measurement (<actual>)`; `Engine.MaxFps = 0`.
  - Esc quits the process.
- [ ] **Step 1: Build**: `dotnet build client/Gametest.Client.csproj -c Release -warnaserror` and `dotnet build Gametest.slnx -c Release -warnaserror` → succeeded, 0 warnings.
- [ ] **Step 2: Run both renderers on the development machine** (the AI's look, not evidence): `godot --path client -- --measure-renderer` once with `--rendering-method forward_plus` and once with `--rendering-method mobile` before the `--`, under `xvfb-run` if there is no screen; report the label's lines for each, and whether the actual renderer matches the requested one. If a renderer cannot start under Xvfb, say so; do not change the scene to make it start.
- [ ] **Step 3: The menu buttons**: start the client normally, press each button (or call the handler in a quick run), and check in the process list that a second process with the right arguments started; stop only processes you started.
- [ ] **Step 4: Commit**: `git commit -m "Measurement 11: two buttons, one test scene, the frame rate in each renderer"`

### Task 3: The pull request

- [ ] **Step 1: Push** `skeleton/renderer` and open the pull request with base `skeleton/smoke`, describing: what the owner does (on the target machine, after `play <n>`: press each measure button, read the lines, look at both, choose; write the choice into the concept's 17.10 by hand); that the measurement needs no cluster; that Windows behaviour (Vulkan or D3D12, fallbacks) was not tried by the AI; that *locked paths* runs only once the base is `main`.
- [ ] **Step 2: Wait for CI** and report each check by name.
