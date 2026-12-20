# Batch 8: the match on real ground, and the server checks the walker (A5) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The test match is played on the small world's ground, drawn by Terrain3D at 2.3 m. The cell server checks
every step a client claims against `Ground`, with no physics engine, and puts a cheater back.

**Architecture:**
- **Rule library (`Gametest.Logic`):** a pure, deterministic `StepCheck` over `Ground`.
- **Cell server:** keeps each player's last good state and refuses a bad step with a reliable `PutBack`.
- **Client:**
  - the drawing of the ground moves out of `WalkGround` into a shared `GroundView`, which `Match` uses;
  - `Match` glides back on `PutBack`;
  - test-only flags make a client cheat.
- **Bots:** they take `PutBack`, and one cheating bot proves it in the bot check.

**Tech Stack:** .NET 10, Godot 4.7.1 .NET, Terrain3D 1.1.0 (by reflection, as in `WalkGround`), MessagePack, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-19-batches-7-20-roadmap.md`, batch 8 (approved 19 December 2026). Also concept
16.6 and `docs/steps.md` step A5.

## Global Constraints

- **The server runs no physics engine** (concept 16.6). It checks a step deterministically:
  - top speed;
  - the line between start and end, sampled about every 100 cm, with `Ground.Passable` at every sample and at the
    end;
  - an empty list of obstacle volumes for now.
- **Constants live in `Gametest.Logic`:**
  - `StepCheck.TopSpeedCmPerSecond = 800`, the client's run speed of 8 m/s in `client/Match.cs`;
  - `StepCheck.SpeedMarginPercent = 25`;
  - `StepCheck.SampleEveryCm = 100`.
- **State stays 2D:** whole centimetres, x and z, plus heading. There is no height in `State`: client and server
  both take the height from `Ground`. So the roadmap's height check is met by construction, and no field is added.
  A ruling in the ledger records this.
- **`PutBack(uint Turn, State State)`** is union tag 13 on `IMessage`. It is sent reliably. `Protocol.Version`
  goes from 3 to 4.
- **Breaches:** a refused step is never applied. The server logs
  `step refused: player <id>, <reason>, <n> in the last 10 s` when a player reaches 3 refusals within 100 turns,
  and then at most once per 100 turns per player.
- **The drawn ground uses spacing 230 cm.** The owner chose 2.3 m in #53.
- **Build and analyzers:** the strict build gives 0 warnings. CA1707 means no underscores in test names. Sonar:
  no float `==`, no `System.Random`. Coverage of new code must be at least 80 % (`client/**` and `tools/**` are
  excluded).
- **No locked path is touched:** `.github/`, `baselines/`, `thresholds/`, `sentences/` and the rest of README's
  list. The scene frames will change. The owner approves them with *approve*; the AI never writes `baselines/`.
- **Live runs only on the AI's own Docker bridge networks**, with their own compose project names, never host
  networking. None while the owner plays.
- **Commits** end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Never `git add -A`. The untracked
  `client/*.cs.uid` files are left alone.

## Review Focus

- **A player who joins, or comes in by hand-over, has no last good state yet.** Their first step is checked from
  the place or the handed-over state, and never refused for lack of one.
- **A step over many client turns** (a lost packet, a hitch) is not refused for speed. Speed is distance over
  elapsed client turns. Turns of 0, or turns going backwards, are refused as "stale", not divided by.
- **A step that ends passable but crosses a cliff or water on the way** is refused. That is what the line
  sampling is for.
- **A put-back client sends its next steps from the put-back state.** A client that keeps sending from its own
  wrong place is refused every time, and the log line limits itself.
- **Every preset's places are passable.** Otherwise a player would be stuck from the first step.

---

### Task 1: `StepCheck` in the rule library

**Files:**
- Create: `src/Gametest.Logic/Ground/StepCheck.cs`
- Create: `src/Gametest.Logic/Ground/Obstacle.cs`
- Test: `tests/Gametest.Logic.Tests/StepCheckTests.cs`

**Interfaces:**
- Produces:
  - `public enum StepVerdict { Taken, TooFast, Impassable, Blocked, Stale }`
  - `public readonly record struct Obstacle(int MinXCm, int MinZCm, int MaxXCm, int MaxZCm)`: an axis-aligned box
    on the ground plane. A capsule is added the day something needs one.
  - `public static class StepCheck` with:
    - the constants above;
    - `public static StepVerdict Check(Ground ground, int fromXCm, int fromZCm, int toXCm, int toZCm, uint elapsedClientTurns, int clientTurnsPerSecond, IReadOnlyList<Obstacle> obstacles)`

The order of the checks:
1. `elapsedClientTurns == 0` gives `Stale`.
2. The speed over the margin gives `TooFast`.
3. A sample that fails `Passable` gives `Impassable`.
4. A sample inside an obstacle gives `Blocked`.

The samples are `ceil(distance / SampleEveryCm)` evenly spaced points, in integer arithmetic, including the end
point. The start point is not sampled.

- [ ] **Step 1: Write the failing tests**, with these names and assertions:
  - `AStepAtRunSpeedOnTheValleyFloorIsTaken`: 80 cm in one client turn at 10 turns a second gives `Taken`. Pick the
    points with `Ground.SmallWorld.Passable` in the test's setup, and assert that they are passable.
  - `AStepJustInsideTheMarginIsTaken` (1000 cm/s) and `AStepJustOverTheMarginIsTooFast` (1001 cm/s).
  - `AStepOverManyTurnsIsJudgedByItsAverageSpeed`: 400 cm over 5 turns gives `Taken`.
  - `ZeroElapsedTurnsIsStale`.
  - `AStepThatCrossesImpassableGroundIsRefusedEvenIfItEndsPassable`: find, by scanning `Ground.SmallWorld` in the
    test, a passable–impassable–passable line within 300 cm. Assert that it exists, then assert `Impassable`.
  - `AStepThatEndsOnImpassableGroundIsRefused`.
  - `AStepIntoABoxIsBlocked` and `AStepPastABoxIsTaken`.
  - `StandingStillIsTaken`: same point, one turn.
- [ ] **Step 2:** Run `dotnet test tests/Gametest.Logic.Tests --filter StepCheck`. Expected: they fail to compile.
- [ ] **Step 3:** Implement. The check must work over any `Ground`. Ground's own tests show how to build one with a
  flat or steep map if a fixture needs it.
- [ ] **Step 4:** Run the tests again. Expected: they pass. Then run Stryker: `tools/mutation.sh` scoped to the file,
  as in earlier batches. Target at least 80 % for `StepCheck.cs`.
- [ ] **Step 5:** Commit: "The rule library checks a step against the ground: speed, the line, and volumes".

### Task 2: the cell server refuses a bad step with `PutBack`

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (`PutBack`, union tag 13), `Protocol.Version` = 4.
- Modify: `src/Gametest.CellServer/CellHost.cs` (where `IncomingKind.State` and `PlayerState` are handled,
  around lines 520–570).
- Modify: `src/Gametest.Rules/Cell.cs` if the last good state belongs on `Member`.
- Modify: `src/Gametest.Rules/Sending/Outbox.cs` only if a reliable `PutBack` must pass through its byte ceiling.
  It must count within the 3000 B a turn, like the other reliables.
- Test: `tests/Gametest.Rules.Tests/` (the protocol round trip; the version test becomes `ProtocolVersionIsFour`)
  and the CellHost tests, wherever `PlayerState` handling is tested today.

**Interfaces:**
- Consumes: `StepCheck.Check` from Task 1, and `Ground.SmallWorld`.
- Produces: `public sealed record PutBack([property: Key(0)] uint Turn, [property: Key(1)] State State) : IMessage`.

Behaviour:
- A `PlayerState` from a member is checked from that member's last good state and last good client turn.
- **Taken:** it becomes the member's state, exactly as today.
- **Refused:** the state is not applied. The member gets `PutBack(turn, lastGood)` reliably, at most once per
  2 server turns, so a flood of bad steps does not become a flood of put-backs. The refusal is counted for the log
  rule in Global Constraints.
- **The first state after a join or hand-over** is checked from the join place or the handed-over state.

- [ ] **Step 1:** Write the failing tests:
  - `ATooFastStepIsNotAppliedAndThePlayerIsPutBack`
  - `AStepAcrossTheCliffIsNotApplied`
  - `PutBackIsSentAtMostEveryOtherTurn`
  - `TheFirstStepAfterAHandOverIsCheckedFromTheHandedOverState`
  - `TheLogLineComesAtTheThirdRefusalWithinAHundredTurnsAndThenAtMostOnceAHundredTurns`
  - `PutBackRoundTrips`
  - `ProtocolVersionIsFour`
- [ ] **Step 2:** Run the tests. Expected: they fail.
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Run the tests and the strict build. Expected: they pass, with 0 warnings.
- [ ] **Step 5:** Commit: "The cell server refuses a step the ground does not allow and puts the player back".

### Task 3: the bots take `PutBack`; every preset place is passable

**Files:**
- Modify: `src/Gametest.Bot/` (the bot's receive loop and its walk). On `PutBack`, the bot's position becomes the
  put-back state, and it walks on from there.
- Modify: `src/Gametest.Rules/BotCheck/BotTally.cs` to count put-backs per bot.
- Modify: `cluster/presets/*.json` only if a place is not passable. Move it the least distance to a passable
  point, and say so in the report.
- Test: `tests/Gametest.Rules.Tests/PresetPlacesTests.cs` (new): `EveryPresetPlaceIsPassable` reads every file in
  `cluster/presets/`. Also add bot tests for taking `PutBack`.

- [ ] Steps: test first, then implement, run the tests, commit "Bots take a put-back, and every preset place stands
  on passable ground".
- [ ] **Live run (isolated):** the full bot check on the AI's own bridge network, with a scratchpad copy of the
  compose files and a project name of its own. It must be green, with nowhere 0 and twice 0. Report the bots'
  put-back count. An honest walker should get about 0. If the bots' routes cross impassable ground, find the cause
  and route the bots around it. Do not loosen the check.

### Task 4: `GroundView`, and the test match on the ground

**Files:**
- Create: `client/GroundView.cs`. This is the bake and the Terrain3D set-up moved out of `client/WalkGround.cs`:
  - the reflection calls into Terrain3D;
  - the import offset fix of #53, including the quarter-step placement and `drawShift`;
  - the earth material;
  - the collision.
- Modify: `client/WalkGround.cs` to use `GroundView`. Its behaviour stays the same, and `walk-ground: …` lines
  still print the same.
- Modify: `client/Match.cs` and `client/Match.tscn`:
  - the flat floor is replaced by `GroundView` at spacing 230;
  - the local capsule stands on the ground with Godot's physics, as in `WalkGround`, held until the ground is
    under it;
  - other players are drawn at `Ground.SmallWorld.HeightCm` at their interpolated x and z (the server's numbers;
    concept 16.6);
  - the camera follows as today.
- Modify: `client/Match.cs`, on `PutBack`: the local body glides to the put-back state over 150 ms, and its next
  `PlayerState` is sent from there.

Verify on the GPU, in the AI's Weston headless set-up, as in batch 5:
- the test match starts;
- both players stand on the ground;
- no `walk-ground` regression: the `drawn vs ground … 0.000 m` line at 230.

Then draw the scene frames for `two-close` with a scratchpad copy of `draw-frames.sh` on the AI's own bridge network.
They will differ from `baselines/`, and that is expected. Look at all three checkpoints: the players must stand on
ground, not float or sink. Save them in the scratchpad for the PR body.

- [ ] Commit: "The test match is played on the small world's ground, drawn at 2.3 m".

### Task 5: cheating clients, and `play -Cheat`

**Files:**
- Modify: `client/Match.cs`, with two test-only flags:
  - `--cheat-speed`: the client moves at 3 times run speed and sends it;
  - `--cheat-climb`: the client sends a step straight up the nearest impassable slope it faces.
- Modify: `tools/play.ps1`, with a new switch `-Cheat` that gives the second window `--cheat-speed`. Read
  `src/Gametest.Rules/SecondWindow.cs` for how the second window gets its arguments. Add the matching Pester or
  script test if `play.ps1` has tests, as `tools/` tests do today.
- Modify: `src/Gametest.Bot`, with `--cheat` for one bot that claims 3 times run speed.
- Modify: `tools/bot-check.sh` and the bot check's verdict, so that with one cheating bot:
  - the verdict is red if the cheater was never put back;
  - the verdict is red if an honest bot was put back more than a small number of times. Pick the number from the
    live runs of Task 3 and say why.
  
  Do not change `ci.yml`. The bot check job runs the script as it is.

- [ ] Steps: test first, then implement, then the live bot check (isolated) green with the cheater put back.
  Commit: "A cheating client and a cheating bot are put back every time".

---

**The pull requests** stack from `main`:
- **8.1** = Task 4. It is the scene frames change, the one that needs *approve*.
- **8.2** = Tasks 1–3.
- **8.3** = Task 5.

Build them in the order Task 1, 2, 3, 4, 5. The branches are cut at the end:
- 8.1 is `batch8/pr1-ground-match`;
- 8.2 is `batch8/pr2-step-check`;
- 8.3 is `batch8/pr3-cheat`.

If Task 4 depends on `PutBack` from Task 2, 8.1 carries Tasks 1–4 together and 8.2 is dropped. The controller rules
on this in the ledger.

**The owner plays:**
1. I cannot run up the cliff west of the ridge.
2. With `play <pull request> -Cheat`, the second window jumps back each time it claims too much.
