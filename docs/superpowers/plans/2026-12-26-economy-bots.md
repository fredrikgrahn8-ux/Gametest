# The Economy Bots (step E8) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (the owner's standing choice)
> to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Two bots with a trade play the expedition through the real server, from order to pay, and a page of plain
figures says where the cells came from, where they went, what is left where, and whether the sum holds; when the daily
order exists, they play seven evenings in about an hour.

**Architecture:** A trade is a small state machine in `Gametest.Rules` that sees only what the server has told its own
window, and answers with a goal to walk to and messages a client can send. The bot program is glue around it, on the
client's own network code. The page is made after the evening from the raw ledger and the bots' diary, by a rule with
its own tests.

**Tech Stack:** C# / .NET 10, xUnit, LiteNetLib, MessagePack, PostgreSQL, Docker Compose, bash, PowerShell. No new
package.

**Spec:** [docs/steps.md](../../steps.md), step E8; [docs/game-concept.md](../../game-concept.md), 16.14 and 3.5;
[docs/ai-handover.md](../../ai-handover.md), 7.1. Part two also builds on the inventory's design,
`docs/superpowers/specs/2026-12-26-inventory-design.md` on the branch `side/inventory-plan`, its pull requests 2, 7 and 8.

## What E8 is now, and what it becomes

| | Part one: tasks 1 to 5 | Part two: task 6 |
|---|---|---|
| Can begin | now, on the evening's branch | when the inventory's pull requests 2 (a world that is kept) and 7 (an order and ore each day) are in |
| What is played | one evening, two bots, the untouched preset `expedition` | seven evenings, and the eighth morning opened and read |
| Takes | about 11 minutes | about 57 minutes |
| What it answers | does the whole way from order to pay hold, over the real network, servers and database? | does a week hold, and where do the cells gather? |

Part one does not pass E8. "A week in an hour" is part two, and the page of part one says at the top "One evening, not
yet a week".

**Before the daily order a week cannot be played.** A world has one order (`FoundryOrder.Id` 1) and one filling of the
silo in its whole life. Seven new worlds after each other would be seven first evenings, not a week: nothing saved,
nothing spent.

### How a week passes in an hour

**Nothing goes faster. Only the empty time is skipped.** Each evening is played in real time, at a person's pace. When
it is over the bots leave, and the world is started again on its next day through the same door the owner has
(`-NextDay` in the inventory's plan). An evening at a brisk habit is 6 to 10 minutes, so seven are an hour.

Turned down:
- *A faster clock in the server.* The turn, the wall clock, the fence, the step check and the order's five minutes are
  counted in different ways. The test would be of another server than the one people play on.
- *Booking straight into the ledger.* It tests the ledger, which has its tests, not the game.
- *Several worlds side by side.* They do not add up to one week, and 12 threads and 15 GB do not carry them.

Reckoned from the figures in the code (the walk 45 + 827 + 787 + 46 metres, 500 and 800 cm/s, the load, the silo's steps
with two hands). Evening 1 was played on 26 December 2026 by two bots through the real servers: **582 s measured, 605
reckoned**, from the welcome to the last pay, 592 with the servers' start and stop. The others are measured in task 6,
which corrects this table.

| Evening | The silo's way | Out | Home | Seconds | Ore |
|---|---|---|---|---|---|
| 1 | Safe | run | walk | 605 | 1000 |
| 2 | Fast | walk | walk | 485 | 900 |
| 3 | Safe | run | run | 538 | 1000 |
| 4 | Fast | run | run | 356 | 900 |
| 5 | Fast | run | walk | 423 | 900 |
| 6 | Fast | walk | walk | 485 | 900 |
| 7 | Fast | run | run | 356 | 900 |
| Sum | | | | 3248 = 54 min 8 s | |

Eight starts of 15 to 20 seconds come on top: 56 to 57 minutes. The quiet way (495 seconds at the silo alone) does not
fit a week in an hour; `--habit quiet` plays it when somebody asks.

### What is proof, and what is only a figure

| Right or wrong: turns the run red | A figure to read: never red |
|---|---|
| Cells: what came in = what was used up + what is left | who got how much |
| Each account's stored balance = the sum of its entries | how the pay was shared |
| Each booking balances | prices and what was sold |
| Ore: the same three | minutes per evening |
| No thing in two places or nowhere | how many times the buoys heard them |
| Every way cells took has a name on the page, and what came in or went out did so once, between the two that its reason belongs to | |
| No window showed more cells than the ledger has | |
| Every expedition begun came home paid, or it is a run with one bot alone | |

The first column has no number that can be tuned, so it needs no file in `thresholds/`. No run started by the AI or by
CI is evidence; the owner's own start from the target machine is. Minutes measured on the development machine are an
alarm, not a figure.

## Global Constraints

- The bots log in through the gateway with the client's `Connection`. They send only `PlayerState`, `TakeOrder`,
  `DeliverOre`, `SellOre`, `MoveLocker`, `PlaceThing` and `UseAbility`. No access to the ledger, NATS or a cell.
- A bot decides only from messages its own window has received. The two bots share no state; the part each has (taker or
  helper) is agreed before the evening, as between people.
- `LEDGER_TRIAL` is not set, the preset is not changed, and no server file is changed.
- A put-back by the server is a fault of the bot and is counted: the expected number is 0.
- Every begun expedition is on the page, with an ending in words. None is left out, none is tried again in silence.
- Logic goes in `src/Gametest.Rules`, with tests. `src/Gametest.Bot/Program.cs`, `src/Gametest.BotCheck/Program.cs` and
  `LedgerReader.cs` hold glue only; no new file in those two projects (they would count as uncovered).
- 1 cell = 1000 Wh. The page shows cells with three decimals, so that its rows add up exactly.
- The owner's page is in Swedish, as the play guide's pages are; the text for CI and the pull request is in English.
  Code, commits and documents are in English. Dates are written out in full.
- Locked paths are not edited: their exact text is in "For the owner's hand" below.
- Builds, tests and clusters on the development machine go through `/home/fredrik/.cache/gametest-work/heavy`. No cluster
  while the owner plays. At most 12 pushes for the pull request.
- Commits end with `Co-Authored-By: Claude Code <noreply@anthropic.com>`.

## Review Focus

1. **The other never comes to the lift, or leaves.** The one who waits gives up after 120 seconds, walks home and says
   why. (Task 2, `TheOneAtTheLiftGivesUpAndSaysWhy`)
2. **The ledger answers late or with `OneAtATime`.** The bot asks again; it neither sells twice nor stops.
   (Task 2, `ALateAnswerIsAskedForAgainAndPaidOnce`)
3. **The bot program or the cluster dies in the middle.** The page is still made, and the evening is on it as broken
   off. (Task 4, `AnEveningWithNoEndIsBrokenOff`; task 3, the script's test)
4. **Cells go a way the page has no words for,** as they will when a later pull request adds one. It has its own row with
   the ledger's own reason, and the run is red. (Task 4, `AWayWithoutANameIsShownAndIsRed`)
5. **The order is already another's, or the silo is empty, when they come.** It ends at once, with that reason, not after
   twenty minutes. (Task 2, `EachEndingHasItsReason`)

---

## Part one: one evening, before the daily order

### Task 1: A bot that sees its window and walks

**Files:**
- Create: `src/Gametest.Rules/BotCheck/Trades/BotWindow.cs`, `…/Trades/TradeBot.cs`, `…/Trades/ITrade.cs`
- Move: `tests/Gametest.Rules.Tests/Solids/FootWay.cs` to `src/Gametest.Rules/Solids/FootWay.cs`
- Test: `tests/Gametest.Rules.Tests/BotCheck/Trades/TradeWorld.cs`, `…/Trades/TradeBotTests.cs`

**Interfaces:**
- Consumes: `IMessage`, `PlayerState.Of(…)`, `SolidWorld.Of(true, true)`, `CarriedLoad.SpeedCmPerSecond`, `FootSpeeds`,
  `Cell`, `LedgerBook`, and the test's `OutpostWorld`.
- Produces:

```csharp
public static class FootWay            // public now; null instead of an exception when there is no way
{
    public static IReadOnlyList<State>? Between(State from, State to);
}

public sealed class BotWindow          // what one window has been told, nothing else
{
    public void Take(IMessage message, DateTimeOffset at);
    public Welcome? Welcome { get; }
    public BackpackNow? Bag { get; }
    public LockerNow? Locker { get; }
    public OutpostNow? Outpost { get; }
    public OrderNow? Order { get; }
    public JobNow? Job { get; }
    public IReadOnlyList<(Told What, DateTimeOffset At)> Told { get; }
    public int PutBacks { get; }
    public int Heard { get; }          // times a sensor in You.Sensors went from not noticing to noticing it
    public bool Down { get; }
    public State? At { get; }          // where the server last put or welcomed it
}

public enum Leg { Town, Out, Work, Home, Sell }

public interface ITrade
{
    string Name { get; }
    Leg Leg { get; }
    Ending? Ended { get; }             // task 2
    Deed Decide(BotWindow window, Feet feet, DateTimeOffset now);
}

public sealed record Deed(State? Goal, Pace Pace, bool Lamp, bool Works, WorkWay Way, IReadOnlyList<IMessage> Presses);
public sealed record Feet(State At, bool There, bool Stuck);

public sealed class TradeBot(BotWindow window, ITrade trade)
{
    public IReadOnlyList<IMessage> Step(DateTimeOffset now);   // the messages to send, PlayerState last
}
```

`TradeWorld` is the test's server: two `Cell`s and one `LedgerBook` under the preset `expedition`, simulated time in steps
of 100 ms, taking `IMessage` in and giving `IMessage` out, in the order `CellHost` does it. Members:
`TradeWorld(params ITrade[] trades)`, `Run(TimeSpan)`, `RunUntil(Func<bool>, TimeSpan limit)`, `Window(int player)`,
`Sent(int player)`, `Book`, `Silent(int player)` (the player's messages stop arriving), `LateLedger(TimeSpan)`.

- [ ] **Step 1: Move `FootWay` and run the tests that use it.** `heavy dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~ExpeditionTests|FullyQualifiedName~OutpostSolidsTests"`. Expected: PASS, with only namespaces and
  the null handled in them.
- [ ] **Step 2: Write the failing tests** in `TradeBotTests`, with a trade of the test's own, `ThereAndBack`, that walks
  board, silo stand (`Silo.XCm - 250`), board:

```csharp
[Theory] [InlineData(Pace.Walk)] [InlineData(Pace.Run)]
public void ItWalksToTheSiloAndBackAndIsNeverPutBack(Pace pace)
    // RunUntil the trade ended, limit 8 min
    // Assert.Equal(0, world.Window(1).PutBacks); Assert.Equal((1, 2, 1), servers passed)

[Fact] public void ALoadedBotWalksAtTheLoadsPace()
    // 500 ore in BackpackNow: metres per second over 20 s InRange(0.98, 1.0) * CarriedLoad.SpeedCmPerSecond(500, CarriedG)

[Fact] public void ALateTickDoesNotMakeAJump()
    // Step at t and at t + 2 s: the state moved at most 0.3 s of the pace

[Fact] public void OnThatGoesNowhereForElevenSecondsIsStuck()
    // PutBack to the same place each turn: Feet.Stuck false at 10.9 s, true at 11.1 s

[Fact] public void ItStartsFromWhereverItWasLastSeen()
    // Welcome at the silo stand, goal the board: it arrives

[Fact] public void AWindowKnowsOnlyWhatItWasTold()
    // a new BotWindow: every property null, 0, false or empty
```

- [ ] **Step 3: Run them.** `heavy dotnet test tests/Gametest.Rules.Tests --filter FullyQualifiedName~TradeBotTests`.
  Expected: FAIL, `TradeBot` is not defined.
- [ ] **Step 4: Implement the types above.** The time step is held to 300 ms. The limit for being stuck is
  `ComradeWalk.GivesUpMs` (11 000 ms without 0.5 m of headway). A put-back takes the server's place and lays a new way from
  there. The work's press count goes up when `Works` turns true, and again when the server asks for a new press.
- [ ] **Step 5: Run them again.** Expected: PASS.
- [ ] **Step 6: Commit** `A bot walks to the silo and back on what its own window was told`.

### Task 2: The silo trade, and every way it can end

**Files:**
- Create: `src/Gametest.Rules/BotCheck/Trades/SiloTrade.cs`, `…/Trades/Habit.cs`, `…/Trades/Ending.cs`
- Test: `tests/Gametest.Rules.Tests/BotCheck/Trades/SiloTradeTests.cs`

**Interfaces:**
- Consumes: task 1.
- Produces:

```csharp
public enum Part { Taker, Helper }
public sealed record Habit(WorkWay Way, Pace Out, Pace Home);
public static class Habits { public static IReadOnlyList<Habit> Week { get; } }        // the seven of the table above
public enum EndReason { Paid, NotLetIn, Lost, NoWay, NoTool, OrderIsAnothers, SiloIsEmpty, NoSecondHand, WorkStopped, Down, NobodyBuys, OutOfTime }
public sealed record Ending(EndReason Reason, Leg Leg, string Detail)                   // Detail: English, facts only
{ public bool CameHome { get; } }                                                       // Reason is Paid
public sealed class SiloTrade(Part part, Habit habit, bool alone = false) : ITrade
{
    public int OreLifted { get; } public int OreDelivered { get; } public int OreSold { get; }
}
```

What it does, leg by leg:

| Leg | Taker | Helper |
|---|---|---|
| Town | walks to the board from where it stands, `TakeOrder`; to the locker: breaching tool and pack | to the locker: cutting torch and pack |
| Out | stand west of the silo, the habit's pace | stand east of the silo |
| Work | casing first, then lock and vessel side by side, then the lift with both; answers a lock's countdown with `UseAbility` slot 1 | the same; answers a casing that binds |
| Home | to the board, the lamp lit | the same |
| Sell | `DeliverOre` until its own ore or the order is done, then the counter | waits until `Delivered` has stood still for 3 s, delivers the rest to the taker the card names, then `SellOre` until `BuyerIsOut` or no ore |

Alone it is the taker, with the breaching tool and the torch and no pack, since two things are the most one can carry: it
can then answer both disturbances (4 seconds to change tool, 10 to answer), and it walks home without a lamp.

A tool is put in the hand with `PlaceThing(…, Tool)` when it is needed. A refusal `OneAtATime` is asked again after 1 s.

Limits: let in 30 s; a tool in the hand 30 s; a second hand 120 s; a leg twice its expected time plus 30 s; an evening
20 minutes. After `NoSecondHand` or `WorkStopped` it walks home before it ends, with what it has.

- [ ] **Step 1: Write the failing tests:**

```csharp
[Fact] public void TwoBotsPlayTheEveningFromOrderToPay()                 // Habits.Week[0]
    // both Ended.Reason == Paid, within 12 simulated minutes
    // player:1 48_000 Wh; player:2 19_965; actor:buyer 35; order:1 0
    // ore: actor:foundry 600, actor:buyer 377, player:2 23
    // PutBacks 0 and 0; world.Book holds (OutpostWorld.Holds)

[Theory] [MemberData(nameof(EachHabitOfTheWeek))]
public void EveryHabitComesHome(int evening)
    // both Paid; ore lifted 1000 when Safe, 900 when Fast

[Fact] public void ADisturbanceIsAnsweredByTheOneWithTheTool()
    // Fast: at least one UseAbility sent by each; no step done over

[Fact] public void TheOneAtTheLiftGivesUpAndSaysWhy()                   // alone: true, nobody else in the world
    // Reason NoSecondHand, Leg Work, ore lifted 0, silo's ore 1000, last place the board; time at the lift InRange(120, 125) s

[Fact] public void ALateAnswerIsAskedForAgainAndPaidOnce()              // LateLedger 1.5 s
    // the same balances as in the first test

[Fact] public void OneThatLeavesInTheMiddleIsNotWaitedForForEver()      // Silent(2) when the lift begins
    // the taker ends with NoSecondHand or WorkStopped within 5 minutes

[Theory] public void EachEndingHasItsReason(EndReason reason)
    // one row per reason, each made by what the window is told:
    // NotLetIn: no Welcome for 30 s. NoWay: a goal inside a solid. NoTool: PlaceThing refused for 30 s.
    // OrderIsAnothers: OrderNow with another taker, neither bot's own number, at the board. SiloIsEmpty: SiloOre 0 at the board.
    // Down: You with the body down. NobodyBuys: BuyerIsOut at the first sale and nothing delivered. OutOfTime: 20 min.
    // Lost: told by TradeBot when the connection is lost (Lose()).

[Fact] public void ItSendsNothingAClientCouldNotSend()
    // the set of message types sent in the first test is a subset of the seven in Global Constraints
```

- [ ] **Step 2: Run them.** `heavy dotnet test tests/Gametest.Rules.Tests --filter FullyQualifiedName~SiloTradeTests`.
  Expected: FAIL, `SiloTrade` is not defined.
- [ ] **Step 3: Implement the types above.** Add `public void Lose()` to `TradeBot`; it ends the trade with `Lost`.
- [ ] **Step 4: Run them again.** Expected: PASS, the class in less than 60 seconds.
- [ ] **Step 5: Commit** `Two bots play the expedition from order to pay, and say why when they do not`.

### Task 3: The bot program and one evening through the real server

**Files:**
- Create: `src/Gametest.Rules/BotCheck/Trades/Diary.cs`, `TradeSeat.cs` (one bot's seat between connection, trade and diary),
  `TradeWire.cs` (the seven messages, and no other), `tools/economy-bots.sh`, `tools/economy-bots.test.sh`
- Modify: `src/Gametest.Rules/BotCheck/BotOptions.cs`, `src/Gametest.Bot/Program.cs`, `tools/publish-cluster.sh`
- Test: `tests/Gametest.Rules.Tests/BotCheck/Trades/DiaryTests.cs`, `tests/Gametest.Rules.Tests/BotCheck/BotOptionsTests.cs`

**Interfaces:**
- Consumes: tasks 1 and 2.
- Produces:

```csharp
// BotOptions gains: string? Trade = null, string? Diary = null, int Day = 1, string? Keys = null, string? HabitName = null
// --trade silo   --diary <path>   --day 1..28   --keys <path>   --habit safe|fast|quiet
public sealed record DiaryLine(int Day, int Bot, int Player, string Trade, Part Part, DateTimeOffset Began, DateTimeOffset? Ended,
    EndReason? End, Leg? Leg, string Detail, int OreLifted, int OreDelivered, int OreSold, long WhBefore, long WhAfter, int Heard, int PutBacks);
public static class Diary
{
    public static string Line(DiaryLine line);                              // one line of JSON
    public static IReadOnlyList<DiaryLine> Read(IEnumerable<string> lines); // the last line of a day and bot counts
}
```

- [ ] **Step 1: Write the failing tests:**

```csharp
[Fact] public void ALineIsReadBackAsItWasWritten()
[Fact] public void TheLastLineOfABotsDayCounts()          // a begin line, then an end line: one entry, with the end
[Fact] public void AHalfWrittenLastLineIsPassedOver()     // the program died while writing
[Theory] // BotOptions.Parse gives null:
    // "--trade silo --count 3", "--trade silo --walk town", "--trade silo --crates yes", "--trade silo --cheat 1",
    // "--trade smith", "--trade silo --day 0", "--diary x" without --trade
[Fact] public void ATradeIsRead()   // "--trade silo --count 2 --day 3 --diary d.jsonl" : Trade "silo", Day 3
```

- [ ] **Step 2: Run them**, see them FAIL, **implement** the types, see them PASS. The habit is `Habits.Week[(day - 1) % 7]`
  unless `--habit` is given.
- [ ] **Step 3: `Program.cs`.** With `--trade`, each bot is a `Connection`, a `BotWindow` and a `TradeBot`; the first is
  the taker on odd days and the helper on even. The loop polls each 10 ms and steps each 100 ms, as now. The begin line
  is written when the bot is let in and at the latest after 30 s, the end line when its trade has ended. `--seconds` is a
  ceiling, 1500 as a default with `--trade`. The program's exit code is 0 when it has written every end line, however they
  ended; the page judges, not the bot.
- [ ] **Step 4: Write `tools/economy-bots.test.sh`** in the manner of `tools/bot-check.test.sh`, with a stub `docker` and
  a stub bot. Its cases:
  - usage without a build folder: exit 2;
  - `LEDGER_TRIAL` is not in the environment `docker compose` gets, and `PRESET` is `expedition`;
  - a bot program that dies: the page is still made, and the exit code is not 0;
  - a gateway that never listens: exit 2, "the servers did not start", and `down -v` is run;
  - `--alone` gives `--count 1`;
  - it refuses to start when another cluster of the game runs.
- [ ] **Step 5: Write `tools/economy-bots.sh <published-dir> [--alone] [--days n] [--out dir]`.** Its own project
  `gametest-economy-$$`, started and awaited as in `bot-check.sh` (`cluster.test.sh` has the pattern for sourcing); the
  bots; then, before the page (task 4), it waits until the ledger has stood still for 3 seconds, at most 30; `down -v` in a
  trap for its own project only. Until task 4 it ends with the diary printed. `--days` over 1 says "a week needs the
  daily order" and exits 2 until task 6. `publish-cluster.sh` copies it into the build, and its test says so.
- [ ] **Step 6: Run** `bash tools/economy-bots.test.sh` and `bash tools/publish-cluster.test.sh`. Expected: `ok` for each.
- [ ] **Step 7: One real evening.** `heavy bash -c 'tools/publish-cluster.sh out/cluster && tools/economy-bots.sh out/cluster'`.
  Expected: two lines with `"end":"Paid"` and `"putBacks":0`. Write the measured seconds beside the reckoned 605 in this
  plan. An evening that fails here is a finding about the bot or the server: it is explained in the pull request, and no
  limit is raised for it.
- [ ] **Step 8: Commit** `Two bots with a trade play one evening through the gateway`.

### Task 4: The page of figures

**Files:**
- Create: `src/Gametest.Rules/BotCheck/Money/LedgerRows.cs`, `MoneyRound.cs`, `MoneyVerdict.cs`, `MoneyWords.cs`, `MoneyPage.cs`
- Modify: `src/Gametest.BotCheck/LedgerReader.cs`, `src/Gametest.BotCheck/Program.cs`, `tools/economy-bots.sh` and its test
- Test: `tests/Gametest.Rules.Tests/BotCheck/Money/MoneyRoundTests.cs`, `MoneyVerdictTests.cs`, `MoneyPageTests.cs`

**Interfaces:**
- Consumes: `LedgerEntryRow`, `LedgerTransferRow`, `LedgerBalanceRow`, `LedgerCounts.Count(…)`, `ThingCounts.Astray`, `DiaryLine`.
- Produces:

```csharp
public sealed record LedgerRows(IReadOnlyList<LedgerEntryRow> Entries, IReadOnlyList<LedgerTransferRow> Transfers,
    IReadOnlyList<LedgerBalanceRow> Balances, IReadOnlyDictionary<string, string> Reasons, IReadOnlyDictionary<string, DateTimeOffset> BookedAt);
public sealed record MoneyLine(string Account, string Way, long Amount);                 // Way: the reason in the ledger, or "" for a balance
public sealed record Missing(string Account, long Entries, long Stored);
public sealed record MoneyRound(IReadOnlyList<MoneyLine> CameIn, IReadOnlyList<MoneyLine> UsedUp, IReadOnlyList<MoneyLine> Left,
    IReadOnlyList<MoneyLine> Paid, long Off, IReadOnlyList<Missing> At, IReadOnlyList<string> Unbalanced, IReadOnlyList<MoneyLine> WithoutName)
{ public static MoneyRound Of(LedgerRows rows, string asset); }
public static class MoneyVerdict
{ public static IReadOnlyList<string> Reasons(MoneyRound cells, MoneyRound ore, int thingsAstray, IReadOnlyList<DiaryLine> diary, bool alone); }
public sealed record PageStamp(int PullRequest, string Commit, DateTimeOffset At, TimeSpan Took, int Evenings);
public static class MoneyPage
{
    public static string Html(MoneyRound cells, MoneyRound ore, IReadOnlyList<DiaryLine> diary, IReadOnlyList<string> reasons, PageStamp stamp); // Swedish
    public static string Text(/* the same */);                                                                                                // English
}
```

`CameIn` and `UsedUp` are from the entries on `source:*` and `sink:*`; `Left` is from the **stored** balances of every
other account. So the two sides come from two tables, and the sum is a test and not an identity.
`Off` = came in − used up − left.

- [ ] **Step 1: Write the failing tests:**

```csharp
[Fact] public void AnEveningAddsUp()        // the rows of TradeWorld's evening, task 2
    // CameIn 70_000 Wh: order 48_000, buyer 20_000, packs 2_000. Off 0. Left + UsedUp == 70_000. Unbalanced and WithoutName empty.
[Fact] public void AMissingCellIsFoundAndItsHolderNamed()     // player:1's stored balance less 1_000
    // Off 1_000; At == [("player:1", 48_000, 47_000)]; Reasons has "The sum does not hold: 1.000 cell is missing, at player 1."
[Fact] public void ACellTooManyIsFoundToo()                   // plus 1_000: "1.000 cell too many, at player 1."
[Fact] public void TwoFaultsThatHideEachOtherAreBothFound()   // player:1 less 1_000 and player:2 plus 1_000: Off 0, At has both, red
[Fact] public void ABookingWithOneSideIsRed()
[Fact] public void AWayWithoutANameIsShownAndIsRed()          // reason "gift": its own row "gift", and in Reasons
[Fact] public void PayIsReadFromTheLegsHoweverManyShareIt()   // an order paid 30_000 and 18_000: two rows in Paid
[Fact] public void OreIsCountedTheSameWay()                   // 1000 = 600 + 377 + 23
[Fact] public void AnEveningWithNoEndIsBrokenOff()            // a begin line only: "Evening 1: broken off", red
[Fact] public void OneThatDidNotComeHomeIsNotHidden()         // "0 of 1 expeditions came home", its reason, red
[Fact] public void AloneTheLiftNeedsTwoAndThatIsNotAFault()
    // alone: NoSecondHand gives no reason, nor does Paid; any other ending does
[Fact] public void NoExpeditionAtAllIsNotGreen()              // an empty diary: "No expedition was begun."
[Theory] [InlineData("sv")] [InlineData("en")] public void EveryWayAndEndingHasWords(string language)
    // each EndReason, each Leg, and the reason of every booking of cells or ore: the test calls each public booking method of
    // OutpostBookings, ThingBookings and BackpackBookings, and fails when reflection finds one that it does not call
[Fact] public void TheVerdictIsTheFirstLineAndTheRowsAddUpAsShown()  // the three-decimal rows, summed, equal the shown sum
[Fact] public void ThePageStandsAlone()                       // no script, no address to another host; text is escaped
```

- [ ] **Step 2: Run them.** `heavy dotnet test tests/Gametest.Rules.Tests --filter FullyQualifiedName~Money`. Expected: FAIL.
- [ ] **Step 3: Implement the types above.** The reasons in the ledger are plain texts in the code, not an enum, so
  `MoneyWords` has a table from reason to words in both languages; a new way without words fails in the test before it
  fails a run.
- [ ] **Step 4: Run them again.** Expected: PASS.
- [ ] **Step 5: `LedgerReader.RowsAsync()`** gives `LedgerRows` in one read-only snapshot (`REPEATABLE READ`), and
  `Program.cs` takes `--page <dir> --diary <path> [--alone]`. It writes `page.html`, `page.txt`, `missing.html` and
  `verdict.txt`, and exits with 0 when there are no reasons, 1 when there are, 2 when the ledger cannot be read.
  `missing.html` is the same page with 1.000 cell taken from the first player's balance **in a copy of the rows**, headed
  "Så här ser sidan ut när en cell saknas. Det här är ett prov."
- [ ] **Step 6: The proof on the real way.** `TAMPER=1 tools/economy-bots.sh …` takes 1000 Wh from one stored balance with
  `psql` in its own throwaway database, after the bots and before the page. The script's test: `TAMPER` is refused for
  any project not named `gametest-economy-*`.
- [ ] **Step 7: Run both.** `heavy tools/economy-bots.sh out/cluster` exits 0; with `TAMPER=1` it exits 1 with "1.000 cell is
  missing, at player 1.". Look at both pages in a browser at 1280 and 400 pixels' width.
- [ ] **Step 8: Commit** `A page of plain figures says where the cells went and whether the sum holds`.

The page of part one, in English for this plan (reckoned; the lamp's figure depends on the seconds home):

```text
THE SUM HOLDS.                                        One evening, not yet a week
Pull request 151 · 3 January 2027, 19:42 · took 10 min 48 s

WHERE THE CELLS CAME FROM                    WHERE THEY ARE NOW
The foundry set aside for the order 48.000   With the one who took the order   48.000
The buyer's purse                   20.000   With the other                    19.965
In the two's cell packs              2.000   In their cell packs                1.643
                                             In the buyer's purse               0.035
                                             Set aside for the order            0.000
                                             USED UP
                                             The lamps on the way home          0.357
Came in                             70.000   Left and used up                  70.000

WHAT THE CELLS PAID FOR
600 ore to the foundry   48.000   ·   377 ore to the buyer   19.965

THE ORE      1000 out of the silo = 600 foundry + 377 buyer + 23 in a backpack. Lost: 0.

THE EXPEDITIONS      1 of 1 came home
Evening 1: order taken, silo opened the safe way, home in 10 min 5 s. Heard by the buoys 2 times.
```

A line for one that failed: `Evening 4: did not come home. Stood at the lift, and no second hand came within 2 minutes.
1000 ore is still in the silo.`

### Task 5: The owner's command, the guide, and the texts for the locked files

**Files:**
- Create: `tools/economy.ps1`, `plays/<number>.json` (the pull request's number)
- Modify: `tools/remote-cluster.sh`, `tools/cluster.sh`, their two test scripts, `docs/steps.md` (E8's row, the column *Where it stands*:
  "built, not yet played: #<number>, one evening; the week is left, after E10 and E14")

**Interfaces:**
- Consumes: `economy-bots.sh` out of the published build.
- Produces: on the target machine `economy <pull request> [-Alone] [-Days n]`; on the development machine the line
  `economy <pull request> [alone] [days]` through the same key as `play`.

- [ ] **Step 1: Write the failing cases** in `tools/remote-cluster.test.sh`: `economy 151`, `economy 151 alone` and
  `economy 151 7` start `economy-bots.sh` from the build of 151; `economy`, `economy 151 29`, `economy 151; ls` and
  `economy 151 alone extra` give `refused`; while a cluster runs it says `busy`; the page comes between the lines
  `page-begin` and `page-end` in base64, also when the run is red; a closed connection stops the run and takes down its
  own project only.
- [ ] **Step 2: Implement.** The pattern is `^economy ([0-9]{1,6})( alone)?( ([1-9]|1[0-9]|2[0-8]))?$`, beside the one that
  exists. `cluster.sh` gets `FETCH_ONLY=1`, which downloads the build, prints its folder and starts nothing. The lock is the
  same as the play's, so the two never run together.
- [ ] **Step 3: Run** `bash tools/remote-cluster.test.sh && bash tools/cluster.test.sh`. Expected: `ok` for each, and every
  case that was there before still passes.
- [ ] **Step 4: `tools/economy.ps1`.** The same server and key as `play.ps1`. It prints the lines as they come, saves the
  two pages in `$HOME\gametest-economy\<pull request>-<date>`, opens `page.html` and prints the verdict. When no page came,
  it says so and why, and opens nothing. Tried under PowerShell on Linux against a stub `ssh`; that does not prove Windows,
  and the guide says so.
- [ ] **Step 5: `plays/<number>.json`** with the four sentences below that belong to part one, as "read, not played", and
  the pull request's section made by `Gametest.PlayGuide`.
- [ ] **Step 6: Commit** `The owner starts the economy bots from the target machine and reads the page there`.

The two scripts in `~/.local/bin` on the development machine are replaced only after the owner's yes (question 3).

---

## Part two: the week, after the inventory's pull requests 2 and 7

### Task 6: Seven evenings in one world

Not begun before both are merged. Its first step is to read what they became; names in *italics* here are theirs, from
their design, and are not built on 26 December 2026.

**Files:**
- Modify: `tools/economy-bots.sh` and its test, `src/Gametest.Bot/Program.cs`, `SiloTrade.cs`, `Diary.cs`, `MoneyRound.cs`, `MoneyWords.cs`, `MoneyPage.cs`
- Create: `src/Gametest.Rules/BotCheck/Money/MoneyWeek.cs`
- Test: `tests/Gametest.Rules.Tests/BotCheck/Trades/WeekTests.cs`, `…/Money/MoneyWeekTests.cs`

**Interfaces:**
- Consumes: tasks 1 to 5; *the kept world*, *`-NextDay`*, *the order's number and the silo's filling by date*, `Connection(IPAddress, byte[] personKey)`.
- Produces: `MoneyWeek.Of(LedgerRows rows, IReadOnlyList<DiaryLine> diary) : IReadOnlyList<MoneyDay>` and
  `MoneyDay(int Day, long CameIn, long UsedUp, long First, long Second, long Foundry, long Buyer, int Ore, EndReason? End)`.

- [ ] **Step 1: Read the two pull requests as merged** and correct this task's names in the plan, in a commit of its own.
- [ ] **Step 2: Write the failing tests:**

```csharp
[Fact] public void SevenEveningsInOneWorldAllComeHome()
    // TradeWorld kept over seven days: 14 end lines Paid; Off 0 for cells and ore after every day, not only the last
    // ore out of the silo over the week == 1000*2 + 900*5 == 6500 in the ledger, not only in the cells
[Fact] public void TheyTakeTheOrderInTurns()                    // taker: player 1 on days 1, 3, 5, 7; player 2 on 2, 4, 6
[Fact] public void AReturningBotIsTheSamePlayer()               // the same key: the same player number and Wh as the evening before
[Fact] public void ADayWithoutAnOrderIsARowAndIsRed()           // "Evening 3: there was no order on the board."
[Fact] public void ABrokenEveningDoesNotStopTheWeek()           // day 4 ends in NoSecondHand: days 5 to 7 are played, "6 of 7 came home"
[Fact] public void TheShipsLandingIsInTheWeek()                 // the eighth morning opened: the ship's cells are in CameIn
[Fact] public void TheDaysAddUpToTheWeek()                      // sums of MoneyDay == MoneyRound
```

- [ ] **Step 3: Run them, implement, run them again.** The keys are 32 bytes per bot, made at the first evening and
  kept in the file `--keys` for the run. The bot learns what the inventory changed for it: a lift that leaves ore behind is
  lifted again, and `PlaceThing` falls away if tools come out by themselves.
- [ ] **Step 4: `economy-bots.sh --days n`** (1 to 28) starts the world, plays, stops the servers and keeps the volume,
  starts it with *the next day*, and so on; one more start after the last evening, read and not played. Its test: the
  volume lives between the evenings and is gone at the end. A world that does not start in the morning gives a page of the
  days so far, red.
- [ ] **Step 5: A real week.** `heavy tools/economy-bots.sh out/cluster --days 7`. Expected: at most 65 minutes, 7 of 7
  home, exit 0. Write the measured times into the table above.
- [ ] **Step 6: The page's table of days,** one row an evening: cells in, used up, with each of the two, with the foundry,
  with the buyer, ore, and how it ended. Beneath it one sentence that names where most cells lie after the week.
- [ ] **Step 7: Commit** `Two bots play a week of evenings in an hour, and the page follows the cells day by day`.

After it, each small: buying a tool or a suit when the inventory's pull request 8 is in (a leg `Shop` before `Town`); 28
evenings in a night (reckoned 3 h 45 min).

**How it grows.** A new trade is a new `ITrade` and a name for `--trade`. Pay shared in a group needs nothing: the page
reads who got what from the ledger's legs. When one alone can earn (drones, companions), the run `-Alone` comes home, and
the page shows it without a change.

---

## For the owner's hand (locked paths)

Nothing here is edited by the AI. The pull request can be played without it; it is what makes the run repeat itself.

**1. `.github/workflows/ci.yml`,** a job after `botcheck`. It runs beside the others, and CI as a whole takes about 15
minutes already, so it is not reckoned to become longer. A good evening takes 10 minutes. The limit is for one that goes wrong: the
script stops the bots after 1600 seconds and then makes its page, which must not be cut off.

```yaml
  economy:
    name: economy
    needs: [cluster]
    runs-on: ubuntu-latest
    timeout-minutes: 35
    steps:
      - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1
        with:
          persist-credentials: false
      - uses: actions/setup-dotnet@0f4a354dd5547a28c70b7853dbd95d5b67886e73 # v6.1.0
        with:
          global-json-file: global.json
      - uses: actions/download-artifact@9000827ccba6bdab643e8b6fd33ac0654aef8333 # v8.0.2
        with:
          name: cluster-linux
          path: out/cluster
      - name: Two bots play one evening, and the ledger's sum is read
        run: tools/economy-bots.sh out/cluster --out out/economy
      - name: The page of figures
        if: always()
        run: if [ -f out/economy/page.txt ]; then { echo '```'; cat out/economy/page.txt; echo '```'; } >> "$GITHUB_STEP_SUMMARY"; fi
      - uses: actions/upload-artifact@cf430e030ddbb5b0abf93d22962f4752f3646cd9 # v7.0.2
        if: always()
        with:
          name: economy-page
          path: out/economy
```

In the job `judges`, `needs` becomes
`[build, sonarqube, client, bot, cluster, smoke, botcheck, economy, frames, frames-compare, ground-same, sheets, sheets-compare]`.

**2. `.github/workflows/weekly.yml`** (part two): the same job with the name `economy-week`, `timeout-minutes: 90`, the
run line `tools/economy-bots.sh out/cluster --days 7 --out out/economy`, and the cluster built in the job as `full-form`
does it.

**3. `sentences/economy-bots.feature`:**

```gherkin
Feature: The economy bots

  Scenario: Two bots play an evening, and the sum holds
    Given nobody playing
    When I write economy and the pull request's number, and wait about eleven minutes
    Then a page opens that says "Summan stämmer", and what came in is as much as what is left and used up

  Scenario: The page tells when a cell is missing
    Given the page of the trial beside it
    When I read its first lines
    Then it says "Summan stämmer inte", that 1.000 cell is missing, and at whom

  Scenario: I see where the cells went
    Given the page of the evening
    When I read it for a minute
    Then I can say who got the most, what was used up, and what is left in the buyer's purse

  Scenario: One alone does not come home paid, and it is said
    Given nobody playing
    When I write economy, the number and -Alone
    Then it says that 0 of 1 came home paid and that the lift takes two, and the sum holds
```

With part two:

```gherkin
  Scenario: A week in an hour
    Given nobody playing
    When I write economy, the number and -Days 7, and come back after an hour
    Then the page has seven evenings, each with how it ended, and says where most cells lie after the week
```

**4. `docs/ai-handover.md`, section 1** (if the owner wants it on the list, since it is a tool that judges): in the row "The
bot (16.14)", the first column becomes `The bot and its page of the money (16.14)`.

## Found on the way

`ThingBookings.TakeOre` and `LoseOre` book under the keys `take-ore-1000000-<player>` and `lose-ore-1000000-<step>`,
with no day and no lift in them. The ledger takes a key once in a world's life. On a second day the same player's lift
would be answered as a duplicate: the ore is in the backpack and not in the ledger. It does no harm now, with one
filling. The inventory's pull request 7 must put the day in both keys, and in the order's number and the silo's saved
steps; a second lift for what did not fit (its pull request 1) meets the same key earlier. `SevenEveningsInOneWorldAllComeHome`
in task 6 catches it, but it should be put right there and not found here.

## Self-review

- **Coverage.** Bots with a trade: 1 and 2. Through the real server: 3. The sum holds, and where the cells went: 4. The
  owner reads it: 5. A week in an hour: 6. 16.14's "a machine that is not the development machine": the CI job, by the
  owner's hand. "Weeks of play in hours": the note after task 6.
- **Not covered, on purpose.** A server killed in the middle is the bot check's own drill. Bots that shoot belong to F.
- **Types.** `Ending`, `Leg`, `Part`, `Habit`, `DiaryLine`, `LedgerRows` and `MoneyRound` have one definition each and are
  used under the same names.
- **Measured.** Nothing was built or run for this plan. Every time, and the lamp's figure on the page, is reckoned from the
  code on 26 December 2026.
