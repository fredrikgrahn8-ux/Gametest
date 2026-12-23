# Batch 31: disturbances from the thing's own numbers and the chosen way (D6) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** During a step of the silo something can happen, and it is the same every time: it follows from the silo's
own numbers and the way chosen, never from a die. It is shown in the steps panel before the step begins; when the work
reaches it, a countdown starts at the bottom right of the screen. The player answers with the one ability of the tool
in hand that answers it, or takes the consequence. Two disturbances, one per tool, so that batch 32 (D7) can be met:
**the lock counts toward an alarm** (the breaching tool's *Freeze the Counter* answers; unanswered, the alarm goes off
and is heard across the valley) and **the casing binds on the cut** (the cutting torch's *Cool the Cut* answers;
unanswered, the step is done over). The owner's sentence: *the lock starts counting toward an alarm; I answer with the
tool's ability, or the alarm goes off* (D6).

**Architecture:**
- **What exists today (batch 30, on this branch).** `Gametest.Logic.Work`: `WorkStep`, `JobStep` (fast/quiet/safe,
  `FastOre`), `WorkWay` (safe 0, quiet 1, fast 2), `JobProgress` (`StepsDone`, `TurnsIntoStep`, `Way`, `ChooseWay`
  keeping the share of the step, `WorkOneTurn`), `Silo` (four steps; `InReach` 350 cm), `WorkSignature.With`.
  `Cell.Work(turn)` counts each member's own `Job` (10 turns a second; a member adopted or taken up starts a fresh job,
  batch 27's Ruling 4), sets `WorkingStep` (what `Decide` adds to the signature), books fast's ore, and sends a
  `JobNow` (tag 22: StepsDone, TurnsIntoStep, Working, Pause, Way key 4, Ore key 5) when anything but the turns
  changes; `Finished` feeds the host's `work:` lines. Batch 30: `ToolAbility`, `ToolAbilities` (the owner's approved
  first-draft table), `Cell.TryUseAbility` (an `AbilityPress`; changes no state), `UseAbility`/`AbilityUsed` (tags
  23/24), the host's `ability:` lines, `AbilityText`, the ability bar (bottom right, −760/−16, −44/−16, font 20), keys
  2/3 and the pad's D-pad while work is held, the preset `silo-tools`. Wire version 19. The steps panel (right edge,
  font 18, offsets −130/200, 10 lines) and the centre stack (y 12 to 192) are full.
- **PR 31.1, the lock's countdown, end to end.** A pure table of disturbances in `Gametest.Logic.Work`
  (`Disturbance`, `Disturbances`, `SiloNumbers`, a per-member `DisturbanceWatch`), with one row: the lock. `Cell.Work`
  watches each member's step, sets off the alarm (a sound in the worker's signature for 60 s), and tells the client in
  three new `JobNow` fields (wire 20). `TryUseAbility` answers a counting disturbance. Pure words in `DisturbanceText`;
  the client adds the lines ahead to the steps panel and one line above the ability bar.
- **PR 31.2, the casing binds: the torch's disturbance.** A second row (step 1, the casing wall's number), its
  consequence (`JobProgress.StartStepOver`), and its words. No wire change.

**Tech Stack:** .NET 10, MessagePack, Godot 4.7.1 .NET, xUnit, Stryker.NET. No new package.

**Spec:** the roadmap `docs/superpowers/specs/2026-12-20-batches-21-37-roadmap.md` (on `main`), the row "31 | D6 |
disturbances from the thing's own numbers and the chosen way | 2" and "What the owner is asked" points 1 (the table of
the tools' abilities, whose "Answers" column this batch builds), 2 (the AI's first figures in one labelled table) and
5 (no locked path), approved by the owner on 20 December 2026. `docs/steps.md` D6 (the sentence above) and D7 (the
next batch: "I meet a disturbance my tool cannot answer"). Concept 3.8: "Disturbances. During a step something can
happen … The player answers with one of their eight abilities or takes the consequence. The disturbances belong to
the thing itself and to the chosen way, not to a die. A better chip shows more of them in advance"; "The kind gives
the steps, the thing gives the disturbances … the individual thing's own numbers … decide which disturbances come";
the example's step 3 (*Freeze the Counter*; "without it the alarm would have gone off"); rule 9 (no chance; the price
of a choice is shown in advance). The table: `docs/next-roadmap-proposals.md` section 2 (on `main`) and
`ToolAbilities`.

## Global Constraints

- **Branches.** PR 31.1 = Tasks 1–4 on `batch31/pr1-disturbances`, stacked on `batch30/pr1-abilities` (PR 30.1).
  PR 31.2 = Tasks 5–6 on `batch31/pr2-casing`, stacked on PR 31.1.
- **Each PR stands on its own and keeps the bot check green**, small and full form, every line as in PR 30.1. No bot
  works the silo; no bot preset changes; the bot check gains no line (Ruling 13).
- **Only D6.** No swap of tools in one press (D7), no progress in the thing (D8), no "do it all safely" (D9), no second
  hand (D10), no chip that shows more (concept 3.8; no chip exists), no cooldown, wear or charge drawn by an ability,
  no sound of the press. No `System.Random` and no clock but the server turn: a disturbance's start, length and
  consequence follow from the step's turns, the way and the silo's numbers.
- **The disturbances and the AI's first figures of 20 December 2026, one table** (labelled so in `Disturbances`' and
  `Silo`'s doc comments, in each PR body and in the report; the "answered by" column is the owner's approved first
  draft of the table, the rest the AI's):

  | Disturbance (`DisturbanceKind`) | PR | Step | Ways | Comes when (the silo's number) | Starts at | Countdown | Answered by | Unanswered |
  |---|---|---|---|---|---|---|---|---|
  | the lock counts toward an alarm (`LockCountdown` 1) | 31.1 | 2, bypass the lock | fast, safe | the lock is worn below 50 % (`LockWearPercent` 30) | half the step (`StartPercent` 50): fast 15 s, safe 45 s | 10 s | *Freeze the Counter* (breaching tool) | the alarm goes off: sound 1000 (heard to 1000 m) in the worker's signature for 60 s |
  | the casing binds on the cut (`CasingBinds` 2) | 31.2 | 1, break the casing | fast, safe | the casing's wall is 10 mm or more (`CasingWallMm` 12) | a quarter of the step (`StartPercent` 25): fast 10 s, safe 30 s | 10 s | *Cool the Cut* (cutting torch) | the step is done over from 0 s |

  Quiet wakes neither. Every countdown ends before its step does (lock: fast 250 of 300 turns, safe 550 of 900;
  casing: fast 200 of 400, safe 400 of 1200), pinned by a test. *Read the Lock* and *Brace* answer nothing in this
  batch (Ruling 5, question 3).
- **The wire, version 19 → 20** (`Protocol.Version`), PR 31.1 only. `JobNow` gains, after `Ore`:
  `[Key(6)] byte Disturbance = 0` (a `DisturbanceKind`: the disturbance of the current step that is counting, answered
  or went off; 0 none), `[Key(7)] byte DisturbancePhase = 0` (a `DisturbancePhase`: 0 ahead, 1 counting, 2 answered,
  3 went off), `[Key(8)] bool Alarm = false` (the member's alarm sounds). An older `JobNow` reads 0, 0, false. No new
  message; `UseAbility`, `AbilityUsed`, `PlayerState` (the ≤ 24-byte test stays exactly as it is), `HandOver`,
  `BackpackNow` and every other message are not touched. PR 31.2 changes no message and no version.
- **The cell server's log lines**, exactly (`<n>` the step counted from 1, `<way>` `WorkWays.Name`, `<name>`
  `DisturbanceText.Name`, `<ability>` `AbilityText.Name`):
  - comes: `disturbance: player <id>, step <n> of the silo, <way>: <DisturbanceText.Comes(kind)>, 10 s to answer`
    (`… step 2 of the silo, fast: the lock counts toward an alarm, 10 s to answer`);
  - gone by a change of way: `disturbance: player <id>, step <n> of the silo, <way>: <name> is gone`;
  - answered: `disturbance: player <id> answered <name> with <ability>` (`… answered the lock's countdown with Freeze
    the Counter`), after the batch 30 `ability:` line of the same press;
  - a heard press that does not answer the counting one: `disturbance: player <id>'s <ability> does not answer <name>`;
  - unanswered: `disturbance: player <id> did not answer <name>: <DisturbanceText.Consequence(kind, n)>`
    (`… the lock's countdown: the alarm goes off, heard to 1000 m for 60 s`; `… the binding casing: step 1 is done
    over`).
- **The new HUD:** one label, `disturbanceLine`, anchored bottom right (`AnchorLeft`/`AnchorRight`/`AnchorTop`/
  `AnchorBottom` 1, `OffsetLeft` −760, `OffsetRight` −16, `OffsetTop` −80, `OffsetBottom` −48, right-aligned, grows
  leftwards, font 20, `Modulate` orange), just above the ability bar; visible only within `JobText.ShowWithinCm` of the
  silo and when its text is not empty. The steps panel gains one or two lines below its ten (at most 12 × ~25 px =
  300 px of its 330); it ends at y ≈ 530 of 720, the new line starts at 640. Neither overlaps the work line, the
  channels panel (x ≤ 516) nor the bottom-left lines (x ≤ 516).
- **Unchanged:** the two-close frames (no silo: nothing shown); every committed preset file (no new preset; `silo-tools`
  serves both PRs); the bot check's lines, floors and standing faults; `PlayerState`; the steps' times, sounds and
  prices; the ledger (no booking is added); the save and the hand-over (Ruling 8); every older test, because a `Cell`
  watches disturbances only when `Disturbs` is set (Ruling 10).
- **Every build and test:** TDD; no `==` on floats in tests; no `System.Random`; no underscores in test names; strict
  build `dotnet build Gametest.slnx -warnaserror -p:TreatWarningsAsErrors=true -p:EnableNETAnalyzers=true
  -p:AnalysisLevel=latest-recommended -p:EnforceCodeStyleInBuild=true` with 0 warnings; coverage ≥ 80 %; Stryker ≥
  80 % on the changed `Gametest.Logic` files (31.1: `Work/Disturbance.cs`, `Work/Disturbances.cs`,
  `Work/DisturbanceWatch.cs`, `Work/SiloNumbers.cs`, `Work/Silo.cs`, `Work/WorkSignature.cs`,
  `Things/ToolAbilities.cs`; 31.2: `Work/Disturbances.cs`, `Work/SiloNumbers.cs`, `Work/Silo.cs`,
  `Work/JobProgress.cs`; the enums have no mutants), with a temporary config whose `mutate` is limited to them (never
  committed).
- **No locked path** is touched: not `.github/`, `.claude/`, `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`,
  `sentences/`, `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`, `bank/`,
  `Directory.Build.*`, `.editorconfig`, `*.globalconfig`. None is needed: the silo's numbers are code, as its steps
  are. If one turns out to be needed, the PR stops there and asks. Never `git add -A`; every commit names its paths.
- **Each PR body** starts with `## What the owner plays, and answers` (numbered Given/When/Then sentences and a fenced
  reply form ending with a figures line). The sentences are below Tasks 4 and 6.

## Review Focus

1. **No chance, and the same every time.** Whether a disturbance comes, when it starts and when it goes off are pure
   functions of the step, the way, the silo's numbers and the turns into the step; two cells given the same turns
   send the same messages (Task 1, `TheSameTurnsGiveTheSameDisturbance`; Task 2, `TwoCellsDisturbAlike`).
2. **The countdown lives in the step's turns**: letting go of F, walking or stepping out of reach pauses it with the
   step; it never runs on a turn the step does not (Task 2, `LettingGoPausesTheCountdown`).
3. **An answer counts only for the disturbance counting now**, only with its own ability, only within the silo's reach;
   a press before it starts, after it is settled, with the other ability or the other tool, does nothing but log
   (Task 2, `OnlyFreezeTheCounterAnswersTheLock`, `APressBeforeItStartsIsNoAnswer`).
4. **A change of way is fair both ways**: to quiet ends a countdown ("gone"), back resumes it where the share says; a
   change that carries a counting step past its end sets it off; one that jumps past it without counting does not
   (Task 1, `ChangingWayWhileCounting`; Task 2, `QuietEndsTheCountdown`).
5. **Nothing else moves**: without `Disturbs` every message, signature and log of a cell are as in batch 30 (Task 2,
   `WithoutDisturbsNothingChanges`); the casing's step-over in 31.2 keeps the silo's ore and books nothing (Task 5).

## Rulings (the AI's, recorded for the owner's morning report)

1. **Two disturbances, one per tool, in the fast and the safe way, none in quiet.** The lock's countdown (step 2,
   answered only by the breaching tool) is the owner's sentence; the binding casing (step 1, answered only by the
   cutting torch) is the one D7's sentence needs ("a disturbance my tool cannot answer"). Quiet is the way that wakes
   nothing: it already pays in minutes. *If wrong:* one row each in `Disturbances`: other steps, other ways, a third
   ("pressure rising" on the vessel, the table's other torch answer).
2. **The thing's own numbers decide whether one comes.** The silo gets `SiloNumbers` (the AI's first figures): the
   lock is worn 30 %, and a lock worn to half or more has a dead alarm; the casing's wall is 12 mm, and a wall of 10 mm
   or more binds on the cut. Today's one silo has both; the rule is pinned with other numbers in tests, so a silo with
   another recipe later meets other disturbances. *If wrong:* the two thresholds, or other numbers (age, material).
3. **When: a fixed share of the step; how long: 10 s; both in the step's own turns.** It starts at half the lock and a
   quarter of the casing in the way worked, and goes off 10 s of work later; letting go, walking, out of reach or
   downed pause it with the step (concept 3.8: "the step stays where it was"). *If wrong:* question 2; the shares and
   the 10 s are three figures.
4. **Once per step.** Answered or gone off, it does not come again in that step, whatever the way; the next step is
   watched fresh. *If wrong:* a disturbance that comes back after a step-over.
5. **Answering: the named ability, while it counts, within the silo's reach; it ends the disturbance.** *Freeze the
   Counter* answers the lock, *Cool the Cut* the casing; the step goes on. Every other press is heard as in batch 30
   and logged "does not answer"; a press before it starts does nothing (no pre-emption). *Read the Lock* and *Brace*
   answer nothing yet. *If wrong:* question 3.
6. **The consequences, minimal and testable.** The lock: the alarm goes off — a sound of 1000 (heard to 1000 m) in the
   worker's own signature for 60 s, so the valley buoy, 100 m from the silo, hears what it did not hear of a safe or
   quiet lock, and the ridge buoy (2.3 km) does not; the step goes on. The cell has no signature of its own for the
   silo, so the alarm goes with the one who set it off (the buoys cannot tell 3 m apart; walking off with it is a
   simplification). The casing: the cut is lost — the step's turns go back to 0. Neither touches the ore or the ledger.
   *If wrong:* question 4.
7. **A change of way keeps the share (batch 28) and the watch follows it.** To quiet: a counting disturbance is gone
   (logged); back: it counts again from where the share puts it. A change carrying a counting step to or past its end
   sets it off; one jumping past without having counted does not. *If wrong:* the change of way locked while counting.
8. **A hand-over or a replacement starts fresh:** job, watch and alarm (batch 27's Ruling 4; D8 moves the progress into
   the thing). An alarm sounding at a hand-over falls silent. *If wrong:* the alarm in `HandOver` (a wire change).
9. **The wire changes once (version 20): three `JobNow` fields**, sent when they change, as the rest. The client
   reckons the seconds left from the step's turns and the table, as it reckons the step's seconds. No new message: the
   answer comes back as the `AbilityUsed` of batch 30 and the next `JobNow`. *If wrong:* a `Disturbed` message.
10. **A cell watches only when told: `Cell.Disturbs` (init, false).** The cell server sets it with `Silo`
    (`Program.cs`: `Disturbs = preset.Silo`); the bots' cells have no silo. Every older test builds `new Cell { Silo =
    true }` and runs fast through the lock, so it stays as it is. *If wrong:* the flag dropped and the old timelines
    rewritten with the alarm in them.
11. **Shown in advance, to everyone.** The steps panel names the next step's disturbance in the chosen way, what it
    comes from, when, what answers it and the price (rule 9); the countdown, the answer and the consequence show just
    above the two buttons that answer. No chip exists to show more. *If wrong:* question 1.
12. **The log names every change**, as `work:` names steps: the lines of the Global Constraints.
13. **The bots need nothing, and the bot check gains no line.** No bot works the silo; a line would always read 0.
    *If wrong:* a working bot, after D9.
14. **The split.** 31.1 is the owner's sentence whole (the lock: shown ahead, counting, answered or the alarm) and can
    be approved alone; 31.2 adds the torch's disturbance, which only makes sense once the first one works.

---

## PR 31.1: the lock counts toward an alarm (`batch31/pr1-disturbances`)

### Task 1: the table of disturbances and the watch (pure, Logic)

**Files:**
- Create: `src/Gametest.Logic/Work/DisturbanceKind.cs` (with `DisturbancePhase`, `DisturbanceChange`),
  `Disturbance.cs`, `Disturbances.cs`, `DisturbanceWatch.cs`, `SiloNumbers.cs`
- Modify: `src/Gametest.Logic/Work/Silo.cs` (`Numbers`; the figures table), `WorkSignature.cs` (the alarm),
  `src/Gametest.Logic/Things/ToolAbilities.cs` (`ToolOf`)
- Test: create `tests/Gametest.Logic.Tests/Work/DisturbancesTests.cs`, `DisturbanceWatchTests.cs`; modify
  `WorkSignatureTests.cs`, `SiloTests.cs`, `tests/Gametest.Logic.Tests/Things/ToolAbilitiesTests.cs`

**Interfaces:**
- Produces:
  - `public enum DisturbanceKind : byte { None = 0, LockCountdown = 1 }`;
    `public enum DisturbancePhase : byte { Ahead = 0, Counting = 1, Answered = 2, WentOff = 3 }`;
    `public enum DisturbanceChange : byte { None = 0, Came = 1, Gone = 2, WentOff = 3 }`.
  - `public sealed record SiloNumbers(int LockWearPercent)` — 0 to 100, else `ArgumentOutOfRangeException`.
    `Silo.Numbers { get; } = new(30)`.
  - `public sealed record Disturbance(DisturbanceKind Kind, int Step, IReadOnlyList<WorkWay> Ways, int StartPercent,
    int CountdownSeconds, ToolAbility Answer)` — validated in the property initialisers as `JobStep` is: `Kind` not
    `None`, `Step` ≥ 0, `Ways` not empty, `StartPercent` 1 to 99, `CountdownSeconds` ≥ 1, `Answer` not `None`.
    `public int StartTurn(int stepSeconds, int turnsPerSecond)` = `stepSeconds * turnsPerSecond * StartPercent / 100`
    (integer); `public int EndTurn(int stepSeconds, int turnsPerSecond)` = start + `CountdownSeconds * turnsPerSecond`;
    both throw for `turnsPerSecond` < 1 or `stepSeconds` < 1.
  - `public static class Disturbances`: `public const int CountdownSeconds = 10; AlarmSeconds = 60; AlarmSound = 1000;
    LockAlarmDeadFromWearPercent = 50;` `public static IReadOnlyList<Disturbance> Of(SiloNumbers numbers)` — the lock
    row (step index 1, ways [fast, safe], 50 %, 10 s, `FreezeTheCounter`) when `LockWearPercent` <
    `LockAlarmDeadFromWearPercent`, else none; `public static Disturbance? In(int stepIndex, WorkWay way, SiloNumbers
    numbers)` — the row of that step listing that way, else null (any step index, never throws);
    `public static Disturbance? ForSilo(int stepIndex, WorkWay way)` = `In(…, Silo.Numbers)`.
  - `public sealed class DisturbanceWatch` (one member's current step):
    - `Phase` (starts `Ahead`), `Kind` (`None` while `Ahead`, else the kind seen counting).
    - `public DisturbanceChange See(Disturbance? now, int turnsIntoStep, int stepSeconds, int turnsPerSecond)`: when
      `Phase` is `Answered` or `WentOff`, nothing changes (`None`). Else, with `now` null or `turnsIntoStep` < start:
      `Ahead`, `Kind` `None`, returning `Gone` if it was `Counting`, else `None`. Start ≤ turns < end: `Counting`,
      `Kind` = `now.Kind`, returning `Came` if it was not `Counting`. Turns ≥ end: `WentOff` returning `WentOff` if it
      was `Counting`; else `Ahead`, `None` (jumped past by a change of way, Ruling 7).
    - `public bool Answer(ToolAbility ability)`: when `Counting` and `ability` is the answer of the disturbance last
      seen → `Answered`, true; else false, nothing changes.
    - `public void NextStep()`: `Ahead`, `Kind` `None`.
  - `ToolAbilities.ToolOf(ToolAbility ability)` → `Tool` for the breaching tool's two, `Torch` for the torch's,
    `ArgumentOutOfRangeException` for `None` or another value.
  - `WorkSignature.With(ChannelStrengths feet, WorkStep? step, int alarmSound)`: as the two-argument one, the sound the
    largest of the feet's, the step's and `alarmSound` (≥ 0, else `ArgumentOutOfRangeException`); the two-argument one
    calls it with 0.

- [ ] **Step 1: Write the failing tests.**
  - `DisturbancesTests`: `TheLockCountsInFastAndSafe` (`ForSilo(1, Fast)` and `(1, Safe)` are the lock with
    `FreezeTheCounter`; `(1, Quiet)` null); `NoOtherStepIsDisturbedYet` (steps 0, 2, 3, −1, 4 in every way: null);
    `AWornLockHasADeadAlarm` (`In(1, Fast, new(49))` the lock; `new(50)`, `new(100)` null; `new(0)` the lock);
    `TheLockStartsAtHalfTheStep` (fast: start 150, end 250 turns at 10 a second; safe 450, 550);
    `EveryCountdownEndsBeforeItsStep` (for every row of `Of(Silo.Numbers)` and each of its ways, `EndTurn` <
    `Silo.Steps[Step].In(way).Turns(10)`); `TheSameTurnsGiveTheSameDisturbance` (two calls equal);
    `ADisturbanceIsChecked` (each bad field of the record throws; `StartTurn` with 0 turns a second throws);
    `SiloNumbersAreChecked` (−1 and 101 throw).
  - `DisturbanceWatchTests` (the lock, fast, step 30 s, 10 a second): `ItComesAtTheStart` (turns 149: `Ahead`, `None`;
    150: `Came`, `Counting`, `LockCountdown`; 151: `None`, still counting); `ItGoesOffAtTheEnd` (249 counting, 250
    `WentOff`; 251 and a null disturbance after: `None`, still `WentOff`); `AnAnswerEndsIt` (`Answer(FreezeTheCounter)`
    at 200 true, `Answered`; 250 `None`); `OnlyItsAbilityAnswers` (`ReadTheLock`, `CoolTheCut`, `Brace`, `None`:
    false); `APressBeforeItStartsIsNoAnswer` (at 100: false, still `Ahead`); `QuietEndsIt` (counting, then null:
    `Gone`, `Ahead`); `ChangingWayWhileCounting` (counting at 160 fast, then safe turns 480 — the share kept: `None`,
    counting; then safe 550: `WentOff`); `JumpingPastIsNotGoingOff` (`Ahead`, then turns 260 with the lock: `None`,
    `Ahead`);
    `NextStepStartsFresh` (after `WentOff`, `NextStep`: `Ahead`, `None`, and it can come again).
  - `WorkSignatureTests`: `TheAlarmIsLouderThanTheStep` (step sound 20, alarm 1000: 1000; alarm 0: 20; heat, light
    and vibration as before); `ANegativeAlarmThrows`.
  - `SiloTests`: `TheSilosLockIsWornThirtyPercent`. `ToolAbilitiesTests`: `EachAbilityKnowsItsTool`.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Logic.Tests --filter
  "FullyQualifiedName~Disturbance|FullyQualifiedName~WorkSignature|FullyQualifiedName~Silo|FullyQualifiedName~ToolAbilities"`.
- [ ] **Step 3: Implement** the signatures above.
- [ ] **Step 4: Run all test projects, the strict build, and Stryker** on the seven Logic files (temporary config).
  Expected: green, 0 warnings, ≥ 80 %.
- [ ] **Step 5: Commit** "The silo's lock counts toward an alarm, from its wear and the way, at half the step".

### Task 2: the wire, and the cell watches, answers and sets off the alarm

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (version 20; `JobNow` keys 6–8 and its doc comment),
  `src/Gametest.Rules/Cell.cs`, `src/Gametest.CellServer/Program.cs` (`Disturbs = preset.Silo`)
- Test: modify `tests/Gametest.Rules.Tests/Protocol/CodecTests.cs`, `SavingCodecTests.cs`; create
  `tests/Gametest.Rules.Tests/CellDisturbanceTests.cs`

**Interfaces:**
- Consumes: Task 1.
- Produces:
  - The wire of the Global Constraints.
  - `Cell`: `public bool Disturbs { get; init; }`; `public SiloNumbers SiloNumbers { get; init; } = Silo.Numbers;`
    (the silo's own numbers; only tests set others); `public IReadOnlyList<(int PlayerId, int Step, WorkWay Way,
    DisturbanceKind Kind, DisturbanceChange Change)> Disturbed { get; }` — the changes of the last counting `Work`
    call, in member order (`Step` counted from 1), empty after a call that did not count, as `Finished`.
  - `Member` gains `DisturbanceWatch Watch` (new) and `uint AlarmUntil` (0). `Work(turn)`, per member, after the work
    turn as today: when that turn finished a step, `Watch.NextStep()`; then, with `Disturbs` and the job not done,
    `Watch.See(Disturbances.In(StepsDone, Way, SiloNumbers), TurnsIntoStep, Silo.Steps[StepsDone].In(Way).Seconds,
    ServerTurnsPerSecond)` (without `Disturbs`, no call). `WentOff` of `LockCountdown`: `AlarmUntil = turn +
    AlarmSeconds * ServerTurnsPerSecond`. Every change but `None` goes in `Disturbed`. `JobOf` fills key 6 with
    `Watch.Kind`, 7 with `Watch.Phase`, 8 with `turn < AlarmUntil` (the last `Work` turn), so a change of any of them
    sends a `JobNow` (the comparison ignores only the turns, as today).
  - `Decide`: `WorkSignature.With(feet, member.WorkingStep, Turn < member.AlarmUntil ? Disturbances.AlarmSound : 0)`.
  - `AbilityPress` gains `DisturbanceKind Counting = DisturbanceKind.None` (the member's counting disturbance at a
    heard press) and `bool Answered = false`. `TryUseAbility`, for a heard press (refusal `None`) of a member whose
    watch is `Counting`: `Counting` = its kind; `Answered` = within `Silo.InReach` and `Watch.Answer(ability)`.
    Its doc comment no longer says "changes no state". A refused press never answers.
  - `Release`, `SaveOf`, `Adopt` and the take-up unchanged: a new `Member` has a fresh watch and no alarm (Ruling 8).
- `CellHost`: after the `work:` lines, one line per `Disturbed` entry (comes, gone, went off; Global Constraints); in
  the `UseAbility` branch, after the `ability:` line of a heard press, the answered line, or the "does not answer"
  line when `Counting` is not `None` and not `Answered`. (The words are Task 3's; until then the host uses the enum
  names, and Task 3 changes the calls. Or do Task 3 first: both orders build.)

- [ ] **Step 1: Write the failing tests.**
  - `CodecTests`: `ProtocolVersionIsTwenty` (replaces `ProtocolVersionIsNineteen`); `AJobNowWithADisturbanceRoundTrips
    AndAnOlderOneReadsNone` (`new JobNow(1, 150, true, 0, 2, 1000, 1, 1, true)` round trips as `IMessage` with all nine
    fields; the six-field array of today's test reads 0, 0, false). `SavingCodecTests`: `TheProtocolVersionIsStillTwenty`
    (replaces `…StillNineteen`). `PlayerState`'s size test unchanged.
  - `CellDisturbanceTests` (helpers as `CellWorkTests`: `new Cell { Silo = true, Disturbs = true }`, member 1 at x
    −110 000, z 0, a state each turn, `Work` then `Tick`; fast unless named; step 2 runs turns 401–700):
    - `TheLockCountsAtHalfTheStep`: `Disturbed` at 550 is `(1, 2, Fast, LockCountdown, Came)`; the `JobNow` of 550 has
      kind 1, phase 1; none at 549.
    - `UnansweredTheAlarmGoesOff`: at 650 `(…, WentOff)`; the `JobNow` has phase 3 and `Alarm` true; the tick of 700
      has own sound 1000 and the valley buoy (`Buoy.Test`) hears; the ridge buoy does not; at 1249 the alarm still
      sounds, at 1250 a `JobNow` with `Alarm` false and the sound back to the step's (or the feet's).
    - `TheStepGoesOnUnderTheAlarm`: step 2 still ends at 700, step 3 at 1000 with its 100 ore, as without `Disturbs`.
    - `FreezeTheCounterAnswers`: the breaching tool in the tool hand (helpers of `CellAbilityTests`); at 600
      `TryUseAbility(1, tool, 1)` is heard with `Counting` `LockCountdown`, `Answered` true; the `JobNow` of 601 has
      phase 2; nothing at 650; no alarm ever; own sound stays 20.
    - `OnlyFreezeTheCounterAnswersTheLock`: slot 2 (*Read the Lock*) at 600: heard, `Counting` set, `Answered` false;
      the torch in hand, slot 1 (*Cool the Cut*): the same; the alarm goes off at 650.
    - `APressBeforeItStartsIsNoAnswer`: slot 1 at 500: heard, `Counting` `None`; it comes at 550 and goes off at 650.
    - `OutOfReachIsNoAnswer`: counting, the member steps to x −110 000, z 1000 (out of reach, work paused), slot 1:
      `Answered` false; back in reach, slot 1: answered.
    - `LettingGoPausesTheCountdown`: working to 600 (counting, 50 turns in), not working 601–900, working again: it
      goes off at turn 950, not 650; no change is logged while let go.
    - `QuietEndsTheCountdown`: counting at 600, way quiet at 601: `(…, Quiet, LockCountdown, Gone)`, phase 0, kind 0;
      back to fast later: it counts again (`Came`) where the share puts it.
    - `SafeCountsAtFortyFiveSeconds`: worked safe from the start (casing 1200 turns), `Came` at 1650, `WentOff` at
      1750.
    - `WithoutDisturbsNothingChanges`: a cell without `Disturbs` run fast to 1300 sends exactly the `JobNow`s of
      `CellWorkTests.TheFourStepsFollowInOrder` (keys 6–8 zero), `Disturbed` always empty, no alarm.
    - `TwoCellsDisturbAlike`: two cells given the same states and turns send equal `JobNow`s and `Disturbed`.
    - `AnAdoptedMemberStartsWithoutTheAlarm`: alarm sounding at 700, released and adopted by a second `Disturbs` cell:
      `JobOf` phase 0, `Alarm` false; its signature without the alarm.
    - `AWornLockHasNoAlarm`: a cell with `SiloNumbers = new(60)` run fast to 1000: `Disturbed` empty, phase 0 always.
    - `ANonMemberPressesNothing`: `TryUseAbility(9, …)` null; `Disturbed` names only members.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~Codec|FullyQualifiedName~CellDisturbance"`.
- [ ] **Step 3: Implement** `Messages.cs`, `Cell`, `Program.cs`, then the host's lines.
- [ ] **Step 4: Run all test projects and the strict build** (with the client and the bots; every older `Cell*Tests`
  passes unchanged). Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The cell watches the lock's countdown, hears Freeze the Counter, and sets off the alarm".

### Task 3: the words (pure)

**Files:**
- Create: `src/Gametest.Rules/DisturbanceText.cs`
- Modify: `src/Gametest.CellServer/CellHost.cs` (the words in the lines)
- Test: create `tests/Gametest.Rules.Tests/DisturbanceTextTests.cs`

**Interfaces:**
- Produces `public static class DisturbanceText` (invariant culture):
  - `Name(DisturbanceKind)` — `the lock's countdown`; `Comes(kind)` — `the lock counts toward an alarm`; `Cause(kind)`
    — `the lock is worn 30 %` (from `Silo.Numbers`); `Price(kind, int step)` — `the alarm goes off` (the panel's
    short form); `Consequence(kind, int step)` — `Price` and, for the lock, `, heard to 1000 m for 60 s` (metres
    `Sensing.ReachCm(AlarmSound, 100) / 100`; the log's form); `None` or another value throws
    `ArgumentOutOfRangeException`.
  - `Ahead(int stepsDone, WorkWay way)` — the panel's lines for the next step in that way: none when `stepsDone` ≥ 4;
    with no disturbance one line `step <n>, <way>: nothing disturbs it`; with one, two lines: `step <n>, <way>:
    <Comes> at <start s> s (<Cause>)` and `<countdown> s to answer: <ability> (<tool>), or <Price>`
    (`step 2, fast: the lock counts toward an alarm at 15 s (the lock is worn 30 %)`; `10 s to answer: Freeze the
    Counter (breaching tool), or the alarm goes off`). Start seconds = `StartTurn / 10`.
  - `SecondsLeft(int endTurn, int turnsIntoStep, bool working, long msSince)` — `(endTurn − turnsIntoStep) × 100 ms`,
    less `msSince` when working, rounded up to whole seconds, clamped to 0 … `Disturbances.CountdownSeconds`.
  - `Line(DisturbanceKind kind, DisturbancePhase phase, int? secondsLeft, bool alarm)` — counting: `<Comes>: <s> s ·
    answer: <ability>` (no `: <s> s` when `secondsLeft` is null); answered: `<Name> answered with <ability>`; went off
    with the alarm sounding: `the alarm sounds, heard to 1000 m`; went off, silent: `the alarm went off`; ahead with
    the alarm sounding: `the alarm sounds, heard to 1000 m`; ahead: empty.
- `CellHost` uses `Name`, `Comes` and `Consequence` in the lines of the Global Constraints.

- [ ] **Step 1: Write the failing tests.** `TheLocksWords` (`Name`, `Comes`, `Cause`, `Price`, `Consequence`, exactly); `NoneHasNoWords`;
  `TheLockIsShownAheadInFastAndSafe` (`Ahead(1, Fast)` and `(1, Safe)` exactly, safe "at 45 s"); `QuietIsQuiet`
  (`Ahead(1, Quiet)` = [`step 2, quiet: nothing disturbs it`]); `TheCasingIsNotDisturbedYet` (`Ahead(0, Fast)` one
  line); `AnOpenSiloHasNothingAhead` (`Ahead(4, Fast)` empty); `SecondsLeftCountDown` (end 250, turns 150 → 10; 241 →
  1; 249, working, 50 ms → 1; 250 → 0; 240, not working, 5000 ms → 1); `TheLineFollowsThePhase` (each phase and alarm
  case exactly; null seconds omits them); `EveryAheadLineFitsThePanel` (for every step and way, no line
  longer than 84 characters, the longest line of today's panel, `3. release the vessel · 165 s · …, a tenth`; the
  longest ahead line is 78; Task 4's frames confirm).
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  FullyQualifiedName~DisturbanceText`.
- [ ] **Step 3: Implement**, then the host's words.
- [ ] **Step 4: Run all test projects and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The words for the lock's countdown, ahead, counting, answered and gone off".

### Task 4: the client shows it ahead and counting

**Files:**
- Modify: `client/Match.cs`

**Interfaces:**
- Consumes: Tasks 2 and 3.
- `Match.cs`:
  - `disturbanceLine` as the Global Constraints say, added to the HUD beside `abilityBar`, hidden where the HUD is
    hidden and reset in `OnWelcome`.
  - `ShowJob`: the steps panel is `JobText.Steps(…)` followed by `DisturbanceText.Ahead(stepsDone, wayWanted)` (the
    way asked for, as the panel's other lines). The line: `kind`/`phase`/`alarm` from the newest `JobNow` (0, 0, false
    before one); when counting, `end` = `Disturbances.ForSilo(stepsDone, serverWay)?.EndTurn(stepSeconds, 10)` and
    `DisturbanceText.SecondsLeft(end, turns, working, msSince)`, else null; shown when not empty. When
    `Line(kind, phase, null, alarm)` changes, print `match: disturbance <that text>` (`match: disturbance none` when it
    empties).
- No test project reads `Match.cs`; the scratch runs and the strict build with the client check it.

- [ ] **Step 1: Implement** (no new unit test: every rule the client applies is Task 3's).
- [ ] **Step 2: Run all test projects and the strict build** (with the client). Expected: green, 0 warnings.
- [ ] **Step 3: Commit** "The steps panel names the lock's countdown ahead, and a line above the buttons counts it".

**The controller then, not an implementer** (on the AI's own isolated network, never while the owner plays):
- runs the bot check, small form, and the full form once: green, every line as in PR 30.1;
- draws the two-close frames: byte-identical; checks coverage;
- draws three scratch runs of `silo-tools` with scratch timelines (not committed), 60 frames a second, a fresh ledger
  each (the frame numbers are a guide; the controller sets them from the first run's log): `pick_up` twice, `hand`
  (the breaching tool), `way` twice (fast), `work` held from about frame 600:
  - A, answered: checkpoint before the work (the panel's last lines `step 1, fast: nothing disturbs it`), at step 2's
    start (`step 2, fast: the lock counts toward an alarm at 15 s (the lock is worn 30 %)` and its second line), at
    about 20 s into the lock (`the lock counts toward an alarm: 5 s · answer: Freeze the Counter`), `ability_1`, then
    (`the lock's countdown answered with Freeze the Counter`) and after step 2 (no alarm; the sensor line: the valley
    buoy does not hear); the log's `disturbance:` came and answered lines;
  - B, unanswered: as A without the press, `ability_2` once while counting: checkpoints at 26 s into the lock (`the
    alarm sounds, heard to 1000 m`; "The valley buoy hears you"), and 70 s after it went off (silent, the buoy does
    not hear); the log's came, "does not answer" and went-off lines;
  - C, quiet: `way` once (quiet) before step 2: the panel says `step 2, quiet: nothing disturbs it`, no `disturbance:`
    line while the lock is worked for 60 s;
  the frames and log lines go in the PR body; the new line overlaps neither the steps panel, the ability bar nor the
  bottom-left lines at 1280 × 720, and the longest panel line stays inside the window;
- opens PR 31.1 with the body below.

**The PR body opens with "What the owner plays, and answers":**

1. *Given* `tools/play.ps1 <this pull request> -Preset silo-tools`, I press **E** twice, **H** (the breaching tool),
   and **Q** twice (fast), *when* I read the steps panel, *then* its last line says "step 1, fast: nothing disturbs it".
2. *Given* that, *when* I hold **F** until step 1 is done (40 s), *then* the panel says "step 2, fast: the lock counts
   toward an alarm at 15 s (the lock is worn 30 %)" and "10 s to answer: Freeze the Counter (breaching tool), or the
   alarm goes off".
3. *Given* that, *when* I hold **F** on, *then* 15 s into the lock the line above the buttons says "the lock counts
   toward an alarm: 10 s · answer: Freeze the Counter" and counts down; when I let go it stops, and goes on when I hold
   again.
4. *Given* the countdown, *when* I press **2**, *then* the line says "the lock's countdown answered with Freeze the
   Counter", the log says "disturbance: player 1 answered the lock's countdown with Freeze the Counter", the lock is
   done at 30 s, and no alarm sounds.
5. *Given* the same again, *when* I press **3** (Read the Lock) and let it run out, *then* the log says it "does not
   answer the lock's countdown", and at 25 s the line says "the alarm sounds, heard to 1000 m" and the top line says
   "The valley buoy hears you" for a minute, though the lock itself is heard only to 20 m: the lock starts counting
   toward an alarm; I answer with the tool's ability, or the alarm goes off.
6. *Given* the silo, *when* I choose quiet for step 2, *then* the panel says "step 2, quiet: nothing disturbs it", and
   nothing counts while I work it.
7. *Given* this pull request's code, *when* I start the bot check (`tools/bot-check.sh`) and it ends, *then* every line
   reads as in batch 30's pull request, and the last line is `bot check: green`.

Reply form, pasted as a comment:

```
1. holds / does not hold: …
2. holds / does not hold: …
3. holds / does not hold: …
4. holds / does not hold: …
5. holds / does not hold: …
6. holds / does not hold: …
7. holds / does not hold: …
The figures feel: … (the lock's alarm at half the step, fast and safe, not quiet; 10 s to answer; dead from 50 % wear, the silo's lock 30 %; the alarm heard to 1000 m for 60 s; shown ahead in the panel)
```

Below the sentences: the scratch frames, the `disturbance:` lines of the log, the table of disturbances and figures
(labelled the AI's first figures of 20 December 2026, its "answered by" column the owner's approved first draft),
the Rulings, the questions, and "No locked path; nothing to approve."

---

## PR 31.2: the casing binds on the cut (`batch31/pr2-casing`)

### Task 5: the second row, its number and its consequence (Logic and the cell)

**Files:**
- Modify: `src/Gametest.Logic/Work/DisturbanceKind.cs` (`CasingBinds = 2`), `SiloNumbers.cs` (`CasingWallMm`),
  `Silo.cs` (`Numbers = new(30, 12)`; the table), `Disturbances.cs` (the row; `CasingBindsFromWallMm = 10`),
  `JobProgress.cs` (`StartStepOver`), `src/Gametest.Rules/Cell.cs`
- Test: modify `tests/Gametest.Logic.Tests/Work/DisturbancesTests.cs`, `JobProgressTests.cs`, `SiloTests.cs`,
  `tests/Gametest.Rules.Tests/CellDisturbanceTests.cs`

**Interfaces:**
- Produces:
  - `SiloNumbers(int LockWearPercent, int CasingWallMm)` — the wall ≥ 1, else `ArgumentOutOfRangeException`.
  - `Disturbances.Of`: also the casing row (step index 0, ways [fast, safe], 25 %, 10 s, `CoolTheCut`) when
    `CasingWallMm` ≥ `CasingBindsFromWallMm`; rows in step order.
  - `JobProgress.StartStepOver()`: `TurnsIntoStep` = 0; steps done, way and done unchanged.
  - `Cell.Work`: `WentOff` of `CasingBinds` calls `Job.StartStepOver()` (no alarm, no ore, no booking).
- Task 1's `NoOtherStepIsDisturbedYet` becomes `TheVesselAndTheLiftAreNotDisturbed` (steps 2 and 3, −1, 4); every
  other 31.1 test of the lock passes unchanged. Task 2's lock tests would now meet the casing first, so
  `CellDisturbanceTests`' helper builds its cell with `SiloNumbers = new(30, 1)` (a 1 mm wall does not bind): the only
  changed line of a 31.1 test, ruled here; the new casing tests use the silo's own numbers.

- [ ] **Step 1: Write the failing tests.**
  - `DisturbancesTests`: `TheCasingBindsInFastAndSafe` (`ForSilo(0, Fast)`/`(0, Safe)` the casing with `CoolTheCut`;
    `(0, Quiet)` null); `AThinWallDoesNotBind` (`In(0, Fast, new(30, 9))` null; `new(30, 10)` the casing);
    `TheCasingStartsAtAQuarter` (fast 100 → 200 of 400 turns; safe 300 → 400 of 1200);
    `EveryCountdownEndsBeforeItsStep` passes unchanged with two rows; `EachToolAnswersOne` (the lock's answer's
    `ToolOf` is `Tool`, the casing's `Torch`). `SiloTests`: `TheSilosCasingWallIsTwelveMillimetres`.
  - `JobProgressTests`: `StartingOverKeepsTheStepAndTheWay`.
  - `CellDisturbanceTests`: `TheCasingBindsAtAQuarter` (fast from turn 1: `Came` at 100); `UnansweredTheCutIsLost`
    (`WentOff` at 200, `JobOf` turns 0, phase 3; the casing done at 600, not 400; the silo's ore and `OreLosses`
    unchanged; no alarm); `CoolTheCutAnswers` (the torch in hand, slot 1 at 150: answered; done at 400);
    `TheBreachingToolCannotAnswerTheCasing` (the breaching tool in hand, slots 1 and 2 at 150: heard, `Counting`
    `CasingBinds`, not answered; gone off at 200); `TheTorchCannotAnswerTheLock` (the lock counting, the torch's two:
    not answered); `TheCasingThenTheLock` (fast, nothing answered: casing `Came` 100, `WentOff` 200, done 600; lock
    `Came` 750, `WentOff` 850).
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Logic.Tests --filter
  "FullyQualifiedName~Disturbances|FullyQualifiedName~JobProgress|FullyQualifiedName~Silo"` and `dotnet test
  tests/Gametest.Rules.Tests --filter FullyQualifiedName~CellDisturbance`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all test projects, the strict build, and Stryker** on the four Logic files. Expected: green, 0
  warnings, ≥ 80 %.
- [ ] **Step 5: Commit** "The casing binds on the cut from its wall, and unanswered the step is done over".

### Task 6: the casing's words

**Files:**
- Modify: `src/Gametest.Rules/DisturbanceText.cs`
- Test: modify `tests/Gametest.Rules.Tests/DisturbanceTextTests.cs`

**Interfaces:**
- `Name(CasingBinds)` = `the binding casing`; `Comes` = `the casing binds on the cut`; `Cause` = `the casing's wall is
  12 mm` (from `Silo.Numbers`); `Price` and `Consequence(CasingBinds, n)` = `step <n> is done over`. `Line` for the casing: went
  off = `the casing bound: the step is done over` (no alarm wording); the rest as for the lock.
- `Ahead(0, Fast)` = [`step 1, fast: the casing binds on the cut at 10 s (the casing's wall is 12 mm)`, `10 s to answer:
  Cool the Cut (cutting torch), or step 1 is done over`]. The client needs no change.

- [ ] **Step 1: Write the failing tests.** `TheCasingsWords`; `TheCasingIsShownAheadInFastAndSafe` (safe "at 30 s");
  `TheCasingIsNotDisturbedYet` becomes `QuietCasingIsQuiet`; `TheLineFollowsThePhase` gains the casing's cases;
  `EveryAheadLineFitsThePanel` passes unchanged.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  FullyQualifiedName~DisturbanceText`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all test projects and the strict build** (with the client). Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The words for the binding casing, ahead and on the line".

**The controller then:** the bot check (small form, and full once: every line as in PR 31.1); the two-close frames
byte-identical; coverage; two scratch runs of `silo-tools` (fast from the start):
- A, the wrong tool: the breaching tool in hand; checkpoints before the work (`step 1, fast: the casing binds on the
  cut at 10 s (the casing's wall is 12 mm)`), at 15 s (`the casing binds on the cut: 5 s · answer: Cool the Cut`),
  `ability_1` (Freeze the Counter) at 15 s, at 21 s (`the casing bound: the step is done over`, the work line back near
  0 s); step 1 done at about 60 s of work; the log's came, "does not answer" and went-off lines;
- B, the right tool: `hand` twice more before the work (the cutting torch), `ability_1` (Cool the Cut) at 15 s: answered;
  step 1 done at 40 s; then the lock counts at 15 s into step 2 and the torch's two do not answer it;
then opens PR 31.2 with the body below.

**The PR body opens with "What the owner plays, and answers":**

1. *Given* `tools/play.ps1 <this pull request> -Preset silo-tools`, **E** twice, **H** (the breaching tool) and **Q**
   twice (fast), *when* I read the steps panel, *then* it says "step 1, fast: the casing binds on the cut at 10 s (the
   casing's wall is 12 mm)" and "10 s to answer: Cool the Cut (cutting torch), or step 1 is done over".
2. *Given* that, *when* I hold **F**, *then* at 10 s the line above the buttons says "the casing binds on the cut: 10 s ·
   answer: Cool the Cut"; **2** and **3** of the breaching tool do not answer it (the log says so), and at 20 s it says
   "the casing bound: the step is done over" and the work line starts again from 0 s: I meet a disturbance my tool
   cannot answer.
3. *Given* the same start with **H** pressed twice more (the cutting torch in hand), *when* I hold **F** and press **2**
   when the casing binds, *then* the line says "the binding casing answered with Cool the Cut" and the casing is done at
   40 s.
4. *Given* the torch still in hand, *when* the lock counts toward its alarm in step 2, *then* **2** and **3** of the
   torch do not answer it, and the alarm goes off as in batch 31's first pull request.
5. *Given* quiet for step 1, *when* I work it, *then* the panel says "step 1, quiet: nothing disturbs it" and nothing
   counts.
6. *Given* this pull request's code, *when* I start the bot check (`tools/bot-check.sh`) and it ends, *then* every line
   reads as in batch 31's first pull request, and the last line is `bot check: green`.

Reply form, pasted as a comment:

```
1. holds / does not hold: …
2. holds / does not hold: …
3. holds / does not hold: …
4. holds / does not hold: …
5. holds / does not hold: …
6. holds / does not hold: …
The figures feel: … (the casing binds at a quarter of the step, fast and safe, from a 10 mm wall, the silo's 12 mm; 10 s to answer; unanswered the step is done over)
```

Below the sentences: the scratch frames, the log lines, the table, the Rulings, the questions, and "No locked path;
nothing to approve."

---

## Questions only the owner can answer (for the morning report)

1. **Shown in advance (Ruling 11).** Concept 3.8 says a better chip shows more disturbances in advance, and that the
   chip shows that one comes, not which. No chip exists. (A) Shown to everyone in the steps panel, with what it comes
   from, when, what answers it and the price, as built — the AI's recommendation, since rule 9 asks the price of a
   choice in advance; (B) not shown until a chip comes; (C) "something may disturb step 2" without which, as the
   concept's chip.
2. **Letting go (Ruling 3).** (A) The countdown pauses with the step when F is let go, as built — the AI's
   recommendation ("the step stays where it was"); (B) it runs on in time once started, so letting go to look at the
   ridge costs.
3. **The two abilities that answer nothing yet (Ruling 5).** (A) *Read the Lock* and *Brace* wait until the owner
   writes more of the table, as built — the AI's recommendation; (B) *Read the Lock* answers the lock before it starts
   (pressed during the step's first half, no countdown comes) and *Brace* answers the binding casing too; (C) the owner
   names what they do.
4. **The alarm (Ruling 6).** (A) A sound heard to 1000 m for 60 s, carried by whoever set it off, the step going on, as
   built — the AI's recommendation; (B) the silo itself sounds (its own place in the world; a new emitter); (C) the
   alarm also sets the step back.
5. **The figures** are the AI's first: each reply form's last line asks.
