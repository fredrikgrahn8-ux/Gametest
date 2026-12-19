# Batch 12: the four channels of a person on foot, and the test buoy (B1, B2) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A person on foot gives off heat, sound, vibration and light. How strong each is depends on how fast they
move (still, creep, walk, run), what they carry, and the ground under their feet. A test buoy stands on the valley
floor. It listens for sound and feels vibration, and the server decides every half second whether it notices each
player. The owner finds the distance at which the buoy stops hearing them, and it is farther when they run.

**Architecture:**
- **The rules live in the game-rule library `Gametest.Logic`**, beside `Signature`:
  - a `Pace`, worked out from the measured speed;
  - a `GroundKind`, worked out from the ground at a point;
  - a `FootSignature` table, which gives the four channel strengths;
  - a `Sensor` with its senses and a pure `Sensing.Notices`.
- **The pilot's `Signature` and `NoticesYou` stay as they are.** Batch 14 replaces them with the channels. Until then,
  both run side by side.
- **The buoy is a fixed thing of the world, the same on every cell server.** Each cell server judges it against its
  own players. No cell server owns it, so a hand-over needs nothing new.
- **The receiver learns the verdict in `You`, which goes out every turn.**
- **The client draws the buoy as a plain post** (rule 4). Its top lights while the buoy notices the own player.

**Tech Stack:** .NET 10, MessagePack, Godot 4.7.1 .NET, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-19-batches-7-20-roadmap.md`, batch 12 (approved 19 December 2026). Also
concept 3.1 ("Everything that moves or works has a signature: heat, sound, vibration, radio, light and identity"),
`docs/steps.md` B1 ("creeping, walking and running give three different answers from the same sensor") and B2.

## Global Constraints

- **Branches.**
  - PR 12.1 = Tasks 1–2, on branch `batch12/pr1-channels`, from the head of batch 11's last branch.
  - PR 12.2 = Tasks 3–5, on branch `batch12/pr2-buoy`, stacked on 12.1.
- **Version.** `Protocol.Version` goes up by one from whatever batch 11 left: 5 → 6. Old fields keep their keys.
- **The paces, from the measured speed in cm/s.** The thresholds in the first two lines are exact:

  | Pace | Speed in cm/s |
  |---|---|
  | `Still` | under 50, or over `Signature.MaxPlausibleSpeedCmPerSecond` (a jump) |
  | `Creep` | 50 to 250 |
  | `Walk` | 251 to 650 |
  | `Run` | 651 to 2000 |

  `Pace.FromSpeed` refuses a negative speed, as `Signature.MovementFromSpeed` does.
- **The ground kinds, from `Ground` at a point** (applied in this order, the first match wins):
  1. `Water`: height under 50 cm (wading at the fjord's shore).
  2. `Rock`: the rise over `Ground.SlopeRunCm` is over 40 cm in x or in z, or the height is over 16 000 cm.
  3. `Soft`: the height is under 6 000 cm (the valley's lowland).
  4. `Firm`: everything else.
- **The AI's first figures. They are labelled as such in code, in the PR body and in the report. The owner tunes them
  by playing.**
  - **Base strengths by pace**, as heat / sound / vibration / light:

    | Pace | Heat | Sound | Vibration | Light |
    |---|---|---|---|---|
    | `Still` | 20 | 0 | 0 | 0 |
    | `Creep` | 22 | 8 | 3 | 0 |
    | `Walk` | 25 | 30 | 12 | 0 |
    | `Run` | 35 | 90 | 40 | 0 |

  - **Ground, as percent applied to sound and vibration:**

    | Ground | Sound | Vibration |
    |---|---|---|
    | `Soft` | 80 % | 60 % |
    | `Firm` | 100 % | 100 % |
    | `Rock` | 120 % | 130 % |
    | `Water` | 150 % | 50 % |

    Heat and light do not change with the ground.
  - **Load:**
    - Sound and vibration are multiplied by `(100 + 2 × loadKg) / 100`.
    - `loadKg` is 0 until batch 20; a negative load is refused.
  - **Rounding:** integer, half away from zero, applied once at the end.
  - **Light is 0 for a person on foot without a lamp.** It is in the table so batch 16 and a lamp have a place.
- **Reach.**
  - A sense of acuity `a` percent notices a channel of strength `s` out to `s × a` cm, on the ground plane: 1 m per
    point at acuity 100.
  - A strength of 0 is never noticed, not even at distance 0.
- **The test buoy.**
  - It is `Sensor` id 1, at x = −120 000 cm, z = 0: the valley floor.
  - Its senses: `Sound` at acuity 100 and `Vibration` at acuity 150. These are the AI's first figures.
  - With the table, on the valley floor (`Soft`), it hears:
    - a walker out to 24 m;
    - a runner out to 72 m;
    - a creeper out to 6.4 m, rounded to 6 m.
  - It feels the vibration:
    - of a walker out to 10.5 m, rounded to 11 m;
    - of a runner out to 36 m.
  - It decides every `Buoy.DecideEveryTurns = 5` server turns (twice a second) and keeps the verdict in between.
- **On the wire:**
  - `You` gets `[Key(3)] SensorNotice[]? Sensors = null`.
  - `SensorNotice` is `[MessagePackObject] readonly record struct SensorNotice([Key(0)] byte SensorId, [Key(1)] byte Channels)`.
  - `Channels` is a bit set: 1 heat, 2 sound, 4 vibration, 8 light. 0 means not noticed.
  - It lists every sensor in the world, noticed or not, so the client can tell "not noticed" from "no news".
- **Creep on the client.**
  - The `creep` action: left Ctrl on the keyboard, and the pad's B button (joypad button 1).
  - If button 1 is already bound, use the right shoulder (button 10) and record it in the ledger.
  - Creep speed is 1.5 m/s. Creep beats run when both are held.
  - The bots do not creep.
- **Locked paths** (README) are not touched. No `sentences/` file is written. The PR body gives the sentence for the
  owner to put on main.
- **Strict build, coverage and Stryker as in the earlier batches:**
  - `-warnaserror` with the analyzers;
  - no float `==` and no `System.Random`;
  - test names without underscores;
  - new-code coverage ≥ 80 %, and `client/**` is excluded.

## Review Focus

1. **A player standing exactly at a pace boundary (250 / 251, 650 / 651 cm/s)** gets the pace the table says. Test
   each edge.
2. **A player who teleports (a put-back or a hand-over) must not count as a runner.** `Pace.FromSpeed` gives `Still`
   over 2000 cm/s, and the cell uses the same measured speed as `HowMoves`. Add a cell test in which a put-back turn
   does not light the buoy at 70 m.
3. **A player on another cell server's side of the border.** Every cell server judges the buoy for its own members
   only, and each member is a member of exactly one cell. Add a cell test with two cells: a member of the other cell
   is in neither cell's `Sensors` for the first cell's receiver.
4. **A client that joins between two verdicts** gets `Sensors` with the buoy not noticed, never null, from its first
   `You`.
5. **A downed player makes no sound.** A downed member's pace is `Still`, as `HowMoves` treats it.

---

### Task 1: the four channels of a person on foot (rules)

**Files:**
- Create: `src/Gametest.Logic/Signature/Pace.cs`.
  - `public enum Pace { Still, Creep, Walk, Run }`.
  - `public static class Paces { public static Pace FromSpeed(int cmPerSecond) }`.
- Create: `src/Gametest.Logic/Ground/GroundKind.cs`.
  - `public enum GroundKind { Firm, Soft, Rock, Water }`.
  - `Ground` gets `public GroundKind KindAt(int xCm, int zCm)`.
- Create: `src/Gametest.Logic/Signature/Channels.cs`.
  - `public enum Channel { Heat = 1, Sound = 2, Vibration = 4, Light = 8 }` with `[Flags]`. Use one flags enum, named
    `Channels`, for both a single channel and a set. Its zero is `None`.
  - `public readonly record struct ChannelStrengths(int Heat, int Sound, int Vibration, int Light)` with
    `int Of(Channels single)`.
- Create: `src/Gametest.Logic/Signature/FootSignature.cs`.
  - `public static class FootSignature { public static ChannelStrengths Of(Pace pace, GroundKind ground, int loadKg) }`.
  - The figures sit in private tables at the top of the file, under the comment "The AI's first figures (batch 12,
    19 December 2026); the owner tunes them by playing."
- Test: `tests/Gametest.Logic.Tests/` — `PaceTests`, `GroundKindTests`, `FootSignatureTests`.
- [ ] **Failing tests first:**
  - `PaceTests`, each edge: 49 → Still, 50 → Creep, 250 → Creep, 251 → Walk, 650 → Walk, 651 → Run, 2000 → Run,
    2001 → Still; a negative speed throws `ArgumentOutOfRangeException`.
  - `GroundKindTests`, each at a place where `CoarseMap`'s comments say what is there:
    - the valley floor (−120 000, 0) is `Soft`;
    - the plain at the border (0, 0) is `Firm`;
    - the ridge crest (120 000, 0) is `Rock`;
    - a point in the fjord's arm (−200 000, −200 000) is `Water`.
    - **Check each place's actual height in the test's arrange step.** If a place does not give its kind, the test
      moves to a nearby place that does, and says why in a comment. The thresholds do not move.
  - `FootSignatureTests`:
    - the table's 16 base values on `Firm`, with load 0;
    - on `Soft`, the walk's sound is 24 and its vibration 7 (7.2 → 7);
    - on `Rock`, the run's sound is 108 and its vibration 52;
    - on `Water`, the walk's sound is 45 and its vibration 6;
    - load 10 on `Firm`: the walk's sound is 36 and its vibration 14 (14.4 → 14);
    - heat and light never change with the ground or the load;
    - a negative load throws;
    - monotone: for every ground, sound and vibration go Still ≤ Creep < Walk < Run.
- [ ] **Implement.** Rounding: `Math.Round(x, MidpointRounding.AwayFromZero)` on a `long` product divided once.
- [ ] **Run** the Logic tests and the strict build. Run Stryker on the three new files with a temporary config. The
  mutation score must be ≥ 80 %.
- [ ] **Commit:** "A person on foot gives off heat, sound, vibration and light, by pace, ground and load".

### Task 2: creeping (client)

**Files:**
- Modify: `client/project.godot`: the `creep` action (Global Constraints).
- Modify: `client/Match.cs`:
  - `CreepSpeed = 1.5f`;
  - the speed choice is creep, else run, else walk.
- Modify: the input map test (`InputMapTests`) to pin the new action and its two events.
- [ ] **Failing test first:** `InputMapTests` asks for `creep` with the key and the pad button.
- [ ] **Implement.**
  - The body's gait plays the walk clip, slowed, from the shown speed (Task 3 of batch 10 does that already). Nothing
    in the body changes.
  - Run the GPU frames kit once. The frames must stay byte-identical, because the timeline never creeps.
- [ ] **Commit:** "Ctrl, or the pad's B button, makes the player creep at 1.5 m/s".

**PR 12.1 ends here.** The owner plays:
1. "Holding Ctrl I creep, clearly slower than walking, and with Shift as well I still creep."

The PR body has:
- the figures table, labelled "the AI's first figures";
- "Nothing in the world listens yet; the buoy comes in 12.2."

### Task 3: senses and the buoy (rules)

**Files:**
- Create: `src/Gametest.Logic/Signature/Sensor.cs`:
  - `public readonly record struct Sense(Channels Channel, int AcuityPercent)` (one channel only; the constructor
    refuses a set and refuses acuity ≤ 0);
  - `public sealed record Sensor(byte Id, int XCm, int ZCm, IReadOnlyList<Sense> Senses)`.
- Create: `src/Gametest.Logic/Signature/Sensing.cs`:
  - `public static long ReachCm(int strength, int acuityPercent)`;
  - `public static Channels Notices(Sensor sensor, ChannelStrengths strengths, int distanceCm)`.
- Create: `src/Gametest.Logic/Signature/Buoy.cs`:
  - `public static class Buoy { public const int DecideEveryTurns = 5; public static Sensor Test { get; } }`;
  - `public static IReadOnlyList<Sensor> InWorld`, which is just the test buoy for now.
- Test: `SensingTests`, `BuoyTests`.
- [ ] **Failing tests first:**
  - Reach: (30, 100) → 3000; (40, 150) → 6000.
  - Strength 0 is never noticed, even at distance 0.
  - A walker on `Soft` is heard by the test buoy at 2400 cm and not at 2401.
  - A runner on `Soft` is heard at 7200 and felt at 3600, so `Sound | Vibration` at 3000 and `Sound` at 5000.
  - A creeper on `Soft` has sound 6 (8 × 0.8 = 6.4 → 6), so the reach is 600 cm: heard at 600, not at 601.
  - The test buoy stands on `Soft` ground (`Ground.SmallWorld.KindAt`).
  - The steps.md sentence as a test: at 20 m on the buoy's ground, creep, walk and run give three different answers.
    Creep gives `None`, walk `Sound`, run `Sound | Vibration`.
  - A negative distance throws.
- [ ] **Implement, run, Stryker ≥ 80 %, commit:** "The test buoy listens for sound and feels vibration, each with its
  reach".

### Task 4: the server decides (cell server and protocol)

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs`:
  - `SensorNotice`;
  - `You` gets Key 3;
  - `Version` +1.
  - Update the protocol round-trip tests.
- Modify: `src/Gametest.Rules/Cell.cs`:
  - Each member keeps its last `SensorNotice[]`. It is recomputed when `Turn % Buoy.DecideEveryTurns == 0`, and at
    join, for every sensor in `Buoy.InWorld`.
  - The inputs:
    - the pace from the member's measured speed. Use the same previous/last pair as `HowMoves`, through a new
      `PaceOf(Member)`. A downed member is `Still`.
    - the ground kind at the member's position;
    - load 0;
    - `DistanceCm` from the member to the sensor.
  - `YouOf` puts the array in `You.Sensors`.
- Modify: the bot, only if it must compile. It ignores `Sensors`.
- Test: in `tests/Gametest.Rules.Tests/` (the cell tests' existing helpers), one test per Review Focus item 2–5, plus:
  - a member walking at 5 m/s (the step per client turn chosen so the measured speed is in `Walk`) at 20 m from the
    buoy gets `Sound` within 5 turns;
  - the same walker at 30 m gets 0; a runner (8 m/s) at 30 m gets `Sound | Vibration`.
- [ ] **Failing tests, implement, run** the Rules and Logic suites and the strict build.
- [ ] **Run the bot check** small form once on the kit (`full11`, its own bridge). It must stay green.
- [ ] **Commit:** "The server tells each player, twice a second, which channels the buoy notices them on".

### Task 5: the post in the valley (client and preset)

**Files:**
- Create: `client/BuoyView.cs`:
  - for each sensor in `Buoy.InWorld`, a grey cylinder 2 m tall and 0.2 m wide, standing on `GroundView.DrawnHeight`
    at the sensor's place;
  - a sphere of 0.3 m on top. The sphere is dark grey when the own `You.Sensors` entry for it is 0 or missing, and
    orange (`#ff8a00`, unshaded) when it is not 0.
  - Like the bodies, it is drawn only within 1000 m of the camera.
- Modify: `client/Match.cs`:
  - add the `BuoyView`;
  - feed it each `You`.
- Create: `cluster/presets/buoy-valley.json`. It has two places 100 m east of the buoy: x = −110 000 and −109 500,
  z = 0, both heading west towards the buoy (`headingCentiDegrees` as the other presets' west-facing places), and
  seed 1.
- [ ] **Run the GPU frames kit.**
  - The two-close frames are 1.2 km from the buoy, so they must stay byte-identical. If they do not, stop and record
    why. The approve runs agreed are only batches 8 and 10.
  - Then run the kit once with the `buoy-valley` preset and a scratch timeline:
    - walk west to 20 m from the buoy; take a frame with the top orange;
    - walk back out to 30 m; take a frame with it grey.
    - Put both in the PR body.
- [ ] **Commit:** "The buoy stands in the valley as a post whose top lights while it notices you".

**PR 12.2 ends here.** The owner plays with `PRESET=buoy-valley`:
2. "I find the distance at which the buoy's top goes dark as I walk away, and running it stays lit farther out."
3. "Creeping, I can reach the post before it lights."
