# Batch 1, pull request 2: the pilot, signature on foot — implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** a player sees one line at the top of the screen: whether the other player notices them ("does not notice
you", "hears you", "sees you"). The line follows from how they move (still, walking, running with Shift) and the
distance. The cell server decides it.

**Architecture:**
- **Logic project.** `src/Gametest.Logic` gains how fast a player moves, read from speed, and how the other player
  perceives them. The signature table is already there.
- **Cell server.** The cell (`src/Gametest.Rules/Cell.cs`) keeps each member's speed from its last two states.
  For every receiver of a `WorldState`, it computes how each other perceives the receiver, and sends that with
  the other: a new key, 2, on `Other`.
- **Client.** The client shows that line. It gains a `run` action on Shift (8 m/s). A new preset, `two-apart`,
  puts the players 60 m apart.

**Tech Stack:** .NET 10, MessagePack, Godot 4.7.1 .NET, xunit.

**Spec:** `docs/superpowers/specs/2026-12-18-batch-1-roadmap.md`, pull request 2. Also the owner's
`sentences/signature-on-foot.feature` on `main`, which is binding word for word.

## Global Constraints

- **The texts on screen are exact.** The line reads `Player <n> does not notice you`, `Player <n> hears you` or
  `Player <n> sees you`. `<n>` is the other player's preset place number, 1-based, so in a test match the other
  window is Player 1 or Player 2.
- **Ranges** (already in `Signature`): still 10 m, walking 25 m, running 80 m. Seen at 10 m or closer.
- **Speeds:**
  - Walking is today's 5 m/s.
  - Running is 8 m/s, while the new input action `run` (Shift) is held.
- **Classification from speed** (cm per second, over the last turn):
  - under 50 is `Still`;
  - 50 to 650 is `Walking`;
  - over 650 is `Running`.
- **The rules go in `src/Gametest.Logic`.** It has no reference to `Gametest.Rules`. `Gametest.Rules` and the cell
  server reference `Gametest.Logic`.
- **Preset `two-apart`:** places at (-3000, 0) heading 9000, and (3000, 0) heading -9000. No border, and the same
  shape as `two-close` without the timeline, so one cell server holds both.
- **Locked paths are untouched:** `.github/`, `sentences/`, `thresholds/`, `baselines/`.
- Strict build. SonarCloud's new-code coverage must reach 80 %. `client/` and `tools/` are excluded from coverage,
  so everything in `src/` that is new needs tests.
- The bot check must stay green. Bots move at walking speed and read `WorldState`, so a new key must not break
  their decoding.
- Commit messages are in English and end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

- **A player who has just joined has one state and no speed.** They count as `Still`, never as `Running`.
- **A hand-over or a teleport.** A jump of tens of metres in one turn (for example the first state after joining,
  or a hand-over) must not read as running. A speed over 2000 cm/s counts as `Still` for that turn.
- **Shadows across a border.** A receiver must get a perception for a shadow (a player on the neighbouring cell
  server), computed from the receiver's own movement and the distance. A player near the border must not lose the
  line.
- **The line goes after one second** without the other in the `WorldState`, for example when they leave. It must
  not stay stale.
- **The pilot measures pushes and minutes.** Keep the work in this plan's four tasks.

---

### Task 1: Movement from speed, in the logic project

**Files:**
- Modify: `src/Gametest.Logic/Signature.cs`
- Test: `tests/Gametest.Logic.Tests/SignatureTests.cs`

**Interfaces (produces):**
- `public static Movement Signature.MovementFromSpeed(int cmPerSecond)`:
  - under 50: `Still`;
  - 50 to 650: `Walking`;
  - 651 to 2000: `Running`;
  - over 2000 (a jump): `Still`;
  - a negative speed throws.
- `public const int MaxPlausibleSpeedCmPerSecond = 2000`.

- [ ] Write the tests: 0, 49, 50, 650, 651, 2000, 2001 and -1. Run them and see them fail. Implement. Run them and
  see them pass. Commit.

### Task 2: The cell sends how each other perceives the receiver

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs`. `Other` gains
  `[property: Key(2)] byte NoticesYou` (the `Perception` as a byte, 0 = NotNoticed) and
  `[property: Key(3)] byte Place` (the other's preset place number, 1-based; 0 when unknown).
- Modify: `src/Gametest.Rules/Cell.cs` (speed per member from its last two states and their turns, used in `Tick`)
- Modify: `src/Gametest.CellServer/CellHost.cs` (line ~581, where it builds `Other`s, if needed)
- Modify: `src/Gametest.Rules/Gametest.Rules.csproj` (reference `Gametest.Logic`)
- Test: `tests/Gametest.Rules.Tests/CellTests.cs` (or the existing cell test file) and `Protocol/CodecTests.cs`

**Interfaces:**
- Consumes `Signature.MovementFromSpeed`, `Signature.Perceive(Movement, int distanceCm)` and `Perception`.
- The cell must know each member's place number. Find where the join reply's place reaches the cell server and
  carry its index (1-based) to the cell, the shadows and the hand-over included. If that needs a new field on an
  internal message, add it with a new key.
- `WorldState` to receiver R holds, for each other O, `NoticesYou = Perceive(movement of R, distance R–O)`. The
  same rule applies to shadows.

- [ ] Write the failing tests:
  - Two members 60 m apart, R still: `NotNoticed`.
  - R moving 80 cm per turn at 10 turns a second (8 m/s): `Heard`.
  - R and O 9 m apart: `Seen`.
  - A shadow O at 60 m and a running R: `Heard`.
  - A first state, or a jump over 2000 cm/s: `Still`.
  - `Place` carried: 1 and 2.
  - A codec round trip of `Other` with keys 2 and 3.
- [ ] Implement. Run `dotnet build -warnaserror` and `dotnet test`: all green. Commit.

### Task 3: The client: the line, Shift, and the preset

**Files:**
- Modify: `client/project.godot` (the input action `run`, physical Shift)
- Modify: `client/Match.cs`:
  - the speed is 8 when `run` is held, otherwise 5;
  - the label at the top of the HUD, with the text from the newest `WorldState`;
  - the label is hidden when no other has been seen for 1 s.
- Modify: `src/Gametest.Rules/Roster.cs`, if the client reads others through it: carry `NoticesYou` and `Place`
  (tested).
- Create: `cluster/presets/two-apart.json`
- Test: `tests/Gametest.Rules.Tests/PresetTests.cs` (`two-apart` parses: 2 places, 6000 cm apart)

- [ ] **Text.** A pure helper turns the perception and place into the exact text. Put it in `Gametest.Rules`, so
  that it is tested: `public static string PerceptionLine(byte noticesYou, byte place)` returns
  `Player 2 hears you`, and so on, and an empty string for place 0.
- [ ] Build the client with the build command CI's `client` job uses, as far as it runs locally.
- [ ] **A live check on an isolated network.** Read `tools/cluster.sh` and `tools/draw-frames.sh` for how a
  cluster is started, and how runs before this one were isolated on a bridge network (172.31.8x.0/24, for example
  with `scratchpad/full7/iso.py`).
  - Start the cluster with the `two-apart` preset and two headless clients, and read the server's or the clients'
    logs to see that the perception changes. If the client cannot be driven headless with Shift held, say so and
    rely on the tests. The owner plays this.
  - Stop only what you started.
- [ ] Run the strict build and the tests. Commit.

### Task 4: The pull request

- [ ] Push `batch1/pr2-signature`, based on `batch1/pr1-stryker`, and open a pull request into `batch1/pr1-stryker`.
- [ ] Body:
  - **"What the owner plays, and answers"**: the three scenarios of `sentences/signature-on-foot.feature`, numbered
    1 to 3, each with Given, When and Then. No placeholders on those lines. Then the reply form, with one
    `holds / does not hold` line per sentence.
  - **How to play:** `play <number>`, where the cluster starts by itself with preset `two-apart`. If `play` cannot
    choose the preset, say how. Read `tools/remote-cluster.sh` and `tools/cluster.sh`: a preset is the cluster
    command's third word. If `play.ps1` has no way to pass it, add a `-Preset` parameter to `play.ps1`. It is not
    locked.
  - **The pilot's figures so far:** pushes, CI minutes and Stryker's time.
  - Rulings and deferred items.
- [ ] Watch CI. At most 12 pushes.
