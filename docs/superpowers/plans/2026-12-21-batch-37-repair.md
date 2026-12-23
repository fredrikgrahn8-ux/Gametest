# Batch 37: repair as the second kind, the silo's lock (D12) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The owner breaks the silo's lock by bypassing it fast (the price is on the screen before the choice), works
the silo to the end with both windows, and then repairs the lock at the silo as field work: three steps, three ways,
**F** held, a disturbance answered with **2**, a checkpoint after every step. The mended lock works again, but its
maximum is lower: "the lock is mended: 70 of at most 80, it was at most 100". The owner's sentence: *I repair the
silo's lock I broke, and it is not what it was* (D12).

**Architecture:**
- **What exists today (batch 36.1, on this branch, dff8a8f).** The silo (`Silo`, four steps, `Before`, the lift
  needing two hands) is worked per step by `SiloJob` inside `Cell.Work`, behind the init flags `Silo`, `Disturbs`,
  `SideBySide`, `TwoHands` and `TakesOre`, all set by the cell server from `preset.Silo`. The lock has a *wear*
  (`SiloNumbers.LockWearPercent`, 30) that decides its countdown (below 50 % it counts); nothing has a durability or a
  maximum, and nothing breaks: fast's only price is ore (the vessel) and one anchor point (the lift). `JobNow` is
  tag 22, keys 0–17; wire version 25. Batch 36.2 (the sensor, the walker, `silo-example`) is parked by the owner
  (21 December 2026) and is not on this branch.
- **One PR, `batch37/pr1-repair`.** Logic: a thing's durability (`Durability`), the step prices "breaks" and "lowers
  the maximum" on `JobStep`, the lock's step that fast breaks (Task 1); the repair as a kind (`JobKind`,
  `LockRepair`: three steps, their figures and the mended lock) and its disturbance (`Disturbances`) (Task 2). Rules:
  the wire (`JobNow` keys 18–21, version 26) and the words (`JobText`, `DisturbanceText`) (Task 3). The cell: behind
  the init flag `Cell.Repairs`, the fast lock breaks the lock, and once the silo is done the repair is the silo's
  job, worked by the same `SiloJob` machinery (Task 4). The host's log lines, the preset key `"repair"` and the preset
  `silo-repair`, and the client's panel and work line (Task 5).

**Tech Stack:** .NET 10, MessagePack, Godot 4.7.1 .NET, xUnit, Stryker.NET. No new package.

**Spec:** the roadmap `docs/superpowers/specs/2026-12-20-batches-21-37-roadmap.md` (on `main`, approved 20 December
2026): batch 37 = D12, one PR, "batch 37 repairs the lock that was broken"; it stops before stage E; no combat, NPCs or
vehicles; no locked path. `docs/steps.md` D12: "**Repair** as the second kind: a damaged thing brought back in steps,
with its maximum lowered | I repair the silo's lock I broke, and it is not what it was | 3.8, 8.7". Concept 3.2
("Repair and care: a wheel axle, a harvester…", one interface with breaching), 3.8 (steps, three ways, "fast … damages
what you are working on: … a worse repaired vehicle, an alarm that goes off"; "Safe … spares what you are working on";
"every step is a checkpoint, and the progress lies in the thing"; "the kind gives the steps, the thing gives the
disturbances"; "big things are repaired in steps"), 8.7 ("Repairs restore function but lower the maximum durability
until the item is melted down to recycled scrap"). The owner's decisions of 21 December 2026: 36.2 parked; no extra
test bots in the cluster; no exception to 35.2's rule that the lift needs two hands.

## What is missing today (the research, checked against the code on 21 December 2026)

| # | D12 and the concept say | Today | In this batch |
|---|---|---|---|
| 1 | "the lock I broke"; fast damages what you work on | nothing breaks; the fast lock costs nothing; an unanswered countdown only sounds the alarm | the lock's step finished fast breaks the lock, shown before the choice (Ruling 1) |
| 2 | a durability and a maximum (8.7) | no thing has either; the lock has only a wear, 30 % | `Durability` (now, maximum); the lock whole is 70 of at most 100 (Ruling 2) |
| 3 | repair is a kind with its own steps (3.2, 3.8) | one kind, breaching; `Silo.Steps` is the only list of steps | `LockRepair.Steps`, three steps, worked by `SiloJob` (Ruling 3) |
| 4 | the thing gives the disturbances | the lock's countdown, from its wear, in the breaching only | the same countdown in the repair's last step, from the same wear (Ruling 6) |
| 5 | restore function, lower the maximum | — | mended: the maximum 20 lower, 10 more per step done fast; the durability back to what it was, at most the new maximum (Rulings 4, 5) |
| 6 | the progress lies in the thing | the silo is not saved | the lock's durability is not saved either (question 6) |
| 7 | parts, a workshop, melting down to scrap | no parts, no smelter | out of scope (question 5, notes) |

## Global Constraints

- **Branch.** One PR, Tasks 1–5, on `batch37/pr1-repair`, stacked on `batch36/pr1-breaching` (PR #116, dff8a8f).
  Nothing of 36.2 is built or assumed: no sensor, no walker, no `silo-example`, no third client.
- **Only D12.** No combat, NPC, vehicle, crane, drone or test bot in the cluster; no parts, workshop or smelter; no
  change to the breaching's step times, sounds, ore prices, anchor price or disturbances; the lift needs two hands, as
  since 35.2, with no exception. No new disturbance kind, ability or way. `System.Random` is not used; the only clock
  is the server turn (10 turns a second).
- **The AI's first figures of 21 December 2026, one table.** Label it so in `LockRepair`'s doc comment, the PR body
  and the report:

  | Figure | Value | Where |
  |---|---|---|
  | What breaks the lock | "bypass the lock" (step 2) finished in the fast way; quiet and safe spare it | `JobStep.FastBreaks`, `Silo.Steps[1]` |
  | The lock whole | durability 70 of at most 100 (100 less its wear of 30 %) | `LockRepair.Whole` |
  | The lock broken | 0 of at most 100 | `Durability.Break` |
  | The repair's steps (fast / quiet / safe: seconds, sound, vibration) | 1 open the cover 20, 60, 20 / 90, 5, 2 / 50, 20, 5; 2 mend the springs 30, 40, 10 / 150, 5, 1 / 90, 15, 3; 3 set and test it 25, 30, 5 / 75, 5, 1 / 40, 10, 2; one hand each, in order | `LockRepair.Steps` |
  | Its time | fast 75 s, quiet 315 s, safe 180 s | `LockRepair.TotalSeconds` |
  | What a repair costs the maximum | 20 for every repair, and 10 more for each step finished fast | `LockRepair.LowerBy`, `JobStep.FastMaxLoss` |
  | The lock mended | the maximum 100 − 20 − 10 × fast steps; the durability what it was whole (70), at most that maximum: 70 of 80 (no step fast) to 50 of 50 (all fast) | `LockRepair.Mended` |
  | Its disturbance | step 3, fast and safe, half way (fast 12 s, safe 20 s), 10 s, *Freeze the Counter*, while the lock's wear is below 50 %; unanswered the alarm, 1000 for 60 s | `Disturbances.OfLockRepair` |
  | When the repair is the job | the silo done and its lock broken, in a cell with `Repairs` | `Cell.Work` |
  | The preset | `silo-repair`: `silo-two`'s places and tools, with `"repair": true` | `cluster/presets/silo-repair.json` |

- **The wire changes once:** version 25 → 26 (`Protocol.Version`). `JobNow` gains, after `OneAnchor`:
  `[property: Key(18)] byte Job = 0` (the job shown: 0 breaching the silo, 1 repairing its lock; `JobKind`),
  `[property: Key(19)] int? LockNow = null` (the lock's durability; null from an older sender or a cell without
  `Repairs`), `[property: Key(20)] int LockMax = 0` (its maximum), `[property: Key(21)] int LockLowered = 0` (what the
  repair's fast steps have taken from the maximum so far). `CodecTests.ProtocolVersionIsTwentyFive` and
  `SavingCodecTests.TheProtocolVersionIsTwentyFive` become `ProtocolVersionIsTwentySix` and
  `TheProtocolVersionIsTwentySix`. No other message changes, `PlayerState` included (the ≤ 24-byte test stays exactly
  as it is). (The parked 36.2 planned version 26 for `SensorPicture`; when it is built it takes 27.)
- **The cell server's log.** New forms, each ≤ 72 characters for ids up to 99 and pinned by a test:
  `lock: player <id> broke the silo's lock, fast`; `lock: mended, <now> of at most <max>; it was at most <was>`;
  `work: player <id> done repair step <n>, <way>` (fast: `…, fast; its maximum 10 lower`);
  `work: player <to> takes over repair step <n> from player <from>: <s> s done over`, `… goes on with repair step <n>
  after player <from>`, `… joins player <from> at repair step <n>`; `work: player <id> does it all safely from repair
  step <n>`; `disturbance: player <id>, repair <n>, <way>: the lock counts toward an alarm` and `…: the lock's
  countdown is gone`. The stop and refusal of a safe run, the unanswered countdown and every breaching line keep
  their forms. Every other line is unchanged.
- **Lengths.** Work lines and log lines ≤ 72 characters; panel lines ≤ 100. Every new form is pinned by a test.
- **Unchanged:** the two-close frames; every committed preset (`silo-repair` is new); the breaching's steps, times,
  ore prices and disturbances; the ledger and its bookings (a repair books nothing); the save; the bot check's lines,
  floors and standing faults. A cell without `Repairs` works exactly as batch 36.1, so every test of
  `CellWorkTests`, `CellSiloHandTests`, `CellSideBySideTests`, `CellTwoHandsTests`, `CellSafelyTests`,
  `CellDisturbanceTests`, `CellTakeOreTests`, `JobTextTests`, `DisturbanceTextTests` and `SiloTwoPresetTests` passes
  unchanged. The only older tests that change are named in Ruling 12; an implementer meeting any other failing older
  test stops and reports it to the controller.
- **Every build and test:** TDD. No `==` on floats in tests, no `System.Random`, no underscores in test names. Strict
  build `dotnet build Gametest.slnx -warnaserror -p:TreatWarningsAsErrors=true -p:EnableNETAnalyzers=true
  -p:AnalysisLevel=latest-recommended -p:EnforceCodeStyleInBuild=true`, 0 warnings. Coverage ≥ 80 %. Stryker ≥ 80 %
  on the changed `Gametest.Logic` files (`Things/Durability.cs`, `Work/JobStep.cs`, `Work/Silo.cs`,
  `Work/LockRepair.cs`, `Work/Disturbances.cs`), with a temporary config whose `mutate` is limited to them (never
  committed).
- **No locked path** is touched: not `.github/`, `.claude/`, `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`,
  `sentences/`, `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`, `bank/`,
  `Directory.Build.*`, `.editorconfig`, `*.globalconfig`. The sentence file at the end of this plan is a draft the
  owner puts on `main` himself. If a locked path turns out to be needed, the PR stops and asks. Never `git add -A`;
  every commit names its paths. Implementers end each commit message with a blank line and
  `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- **The PR body** starts with `## What the owner plays, and answers`, whose first line is
  `Sentences: sentences/lock-repair.feature (the owner puts it on main before playing; drafted in the conversation)`,
  then numbered sentences with Given/When/Then bullets and the exact keys (**E** pick up, **H** hand, **Q** way, **F**
  work, **K** safely, **2**/**3** abilities), the last sentence the bot check, then a fenced reply form that ends with
  a figures line.

## Review Focus

1. **The ore is taken once, and the repair takes none.** The repair's last step leaves the silo's job done as it was;
   a cell with `TakesOre` must not split the ore again when the repair finishes (Task 4
   `TheRepairsFinishTakesNoOre`).
2. **A safe run does not run on into the repair.** A run going when the silo's last step finishes stops as the job
   done, as in a cell without `Repairs`, though the repair then opens (Task 4 `ASafeRunStopsWhenTheSiloIsDone`).
3. **The way the lock's step finishes in decides.** A lock worked fast and turned to safe just before its end is
   whole; one worked safe and turned to fast at the end breaks; a cell without `Repairs` never breaks it (Task 4
   `TheWayAtTheFinishBreaksTheLock`, `WithoutRepairsTheCellIsBatch36s`).
4. **A countdown in the repair never reads the breaching's table.** The host's log of a repair disturbance and the
   client's seconds left use the repair's row (step 3), never `Disturbances.In`, which has none there and would be
   null (Task 3 `TheRepairsDisturbanceLinesFit`, Task 4 `TheRepairsCountdownSoundsTheAlarm`, Task 5 step 3).
5. **Two cells given the same inputs repair alike,** whatever order the members joined in (Task 4
   `TwoCellsRepairAlike`).

## Rulings (the AI's, recorded for the owner's morning report)

1. **What breaks the lock is the lock's step finished fast** (3.8: fast "damages what you are working on", "Safe …
   spares what you are working on"). The price is shown before the choice: the lock's step line and its fast way line
   say `breaks the lock`, in a cell with `Repairs` (the client knows by `JobNow.LockNow` not being null). Quiet spares
   it as safe does (as the ore: only fast has a price). The alarm going off breaks nothing. *If wrong:* question 1.
2. **A durability is a pair: now and at most**, 0 ≤ now ≤ maximum ≤ 100, broken at 0. The lock whole is
   `100 − LockWearPercent` of at most 100: wear is durability lost (8.7's heading "Wear and recycling"). *If wrong:*
   question 2.
3. **The repair is a second job at the silo, opened when the silo's job is done and its lock broken.** F at the silo
   then works the repair: same keys, same panel, same pauses, same takeovers (a half step in another hand is done
   over), same safe run, same disturbance machinery, one hand per step, in order. Only one job is open at a time, so
   no key chooses a job. *If wrong:* question 3.
4. **Mending lowers the maximum by 20, and 10 more for each repair step finished fast** (8.7; 3.8's fast price "a
   worse repaired vehicle"). The price of a fast step is on its line before the choice: `its maximum 10 lower`; quiet
   and safe say `spares the lock`. *If wrong:* the two constants, or question 4.
5. **The mended lock's durability is what it was whole, at most the new maximum** (70 of at most 80): breaking and
   mending never makes a thing better than it was. *If wrong:* question 2.
6. **The repair's disturbance is the lock's own countdown, in its last step** ("set and test it"), in the fast and
   the safe way, half way, from the same wear rule as the breaching (below 50 %), answered by *Freeze the Counter*
   with **2**; unanswered, the alarm sounds as in the breaching. No new kind and no new ability: the tools' table is
   unchanged. *If wrong:* a row in `Disturbances.OfLockRepair`.
7. **No parts, no tool needed to work the repair.** As the breaching, the work needs no tool; only the answer does.
   *If wrong:* question 5.
8. **The ore held stays told.** When the repair opens, the lifting hands' `Carried` and `OneAnchor` still come in
   `JobNow`, and the repair's panel ends with `you hold <n> ore, on one anchor point` (or two). The work line is the
   repair's. *If wrong:* the panel line moves to the work line.
9. **`Repairs` is an init flag** set by the cell server from the preset's new `"repair"` key, not from `"silo"`, so
   `silo-two` and every other preset is batch 36.1's to the turn, frames and panel included. `"repair": true` without
   `"silo": true` is refused by `Preset.Parse`. *If wrong:* `Repairs = preset.Silo` and the older sentences of 36.1
   read the repair after the lift.
10. **The lock's durability is the silo cell's count**, not saved and not in the ledger, as the silo's steps
    (batch 33's question 3, batch 36's question 6). *If wrong:* question 6.
11. **Log and words say "repair step <n>"** where the breaching says "step <n> of the silo", so the two jobs never read
    alike, and each new line stays within 72 characters. *If wrong:* words only.
12. **Older tests that change:** the two version tests are renamed (`…TwentyFive` → `…TwentySix`). Nothing else.
    *If wrong:* an implementer meeting another failing older test stops and reports.

---

## PR 37.1: the lock repaired (`batch37/pr1-repair`)

### Task 1: a thing's durability, and the prices "breaks" and "lowers the maximum" (pure, Logic)

**Files:**
- Create: `src/Gametest.Logic/Things/Durability.cs`
- Modify: `src/Gametest.Logic/Work/JobStep.cs`, `src/Gametest.Logic/Work/Silo.cs` (step 2 `fastBreaks: true`; the doc
  table's lock row ends "fast breaks the lock (with Repairs)")
- Test: create `tests/Gametest.Logic.Tests/Things/DurabilityTests.cs`; modify
  `tests/Gametest.Logic.Tests/Work/JobStepTests.cs`, `tests/Gametest.Logic.Tests/Work/SiloTests.cs`

**Interfaces:**
- Produces:
  - `public readonly record struct Durability(int Now, int Max)` in `Gametest.Logic.Things`: the constructor throws
    `ArgumentOutOfRangeException` unless `1 ≤ Max ≤ 100` and `0 ≤ Now ≤ Max`; `public bool Broken => Now == 0`;
    `public Durability Break()` → `(0, Max)`; `public Durability Lowered(int by)`: `by` below 0 throws; the maximum
    `Math.Max(1, Max − by)`, now `Math.Min(Now, that maximum)`.
  - `JobStep(…, bool FastOneAnchor = false, bool FastBreaks = false, int FastMaxLoss = 0)`; `FastMaxLoss` below 0
    throws; `public bool Breaks(WorkWay way)` (true only for fast with `FastBreaks`) and `public int MaxLost(WorkWay way)`
    (`FastMaxLoss` for fast, 0 for quiet and safe); a value that is not a way throws (as `OneAnchor`).
  - `Silo.Step(…)` gains `bool fastBreaks = false`; `Silo.Steps[1]` ("bypass the lock") is made with it.

- [ ] **Step 1: Write the failing tests.**
  - `DurabilityTests.ADurabilityIsWithinItsMaximum`: `(70, 100)`, `(0, 1)`, `(100, 100)` construct; `(−1, 100)`,
    `(101, 100)`, `(1, 0)`, `(0, 101)` throw.
  - `DurabilityTests.BreakingLeavesTheMaximum`: `new Durability(70, 100).Break()` is `(0, 100)` and `Broken`;
    `(70, 100)` is not `Broken`.
  - `DurabilityTests.LoweringKeepsNowWithinTheNewMaximum`: `(70, 100).Lowered(20)` `(70, 80)`; `.Lowered(50)` `(50, 50)`;
    `.Lowered(0)` `(70, 100)`; `.Lowered(200)` `(1, 1)`; `(0, 100).Lowered(20)` `(0, 80)`; `.Lowered(−1)` throws.
  - `JobStepTests.OnlyTheFastWayBreaksOrLowersTheMaximum`: a step with `FastBreaks: true, FastMaxLoss: 10` →
    `Breaks(Fast)` true, `Breaks(Quiet)`, `Breaks(Safe)` false; `MaxLost(Fast)` 10, quiet and safe 0; without them all
    false and 0; `(WorkWay)9` throws in both; `FastMaxLoss: −1` throws.
  - `SiloTests.OnlyTheFastLockBreaks`: `Silo.Steps[1].FastBreaks` true, steps 0, 2, 3 false; every step's
    `FastMaxLoss` 0.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Logic.Tests --filter
  "FullyQualifiedName~DurabilityTests|FullyQualifiedName~JobStepTests|FullyQualifiedName~SiloTests"`. Expected:
  FAIL (no `Durability`, no `FastBreaks`).
- [ ] **Step 3: Implement** `Durability`, `JobStep` and `Silo`.
- [ ] **Step 4: Run the Logic tests and Stryker on `Durability.cs`, `JobStep.cs` and `Silo.cs`.** Expected: green,
  ≥ 80 %.
- [ ] **Step 5: Commit** "A thing's durability, and the fast lock's price: it breaks".

### Task 2: repair as a kind, the lock's three steps and its disturbance (pure, Logic)

**Files:**
- Create: `src/Gametest.Logic/Work/JobKind.cs`, `src/Gametest.Logic/Work/LockRepair.cs`
- Modify: `src/Gametest.Logic/Work/Disturbances.cs`
- Test: create `tests/Gametest.Logic.Tests/Work/LockRepairTests.cs`; modify
  `tests/Gametest.Logic.Tests/Work/DisturbancesTests.cs`

**Interfaces:**
- Consumes: Task 1 (`Durability`, `JobStep.FastMaxLoss`).
- Produces:
  - `public enum JobKind : byte { Breaching = 0, Repair = 1 }` (doc: "the values are fixed; they go on the wire").
  - `public static class LockRepair` (its doc comment holds the repair's rows of the figures table, labelled the AI's
    first figures of 21 December 2026):
    - `public static IReadOnlyList<JobStep> Steps` — the three steps of the table, each `FastMaxLoss: 10`, one hand;
      names exactly `open the cover`, `mend the springs`, `set and test it`.
    - `public const int LowerBy = 20`; `public static Durability Whole => new(100 − Silo.Numbers.LockWearPercent, 100)`.
    - `public static int TotalSeconds(WorkWay way)`; `public static int MaxLost(WorkWay way)` (the sum of the steps'
      `MaxLost`).
    - `public static Durability Mended(int lowered)`: `Whole.Lowered(LowerBy + lowered)`; `lowered` below 0 throws.
  - In `Disturbances`: `public static IReadOnlyList<Disturbance> OfLockRepair(SiloNumbers numbers)` — one row,
    `LockCountdown`, step 2, fast and safe, 50 %, `CountdownSeconds`, `FreezeTheCounter`, while
    `numbers.LockWearPercent < LockAlarmDeadFromWearPercent`, else none; `public static Disturbance? InLockRepair(int
    stepIndex, WorkWay way, SiloNumbers numbers)`; `public static Disturbance? ForLockRepair(int stepIndex, WorkWay
    way)` (with `Silo.Numbers`). `Of`, `In` and `ForSilo` are unchanged.

- [ ] **Step 1: Write the failing tests.**
  - `LockRepairTests.TheRepairHasThreeStepsInThreeWays`: names as above; seconds fast `[20, 30, 25]`, quiet
    `[90, 150, 75]`, safe `[50, 90, 40]`; sounds fast `[60, 40, 30]`, quiet `[5, 5, 5]`, safe `[20, 15, 10]`;
    vibrations fast `[20, 10, 5]`, quiet `[2, 1, 1]`, safe `[5, 3, 2]`; every `Hands` 1; every `OreLost` 0; no
    `Breaks`.
  - `LockRepairTests.TheTotalsAreSeventyFiveThreeHundredFifteenAndOneHundredEighty`: `TotalSeconds` fast 75, quiet
    315, safe 180; `MaxLost` fast 30, quiet 0, safe 0.
  - `LockRepairTests.TheWholeLockIsSeventyOfAHundred`: `Whole` is `(70, 100)`.
  - `LockRepairTests.MendingLowersTheMaximum`: `Mended(0)` `(70, 80)`; `Mended(10)` `(70, 70)`; `Mended(30)`
    `(50, 50)`; `Mended(−1)` throws.
  - `DisturbancesTests.TheRepairsCountdownIsInItsLastStep`: `OfLockRepair(Silo.Numbers)` is one row with the values
    above; `InLockRepair(2, Fast, …)` and `(2, Safe, …)` that row; `(2, Quiet, …)`, `(0, Fast, …)`, `(1, Safe, …)`
    null; `OfLockRepair(new SiloNumbers(50, 12))` empty; `ForLockRepair(2, Safe)` the row; its `StartTurn` for the
    safe 40 s is 200 and `EndTurn` 300, for the fast 25 s 125 and 225 (both before the step's end).
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Logic.Tests --filter
  "FullyQualifiedName~LockRepairTests|FullyQualifiedName~DisturbancesTests"`.
- [ ] **Step 3: Implement** `JobKind`, `LockRepair` and the three functions in `Disturbances`.
- [ ] **Step 4: Run all Logic tests and Stryker on `LockRepair.cs` and `Disturbances.cs`.** Expected: green, ≥ 80 %.
- [ ] **Step 5: Commit** "Repair as a kind: the lock's three steps, the maximum they cost, and its countdown".

### Task 3: the wire and the words (pure, Rules)

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (version 26; `JobNow` keys 18–21 and its doc comment),
  `src/Gametest.Rules/JobText.cs`, `src/Gametest.Rules/DisturbanceText.cs`
- Test: modify `tests/Gametest.Rules.Tests/Protocol/CodecTests.cs`, `Protocol/SavingCodecTests.cs`,
  `JobTextTests.cs`, `DisturbanceTextTests.cs`

**Interfaces:**
- Consumes: Tasks 1 and 2.
- Produces:
  - `JobNow(…, int? Carried = null, bool OneAnchor = false, byte Job = 0, int? LockNow = null, int LockMax = 0,
    int LockLowered = 0)`.
  - `JobText.Steps(int step, int doneSteps, int othersOn, bool working, WorkWay way, int ore, bool lockBreaks = false)`
    (and the same last parameter on the older `Steps(int stepsDone, WorkWay way, int ore, …)`): with `lockBreaks`, a
    step whose `Breaks(way)` holds gains ` · breaks the lock` after its price on its step line, and its way line's
    price reads `<price>, breaks the lock`. Without it every line is today's.
  - `JobText.StepOf(JobNow)` and `DoneOf(JobNow)` clamp to `LockRepair.Steps.Count` when `job.Job == 1`, else as
    today.
  - `JobText.RepairSteps(int step, int doneSteps, int othersOn, bool working, WorkWay way, Durability lockNow,
    int lowered, int? carried = null, bool oneAnchor = false)`: the lines, in order —
    `the lock's repair: 3 steps, <way>, <s> s in all; its maximum <was> to <mended max>` (mended max of
    `LockRepair.Mended(lowered + LockRepair.MaxLost(way) of the steps not done)`); one line per step as `StepLine`,
    the fast price ` · its maximum 10 lower`, the marks as the silo's (" · done", " · working", " · next",
    " · another hand", nothing); `ways of step <n> (Q changes):` and three way lines, the price
    `lowers its maximum 10 more` (fast) or `spares the lock`, ` · chosen` on the chosen; then
    `the lock: broken, 0 of at most <max>` while broken, else `the lock: <now> of at most <max>; it was at most <was>`;
    then, for `carried` ≥ 1, `you hold <n> ore, on one anchor point` (or `two anchor points`).
  - `JobText.RepairWork(int stepsDone, int secondsDone, bool working, JobPause pause, bool held, WorkWay way,
    Durability lockNow, bool otherHand = false, bool safely = false, SafelyReason why = SafelyReason.None)`: as
    `Work` with the repair's steps (the same pause, safe, working, let-go, take-over and hold words); at 3 steps done
    `the lock is mended: <now> of at most <max>, it was at most <was>`. Make `Work` and `RepairWork` share one private
    core over a list of steps; `Work` keeps its signature and every line.
  - `JobText.SafelyWhy(SafelyReason, int stepsDone, JobKind job = JobKind.Breaching)`,
    `SafelyLine(SafelyChange, JobKind job = JobKind.Breaching)`, `HandLine(HandChange, int turnsPerSecond, JobKind job
    = JobKind.Breaching)`: with `Repair`, the step is `LockRepair.Steps[…]` and the words read `repair step <n>` in
    place of `step <n> of the silo` (Started: `from repair step <n>`).
  - `JobText.RepairDoneLine(int playerId, int step, WorkWay way)`, `JobText.LockBrokeLine(int playerId)`,
    `JobText.LockMendedLine(Durability mended)` — the log forms of the Global Constraints; ids below 1 throw.
  - `DisturbanceText.RepairAhead(int stepsDone, WorkWay way)` and `RepairAhead(int stepsDone, WorkWay way,
    DisturbanceKind kind, DisturbancePhase phase)`: as `Ahead`, from `Disturbances.ForLockRepair` and
    `LockRepair.Steps`, the head `repair step <n>, <way>:` and the settled `repair step <n>: …`; share a private core
    with `Ahead`, whose lines stay today's.
  - `DisturbanceText.RepairLine(int playerId, int step, WorkWay way, DisturbanceKind kind, DisturbanceChange change)`:
    Came `disturbance: player <id>, repair <n>, <way>: <Comes(kind)>`; Gone `…: <Name(kind)> is gone`; any other
    change throws `ArgumentOutOfRangeException` (the unanswered line is the existing one).

- [ ] **Step 1: Write the failing tests.**
  - `CodecTests.AJobNowOfTheRepairRoundTripsAndAnOlderOneReadsTheDefaults` (`Job` 1, `LockNow` 0, `LockMax` 100,
    `LockLowered` 10 round-trip; an eighteen-element array reads 0, null, 0, 0); `ProtocolVersionIsTwentySix` replaces
    `ProtocolVersionIsTwentyFive`; `SavingCodecTests.TheProtocolVersionIsTwentySix` replaces
    `TheProtocolVersionIsTwentyFive`.
  - `JobTextTests`:
    - `TheFastLockSaysItBreaksBeforeTheChoice`: `Steps(1, 1, 0, false, Fast, 1000, lockBreaks: true)` has
      `2. bypass the lock · 30 s · heard to 20 m, felt to 5 m · breaks the lock · next` and
      `fast · 30 s · heard to 20 m, felt to 5 m · loses no ore, breaks the lock · chosen`; with `Safe` the step 2
      line has no "breaks", its fast way line does; without `lockBreaks` both panels equal today's call.
    - `TheRepairsPanelShowsItsPriceAndTheLock`: `RepairSteps(0, 0, 0, true, Fast, new(0, 100), 0, 450, true)` is
      exactly: `the lock's repair: 3 steps, fast, 75 s in all; its maximum 100 to 50`;
      `1. open the cover · 20 s · heard to 60 m, felt to 20 m · its maximum 10 lower · working`;
      `2. mend the springs · 30 s · heard to 40 m, felt to 10 m · its maximum 10 lower`;
      `3. set and test it · 25 s · heard to 30 m, felt to 5 m · its maximum 10 lower`; `ways of step 1 (Q changes):`;
      `fast · 20 s · heard to 60 m, felt to 20 m · lowers its maximum 10 more · chosen`;
      `quiet · 90 s · heard to 5 m, felt to 2 m · spares the lock`;
      `safe · 50 s · heard to 20 m, felt to 5 m · spares the lock`; `the lock: broken, 0 of at most 100`;
      `you hold 450 ore, on one anchor point`. With `Quiet` the head ends `its maximum 100 to 80`; with `Quiet`,
      `doneSteps` 1 and `lowered` 10 it ends `100 to 70`.
    - `TheMendedLockIsNotWhatItWas`: `RepairSteps(3, 7, 0, false, Safe, new(70, 80), 0)` has no ways lines and ends
      `the lock: 70 of at most 80; it was at most 100`; `RepairWork(3, 0, false, None, false, Safe, new(70, 80))` is
      exactly `the lock is mended: 70 of at most 80, it was at most 100`; with `new(50, 50)` `…: 50 of at most 50, it
      was at most 100`.
    - `TheRepairsWorkLinesUseItsSteps`: `RepairWork(1, 12, true, None, true, Quiet, new(0, 100))` is
      `working: mend the springs, quiet, 12 of 150 s`; held out of reach `too far from the silo to work`; `otherHand`
      `hold F to mend the springs, quiet: begun by another hand, it starts over`.
    - `TheRepairsLogLinesSayRepairStep`: `HandLine(new(2, 1, 2, 120), 10, Repair)` is
      `work: player 1 takes over repair step 2 from player 2: 12 s done over`; on/beside forms as in the Global
      Constraints; `SafelyLine(new(1, Started, 1, None), Repair)` `work: player 1 does it all safely from repair step
      1`; `SafelyWhy(Heard, 0, Repair)` `someone within 60 m can hear`; `RepairDoneLine(1, 2, Fast)`
      `work: player 1 done repair step 2, fast; its maximum 10 lower`, with `Safe` `work: player 1 done repair step
      2, safe`; `LockBrokeLine(1)` `lock: player 1 broke the silo's lock, fast`; `LockMendedLine(new(70, 80))`
      `lock: mended, 70 of at most 80; it was at most 100`; the breaching forms with the default are today's.
    - `EveryRepairLineFits`: every `RepairWork` line for each step, way, pause and reason (as the silo's test) and
      every log line with ids 99 and 98 and 150 s done over ≤ 72; every `RepairSteps` line for each step, way, mask
      and lock ≤ 100.
  - `DisturbanceTextTests`:
    - `TheRepairsCountdownIsAheadInItsLastStep`: `RepairAhead(2, Safe)` is
      `repair step 3, safe: the lock counts toward an alarm at 20 s (the lock is worn 30 %)` and
      `10 s to answer: Freeze the Counter (breaching tool), or the alarm goes off`; `RepairAhead(2, Quiet)`
      `repair step 3, quiet: nothing disturbs it`; `RepairAhead(0, Fast)` `repair step 1, fast: nothing disturbs it`;
      `RepairAhead(3, Safe)` empty; answered `repair step 3: the lock's countdown was answered`; went off
      `repair step 3: the alarm went off; nothing more counts`.
    - `TheRepairsDisturbanceLinesFit`: `RepairLine(99, 3, Fast, LockCountdown, Came)` is
      `disturbance: player 99, repair 3, fast: the lock counts toward an alarm` (71); Gone with `Safe`
      `disturbance: player 99, repair 3, safe: the lock's countdown is gone`; `WentOff` throws; both ≤ 72.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~Codec|FullyQualifiedName~JobText|FullyQualifiedName~DisturbanceText"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Rules tests above and the strict build of `Gametest.Rules`.** Every older `JobTextTests` and
  `DisturbanceTextTests` test passes unchanged. Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The words and the wire for the lock's repair, protocol version 26".

### Task 4: the cell breaks the lock and repairs it, behind its flag

**Files:**
- Modify: `src/Gametest.Rules/Cell.cs`
- Test: create `tests/Gametest.Rules.Tests/CellRepairTests.cs`

**Interfaces:**
- Consumes: Tasks 1–3.
- Produces:
  - `public bool Repairs { get; init; }` (doc as `TakesOre`: false by default, so a cell that is not told never breaks
    the lock; the cell server sets it from the preset's `"repair"`).
  - `public Durability SiloLock { get; private set; } = LockRepair.Whole;` `public int SiloLockLowered { get; private
    set; }`.
  - `public JobKind WorkedJob { get; private set; }` — the job the last counting `Work` call worked; every list of that
    call (`Finished`, `HandsChanged`, `SafelyChanged`, `Disturbed`) is of it.
  - `public int LockBrokenBy { get; private set; }` (the keeper whose fast lock broke it in the last call; 0 for none)
    and `public Durability? LockMended { get; private set; }` (the lock as mended in the last call; null for none);
    both cleared as `Finished`.
  - The job: `private SiloJob repair` (made on first use, `new SiloJob(LockRepair.Steps)`: in order, one hand) and
    `private SiloJob CurrentJob => Repairs && lockBroke && silo.Done ? repair : silo`, where the bool `lockBroke` is
    true from the break on (also once mended). `Work` takes `CurrentJob` once at its start and uses it for the whole call;
    `DecideSafely`, `SafelyLookOf`, `SecondKeeper`, `RunStepOf`, `JobOf` and `TryUseAbility` use `CurrentJob` in place
    of `silo`; the hearing of a safe run is `CurrentJob.Steps[heard].Step`; the disturbance looked at is
    `Disturbances.InLockRepair(…)` for the repair, `Disturbances.In(…)` for the breaching. `SiloHand` stays the
    breaching's.
  - In `Work`, with `Repairs`: a breaching step finished whose `Breaks(job.Way)` holds, the lock not yet broken, sets
    `SiloLock = SiloLock.Break()`, `lockBroke = true`, `LockBrokenBy` = its keeper. The take of ore is only for the
    breaching (`TakesOre && worked job is the breaching && silo.Done`). A repair step finished adds its
    `MaxLost(way)` to `SiloLockLowered` and is listed in `Finished` with 0 ore; the repair's last step sets
    `SiloLock = LockRepair.Mended(SiloLockLowered)` and `LockMended`.
  - A safe run carries the job it started on; when that job is done it stops as `SafelyReason.Done`, also when the
    repair has opened.
  - `JobOf`: `Job = (byte)kind of CurrentJob`; with `Repairs`, `LockNow = SiloLock.Now`, `LockMax = SiloLock.Max`,
    `LockLowered = SiloLockLowered`; without it the four keep their defaults. The steps, turns, way, step, done steps,
    others on and the disturbance are `CurrentJob`'s.

- [ ] **Step 1: Write the failing tests** (`CellRepairTests`, helpers as `CellTakeOreTests`: a cell with `Silo`,
  `Disturbs`, `SideBySide`, `TwoHands`, `TakesOre`, `Repairs` and `SiloNumbers = new(30, 9)` (no binding casing);
  member 1 at the silo, member 2 beside it; both fast: the casing 1–400 by 1; the lock by 1 and the vessel by 2,
  401–700 (the lock's countdown goes off unanswered at 650); the lift by both, 701–900).
  - `TheFastLockBreaksTheLock`: at 700 `LockBrokenBy` 1 and `SiloLock` `(0, 100)`; at 699 it is `(70, 100)`; 1's
    `JobNow` at 700 has `LockNow` 0, `LockMax` 100, `Job` 0.
  - `TheRepairOpensWhenTheSiloIsDone`: at 900 `Taken` is `[(1, 450, true), (2, 450, true)]` and `WorkedJob`
    `Breaching`; 1's `JobNow` at 900 has `Job` 1, `StepsDone` 0, `Carried` 450, `OneAnchor` true; at 901 with 1
    holding safe `WorkedJob` is `Repair` and 1's `JobNow.Working` is true.
  - `TheLockIsMendedInStepsAndIsNotWhatItWas`: 1 holds safe from 901: `Finished` at 1400 `[(1, 1, Safe, 0)]`, at 2300
    `[(1, 2, Safe, 0)]`; at 2700 `[(1, 3, Safe, 0)]`, `LockMended` `(70, 80)`, `SiloLock` `(70, 80)`, `JobNow`
    `Job` 1, `StepsDone` 3, `LockNow` 70, `LockMax` 80, `Working` false.
  - `AFastRepairLowersTheMaximumMore`: 1 holds fast from 901: done at 1100, 1400 and 1650; `SiloLockLowered` 10, 20,
    30 after each; `LockMended` `(50, 50)`.
  - `TheRepairsCountdownSoundsTheAlarm`: safe; `Disturbed` at 2500 is `[(1, 3, Safe, LockCountdown, Came)]`, at 2600
    `WentOff`, and 1's `JobNow.Alarm` true at 2600; a second run in which 1 holds the breaching tool in hand
    (as `CellDisturbanceTests`) and uses slot 1 at 2550: `TryUseAbility` answers it, `Disturbed` at 2600 is empty
    and no alarm.
  - `EveryStepIsACheckpoint`: 1 works the repair safe to 1700 (step 2 at 300 turns) and lets go; 2 holds from 1701:
    `HandsChanged` at 1701 is `[(1, 2, 2, 300, false)]` (done over), and step 2 is done at 2600; 2 lets go and 1
    holds from 2601: step 3 starts with nothing lost, the change `(2, 1, 3, 0, false)`.
  - `TheRepairsFinishTakesNoOre`: after the repair's last step `Taken` is empty, `SiloOre` 0, `OreTakes(2700, …)`
    empty, and `OreCarried(1)` still 450.
  - `ASafeRunStopsWhenTheSiloIsDone`: the lift worked with 1 running it all safely (2 holding beside, safe): at 901
    `SafelyChanged` is `[(1, Stopped, 5, Done)]` (the step counted in the run's own job) and `SafelyHand` 0; the repair counts nothing until 1 holds F.
  - `TheWayAtTheFinishBreaksTheLock`: the lock worked fast to its last turn but one, then safe: the step finishes
    safe (the share kept), `LockBrokenBy` 0, `SiloLock` `(70, 100)`; at the silo's end `JobNow.Job` is 0 and holding F
    counts nothing. The lock worked safe and turned fast before its end breaks it.
  - `WithoutRepairsTheCellIsBatch36s`: the same inputs to a cell without the flag: `LockBrokenBy` 0, `JobNow.Job` 0,
    `LockNow` null, `LockMax` 0; from 901 holding F counts nothing and `Finished` stays empty.
  - `TwoCellsRepairAlike`: the same inputs, joined in another order: equal `Finished`, `HandsChanged`, `Disturbed`,
    `LockMended` and `JobNow`s at every turn.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~CellRepair"`.
- [ ] **Step 3: Implement** in `Cell.cs`, and update `Work`'s and `JobOf`'s doc comments with the repair.
- [ ] **Step 4: Run all test projects and the strict build.** Every older test passes unchanged but those of Ruling
  12. Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The fast lock breaks the silo's lock, and the cell repairs it in steps, behind its flag".

### Task 5: the host's lines, the preset, and the client's panel

**Files:**
- Modify: `src/Gametest.Rules/Preset.cs` (`"repair"`), `src/Gametest.CellServer/CellHost.cs` (the log forms),
  `src/Gametest.CellServer/Program.cs` (`Repairs = preset.Repair`), `client/Match.cs` (`ShowJob`, `ShowDisturbance`,
  the `match:` prints)
- Create: `cluster/presets/silo-repair.json`, `tests/Gametest.Rules.Tests/SiloRepairPresetTests.cs`
- Test: modify `tests/Gametest.Rules.Tests/PresetTests.cs`

**Interfaces:**
- Consumes: Tasks 3 and 4.
- Produces:
  - `Preset.Repair` (`public bool Repair { get; init; }`), from the file's `"repair"` (default false); `Parse` throws
    as for other bad presets when `"repair"` is true and `"silo"` is not.
  - `cluster/presets/silo-repair.json`: `silo-two.json` with `"name": "silo-repair"`, `"repair": true` and the
    checkpoint named `silo-repair`.
  - `CellHost`: after `cell.Work(turn)`, with `cell.WorkedJob == JobKind.Repair`, each of `cell.Finished` logs
    `JobText.RepairDoneLine`, each hand change `JobText.HandLine(change, tps, JobKind.Repair)`, each safe change
    `JobText.SafelyLine(change, JobKind.Repair)`, and each disturbance that came or is gone
    `DisturbanceText.RepairLine(…)` (an unanswered one keeps its line); with `Breaching` every line is today's. Then
    `cell.LockBrokenBy ≥ 1` logs `JobText.LockBrokeLine`, and `cell.LockMended` logs `JobText.LockMendedLine`.
  - `client/Match.cs`: with `job.Job == 1`, `ShowJob` draws `JobText.RepairSteps(…)` and `DisturbanceText.RepairAhead`
    on the panel and `JobText.RepairWork(…)` on the work line, the step's seconds from `LockRepair.Steps`;
    `ShowDisturbance` counts the seconds left from `Disturbances.ForLockRepair`. With `Job` 0, `JobText.Steps` gets
    `lockBreaks: job.LockNow is not null`. Prints: `match: the lock's repair opens` when `Job` turns 1, and
    `match: the lock <now> of at most <max>` when either changes; `match: on step <n>` as today for each job.

- [ ] **Step 1: Write the failing tests.**
  - `SiloRepairPresetTests.ItLoadsWithTheSiloAndTheRepair`: name `silo-repair`, `Silo` and `Repair` true, two crates
    (torch, tool), both places within reach, the same places and crates as `silo-two`.
  - `PresetTests.TheRepairNeedsTheSilo`: `"repair": true` without `"silo"` throws; an older preset without the key has
    `Repair` false.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~SiloRepairPreset|FullyQualifiedName~PresetTests"`.
- [ ] **Step 3: Implement** `Preset`, the preset file, `Program.cs`, `CellHost` and `Match.cs`. The host's choice of
  forms is its only logic; keep it to the `WorkedJob` switch above.
- [ ] **Step 4: Run all test projects and the strict build** (with the client and the bots). Expected: green,
  0 warnings.
- [ ] **Step 5: Commit** "The silo-repair preset, the repair's log lines, and the client's repair panel".

**The controller then, not an implementer** (on the AI's own isolated network, never while the owner plays):
- runs the bot check, small form and the full form once: green, every line as in PR 36.1;
- draws the two-close frames: byte-identical; checks coverage;
- draws a scratch run of `silo-repair` (timelines not committed; a fresh ledger): the headless timeline partner joins
  first (player 1, place 0, the torch) and the drawn window second (player 2, place 1, the breaching tool); both use
  `pick_up`, `hand` and `way` to fast. A checkpoint at the lock with the panel's
  `2. bypass the lock · 30 s · heard to 20 m, felt to 5 m · breaks the lock` and the fast way line
  `… loses no ore, breaks the lock · chosen`; the log's `lock: player <id> broke the silo's lock, fast`. Both lift;
  a checkpoint after the lift with the panel's `the lock's repair: 3 steps, …` and `the lock: broken, 0 of at most
  100`. Player 2 turns to safe and holds `work` alone through the three steps, answers the countdown at step 3 with
  `ability 1`; a checkpoint at the end with `the lock is mended: 70 of at most 80, it was at most 100`; the log has
  `work: player 2 done repair step 1, safe` to step 3 and `lock: mended, 70 of at most 80; it was at most 100`;
- opens the PR with the body below.

**The PR body opens with "What the owner plays, and answers":**

`Sentences: sentences/lock-repair.feature (the owner puts it on main before playing; drafted in the conversation)`

1. The lock's price is on the screen before the choice.
   - Given `tools/play.ps1 <this pull request> -Preset silo-repair`, the first window with the cutting torch (**E**
     twice, **H**) and the second with the breaching tool (**E** twice, **H**), and the casing done fast (**Q** to
     fast, **F** held)
   - When I look at the panel at the lock
   - Then step 2 reads "2. bypass the lock · 30 s · … · breaks the lock", and the fast way line "… loses no ore,
     breaks the lock · chosen"
2. Fast through the lock breaks it.
   - Given that
   - When the lock is bypassed fast (**F** held), and the vessel and the lift done fast with both windows
   - Then the log says "lock: player <id> broke the silo's lock, fast", and after the lift the panel reads "the lock's
     repair: 3 steps, …" and "the lock: broken, 0 of at most 100", with "you hold 450 ore, on one anchor point" under it
3. The repair is field work in steps.
   - Given the second window at the silo after the lift, the breaching tool in hand
   - When I press **Q** to safe and hold **F**, letting go once in the middle of a step
   - Then the work line reads "working: open the cover, safe, …", letting go "let go: … stays at …", and each step is
     marked "done" on the panel as it ends
4. The lock's countdown comes back in the test.
   - Given step 3, "set and test it", safe
   - When the lock counts toward an alarm at 20 s and I press **2** (*Freeze the Counter*)
   - Then the line says the countdown was answered, and no alarm sounds
5. It is not what it was.
   - Given the three steps done safe
   - When I look at the work line
   - Then it reads "the lock is mended: 70 of at most 80, it was at most 100", and the log "lock: mended, 70 of at most
     80; it was at most 100"
6. Mended fast, it is worse.
   - Given a new start, the lock broken as above
   - When the repair is done fast (**Q** to fast, **F** held), the countdown answered with **2**
   - Then it reads "the lock is mended: 50 of at most 50, it was at most 100"
7. Every step is a checkpoint.
   - Given a new start, the first window halfway through "mend the springs"
   - When it lets go and the second window holds **F**
   - Then the log says "work: player 2 takes over repair step 2 from player 1: … s done over", and the step starts
     from 0
8. The bot check still holds.
   - Given this pull request's code
   - When I start `tools/bot-check.sh` and it ends
   - Then every line reads as in PR 36.1, and the last line is `bot check: green`

```
1. holds / does not hold: …
2. holds / does not hold: …
3. holds / does not hold: …
4. holds / does not hold: …
5. holds / does not hold: …
6. holds / does not hold: …
7. holds / does not hold: …
8. holds / does not hold: …
The figures feel: … (the repair fast 75 s, quiet 315 s, safe 180 s; the maximum 20 lower, 10 more per fast step; the lock whole 70 of at most 100, mended 70 of at most 80)
```

Below the sentences: the scratch frames, the `lock:` and `work: … repair step` lines, the figures table (labelled the
AI's first figures of 21 December 2026), the Rulings, the questions, "Protocol version 26 (JobNow gains Job, LockNow,
LockMax and LockLowered)", "silo-two is unchanged; the repair is played on silo-repair", and "No locked path; the
sentence file is the owner's to put on main."

---

## Questions only the owner can answer (for the morning report)

1. **What breaks the lock (Ruling 1)?**
   - (A) The lock's step finished fast, shown before the choice, as built. The AI's recommendation: it is 3.8's fixed
     price of fast, "damages what you are working on", and no chance decides.
   - (B) Also the alarm going off unanswered.
   - (C) Only the alarm going off; fast costs nothing on the lock.
2. **Durability and what a repair restores (Rulings 2, 5).**
   - (A) Wear is durability lost (the lock whole 70 of at most 100); mending gives back what it was, at most the new
     maximum, as built. The AI's recommendation: breaking and mending then never improves a thing.
   - (B) Mending fills it to the new maximum (80 of at most 80).
   - (C) Wear and durability are two numbers; the owner says how they meet.
3. **When the repair can be worked (Ruling 3).**
   - (A) Once the silo's job is done and its lock broken, as built. The AI's recommendation: one job at a time at the
     silo, so F needs no choice.
   - (B) At once when it breaks, beside the silo's steps (a key to choose the job).
   - (C) Only by someone who did not break it.
4. **What a repair costs the maximum (Ruling 4).**
   - (A) 20 every time, 10 more per fast step, as built. The AI's recommendation: the repair always costs (8.7), and
     fast costs more (3.8).
   - (B) Only fast costs; quiet and safe mend it whole.
   - (C) The owner sets the figures.
5. **Parts and tools (Ruling 7).**
   - (A) No parts until crafting (7.7) and no tool to work it, as built. The AI's recommendation: nothing of 7.7
     exists yet.
   - (B) A part crate that the repair uses up.
   - (C) The breaching tool in hand to work it.
6. **The lock across a replaced cell server (Ruling 10; batch 33's question 3 and batch 36's question 6, still open).**
   - (A) As it is: not saved. (B) Saved with the silo, in a pull request of its own before stage E. The AI's
     recommendation: (B), since 3.8 says the progress lies in the thing.
7. **The figures** are the AI's first: the reply form's last line asks.

**Notes, not questions:** melting down to recycled scrap (8.7) needs the smelter of stage E; small things mended in
fifteen seconds (3.8, 7.6) and repair of vehicles and harvesters wait for them; 36.2 is parked, so this batch is
played with the owner's two windows, as 36.1 was, with no third client.

---

## Sentence file (a draft for the owner, who puts it on `main`)

`sentences/lock-repair.feature`:

```gherkin
Feature: The silo's lock, broken and repaired

  Scenario: The lock's price is on the screen before the choice
    Given the preset silo-repair, the casing done fast
    When I look at the panel at the lock
    Then the fast way reads breaks the lock

  Scenario: Fast through the lock breaks it
    Given the lock bypassed fast, and the vessel and the lift done with both windows
    When the silo is done
    Then the panel shows the lock's repair and the lock broken, 0 of at most 100

  Scenario: The repair is field work in steps
    Given the second window at the silo after the lift
    When I hold F in the safe way and let go once
    Then the step stays where it was, and each step is marked done as it ends

  Scenario: The lock's countdown comes back in the test
    Given set and test it, safe
    When the lock counts toward an alarm and I press 2
    Then the countdown is answered and no alarm sounds

  Scenario: It is not what it was
    Given the three steps done safe
    When I look at the work line
    Then the lock is mended: 70 of at most 80, it was at most 100

  Scenario: Mended fast, it is worse
    Given the repair done fast
    When I look at the work line
    Then the lock is mended: 50 of at most 50, it was at most 100

  Scenario: Every step is a checkpoint
    Given the first window halfway through mend the springs
    When it lets go and the second window holds F
    Then the step is done over from 0
```
