# Batch 33: the progress lies in the thing; anyone can go on, and a half step is done over (D8) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The silo's job stops being each player's own and becomes the silo's: one count of steps done, one step in
progress, one way, one disturbance watch, one price, held by the cell the silo stands in. Whoever stands at the silo
sees the steps done there and can go on. One hand works it at a time. The hand keeps it while it holds F within reach.
Once it lets go, walks off or leaves, another member who holds F takes the hand. If that member takes over in the middle
of a step, the step's turns go back to 0 ("a half step is done over"). At a checkpoint (a finished step), nothing is
lost. The owner's sentence: *a friend finishes the job I began* (D8).

**Architecture:**
- **What exists today (batch 32, on this branch).** `Gametest.Logic.Work.JobProgress` (`StepsDone`, `TurnsIntoStep`,
  `Way`, `ChooseWay` keeping the share, `StartStepOver`, `WorkOneTurn`), `DisturbanceWatch` (`See`, `Answer`,
  `NextStep`), `Silo` (four steps, `InReach` 350 cm, `Ore` 1000, `ThingId`). In `Cell` every `Member` has its own
  `Job` (a `JobProgress`), its own `Watch` and its own `AlarmUntil`. A member that is adopted or taken up starts
  fresh (batch 27's Ruling 4; batch 31's Ruling 8). `Cell.SiloOre` is already the cell's, not the member's. A finish
  in a way with a price takes it at once and books `ThingBookings.LoseOre(player, step, ore, server, fence, turn)`. Two
  members who each finish the vessel fast pay twice (batch 29's Ruling 5: "until D8"). `Cell.Work` sends a `JobNow`
  (tag 22, keys 0–8) whenever anything but the turns changes. `JobPause` has None 0, OutOfReach 1, NotStill 2,
  HandsBusy 3. `Cell.TryUseAbility` answers the member's own watch within reach. The host logs `work:`,
  `disturbance:` and `gear:` lines. Wire version 20. Every cell server of a silo world has `Cell.Silo` set. The silo
  stands 1 km from the border, so only the cell it stands in ever has a member within its reach.
- **One PR, 33.1.** A pure `SiloJob` (the progress, the watch, and the hand) in `Gametest.Logic.Work` (Task 1). The
  words and the wire (Task 2): `JobPause.OtherHand` 4, `JobNow` key 9 `OtherHand`, version 21, `JobText`'s new lines.
  The cell holds one `SiloJob`, chooses the hand each turn, logs a change of hands, and gets the preset `silo-two`
  (Task 3). The client (Task 4).

**Tech Stack:** .NET 10, MessagePack, Godot 4.7.1 .NET, xUnit, Stryker.NET. No new package.

**Spec:** the roadmap `docs/superpowers/specs/2026-12-20-batches-21-37-roadmap.md` (on `main`), approved by the owner
on 20 December 2026. Its relevant parts are the row "33 | D8 | the progress lies in the thing: anyone can go on, a half
step is done over | 1" and "What the owner is asked" points 2 (the AI's first figures in one labelled table), 3 (plain
boxes) and 5 (no locked path). `docs/steps.md` D8 (the sentence above). Concept 3.8: "Every step is a checkpoint, and
the progress lies in the thing. Completed steps belong to the thing. Anyone can continue where the work stopped,
including whoever drove the workers away. A step left half done is done over"; "Hold to work, release to look around
… the step stays where it was"; the example's step 3 ("The infiltrator takes over"). The owner's decisions of 20
December 2026: abilities on 2 and 3; disturbances shown in advance; letting go of F pauses the step and its countdown;
only the vessel's fast step costs ore. Batch 29's open question 3 ("two players at one silo each pay … until D8") is
settled here (Ruling 6).

## Global Constraints

- **Branch.** PR 33.1 = Tasks 1–4 on `batch33/pr1-progress`, stacked on `batch32/pr1-swap` (PR 32.1).
- **The PR stands on its own and keeps the bot check green**, small and full form, every line as in PR 32.1. No bot
  works the silo, no bot preset changes, and the bot check gains no line (Ruling 12).
- **Only D8.** This PR adds none of the following: "do it all safely" (D9); steps side by side or a step that needs two
  (D10); a save of the silo (Ruling 8, question 3); a new disturbance, ability, way, step time, sound or price.
  `System.Random` is not used, and the only clock is the server turn.
- **The AI's first figures of 20 December 2026, one table.** Label it so in `SiloJob`'s doc comment, the PR body and
  the report:

  | Figure | Value | Where |
  |---|---|---|
  | The silo's job | one per cell; the silo's steps done, step in progress, way, watch and ore | `Cell` (`SiloJob`) |
  | Hands at once | one: the hand; anyone else who holds F waits (`JobPause.OtherHand`) | `Cell.Work` |
  | The hand keeps the silo | while it holds F, is heard, is within reach (350 cm) and is not downed | `Cell.Work` |
  | Another takes the hand | the first turn it would work while the hand does not keep the silo; the lowest player id if several | `Cell.Work` |
  | A half step on a change of hands | done over: the step's turns to 0 and its watch fresh; no time limit | `SiloJob.TakeHand` |
  | A change of hands at a checkpoint (0 turns into the step) | nothing lost | `SiloJob.TakeHand` |
  | The same hand coming back (let go, walked off, handed over and back, left and joined) | goes on where it stood | `SiloJob.TakeHand` |
  | Fast's ore | the silo pays it once per finished step; the booking names the player whose turn finished it | `Cell.Work` |
  | The preset `silo-two` | places 2 m west and 2 m east of the silo's centre, the torch 1 m from the first, the breaching tool 1 m from the second | `cluster/presets/silo-two.json` |

- **The wire changes once: version 20 → 21** (`Protocol.Version`). `JobNow` gains, after `Alarm`:
  `[property: Key(9)] bool OtherHand = false`, which is true when the current step has turns worked by another player
  (working it would start it over). An older `JobNow` reads false. `JobPause` gains `OtherHand = 4` ("another player
  holds the silo"). No other message changes. That includes `PlayerState` (the ≤ 24-byte test stays exactly as it is),
  `HandOver`, `SaveRequest`, `BackpackNow`, `UseAbility` and `AbilityUsed`. `CodecTests.ProtocolVersionIsTwenty` and
  `SavingCodecTests.TheProtocolVersionIsStillTwenty` become `ProtocolVersionIsTwentyOne` and
  `TheProtocolVersionIsTwentyOne` (Ruling 11).
- **The cell server's new log lines**, exactly (`<n>` is the step counted from 1, `<s>` is whole seconds rounded
  down):
  - a change of hands in the middle of a step: `work: player <to> takes over step <n> of the silo from player <from>:
    <s> s done over`;
  - a change of hands at a checkpoint: `work: player <to> goes on with step <n> of the silo after player <from>`.
  The first hand a silo ever has gets no line. Every `work:`, `disturbance:` and `gear:` line of batches 27–32 is
  unchanged. The `work: … done step …` line names the player whose turn finished the step.
- **The HUD:** no new label. The work line gets two new forms (Task 2), each ≤ 72 characters (pinned). The steps panel
  is unchanged: it already marks each step `· done` / `· next`, and it now shows the silo's steps, not the player's.
- **Unchanged:** the two-close frames (no silo); every committed preset file (`silo-two.json` is new); one member's
  work at the silo, to the turn. Every one-member test of `CellWorkTests`, `CellDisturbanceTests`, `CellAbilityTests`
  and `CellSwapTests` passes unchanged, except the lines of Ruling 13. Also unchanged: the bot check's lines, floors and
  standing faults; the steps' times, sounds and prices; the disturbances' table; the ledger's bookings and keys; the
  save.
- **Every build and test:**
  - TDD.
  - No `==` on floats in tests, no `System.Random`, and no underscores in test names.
  - Strict build `dotnet build Gametest.slnx -warnaserror -p:TreatWarningsAsErrors=true -p:EnableNETAnalyzers=true
    -p:AnalysisLevel=latest-recommended -p:EnforceCodeStyleInBuild=true`, with 0 warnings.
  - Coverage ≥ 80 %.
  - Stryker ≥ 80 % on the changed `Gametest.Logic` file (`Work/SiloJob.cs`), with a temporary config whose `mutate`
    is limited to it (never committed).
- **No locked path** is touched: not `.github/`, `.claude/`, `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`,
  `sentences/`, `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`, `bank/`,
  `Directory.Build.*`, `.editorconfig`, `*.globalconfig`. None is needed: the rules are code, and the preset is in
  `cluster/presets/`. If one turns out to be needed, the PR stops there and asks. Never `git add -A`; every commit names
  its paths.
- **The PR body** starts with `## What the owner plays, and answers`: numbered Given/When/Then sentences, then a fenced
  reply form that ends with a figures line. The sentences are below Task 4.

## Review Focus

1. **One silo, one count.** No turn counts twice: two members holding F at once count one turn between them. Steps
   done, the ore, the way and the watch are the silo's. The vessel finished fast loses 100 ore once, whoever finished
   it (Task 3, `TwoHoldingCountOneTurn`, `TheVesselIsPaidOnce`).
2. **The hand keeps the silo while it holds.** Letting go, leaving reach, being downed, being handed over or leaving
   gives it up. Walking within reach (`NotStill`) or swapping tools (`HandsBusy`) while F is held does not, so a
   friend's held F cannot steal a half step during a swap (Task 3, `TheHandKeepsTheSiloWhileItHolds`,
   `ASwapDoesNotGiveTheSiloAway`).
3. **A half step costs exactly its turns, and only on a change of hands.** A change at a checkpoint costs nothing. The
   watch starts fresh only when a step is done over. A casing done over by its binding stays settled, as batch 31
   says (Task 1, `SiloJobTests`; Task 3, `ATakeOverAtACheckpointLosesNothing`).
4. **Your own half step waits for you.** Letting go for any time, walking 20 m off and back, being handed to another
   cell and back, and leaving and joining under the same id all go on where the step stood (Task 3,
   `TheSameHandGoesOnAfterAnyPause`, `AHandOverAwayAndBackKeepsTheHalfStep`, `LeavingAndJoiningKeepsTheHalfStep`).
5. **What another member is told is the silo, and it is told on arrival.** A member that joins while two steps are
   done is sent `StepsDone` 2 in the next `JobNow`, with `OtherHand` set when the third is begun. Its own way is
   shown until it works. Two cells given the same inputs send the same messages (Task 3,
   `AnArrivingMemberIsToldTheStepsDone`, `TwoCellsShareTheSiloAlike`).

## Rulings (the AI's, recorded for the owner's morning report)

1. **The progress lives in the silo, held by the cell it stands in.** `Cell` holds one `SiloJob` in place of each
   member's `Job` and `Watch`. Every silo cell has one, but only the cell the silo stands in ever has a member within
   reach (the silo is 1 km from the border). So a hand-over of a *player* never moves the progress: the silo stays,
   and the player may come back to it. *If wrong:* the silo becomes a thing carried in a hand-over; it never moves.
2. **One hand at a time** (D10 is several hands). The hand is the player whose turns the step in progress holds, or
   who last worked it. The hand keeps the silo while it holds F, is heard, is within reach and is not downed; standing
   still and free hands are then needed only to count. While the hand keeps it, anyone else who holds F waits:
   `JobPause.OtherHand`, "another hand is on the silo: the work waits". Otherwise, the member that would work this
   turn takes the hand (the lowest id when several would). *If wrong:* question 2.
3. **"A half step is done over" means a change of hands in the middle of a step.** When another member takes the
   hand, the step's turns go back to 0 and its watch starts fresh (`SiloJob.TakeHand`). This is the price of changing
   hands between checkpoints. At a checkpoint (0 turns into the step) nothing is lost. The same hand coming back after
   any time, from anywhere, goes on, because letting go pauses the step (the owner's decision). No timer. *If wrong:*
   question 1.
4. **The way is the hand's.** The silo's way follows the wish of the member that works this turn. While no one works,
   it follows the hand's wish, wherever the hand is, as a member's own way does today. A member that is not the hand
   is told its own wanted way in `JobNow.Way`: the way it would work in if it took the hand. When it takes the hand,
   the silo takes that way (the share is kept, batch 28; after a done-over step there is none to keep). *If wrong:*
   one line in `Cell.Work` and one in `JobOf`.
5. **The disturbance is the silo's; the alarm is the worker's.** The watch counts in the silo's step turns. Any
   member within reach may answer a counting disturbance with the right ability, because it belongs to the thing (3.8:
   "whoever is not working keeps watch"). The log names who answered. The alarm still sounds in the signature of the
   member whose turn set it off: the worker, or the hand whose change of way set it off (batch 31's Ruling 6: the silo
   has no signature). A step done over by a change of hands meets its disturbance again; a casing done over by its
   binding does not (batch 31's Ruling 4). *If wrong:* question 4 (only the hand answers), or one check in
   `TryUseAbility`.
6. **Fast's ore is the silo's, paid once per finished step.** Since the job is one, the vessel is finished once and
   loses 100 once, whoever finished it and however many worked it. The price is that of the way the step is finished
   in (batch 29's Ruling 4). A takeover in the middle of the vessel step does the step over, so the new hand's way
   decides the price. The booking is unchanged: `LoseOre(player, …)`, with the player whose turn finished the step.
   This settles batch 29's question 3. *If wrong:* the booking's key made per silo and step (`lose-ore-silo-<n>`) so
   that even a replaced server cannot pay twice.
7. **What a member sees on arrival.** The steps panel already marks each step `· done` / `· next`, and it now shows
   the silo's steps, so an arriving player sees what has been done. A step another hand has begun says so on the work
   line: `hold F to bypass the lock, fast: begun by another hand, it starts over`. It shows no seconds, because a
   watcher's `JobNow` is not resent as the other's turns count. The ore line is the silo's, as before. *If wrong:*
   words only, or a `JobNow` sent to watchers every second (more traffic).
8. **The silo is not saved in this batch.** A replaced cell server starts the silo fresh and full, as every member's
   job did before (batch 27's Ruling 4, batch 29's Ruling 8), and the ledger's ore stays the truth. Saving it needs
   a `SaveRequest` field, a store table and a take-up from the save. That is a pull request of its own (question 3).
   *If wrong:* question 3 (B).
9. **A member that leaves the cell leaves the silo as it was.** Leaving, being released for a hand-over, or freezing
   (its state not heard for 10 turns) gives up the hand's hold, but the hand stays that player's id. Its half step
   waits for it until someone else works the silo. *If wrong:* the half step done over when the hand leaves the cell
   (question 1, C).
10. **A new preset, `silo-two`**, for the owner's two windows, mirroring the example in 3.8: the first window has the
    torch for the casing, and the second has the breaching tool for the lock, the step it takes over. `silo-tools` and
    `silo-pack` are unchanged and still play as one hand.
11. **The wire changes once (version 21).** A watcher must know that the step in progress is another's, because
    working it would do it over. That cannot be told without a field, since a watcher's `TurnsIntoStep` is not
    resent as it grows. `JobPause` gains a value, as in batch 32. *If wrong:* the line in Ruling 7 dropped, and the
    version stays 20.
12. **The bots need nothing, and the bot check gains no line.** No bot works the silo. *If wrong:* a working bot,
    after D9.
13. **The only changed lines of older tests.**
    - `CellWorkTests.TheSecondPlayerHasItsOwnJob` is removed. Its opposite is Task 3's `TheSecondPlayerWaitsForTheHand`.
    - `CellWorkTests.EveryMemberIsToldTheOre`: member 2 is now told the silo's steps. The test's two assertions on
      `toTwo` become: the first message to 2 in the window is
      `new JobNow(3, 0, false, (byte)JobPause.None, (byte)WorkWay.Safe, 900)`, and every message to 2 in the window
      has `Ore` 900.
    - The two version tests (Ruling 11).
    - `CellWorkTests.AnAdoptedPlayerStartsAFreshJob` and `AnAdoptedPlayerStartsSafe`, and
      `CellDisturbanceTests.AnAdoptedMemberStartsWithoutTheAlarm`, stay as they are: the adopting cell's silo is
      fresh. Each gets a one-line comment saying so.
    If any other older test fails, the implementer stops and reports it to the controller instead of changing it.

---

## PR 33.1: the progress lies in the silo (`batch33/pr1-progress`)

### Task 1: the silo's job and its hand (pure, Logic)

**Files:**
- Create: `src/Gametest.Logic/Work/SiloJob.cs` (with `HandChange`)
- Test: create `tests/Gametest.Logic.Tests/Work/SiloJobTests.cs`

**Interfaces:**
- Produces:
  - `public readonly record struct HandChange(int From, int To, int Step, int TurnsDoneOver)`. `From` is the old hand
    (0 for none). `Step` counts from 1. `TurnsDoneOver` is 0 at a checkpoint.
  - `public sealed class SiloJob`. The doc comment holds the figures table.
    - `SiloJob(IReadOnlyList<JobStep> steps)` builds `Progress = new JobProgress(steps)`, which throws for null or
      empty.
    - `public JobProgress Progress { get; }`.
    - `public DisturbanceWatch Watch { get; } = new();`.
    - `public int Hand { get; private set; }` is 0 until the first `TakeHand`.
    - `public HandChange? TakeHand(int playerId)` throws `ArgumentOutOfRangeException` for `playerId` < 1, and
      returns null when `playerId == Hand` or `Progress.Done`. Otherwise it reads `turns = Progress.TurnsIntoStep`. When
      `turns > 0` it calls `Progress.StartStepOver()` and `Watch.NextStep()`. It sets `Hand = playerId` and returns
      `new(oldHand, playerId, Progress.StepsDone + 1, turns)`.
    - `public bool InOtherHands(int playerId) => !Progress.Done && Progress.TurnsIntoStep > 0 && Hand != playerId;`.

- [ ] **Step 1: Write the failing tests** (`SiloJobTests`, `Silo.Steps`, 10 turns a second).
  - `ANewSiloHasNoHand`: `Hand` 0, `StepsDone` 0, `InOtherHands(1)` false.
  - `TheFirstHandLosesNothing`: `TakeHand(1)` is `(0, 1, 1, 0)`, and `Hand` is 1.
  - `TheSameHandIsNoChange`: after `TakeHand(1)` and 50 worked turns, `TakeHand(1)` is null and the turns are still 50.
  - `AnotherHandMidStepDoesItOver`: hand 1, 120 turns into step 1, fast, the watch `Counting` (seen at 120 with the
    casing). Then `TakeHand(2)` is `(1, 2, 1, 120)`, the turns are 0, `StepsDone` is 0, the watch is `Ahead` with kind
    `None`, and `Hand` is 2.
  - `AnotherHandAtACheckpointLosesNothing`: hand 1 finishes step 1 (400 turns, fast). Then `TakeHand(2)` is
    `(1, 2, 2, 0)` and `StepsDone` is 1.
  - `ACheckpointKeepsASettledWatch`: the watch `WentOff` at 0 turns (the casing done over by its binding). Then
    `TakeHand(2)` leaves `Phase` `WentOff`.
  - `InOtherHandsIsAboutTheTurns`: hand 1 at 0 turns gives `InOtherHands(2)` false. At 1 turn, `InOtherHands(2)` is
    true and `InOtherHands(1)` false. When done, it is false for both.
  - `ADoneSiloChangesNoHand`: all four steps done, then `TakeHand(2)` is null and `Hand` is 1.
  - `NoPlayerThrows`: `TakeHand(0)` and `TakeHand(-1)` throw. `new SiloJob([])` throws `ArgumentException`.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Logic.Tests --filter
  "FullyQualifiedName~SiloJob"`.
- [ ] **Step 3: Implement** the signatures above.
- [ ] **Step 4: Run all test projects, the strict build, and Stryker on `Work/SiloJob.cs`** (temporary config).
  Expected: green, 0 warnings, ≥ 80 %.
- [ ] **Step 5: Commit** "The silo's job has one hand, and another hand mid-step does the step over".

### Task 2: the words and the wire (pure, Rules)

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (`Protocol.Version` 21; `JobNow` key 9 and its doc comment;
  `JobPause.OtherHand = 4` with the doc comment "another player holds the silo"), `src/Gametest.Rules/JobText.cs`
- Test: modify `tests/Gametest.Rules.Tests/Protocol/CodecTests.cs`, `Protocol/SavingCodecTests.cs`,
  `tests/Gametest.Rules.Tests/JobTextTests.cs`

**Interfaces:**
- Consumes: Task 1 (`HandChange`).
- Produces:
  - `JobNow(…, [property: Key(9)] bool OtherHand = false)`.
  - `JobText.Work(int stepsDone, int secondsDone, bool working, JobPause pause, bool held, WorkWay way, int ore, bool
    otherHand = false)`. The new forms, in this order after `HandsBusy`:
    - `held && pause == JobPause.OtherHand` → `another hand is on the silo: the work waits`;
    - then, after `working`: `otherHand` → `hold F to <step>, <way>: begun by another hand, it starts over`.
    Every other form is as today, and a done silo is as today whatever `otherHand` is.
  - `JobText.HandLine(HandChange change, int turnsPerSecond)` returns
    `work: player <To> takes over step <Step> of the silo from player <From>: <TurnsDoneOver / tps> s done over` when
    `TurnsDoneOver > 0`. Otherwise it returns `work: player <To> goes on with step <Step> of the silo after player
    <From>`. A `From` < 1 or `turnsPerSecond` < 1 throws `ArgumentOutOfRangeException`.

- [ ] **Step 1: Write the failing tests.**
  - `CodecTests`:
    - `AJobNowWithAnotherHandRoundTripsAndAnOlderOneReadsFalse`: `new JobNow(1, 0, false, 4, 2, 1000, 0, 0, false,
      true)` round-trips with `OtherHand` true and `Pause` 4. A nine-element array reads `OtherHand` false.
    - `ProtocolVersionIsTwentyOne`, which replaces `ProtocolVersionIsTwenty`.
  - `SavingCodecTests`: `TheProtocolVersionIsTwentyOne`, which replaces `TheProtocolVersionIsStillTwenty`.
  - `JobTextTests`:
    - `AnotherHandMakesTheWorkWait`. Held, pause `OtherHand`, stepsDone 1, fast: `another hand is on the silo: the work
      waits`. Not held: not those words.
    - `AStepBegunByAnotherSaysItStartsOver`. stepsDone 1, fast, not working, not held, `otherHand` true: exactly
      `hold F to bypass the lock, fast: begun by another hand, it starts over`. The same with `secondsDone` 12 (no
      seconds shown). With `working` true: today's working line.
    - `ADoneSiloIgnoresAnotherHand`: stepsDone 4 and `otherHand` true give today's open line.
    - `EveryNewWorkLineFits`: for each step and way, both new forms are ≤ 72 characters. The longest, `hold F to
      release the vessel, quiet: begun by another hand, it starts over`, is pinned.
    - `HandLineSaysWhatWasDoneOver`: `(1, 2, 2, 105)` at 10 gives `work: player 2 takes over step 2 of the silo from
      player 1: 10 s done over`. `(1, 2, 2, 0)` gives `work: player 2 goes on with step 2 of the silo after player 1`.
      `(0, 2, 1, 0)` throws.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~Codec|FullyQualifiedName~JobText"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all test projects and the strict build** (with the client). Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The words for another hand on the silo, protocol version 21".

### Task 3: the cell holds the silo's job, chooses the hand, and logs it; the preset

**Files:**
- Modify: `src/Gametest.Rules/Cell.cs`, `src/Gametest.CellServer/CellHost.cs`
- Create: `cluster/presets/silo-two.json`
- Test: create `tests/Gametest.Rules.Tests/CellSiloHandTests.cs`, `SiloTwoPresetTests.cs`; modify
  `CellWorkTests.cs` (Ruling 13)

**Interfaces:**
- Consumes: Tasks 1 and 2.
- Produces:
  - `Cell`: a private `readonly SiloJob silo = new(Gametest.Logic.Work.Silo.Steps)`. `Member.Job` and `Member.Watch`
    are removed. `Member.AlarmUntil`, `JobSent` and `JobState` stay.
  - `public int SiloHand => silo.Hand;` (for tests and the host).
  - `public IReadOnlyList<HandChange> HandsChanged { get; private set; } = [];`. It holds the changes of the last
    counting `Work` call with `From` ≥ 1, and is empty after a call that did not count, as `Finished` is.
  - `Cell.Work(turn)` works in this order. The doc comment is rewritten to match.
    1. For each member, as today: `wishes`, `inReach`, `still`, `swapping`, not downed. `holds = wishes && inReach &&
       !downed`. `could = holds && still && !swapping && !silo.Progress.Done`.
    2. The hand keeps the silo when `silo.Hand` is a member and its `holds` is true. Then the worker is the hand if
       its `could` is true, else no one. Otherwise the worker is the lowest-id member whose `could` is true, else no
       one.
    3. If there is a worker: `silo.TakeHand(worker)`, adding the change to `HandsChanged` when `From` ≥ 1. If the
       worker's wanted way is a way and differs, `silo.Progress.ChooseWay`. Then one `WorkOneTurn`, the price, the
       watch's `NextStep` on a finish and `Finished` as today, under the worker's id.
       If there is no worker and `silo.Hand` is a member whose wanted way is a way and differs: `ChooseWay`.
    4. With `Disturbs` and the silo not done, `silo.Watch.See` runs once per turn, as today. Its `Disturbed` entry,
       and the alarm on the lock going off, go to the worker, else to the hand if it is a member, else the change is
       listed under `silo.Hand`, and no alarm sounds. The casing going off calls `silo.Progress.StartStepOver()`.
    5. Each member's pause, in this order: not `wishes` → None; not in reach → OutOfReach; not still → NotStill;
       swapping → HandsBusy; `could` but not the worker → OtherHand; else None. `JobState` is `(member is the worker
       && !Done, pause)`.
    6. `JobNow` and `JobSent` as today.
  - `JobOf(member)`: `StepsDone`, `TurnsIntoStep` and the ore are the silo's. `Way` is `silo.Progress.Way` for the
    hand, and for anyone else its wanted way when that is a way, else the silo's way. `Disturbance` and
    `DisturbancePhase` are the silo watch's. `Alarm` is the member's own. `OtherHand` is
    `silo.InOtherHands(playerId)`.
  - `TryUseAbility`: the counting kind and the answer are the silo watch's, answered by any member within reach
    (Ruling 5). `AbilityPress.Counting` is the silo's counting kind.
  - `CellHost`: after the `work: … done step` lines, one `JobText.HandLine(change, ServerTurnsPerSecond)` line per
    `cell.HandsChanged`. The comment on `AddJob` now says "the silo's job as this cell holds it".
  - `silo-two.json`: name `silo-two`, seed 1, clock 10:00 fixed, weather clear and fixed, `silo` true.
    - Places: (−110 200, −300) heading 9000, facing east toward the silo; (−109 800, −300) heading −9000, facing west.
    - Crates: `torch` at (−110 200, −200), `tool` at (−109 800, −200). Each is 1 m from its own place and 4.1 m from
      the other.
    - Checkpoint frame 120 `silo-two`.

- [ ] **Step 1: Write the failing tests.**
  - `CellSiloHandTests`. The helpers are as in `CellWorkTests` and `CellDisturbanceTests`: members 1 at (AtX, 0) and 2
    at (AtX, −500), both in reach, fast. A `Step(cell, turn, one, two)` sends both members' states (working or not,
    x, z, way) and then calls `Work` and `Tick`.
    - `TheSecondPlayerWaitsForTheHand`: both hold F from turn 1. Member 1 works 100 turns. Member 2 gets
      `Working` false, pause `OtherHand` and `OtherHand` true from turn 2.
    - `TwoHoldingCountOneTurn`: both hold F for 400 turns. Step 1 is done once, at turn 400, `Finished` names 1, and
      `StepsDone` is 1 for both members.
    - `TheHandKeepsTheSiloWhileItHolds`: member 1 holds F but walks within reach for 20 turns (`NotStill`) while 2
      holds F. Nothing counts, 1 stays the hand, and the turns are unchanged. 1 lets go: next turn 2 takes the hand,
      the turns go to 0, and `HandsChanged` is `[(1, 2, 1, t)]`.
    - `ASwapDoesNotGiveTheSiloAway`: member 1 swaps tools with F held (40 turns, `HandsBusy`) while 2 holds F. 1
      stays the hand, and at the swap's end 1 counts on.
    - `ATakeOverMidStepDoesItOver`: 1 works step 2 for 100 turns and lets go. 2 holds F: `HandsChanged`
      `[(1, 2, 2, 100)]`, and the step is counted from 0 under 2. The vessel and the lift are then finished under 2.
    - `ATakeOverAtACheckpointLosesNothing`: 1 finishes step 1 and lets go at 0 turns into step 2. 2 holds F:
      `[(1, 2, 2, 0)]`, and `StepsDone` stays 1.
    - `TheSameHandGoesOnAfterAnyPause`: 1 works 100 turns of step 1, walks 20 m away for 3000 turns and back, and
      holds F. It counts from 100, and `HandsChanged` is empty.
    - `AHandOverAwayAndBackKeepsTheHalfStep`: 1 at 100 turns is released, adopted by another cell, released there and
      adopted back. It is the hand and counts from 100. A fresh member 2 meanwhile sees `OtherHand` true.
    - `LeavingAndJoiningKeepsTheHalfStep`: 1 `Leave`s at 100 turns and `Join`s again under id 1. It goes on from 100.
    - `ALeftHandsHalfStepIsDoneOverByAnother`: 1 leaves at 100 turns. 2 holds F: `[(1, 2, 1, 100)]`.
    - `AnArrivingMemberIsToldTheStepsDone`: 1 finishes two steps and works 10 turns of the third. Member 3 joins at
      (AtX, 0). Its first `JobNow` is `StepsDone` 2, `TurnsIntoStep` 10, not working, pause None, `Way` Safe (its
      own), `OtherHand` true. Its `Way` turns to Fast when it wishes fast.
    - `TheWayIsTheHands`: 1 is the hand, fast, and 2 wishes quiet while waiting. The silo stays fast. 1 tells fast and
      2 tells quiet. When 2 takes over at a checkpoint, the silo turns quiet.
    - `TheVesselIsPaidOnce`: 1 finishes steps 1 and 2 fast, and 2 finishes the vessel and the lift fast. `SiloOre` is
      900, and `OreLosses` holds exactly one `LoseOre(2, 3, 100, …)`. Both members are told 900.
    - `AnotherMemberMayAnswer`: 1 works the lock fast with the torch in hand. 2, within reach with the breaching tool
      in hand, presses slot 1 while it counts. The press is answered (`AbilityPress.Answered` true), and the watch
      reads `Answered` in both members' `JobNow`. Member 2 out of reach: no answer.
    - `TheAlarmIsTheWorkers`: the lock goes off unanswered under 2's work. 2's `JobNow.Alarm` is true and 1's false.
      Only 2's signature carries `Disturbances.AlarmSound`.
    - `AStepDoneOverMeetsItsDisturbanceAgain`: 1 lets the casing come (counting) and lets go. 2 takes over, and the
      casing comes again at 100 turns under 2 (`Disturbed` `[(2, 1, Fast, CasingBinds, Came)]`).
    - `TwoCellsShareTheSiloAlike`: the same two-member inputs to two cells send equal `JobNow`s, `Finished`s and
      `HandsChanged`s.
  - `SiloTwoPresetTests` (as `SiloPackPresetTests`):
    - `ItLoadsWithTheSilo`.
    - `BothPlacesAreWithinReach` (`Silo.InReach`).
    - `ThePlacesFaceTheSilo` (9000 and −9000).
    - `EachPlaceHasItsOwnTool`: the torch is within `Cell.PickUpReachCm` of place 0 and not of place 1, and the
      breaching tool is the other way round.
  - `CellWorkTests`: the changes of Ruling 13.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~CellSiloHand|FullyQualifiedName~SiloTwo|FullyQualifiedName~CellWork"`.
- [ ] **Step 3: Implement** `Cell` and the preset, then the host's lines.
- [ ] **Step 4: Run all test projects and the strict build** (with the client and the bots). Every one-member test of
  `CellWorkTests`, `CellDisturbanceTests`, `CellAbilityTests` and `CellSwapTests` passes unchanged (Ruling 13).
  Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The silo's job lies in the cell: one hand at a time, and a half step taken over is done over".

### Task 4: the client shows the silo's steps and another hand

**Files:**
- Modify: `client/Match.cs`

**Interfaces:**
- Consumes: Tasks 2 and 3.
- `Match.cs`:
  - `ShowJob` passes `job?.OtherHand ?? false` to `JobText.Work`. The `match: <words>` print follows the line as
    today, so it prints `match: another hand is on the silo: the work waits` and `match: hold F to …: begun by another
    hand, it starts over`.
  - `match: steps <n> done` is printed on every change of `StepsDone`, including one made by another hand (as today).
  - The steps panel and the disturbance line are unchanged in code. They now read the silo's step.
- No test project reads `Match.cs`; the scratch runs and the strict build with the client check it.

- [ ] **Step 1: Implement.** There is no new unit test: every rule the client applies is in Task 2.
- [ ] **Step 2: Run all test projects and the strict build** (with the client). Expected: green, 0 warnings.
- [ ] **Step 3: Commit** "The client tells another hand on the silo and the steps it has done".

**The controller then, not an implementer** (on the AI's own isolated network, never while the owner plays):
- runs the bot check, small form, and the full form once: green, every line as in PR 32.1;
- draws the two-close frames: byte-identical; checks coverage;
- draws the scratch runs of `silo-two` with scratch timelines (not committed): 60 frames a second, a fresh ledger each,
  and **two timeline clients on one cluster**, A for player 1 at place 0 and B for player 2 at place 1. The controller
  sets the frame numbers from the first run's log and arranges the order of joining. Both use `pick_up`, `hand` and
  `way` twice (fast).
  - **Run 1, a friend finishes the job:**
    - A holds `work`. Checkpoint 10 s into the casing: `the casing binds on the cut: 10 s · answer: Cool the Cut`.
      Then `ability_1`.
    - After step 1: the panel's step 1 `· done`.
    - About 10 s into the lock, A lets go: `let go: bypass the lock, fast, stays at 10 of 30 s`. A then quits.
    - B on arrival: a checkpoint with the panel's step 1 `· done`, step 2 `· next`, and the work line `hold F to
      bypass the lock, fast: begun by another hand, it starts over`.
    - B holds `work`: `working: bypass the lock, fast, 0 of 30 s`, and the log says `work: player <b> takes over step
      2 of the silo from player <a>: 10 s done over`.
    - At 15 s, `the lock counts toward an alarm: 10 s · answer: Freeze the Counter`. Then `ability_1`, and
      `the lock's countdown answered with Freeze the Counter`.
    - The vessel and the lift: `work: player <b> done step 3 of the silo, fast; 100 ore lost`, and the work line
      `the silo is open: all 4 steps done, 900 ore inside`.
  - **Run 2, at a checkpoint:** A finishes step 1 and lets go at 0 s into step 2. B: the work line `hold F to bypass
    the lock, fast` (no "another hand"). The log says `work: player <b> goes on with step 2 of the silo after player
    <a>`.
  - **Run 3, two hands at once:** A works the lock and B holds `work` at the same time. B's checkpoint shows `another
    hand is on the silo: the work waits`, and A's work line counts on. When A lets go, B's line shows `working: …, 0 of
    30 s`.
  - The frames and log lines go in the PR body. Nothing overlaps at 1280 × 720, and the longest new work line stays
    inside the window.
- opens PR 33.1 with the body below.

**The PR body opens with "What the owner plays, and answers":**

1. *Given* `tools/play.ps1 <this pull request> -Preset silo-two`, my two windows stand on either side of the silo. The
   cutting torch lies at the first window's feet and the breaching tool at the second's. *When* in the first window I
   press **E**, **H**, **Q** twice (fast), hold **F**, and press **2** when the casing binds, *then* step 1 is done at
   40 s and the panel marks it "· done".
2. *Given* that, *when* I hold **F** about 10 s into the lock and let go, *then* the work line says "let go: bypass the
   lock, fast, stays at 10 of 30 s".
3. *Given* that, *when* I look at the second window, *then* its steps panel marks step 1 "· done" and step 2 "· next".
   After **Q** twice, its work line says "hold F to bypass the lock, fast: begun by another hand, it starts over".
4. *Given* that, *when* in the second window I press **E**, **H** and hold **F**, *then* the lock starts from 0 s. The
   log says "work: player 2 takes over step 2 of the silo from player 1: 10 s done over". At 15 s the lock counts, and
   **2** (*Freeze the Counter*) answers it.
5. *Given* that, *when* I hold **F** on through the vessel and the lift, *then* the second window says "the silo is
   open: all 4 steps done, 900 ore inside". The first window's panel shows all four done and 900 ore. The log says "100
   ore lost" once: a friend finishes the job I began.
6. *Given* a fresh start, *when* the first window finishes step 1 and lets go right after it, and the second goes on,
   *then* nothing is done over, and the log says "work: player 2 goes on with step 2 of the silo after player 1".
7. *Given* a fresh start, *when* the first window works 10 s into the casing, walks 20 m off, comes back and holds
   **F**, *then* it goes on from 10 s. My own half step waits for me.
8. *Given* this pull request's code, *when* I start the bot check (`tools/bot-check.sh`) and it ends, *then* every line
   reads as in batch 32's pull request, and the last line is `bot check: green`.

Reply form, pasted as a comment:

```
1. holds / does not hold: …
2. holds / does not hold: …
3. holds / does not hold: …
4. holds / does not hold: …
5. holds / does not hold: …
6. holds / does not hold: …
7. holds / does not hold: …
8. holds / does not hold: …
The figures feel: … (one hand at a time; the hand keeps the silo while it holds F in reach; another hand mid-step does the step over, at a checkpoint loses nothing; no time limit on your own half step; fast's ore paid once by the silo; the silo not saved across a replaced cell server)
```

Below the sentences come the scratch frames, the `work:` and `disturbance:` lines of the log, the figures table
(labelled the AI's first figures of 20 December 2026), the Rulings, the questions, "Protocol version 21 (JobNow gains
OtherHand)", and "No locked path; nothing to approve."

---

## Questions only the owner can answer (for the morning report)

1. **When a half step is done over (Rulings 3 and 9).**
   - (A) Only when another hand takes the silo in the middle of a step, as built. This is the AI's recommendation: it
     keeps the owner's rule that letting go pauses the step, and a hand-over at a checkpoint is free, which is 3.8's
     "every step is a checkpoint".
   - (B) Also when the step has stood untouched for a time (say 60 s), even for the same hand.
   - (C) Also when the hand leaves the silo's cell or the game, so a half step never waits for someone who is gone.
2. **Who has the silo when two want it (Ruling 2).**
   - (A) The hand keeps it while it holds F within reach; the moment it lets go, another who holds F takes it. This is
     as built and the AI's recommendation, because it is "release to look around" with a friend beside you.
   - (B) The hand keeps it for 10 s after letting go, so a short look around does not hand it over.
   - (C) Whoever holds F last takes it at once, even from a working hand.
3. **The silo across a replaced cell server (Ruling 8).**
   - (A) Forgotten: a replaced server starts it fresh and full, as built, and the ledger's ore stays the truth.
   - (B) Saved with the cell: its steps, step in progress, way and hand go to the saving service, and the ore is read
     back from the ledger. This would be a pull request of its own before D11, and is the AI's recommendation, since
     3.8 says the progress lies in the thing.
   - (C) Saved, and the price's booking keyed per silo and step, so that a step can never be paid twice.
4. **Who may answer a disturbance (Ruling 5).**
   - (A) Anyone within reach with the right tool in hand, as built. This is the AI's recommendation: the disturbance is
     the thing's, and the comrade keeps watch.
   - (B) Only the hand; others wait for D10's several hands.
5. **The figures** are the AI's first: the reply form's last line asks.
