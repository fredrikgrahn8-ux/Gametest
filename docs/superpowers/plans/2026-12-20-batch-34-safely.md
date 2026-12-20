# Batch 34: do it all safely, until something disturbs it (D9) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** When no one can hear and no clock is running, the silo's hand presses **K** and the silo is worked in the safe
way by itself, one turn per server turn, without F held. The hand may let go, turn and look at the ridge. The work
stops, and stays stopped until K is pressed again, when a disturbance begins to count, when another player comes
within hearing, when the hand leaves the silo, presses K again or takes the work by hand with F, or when the job is
done. The owner's sentence: *with no one near I start the job and watch the ridge instead* (D9).

**Architecture:**
- **What exists today (batch 33, on this branch).** `Cell` holds one `SiloJob` (`Progress`, `Watch`, `Hand`,
  `TakeHand`, `InOtherHands`). `Cell.Work(turn)` looks at each member (`wishes`, `inReach`, `still`, `swapping`,
  `holds`, `could`), keeps the silo with the hand while it holds F, else gives it to the lowest id that could work,
  counts one turn in the worker's wanted way (`ChooseWay` keeps the share), sees the disturbance once per turn and
  sends `JobNow` (tag 22, keys 0–9) on any change but the turns. `JobPause` has None 0 to OtherHand 4. The host logs
  `work:`, `disturbance:` and `gear:` lines. Wire version 21. The safe way's sounds are 60, 10, 50 and 30; a person's
  sound acuity is 300 % (`Perceiving.Person`), so a person hears the safe steps out to 180, 30, 150 and 90 m.
- **One PR, 34.1.** A pure rule `Safely` in `Gametest.Logic.Work`: the hearing of a step, when a run may start and
  when it stops (Task 1). The words and the wire (Task 2): `DoSafely` tag 25, `JobNow` keys 10 and 11, version 22,
  `JobText`'s new lines. The cell keeps the run, decides it at the start of each counting turn and logs it; the host
  reads `DoSafely`; the preset `silo-safe` (Task 3). The client: the K key, the work line (Task 4).

**Tech Stack:** .NET 10, MessagePack, Godot 4.7.1 .NET, xUnit, Stryker.NET. No new package.

**Spec:** the roadmap `docs/superpowers/specs/2026-12-20-batches-21-37-roadmap.md` (on `main`), approved by the owner
on 20 December 2026: the row of batch 34 (D9, one PR) and "What the owner is asked" points 2 (the AI's first figures
in one labelled table), 3 (plain boxes) and 5 (no locked path). `docs/steps.md` D9 (the sentence above). Concept 3.8:
"Do it all safely. When no one can hear and no clock is running, the player can choose do it all safely. The work then
goes on by itself until something disturbs it." Also 3.8's "Hold to work, release to look around", which a run lets
the hand do without holding. The controller's decisions R1–R8 of 20 December 2026 are the Rulings below.

## Global Constraints

- **Branch.** PR 34.1 = Tasks 1–4 on `batch34/pr1-safely`, stacked on `batch33/pr1-progress` (PR 33.1, #110).
- **The PR stands on its own and keeps the bot check green**, small and full form, every line as in PR 33.1. No bot
  works the silo or presses K, no bot preset changes, and the bot check gains no line (Ruling 12).
- **Only D9.** This PR adds none of the following: steps side by side or a step that needs two (D10); a save of the
  silo or of a run (batch 33's question 3); a pre-armed answer to a disturbance (question 3); a new disturbance,
  ability, way, step time, sound or price. `System.Random` is not used, and the only clock is the server turn.
- **The AI's first figures of 20 December 2026, one table.** Label it so in `Safely`'s doc comment, the PR body and
  the report:

  | Figure | Value | Where |
  |---|---|---|
  | The key | K (physical key 75); keyboard only in this batch | `client/project.godot` (`safely`) |
  | No one can hear | no other member of the cell within the hearing of the current step's safe way, measured on the ground from the silo's centre: the step's safe sound × a person's sound acuity (300 %), clear conditions: casing 180 m, lock 30 m, vessel 150 m, lift 90 m. Sensors (the buoy) are not someone | `Safely.HearingCm`, `Safely.Hears` |
  | No clock is running | no disturbance counting and no member's alarm sounding | `Cell.Work` |
  | Who may start it | a member at the silo (within reach 350 cm, heard, not downed), not holding F, while no other hand keeps the silo; a start in the middle of another hand's step does that step over (batch 33) | `Safely.Refusal` |
  | While it runs | the safe way for every step that remains (the share kept on the switch); one turn per server turn; the hand may let go, turn, walk within reach and swap tools; its wanted way is ignored | `Cell.Work` |
  | It stops, checked at the start of each counting turn, first reason told | the job done; K again; F held (the turn goes on by hand, nothing lost); the hand out of reach, downed, unheard or gone; a disturbance counting (from the turn after it came); another member within hearing | `Safely.Stop` |
  | After a stop | stopped until the hand presses K again; nothing restarts by itself | `Cell.Work` |
  | The preset `silo-safe` | place 0 2 m west of the silo's centre facing east; place 1 200 m east of the centre, on the ridge side, facing west; the cutting torch 1 m north of place 0 and the breaching tool 1.5 m west of it | `cluster/presets/silo-safe.json` |

- **The wire changes once: version 21 → 22** (`Protocol.Version`).
  - A new client message, reliable: `[UnionTag(typeof(DoSafely), 25)]`,
    `public sealed record DoSafely([property: Key(0)] bool On) : IMessage`. `On` is what the client wants (start or
    stop), not a toggle, so a press that crosses a stop cannot flip the run twice.
  - `JobNow` gains, after `OtherHand`: `[property: Key(10)] bool Safely = false` (this member is doing it all safely)
    and `[property: Key(11)] byte SafelyWhy = 0` (a `SafelyReason` as a byte: why this member's last ask was refused
    or its run stopped; 0 none). An older `JobNow` reads false and 0.
  - No other message changes. That includes `PlayerState` (the ≤ 24-byte test stays exactly as it is), `UseAbility`,
    `AbilityUsed`, `HandOver` and `SaveRequest`. `CodecTests.ProtocolVersionIsTwentyOne` and
    `SavingCodecTests.TheProtocolVersionIsTwentyOne` become `ProtocolVersionIsTwentyTwo` and
    `TheProtocolVersionIsTwentyTwo`.
- **The cell server's new log lines**, exactly (`<n>` is the step counted from 1, `<why>` is `JobText.SafelyWhy`):
  - `work: player <id> does it all safely from step <n>`;
  - `work: player <id> stopped doing it all safely: <why>`;
  - `work: player <id> may not do it all safely: <why>` (a refused ask; Ruling 9).
  Every `work:`, `disturbance:`, `ability:` and `gear:` line of batches 27–33 is unchanged.
- **The HUD:** no new label. The work line gets two new forms (Task 2), each ≤ 72 characters (pinned). The steps panel
  and the disturbance line are unchanged in code.
- **Unchanged:** the two-close frames (no silo); every committed preset file (`silo-safe.json` is new; `silo-two`,
  `silo-tools`, `silo-pack` unchanged); the silo's work without K, to the turn. Every test of `CellWorkTests`,
  `CellDisturbanceTests`, `CellAbilityTests`, `CellSwapTests` and `CellSiloHandTests` passes unchanged. Also
  unchanged: the bot check's lines, floors and standing faults; the steps' times, sounds and prices; the disturbances'
  table; the ledger's bookings and keys (the safe way costs no ore, so a run books nothing new); the save.
- **Every build and test:**
  - TDD.
  - No `==` on floats in tests, no `System.Random`, and no underscores in test names.
  - Strict build `dotnet build Gametest.slnx -warnaserror -p:TreatWarningsAsErrors=true -p:EnableNETAnalyzers=true
    -p:AnalysisLevel=latest-recommended -p:EnforceCodeStyleInBuild=true`, with 0 warnings.
  - Coverage ≥ 80 %.
  - Stryker ≥ 80 % on the changed `Gametest.Logic` file (`Work/Safely.cs`), with a temporary config whose `mutate`
    is limited to it (never committed).
- **No locked path** is touched: not `.github/`, `.claude/`, `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`,
  `sentences/`, `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`, `bank/`,
  `Directory.Build.*`, `.editorconfig`, `*.globalconfig`. None is needed: the rules are code, the key is in
  `client/project.godot`, and the preset is in `cluster/presets/`. If one turns out to be needed, the PR stops there
  and asks. Never `git add -A`; every commit names its paths. Implementers end each commit message with a blank line
  and `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- **The PR body** starts with `## What the owner plays, and answers`: numbered Given/When/Then sentences, then a fenced
  reply form that ends with a figures line. The sentences are below Task 4.

## Review Focus

1. **A stop never loses work.** F held while it runs stops the run and counts that same turn by hand from the same
   turns. A stop by a disturbance leaves the step at the turn the countdown came, and the countdown waits (it counts
   in step turns) however long the hand takes to answer (Task 3, `HoldingFTakesItByHandLosingNothing`,
   `ADisturbanceStopsItAndTheCountdownWaits`).
2. **Stopped means stopped.** When the other player walks back out of hearing, or the alarm ends, nothing restarts
   until K is pressed again (Task 3, `ItStaysStoppedWhenTheOtherWalksAway`).
3. **An ask that does not fit is harmless.** A stop ask from a member that is not running, a start ask from the
   running hand, an ask from a non-member and two asks in one turn change nothing beyond the last ask of each member
   (Task 3, `AStrayAskChangesNothing`, `AnAskFromANonMemberIsFalse`).
4. **The hand that leaves stops it and keeps its half step.** Leaving the cell, being handed over or freezing stops
   the run (`NotAtSilo`); the half step waits for that hand as in batch 33 (Task 3,
   `LeavingStopsItAndKeepsTheHalfStep`).
5. **Two cells given the same inputs decide alike.** The asks are taken in ascending player id at the start of a
   counting turn, never in arrival order (Task 3, `TwoCellsDoItSafelyAlike`).

## Rulings (the AI's, recorded for the owner's morning report)

1. **The key is K** (R1). F, E, G, R, H, Q, L, C, U, 1–3, WASD, Shift, Ctrl, Alt, Tab and Escape are taken; K is free
   and nowhere near the move keys. The action is `safely`, keyboard only: it joins `InputMapTests.ComboActions` (no
   pad control of its own); a pad control waits for a pad pass. The client sends `DoSafely(!job.Safely)` on the
   press, only beside the silo (`JobText.Shows`) and only while F is not held (`JobText.AsksSafely`). *If wrong:*
   question 4.
2. **The run is decided in `Cell.Work`, at the start of each counting turn.** `Cell.AskSafely` only notes the
   member's last ask. Work then (a) checks a running run for a stop, (b) takes the start asks in ascending player id,
   (c) clears the asks, (d) chooses the worker: the running hand, else batch 33's rule. *If wrong:* the order of
   (a) and (b) is one swap.
3. **"No one can hear"** (R2) is: no other member of the cell stands within the hearing of the current step's
   *safe* way, measured on the ground from the silo's centre. The hearing is `Sensing.ReachCm(step.Safe.Sound, 300)`,
   with 300 % read from `Perceiving.Person`'s sound sense, under clear conditions (the night and the rain would only
   shorten it). The vibration's reach is shorter for every safe step (20, 3, 40 and 50 m), so sound alone decides.
   Sensors, the buoy included, are not someone. Players in other cells are not counted: the silo stands 900 m and
   more from the border, beyond every hearing. *If wrong:* question 1.
4. **"No clock is running"** (R2) is: the silo's watch is not `Counting`, and no member's alarm sounds. An answered or
   gone-off disturbance is no clock. *If wrong:* one condition in `Cell.Work`.
5. **What the hand may do while it runs** (R3): let go, turn, walk within reach and swap tools (it needs to, to answer
   the next disturbance). Its wanted way is ignored while it runs, and Q does nothing in the client then. The client
   sets its own wanted way to safe when it asks to start, so a stop never flips the silo back to fast. *If wrong:*
   question 2.
6. **The stops and their order** (R4): Done, Pressed, ByHand, NotAtSilo, Disturbance, Heard; the first is told. The
   check runs at the start of the turn, so a disturbance that came in turn *t* stops the run in turn *t* + 1, which
   counts nothing; the step stands at the turn it came, and the countdown waits with it. The player answers it with
   the ability and presses K again; or holds F and works on by hand.
7. **Others who hold F while it runs** (R3) wait, as in batch 33 (`JobPause.OtherHand`), and the code keeps that rule.
   It cannot be met in play: the silo's reach (3.5 m) lies inside every hearing (30 m or more), so a player who walks
   up to the silo has already stopped the run. Once stopped, batch 33's rule applies as written: a friend who holds F
   takes the hand and does the half step over. This is the one point where R3 cannot hold as worded. *If wrong:* the
   run kept until the friend holds F, which needs "can hear" to ignore members of the same team (question 1, C).
8. **The wire** (R6): one client message `DoSafely(bool On)`, tag 25, and two `JobNow` keys. `Safely` is per member
   (is this member running it), so the client knows what K will ask. `SafelyWhy` is the member's last refusal or stop,
   kept until its next accepted ask or its next turn worked by hand; it lets the work line say why in short words.
   Version 22. *If wrong:* the reason dropped from the wire and shown only in the log.
9. **A refused ask gets a log line too.** R4 names two lines; the third (`may not do it all safely: <why>`) lets the
   controller's scratch runs and the owner's log show a refusal. *If wrong:* one `foreach` arm removed.
10. **Safe costs no ore** (R5). A run books nothing; `Finished` and `OreLosses` are as today, under the hand's id.
11. **The preset `silo-safe`** (R7): the one refinement is the breaching tool beside the torch at place 0's feet, so
    the owner can answer the lock's countdown too and watch the whole job to the end. Place 1 stands 200 m east,
    beyond the longest hearing (180 m).
12. **The bots need nothing, and the bot check gains no line** (R8).
13. **A run is not saved.** A replaced cell server starts the silo fresh with no run, as batch 33's Ruling 8. No older
    test changes except the two version tests.

---

## PR 34.1: do it all safely (`batch34/pr1-safely`)

### Task 1: when a run may start and when it stops (pure, Logic)

**Files:**
- Create: `src/Gametest.Logic/Work/Safely.cs` (`SafelyReason`, `SafelyLook`, `SafelyChangeKind`, `SafelyChange`,
  `Safely`)
- Test: create `tests/Gametest.Logic.Tests/Work/SafelyTests.cs`

**Interfaces:**
- Produces:
  - `public enum SafelyReason : byte { None = 0, NotAtSilo = 1, OtherHand = 2, Clock = 3, Heard = 4, Disturbance = 5,
    Pressed = 6, ByHand = 7, Done = 8 }`, each value with a one-line doc comment.
  - `public readonly record struct SafelyLook(bool AtSilo, bool HeldF, bool OtherHandKeeps, bool Clock, bool
    SomeoneHears, bool Done)`.
  - `public enum SafelyChangeKind : byte { Started = 0, Stopped = 1, Refused = 2 }`.
  - `public readonly record struct SafelyChange(int PlayerId, SafelyChangeKind Kind, int Step, SafelyReason Reason)`.
    `Step` is the step in progress counted from 1 (the step count + 1 when done); `Reason` is None for Started.
  - `public static class Safely` (its doc comment holds the figures table):
    - `public static long HearingCm(JobStep step)` → `Sensing.ReachCm(step.Safe.Sound, <the sound acuity of
      Perceiving.Person>)`; throws `ArgumentNullException` for null.
    - `public static bool Hears(JobStep step, int xCm, int zCm)` → the ground distance from (`Silo.XCm`, `Silo.ZCm`)
      is at most `HearingCm(step)`, in `long` squares (no float).
    - `public static SafelyReason Refusal(SafelyLook look)`: the first of Done, `!AtSilo` → NotAtSilo, `HeldF` →
      ByHand, `OtherHandKeeps` → OtherHand, `Clock` → Clock, `SomeoneHears` → Heard; else None (it may start).
    - `public static SafelyReason Stop(SafelyLook look, bool pressed)`: the first of Done, `pressed` → Pressed,
      `HeldF` → ByHand, `!AtSilo` → NotAtSilo, `Clock` → Disturbance, `SomeoneHears` → Heard; else None (it runs on).
      `OtherHandKeeps` is not read.

- [ ] **Step 1: Write the failing tests** (`SafelyTests`, `Silo.Steps`; `Free` is
  `new SafelyLook(true, false, false, false, false, false)`).
  - `TheHearingIsTheSafeWaysSoundForAPerson`: `HearingCm` of the four steps is 18 000, 3 000, 15 000 and 9 000.
  - `HearsIsUpToTheHearingFromTheSilosCentre`: for step 1, a point 18 000 cm east of the centre hears, 18 001 does
    not; 12 000 east and 13 416 north (√ under 18 000) hears; 12 000 east and 13 417 north does not.
  - `AFreeLookMayStartAndRunsOn`: `Refusal(Free)` and `Stop(Free, false)` are None.
  - `EachRefusalIsTold`: Free with one field turned gives Done, NotAtSilo, ByHand, OtherHand, Clock, Heard.
  - `TheFirstRefusalWins`: all six turned gives Done; all but Done gives NotAtSilo; and so down the order.
  - `EachStopIsTold`: Free with one field turned gives Done, NotAtSilo, ByHand, Disturbance, Heard, and
    `Stop(Free, true)` gives Pressed. `OtherHandKeeps` alone gives None.
  - `TheFirstStopWins`: Done before Pressed before ByHand before NotAtSilo before Disturbance before Heard.
  - `TheReasonsHaveTheirBytes`: None 0 … Done 8; Started 0, Stopped 1, Refused 2.
  - `NoStepThrows`: `HearingCm(null!)` throws `ArgumentNullException`.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Logic.Tests --filter
  "FullyQualifiedName~SafelyTests"`.
- [ ] **Step 3: Implement** the signatures above.
- [ ] **Step 4: Run all test projects, the strict build, and Stryker on `Work/Safely.cs`** (temporary config).
  Expected: green, 0 warnings, ≥ 80 %.
- [ ] **Step 5: Commit** "When the silo may be done all safely, and what stops it".

### Task 2: the words and the wire (pure, Rules)

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (`Protocol.Version` 22; `DoSafely` and its union tag 25;
  `JobNow` keys 10 and 11 and its doc comment), `src/Gametest.Rules/JobText.cs`
- Test: modify `tests/Gametest.Rules.Tests/Protocol/CodecTests.cs`, `Protocol/SavingCodecTests.cs`,
  `tests/Gametest.Rules.Tests/JobTextTests.cs`

**Interfaces:**
- Consumes: Task 1 (`SafelyReason`, `SafelyChange`, `SafelyChangeKind`, `Safely.HearingCm`).
- Produces:
  - `DoSafely(bool On)`, tag 25, doc comment: "Client to server, reliable: the player wants to do the silo all safely
    (`On`) or to stop. The answer is the next `JobNow`."
  - `JobNow(…, [property: Key(10)] bool Safely = false, [property: Key(11)] byte SafelyWhy = 0)`.
  - `JobText.SafelyWhy(SafelyReason reason, int stepsDone)` returns: NotAtSilo `not at the silo`; OtherHand `another
    hand is on the silo`; Clock `a clock is running`; Heard `someone within <m> m can hear` with
    `<m> = Safely.HearingCm(Silo.Steps[stepsDone]) / 100`; Disturbance `a disturbance counts`; Pressed `K pressed`;
    ByHand `worked by hand`; Done `the job is done`. None, a byte that is no reason, or Heard with `stepsDone` not
    0–3 throw `ArgumentOutOfRangeException`.
  - `JobText.SafelyLine(SafelyChange change)` returns the three log lines of the Global Constraints, with
    `SafelyWhy(change.Reason, change.Step - 1)`. A `PlayerId` < 1 throws.
  - `JobText.Work(…, bool otherHand = false, bool safely = false, SafelyReason why = SafelyReason.None)`. The new
    forms, in this order after the four held pauses:
    - `safely` → `doing it all safely, K stops: <step>, <s> of <S> s` (the safe step; it ends with the seconds part,
      so the client's `match:` print strips it as today);
    - then `working` as today;
    - then `why != None` → `not doing it all safely: <SafelyWhy(why, stepsDone)>`;
    - then `otherHand` and the rest as today. A done silo is as today whatever the new arguments are.
  - `JobText.AsksSafely(bool keyPressed, bool workHeld) => keyPressed && !workHeld`.

- [ ] **Step 1: Write the failing tests.**
  - `CodecTests`:
    - `ADoSafelyRoundTripsAsAMessageWithItsFieldAndHasUnionTagTwentyFive`: `new DoSafely(true)` round-trips with
      `On` true; its encoded array's first element is 25.
    - `AJobNowDoingItSafelyRoundTripsAndAnOlderOneReadsFalse`: `new JobNow(0, 10, true, 0, 0, 1000, 0, 0, false,
      false, true, 4)` round-trips with `Safely` true and `SafelyWhy` 4. A ten-element array reads false and 0.
    - `ProtocolVersionIsTwentyTwo`, which replaces `ProtocolVersionIsTwentyOne`.
  - `SavingCodecTests`: `TheProtocolVersionIsTwentyTwo`, which replaces `TheProtocolVersionIsTwentyOne`.
  - `JobTextTests`:
    - `ARunSaysSoWithItsSeconds`: stepsDone 0, 12 s, working, safe, `safely` true: exactly `doing it all safely, K
      stops: break the casing, 12 of 120 s`.
    - `AStopOrRefusalSaysWhy`: stepsDone 0, not working, not held, why Heard: `not doing it all safely: someone within
      180 m can hear`. Why Disturbance: `not doing it all safely: a disturbance counts`. With `working` true: today's
      working line. With held and pause OutOfReach: today's out-of-reach line.
    - `SafelyWhyNamesEachReason`: the eight words above; Heard at stepsDone 1, 2, 3 says 30, 150, 90 m; None,
      `(SafelyReason)9` and Heard at 4 throw.
    - `SafelyLineSaysEachChange`: `(1, Started, 1, None)` → `work: player 1 does it all safely from step 1`;
      `(1, Stopped, 2, Heard)` → `work: player 1 stopped doing it all safely: someone within 30 m can hear`;
      `(2, Refused, 1, Clock)` → `work: player 2 may not do it all safely: a clock is running`; `(1, Stopped, 5,
      Done)` → `… stopped doing it all safely: the job is done`; PlayerId 0 throws.
    - `EveryNewWorkLineFits`: for each step and each reason, both new forms are ≤ 72 characters. The two longest,
      `doing it all safely, K stops: break the casing, 120 of 120 s` and `doing it all safely, K stops: release the
      vessel, 90 of 90 s` (60 each), are pinned.
    - `ADoneSiloIgnoresARun`: stepsDone 4 with `safely` true and why Done gives today's open line.
    - `KAsksOnlyWithoutF`: `AsksSafely(true, false)` true; `(true, true)` and `(false, false)` false.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~Codec|FullyQualifiedName~JobText"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all test projects and the strict build** (with the client). Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The words for doing it all safely, protocol version 22".

### Task 3: the cell runs it, the host reads K and logs it; the preset

**Files:**
- Modify: `src/Gametest.Rules/Cell.cs`, `src/Gametest.CellServer/CellHost.cs`
- Create: `cluster/presets/silo-safe.json`
- Test: create `tests/Gametest.Rules.Tests/CellSafelyTests.cs`, `tests/Gametest.Rules.Tests/SiloSafePresetTests.cs`

**Interfaces:**
- Consumes: Tasks 1 and 2.
- Produces:
  - `Cell`: a private `int safelyHand` (0 for no run) and a private `SortedDictionary<int, bool> safelyAsks`.
    `Member` gains `SafelyReason SafelyWhy { get; set; }`.
  - `public int SafelyHand => safelyHand;` (for tests).
  - `public bool AskSafely(int playerId, bool on)`: false for a non-member; else notes `on` as the member's last ask
    (a later ask in the same turn replaces it) and returns true.
  - `public IReadOnlyList<SafelyChange> SafelyChanged { get; private set; } = [];` holding the changes of the last
    counting `Work` call, empty after one that did not count, as `HandsChanged`.
  - `Cell.Work(turn)`, the doc comment rewritten to match. After the looks, which gain `heard` (`!(Turn >
    member.HeardAt && Turn - member.HeardAt > WorkHeardTurns)`; `wishes` becomes `member.Working && heard`), and
    before the worker is chosen:
    1. A member's `SafelyLook`: `AtSilo = heard && inReach && !downed`; `HeldF = wishes`; `OtherHandKeeps` = some
       other member is `safelyHand`, or is `silo.Hand` and its `holds` is true; `Clock = silo.Watch.Phase ==
       Counting` or any member's `turn < AlarmUntil`; `SomeoneHears` = another member with `Safely.Hears(
       Silo.Steps[StepsDone], x, z)` (false when done); `Done = silo.Progress.Done`.
    2. With a run: `Safely.Stop(look of safelyHand, pressed: its ask is false)`; a hand that is no member stops with
       NotAtSilo. A reason ends the run: `safelyHand = 0`, the member's `SafelyWhy` is the reason, and
       `(hand, Stopped, StepsDone + 1, reason)` is listed.
    3. Each ask `true` in ascending id, except from the running hand: `Safely.Refusal(look)`. None starts it:
       `safelyHand = id`, `SafelyWhy = None`, `(id, Started, StepsDone + 1, None)` listed. Otherwise the member's
       `SafelyWhy` is the reason and `(id, Refused, StepsDone + 1, reason)` is listed. A `false` ask from anyone but
       the running hand does nothing. The asks are then cleared.
    4. The worker is `safelyHand` when it is not 0, else batch 33's rule. In the worker branch the wanted way is
       `WorkWay.Safe` when the worker is `safelyHand`, else the member's wanted way. A worker that is not
       `safelyHand` has its `SafelyWhy` set to None (a turn worked by hand clears it). The rest of the branch, the
       watch, the alarm and the pauses are unchanged.
  - `JobOf(playerId, member)`: `Safely = playerId == safelyHand`, `SafelyWhy = (byte)member.SafelyWhy`.
  - `CellHost`: `else if (fromClient is DoSafely ask) { cell.AskSafely(envelope.PlayerId, ask.On); }` with no reply
    (the next `JobNow` answers); `DoSafely` joins the comment that lists what a client sends. After the
    `HandsChanged` lines, one `JobText.SafelyLine(change)` per `cell.SafelyChanged`.
  - `silo-safe.json`: name `silo-safe`, seed 1, clock 10:00 fixed, weather clear and fixed, `silo` true.
    - Places: (−110 200, −300) heading 9000 (east, the silo and the ridge beyond); (−90 000, −300) heading −9000.
    - Crates: `torch` at (−110 200, −200); `tool` at (−110 350, −300).
    - Checkpoint frame 120 `silo-safe`.

- [ ] **Step 1: Write the failing tests.**
  - `CellSafelyTests`. The helpers are as in `CellSiloHandTests` (`Input`, `Log` with a `Safely` list, `Step`,
    `Steps`, `PickUp`), with member 1 at (AtX, 0) and member 2 at `Far = AtX + 20 000`, z −300, safe unless said.
    Safe, the casing is 1 200 turns and its binding (with `Disturbs`) comes at 300.
    - `NoOneNearStartsItAndItWorksWithoutF`: 1 asks at turn 1 without F. Turn 1 lists `(1, Started, 1, None)`; 1's
      `JobNow` has `Safely` true, `Working` true and `Way` Safe. At turn 100 the turns are 100, with no F held.
    - `ItSwitchesToSafeKeepingTheShare`: 1 works fast 200 turns by hand, lets go and asks: the turns are 600 of 1 200.
    - `TheHandMayLookAndWalkWithinReach`: running, 1 turns its heading and walks 2 m within reach for 20 turns: 20
      more turns count.
    - `SomeoneNearRefusesIt`: 2 at AtX + 15 000. 1 asks: `(1, Refused, 1, Heard)`, `SafelyWhy` 4, and nothing counts.
    - `TheHearingIsTheSafeStepsOwn`: 2 at AtX + 10 000. Refused in step 1. After 1 finishes step 1 by hand, it
      starts in step 2 (30 m).
    - `SomeoneComingNearStopsIt`: running; 2 walks to AtX + 17 000 at turn 50. Turn 51 lists `(1, Stopped, 1,
      Heard)`; the turns stay 50 from then on.
    - `ItStaysStoppedWhenTheOtherWalksAway`: after that stop 2 walks back to `Far`; 200 turns later nothing has
      counted and `SafelyHand` is 0. 1 asks again: it goes on from 50.
    - `ADisturbanceStopsItAndTheCountdownWaits`: `Disturbs`, the torch in 1's hand (as `CellSiloHandTests.Watching`).
      Running from turn 1: the casing comes at 300, turn 301 lists `(1, Stopped, 1, Disturbance)`. 500 turns later
      the turns are 300 and the phase `Counting`.
    - `AClockRefusesItUntilAnswered`: then 1 asks: `(1, Refused, 1, Clock)`. 1 presses slot 1 (Cool the Cut): answered.
      1 asks: started, and the turns go on from 300.
    - `AnAlarmRefusesIt`: the lock goes off unanswered under 1's hand work; 1 asks: Clock, until the alarm's 600
      turns are over; then it starts.
    - `HoldingFTakesItByHandLosingNothing`: running at 100 turns, 1 holds F (wanting safe): the same turn lists
      `(1, Stopped, 1, ByHand)` and counts turn 101; `Safely` false and `Working` true.
    - `PressingAgainStopsIt`: running, `AskSafely(1, false)`: `(1, Stopped, 1, Pressed)`, nothing counts after.
    - `LeavingReachStopsIt`: running, 1 walks 5 m out: NotAtSilo. The same for downed, and for 11 turns unheard.
    - `LeavingStopsItAndKeepsTheHalfStep`: running at 100 turns, 1 `Leave`s: the next `Work` lists `(1, Stopped, 1,
      NotAtSilo)`. 1 joins again and holds F: it counts from 101, and `HandsChanged` is empty.
    - `AnotherHandRefusesIt`: 2 at AtX, −500 holds F and works; 1 asks: OtherHand.
    - `TakingOverMidStepToDoItSafelyDoesTheStepOver`: 1 works fast 100 turns and walks to `Far`; 2 at AtX, −500 asks:
      started, and `HandsChanged` is `[(1, 2, 1, 100)]`.
    - `TheWantedWayIsIgnoredWhileItRuns`: running, 1 wants fast: the silo stays safe. After `Pressed`, the silo
      takes fast (no worker, the hand's wish).
    - `ADoneJobStopsIt`: running from step 4 with 1 turn left: the job is done in that turn, and the next lists
      `(1, Stopped, 5, Done)`. `Finished` names 1, safe, 0 ore; `OreLosses` is empty.
    - `AWorkedTurnByHandClearsTheWhy`: refused Heard, 2 walks away, 1 holds F one turn: `SafelyWhy` 0.
    - `AStrayAskChangesNothing`: `AskSafely(2, false)` while 1 runs; `AskSafely(1, true)` while 1 runs; `AskSafely(1,
      false)` while nothing runs; `AskSafely(1, true)` then `(1, false)` in one turn while nothing runs: no change
      listed, and the run is as before each.
    - `AnAskFromANonMemberIsFalse`: `AskSafely(9, true)` is false.
    - `TwoCellsDoItSafelyAlike`: the same inputs, with 2 walking in and out and two asks in one turn, to two cells give
      equal `JobNow`s, `Finished`es, `HandsChanged`s and `SafelyChanged`s.
  - `SiloSafePresetTests` (as `SiloTwoPresetTests`):
    - `ItLoadsWithTheSilo` (name `silo-safe`, two crates).
    - `TheFirstPlaceIsWithinReachAndFacesEast` (9000).
    - `TheSecondPlaceIsBeyondEveryHearing`: for each step, `Safely.Hears` is false at place 1; it faces west (−9000).
    - `BothToolsLieAtTheFirstPlacesFeet`: both within `Cell.PickUpReachCm` of place 0, the torch nearer.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~CellSafely|FullyQualifiedName~SiloSafe"`.
- [ ] **Step 3: Implement** `Cell` and the preset, then the host.
- [ ] **Step 4: Run all test projects and the strict build** (with the client and the bots). Every test of
  `CellWorkTests`, `CellDisturbanceTests`, `CellAbilityTests`, `CellSwapTests` and `CellSiloHandTests` passes
  unchanged. If one fails, stop and report it to the controller. Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The cell does the silo all safely until something disturbs it; the preset silo-safe".

### Task 4: the client presses K and shows the run

**Files:**
- Modify: `client/project.godot` (the `safely` action), `client/Match.cs`
- Test: modify `tests/Gametest.Rules.Tests/InputMapTests.cs`

**Interfaces:**
- Consumes: Tasks 2 and 3.
- `project.godot`: `safely={…}` after `ability_2`, one `InputEventKey` with `"physical_keycode":75`, no pad event.
- `InputMapTests`: `ComboActions` gains `"safely"`; a new `TheSafelyKeyIsKAndHasNoPadControlOfItsOwn` asserts the
  action, `"physical_keycode":75,` and no pad control.
- `Match.cs`, beside the way key, with its own edge (`safelyWasDown`), as the way key keeps its own:
  - when `!smoke && hasControls`, `JobText.AsksSafely(pressed, workHeld)` and `JobText.Shows(…)`: `var on = !(job?.
    Safely ?? false)`; when `on`, `wayWanted = WorkWay.Safe`; `connection?.SendReliable(new DoSafely(on))`; print
    `match: asks to do it all safely` or `match: asks to stop doing it all safely`;
  - the way key changes nothing while `job?.Safely` is true;
  - `ShowJob` passes `job?.Safely ?? false` and `(SafelyReason)(job?.SafelyWhy ?? 0)` to `JobText.Work`, guarding a
    byte that is no reason as None. The `match: <words>` print follows the line as today.

- [ ] **Step 1: Write the failing test** `TheSafelyKeyIsKAndHasNoPadControlOfItsOwn`; run it to see it fail.
- [ ] **Step 2: Implement** the action and `Match.cs`.
- [ ] **Step 3: Run all test projects and the strict build** (with the client). Expected: green, 0 warnings.
- [ ] **Step 4: Commit** "The client does the silo all safely on K and tells why it stopped".

**The controller then, not an implementer** (on the AI's own isolated network, never while the owner plays):
- runs the bot check, small form, and the full form once: green, every line as in PR 33.1;
- draws the two-close frames: byte-identical; checks coverage;
- draws the scratch runs of `silo-safe` with scratch timelines (not committed): 60 frames a second, a fresh ledger
  each, and two clients on one cluster: the **drawn window A** (joins first, place 0) does it all safely, and the
  **headless timeline partner B** (place 1, 200 m east) is the one who walks closer. The controller sets the frame
  numbers from the first run's log. A uses `pick_up` twice and `hand` (the torch in hand).
  - **Run 1, start, a disturbance, go on, someone comes:**
    - A presses `safely`: checkpoint `doing it all safely, K stops: break the casing, 0 of 120 s`; the log
      `work: player <a> does it all safely from step 1`.
    - A holds `look_left` 2 s, F not held: a checkpoint at about 20 s with the view turned and the seconds counting.
    - At 30 s the casing binds: a checkpoint with `not doing it all safely: a disturbance counts` and the disturbance
      line; the log `work: player <a> stopped doing it all safely: a disturbance counts`.
    - A presses `ability_1` (Cool the Cut), then `safely`: it goes on from 30 s.
    - At about 60 s B walks west 30 m: a checkpoint with `not doing it all safely: someone within 180 m can hear`, and
      the log line with the same words.
  - **Run 2, refused, then by hand:** B first walks to 150 m. A presses `safely`: `not doing it all safely: someone
    within 180 m can hear` and `work: player <a> may not do it all safely: …`. B walks back to 200 m; A presses
    `safely`: it starts. A holds `work` 3 s: `working: break the casing, safe, …` and `… stopped doing it all safely:
    worked by hand`. A lets go: `let go: break the casing, safe, stays at …`.
  - The frames and log lines go in the PR body. Nothing overlaps at 1280 × 720, and the longest new work line stays
    inside the window.
- opens PR 34.1 with the body below.

**The PR body opens with "What the owner plays, and answers":**

1. *Given* `tools/play.ps1 <this pull request> -Preset silo-safe`, my first window stands beside the silo with the
   cutting torch and the breaching tool at its feet, and my second window stands 200 m east, on the ridge side. *When*
   in the first window I press **E** twice, **H** (the torch in hand) and **K**, *then* the work line says "doing it all
   safely, K stops: break the casing, 0 of 120 s", and the log says "work: player 1 does it all safely from step 1".
2. *Given* that, *when* I let go of every key and turn the view toward the ridge, *then* the seconds go on counting
   without **F**: with no one near I start the job and watch the ridge instead.
3. *Given* that, *when* the casing binds at 30 s, *then* the work line says "not doing it all safely: a disturbance
   counts" and the step stays at 30 s for as long as I wait. *When* I press **2** (*Cool the Cut*) and **K**, *then*
   it goes on from 30 s.
4. *Given* that, *when* I walk the second window west toward the silo, *then* at about 180 m from it the first window
   says "not doing it all safely: someone within 180 m can hear", the log says "work: player 1 stopped doing it all
   safely: someone within 180 m can hear", and the seconds stand still.
5. *Given* that, *when* I press **K** with the second window still that near, *then* it does not start and says the
   same. *When* I walk the second window back out and press **K** in the first, *then* it goes on.
6. *Given* it runs, *when* I hold **F**, *then* the work goes on by hand from the same second, and the log says
   "stopped doing it all safely: worked by hand". Nothing is lost.
7. *Given* it runs into the lock, *when* the lock counts at 45 s, *then* it stops. *When* I press **H** (the breaching
   tool in hand), **2** (*Freeze the Counter*) and **K**, *then* it goes on through the vessel and the lift, and the
   work line says "the silo is open: all 4 steps done, 1000 ore inside".
8. *Given* this pull request's code, *when* I start the bot check (`tools/bot-check.sh`) and it ends, *then* every line
   reads as in batch 33's pull request, and the last line is `bot check: green`.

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
The figures feel: … (K; no one within the safe step's hearing for a person: 180, 30, 150, 90 m; no countdown or alarm; the hand stays within reach but may look and walk there; it stops on a countdown, someone near, F, K, leaving; stopped until K again)
```

Below the sentences come the scratch frames, the `work:` and `disturbance:` lines of the log, the figures table
(labelled the AI's first figures of 20 December 2026), the Rulings, the questions, "Protocol version 22 (DoSafely,
tag 25; JobNow gains Safely and SafelyWhy)", and "No locked path; nothing to approve."

---

## Questions only the owner can answer (for the morning report)

1. **What counts as "no one can hear" (Ruling 3).**
   - (A) Another player within the hearing of the current step's safe way, as a person hears it (180, 30, 150 and
     90 m), as built. This is the AI's recommendation: it is the game's own sound rule, so what the panel says the
     step gives off is what decides.
   - (B) Also any sensor, the buoy included, whose senses would take the safe step in.
   - (C) A fixed radius, say 200 m, for every step; or players of one's own team not counted.
2. **What the hand may do while it runs (Ruling 5).**
   - (A) Stay within the silo's reach, but let go, look, walk there and swap tools, as built. This is the AI's
     recommendation: the player stays with the thing and is there to answer it.
   - (B) Walk anywhere in the cell; it stops only on a disturbance or someone near.
   - (C) Leave altogether; the work goes on alone until disturbed.
3. **What a disturbance does to a run (Ruling 6).**
   - (A) It stops the run, and the player answers it by hand and presses K again, as built. This is the AI's
     recommendation: 3.8 says "until something disturbs it".
   - (B) The player may pre-arm an answer: with the right tool in hand, the run answers the countdown itself and goes
     on.
   - (C) It runs on, and the disturbance comes to its end unanswered (the casing done over, the alarm sounding).
4. **The key (Ruling 1).**
   - (A) K, as built, keyboard only for now. This is the AI's recommendation: it is free and lies under the right hand
     while the left rests on WASD.
   - (B) T, or another free key the owner names.
   - (C) No key of its own: F held for 2 s starts it.
5. **The figures** are the AI's first: the reply form's last line asks.
