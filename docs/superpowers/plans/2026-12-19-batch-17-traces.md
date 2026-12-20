# Batch 17: traces (B8) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A running player leaves footsteps on the ground. They fade over a quarter of an hour, five times faster in
rain, and anyone near them sees them. You can follow a friend's track across the valley ten minutes after they ran it;
in rain it is gone in three.

**Architecture:**
- **Pure rules in `Gametest.Logic`** (`TraceField`): a coarse grid of 10 m squares with a ceiling of traces per
  square, a wear clock that runs one unit a turn (five in rain), and a query for the freshest traces near a point.
- **The cell server lays and keeps them** for its own members and sends each member the traces near it once a
  second, in a new message (protocol version 9).
- **The client draws them** as flat dark footprints on the ground that fade with their freshness.

**Tech Stack:** .NET 10, MessagePack, xUnit, Godot 4.7.1 .NET.

**Spec:** `docs/superpowers/specs/2026-12-19-batches-7-20-roadmap.md`, batch 17 (approved 19 December 2026: "A
strong signature leaves a trace on the ground: a footstep of heat and pressure, with a time. It fades with time and
rain. The server keeps them in a coarse grid with a ceiling per cell. Anyone reads fresh traces; the client shows them
near the player." Owner plays: "I follow a friend's track across the valley ten minutes after they ran it, and rain
takes it."); concept 3.1 ("The signature leaves traces … that fade with time and weather … Anyone can read fresh
traces, and chips and tools read older ones"); `docs/steps.md` B8. It builds on batches 12 (`FootSignature`, `Pace`,
`GroundKind`) and 16 (`Weather`).

## Global Constraints

- **Branch.** PR 17.1 = Tasks 1–3, on `batch17/pr1-traces`, stacked on `batch16/pr1-weather`. One pull request.
- **Who leaves a trace** (the AI's first rule): a member whose pace is `Run`, on any ground but `Water`, lays one
  trace every `TraceField.LayEveryTurns = 5` turns (twice a second), at its place, with its heading. A downed member
  lays none. Others from neighbouring servers (shadows) are laid by their own server.
- **`Trace`** (readonly record struct): `int XCm`, `int ZCm`, `short HeadingCentiDegrees`, `byte Heat`, `byte
  Pressure`, `long LaidAtWear`. Heat and Pressure are the runner's heat and vibration strengths at the moment (clamped
  to 255): the footstep "of heat and pressure" that chips may read later; this batch only stores them.
- **`TraceField`** (`Gametest.Logic`, the AI's first figures, labelled):
  - `SquareCm = 1000`; `CeilingPerSquare = 4`: laying a fifth trace in a square drops that square's oldest.
  - `LifeWear = 9000` (15 minutes of clear turns at 10 a second). `WearPerTurn(Weather)`: Clear 1, Fog 1, Rain 5.
  - `Advance(Weather weather)`: the wear clock (`long Wear`, starting at 0) goes up by `WearPerTurn(weather)`. Called
    once per cell turn.
  - `Lay(int xCm, int zCm, short headingCentiDegrees, byte heat, byte pressure)`: stores a trace laid at the current
    wear.
  - A trace is **fresh** while `Wear − LaidAtWear < LifeWear`. Its `FreshPercent` is `100 × (LifeWear − age) /
    LifeWear`, floored, so 100 when just laid and at least 1 while fresh. A trace that is no longer fresh is never
    returned and is dropped when its square is next touched.
  - `Near(int xCm, int zCm, int rangeCm, int max)`: the fresh traces within `rangeCm` on the ground plane (inclusive),
    freshest first, then nearest, then by x and z, at most `max`. `ReadRangeCm = 3000`; `MaxSent = 48`.
  - `Count`: the number of traces stored (fresh or not yet dropped), for a test and the server's log.
- **The wire, version 9:** `Protocol.Version = 9`. A new server-to-client message `TracesNear([Key(0)] uint Turn,
  [Key(1)] TraceMark[] Marks)` with `TraceMark([Key(0)] int XCm, [Key(1)] int ZCm, [Key(2)] short
  HeadingCentiDegrees, [Key(3)] byte FreshPercent)`, registered with the codec the way the other server-to-client
  messages are. Unreliable: each one replaces the last. Its encoded size with 48 marks must stay within
  `Outbox.MaxPacketBytes` (1000); a test pins it with the widest values.
- **The cell:** keeps one `TraceField`; on each turn advances it with `Cell.Weather` and lays the members' traces
  (when `turn % LayEveryTurns == 0`); every `TracesEveryTurns = 10` turns sends each member a `TracesNear` of
  `Near(member's place, ReadRangeCm, MaxSent)` — also when it is empty, so a client clears marks that faded. Traces
  live in the cell server's memory: a cell server that is replaced starts with none, and traces laid on one side of a
  border are read on that side only (the AI's ruling; the valley is far from the border).
- **The client** draws each mark as a flat, dark, unshaded footprint quad 0.15 m × 0.30 m, turned by its heading,
  2 cm over the ground the client already samples for the feet, its alpha `0.6 × FreshPercent / 100`. It keeps the
  marks of the last `TracesNear` only. A client that never gets one draws none.
- **The presets** `trail-clear.json` and `trail-rain.json`: places `(-110000, 0)` heading −9000 and `(-110000,
  500)` heading −9000 (the valley floor, 100 m east of the valley buoy, facing west); clock `"10:00"` fixed; weather
  clear (not turning) and rain (not turning).
- **Bots:** `Gametest.Bot` decodes and ignores `TracesNear`; the bot check's figures stay within their floors.
- **Unchanged:** strict build 0 warnings; coverage ≥ 80 %; Stryker ≥ 80 % on `TraceField.cs`; no locked path; no
  `sentences/` file (the owner adds `traces.feature`); the two-close frames stay byte-identical (nobody runs).

## Review Focus

1. **The edges of freshness:** a trace aged exactly `LifeWear − 1` is fresh with `FreshPercent` 1; aged `LifeWear` it
   is gone; ten minutes of clear turns (6000) leave it at 33 %; in rain it is gone after 1800 turns (3 minutes).
2. **The ceiling:** five traces in one square keep the four newest; traces in the next square are untouched; a square
   whose traces have all faded is emptied when touched, so memory does not grow with old trails.
3. **The read range is inclusive and round:** a trace at exactly 30 m is returned, at 30.01 m not; a trace 25 m away
   on both axes (35 m) is not.
4. **More than 48 near:** the 48 freshest are sent, and the message stays within 1000 bytes.
5. **A walker, a creeper, a downed runner and a runner in water lay nothing;** a runner who stops stops laying.

---

### Task 1: the trace field (rules)

**Files:**
- Create: `src/Gametest.Logic/Signature/Trace.cs` (`Trace`), `src/Gametest.Logic/Signature/TraceField.cs`
- Test: `tests/Gametest.Logic.Tests/TraceFieldTests.cs`

**Interfaces:**
- Produces: `Trace`, `TraceField` with the constants, `Wear`, `Advance`, `Lay`, `Near` (returns
  `IReadOnlyList<(Trace Trace, int FreshPercent)>`), `Count`, as in Global Constraints.

- [ ] **Step 1: Write the failing tests:** Review Focus 1–4 at the rule level (for 4, 60 traces near, 48 returned,
  freshest first); `WearPerTurn` for the three weathers; ordering ties (same freshness: nearest first; same distance:
  lower x, then lower z); `Lay` on square edges (x = 999 and 1000 are different squares; negative coordinates floor,
  so −1 and 0 are different squares).
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.** A dictionary from square to a small list; `Near` visits only the squares the range
  touches. No `System.Random`.
- [ ] **Step 4: Run the Logic tests and Stryker on `TraceField.cs`** (≥ 80 %, temporary config, never committed).
- [ ] **Step 5: Commit** "A coarse field of footsteps that wear away, faster in rain".

### Task 2: the cell lays traces and sends the near ones (rules and wire)

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (version 9, `TracesNear`, `TraceMark`), the codec's message
  registration, `src/Gametest.Rules/Cell.cs` (and the sending code, if per-member messages go through it),
  `src/Gametest.Bot` (ignore `TracesNear`)
- Test: `CodecTests`, a new `CellTraceTests`

**Interfaces:**
- Consumes: Task 1's `TraceField`; `Cell.Weather` (batch 16); a member's pace and ground (batch 14's
  `Member.Signature`), its place and heading.
- Produces: `TracesNear` and `TraceMark` on the wire; `Cell.Traces` (the field, read-only, for tests and the log).
  Task 3's client reads `TracesNear`.

- [ ] **Step 1: Write the failing tests**
  - `CodecTests`: version 9; `TracesNear` round-trips; with 48 marks of the widest values (x and z at
    ±`CoarseMap.HalfSizeCm`, heading −18000, fresh 100) it encodes within `Outbox.MaxPacketBytes`.
  - `CellTraceTests`: Review Focus 5; a runner on firm ground for 2 s lays 4 traces (turns 5, 10, 15, 20 of the
    member's run); a second member 20 m behind gets a `TracesNear` holding them on the next tenth turn, and one 40 m
    away gets an empty one; after 9000 clear turns the marks are gone; in rain after 1800.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement** as in Global Constraints.
- [ ] **Step 4: Run all three test projects and the strict build** (the client and the bots compile).
- [ ] **Step 5: Commit** "A running player leaves footsteps, and everyone near sees them".

### Task 3: the footsteps on the screen, and the two presets (client and cluster)

**Files:**
- Create: `client/TraceView.cs` (draws the marks), `cluster/presets/trail-clear.json`,
  `cluster/presets/trail-rain.json`
- Modify: `client/Match.cs` (hand `TracesNear` to the view)
- Test: `tests/Gametest.Rules.Tests/TrailPresetTests.cs`, and a small rule for the alpha if it is kept outside the
  client (`TraceLook.Alpha(byte freshPercent)` in `Gametest.Rules`, tested at 0, 1, 50, 100 and above 100)

**Interfaces:**
- Consumes: Task 2's `TracesNear`, `TraceMark`.

- [ ] **Step 1: Write the failing tests:** both presets load with their places, clock and weather; the valley floor
  along the run west from (−110 000, 0) to (−130 000, 0) is not water (`Ground.KindAt`); `TraceLook.Alpha`.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement** the view (a pool of `MeshInstance3D` quads made in code, reused between messages; no
  change to `Match.tscn`), the hand-over in `Match`, and the presets. Never compare floats.
- [ ] **Step 4: Run all three test projects and the strict build** (with the client).
- [ ] **Step 5: Commit** "Footsteps on the ground, and two trails to follow".

The controller then draws the two-close frames (byte-identical) and a scratch frame of a fresh trail, runs the bot
check (version 9), and writes the pull request.
