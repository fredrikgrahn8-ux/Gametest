# Combat 1: The Rules as Plain Logic, and What They Cost the Server Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task (the owner has chosen it for every plan). Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Heat, lock, harm and the turn of a fight as pure functions that nothing in the game calls yet, every figure in one file, and a measurement of how much fighting a cell server bears.

**Architecture:** A new folder `Fights` in `Gametest.Logic` holds the rules, which are handed all their figures and reckon in whole numbers. A new folder `Fights` in `Gametest.Rules` reads the figures from `cluster/fight.json`. A turn takes everybody and all their presses at once, judges them against how it stood when the turn began, and tells what happened as numbered events. The measurement is a test.

**Tech Stack:** C#/.NET 10, xUnit, System.Text.Json. No new package.

**Spec:** `docs/superpowers/specs/2026-12-25-combat-abilities-design.md` on the branch `side/combat-plan` (part 1, "Every number in one place" and row 1 of part 7). It is a proposal and is being mended; where it and this plan differ, this plan holds for this pull request. The figures are those of the page "Tio knappar", which the owner has tried.

## What this may be built on

The owner's yes, in full. On 26 December 2026 at 20:50 UTC the owner was asked

> Får jag bygga stridens första del i natt, alltså reglerna och servermätningen på en egen gren, innan du har svarat på stridsfrågorna?

and answered "ja". It had been described as: nothing to play, only what comes out the same whatever they answer, not seen in the game, easy to take away. **It is not a yes to the combat plan.** Hence the two rules that decide every doubt in this pull request:

1. **Only new files.** Nothing the game runs today is touched: no client, no protocol, no `Cell`, no project file, no tool, no README.
2. **A rule that hangs on an answer is left out**, or is a number handed in from outside that means the same either way.

| Hangs on an answer, or is still being mended | Here |
|---|---|
| What thin and solid mean, how near one must stand, the 10 m, whether a silo stops everything | One number for each pair, 0 to 1000 thousandths of a shot that gets there, asked of whoever knows the ground. No figure for it in the file |
| One who runs is hit harder (× 1.3); every shot misses one who *Rushes* | Left out. Each would be one more factor (`FightShare.Times`) |
| Harm that varies by chance (up to 35 % on the page) | **In, since the owner's answer:** Task 6. How much is a figure in the file |
| × 1.5 from one he has no lock on | Left out: with one lock a person everybody but the marked one would count as unwarned in a group, and nobody has settled that |
| The two sets, which comes first, the 22 other abilities, the four states, what *Cooling Pulse* does beside the heat, the pistol's reach, a charge on the ground, a drone | Left out. Only three abilities are here, one of each kind, and all six sets have them |
| What follows a fall, when one is "in a fight", what the opponent is and has | Left out. A fall is an event and nothing more |
| May another person heat your suit or take a key from you | Left out |

**Answered on 26 December 2026, late in the evening, after Tasks 1 to 3 were written.** The owner answered all seven questions of the combat plan: yes to the first fight as it is planned; cover as in its picture; all are hit alike; **chance as on the tried page**; a fall costs nothing when practising; the opponent at the fallen lift car; both lines in the hand-over's list. In their words: "Slump borde vara en del, critical strike på längre sikt likväl, välbekant koncept för målgruppen som utgör en till enkel dynamik att lägga till." So chance is in, by Task 6, which goes **before** Task 4. Critical hits are for later and are not built here: one would be one more factor beside the throw. The other rows of the table above stand.

## Global Constraints

- C# files only in `src/Gametest.Logic/Fights/`, `src/Gametest.Rules/Fights/`, `tests/Gametest.Logic.Tests/Fights/` and `tests/Gametest.Rules.Tests/Fights/`; beside them only `cluster/fight.json` and this plan. **`git diff --name-status main...` shows nothing but `A`.** Taking it away is deleting four folders and one file.
- `Gametest.Logic` reads no file, no clock and no source of chance. The turn is an argument, and so is the seed that the throws are reckoned from: the same seed, turn, shooter and ability always throw the same, on every server and whatever order people come in. The seed is the server's secret: whoever has it can reckon the throws in advance.
- **Whole numbers, no `double`, `float`, `Math.Sqrt` or `sin`.** The units, written in every name or comment where they stand: time in turns (ten a second); suit, body and harm in **tenths of a point**; heat in **hundredths of a point**, 0 to 10 000; lock in **hundredths of a percent**, 0 to 10 000; shares in thousandths.
- **One rounding.** Everything that makes a hit more or less is multiplied exactly, as a fraction, and rounded once at the end: to the nearest tenth of a point, a half upwards. So the order of the factors can never matter.
- A state is kept as "from turn N" or "until turn N", never as a countdown: turn numbers may skip or repeat (`CellHost.cs:255`).
- **No figure of the fight in C#.** The tests of the rules use figures of their own, all unlike the file's, so that one written into a rule is caught and a turned one breaks no test. No test names a value of `cluster/fight.json`. One test file alone holds figures of the tried page, `FightKnownFightsTests`: a record of what the owner tried, which is not turned when the file is.
- What runs each turn allocates nothing: no LINQ, no boxing, no closures; `for` over arrays and lists, `foreach` over the concrete `Dictionary`.
- A test asserts counts and allocations, **never milliseconds**.
- Never edited: `.github/`, `.claude/`, any `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`, `sentences/`, `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`, `bank/`, `Directory.Build.*`, `.editorconfig`, `*.globalconfig`.
- Every build, test and mutation run goes through `/home/fredrik/.cache/gametest-work/heavy CMD…` (below `heavy`), never inside another. Timing with `HEAVY_ALONE=1`, only from 00:30 to 05:00 UTC, at most ten minutes, built beforehand. At most **12 pushes**; commits are free.
- Warnings are errors. Every public type and member has a `<summary>` in plain English, as its neighbours have. English; dates in full; no names of AI models. Commits end with `Co-Authored-By: Claude Code <noreply@anthropic.com>`.

## Review Focus

1. **Turns that skip or come twice.** Heat and lock go by how many turns have passed; a turn that comes again cools and grows nothing but still judges its presses. (Task 4: `SkippedTurnsCount`, `ATurnThatComesAgainAddsNothing`)
2. **The same person presses twice in one turn**, as when packets come in a bunch: one action and one reply may go, the rest is refused with a reason. (Task 4: `OneActionAndOneReplyATurn`)
3. **An ability number nobody knows, a press by someone who has left, a marked one who is gone.** None may stop the turn for the others. (Task 4: `JunkStopsNobody`, `ALockGoesWithItsTarget`)
4. **A figure mistyped in the file:** a name spelt wrong, one left out, one twice, "1,2" with a comma, 1.25 s which is no whole number of turns. Refused at once, with the figure's name in the sentence. (Task 1: `ABadFileIsRefusedByName`)
5. **Two servers judge the same turn in different orders.** The outcome is the same whatever order people and presses come in. (Task 4: `TheOrderChangesNothing`)

---

## Settled here

| Question | Settled, and why |
|---|---|
| Points or tenths of a point | **Tenths.** Behind cover and plate a quick shot is 2 to 3 points; whole points would be off by a sixth. The screen may round |
| `SensorLock.Full` is 1000 and the survey would keep it | **10 000 here.** 75 % a second is 75 a turn, and the suppressed one's half of it is 37.5. In hundredths all known figures are whole, also 0.6 % for each point: 6 for each tenth. Today's lock is replaced later in any case |
| Which rows of abilities the file has | *Controlled Burst*, *Covering Fire*, *Cooling Pulse*: one of each kind, their numbers alone. What they do besides comes with the states. A row for an ability nobody has built would be a figure that lies |
| Whom a press goes at | the one the presser has marked, at the moment the shot goes. No target in the press, as today. Changing the mark starts the lock at nothing |
| What a hit has left over when the suit is gone | goes on into the body, as on the page. (Today it is lost.) |
| Fired and moving | an action goes at a stand, a walk and a jog; at a run no action goes. `Movement.Walking` is up to 650 cm/s, so a jog is in it |
| What a "step" is | the caller says it, through `Fighter.Movement`. The motion of the turn in which a heavy is pressed never breaks it; what grace a slow connection needs is for the pull request that wires it in |
| A heavy that gets nowhere, for whatever reason (0 thousandths get there, or nobody is marked any more) | half its heat, half its recovery counted from then. A quick shot that gets nowhere costs all |
| Credit for a fall | not told. Two may hit in the same turn |
| A press that comes a little early (kept half a second on the page) | not here: whoever hands the presses in keeps it and hands it in again. `FightRefusal` tells that one was too soon |
| The hour of reading the file | none here. The server reads it in the next pull request, which must also add a line to `tools/publish-cluster.sh:25` |

---

## File Structure

| File | Holds | Task |
|---|---|---|
| `src/Gametest.Logic/Fights/FightKind.cs`, `FightAbility.cs`, `FightAbilityFigures.cs`, `FightFigures.cs` | what kinds and abilities there are; the figures, checked. No values | 1 |
| `src/Gametest.Rules/Fights/FightFile.cs`, `cluster/fight.json` | the file, and from its seconds, points and percent to whole units | 1 |
| `src/Gametest.Logic/Fights/FightShare.cs`, `FightHeat.cs`, `FightSight.cs`, `FightLock.cs`, `FightHarm.cs` | the arithmetic | 2 |
| `src/Gametest.Logic/Fights/Fighter.cs`, `FightRefusal.cs` | one person in a fight, and what may be pressed now | 3 |
| `src/Gametest.Logic/Fights/FightChance.cs` | the throw in each hit | 6, before 4 |
| `src/Gametest.Logic/Fights/FightTurn.cs`, `FightPress.cs`, `FightEvent.cs`, `IFightGround.cs` | one turn of everybody | 4 |
| `tests/Gametest.Rules.Tests/Fights/FightCrowd.cs`, `FightServer.cs`, `FightLoadFactAttribute.cs`, `FightLoadTests.cs` | the measurement | 5 |

Tests mirror the sources: `tests/Gametest.Logic.Tests/Fights/<Type>Tests.cs`, and `tests/Gametest.Rules.Tests/Fights/FightFileTests.cs`, `FightsApartTests.cs`.

---

### Task 1: The figures and their file

**Files:**
- Create: `src/Gametest.Logic/Fights/FightKind.cs`, `FightAbility.cs`, `FightAbilityFigures.cs`, `FightFigures.cs`; `src/Gametest.Rules/Fights/FightFile.cs`; `cluster/fight.json`
- Test: `tests/Gametest.Logic.Tests/Fights/FightTestFigures.cs`, `FightFiguresTests.cs`; `tests/Gametest.Rules.Tests/Fights/FightFileTests.cs`, `FightsApartTests.cs`

**Interfaces:**
- Produces, namespace `Gametest.Logic.Fights`:

```csharp
public enum FightKind { Action = 1, Heavy = 2, Reply = 3 }

// The numbers stay for good: they will go over the wire. A new ability takes the next one.
public enum FightAbility { ControlledBurst = 1, CoveringFire = 2, CoolingPulse = 3 }

public sealed record FightAbilityFigures(
    FightKind Kind,
    int AimTurns,           // a heavy at least 1, the others 0
    int HarmTenths,         // 0 to 100 000
    int Heat,               // hundredths, 0 to 10 000; a reply may go down to -10 000
    int RecoveryTurns,      // from the press, 0 to 36 000
    bool GoesWhenOver);     // a reply that goes also when he is overheated; refused for the others

public sealed record FightFigures      // each an init property that refuses what is outside its limits
{
    public required int PauseTurns { get; init; }               // 1 to 36 000, as every count of turns below unless said
    public required int BetweenRepliesTurns { get; init; }
    public required int SuitTenths { get; init; }               // 0 to 100 000
    public required int BodyTenths { get; init; }               // 1 to 100 000
    public required int HeatCools { get; init; }                // hundredths a turn, 0 to 10 000
    public required int HeatCostsFrom { get; init; }            // 0 to 9 999
    public required int HeatCostsPerMille { get; init; }        // how much less a hit is worth at full heat, 0 to 1000
    public required int HeatOverFrom { get; init; }             // 1 to 10 000
    public required int OverHarmPerMille { get; init; }         // a heavy hit on one overheated, 0 to 10 000
    public required int LockGrows { get; init; }                // hundredths of a percent a turn, on one who shows, 1 to 10 000
    public required int LockGrowsSlow { get; init; }            // on one who neither moves nor has fired, 0 to 10 000
    public required int ShowsTurns { get; init; }               // how long a shot shows him, 0 to 36 000
    public required int LockLostPerTenth { get; init; }         // for each tenth of a point he is hit, 0 to 10 000
    public required int StoppedHeatPerMille { get; init; }      // of a heavy that came to nothing, 0 to 1000
    public required int StoppedRecoveryPerMille { get; init; }  // the same
    public required IReadOnlyDictionary<FightAbility, FightAbilityFigures> Abilities { get; init; }  // every ability there is, and no other
    public FightAbilityFigures? Of(FightAbility ability);       // null for a number nobody knows; no allocation
}
```

- Produces, namespace `Gametest.Rules.Fights`: `public static class FightFile { public static FightFigures Parse(string json); }`, which throws `InvalidDataException`.
- Produces for the tests of Tasks 2 to 4: `internal static class FightTestFigures { public static FightFigures Ours { get; } }`.

- [ ] **Step 1: Write the tests' own figures.** `FightTestFigures.Ours`, round and unlike the page's:

```csharp
PauseTurns = 10, BetweenRepliesTurns = 8, SuitTenths = 2000, BodyTenths = 500,
HeatCools = 30, HeatCostsFrom = 4000, HeatCostsPerMille = 400, HeatOverFrom = 6000, OverHarmPerMille = 1250,
LockGrows = 800, LockGrowsSlow = 200, ShowsTurns = 40, LockLostPerTenth = 5,
StoppedHeatPerMille = 300, StoppedRecoveryPerMille = 600,
// ControlledBurst: Action, aim 0, harm 210, heat 900, recovery 0
// CoveringFire:    Heavy, aim 6, harm 1000, heat 2500, recovery 55
// CoolingPulse:    Reply, aim 0, harm 0, heat -2000, recovery 90, goes when over
```

- [ ] **Step 2: Write the failing tests.**
  - `FightFiguresTests`: `AFigureOutsideItsLimitsIsRefused`, a theory with one row for each property at one below its least and one above its most (`Ours with { … }`), by `ThrowAssert.Named(<property>, …)`; `AHeavyHasAnAimAndNoOtherHas` (heavy with 0, action and reply with 1: refused); `OnlyAReplyCools` (action and heavy with heat -1: refused); `OnlyAReplyIsSaidToGoWhenOverheated` (action and heavy with true: refused); `EveryAbilityHasItsFigures` (a dictionary without one, and one with `(FightAbility)99`: refused naming `Abilities`); `Of((FightAbility)99)` and `Of(0)` are null, `Of(CoveringFire)!.AimTurns` is 6; a change to the dictionary handed in changes nothing afterwards.
  - `FightFileTests` with a JSON text of its own in the form of Step 4 and the values of `Ours` said in seconds, points and percent (pause 1.0, cools 3 a second, lock loses 0.5 a point, stopped 30 and 60 %, …): `AFileBecomesWholeUnits` asserts every property and every row; `ABadFileIsRefusedByName`, a theory that changes one thing and asserts that the message holds the name:

| Changed to | The message holds |
|---|---|
| `"pauseSeconds": 1.25` | `pauseSeconds` and `turn` |
| `"pauseSeconds": "1,2"` | `pauseSeconds` |
| `pauseSeconds` left out | `pauseSeconds` |
| `"pausSeconds": 1.2` beside it | `pausSeconds` |
| `pauseSeconds` twice | `pauseSeconds` |
| `"bodyPoints": 0` | `BodyTenths` |
| `"bodyPoints": 1e12` | `bodyPoints` |
| `"kind": "heavi"` | `coveringFire` and `heavi` |
| `coolingPulse` left out | `coolingPulse` |
| a row `"coolingPuls"` | `coolingPuls` |
| `aimSeconds` on `controlledBurst` | `AimTurns` |
| `harm` left out of any of the three | `'harm'` |
| `goesWhenOverheated` true on `controlledBurst` or `coveringFire` | its name and `GoesWhenOver` |
| `not json` | `fight.json` |

  - `TheGamesOwnFileIsWhole`: `cluster/fight.json`, found from `Gametest.slnx` as `PresetPlacesTests` finds the presets, parses. **It asserts no value.**
  - `FightsApartTests.NothingOutsideNamesTheFights`: in every `.cs` under `src/`, `client/` and `tests/` that is not in a folder named `Fights`, `bin` or `obj`, no match of `\bGametest\.(Logic|Rules)\.Fights\b|\bFights\.|\bFightFile\b|\bfight\.json\b`, and the same for `.sh`, `.ps1`, `.yml` and `.csproj` under `tools/`, `cluster/`, `src/`, `tests/` and `.github/`. `ThingRules.cs`, `CarbineRules.cs` and `MeshGeometry.cs` in the generators' tests have a method and a field named `Fights`, and `CarbineRules.cs:193` writes `fights.Length`: the match keeps upper and lower case apart. The message names file and line, and says: the server starting to use the rules is a decision of its own, and that pull request takes this test away. The test also asserts that it read more than 500 files.
- [ ] **Step 3: Run** `heavy dotnet test tests/Gametest.Logic.Tests --filter Fights` and `heavy dotnet test tests/Gametest.Rules.Tests --filter Fights`. Expected: they do not build, since the types are missing.
- [ ] **Step 4: Write `cluster/fight.json`**, exactly this. The units are the design's own, so that a pull request that turns one says what the owner said:

```json
{
  "pauseSeconds": 1.2,
  "betweenRepliesSeconds": 1.0,
  "suitPoints": 300,
  "bodyPoints": 60,
  "heat": {
    "coolsPerSecond": 4.5,
    "costsFrom": 50,
    "costsPercentAtFull": 50,
    "overheatedFrom": 75,
    "heavyHarmPercentWhenOverheated": 130
  },
  "lock": {
    "growsPercentPerSecond": 75,
    "growsPercentPerSecondOnOneStillAndSilent": 30,
    "showsSecondsAfterAShot": 5.0,
    "losesPercentPerPoint": 0.6
  },
  "stopped": {
    "costsPercentOfHeat": 50,
    "costsPercentOfRecovery": 50
  },
  "abilities": {
    "controlledBurst": { "kind": "action", "harm": 24, "heat": 7, "recoverySeconds": 0 },
    "coveringFire": { "kind": "heavy", "aimSeconds": 1.2, "harm": 80, "heat": 20, "recoverySeconds": 7 },
    "coolingPulse": { "kind": "reply", "harm": 0, "heat": -30, "recoverySeconds": 16, "goesWhenOverheated": true }
  }
}
```

- [ ] **Step 5: Implement.** The limits sit in the init accessors (`init => field = Within(value, least, most)`), `SiloNumbers` is the pattern for the wording. `FightFile` reads into private records of `decimal` with `new JsonSerializerOptions(JsonSerializerOptions.Strict) { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, ReadCommentHandling = JsonCommentHandling.Skip }`, which already refuses unknown, missing and doubled names; `aimSeconds` and `goesWhenOverheated` alone may be left out and are 0 and false. `harm` is always written out, also where it is 0: a weapon without it would fire and do nothing. Every figure goes through one function that multiplies by what makes it whole and refuses what is not: seconds × 10, points × 10, heat × 100, `coolsPerSecond` × 10, `growsPercent…` × 10, `losesPercentPerPoint` × 10, percent × 10 to thousandths. An `ArgumentOutOfRangeException` from the records and a `JsonException` become an `InvalidDataException` whose sentence begins with `fight.json`.
- [ ] **Step 6: Run** the two commands again. Expected: PASS. Then lay the file beside `KEYS`, `LASTS` and `step` of the page (`burst`, `cover`, `cool`; `0.45`, `7.5`, `3`, `0.6`, `1.3`) by eye; every figure agrees.
- [ ] **Step 7: Commit** `The figures of the fight in one file, and a check that refuses a bad one`

### Task 2: Heat, lock and harm

**Files:**
- Create: `src/Gametest.Logic/Fights/FightShare.cs`, `FightHeat.cs`, `FightSight.cs`, `FightLock.cs`, `FightHarm.cs`
- Test: `tests/Gametest.Logic.Tests/Fights/FightShareTests.cs`, `FightHeatTests.cs`, `FightLockTests.cs`, `FightHarmTests.cs`

**Interfaces:**
- Consumes: `FightFigures`, `FightAbilityFigures`, `FightTestFigures.Ours` (Task 1)
- Produces:

```csharp
// How much of something: an exact fraction, so nothing is rounded before Of.
public readonly record struct FightShare
{
    public static FightShare Whole { get; }                     // default(FightShare) is nothing at all: Of gives 0
    public FightShare Times(long parts, long of = 1000);        // parts 0 or more, of 1 or more
    public int Of(int amount);                                  // to the nearest, a half upwards; amount 0 or more
}

public static class FightHeat
{
    public const int Full = 10_000;
    public static int Cooled(int heat, uint turns, FightFigures figures);
    public static int With(int heat, int change);               // held within 0 and Full
    public static FightShare Worth(int heat, FightFigures figures);  // what the hits of one so hot are worth
    public static bool IsOver(int heat, FightFigures figures);  // from HeatOverFrom, itself included
}

// How it stands between one who has marked and the one he has marked. Gone: the lock is lost. Still: it neither grows nor falls. Clear: it grows.
public enum FightSight { Gone = 0, Still = 1, Clear = 2 }

public static class FightLock
{
    public const int Full = 10_000;
    public static int Grown(int now, FightSight sight, bool shows, uint turns, FightFigures figures);
    public static int AfterHit(int now, int harmTenths, FightFigures figures);
}

public static class FightHarm
{
    // gets: how much of the shot gets there. Whatever else shall count later is multiplied into it by the caller.
    public static int Of(FightAbilityFigures ability, int lockNow, int shooterHeat, int targetHeat, FightShare gets, FightFigures figures);
    public static (int SuitTenths, int BodyTenths) Taken(int suitTenths, int bodyTenths, int harmTenths);
}
```

- [ ] **Step 1: Write the failing tests**, with `F` for `FightTestFigures.Ours`:

```csharp
// FightShareTests
Assert.Equal(13, FightShare.Whole.Times(1, 2).Of(25));                      // ARoundHalfGoesUp
Assert.Equal(33, FightShare.Whole.Times(1, 3).Of(100));
Assert.Equal(100, FightShare.Whole.Times(1, 3).Times(3, 1).Of(100));         // NothingIsRoundedOnTheWay
Assert.Equal(0, default(FightShare).Of(100));
// TheOrderNeverMatters: 370/1000, 9000/10000, 800/1000, 700/1000, 1/3, 5/4 on 805, all 720 orders give one answer
// TenFactorsHaveRoom: ten of 999/1000 on 100 000 give 99 004, and 9999/10 000, 3 600 600/6 000 000, 5/4 and eight of 990/1000 on 100 000 do not throw; ManyMoreAreRefused: forty of 999_999/1_000_000 throw OverflowException
// a negative part, an of of 0 and a negative amount are refused by name

// FightHeatTests
Assert.Equal(10, FightHeat.Cooled(100, 3, F));   Assert.Equal(0, FightHeat.Cooled(50, 3, F));   Assert.Equal(0, FightHeat.Cooled(10_000, uint.MaxValue, F));
Assert.Equal(10_000, FightHeat.With(9_500, 900)); Assert.Equal(0, FightHeat.With(500, -2_000));
Assert.Equal(1000, FightHeat.Worth(4_000, F).Of(1000)); Assert.Equal(800, FightHeat.Worth(7_000, F).Of(1000)); Assert.Equal(600, FightHeat.Worth(10_000, F).Of(1000));
Assert.False(FightHeat.IsOver(5_999, F));        Assert.True(FightHeat.IsOver(6_000, F));

// FightLockTests
Assert.Equal(800, FightLock.Grown(0, FightSight.Clear, true, 1, F));   Assert.Equal(200, FightLock.Grown(0, FightSight.Clear, false, 1, F));
Assert.Equal(2_400, FightLock.Grown(0, FightSight.Clear, true, 3, F)); Assert.Equal(10_000, FightLock.Grown(9_900, FightSight.Clear, true, uint.MaxValue, F));
Assert.Equal(5_000, FightLock.Grown(5_000, FightSight.Still, true, 9, F)); Assert.Equal(0, FightLock.Grown(5_000, FightSight.Gone, true, 0, F));
Assert.Equal(500, FightLock.AfterHit(1_000, 100, F));                  Assert.Equal(0, FightLock.AfterHit(100, 100, F));

// FightHarmTests; Burst and Fire are F.Of(ControlledBurst) and F.Of(CoveringFire)
Assert.Equal(105, FightHarm.Of(Burst, 5_000, 0, 0, FightShare.Whole, F));
Assert.Equal(78, FightHarm.Of(Burst, 10_000, 0, 0, FightShare.Whole.Times(370), F));                    // 77.7
Assert.Equal(91, FightHarm.Of(Burst, 9_000, 7_000, 0, FightShare.Whole.Times(600), F));                 // 90.72
Assert.Equal(1250, FightHarm.Of(Fire, 10_000, 0, 6_000, FightShare.Whole, F));                          // only a heavy, only on one overheated
Assert.Equal(1000, FightHarm.Of(Fire, 10_000, 0, 5_999, FightShare.Whole, F));
Assert.Equal(210, FightHarm.Of(Burst, 10_000, 0, 6_000, FightShare.Whole, F));
Assert.Equal(0, FightHarm.Of(Fire, 10_000, 0, 6_000, FightShare.Whole.Times(0), F));
Assert.Equal((1700, 500), FightHarm.Taken(2000, 500, 300)); Assert.Equal((0, 300), FightHarm.Taken(100, 500, 300)); Assert.Equal((0, 0), FightHarm.Taken(100, 50, 300));
// TheSameShotFromTheSamePlaceAlwaysDoesTheSame: a thousand times, one answer
// a heat or lock outside 0 to 10 000 and a negative harm are refused by name
```

- [ ] **Step 2: Run** `heavy dotnet test tests/Gametest.Logic.Tests --filter Fights`. Expected: does not build.
- [ ] **Step 3: Implement.** `FightShare` keeps its two numbers as `UInt128`, multiplies `checked`, and first shortens each factor by its greatest common divisor, so that the lock, the heat and eight more factors in whole percent have room. The hot one's worth is `(1000 × (Full − from) − costs × (heat − from)) / (1000 × (Full − from))` above `from`. Passed turns times a rate are multiplied in `long`.
- [ ] **Step 4: Run** the same. Expected: PASS.
- [ ] **Step 5: Commit** `Heat, lock and harm in whole numbers, rounded once`

### Task 3: One person in a fight, and what may be pressed

**Files:**
- Create: `src/Gametest.Logic/Fights/Fighter.cs`, `FightRefusal.cs`
- Test: `tests/Gametest.Logic.Tests/Fights/FighterTests.cs`

**Interfaces:**
- Consumes: Task 1; `Gametest.Logic.Movement`
- Produces:

```csharp
// The numbers stay for good. In the order they are asked: the first that holds is the answer.
public enum FightRefusal { None = 0, NoSuchAbility = 1, Down = 2, Overheated = 3, Aims = 4, Runs = 5, NobodyMarked = 6, Pause = 7, Recovers = 8 }

public sealed class Fighter
{
    public Fighter(int id, FightFigures figures, uint turn);    // whole, cold, nobody marked, everything ready
    public int Id { get; }
    public int SuitTenths { get; internal set; }
    public int BodyTenths { get; internal set; }
    public int Heat { get; internal set; }
    public int Lock { get; internal set; }                      // on Marked; 0 with nobody marked
    public int? Marked { get; }
    public FightAbility? Aims { get; internal set; }            // the heavy he takes aim for
    public uint AimsFrom { get; internal set; }
    public uint GoesAt { get; internal set; }
    public uint ActsFrom { get; internal set; }                 // the turn from which an action goes again
    public uint RepliesFrom { get; internal set; }
    public uint ShowsUntil { get; internal set; }               // a shot shows him before this turn
    public uint Reckoned { get; internal set; }                 // the turn his heat and lock are reckoned to
    public uint Told { get; internal set; }                     // how many events he has caused: the last one's number
    public Movement Movement { get; set; }                      // how he moves this turn; the caller sets it before each turn
    public bool IsDown { get; }                                 // no body left
    public uint ReadyFrom(FightAbility ability);
    public bool Shows(uint turn);                               // he moves, or has fired lately
    public void Mark(int? whom);                                // another than before: the lock starts at nothing. The same: nothing changes. Himself: refused
    public FightRefusal MayPress(FightAbility ability, uint turn, FightFigures figures);
}
```

`ReadyFrom` rests on one array of `uint` made in the constructor, as long as the highest number of a `FightAbility` and one more; the setter is internal (`SetReady(FightAbility, uint)`).

- [ ] **Step 1: Write the failing tests** (`Him()` is a `Fighter` with id 1, `Ours`, turn 100, who has marked 2):
  - `ANewOneIsWholeAndMayPressAll`: 2000, 500, 0 heat, lock 0; `MayPress` is `None` for all three at turn 100.
  - `EachRefusalHasItsReason`, one row each: `(FightAbility)99` → `NoSuchAbility`; body 0 → `Down`; heat 6000 and a reply made with `GoesWhenOver` false (figures `with` another row for `CoolingPulse`) → `Overheated`, and with the row of `Ours` → `None`; `Aims` set → an action and a heavy `Aims`; running → the same two `Runs`; nobody marked → `ControlledBurst` and `CoveringFire` `NobodyMarked`, `CoolingPulse` `None`; `ActsFrom` 105 → `Pause` at 104 and `None` at 105; `RepliesFrom` likewise for the reply; ready from 110 → `Recovers` at 109, `None` at 110.
  - `TheWeaponGoesHoweverHotHeIs`: heat 10 000, `ControlledBurst` and `CoveringFire` → `None`.
  - `AReplyGoesInThePauseWhileAimingAndAtARun`: `ActsFrom` 200, `Aims` set, running → `None`.
  - `TheFirstReasonIsTheAnswer`: down, running and without a mark → `Down`; aims, runs and pause → `Aims`.
  - `HeShowsWhileHeMovesAndAfterAShot`: still and `ShowsUntil` 100 → false at 100, true at 99; walking → true.
  - `ANewMarkStartsAtNothing`: lock 5000, `Mark(3)` → 0; back to 5000, `Mark(3)` → 5000; `Mark(null)` → 0; `Mark(1)` → `ArgumentException`.
- [ ] **Step 2: Run** `heavy dotnet test tests/Gametest.Logic.Tests --filter Fights`. Expected: does not build.
- [ ] **Step 3: Implement** both files. No allocation in `MayPress`, `Shows` and `ReadyFrom`.
- [ ] **Step 4: Run** the same. Expected: PASS.
- [ ] **Step 5: Commit** `One person in a fight, and why a press does not go`

### Task 4: One turn, judged together

**Files:**
- Create: `src/Gametest.Logic/Fights/FightTurn.cs`, `FightPress.cs`, `FightEvent.cs`, `IFightGround.cs`
- Test: `tests/Gametest.Logic.Tests/Fights/FightTurnTests.cs`, `FightTurnOrderTests.cs`

**Interfaces:**
- Consumes: Tasks 1 to 3
- Produces:

```csharp
public readonly record struct FightPress(int Who, FightAbility Ability);

// What the ground and everything outside these rules say of two people. Asked at most once for each lock and once for each shot in a turn.
public interface IFightGround
{
    FightSight Sight(int from, int to);     // how a lock from the one on the other fares now
    int GetsThere(int from, int to);        // thousandths of a shot that get there, 0 to 1000; 0 is nothing, whatever the reason
}

// The numbers stay for good.
public enum FightEventKind
{
    Went = 1,       // a press that went at once, or a heavy when its aim was done: At and HarmTenths tell what it did
    Began = 2,      // he takes aim, until Until
    Broke = 3,      // a step broke his aim
    Stopped = 4,    // his aim was done and nothing got there
    Refused = 5,    // Why tells why
    Fell = 6,       // Who is the one who fell
}

// Who and Number together are one event for ever: his count goes with him from server to server, so a thing told twice is known for the same.
public readonly record struct FightEvent(
    uint Turn, int Who, uint Number, FightEventKind Kind, FightAbility? Ability = null,
    int? At = null, int HarmTenths = 0, uint Until = 0, FightRefusal Why = FightRefusal.None);

public sealed class FightTurn(FightFigures figures, ulong seed)     // the seed goes to FightChance; keeps its working lists from turn to turn; one for each cell, one thread
{
    // Adds to events and clears nothing: the list is the caller's.
    public void Run(uint turn, Dictionary<int, Fighter> people, ReadOnlySpan<FightPress> presses, IFightGround ground, List<FightEvent> events);
}
```

`HarmTenths` is what the shot was worth, also when he had less left. It is the server's: whoever is told it can reckon the throw back from it. A player is told what the suit has left, and which third the throw was in.

**The turn, in this order.** Steps 1 to 4 read others only as they stood after step 1, and whatever one does to somebody else, and to one's own heat, waits for step 5. That is all that makes the order of people and presses mean nothing.

1. **Time.** For each who is not down: the turns passed since `Reckoned` (none if the turn is the same or older) cool his heat. His mark goes if the marked one is not among `people` or is down; else his lock goes by `Sight`, the marked one's `Shows(turn)` and the turns passed. `Reckoned` becomes the turn, never an older one.
2. **Aims.** One who aims and moves, in a turn after `AimsFrom` and no later than `GoesAt`: *Broke*. (If the turn `GoesAt` was left out, the shot goes in the next one that is run, whether he moves by then or not: he has stood his time out.) Half the heat (`StoppedHeatPerMille`) is added, `ActsFrom` = `AimsFrom` + pause, ready from this turn + half the recovery (`StoppedRecoveryPerMille`). One who aims and whose `GoesAt` is reached: it goes off (step 4).
3. **Presses,** in the order given; one whose `Who` is not among `people` is passed over without a word. `MayPress` refuses: *Refused*. Else the recovery counts from now, and his own clocks move at once, so that his next press in the same turn is judged by them. A reply: `RepliesFrom` = turn + `BetweenRepliesTurns`, goes off now. An action: `ActsFrom` = turn + pause, goes off now. A heavy: `AimsFrom`, `GoesAt` = turn + aim, `ActsFrom` = turn + aim + pause: *Began*.
4. **Going off.** Its heat is added. With harm: he shows until turn + `ShowsTurns`; `GetsThere` is asked, and the harm reckoned from it times the throw (`FightChance.Of`, Task 6), his lock and the other's heat as they stood after step 1, and his own heat as it stood then **with the heat of this shot added**, held at `Full`: as on the page the owner tried, a shot feels the heat it makes itself. It never feels that of another press in the same turn, so the order still means nothing. A heavy with nobody marked or 0 there: *Stopped*, and only half the heat, ready from this turn + half the recovery. All else: *Went*, an action also with 0.
5. **What was done.** Each hit is taken from suit and body, and costs the one who is hit lock if the shooter is the one he has marked. Whoever has no body left and had before: *Fell*, his aim and his mark gone. Then everybody's heat: all that was added in the turn as one sum, held within 0 and `Full` once.

An event gets its number (`++Told`) when it is made. The sum of heat of the turn may lie in an internal field of `Fighter`.

- [ ] **Step 1: Write the failing tests.** `Two()` gives fighters 1 and 2 who have marked each other with a full lock, standing, and a ground that answers `Clear` and 1000 unless told otherwise; the first turn is 101, and all are made at turn 100.
  - `TwoWhoPressInTheSameTurnBothHit`: suits 0, bodies 200; both press `ControlledBurst`: both are down, two *Went* with 210 and two *Fell*. The same with the presses the other way round.
  - `APressEachPauseAndNotSooner`: 1 presses the burst each turn 101 to 130: it goes at 101, 111 and 121, and 27 are refused with `Pause`.
  - `OneActionAndOneReplyATurn`: presses burst, burst, pulse, pulse: *Went*, *Refused* `Pause`, *Went*, *Refused* `Pause`.
  - `ShotAndPulseInOneTurnAreOneSum`: heat 7030: the harm is that of 7000 and the shot's own 900 (155.4, so 155), the heat after is 7000 + 900 − 2000 = 5900. In both orders. And heat 130: after is 0, not 900.
  - `AShotFeelsTheHeatItMakes`: a burst that ends at the limit 4000 does 210, one from 4600 does 189, one at full heat 126; a heavy that goes at 3500 is taken to 6000 by its own heat and does 867.
  - `FightKnownFightsTests.HeFallsWhenThePageSaysSo`: with the page's figures and no chance, one who shoots without waiting fells one who does not answer 156, 240 and 516 turns after his first press, with 11, 17 and 36 shots, when 1000, 600 and 370 thousandths get there: the combat plan's known fights.
  - `FightLimitsTests`: a fight with every figure at its most and one with every figure at its least keep within what one can have, and the largest hit there can be, 200 000 points, has room.
  - `AHeavyGoesWhenItsAimIsDone`: pressed at 101: *Began* until 107, and heat stays 0; at 107 *Went* with 1000 and heat 2500; `ActsFrom` 117; ready from 156.
  - `AReplyDoesNotDisturbTheAim`: a pulse at 103: the shot still goes at 107.
  - `AStepBreaksTheAim`: walks at 104: *Broke*, heat 750, `ActsFrom` 111, ready from 104 + 33 = 137, nothing at 107. Walking in turn 101 itself breaks nothing. `AStepAfterTheTurnTheAimWasDoneInBreaksNothing`: turn 106 is run, 107 is not, and he walks in 108: *Went*.
  - `AHeavyThatGetsNowhereCostsHalf`: 0 gets there at 107: *Stopped*, heat 750, ready from 140, `ActsFrom` 117. The same when the marked one is gone at 107.
  - `AQuickShotThatGetsNowhereCostsAll`: *Went* with 0, heat 900.
  - `AHitCostsLockOnTheShooterAlone`: 1 hits 2, whose lock on 1 is full: 10 000 − 210 × 5 = 8950. With 2 marking a third, that lock stays 10 000.
  - `AShotShowsHim`: 1 stands and fires at 101; 2's lock on him is set to 0 before each turn from 102 on, and is 800 after each up to 140, and 200 after 141.
  - `SkippedTurnsCount`: heat 3000, lock 0 on one who walks; turns 101 and then 105: heat 2850, lock 4000. `ATurnThatComesAgainAddsNothing`: 105 again: the same heat and lock, and a press in it goes.
  - `ALockGoesWithItsTarget`: 2 is taken out of `people`, or falls: next turn 1 has marked nobody and his lock is 0.
  - `JunkStopsNobody`: presses `(1, (FightAbility)99)`, `(77, ControlledBurst)`, `(2, ControlledBurst)`: a *Refused* with `NoSuchAbility`, nothing, and a *Went*.
  - `OneWhoIsDownDoesNothing`: his aim is gone, his press is refused with `Down`, his heat stands.
  - `TheNumbersRunWithoutAGap`: over 60 turns of a small fight each one's events are 1, 2, 3, … in the order of the list.
  - `TheThrowIsInTheHarm`: with `HarmVariesPerMille` 350 the harm in *Went* is that of `FightHarm.Of` with 1000 thousandths times `FightChance.Of` for the same seed, turn, shooter and ability; over 50 shots at least two differ; another seed gives another row of harms. All the other tests of the turn have 0 in that figure, but `TheOrderChangesNothing` has 350.
  - `AGroundThatSaysMoreThanAllIsRefused`: 1001 and −1 throw `ArgumentOutOfRangeException`.
  - `FightTurnOrderTests.TheOrderChangesNothing`: eight people in two sides, 200 turns, each pressing by a fixed table (`(turn × 7 + id × 13) % 5` picks burst, heavy, pulse or nothing, `% 11 == 0` walks). Run as it is, with `people` filled backwards, and with the presses of a turn gone through person by person from the other end. Each one's own presses keep their order. After every turn all state is the same, and so are the events sorted by `Who` and `Number`.
- [ ] **Step 2: Run** `heavy dotnet test tests/Gametest.Logic.Tests --filter Fights`. Expected: does not build.
- [ ] **Step 3: Implement.** One private method for each of the five steps, so that none grows complex. No LINQ. `Fighter`'s setters are internal and are used here alone.
- [ ] **Step 4: Run** the same, then the project whole: `heavy dotnet test tests/Gametest.Logic.Tests`. Expected: PASS.
- [ ] **Step 5: Commit** `A turn of the fight, judged as it stood when the turn began`

### Task 6: Chance in a hit (done before Task 4)

**Files:**
- Create: `src/Gametest.Logic/Fights/FightChance.cs`
- Modify (all new in this pull request): `src/Gametest.Logic/Fights/FightFigures.cs`, `FightHarm.cs` (summaries only), `src/Gametest.Rules/Fights/FightFile.cs`, `cluster/fight.json`
- Test: `tests/Gametest.Logic.Tests/Fights/FightChanceTests.cs`; `FightHarmTests.cs`, `FightFigures`' and `FightFile`'s tests, and the tests' own figures `Ours`

**Interfaces:**
- Consumes: Tasks 1 and 2
- Produces:

```csharp
// FightFigures, required like its neighbours; the file's name for it is harmVariesPercent, at the top level, 35
public required int HarmVariesPerMille { get; init; }   // how much more or less a hit may do by chance, in thousandths, 0 to 1000

public static class FightChance
{
    // Thousandths of an ordinary hit: 1000 - HarmVariesPerMille to 1000 + HarmVariesPerMille, both ends too, each as likely as the next.
    public static int Of(ulong seed, uint turn, int shooter, FightAbility ability, FightFigures figures);
}
```

The throw is reckoned with a mixing function of whole numbers written out here (SplitMix64's finisher over the seed and, one after another, turn, shooter and ability), never `Random` or `HashCode`, which may differ from one run or version to the next. From 64 bits to the span by the high half of a product (`Math.BigMul`), not by `%`.

`Ours` gets 0, so no figure of an earlier test moves.

- [ ] **Step 1: Write the failing tests:**
  - `TheSameThrowIsTheSame`: equal arguments give the same. Three rows with fixed arguments and their fixed answers (written from the first green run, reckoned a second time outside the code), so that a changed mixing is seen.
  - `EachArgumentCounts`: over 200 turns, changing the seed, the shooter or the ability alone changes at least 150 throws; so does going one turn on.
  - `ItKeepsWithinItsSpanAndReachesBothEnds`: with 5 in the figure, 10 000 turns give all of 995 to 1005 and nothing else, each at least 700 times.
  - `ItIsFairInTheLong`: with 350, 100 000 throws have a mean of 1000 give or take 3, and neighbouring turns do not follow each other: the throw above 1000 is followed by one above 1000 in 49 to 51 of 100.
  - `NothingVariesWithNoSpan`: 0 gives 1000 always.
  - `ItAllocatesNothing`, as `AskingAllocatesNothing` of Task 3.
  - `FightHarmTests`: a throw of 1350 and one of 650 as the share that gets there, times 600: rounded once. And the review's case of four factors at once: `Of(Fire, 9_000, 7_000, 6_000, FightShare.Whole.Times(600), F)` is 540.
  - The figure's limits, and the file's row: left out, spelt wrong, 101 percent.
- [ ] **Step 2: Run** `heavy dotnet test tests/Gametest.Logic.Tests --filter Fights`. Expected: does not build.
- [ ] **Step 3: Implement.** The summary of `FightHarm` says no longer that there is no chance: the throw is multiplied into `gets` by the caller; and it says that a share with too many factors throws `OverflowException`.
- [ ] **Step 4: Run** `heavy dotnet test --filter Fights` in both test projects. Expected: PASS.
- [ ] **Step 5: Commit** `A hit does up to a third more or less, by a throw every server reckons the same`

---

### Task 5: How much fighting the server bears, and the pull request

**Files:**
- Create: `tests/Gametest.Rules.Tests/Fights/FightCrowd.cs`, `FightServer.cs`, `FightLoadFactAttribute.cs`, `FightLoadTests.cs`

**Interfaces:**
- Consumes: Tasks 1 to 4; `Cell`, `Outbox`, `Neighbourhood`, `Codec`, `LoadFigures`, `Sightline.Passes`
- Produces (tests only):

```csharp
internal enum FightSpread { OneHeap, GroupsOfFour }

// People who walk, take aim and press, by the turn's number alone: no chance and no clock. It is its own ground.
internal sealed class FightCrowd : IFightGround
{
    public FightCrowd(int count, FightSpread spread, FightFigures figures);
    public Dictionary<int, Fighter> People { get; }
    public State At(int id);
    public void Step(uint turn);                                // feet and presses of this turn; whoever fell stands up whole
    public ReadOnlySpan<FightPress> Presses { get; }            // of this turn
}

// A cell server's turn without its network: what CellHost.SendWorld does, on today's Cell.
internal sealed class FightServer
{
    public FightServer(FightCrowd crowd);                       // everybody has joined and marked somebody
    public UpdateResult Step(uint turn, int id);                // his state of this turn
    public long Turn(uint turn);                                // ticks, sorts what each is sent, encodes it; how many bytes
    public void LookUp(int id);                                 // ClearMark and Mark: everybody is built anew once, as each of today's shots does
}
```

**The crowd.** All stand where the bots' walk *load* goes (`BotWalk.cs:110`: x −180 to −20 m, z 20 m and on), so all in one cell. *OneHeap*: within 40 m across. *GroupsOfFour*: two against two, 20 m apart, the groups in a square over the box. Everybody walks to and fro over 10 m at 50 cm a turn, but stands while he aims, and has marked one on the other side. **Presses:** an action each `PauseTurns`, spread over the turns by id; in every sixth of these a heavy, and none in the one after it, since he still aims; a reply each 60 turns. **Cover:** twelve `Solid` of 3 × 1 m, 1.8 m high, among them; `Sight` and `GetsThere` each ask all twelve with `Sightline.Passes`, and answer `Still` and 370 behind one, `Clear` and 1000 otherwise. That is only a load of the right size, no rule.

**The world** is the evening's: `new Cell(Ground.SmallWorld)` with silo, outpost, line of buoys and distress on. `Turn` does what `SendWorld` does (`CellHost.cs:1086`), with the sounds, traces, coarse marks and things near.

- [ ] **Step 1: Write the tests that run everywhere** (Release and Debug, a few seconds):
  - `EveryPressIsAnsweredOnceAndNothingIsAllocated`, for 40 and 300 people and both spreads: 300 turns of `Run` to warm up, then 300 measured with `GC.GetAllocatedBytesForCurrentThread` before and after `Run` alone, the list of events made with room for 10 000 and cleared between turns. Asserts: the bytes sum to **0**; over the measured turns presses handed in = *Began* + *Refused* + *Went* of actions and replies; *Began* > 0, some *Went* has harm, somebody *Fell*.
  - `TheServersCrowdWalksAndIsSent`: 40 people, 30 turns: every `Step` answers `Updated`, every `Turn` sends more than 0 bytes. So the ground that the figure is compared with is a real one.
- [ ] **Step 2: Run** `heavy dotnet test tests/Gametest.Rules.Tests --filter Fights`. Expected: does not build. Write `FightCrowd` and `FightServer`; run again. Expected: PASS. If the bytes are not 0, the rule that allocates is mended, not the test.
- [ ] **Step 3: Write the long run.** `[FightLoadFact] public void HowMuchFightingTheServerBears()`, skipped unless `GAMETEST_FIGHT_LOAD` is set, in the way of `PostgresFactAttribute`: `DID NOT RUN: GAMETEST_FIGHT_LOAD is not set, so no time is measured here`. For 40, 100 and 300 people and both spreads, 100 turns to warm up and 600 measured, each turn timed whole with `Stopwatch.GetTimestamp` and counted in a `LoadFigures` of its own, read once at the end with `TakeWindow`. Four runs for each: *(1)* the server as it is; *(2)* the same, and the new rules beside it; *(3)* the same as 2, and `LookUp` at each press; *(4)* the new rules alone. The crowd's own `Step` is outside the time. It asserts nothing about time, only that 600 turns were counted. It prints through `ITestOutputHelper`, one block for each crowd:

```text
300 people in one heap, 600 turns. A turn has 100 ms.
  the server as it is today:              half within 0.0 ms, 99 of 100 within 0.0, the longest 0.0; 0 kB of new memory a turn
  and the new rules beside it:            …
  and everybody looked up at each press:  …      (as each of today's shots does)
  the new rules alone:                    …; 0.0 presses and 0.0 shots a turn
```

and last:

```text
Not counted: the network, encryption, other programs on the machine, telling people what happened (no message carries it yet), and bots that really fight.
This is the AI's own run on its own machine. It is a warning if it is bad, and no evidence if it is good.
```

- [ ] **Step 4: Build, and measure.** `heavy dotnet build -c Release`; then between 00:30 and 05:00 UTC, after `docker ps`:

```bash
GAMETEST_FIGHT_LOAD=1 HEAVY_ALONE=1 heavy dotnet test tests/Gametest.Rules.Tests -c Release --no-build --filter HowMuchFightingTheServerBears --logger "console;verbosity=detailed"
```

Expected: six blocks, some three minutes (a guess). Over eight minutes: 300 turns instead of 600. **Read it against what is known:** the owner's run with 300 bots had half the turns within 30.5 ms and 99 of 100 within 96.2, network included; run 1 with 300 should lie below that and not a tenth of it, or the crowd is not a crowd, and that is found before the figure is used. If the new rules alone take more than 5 ms at 300, say so first in the pull request; mend it only if the cause is plain.
- [ ] **Step 5: Everything once.** `heavy dotnet build -c Release -warnaserror`, then the tests of Logic, Rules and Services whole. Then the mutants of these files alone, in `tests/Gametest.Logic.Tests`: `heavy dotnet tool run dotnet-stryker --config-file stryker-config.json --mutate "**/Fights/*.cs" --output /home/fredrik/.cache/gametest-work/tmp/fights-mutants` (after `heavy dotnet tool restore`). Expected: no file under 80 % caught; a survivor that is the same program written otherwise is named in the pull request. `git diff --name-status main...` shows only `A`.
- [ ] **Step 6: Commit** `What a turn of fighting costs the server, counted and timed`. Commit this plan file too if it is not.
- [ ] **Step 7: The pull request** into `main`, *Combat 1: the rules as plain logic, and what they cost the server*. The body, in English and short:
  - `Nothing to play: only rules that nothing in the game calls yet, and a measurement.` (this line first and exactly so begun: the check "owner plays" reads it)
  - the owner's yes with its question and time, and that it is no yes to the combat plan;
  - what is left out because it hangs on an answer (the table above), and that **a hit does up to 35 % more or less by chance**, as on the page and by the owner's answer, thrown the same on every server; no critical hits yet;
  - the measurement's blocks as printed, the date and the machine, and its last two lines;
  - how it is taken away; the survivors; `🤖 Generated with [Claude Code](https://claude.com/claude-code)`.

---

## What later pull requests lean on

| Later | Leans on | Must not need to change |
|---|---|---|
| **The server decides** (the design's 2): `Cell` keeps a `Fighter` for each member and calls `Run` once a turn with the turn's presses | `Fighter`, `FightTurn.Run`, `IFightGround`. The three other branches that touch `Cell` come first. It takes `FightsApartTests` away, and adds `fight.json` to `tools/publish-cluster.sh` | the order of a turn; the units |
| **Across a border and at a hand-over** | `(Who, Number)` in place of today's (shooter, turn), so that a shot and a reply in one turn are two; `FightHarm.Of` on the shooter's server and `Taken` and `AfterHit` on the target's; every state is an absolute turn. `Fighter` gets a way in and out of a saved form there | the numbers of the enums |
| **Cover, in whatever degrees the owner chooses** | `GetsThere` and `Sight`. Its figures come into `fight.json` with it | `FightHarm` |
| **The states and the other abilities** | a new number in `FightAbility`, a row in the file, a field "until turn N" in `Fighter`; what they do to harm is one more `Times` | the rounding |
| **The opponent and bots that fight** | `MayPress`, which tells what may be pressed and why not | |
| **Every turned figure** | one line of `cluster/fight.json` | every test |

**Still to come before a big fight:** bots that fight against a real server, started by the owner. Only that figure proves anything.
