# Batch 36: breaching whole, the silo of 3.8's example (D11) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The owner plays 3.8's example whole with two windows: the casing quiet while the comrade runs the sensor,
the lock taken over and its countdown frozen, a walker showing on the sensor four minutes away, the vessel fast
with a tenth lost, and the lift by two hands, fast on one anchor point, after which the two hold the ore (PR 36.2).
Before that, the lifted vessel's ore is taken by the hands that lifted it, and the fast lift's price is on the
screen before the choice (PR 36.1). The owner's sentence: *I play the example from casing to vessel* (D11).

**Architecture:**
- **What exists today (batch 35, on this branch, 17f3a87).** The silo (`Silo`, four steps, `Before`, the lift
  needing two hands) is worked per step by `SiloJob` inside `Cell.Work`, behind the init flags `Silo`, `Disturbs`,
  `SideBySide` and `TwoHands`, all set by the cell server from `preset.Silo`. Fast's price in ore is taken in
  `Cell.Work` (`SiloOre`, `Finished`), booked by `Cell.OreLosses` / `SettleOre` (`ThingBookings.LoseOre`), and the
  silo is filled once (`ThingBookings.FillSilo`, `thing:1000000`). When all four steps are done the ore stays in the
  silo: `the silo is open: all 4 steps done, <n> ore inside` (batch 29's Ruling 7: "taking it is D11"). `JobNow` is
  tag 22, keys 0–15; wire version 24. Players perceive one another with a person's senses (`Perceiving`: a walker
  at about 100 m); buoys tell a player only about itself (`SensorText`); coarse marks are sent only for the fixed
  work sites (`CoarseToSend`). The sensor helmet changes only locks. The bot (`Gametest.Bot`, `BotWalk`) walks fixed
  bands as pure arithmetic of time.
- **PR 36.1, the vessel taken.** `JobStep.FastOneAnchor` (the lift) and `Silo.Split` (Task 1). The wire, the words
  and the booking: `JobNow` keys 16–17, version 25, `JobText`, `ThingBookings.TakeOre` (Task 2). The cell takes the
  ore at the lift's finish behind `Cell.TakesOre`, books it, and tells each hand what it holds (Task 3).
- **PR 36.2, the example whole.** `SensorRun` (Task 4). The wire and the words: `SensorPicture`, tag 26, version 26,
  `SensorPictureText` (Task 5). The cell sends the sensor's picture behind `Cell.Sensors`, and the client shows it
  (Task 6). The walker (`--walk patrol`), the preset `silo-example`, and `tools/cluster.sh` starting the walker
  (Task 7).

**Tech Stack:** .NET 10, MessagePack, Godot 4.7.1 .NET, xUnit, Stryker.NET, bash. No new package.

**Spec:** the roadmap `docs/superpowers/specs/2026-12-20-batches-21-37-roadmap.md` (on `main`, approved 20 December
2026): batch 36 (D11, two PRs), "No combat, no NPCs, no vehicles: the silo's crawler on the ridge of 3.8 is the
second player", "It does not start stage E". `docs/steps.md` D11: "**Breaching** whole, as the first kind: the
abandoned harvester's silo of the example in 3.8 | I play the example from casing to vessel | 3.8, 3.2". Concept 3.8,
"An example: a silo in an abandoned harvester, two people" (seven points), and 3.2 (breaching: "a harvester's ore
silo"). Batch 29's Ruling 7 (taking the ore is D11) and batch 33's question 3 (the silo across a replaced server).

## What is missing today (the research, checked against the code on 21 December 2026)

| # | 3.8's example says | Today | In this batch |
|---|---|---|---|
| 1 | the vessel is lifted aboard; they leave with the ore | the ore stays in the silo; no booking moves it (`JobText.Work` "… ore inside") | 36.1: taken by the lift's hands |
| 2 | fast lift: one anchor point instead of two | the lift's fast lines say "loses no ore"; nothing is kept | 36.1: shown and kept |
| 3 | the comrade runs the sensor | nothing to run: a person perceives a walker at about 100 m, a runner at 270 m | 36.2: `SensorRun` |
| 4 | a crawler shows, four minutes away | no third party (both windows are needed at the lift since 35.2); no time from distance | 36.2: the walker, minutes away |
| 5 | a scene with the two and the crawler | `silo-two` has no sensor helmet and no walker | 36.2: `silo-example` |
| 6 | the casing quiet three minutes; the vessel fast twenty seconds | 220 s and 30 s; the totals 660 s (11 min) and 120 s (2 min) match | no change (question 2) |
| 7 | fully fast is heard for three kilometres | the panel's "heard to" for the fast casing is 150 m (a person 450 m); nothing of a player or the silo is sent past 1 km, and not across cell servers | no change (question 3) |
| 8 | the progress lies in the thing | the silo and its ore are not saved; a replaced server starts a full silo | no change (question 6) |
| 9 | the infiltrator takes the lock while the mechanic prepares the lift; the vessel comes after the sighting | 35's order lets the vessel go beside the lock; the example is still playable (the mechanic keeps watch) | no change |
| 10 | they drive home; the crawler is a vehicle; a lone player's crane | no vehicles | out of scope (notes) |

## Global Constraints

- **Branches.** PR 36.1 = Tasks 1–3 on `batch36/pr1-breaching`, stacked on `batch35/pr2-two-hands` (PR 35.2,
  17f3a87). PR 36.2 = Tasks 4–7 on `batch36/pr2-example`, made by the controller from 36.1's head.
- **Each PR stands on its own and keeps the bot check green**, small and full form, every line as in PR 35.2. No bot
  preset changes and the bot check gains no line; the walker is not in the bot check (Ruling 14).
- **Only D11.** No combat, NPC, vehicle, crane or drone; no save of the silo; no new disturbance, ability or way; no
  step time, sound, vibration or ore price changes (Ruling 13). `System.Random` is not used, and the only clock is the
  server turn (10 turns a second).
- **The AI's first figures of 21 December 2026, one table.** Label it so in `Silo`'s and `SensorRun`'s doc comments,
  each PR body and the report:

  | Figure | Value | Where |
  |---|---|---|
  | The lift's fast price | one anchor point (quiet and safe: two); no ore | `JobStep.FastOneAnchor`, `Silo.Steps` |
  | The ore taken | at the lift's finish, all the ore left in the silo | `Cell.Work` |
  | Its split | one hand: all; two hands: the lower id `ore - ore / 2`, the other `ore / 2` | `Silo.Split` |
  | Running the sensor | the sensor helmet, standing still, not holding F, not downed | `SensorRun.Runs` |
  | The sensor's senses | heat 4000 %, sound 1000 %; no vibration or light | `SensorRun.Senses` |
  | What that sees | a walker on a clear line to 1000 m, a runner to 1400 m, one standing to 800 m; behind a crest, a walker heard to 150 m | `SensorRun.Notices` |
  | Contacts | other members beyond 10 m that it notices, nearest first, at most 4 | `Cell.SensorPictures` |
  | Minutes away | the distance over the contact's pace (creep 1.5, walk 5, run 8 m/s), rounded up to whole minutes; none for one standing | `SensorRun.MinutesAway` |
  | The picture | every 20 turns (2 s), to each member with the sensor helmet | `Cell.SensorPictures` |
  | The walker | player 3; to and fro at 5 m/s along the silo's z between x = −400 m and +300 m (700–1400 m east of the silo), first west | `BotWalk` `Patrol` |
  | The preset | `silo-example`: `silo-two`'s two places and tools, the second with the sensor helmet; place 3 at (+300 m, −3 m); the walker | `cluster/presets/silo-example.json` |

- **The wire changes once per PR.**
  - 36.1, version 24 → 25 (`Protocol.Version`). `JobNow` gains, after `DisturbanceElsewhere`:
    `[property: Key(16)] int? Carried = null` (the ore this member took from the silo; null from an older sender or a
    cell that does not take ore) and `[property: Key(17)] bool OneAnchor = false` (what it holds lies on one anchor
    point). `CodecTests.ProtocolVersionIsTwentyFour` and `SavingCodecTests.TheProtocolVersionIsTwentyFour` become
    `ProtocolVersionIsTwentyFive` and `TheProtocolVersionIsTwentyFive`.
  - 36.2, version 25 → 26. A new server-to-client message, unreliable, tag 26:
    `SensorPicture([property: Key(0)] uint Turn, [property: Key(1)] bool Running, [property: Key(2)] SensorContact[] Contacts)`,
    with `SensorContact([property: Key(0)] byte Place, [property: Key(1)] int DxCm, [property: Key(2)] int DzCm,
    [property: Key(3)] byte Pace)` (a readonly record struct; the offset is the contact minus the receiver). Each
    replaces the last; an empty one clears. The version tests become `…TwentySix`.
  - No other message changes, `PlayerState` included (the ≤ 24-byte test stays exactly as it is).
- **The cell server's log.** 36.1 adds two forms: `ore: player <id> takes <n> ore from the silo, on one anchor point`
  (or `on two anchor points`) and `ore: <n> ore taken from the silo booked`. 36.2 adds none. Every other line is
  unchanged.
- **Lengths.** Work lines and log lines ≤ 72 characters (the client's `match:` prints included); panel lines ≤ 100.
  Every new form is pinned by a test.
- **Unchanged:** the two-close frames (no silo, no sensor helmet); every committed preset; the steps' times, sounds
  and prices in ore; the disturbances; the ledger's sum and the other bookings; the save; the bot check's lines,
  floors and standing faults. A cell without `TakesOre` (36.1) or `Sensors` (36.2) works exactly as batch 35, so every
  test of `CellWorkTests`, `CellSiloHandTests`, `CellSideBySideTests`, `CellTwoHandsTests`, `CellSafelyTests`,
  `CellCoarseTests`, `CellHelmetTests` and `SiloTwoPresetTests` passes unchanged. The only older tests that change are
  named in Ruling 15; an implementer meeting any other failing older test stops and reports it to the controller.
- **Every build and test:** TDD. No `==` on floats in tests, no `System.Random`, no underscores in test names. Strict
  build `dotnet build Gametest.slnx -warnaserror -p:TreatWarningsAsErrors=true -p:EnableNETAnalyzers=true
  -p:AnalysisLevel=latest-recommended -p:EnforceCodeStyleInBuild=true`, 0 warnings. Coverage ≥ 80 %. Stryker ≥ 80 %
  on the changed `Gametest.Logic` files (36.1: `Work/JobStep.cs`, `Work/Silo.cs`; 36.2: `Signature/SensorRun.cs`),
  with a temporary config whose `mutate` is limited to them (never committed).
- **No locked path** is touched: not `.github/`, `.claude/`, `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`,
  `sentences/`, `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`, `bank/`,
  `Directory.Build.*`, `.editorconfig`, `*.globalconfig`. The sentence files at the end of this plan are drafts the
  owner puts on `main` himself. If a locked path turns out to be needed, the PR stops and asks. Never `git add -A`;
  every commit names its paths. Implementers end each commit message with a blank line and
  `Co-Authored-By: Claude Sonnet 5.5 <noreply@anthropic.com>`.
- **Each PR body** starts with `## What the owner plays, and answers`, whose first line is
  `Sentences: sentences/<name>.feature (the owner puts it on main before playing; drafted in the conversation)`, then
  numbered sentences with Given/When/Then bullets and the exact keys (**E** pick up, **H** hand, **Q** way, **F**
  work, **K** safely, **2**/**3** abilities), the last sentence the bot check, then a fenced reply form that ends with
  a figures line.

## Review Focus

1. **The ore is taken once.** A `Work` call repeated for the same turn, and `OreTakes` asked twice for one turn, take
   and book nothing more; after the take `SiloOre` is 0 and stays 0 (Task 3 `TheOreIsTakenOnce`).
2. **Odd ore and a lone lift.** 901 ore split by two gives the lower id 451 and the other 450, whatever order they
   joined in; a cell with `TakesOre` but without `TwoHands` gives the one lifter all of it (Task 1
   `TheSplitGivesTheOddOreToTheFirst`, Task 3 `ALoneLifterTakesItAll`, `TheLowerIdComesFirst`).
3. **The sensor stops at once.** The first picture after the runner holds F, walks or is downed is `Running` false
   and empty, so the screen never shows a stale contact as running; the runner itself and members within 10 m are
   never listed (Task 6 `HoldingFStopsTheSensor`, `TheRunnerAndThoseBesideItAreNotListed`).
4. **A crest hides heat.** Behind a blocked line a walker at 1000 m is not noticed and at 150 m only heard (Task 4
   `ABlockedLineHidesHeatAndHalvesSound`); the walker's own line from the silo is clear (Task 7
   `TheWalkersLineIsClearFromTheSilo`).
5. **Two cells given the same inputs send alike.** Contacts are ordered by distance, then by player id; the take is by
   ascending id, never by arrival (Task 3 `TwoCellsTakeAlike`, Task 6 `TwoCellsSenseAlike`).

## Rulings (the AI's, recorded for the owner's morning report)

1. **The crawler is a third client, "the walker", not the second player.** Since 35.2 the lift needs two hands, so
   both of the owner's windows are needed at the silo: the mechanic and the comrade of the example. The roadmap's
   "second player" is read as "a player, not an NPC or a vehicle": a bot (16.14, on the list of what is ours) that
   only walks a fixed line, and decides nothing. *If wrong:* question 1.
2. **Taking the ore is the lift's finish** (batch 29's Ruling 7). With `TakesOre`, when the lift is finished the ore
   left in the silo goes from `thing:1000000` to the lift's hands, split by `Silo.Split` in ascending id, one booking
   each, keyed `take-ore-<player>-<server>-<fence>-<turn>` like a loss. `SiloOre` becomes 0. *If wrong:* question 5.
3. **The fast lift's price is one anchor point** (3.8: "Fast means one anchor point instead of two, and the cargo must
   not be driven hard"). It is shown before the choice on the lift's step line and fast way line, kept on the ore
   taken (`OneAnchor`) and told to its holders. With no vehicle it has no effect yet. The panel's heading is left as
   it is (it names ore). *If wrong:* question 4.
4. **What a hand holds is the silo cell's count, told in `JobNow.Carried`.** It is not saved, and another cell does
   not show it; the ledger's player account is the truth. A refused take is logged and not given back, as a refused
   loss (batch 29's Ruling 8). *If wrong:* question 6.
5. **`TakesOre` is an init flag**, set by the cell server with `Silo` (as `Disturbs`, `SideBySide`, `TwoHands`).
   Without it a cell is batch 35's to the turn: the open line, no `Carried`, no take. *If wrong:* the flag goes and
   the older open-line tests are rewritten.
6. **Running the sensor** needs the sensor helmet (7.3: the helmet holds "the sensors"), standing still, not holding
   F, not downed. "Whoever is not working keeps watch or runs the sensor" (3.8). *If wrong:* question 7.
7. **The sensor's senses**: heat 4000 %, sound 1000 %, through the sightline and the conditions as a person's senses
   (`Sensing.Notices`). Ten times a person's heat, so a walker is seen at 1000 m, the edge of what a cell sends.
   *If wrong:* two figures in `SensorRun.Senses`.
8. **Contacts are the cell's other members** beyond `Perceiving.NearCm` (10 m) that the sensor notices, nearest first
   and then by id, at most 4. Shadows and bridges of a neighbour cell are not listed: the preset is one cell server.
   *If wrong:* the same loop over the cell's others, one more source.
9. **Minutes away** are the contact's distance to the runner over its pace's speed (`FootSpeeds`: creep 150, walk 500,
   run 800 cm/s), rounded up to whole minutes; none for one standing still. A walker at 1000 m is "4 minutes away".
   *If wrong:* one function.
10. **The picture** goes every `CoarseMarker.EveryTurns` (20 turns, 2 s), unreliable, to each member with the sensor
    helmet, `Running` false and empty when it does not run. `Cell.Sensors` is an init flag set with `Silo`, so no
    older preset sends it. *If wrong:* a picture only on change (more state in the cell).
11. **The walker** is the bot with `--walk patrol`: from place 3, to and fro along the silo's z between x = −40 000 and
    +30 000 cm, first west, at the bot's 5 m/s. `tools/cluster.sh` starts it, once, when the preset says
    `"walker": true` and two `client joined` lines have been logged, so it always joins third; it is stopped with the
    cluster. On the sensor it comes into 1000 m about 80 s after it joins and is seen for about two minutes of every
    four and a half. *If wrong:* the band's two constants, or question 1.
12. **The preset `silo-example`** is `silo-two` with the second place's sensor helmet, a third place at (+30 000, −300)
    facing west, and `"walker": true`. `silo-two` is left as it is. *If wrong:* one file.
13. **No figure of 3.8's example that differs is changed** (the casing quiet 220 s against "three minutes", the
    vessel fast 30 s against "twenty seconds", "heard for three kilometres"): only the owner changes a time, and the
    roadmap says no balancing. *If wrong:* questions 2 and 3.
14. **The bot check gains no line**, and no bot preset changes; the walker is a play aid. *If wrong:* a line in a later
    batch.
15. **Older tests that change:** the version tests are renamed in both PRs; in 36.1
    `JobTextTests.ThePanelOfTheOlderCallIsUnchanged` (its second panel's lines `4. lift aboard · 20 s …` and `fast ·
    20 s …` gain the anchor words); in 36.2 `BotOptionsTests.TheUsageNamesTheFlags` (the usage names `patrol`).
    Nothing else. *If wrong:* an implementer meeting another failing older test stops and reports.

---

## PR 36.1: the vessel taken (`batch36/pr1-breaching`)

### Task 1: the anchor price and the split (pure, Logic)

**Files:**
- Modify: `src/Gametest.Logic/Work/JobStep.cs`, `src/Gametest.Logic/Work/Silo.cs` (the lift; `Split`; the doc tables)
- Test: modify `tests/Gametest.Logic.Tests/Work/JobStepTests.cs`, `tests/Gametest.Logic.Tests/Work/SiloTests.cs`

**Interfaces:**
- Produces:
  - `JobStep(…, int FastOre = 0, int Hands = 1, bool FastOneAnchor = false)`;
    `public bool OneAnchor(WorkWay way)`: true only for `WorkWay.Fast` with `FastOneAnchor`; a value that is not a way
    throws `ArgumentOutOfRangeException` (as `OreLost`).
  - `Silo.Steps[3]` ("lift aboard") made with `oneAnchor: true` (`Silo.Step` gains `bool oneAnchor = false`); the doc
    table's lift row ends "fast on one anchor point".
  - `public static IReadOnlyList<int> Split(int ore, int hands)`: hands 1 → `[ore]`; 2 → `[ore - ore / 2, ore / 2]`;
    ore below 0 or hands not 1 or 2 throw `ArgumentOutOfRangeException`.

- [ ] **Step 1: Write the failing tests.**
  - `JobStepTests.OnlyTheFastWayOfAnAnchoredStepHasOneAnchor`: a step with `FastOneAnchor` → `OneAnchor(Fast)` true,
    `Quiet` and `Safe` false; without it all false; `(WorkWay)9` throws.
  - `SiloTests.TheFastLiftIsOnOneAnchorPoint`: `Silo.Steps[3].FastOneAnchor` true, steps 0–2 false.
  - `SiloTests.TheSplitGivesTheOddOreToTheFirst`: `Split(900, 2)` `[450, 450]`; `Split(901, 2)` `[451, 450]`;
    `Split(1, 2)` `[1, 0]`; `Split(0, 2)` `[0, 0]`; `Split(900, 1)` `[900]`; `Split(-1, 1)`, `Split(9, 0)`,
    `Split(9, 3)` throw.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Logic.Tests --filter
  "FullyQualifiedName~JobStepTests|FullyQualifiedName~SiloTests"`. Expected: FAIL (no `FastOneAnchor`, no `Split`).
- [ ] **Step 3: Implement** `JobStep` and `Silo`.
- [ ] **Step 4: Run the Logic tests and Stryker on `JobStep.cs` and `Silo.cs`.** Expected: green, ≥ 80 %.
- [ ] **Step 5: Commit** "The fast lift lies on one anchor point, and the silo's ore splits between its hands".

### Task 2: the words, the wire and the booking (pure, Rules)

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (version 25; `JobNow` keys 16–17 and its doc comment),
  `src/Gametest.Rules/JobText.cs`, `src/Gametest.Rules/Ledger/ThingBookings.cs`
- Test: modify `tests/Gametest.Rules.Tests/Protocol/CodecTests.cs`, `Protocol/SavingCodecTests.cs`,
  `JobTextTests.cs`, `Ledger/ThingBookingsTests.cs`

**Interfaces:**
- Consumes: Task 1 (`JobStep.OneAnchor`).
- Produces:
  - `JobNow(…, int? Carried = null, bool OneAnchor = false)`.
  - `ThingBookings.TakeOre(int player, int ore, int server, long fence, uint turn)`: key
    `take-ore-<player>-<server>-<fence>-<turn>`, from `LedgerAccount.Thing(Silo.ThingId)` to
    `LedgerAccount.Player(player)`, `ore`, note `"lifted aboard"`, `LedgerAssets.Ore`; player below 1, ore below 1 or
    server below 0 throw.
  - `JobText.StepLine(int number, WorkStep step, int ore = 0, bool oneAnchor = false)` and
    `JobText.WayLine(WorkWay way, WorkStep step, int ore, bool chosen, bool oneAnchor = false)`: with `oneAnchor`,
    the step line gains ` · one anchor point` after the price, and the way line's price reads
    `<price>, one anchor point`. `Steps(…)` passes `steps[i].OneAnchor(way)` and `OneAnchor(w)` for each way line.
  - `JobText.Work(…, int? carried = null, bool oneAnchor = false)`: with the silo open (step 4) and `carried` not
    null: `the vessel is aboard: you hold <n> ore, on one anchor point` (or `on two anchor points`) for `carried ≥ 1`,
    and `the vessel is aboard: the hands that lifted it hold its ore` for 0. With `carried` null the open line is
    today's.

- [ ] **Step 1: Write the failing tests.**
  - `CodecTests.AJobNowWithTheOreCarriedRoundTripsAndAnOlderOneReadsTheDefaults` (`Carried` 450, `OneAnchor` true
    round-trip; a sixteen-element array reads null, false); `ProtocolVersionIsTwentyFive` replaces
    `ProtocolVersionIsTwentyFour`. `SavingCodecTests.TheProtocolVersionIsTwentyFive` replaces
    `TheProtocolVersionIsTwentyFour`.
  - `ThingBookingsTests.TakingOreMovesItFromTheSiloToThePlayer`: `TakeOre(1, 450, 2, 7, 1234)` has key
    `take-ore-1-2-7-1234`, from `thing:1000000`, to `player:1`, 450, asset `ore`; the throws above.
  - `JobTextTests`:
    - `TheFastLiftNamesItsAnchorBeforeTheChoice`: `Steps(3, Fast, 900)` has
      `4. lift aboard · 20 s · heard to 60 m, felt to 120 m · one anchor point · next` and
      `fast · 20 s · heard to 60 m, felt to 120 m · loses no ore, one anchor point · chosen`; `Steps(3, Safe, 900)`
      has no "anchor" in its step 4 line, but its fast way line has `loses no ore, one anchor point`.
    - `ThePanelOfTheOlderCallIsUnchanged`: its second panel's two lift lines as above (Ruling 15); the first panel
      unchanged.
    - `TheVesselAboardSaysWhatYouHold`: `Work(4, 0, false, JobPause.None, false, WorkWay.Fast, 0, carried: 450,
      oneAnchor: true)` is exactly `the vessel is aboard: you hold 450 ore, on one anchor point`; `oneAnchor: false`
      → `… on two anchor points`; `carried: 0` → `the vessel is aboard: the hands that lifted it hold its ore`;
      `carried: null` → `the silo is open: all 4 steps done, 0 ore inside`. Each ≤ 72 characters.
    - `EveryPanelLineFits` unchanged (still ≤ 100 with the anchor words).
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~Codec|FullyQualifiedName~JobText|FullyQualifiedName~ThingBookings"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Rules tests above and the strict build of `Gametest.Rules`.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The words and the booking for the vessel aboard, protocol version 25".

### Task 3: the cell takes the ore at the lift's finish, behind its flag; the host books it; the client says it

**Files:**
- Modify: `src/Gametest.Rules/Cell.cs`, `src/Gametest.CellServer/CellHost.cs` (bookings, settling, the two log
  forms), `src/Gametest.CellServer/Program.cs` (`TakesOre = preset.Silo`), `client/Match.cs` (`ShowJob` passes
  `job.Carried` and `job.OneAnchor` to `JobText.Work`)
- Test: create `tests/Gametest.Rules.Tests/CellTakeOreTests.cs`

**Interfaces:**
- Consumes: Tasks 1 and 2.
- Produces:
  - `public bool TakesOre { get; init; }` (doc as `TwoHands`).
  - In `Work`, when a step finishes and the silo is then done, with `TakesOre`: the lift's keepers that counted, in
    ascending id, take `Silo.Split(SiloOre, keepers.Count)` and `step.Step.OneAnchor(job.Way)`; `SiloOre` becomes 0;
    each share of 1 or more is listed in `Taken` and kept for its player (`OreCarried`); a share of 0 is listed
    nowhere.
  - `public IReadOnlyList<(int PlayerId, int Ore, bool OneAnchor)> Taken { get; }`: this counting call's takes;
    empty after a call that did not count, as `Finished`.
  - `public int OreCarried(int playerId)`: the ore the player took in this cell, 0 for none.
  - `public IReadOnlyList<BookRequest> OreTakes(uint turn, int server, long fence)`: as `OreLosses`, one
    `ThingBookings.TakeOre` per take of that turn, in order; none for another turn, nor twice for one.
  - `public int? SettleTake(string key, BookOutcome outcome, bool resent = false)`: as `SettleOre`, counting
    `OreTakenBooked` and `OreTakesRefused`.
  - `JobOf`: with `TakesOre`, `Carried = OreCarried(id)` and `OneAnchor` its anchor; a member's `JobNow` is resent
    when either changes (if the cell compares fields, add both).
  - `CellHost`: after the losses, `cell.OreTakes(turn, server, fence)` go to the bookings; for each of `cell.Taken`
    the log line `ore: player <id> takes <n> ore from the silo, on one anchor point` (or `on two anchor points`); a
    settled take that was booked logs `ore: <n> ore taken from the silo booked`, and a refused one the existing
    `the ledger refused <key>: <outcome>`.

- [ ] **Step 1: Write the failing tests** (`CellTakeOreTests`, helpers as `CellTwoHandsTests` with `SideBySide`,
  `TwoHands` and `TakesOre` set; fast; the lock and the vessel done by turn 700, the vessel fast so 900 ore are left;
  both hold from 701, so the lift ends at turn 900).
  - `TheTwoHandsTakeTheOreAtTheLift`: at 900 `Taken` is `[(1, 450, true), (2, 450, true)]`, `SiloOre` 0,
    `OreCarried(1)` 450; 1's `JobNow` has `Carried` 450, `OneAnchor` true; `OreTakes(900, 1, 3)` is two bookings
    keyed `take-ore-1-1-3-900` and `take-ore-2-1-3-900`.
  - `TheOreIsTakenOnce`: `Work(900)` again lists nothing new and `SiloOre` stays 0; `OreTakes(900, …)` a second time
    is empty; `OreTakes(899, …)` is empty.
  - `ASafeLiftIsOnTwoAnchorPoints`: the lift safe: `Taken` holds `false`; 1's `JobNow.OneAnchor` false.
  - `TheLowerIdComesFirst`: 2 joins before 1: `Taken` is still `[(1, 450, true), (2, 450, true)]` (the odd ore is
    `Silo.Split`'s, pinned in Task 1; no price today leaves an odd silo).
  - `ALoneLifterTakesItAll`: `TakesOre` without `TwoHands`: 1 alone lifts and takes 900.
  - `AWatcherHoldsNone`: a third member at the silo that did not lift has `JobNow.Carried` 0.
  - `SettlingATakeCountsIt`: Booked → 450 and `OreTakenBooked` 450; Duplicate not resent → `OreTakesRefused` 1; an
    unknown key → null.
  - `WithoutTakesOreTheCellIsBatch35s`: the same inputs to a cell without the flag: `Taken` empty, `SiloOre` 900,
    `JobNow.Carried` null, `OreTakes` empty.
  - `TwoCellsTakeAlike`: the same inputs, joined in another order: equal `Taken`, `JobNow`s and bookings.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~CellTakeOre"`.
- [ ] **Step 3: Implement** `Cell`, then `CellHost` and `Program.cs`, then the one call in `Match.cs`.
- [ ] **Step 4: Run all test projects and the strict build** (with the client and the bots). Every older test passes
  unchanged but those of Ruling 15. Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The hands that lift the vessel aboard take the silo's ore, and the ledger books it".

**The controller then, not an implementer** (on the AI's own isolated network, never while the owner plays):
- runs the bot check, small form and the full form once: green, every line as in PR 35.2;
- draws the two-close frames: byte-identical; checks coverage;
- draws a scratch run of `silo-two` (timelines not committed; a fresh ledger): the headless timeline partner joins
  first (player 1, place 0, the torch) and the drawn window second (player 2, place 1, the breaching tool); both use
  `pick_up`, `hand` and `way` to fast. Both work the casing, the lock and the vessel; at the lift, a checkpoint with
  the panel's `4. lift aboard · 20 s · heard to 60 m, felt to 120 m · one anchor point` and the way line `… loses no
  ore, one anchor point · chosen`; both hold `work`: a checkpoint after the lift with `the vessel is aboard: you hold
  450 ore, on one anchor point` and `ore in the silo: 0 of 1000`; the cell server's log has `ore: player 1 takes 450
  ore from the silo, on one anchor point`, the same for player 2, and two `ore: 450 ore taken from the silo booked`;
- opens PR 36.1 with the body below.

**The PR body opens with "What the owner plays, and answers":**

`Sentences: sentences/vessel-aboard.feature (the owner puts it on main before playing; drafted in the conversation)`

1. The lift's price is on the screen before the choice.
   - Given `tools/play.ps1 <this pull request> -Preset silo-two`, the first window with the cutting torch (**E**
     twice, **H**) and the second with the breaching tool (**E** twice, **H**), and the casing, the lock and the
     vessel done fast (**Q** to fast, **F** held)
   - When I look at the panel at the lift
   - Then step 4 reads "4. lift aboard · 20 s · … · one anchor point", and the fast way line "… loses no ore, one
     anchor point · chosen"
2. The two that lift take the ore.
   - Given that
   - When both windows hold **F** until the lift is done
   - Then both say "the vessel is aboard: you hold 450 ore, on one anchor point", the panel ends "ore in the silo: 0
     of 1000", and the log says "ore: player 1 takes 450 ore from the silo, on one anchor point" and the same for
     player 2, then "ore: 450 ore taken from the silo booked" twice
3. Lifted safely, it lies on two anchor points.
   - Given a new start, and every step done in the safe way (the vessel safe, so 1000 ore are left)
   - When both lift
   - Then both say "the vessel is aboard: you hold 500 ore, on two anchor points"
4. The bot check still holds.
   - Given this pull request's code
   - When I start `tools/bot-check.sh` and it ends
   - Then every line reads as in PR 35.2, and the last line is `bot check: green`

```
1. holds / does not hold: …
2. holds / does not hold: …
3. holds / does not hold: …
4. holds / does not hold: …
The figures feel: … (the ore taken at the lift's finish, split between the two hands; the fast lift on one anchor point, with no effect until a vehicle)
```

Below the sentences: the scratch frames, the `ore:` lines, the figures table (labelled the AI's first figures of 21
December 2026), the Rulings, the questions, "Protocol version 25 (JobNow gains Carried and OneAnchor)", and "No locked
path; the sentence file is the owner's to put on main."

---

## PR 36.2: the example whole (`batch36/pr2-example`)

### Task 4: running the sensor (pure, Logic)

**Files:**
- Create: `src/Gametest.Logic/Signature/SensorRun.cs`
- Test: create `tests/Gametest.Logic.Tests/Signature/SensorRunTests.cs`

**Interfaces:**
- Produces, in `public static class SensorRun` (namespace `Gametest.Logic`; its doc comment holds the sensor rows of
  the figures table, labelled the AI's first figures of 21 December 2026):
  - `public static IReadOnlyList<Sense> Senses { get; }` = heat 4000, sound 1000.
  - `public static bool Runs(HelmetKind helmet, Pace pace, bool holdsWork, bool downed)`: sensor helmet, `Pace.Still`,
    not holding, not downed.
  - `public static Channels Notices(ChannelStrengths other, int distanceCm, bool clearLine, ChannelPercents conditions)`:
    `Sensing.Notices(Senses, …)`.
  - `public static long DistanceCm(int dxCm, int dzCm)`: the floor of the ground distance, by an integer square root
    (as `SensorText` finds it; move that private helper here and call it from both).
  - `public static int? MinutesAway(long distanceCm, Pace pace)`: null for `Pace.Still`; else
    `ceil(distanceCm / (speed × 60))` with `FootSpeeds` (creep 150, walk 500, run 800); a negative distance throws.

- [ ] **Step 1: Write the failing tests** (`SensorRunTests`, with `FootSignature.Of(pace, GroundKind.Firm, 0)` for
  the strengths).
  - `OnlyAStillSensorHelmetNotWorkingRuns`: true for (Sensor, Still, false, false); false when any one changes
    (Simple; Walk; holding; downed).
  - `AWalkerIsSeenToAThousandMetres`: walking, clear, neutral: 100 000 cm has `Heat`; 100 001 cm is `None`. Running
    to 140 000; standing to 80 000.
  - `ABlockedLineHidesHeatAndHalvesSound`: walking, blocked: 100 000 cm `None`; 15 000 cm `Sound` only; 15 001 `None`.
  - `TheMinutesAreRoundedUp`: walking 100 000 → 4; 90 000 → 3; 90 001 → 4; running 100 000 → 3; creeping 15 000 → 2;
    walking 1 → 1; 0 → 0; still → null; −1 throws.
  - `TheDistanceIsTheFloor`: (300, 400) → 500; (1, 1) → 1; (100 000, 0) → 100 000.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Logic.Tests --filter
  "FullyQualifiedName~SensorRunTests"`.
- [ ] **Step 3: Implement** `SensorRun`, and point `SensorText` at `DistanceCm` (its tests unchanged).
- [ ] **Step 4: Run all test projects and Stryker on `SensorRun.cs`.** Expected: green, ≥ 80 %.
- [ ] **Step 5: Commit** "Running the sensor: what a still sensor helmet notices, and how many minutes away".

### Task 5: the picture's wire and words (pure, Rules)

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (version 26; `SensorContact`, `SensorPicture`, tag 26)
- Create: `src/Gametest.Rules/SensorPictureText.cs`
- Test: modify `tests/Gametest.Rules.Tests/Protocol/CodecTests.cs`, `Protocol/SavingCodecTests.cs`; create
  `tests/Gametest.Rules.Tests/SensorPictureTextTests.cs`

**Interfaces:**
- Consumes: Task 4.
- Produces:
  - `SensorContact` and `SensorPicture` as in Global Constraints.
  - `SensorPictureText.Line(SensorContact contact)`:
    `sensor: player <place> to the <Helmet.Compass(dx, dz)>, <metres> m, <pace>, <n> minutes away`, with the pace
    `still`, `creeping`, `walking` or `running`, `1 minute away` for one, and for a still contact the line ends
    `, still` with no minutes. Metres are `SensorRun.DistanceCm / 100`.
  - `SensorPictureText.Lines(SensorPicture? picture, bool sensorHelmet)`: no helmet → `[]`; helmet and no picture or
    not running → `["sensor: stand still and let go of F to run it"]`; running and no contacts →
    `["sensor: no one in reach"]`; else one `Line` per contact, in the order sent.

- [ ] **Step 1: Write the failing tests.**
  - `CodecTests.ASensorPictureRoundTrips` (two contacts, `Running` true; an empty one); `ProtocolVersionIsTwentySix`
    replaces `ProtocolVersionIsTwentyFive`; `SavingCodecTests.TheProtocolVersionIsTwentySix` likewise.
  - `CodecTests.TheFullestSensorPictureFitsAPacket`: four contacts with the largest values encode within
    `Outbox.MaxPacketBytes`.
  - `SensorPictureTextTests`:
    - `AWalkerFourMinutesAway`: place 3, (100 000, 0), walk → exactly
      `sensor: player 3 to the east, 1000 m, walking, 4 minutes away`.
    - `OneMinuteAndStill`: (2000, 0) walking → `…, 20 m, walking, 1 minute away`; still →
      `sensor: player 3 to the east, 20 m, still`.
    - `TheLinesSayWhetherItRuns`: the four cases of `Lines` above.
    - `EveryLineFits`: every pace, compass point, place 1–255 and distance to 10 000 m gives a line ≤ 72 characters.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~Codec|FullyQualifiedName~SensorPictureText"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Rules tests above and the strict build of `Gametest.Rules`.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The sensor's picture and its words, protocol version 26".

### Task 6: the cell sends the picture, behind its flag; the client shows it

**Files:**
- Modify: `src/Gametest.Rules/Cell.cs`, `src/Gametest.CellServer/CellHost.cs` (send beside the coarse marks),
  `src/Gametest.CellServer/Program.cs` (`Sensors = preset.Silo`), `client/Match.cs`
- Test: create `tests/Gametest.Rules.Tests/CellSensorTests.cs`

**Interfaces:**
- Consumes: Tasks 4 and 5.
- Produces:
  - `public bool Sensors { get; init; }` (doc as `TwoHands`).
  - `public IReadOnlyList<(int PlayerId, SensorPicture Message)> SensorPictures(uint turn)`: on turns that are a
    multiple of `CoarseMarker.EveryTurns`, with `Sensors`, one picture to each member whose helmet is the sensor
    helmet; `Running` is `SensorRun.Runs(member.Helmet, its signature's pace, its last taken state works, downed)`;
    when it runs, each other member beyond `Perceiving.NearCm` whose strengths (as the buoys read that member: its
    signature with its work step and alarm) the sensor notices through the sightline and the conditions, as
    `SensorContact(place, dx, dz, pace)`, nearest first then by id, at most 4. Otherwise nothing.
  - `CellHost`: sends each picture unreliably to its player, next to `CoarseToSend`.
  - `Match.cs`: keeps the last picture; a label under the perception lines shows `SensorPictureText.Lines(picture,
    welcome.Helmet == sensor)`, one line each; when the first line changes, prints `match: <line>`.

- [ ] **Step 1: Write the failing tests** (`CellSensorTests`; a cell with `Sensors` and no ground unless named; member
  1 joins with the sensor helmet at the silo's place 1 and stands; member 2 walks along x at 50 cm a turn).
  - `AStillSensorHelmetSeesAWalkerFourMinutesAway`: 2 at 1000 m east, walking: on turn 20, 1's picture is `Running`
    with one contact `(2, 100 000, 0, Walk)` (the place byte member 2 joined with); on turn 19 nothing is sent.
  - `TheWalkerBeyondTheReachIsNotListed`: 2 at 1001 m: `Running`, no contacts.
  - `HoldingFStopsTheSensor`: 1 holds F: the next picture is `Running` false and empty; it lets go: running again.
    Walking or downed does the same.
  - `TheRunnerAndThoseBesideItAreNotListed`: a member 4 m away is not listed; 1 is not in its own picture.
  - `TheNearestComeFirstAndFourAtMost`: six walkers at 200–700 m: four contacts, nearest first; two at the same
    distance by id.
  - `ASimpleHelmetIsSentNothing`: a simple-helmet member gets no picture.
  - `WithoutSensorsNothingIsSent`: the same cell without the flag: `SensorPictures` empty on every turn.
  - `TwoCellsSenseAlike`: the same inputs, joined in another order: equal pictures.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~CellSensor"`.
- [ ] **Step 3: Implement** `Cell`, then `CellHost` and `Program.cs`, then `Match.cs`.
- [ ] **Step 4: Run all test projects and the strict build** (with the client and the bots). Every older test passes
  unchanged but those of Ruling 15. Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The cell tells a still sensor helmet who it sees and how far away in minutes".

### Task 7: the walker, the preset that sets the scene, and the cluster that starts it

**Files:**
- Modify: `src/Gametest.Rules/BotCheck/BotWalk.cs` (`WalkPattern.Patrol`, `Walk.Patrol`),
  `src/Gametest.Rules/BotCheck/BotOptions.cs` (`--walk patrol`, `Usage`), `src/Gametest.Bot/Program.cs` (with
  `--walk patrol` the measurements are not printed, as for `crowd`), `src/Gametest.Rules/Preset.cs` (`"walker"`),
  `tools/cluster.sh`
- Create: `cluster/presets/silo-example.json`
- Test: modify `tests/Gametest.Rules.Tests/BotCheck/BotWalkTests.cs`, `BotCheck/BotOptionsTests.cs`; create
  `tests/Gametest.Rules.Tests/SiloExamplePresetTests.cs`

**Interfaces:**
- Consumes: Task 4 (`SensorRun.Notices`).
- Produces:
  - `WalkPattern.Patrol`: the band x −40 000 to +30 000 cm at z `Silo.ZCm`, by the same arithmetic as `Crowd` (into
    the band along x, to its z, then to and fro, first west); `Walk.Patrol` gives `Patrol` to every bot.
  - `BotOptions.Usage`: `[--walk border|corner|crowd|patrol]`.
  - `Preset.Walker` (`bool`, the preset's `"walker"`, false when missing).
  - `cluster/presets/silo-example.json`: name `silo-example`; clock 10:00 fixed; weather clear, not turning; silo;
    places `(-110200, -300, 9000)`, `(-109800, -300, -9000, "helmet": "sensor")`, `(30000, -300, -9000)`; crates the
    torch at `(-110200, -200)` and the tool at `(-109800, -200)`; `"walker": true`; one checkpoint `silo-example` at
    frame 120.
  - `tools/cluster.sh`: when `$dir/presets/$preset.json` holds `"walker": true`, a background job waits until the
    cell servers' logs hold two `client joined` lines (as `draw-frames.sh`'s `joins`), then runs
    `dotnet "$dir/bot/Gametest.Bot.dll" --address 127.0.0.1 --count 1 --seconds 3600 --walk patrol` with its output
    in `$dir/walker.log`, and prints `the walker (player 3) is walking; its log is <path>`; the job and the bot are
    stopped when the script exits. Nothing changes for any other preset.

- [ ] **Step 1: Write the failing tests.**
  - `BotWalkTests.ThePatrolWalksWestFromItsPlaceAndBack`: from (30 000, −300): at 0 s x 30 000; 70 s x −5 000; 140 s
    −40 000; 210 s −5 000; 280 s 30 000; z always −300; no step between two tenths of a second longer than 50 cm.
  - `BotWalkTests.PatrolGivesEveryBotThePatrol`: `PatternOf(0, 1, Walk.Patrol)` is `Patrol`.
  - `BotOptionsTests.TheWalkCanBePatrol` (`--walk patrol` parses); `TheUsageNamesTheFlags` with `patrol` (Ruling 15).
  - `SiloExamplePresetTests` (load as `SiloTwoPresetTests`):
    - `ItLoadsWithTheSiloAndTheWalker`: name, `Silo`, `Walker`, two crates.
    - `TheTwoAtTheSiloAreSiloTwos`: places 0 and 1 and the crates equal `silo-two`'s; `HelmetFor(0)` simple,
      `HelmetFor(1)` sensor.
    - `TheWalkerStartsFourteenHundredMetresEast`: place 2 is (30 000, −300), 1400 m east of the silo, beyond the
      sensor's reach for a walker.
    - `TheWalkersLineIsClearFromTheSilo`: `Sightline.Clear(Ground.SmallWorld, -109 800, -300, x, -300)` for x
      −40 000 and −10 000. If it is not clear, the implementer stops and reports to the controller, who picks another
      line (Ruling 11); no constant is changed to make it pass.
    - `TheWalkerIsSeenAtAThousandMetres`: `SensorRun.Notices(FootSignature.Of(Walk, the ground's kind at (−10 000,
      −300), 0), 99 800, true, neutral)` has `Heat`.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~BotWalk|FullyQualifiedName~BotOptions|FullyQualifiedName~SiloExamplePreset"`.
- [ ] **Step 3: Implement** `BotWalk`, `BotOptions`, the bot's `Program.cs`, `Preset`, the preset file, then
  `cluster.sh`.
- [ ] **Step 4: Run all test projects, the strict build, and `bash -n tools/cluster.sh`** (and `shellcheck` if it is
  installed). Expected: green, 0 warnings, no shell error.
- [ ] **Step 5: Commit** "The walker on the silo example's line, and the preset that sets the scene".

**The controller then:** the bot check (small, and full once), the two-close frames byte-identical, and a scratch
run of `silo-example`: the headless timeline partner joins first (player 1, place 0, the torch) and the drawn window
second (player 2, place 1, the sensor helmet, the breaching tool); once both have joined, the controller starts the
walker by hand, as `cluster.sh` would (`--walk patrol`), and it joins as player 3 at place 2.
- **Run 1, the sensor:** the drawn window stands still: checkpoint `sensor: no one in reach`; about 80 s after the
  walker joined: checkpoint `sensor: player 3 to the east, 1000 m, walking, 4 minutes away` (the log `match: sensor:
  player 3 …`); the drawn window holds `work`: checkpoint `sensor: stand still and let go of F to run it`.
- **Run 2, the example, fast to fit the drawing:** casing by the partner (the bind answered), the lock by the drawn
  window with the countdown answered by **2**, both `way` to fast, the vessel (`loses 100 ore, a tenth`), the lift by
  both: checkpoint `the vessel is aboard: you hold 450 ore, on one anchor point`.
- opens PR 36.2 with the body below.

**The PR body opens with "What the owner plays, and answers":**

`Sentences: sentences/silo-example.feature (the owner puts it on main before playing; drafted in the conversation)`

1. Two at the silo, and the comrade runs the sensor.
   - Given `tools/play.ps1 <this pull request> -Preset silo-example`, the first window (the mechanic) with the cutting
     torch (**E**, **H**) and the second (the comrade, in the sensor helmet) with the breaching tool (**E**, **H**)
   - When the second window stands still and does not hold **F**
   - Then it says "sensor: no one in reach" (or already a contact), and when it walks, "sensor: stand still and let
     go of F to run it"
2. The casing, quiet.
   - Given the first window with **Q** at quiet
   - When it holds **F** at the silo, while the second keeps still
   - Then it says "working: break the casing, quiet, …", the casing is done after 220 s, and "The valley buoy does
     not notice you" stays on the first window's screen
3. The lock, taken over, and its countdown frozen.
   - Given the casing done, and the second window with **Q** at safe
   - When the second window holds **F** on the lock and its countdown comes at 45 s, and the second window presses
     **2** (*Freeze the Counter*)
   - Then the countdown is answered, no alarm sounds, and the lock is done
4. Someone on the sensor, four minutes away.
   - Given the lock done, the second window standing still without **F** (the walker comes and goes; wait up to about
     four minutes)
   - When player 3 comes within reach from the east
   - Then the second window says "sensor: player 3 to the east, 1000 m, walking, 4 minutes away", and the minutes
     fall as it comes nearer
5. Fast for the last two, and its price on the screen first.
   - Given that, and both windows with **Q** at fast
   - When I read the panel before holding **F**
   - Then step 3 reads "… loses 100 ore, a tenth" and step 4 "… one anchor point"
6. The vessel, fast.
   - Given that
   - When the first window holds **F** on the vessel
   - Then it is done in 30 s, and the panel ends "ore in the silo: 900 of 1000"
7. The lift needs two, and we leave with the ore before player 3 is here.
   - Given the vessel done
   - When both windows hold **F**
   - Then the lift is done in 20 s, both say "the vessel is aboard: you hold 450 ore, on one anchor point", and the
     sensor still shows player 3 minutes away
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
The figures feel: … (the sensor sees a walker to 1000 m, "4 minutes away"; the walker to and fro 700–1400 m east; the casing quiet 220 s, the vessel fast 30 s, against the example's three minutes and twenty seconds)
```

Below the sentences as in 36.1, with "Protocol version 26 (SensorPicture, tag 26)" and "tools/cluster.sh starts the
walker for a preset with \"walker\": true".

---

## Questions only the owner can answer (for the morning report)

1. **Who is the crawler (Ruling 1)?** Since 35.2 both windows are needed at the lift.
   - (A) A third client, the walker: a bot that only walks to and fro 700–1400 m east, started by the cluster, as
     built. The AI's recommendation: it keeps the example's two people, and it is a player, not an NPC.
   - (B) The second window plays the crawler, and the first works the silo alone; this needs a lone hand to lift
     (batch 35's question 7, B).
   - (C) No crawler until vehicles and NPCs come; D11 is played without the sighting.
2. **The example's figures (Ruling 13).** The totals match (quiet 660 s = 11 min, fast 120 s = 2 min), but the casing
   quiet is 220 s, not three minutes, and the vessel fast 30 s, not twenty seconds.
   - (A) As they are, until balancing. The AI's recommendation: the roadmap says no balancing, and the totals are
     the example's.
   - (B) The example's own: casing quiet 180 s and lift quiet 150 s; vessel fast 20 s and lift fast 30 s (totals
     unchanged), in a small pull request of its own.
   - (C) The owner sets new times.
3. **"Heard for three kilometres" (Ruling 13).** Today the panel's fast casing is heard to 150 m (a person hears it to
   450 m), and nothing of a player or of the silo is sent past 1 km, nor across cell servers.
   - (A) A later batch: the silo worked fast as a coarse-marked source (as batch 18's work site), sent to every cell
     server's players within its reach. The AI's recommendation: it is the honest form of "heard across the valley".
   - (B) Raise the fast steps' sound now; nearby buoys and players hear more, but still nothing past 1 km.
   - (C) Leave it.
4. **The fast lift's price without a vehicle (Ruling 3).**
   - (A) Shown before the choice and kept on the ore held, with no effect until a vehicle carries it, as built. The
     AI's recommendation: it is 3.8's price, and its effect belongs to the drive.
   - (B) A price now: a holder on one anchor point who runs loses some ore (a figure to set).
   - (C) The fast lift loses ore, like the vessel.
5. **Where the lifted ore goes (Ruling 2).**
   - (A) Split between the two that lifted, as built. The AI's recommendation: each window holds and reads its share.
   - (B) All to one (the lower id).
   - (C) Into a vessel thing that can be carried, put down and handed, with its weight; a pull request of its own,
     best with stage E's buyer.
6. **The silo across a replaced cell server (Ruling 4; batch 33's question 3, still open).** The silo, its steps and
   what each hand holds are not saved; the ledger is the truth and refuses a second take.
   - (A) As it is. (B) Saved with the cell, the ore read back from the ledger, in a pull request of its own before
     stage E. The AI's recommendation: (B), since 3.8 says the progress lies in the thing.
7. **Running the sensor (Ruling 6).**
   - (A) The sensor helmet, still, not working, as built. The AI's recommendation: the helmet holds the sensors (7.3).
   - (B) Anyone not working. (C) A sensor tool in hand, with its own two abilities (the tools' table, D5).
8. **The figures** are the AI's first: each reply form's last line asks.

**Notes, not questions:** "they drive home" and a lone player's crane or drone need vehicles and wait for them; the
example's vessel after the sighting is played under batch 35's order by the mechanic keeping watch during the lock.

---

## Sentence files (drafts for the owner, who puts them on `main`)

`sentences/vessel-aboard.feature`:

```gherkin
Feature: The vessel lifted aboard

  Scenario: The lift's price is on the screen before the choice
    Given the preset silo-two, the casing, the lock and the vessel done fast
    When I look at the panel at the lift
    Then the fast lift reads one anchor point

  Scenario: The two that lift take the ore
    Given both windows at the lift, fast
    When both hold F until the lift is done
    Then both say the vessel is aboard and they hold 450 ore, on one anchor point
    And the silo holds 0 of 1000

  Scenario: Lifted safely, it lies on two anchor points
    Given every step done in the safe way
    When both lift
    Then both hold 500 ore, on two anchor points
```

`sentences/silo-example.feature`:

```gherkin
Feature: The silo of the example, from casing to vessel

  Scenario: The comrade runs the sensor
    Given the preset silo-example, the mechanic with the cutting torch and the comrade with the breaching tool
    When the comrade stands still and does not hold F
    Then the comrade's screen shows the sensor running

  Scenario: The casing, quiet
    Given the mechanic working quiet
    When the casing is broken
    Then it took 220 seconds and the valley buoy did not notice it

  Scenario: The lock, taken over
    Given the casing done
    When the comrade works the lock and freezes its countdown
    Then no alarm sounds

  Scenario: Someone on the sensor
    Given the lock done and the comrade watching the sensor
    When player 3 comes from the east
    Then the sensor shows player 3 four minutes away

  Scenario: Fast for the last two
    Given both windows at fast
    When the vessel is released and the two lift it
    Then a tenth of the ore is lost, and each holds 450 ore on one anchor point before player 3 is here
```
