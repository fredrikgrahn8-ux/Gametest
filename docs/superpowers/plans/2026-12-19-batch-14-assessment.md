# Batch 14: the assessment and the channels (B4, B5) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The owner reads, without opening anything, whether a buoy notices them, and opens the channels with one key
to see what each channel gives and which one gave them away.

**Architecture:**
- **14.1, one line on the screen.** A pure `SensorText` in `Gametest.Rules` turns the own `You.Sensors` and the own
  place into one line, such as "The valley buoy hears you". The client shows it under the existing lines. Nothing
  changes on the wire.
- **14.2, the channels one key away.** The cell server already works out the own pace, ground and four strengths at
  each buoy decision. It now sends them to the own client in `You` (protocol version 7). A pure `ChannelPanel` in
  `Gametest.Rules` turns them, with the sensor notices, into a few lines. The client toggles a panel with a new
  action `channels`.

**Tech Stack:** .NET 10, Godot 4.7.1 .NET, MessagePack, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-19-batches-7-20-roadmap.md`, batch 14 (approved 19 December 2026); concept
16.5; `docs/steps.md` B4 and B5. It builds on batches 12 and 13: `Buoy.InWorld`, `SensorNotice`, `You.Sensors`,
`FootSignature`, `Pace`, `GroundKind`, `Sensing.ReachCm`, `SenseMemory`.

## Global Constraints

- **Branches.** PR 14.1 = Tasks 1–2, on `batch14/pr1-line`, stacked on `batch13/pr1-sight`. PR 14.2 = Tasks 3–5, on
  `batch14/pr2-channels`, stacked on `batch14/pr1-line`.
- **Buoy names** (`SensorText.Name(byte sensorId)`): id 1 "the valley buoy", id 2 "the ridge buoy", any other id
  "buoy {id}". Lower case; the line capitalises the first letter.
- **The verb** for a set of channels (`SensorText.Verb(Channels noticed)`), strongest first: `Heat` or `Light` →
  "sees you"; else `Sound` → "hears you"; else `Vibration` → "feels you"; `None` → "does not notice you".
- **Which buoy the line names** (`SensorText.Line(SensorNotice[]? notices, int ownXCm, int ownZCm)`):
  - Only buoys of `Buoy.InWorld` within `SensorText.ShownWithinCm = 100_000` on the ground plane (≤, by the
    rounded-down integer distance) are candidates. That is the post's draw range: `BuoyView.DrawRangeMetres` becomes
    `SensorText.ShownWithinCm / 100f`, so the two cannot drift apart.
  - Of the candidates, one that notices beats one that does not; a stronger verb beats a weaker; then the nearer;
    then the lower id.
  - A buoy missing from `notices`, or `notices` null, does not notice.
  - No candidate: an empty string (the line is hidden).
  - The line is "{Name capitalised} {verb}", e.g. "The ridge buoy sees you", "The valley buoy does not notice you".
- **The line on the screen:** a centred label at `OffsetTop = 120`, font size 24, under the warning line. Orange
  while the named buoy notices, white while it does not. It is renewed on every `You`; an empty text hides it.
- **The wire (14.2).** `Protocol.Version = 7`. `You` gets `[property: Key(4)] OwnSignature? Signature = null`, and
  `[MessagePackObject] public readonly record struct OwnSignature(byte Pace, byte Ground, int Heat, int Sound,
  int Vibration, int Light)`. `Pace` is a `Gametest.Logic.Pace` as a byte, `Ground` a `GroundKind` as a byte. The
  cell server sets it from the same pace, ground and strengths as `DecideSensors`, at the same moments (each decision
  and when a member is added), and sends it in every `You`.
- **The channels panel** (`ChannelPanel.Lines(You you) -> IReadOnlyList<string>`):
  - `you.Signature` null → exactly one line: "No signature yet".
  - First line: the pace and the ground: "Standing still", "Creeping", "Walking", "Running", followed by " on firm
    ground", " on soft ground", " on rock", " in water". An unknown pace byte gives "Moving"; an unknown ground byte
    adds nothing.
  - Then one line per channel in the order Heat, Sound, Vibration, Light: "{Channel} {strength} · carries {m} m",
    where m = `Sensing.ReachCm(strength, 100) / 100` (whole metres, rounded down); a strength of 0 gives
    "{Channel} 0 · gives nothing".
  - A channel that is in any notice's set gets " · gave you away to {names}", the names in sensor-id order joined
    with " and ", e.g. " · gave you away to the valley buoy and the ridge buoy". This holds even when the strength is
    now 0: a sensor remembers for two seconds (batch 13).
  - Last line, only when no channel gave you away: "Nothing gave you away".
- **The action `channels`:** physical key C (`physical_keycode` 67) and gamepad button 3 (Y). Each press toggles the
  panel. The panel is hidden at the start, so no scene frame changes. It is a left-aligned label at the left edge,
  anchored to the vertical middle, font size 20, one line per entry, renewed on every `You` while shown.
- **Unchanged:** strict build, coverage ≥ 80 %, Stryker ≥ 80 % on `SensorText` and `ChannelPanel`; no locked path;
  no `sentences/` file (the owner adds `notice.feature` and `channels.feature`); the two-close frames stay
  byte-identical (both buoys are over 1 km away there, so the line is hidden and the panel closed).
- **The figures stay as batches 12 and 13 left them.** A standing player stays silent with heat 20. A hand-over still
  starts a buoy's memory afresh: both buoys are over 800 m from every cell border of the small world, beyond every
  reach, so the line cannot blink at a border there.

## Review Focus

1. **A buoy exactly 1000 m away** is named (≤), and one at 1000.01 m is not. Test both in `SensorTextTests`.
2. **Two buoys in range, neither noticing:** the nearer is named. **Both noticing:** the stronger verb wins over the
   nearer. Test both.
3. **`Sensors` null, empty, or missing one buoy:** that buoy does not notice; the line never names it as noticing.
   Test all three.
4. **An unknown sensor id** in the notices (a newer server): no exception; the line ignores it (it is not in
   `Buoy.InWorld`), and the panel names it "buoy 7". Test both.
5. **A remembered notice after stopping:** strength 0 on Sound with Sound in a notice gives "Sound 0 · gives nothing
   · gave you away to the valley buoy". Test it in `ChannelPanelTests`.

---

### Task 1: the line's words (rules)

**Files:**
- Create: `src/Gametest.Rules/SensorText.cs`: `public static class SensorText` with `ShownWithinCm`, `Name`, `Verb`,
  `Line` as in Global Constraints, and `public static bool Notices(SensorNotice[]? notices, int ownXCm, int ownZCm)`
  telling whether the buoy `Line` names notices (the client colours the line by it).
- Test: `tests/Gametest.Rules.Tests/SensorTextTests.cs`.

**Interfaces:**
- Consumes: `Buoy.InWorld`, `Sensor`, `Channels`, `SensorNotice`.
- Produces: `SensorText.ShownWithinCm`, `SensorText.Name`, `SensorText.Line`, `SensorText.Notices` (Task 2 and
  Task 4 use them).

- [ ] **Failing tests first:** each verb from a single channel and from Heat|Sound (sees); `Name` for 1, 2, 7;
  standing beside the valley buoy with Sound noticed gives "The valley buoy hears you"; with no notices, "The valley
  buoy does not notice you"; at the plain's middle (x = 0) an empty line; Review Focus 1–4.
- [ ] **Implement, run the suite and the strict build, Stryker on `SensorText.cs`.**
- [ ] **Commit:** "One line says whether the buoy near you notices you".

### Task 2: the line on the screen (client)

**Files:**
- Modify: `client/Match.cs`: a `sensorLine` label (Global Constraints), set from `world.You` where `ShowYou` is
  called; hidden at the start and while the line is empty.
- Modify: `client/BuoyView.cs`: `DrawRangeMetres = SensorText.ShownWithinCm / 100f`.

**Interfaces:**
- Consumes: `SensorText.Line`, `SensorText.Notices`, the own state (`OwnState()`).

- [ ] **Build the client with the strict flags; run the suites** (the client has no unit tests; the frames check it).
- [ ] **Commit:** "The match shows whether the buoy near you notices you".
- [ ] **The controller runs the frames kit:** two-close byte-identical; a scratch `buoy-valley` walk with frames of
  the line orange while walking near the valley buoy and white when standing far from it.

**PR 14.1 ends here.** The owner plays with `-Preset buoy-valley`, then `-Preset ridge-buoy`:
1. "Near the post I read at the top whether the buoy hears me, without opening anything, and the line turns white
   when it stops hearing me."

### Task 3: the own signature on the wire (protocol and cell)

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs`: `Version = 7`; `OwnSignature`; `You` Key 4.
- Modify: `src/Gametest.Rules/Cell.cs`: `Member.Signature`, set in the same place as `Member.Sensors`; `YouOf`
  passes it.
- Modify: the tests that pin version 6 (`LoadFiguresTests` and any other that fails on the bump).
- Test: a MessagePack round-trip of `You` with and without `Signature`; cell tests: a walker on firm ground has
  `Signature` = (Walk, Firm, 25, 30, 12, 0) after a decision; a member just added has (Still, its ground, 20, 0, 0, 0).

**Interfaces:**
- Produces: `OwnSignature` and `You.Signature` (Tasks 4–5 use them).

- [ ] **Failing tests, implement, run the suites and the strict build.** The controller runs the small-form bot check
  once (a protocol change).
- [ ] **Commit:** "The cell server tells a player their own pace, ground and channels".

### Task 4: the panel's words (rules)

**Files:**
- Create: `src/Gametest.Rules/ChannelPanel.cs`: `public static class ChannelPanel { public static IReadOnlyList<string>
  Lines(You you) }`.
- Test: `tests/Gametest.Rules.Tests/ChannelPanelTests.cs`.

**Interfaces:**
- Consumes: `You`, `OwnSignature`, `SensorNotice`, `SensorText.Name`, `Sensing.ReachCm`.
- Produces: `ChannelPanel.Lines` (Task 5 uses it).

- [ ] **Failing tests first:** null signature; a walker on firm ground noticed by the valley buoy on Sound and
  Vibration gives exactly ["Walking on firm ground", "Heat 25 · carries 25 m", "Sound 30 · carries 30 m · gave you
  away to the valley buoy", "Vibration 12 · carries 12 m · gave you away to the valley buoy", "Light 0 · gives
  nothing"]; a standing player noticed by no one ends with "Nothing gave you away"; two buoys on Heat; each pace and
  ground word; unknown bytes; Review Focus 4–5.
- [ ] **Implement, run, Stryker on `ChannelPanel.cs`.**
- [ ] **Commit:** "The channels panel says what each channel gives and which gave you away".

### Task 5: the panel one key away (client)

**Files:**
- Modify: `client/project.godot`: the action `channels` (Global Constraints).
- Modify: `client/Match.cs`: the panel label and its toggle; renewed from `world.You` while shown.
- Modify: `tests/Gametest.Rules.Tests/InputMapTests.cs` (the action, its key and its button) and the action list in
  `TimelineTests`.

- [ ] **Failing input-map test, implement, build the client strictly, run the suites.**
- [ ] **Commit:** "C or Y opens the channels".
- [ ] **The controller runs the frames kit:** two-close byte-identical; a scratch `buoy-valley` walk that presses
  `channels` and takes a frame of the open panel while the valley buoy hears the walker.

**PR 14.2 ends here.** The owner plays with `-Preset buoy-valley`:
1. "I press C (or Y on the gamepad) and see my four channels; walking near the post, the panel says sound gave me
   away; creeping past 15 m from it, it says nothing did."
