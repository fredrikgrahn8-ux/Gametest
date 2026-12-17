# The border, pull request 5: the bot and the bot check, on trial — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A console bot logs in through the gateway with the client's own network code and walks across the border. A bot check in CI starts the small cluster with some tens of bots and freezes and replaces one cell server while they walk. It then prints three counts that must be zero, plus the number of hand-overs and cell moves. It runs on trial, outside `judges`. Drill rows 23 and 24 are planted as `drill/…` branches and are seen to turn it red.

**Architecture:**
- **The ownership history.** Every accepted write of a cell server's players is also appended to an ownership history in PostgreSQL. The write records the registry's current fencing number for that server, and a replacement is recorded as an empty claim.
  - Cell servers write when their set of players changes (join, leave, hand-over out, take-up), not only once a second.
  - In one turn, the report goes out before any hand-over, so the history's order is the order of ownership.
- **The counts are pure code in the rule library,** computed from that history and the bots' own record of when they were connected. They are tested without a network.
- **The bot is a console program** (`src/Gametest.Bot`). It uses the client's `Connection` file, linked, not copied, and a pure walk in the rule library.
- **The bot check is a console program** (`src/Gametest.BotCheck`). It reads the history, the bots' record and the number of cell moves, prints the verdict, and exits 1 when a count is not zero or a figure is under a floor the owner has written.
- **A script** (`tools/bot-check.sh`) runs the whole check on an unpacked cluster. CI's new job `botcheck` runs it on every pull request.

**Tech Stack:** .NET 10, LiteNetLib 2.1.5, MessagePack 4.1.1, NATS.Net 3.4.1, Npgsql 11.0.0, Docker Compose. No new component.

**Spec:** `docs/superpowers/specs/2026-12-17-the-border-design.md`, approved by the owner on 17 December 2026, with hand-over 7.1 and 8 (rows 23 and 24) and concept 16.14. The parts that apply:
- goals 9 and 10;
- "The bot check in CI";
- "The fencing number";
- "Calls the AI made", items 1 to 3;
- the owner's answers on drill row 23 and the bot check on trial;
- "Order of pull requests", item 5;
- "Left to the builder" (the bot check's time limits).

**Stacking:** branch `border/pr5` from `border/pr4` (#20). The pull request's base is `border/pr4`.

## Global Constraints

- **Hand-over 7.1:** "A bot is a player and nothing more. It logs in through the gateway with the client's own network code and the rule library, and sends what a client can send. It has no channel a player lacks."
- **The design's anti-goal:** "A bot check that checks itself. A bot that stands still makes every count zero, so the hand-over count has a floor, and the drill plants both faults (rows 23 and 24)."
- **The three counts (design, call 3), each must be zero:**
  - *a player twice* (owned by two servers at once);
  - *a player nowhere* (a connected player owned by no server for more than a second);
  - *a write accepted from the replaced server* (a fencing number older than the registry's).
- **On trial (the owner's answer):** the job `botcheck` is not in `judges`' `needs`. It reports and blocks nothing until the owner has put its floors in `thresholds/`. A later small pull request puts it under `judges`.
- **Drill row 23, adapted by the owner:** "a player copied by hand-over" stands in for "a carried thing copied". "A transfer that books one side only" waits for the first feature with a ledger. Row 24 is "the bots made to stand still".
- **`ci.yml` changes in this pull request:**
  - the new job `botcheck`;
  - the cluster artifact gains the bot and the bot check;
  - the coverage exclusion gains the three files that need a running cluster: `src/Gametest.Bot/Program.cs`, `src/Gametest.BotCheck/Program.cs` and `src/Gametest.BotCheck/HistoryReader.cs`.

  The owner's yes covers at most three fix pushes, and the owner is told of every push.
- **Strict build.** Warnings are errors, the analyzers are latest-recommended, and nothing is silenced.
- **Locked paths are never written by the AI.** `thresholds/` is the owner's: the bot check reads `thresholds/bot-check.json` if it exists, and never writes it.
- **The owner's cluster** (containers named `5e395c7…`) is never touched. Every live run uses its own compose project, on its own bridge network and ports.

## Decisions this plan makes (left to the builder by the design)

| What | Value |
|---|---|
| History table | `owned_history (seq bigserial PRIMARY KEY, server int, players int[], fence bigint, current_fence bigint, version bigint, written_at timestamptz)`. One row per accepted write, inside the write's transaction. A replacement adds a row for the replaced server with `players = '{}'`. Dropped and recreated at start, like the other tables. |
| When a cell server writes | When its set of owned players changes, in the same turn, plus the beat every 1 s as now. Within one turn the owned report is published before any hand-over, on the same NATS connection. A released (bridged) player is not owned. |
| Twice | Replay the history in `seq` order, keeping each server's latest claim. After each row, every player in two or more claims counts once. |
| Nowhere | For each bot's interval (from its `Welcome` to its leaving), the spans in `written_at` time during which no server's latest claim holds the player. Any span **longer than 1.0 s** counts the player once. The first 1.0 s after the `Welcome` is not checked. |
| A write from the replaced server | A history row whose `fence` is less than its `current_fence`. |
| Hand-overs | The number of times a bot's `TestInfo.CellServer` changes, summed over the bots. |
| Cell moves | The number of the service host's log lines that record a move or a drift by the cell manager, as Task 3 of pull request 3 wrote them. The script counts them with `grep -c` and passes the figure on. |
| The run | **30 bots** for **60 s**. **24** of them walk to and fro between x = −180 m and x = −20 m, on their own z between −100 m and +100 m, so the west server goes over its ceiling and cells move. **6** walk to and fro between x = −30 m and x = +30 m, across the border. Speed is 5 m/s, as the client's. 20 s after the bots start, `cellserver-1` is frozen with `docker pause` for 8 s and then unpaused. |
| Floors | `thresholds/bot-check.json`, written by the owner: `{ "handOversAtLeast": <n>, "cellMovesAtLeast": <n> }`. If the file is missing, the figures are printed with `no floors yet` and nothing is red for want of a floor. |
| Output (exact first words) | `bot check: twice 0, nowhere 0, stale writes 0`<br>`bot check: hand-overs <n>, cell moves <n>, bots <connected>/<started>`<br>then `bot check: green`, or `bot check: red: <reason>; <reason>` |
| Bot record | One JSON line per bot, written when the bot ends: `{"player":<id>,"welcomedAt":"<UTC ISO-8601>","leftAt":"<UTC ISO-8601>","handOvers":<n>}`. A bot that never got a `Welcome` writes `"player":0`, and it counts as not connected. |

## Review Focus

1. **The freeze must not make the counts non-zero by itself.**
   - The frozen server's players are still claimed by it until the replacement.
   - The replacement's empty claim and the survivor's take-up claim follow within about 1 s.
   - A run with no planted fault is green. (Task 1, `AReplacementThenATakeUpIsNotNowhere`; Task 3, the live run)
2. **A walking hand-over is not "twice".** The giver's claim without the player comes before the taker's claim with it. (Task 1, `AHandOverInOrderIsNotTwice`; Task 2, the ordering in the cell server)
3. **A bot that never connects is seen.** It is not silently left out of the counts: `bots <connected>/<started>`, and fewer than all is red. (Task 3, `ABotThatNeverConnectedIsRed`)
4. **A bot check that cannot reach PostgreSQL, or finds an empty history, is red,** not green with zeros. (Task 3, `AnEmptyHistoryIsRed`)
5. **A missing or malformed `thresholds/bot-check.json`:**
   - a missing file gives `no floors yet`;
   - a malformed file is red, naming the file.

   (Task 3, `FloorsFile*`)

---

### Task 1: The ownership history and the three counts

**Files:**
- Create: `src/Gametest.Rules/BotCheck/OwnershipCounts.cs`, with `HistoryRow`, `BotRecord`, `Counts` and `OwnershipCounts.Count`.
- Modify: `src/Gametest.Rules/IRegistryStore.cs`. Add `Task<IReadOnlyList<HistoryRow>> HistoryAsync(CancellationToken)`, and record replacements as empty claims.
- Modify: `src/Gametest.Rules/MemoryRegistryStore.cs`.
- Modify: `src/Gametest.ServiceHost/PostgresRegistryStore.cs`, for the `owned_history` table and the appends.
- Test: `tests/Gametest.Rules.Tests/BotCheck/OwnershipCountsTests.cs`.
- Test: `tests/Gametest.Rules.Tests/MemoryRegistryStoreTests.cs`.

**Interfaces:**
- Produces, in `Gametest.Rules.BotCheck`:

  ```csharp
  public sealed record HistoryRow(long Seq, int Server, IReadOnlyList<int> Players, long Fence, long CurrentFence, DateTimeOffset WrittenAt);
  public sealed record BotRecord(int Player, DateTimeOffset WelcomedAt, DateTimeOffset LeftAt, int HandOvers);
  public sealed record Counts(int Twice, int Nowhere, int StaleWrites);
  public static class OwnershipCounts
  {
      public static readonly TimeSpan NowhereLimit = TimeSpan.FromSeconds(1);
      public static Counts Count(IReadOnlyList<HistoryRow> history, IReadOnlyList<BotRecord> bots);
  }
  ```

  `IRegistryStore.HistoryAsync` returns the rows in `seq` order.

- [ ] **Step 1: Write the failing tests** in `OwnershipCountsTests`. Each builds the history by hand:
  - `AHandOverInOrderIsNotTwice`: server 1 claims {7}, then 1 claims {}, then 2 claims {7}. Expected: Twice 0.
  - `AHandOverOutOfOrderIsTwice`: 1 claims {7}, then 2 claims {7}, then 1 claims {}. Expected: Twice 1.
  - `APlayerOnTwoServersCountsOnceHoweverLong`: Twice 1.
  - `AReplacementThenATakeUpIsNotNowhere`:
    - 1 claims {7} at t;
    - the replacement row for 1 is {} at t + 3.0 s;
    - 2 claims {7} at t + 3.6 s;
    - the bot is connected all along.

    Expected: Nowhere 0.
  - `AGapLongerThanASecondIsNowhere`: the same with the take-up at t + 4.2 s. Expected: Nowhere 1.
  - `TheFirstSecondAfterTheWelcomeIsNotChecked`: Nowhere 0.
  - `APlayerAfterItsBotLeftIsNotChecked`: Nowhere 0.
  - `AStaleWriteIsCounted`: a row with Fence 3 and CurrentFence 5. Expected: StaleWrites 1.
- [ ] **Step 2: Write the failing tests** in `MemoryRegistryStoreTests`:
  - `EveryAcceptedWriteIsInTheHistoryInOrder`;
  - `ARefusedWriteIsNotInTheHistory`;
  - `AReplacementAddsAnEmptyClaim`.
- [ ] **Step 3: Run the tests and see them fail.**
  - Run: `dotnet test tests/Gametest.Rules.Tests -c Release --filter "FullyQualifiedName~OwnershipCounts|FullyQualifiedName~MemoryRegistryStore"`
  - Expected: a build failure.
- [ ] **Step 4: Implement.**
  - **`Count`:** the replay of the decisions table. Nowhere is computed over the `WrittenAt` timeline, and each player counts at most once per count.
  - **`PostgresRegistryStore`:** append in the same transaction as the write, with `current_fence` read under the same `FOR UPDATE`. The replacement's empty claim goes in the transaction that marks the server replaced. `HistoryAsync` reads `ORDER BY seq`.
- [ ] **Step 5: Run the strict build and the full suite.**
  - Run: `dotnet build -c Release -warnaserror && dotnet test -c Release`
  - Expected: 0 warnings, and every test passes.
- [ ] **Step 6: Commit.** "Every accepted write of a cell server's players is kept in order, and the three counts of the bot check are computed from it."

### Task 2: The cell server writes on change, and the bot

**Files:**
- Modify: `src/Gametest.CellServer/CellHost.cs`, for the write on change and the ordering in the decisions table.
- Create: `src/Gametest.Rules/BotCheck/BotWalk.cs`.
- Create: `src/Gametest.Bot/Gametest.Bot.csproj`. It references `Gametest.Rules` and LiteNetLib 2.1.5, and has `<Compile Include="..\..\client\Net\Connection.cs" Link="Net\Connection.cs" />`.
- Create: `src/Gametest.Bot/Program.cs` and `src/Gametest.Bot/BotRun.cs`.
- Modify: `Gametest.slnx`.
- Modify: `tools/publish-cluster.sh`, which also publishes the bot to `out/bot`.
- Test: `tests/Gametest.Rules.Tests/BotCheck/BotWalkTests.cs`.

**Interfaces:**
- Consumes: `BotRecord` (Task 1).
- Produces:

  ```csharp
  public enum WalkPattern { Crowd, Cross }
  public static class BotWalk
  {
      public const int SpeedCmPerSecond = 500;
      // The pattern for bot index i of count: indices 0..(count*4/5 - 1) crowd, the rest cross.
      public static WalkPattern PatternOf(int index, int count);
      // The state to send at elapsed time t for bot i, starting from its Welcome place.
      public static State At(WalkPattern pattern, int index, State start, TimeSpan elapsed);
  }
  ```

- The command line:

  ```
  dotnet Gametest.Bot.dll --address <ip> --count <n> --seconds <s> --report <path>
  ```

  - All bots of a run are in one process, each with its own `Connection`. One loop polls them all 20 times a second and sends each bot's `PlayerState` every 100 ms.
  - At the end each bot disconnects and its `BotRecord` line is written to `--report`.
  - Exit 0 when the run ends; a bot's failure to connect is recorded, not fatal.

- [ ] **Step 1: Write the failing tests** in `BotWalkTests`:
  - `FourFifthsCrowdAndTheRestCross`: for a count of 30, indices 0–23 crowd and 24–29 cross.
  - `ACrowdBotStaysBetweenMinus180AndMinus20Metres`: sample every 100 ms for 60 s.
  - `ACrossBotCrossesTheBorderBothWays`: x is under −2 000 cm and over +2 000 cm at least twice each in 60 s.
  - `NoStepIsFasterThan5MetresASecond`: no move of more than 50 cm in 100 ms. The first step from the `Welcome` place is included, so a bot walks to its band and does not jump to it.
  - `ABotsZStaysWithinPlusMinus100Metres`.
- [ ] **Step 2: Run the tests and see them fail.**
  - Run: `dotnet test tests/Gametest.Rules.Tests -c Release --filter "FullyQualifiedName~BotWalk"`
  - Expected: a build failure.
- [ ] **Step 3: Implement** `BotWalk`, the bot, and the cell server's write on change.
  - The cell server sends its owned report whenever the turn changed its set of owned players, published before the turn's hand-overs. The verdict still goes back through the inbox.
- [ ] **Step 4: Run the strict build and the full suite.** Expected: 0 warnings, and every test passes.
- [ ] **Step 5: Live run.** Use your own compose project, from a scratch copy, on its own bridge network.
  - Run 30 bots for 60 s.
  - In PostgreSQL, `owned_history` holds rows from both servers, more than 60 of them, and the bots' report has 30 lines with `player > 0`.
  - The service host logs at least one move.
  - Put counts and a few lines in the report, not whole logs. Take everything down.
- [ ] **Step 6: Commit.** "A bot walks through the gateway with the client's own connection, and a cell server writes its players the moment they change."

### Task 3: The bot check, the script and the CI job

**Files:**
- Create: `src/Gametest.Rules/BotCheck/Verdict.cs`, with `Floors`, `Figures`, `Verdict.Judge` and `Verdict.Lines`.
- Create: `src/Gametest.BotCheck/Gametest.BotCheck.csproj`. It references `Gametest.Rules` and Npgsql 11.0.0.
- Create: `src/Gametest.BotCheck/Program.cs` and `src/Gametest.BotCheck/HistoryReader.cs`, which reads `owned_history` with Npgsql.
- Modify: `Gametest.slnx` and `tools/publish-cluster.sh` (`out/botcheck`).
- Create: `tools/bot-check.sh <cluster-dir>`. It starts the cluster, waits until the smoke run's conditions hold, starts the bots, runs the freeze in the decisions table, waits for the bots, counts the moves in the service host's log, runs the bot check, prints the logs' last lines when red, and takes the cluster down.
- Modify: `.github/workflows/ci.yml`, with the job `botcheck` and the coverage exclusion. The controller makes these edits; see the step.
- Test: `tests/Gametest.Rules.Tests/BotCheck/VerdictTests.cs`.

**Interfaces:**
- Consumes: `Counts`, `OwnershipCounts.Count`, `BotRecord` and `HistoryRow` (Task 1).
- Produces:

  ```csharp
  public sealed record Floors(int HandOversAtLeast, int CellMovesAtLeast);
  public sealed record Figures(int HandOvers, int CellMoves, int BotsConnected, int BotsStarted, int HistoryRows);
  public static class Verdict
  {
      public static Floors? ParseFloors(string? json);   // null for a missing file; throws InvalidDataException naming the problem for a malformed one
      public static IReadOnlyList<string> Lines(Counts counts, Figures figures, Floors? floors);  // the exact lines of the decisions table
      public static bool IsGreen(Counts counts, Figures figures, Floors? floors);
  }
  ```

- The command line:

  ```
  dotnet Gametest.BotCheck.dll --registry <connection string> --bots <report path> --cell-moves <n> [--floors <path>]
  ```

  Exit 0 when green, 1 when red, and 2 when it could not read its inputs, with the reason. Not being able to read the inputs is also red.

- [ ] **Step 1: Write the failing tests** in `VerdictTests`:
  - `ZeroCountsAndNoFloorsIsGreenWithNoFloorsYet`;
  - `ATwiceIsRedAndSaysHowMany`: the red line contains `twice 2`;
  - `UnderAFloorIsRedAndNamesTheFloor`;
  - `ABotThatNeverConnectedIsRed`;
  - `AnEmptyHistoryIsRed`;
  - `FloorsFileMissingIsNull`;
  - `FloorsFileMalformedThrowsNamingTheProblem`;
  - `TheFirstTwoLinesAreExact`.
- [ ] **Step 2: Run the tests and see them fail,** then implement them, then run the strict build and the full suite. Expected: 0 warnings, and every test passes.
- [ ] **Step 3: Run `tools/bot-check.sh` locally three times** on your own published cluster, with the compose project name and network changed in a scratch copy. Never use the owner's containers.
  - Expected: `bot check: green` each time, with the figures printed.
  - Record the figures and the time each run took.
- [ ] **Step 4: Commit.** "The bot check prints three counts that must be zero and the hand-overs and cell moves, and a script runs it on a cluster with one cell server frozen and replaced."
- [ ] **Step 5 (the controller, with the owner's yes for `ci.yml`): the job `botcheck`.**
  - It `needs: [cluster]`, downloads `cluster-linux`, runs `tools/bot-check.sh out/cluster`, and has `timeout-minutes: 15`.
  - It is **not** added to `judges`' `needs`.
  - The header comment of `ci.yml` gains one line for it, "on trial, outside judges".
  - The coverage exclusion gains the three files of Global Constraints.

### Task 4: Drill rows 23 and 24 (the controller)

Each fault is one commit on top of `border/pr5`, on a branch of its own that is never merged. Each gets a **draft** pull request into `border/pr5`, titled `drill 23: …` or `drill 24: …`, so CI runs the bot check on it. The owner reads the red job and closes the pull request. The branch stays.

- [ ] **`drill/23-copied-by-handover`:** after a hand-over, the giving cell server keeps the player among its owned players. Expected: `botcheck` red with `twice` above 0.
- [ ] **`drill/23-fencing-unchecked`:** `Fencing.AcceptsWrite` returns true whatever the fencing number, so the registry and its store accept the woken server's writes. The store alone is not enough: the world module calls it only after `Registry.Report` has accepted (final review, 17 December 2026). Expected: `botcheck` red with `stale writes` above 0.
- [ ] **`drill/24-bots-stand-still`:** `BotWalk.At` returns the start place. A hand-over counts only when the cell server changes while the drawn border stays the same (a walk across it), so standing bots give `hand-overs 0` even when cells move under them (final review, 17 December 2026). Expected: `botcheck` red under the hand-over floor, once the owner has written the floors; until then it is green, with `hand-overs 0`.
  - Row 24 is seen red only after the floors exist. The pull request says so, and the owner looks again then.

### Task 5: The pull request (the controller)

- [ ] **Step 1: Push `border/pr5`** and open the pull request with base `border/pr4`.
- [ ] **Step 2: Write the description.**
  - **What the owner can check:**
    - the job `botcheck` and its lines;
    - the three drill pull requests;
    - which figures to write as floors in `thresholds/bot-check.json`, with the figures of the AI's three local runs and of CI's first run as material, not evidence.
  - **Whether GitHub's machines carry it:** CI's run time and result. If they do not, say so: the owner writes into section 10 that the bot check runs where the owner starts it (hand-over 7.1).
  - **The push count.**
- [ ] **Step 3: Wait for CI.** Report each check by name, `botcheck` included, and tell the owner of every push.
