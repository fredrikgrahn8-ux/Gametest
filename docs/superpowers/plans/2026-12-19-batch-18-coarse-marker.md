# Batch 18: the coarse marker (B9) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A signature strong enough to reach a player's senses from beyond the 1 km range of batch 6 reaches the
client as a coarse marker: a direction and a rough distance, every two seconds, never the thing itself. The first such
signature is a work site, a working machine on the far side of the ridge. From the plain you hear that something is
working beyond the ridge; over the crest you see a plain box.

**Architecture:**
- **Pure rules in `Gametest.Logic`:** `WorkSite` (the world's strong, fixed sources, like `Buoy.InWorld`) and
  `CoarseMarker` (the bearing rounded to 10°, the distance rounded to 250 m).
- **The cell server** works out, every two seconds, which work sites each member's senses reach (batch 15's
  `Perceiving`, batch 16's conditions, batch 13's sightline) from beyond `Outbox.RangeCm`, and sends a new message
  (protocol version 10).
- **The client** draws each marker as a plain label in the marker's direction, and draws the work sites as plain grey
  boxes in the world (from `WorkSite.InWorld`, as the buoy posts are drawn from `Buoy.InWorld`).

**Tech Stack:** .NET 10, MessagePack, xUnit, Godot 4.7.1 .NET.

**Spec:** `docs/superpowers/specs/2026-12-19-batches-7-20-roadmap.md`, batch 18 (approved 19 December 2026: "A
signature strong enough to reach a client's senses beyond the range of batch 6 is sent as a coarse marker: a direction
and a rough distance, at a low rate. The client shows a plain marker, not the mover." Owner plays: "I see that
something is working beyond the ridge before I can see what."); concept 3.1 (signature), 16.4; `docs/steps.md` B9;
roadmap "What this roadmap does not do": plain boxes only.

## Global Constraints

- **Branch.** PR 18.1 = Tasks 1–3, on `batch18/pr1-coarse`, stacked on `batch17/pr1-traces`. One pull request.
- **`WorkSite`** (`Gametest.Logic`, a sealed record `(int Id, int XCm, int ZCm, ChannelStrengths Strengths)`):
  `WorkSite.Ridge` = id 1 at (145 000, 0), Heat 600, Sound 1000, Vibration 1500, Light 0 (the AI's first figures,
  labelled); `WorkSite.InWorld` = `[Ridge]`. It always works; it does not move.
- **`CoarseMarker`** (`Gametest.Logic`):
  - `BearingCentiDegrees(int dxCm, int dzCm)`: the heading convention of the game (heading h faces (sin h, −cos h)
    on the ground: 0 faces −z, 9000 faces +x), rounded to the nearest 1000 (10°), in (−18000, 18000]; (0, 0) is 0.
  - `RoughDistanceMetres(long distanceCm)`: rounded to the nearest 250 m, half up, at least 250.
  - `EveryTurns = 20` (every two seconds).
- **Who gets a marker:** at each turn with `turn % CoarseMarker.EveryTurns == 0`, for each member and each work site:
  the ground-plane distance d (integer, floored, as elsewhere) is beyond `Outbox.RangeCm` (d > 100 000), and
  `Perceiving.Perceives(site.Strengths, d, clearLine, conditions) != Channels.None`, with `clearLine` from
  `Sightline.Clear` over the cell's ground (clear in a cell without ground) and the cell's conditions (batch 16).
  Within the range, a site gives no marker (the client draws it).
- **The wire, version 10:** `Protocol.Version = 10`. A new server-to-client message `CoarseMarks([Key(0)] uint Turn,
  [Key(1)] CoarseMark[] Marks)` with `CoarseMark([Key(0)] short BearingCentiDegrees, [Key(1)] ushort
  DistanceMetres, [Key(2)] byte Channels)` (the channels noticed, as `Channels` flags). Registered with the codec as
  the other server-to-client messages are, sent unreliably by the cell server host to each member, also when empty, so
  a client clears a marker that went quiet. Bots decode and ignore it.
- **The client:**
  - Each mark is a `Label3D` made in code: text `"something working, about {DistanceMetres} m"`, billboard, fixed
    size, no depth test, orange as the sensor line, placed 100 m from the own player's feet along the bearing and
    10 m up, so it always shows in that direction. The client keeps the marks of the last `CoarseMarks` only.
  - Each work site in `WorkSite.InWorld` is a plain grey box 4 m × 3 m × 4 m, made in code, standing on the drawn
    ground at its place. The ground and the ridge hide it as they hide anything.
- **The preset `ridge-work.json`:** places `(20000, 0)` heading 9000 and `(20000, 500)` heading 9000 (on the plain,
  1250 m west of the site, facing it, the ridge between); clock `"10:00"` fixed; weather clear, not turning; `"workSites": true`. The
  figures that make it work: the line is blocked, so sound is halved to 500, and a person hears at 300 %, so 1500 m;
  vibration is 1050 m and heat nothing. The owner gets one marker, bearing 9000, "about 1250 m". Walking east, it
  counts down; within 1 km it goes, and over the crest (about x = 121 000) the box is in sight.
- **Work sites are on only where a preset asks:** the preset key `"workSites": true` (default false). A preset
  without it has no work site, like batch 16's weather, so every older preset and frame is unchanged (two-close's
  players stand 1450 m from the site behind the ridge, where the sound reaches 1500 m: with sites on they would get a
  marker). `Preset.WorkSites` (bool) is read with the other keys; the cell uses `WorkSite.InWorld` only when it is
  true; `Welcome` gets `[property: Key(8)] bool WorkSites = false` so the client draws the boxes only then.
- **Unchanged:** strict build 0 warnings; coverage ≥ 80 %; Stryker ≥ 80 % on `CoarseMarker.cs`; no locked path; no
  `sentences/` file (the owner adds `coarse.feature`); the two-close frames stay byte-identical.

## Review Focus

1. **The range edge:** a site at exactly 1000 m gives no marker; at 1000.01 m (100 001 cm) it gives one.
2. **The weather and the night change it:** at the preset place (1250 m, blocked) clear day: a marker; rain (sound
   50 %): none; clear night (sound 150 %): a marker; fog (sound 80 %: 1200 m): none.
3. **Bearing rounding:** dx = 1, dz = 0 → 9000; dx = 0, dz = 1 → 18000; dx = 0, dz = −1 → 0; dx = −1, dz = 0 →
   −9000; 5° rounds to 1000 (half up), 4.99° to 0; −175° rounds to 18000, not −18000.
4. **Distance rounding:** 1124 m → 1000; 1125 m → 1250; 0 → 250.
5. **Work sites off:** a cell from a preset without `"workSites"` sends empty `CoarseMarks` at the preset place where
   one with it sends a marker; the `Welcome` says which.

---

### Task 1: work sites and the coarse marker (rules)

**Files:**
- Create: `src/Gametest.Logic/Signature/WorkSite.cs`, `src/Gametest.Logic/Signature/CoarseMarker.cs`
- Test: `tests/Gametest.Logic.Tests/CoarseMarkerTests.cs`, `tests/Gametest.Logic.Tests/WorkSiteTests.cs`

**Interfaces:**
- Produces: `WorkSite`, `WorkSite.Ridge`, `WorkSite.InWorld`, `CoarseMarker.BearingCentiDegrees`,
  `CoarseMarker.RoughDistanceMetres`, `CoarseMarker.EveryTurns`.

- [ ] **Step 1: Write the failing tests:** Review Focus 3 and 4; the ridge site's figures; at the preset place
  (20 000, 0) on `Ground.SmallWorld`: the line to the site is blocked, the distance is 125 000 cm, and
  `Perceiving.Perceives` gives exactly `Channels.Sound` on a clear day; from (121 000, 0) the line is clear.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.** `Math.Atan2` on doubles is fine for the bearing; round once, the exact angle in centi-degrees
  to the nearest 1000 with `MidpointRounding.AwayFromZero`, and map −18000 to 18000. (Corrected 19 December 2026: the
  first wording rounded twice, which is wrong just under a half-step.) No float `==`.
- [ ] **Step 4: Run the Logic tests and Stryker on `CoarseMarker.cs`** (≥ 80 %).
- [ ] **Step 5: Commit** "A work site beyond the ridge, and the coarse marker's rounding".

### Task 2: the cell sends coarse markers (rules and wire)

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (version 10, `CoarseMarks`, `CoarseMark`, union tag, `Welcome.WorkSites`),
  `src/Gametest.Rules/Preset.cs` (`"workSites"`),
  `src/Gametest.Rules/Cell.cs` (`CoarseToSend(uint turn)`), `src/Gametest.CellServer/CellHost.cs` (send, unreliable),
  `src/Gametest.Rules/BotCheck/BotTally.cs` (ignore)
- Test: `CodecTests` (version 10, round trip, 8 marks fit `Outbox.MaxPacketBytes`), a new `CellCoarseTests`

**Interfaces:**
- Consumes: Task 1; `Perceiving.Perceives(…, ChannelPercents)`, `Sightline.Clear`, the cell's conditions and ground.
- Produces: `Cell.CoarseToSend(uint turn)` returning `IReadOnlyList<(int PlayerId, CoarseMarks Message)>` (empty
  list on other turns), like batch 17's `TracesToSend`.

- [ ] **Step 1: Write the failing tests:** Review Focus 1, 2 and 5 in a cell (sites on unless the test is Focus 5) with `Ground.SmallWorld`; a member at the
  preset place gets one mark (bearing 9000, 1250 m, Sound) on turns divisible by 20 and nothing on others; a member at
  (121 000, 0) (240 m, clear) gets an empty `CoarseMarks`.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement** as in Global Constraints.
- [ ] **Step 4: Run all three test projects and the strict build** (client and bots compile).
- [ ] **Step 5: Commit** "Beyond a kilometre, what you can hear comes as a coarse marker".

### Task 3: the marker and the box on the screen, and the preset (client and cluster)

**Files:**
- Create: `client/CoarseView.cs` (labels), `client/WorkSiteView.cs` (boxes), `cluster/presets/ridge-work.json`
- Modify: `client/Match.cs` (hand `CoarseMarks` to the view; add the site view)
- Test: `tests/Gametest.Rules.Tests/RidgeWorkPresetTests.cs` (places, clock, weather, `WorkSites` true; the line from the first place
  to the site is blocked and the distance is 1250 m), and a pure helper for the label's place if kept in
  `Gametest.Rules` (`CoarseLook.Offset(short bearingCentiDegrees)` → the (x, z) metres 100 m along the bearing; tested
  at 0, 9000, 18000, −9000).

- [ ] **Step 1: Write the failing tests.**
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement** the views (made in code, no change to `Match.tscn`; the boxes only when `Welcome.WorkSites`), the hand-over, and the preset.
- [ ] **Step 4: Run all three test projects and the strict build** (with the client).
- [ ] **Step 5: Commit** "A plain marker for what you hear beyond the ridge, and a box for the work site".

The controller then draws the two-close frames (byte-identical) and a scratch frame of `ridge-work`, runs the bot
check (version 10), and writes the pull request.
