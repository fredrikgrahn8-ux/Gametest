# Batch 24: the saving service and measurement 6 (C7) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A cell server that falls costs its players a few seconds and nothing else (16.9). The saving service, a
module of the service host over PostgreSQL, keeps every player's last saved state; each cell server saves every five
seconds and when it takes a player over a border. When a cell server is killed, the server that takes its cells loads
the last save and takes its players up from it: their place to judge from, their helmet, their condition, what they
carry. The economy service keeps its tables when it restarts, which mends the proposal "the economy service restarts
and the crates are not placed again". The bot check kills a cell server in every run and prints measurement 6: how
many seconds its players lost, and that nothing they carried was lost; it is red above the owner's floor once the
owner writes it.

**Architecture:**
- **What exists today, and what this batch adds to it.** `src/Gametest.Services.Saving` is a skeleton: a
  `SavingModule` that answers `hello` and nothing else. A cell server that goes silent is replaced by the world module
  (`Registry.ReplaceSilent`, after 3 s without a report): its cells go to the live server with the fewest cells, and
  the gateway routes its players there and sends each a `taken` (`Cell.Expect`). The taker takes each player up from
  its next state. Today it knows of the fallen server's players only what its shadows showed (`Cell.DropShadowsOf`
  makes them bridges, "the only state the saving gave"), and shadows exist only within 100 m of the border; a player
  further in is taken up from its own claim, with a simple helmet, fresh, and with nothing carried until the ledger's
  next things answer (batch 23, Rulings 7–8). This batch puts a real save behind that comment.
- **The save** is one row per player in PostgreSQL (`saved_players`): the player's `HandOver` as bytes (state, the
  client's last turn, place number, helmet, suit, body, last shot, and a copy of the carried ids), the leaf it stood in,
  the server that saved it, that server's fencing number, and the server turn of the save. A newer turn overwrites an
  older one, never the reverse. The cell server sends `SaveRequest` to `service.saving.save` every 50 turns and, for one
  player, in the turn it adopts it from a neighbour.
- **The load:** a cell server that is given a fallen server's cells (a `Move` to itself in a `PartitionChanged`) asks
  `service.saving.load` for that server's rows, and holds the take-up of its expected players for at most one second
  until the answer comes. A player with a save is taken up by judging its first state as a step from the saved state
  over the time since the save, at most 20 s (`StepCheck`'s new overload); it keeps the saved place number, helmet,
  condition and last shot, and carries the saved things at once. The ledger stays the owner: its next things answer
  corrects the copy, and the member is told its backpack with that answer.
- **The economy keeps its tables:** `PostgresLedgerStore` makes its tables only when they are missing, instead of
  dropping them; a new world is a new database (`tools/cluster.sh` takes the cluster down with its volumes first, as the
  bot check already does).
- **The bot check** keeps its freeze of cellserver-1 (20 s, for 8 s; batch 25 and the standing fault
  `drill/23-fencing-unchecked` need the frozen server to wake) and adds a **kill** of cellserver-2 at 34 s, once
  cellserver-1 is back. Each bot logs its falls (gaps of more than 1 s in its world states): when, how long, on which
  server, what it carried before and what it was told after. The bot check turns the falls of the kill into
  measurement 6's line.

**Tech Stack:** .NET 10, MessagePack, NATS.Client.Services, Npgsql (as the ledger), PostgreSQL 17 (the cluster's
existing container), Docker Compose, xUnit, Stryker.NET. No new package and no new database product.

**Spec:** the roadmap `docs/superpowers/specs/2026-12-20-batches-21-37-roadmap.md` (on `main`), section "Batch 24: the
saving service (C7, measurement 6)", and its "What the owner is asked" answers 2 (first figures in one labelled
table), 4 (measurement 6 is a line; the owner adds the floor; the AI writes the line) and 5 (no locked path), approved
by the owner on 20 December 2026, with the owner's decision of the same day that measurement 6's limit is at most 5 s
lost. Also `docs/steps.md` C7 ("a server is killed while I carry a crate; I lose a few seconds and nothing else
(measurement 6)"), concept 16.9 (state and condition saved every few seconds by the saving service alone; a fallen
server is replaced and the entities loaded from the last save; the players lose a few seconds, nothing of value),
16.10 course 3 (a cell server falls: a new owner with a new fencing number loads the last saved state), 18.2
measurement 6 (from fall to playable), `docs/next-roadmap-proposals.md` row "If the economy service restarts, its
tables are made again and the crates are not placed again" (#78, #79), and `docs/ai-handover.md` section 1 (the
persistence writer is on the list of what is ours; storage is PostgreSQL, taken finished).

## Global Constraints

- **Branches.** Three stacked pull requests, as the roadmap plans: PR 24.1 = Tasks 1–4 on `batch24/pr1-saving`
  (on `batch23/pr1-burn`); PR 24.2 = Tasks 5–8 on `batch24/pr2-replace` (on PR 24.1); PR 24.3 = Tasks 9–11 on
  `batch24/pr3-measure6` (on PR 24.2). The code keeps that split: 24.1 writes saves and reads none (the bot check can
  count them); 24.2 is the first that reads them, and the first the owner can play; 24.3 is the bots and the verdict
  only, and touches no server.
- **How "killed" differs from today's "frozen".** *Frozen* (`docker compose pause`): the process stops for 8 s and
  wakes with its memory; it is replaced after 3 s of silence, learns at its next report that it was replaced, exits 1,
  and Compose starts it again, empty. *Killed* (`docker compose kill -s KILL`, SIGKILL): the process is gone at once
  and never sends anything again; it is replaced the same way (3 s of silence), and is started again, empty, 8 s later
  by the script (the AI's stand-in for "Compose restarts those that have fallen", 16.10). To keep that start the
  script's, it sets the container's restart policy to `no` with `docker update` before the kill and back to
  `on-failure` after the start, so Docker never brings it back by itself in between.
- **The AI's first figures, one table** (labelled as the AI's first of 20 December 2026 in code, in the PR bodies and in
  the report; the owner changes them by playing):

  | Figure | Value |
  |---|---|
  | The save interval | every 50 turns (5 s), on the turns `t` with `t % 50 == 25` (`Cell.SaveEveryTurns` 50, `Cell.SaveAtTurn` 25), half way between the lumps of batch 23 (`t % 50 == 0`) |
  | On hand-over | the taker saves the adopted player in the turn it adopts it; the giver saves nothing for it |
  | A save is sent only while | the world module has answered one of the server's reports within the last 2 s (`CellHost.SaveFreshFor`, 2 s): a woken server saves nothing before it learns it was replaced |
  | What a save holds, per player | its `HandOver`: id, state, the client's last turn, place number, helmet, suit, body, the server turn of its last shot, and a copy of the carried ids; `ChargesWh` and `DrawnWh` empty (no charge and no draw is saved) |
  | Beside it, per row | the leaf the player stood in (level, x, z; level −1 for the default area), the saving server, its fencing number, the server turn of the save |
  | What lies on the ground | nothing in the save: the ledger holds where every thing lies (Ruling 2) |
  | Newer wins | a row is written when the request's turn is at least the row's turn; else it is kept, and counted as kept |
  | The load wait | a cell server given a fallen server's cells holds the take-up of its expected players for at most 10 turns (`Cell.SaveWaitTurns`, 1 s) for the load answer |
  | A loaded save lasts | 100 turns (`Cell.SavedLifetimeTurns`, 10 s) after it is loaded; a player not taken up by then is taken up as today |
  | The take-up step | from the saved state, credited with min(client turns since the saved last turn, server turns since the save × 15 / 10 + 15, 300) client turns; at most 300 client turns (`StepCheck.LongestTakeUpClientTurns`, 20 s) |
  | The bot check's kill | cellserver-2, with SIGKILL, at 34 s into the bots' run, or as soon after as cellserver-1 has registered again after its freeze, and not after 38 s; started again 8 s after the kill |
  | Measurement 6's window | a fall belongs to the kill when it began on the killed server, from 1 s before the kill to 1 s after it (`MeasurementSix.Window`, 1 s) |
  | What was carried after | the bot's carried list 3 s after its fall ended (`FallLog.SettleAfter`, 3 s), and whether a `BackpackNow` came in those 3 s |

  Worked: a kill at 34 s is seen as silence after 2 to 4 s (the last report is at most 1 s old, the check runs once a
  second); the taker loads the save in a few milliseconds and takes each player up from its next state (15 a second),
  and its first world state comes in the next turn. The freezes of batches 8 to 23 gave falls of 2.96 to 3.13 s, so
  measurement 6 is expected at about 3.0 to 3.5 s, under the owner's 5 s. A bot walking 500 cm/s that fell 4 s after a
  save stands up to 4 000 cm from it when it is taken up; the 300-turn allowance at 1 000 cm/s covers 20 000 cm.
- **Measurement 6, exactly.** For each bot on the killed server (its last `TestInfo` before the fall named that
  server): its seconds lost are the time between the last world state it received before the kill and the first after
  it (a gap of more than 1 s that began within `MeasurementSix.Window` of the kill). The line gives the count of such
  bots, the median (nearest rank) and the longest, each rounded **up** to a tenth of a second. Carried before: the bot's
  carried list at its last world state before the gap; carried after: its list 3 s after the gap ended. A thing is lost
  when it was carried before and not after. A bot that carried something before and got no `BackpackNow` in those 3 s
  was not told. A step put back is not counted as seconds lost (Ruling 13).
- **The new floor key** in `thresholds/bot-check.json`: `secondsLostAtMost`, optional, a whole number of at least 1.
  Absent: no floor. Present: red when the longest seconds lost, in whole milliseconds, is above `secondsLostAtMost ×
  1000`. The owner adds it (the file is locked); the exact line is in Ruling 14.
- **The wire stays at version 14** (`Protocol.Version`): no client message changes. New internal messages only (they
  never reach a client): `SavedPlayer`, `SaveRequest`, `SaveReply`, `LoadRequest`, `LoadReply` (Task 1). `HandOver`
  is not changed.
- **New subjects:** `Subjects.SavingSave` = `service.saving.save`, `Subjects.SavingLoad` = `service.saving.load`,
  served by the saving module as NATS.Client.Services endpoints `save` and `load` beside `hello`.
- **The table** (created if missing, never dropped):
  `CREATE TABLE IF NOT EXISTS saved_players (player int PRIMARY KEY, server int NOT NULL, fence bigint NOT NULL, turn
  bigint NOT NULL, cell_level int NOT NULL, cell_x int NOT NULL, cell_z int NOT NULL, state bytea NOT NULL, saved_at
  timestamptz NOT NULL)` and `CREATE INDEX IF NOT EXISTS saved_players_server ON saved_players (server)`.
- **The new log lines** (exact):
  - service host / `module-saving`: `saving: in memory`, or `saving: in PostgreSQL, <n> players kept`;
  - service host / `module-economy`: `ledger: in PostgreSQL, <n> transfers kept` (was `ledger: in PostgreSQL`);
  - cell server, every 10 s once a save was answered: `saving: sent <s> saves, <a> answered; <p> players saved, <k>
    kept as older`;
  - cell server, on a `Move` to itself: `asks for the save of cell server <from>`; on the answer: `loads the save of
    cell server <from>: <n> players, the newest <t> s old` (t in tenths, rounded up);
  - cell server, a take-up from a save: `took up <id> from the save` (other take-ups keep `took up <id>`).
- **The bot check's new lines:** PR 24.1, right after the burned line: `bot check: saved: <p> of <b> players, by <k>
  cell servers`. PR 24.2, script lines: `bot check: killing cellserver-2`, `bot check: cell server 2 is silent; its
  cells go to cell server <n> (fencing number <f>)`, `bot check: <loads line of the taker>`, `bot check: starting
  cellserver-2 again`. PR 24.3, after the saved line: `bot check: measurement 6: cell server 2 killed; <n> bots on it
  lost median <m> s, longest <l> s[ (at most <F> s)]; carried <cb> things before, <ca> after, <x> lost`.
- **Unchanged:** the two-close frames (no client file changes in this batch); every committed preset; batch 21's load
  table; batch 22's cells line and batch 23's burned line; the freeze of cellserver-1 at 20 s for 8 s; the floors
  handOversAtLeast 15, cellMovesAtLeast 1 and ledgerTransfersAtLeast 200; the registry, which the world module still
  empties at its start; the honest put-backs at most 2.
- **Every build and test:** TDD; no `==` on floats in tests; no `System.Random`; no underscores in test names; strict
  build `dotnet build Gametest.slnx -warnaserror -p:TreatWarningsAsErrors=true -p:EnableNETAnalyzers=true
  -p:AnalysisLevel=latest-recommended -p:EnforceCodeStyleInBuild=true` with 0 warnings; coverage ≥ 80 %; Stryker
  ≥ 80 % on the changed `Gametest.Logic` files (only `StepCheck.cs`, in PR 24.2; a temporary config with `mutate`
  limited to it and a test filter; never committed).
- **No locked path** is touched: not `.github/`, `.claude/`, `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`,
  `sentences/`, `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`, `bank/`,
  `Directory.Build.*`, `.editorconfig`, `*.globalconfig`. `cluster/compose*.yml` and `tools/*.sh` are not locked.
  Never `git add -A`; every commit names its paths.

## Review Focus

1. **The ledger stays the only owner of things and charge:** the save's carried list is a copy that the next things
   answer overrides, and no charge is saved or loaded (Tasks 3, 6).
2. **Newer wins, and a woken server writes nothing:** a save never overwrites a row with a later turn, and a server
   whose reports went unanswered for 2 s sends no save (Tasks 1, 3).
3. **The take-up from a save is judged:** a step from the saved state over the time since, at most 300 client turns; a
   downed player stays downed at its saved state; a shadow bridge, being newer, wins for the state (Tasks 5, 6).
4. **Measurement 6 counts only the kill:** only falls on the killed server within 1 s of the kill, and "nothing lost"
   compares each bot's carried list before with what its new server told it after (Tasks 9, 10).
5. **What did not change stays:** the freeze and its standing fault, the floors, batch 22–23's lines, the two-close
   frames, the wire version 14 (Tasks 4, 8, 11).

## Rulings (the AI's, recorded for the owner's morning report)

1. **The save is one row per player, and holds the leaf it stood in; a load asks for one fallen server's rows.** The
   roadmap says "each cell's last saved state"; a cell's save is the rows whose leaf is that cell. Today a fallen
   server's cells all go to one taker, so loading by server is loading its cells. *If wrong* (a fallen server's cells
   split among several takers, 16.9): the load asks by leaf, a `WHERE` on the columns already there.
2. **What lies on the ground is the ledger's, and the save copies none of it.** 16.9: the ledger owns the things;
   every cell server already learns where every thing lies from the ledger's things answer (batch 20), and a fresh or
   replacing cell shows no thing before that answer. A second copy would be a second truth. Traces (batch 17) are not
   saved either: they are signature, not value, and a failover still breaks a trail, as the proposals file's row for
   #73 says. *If wrong:* one more list in `SaveRequest` and one more table.
3. **The save holds a copy of the carried ids, and no charge.** The copy lets the taker judge the first step with the
   right load and light a lamp at once; the ledger's next things answer (within 2 s) corrects it, and the member is
   told its backpack only with that answer (Ruling 11), so a wrong copy is never shown. A charge is the ledger's (16.9),
   and the draw not yet booked is undone on a fall (batch 23, Ruling 8). *If wrong:* the saved `HandOver` already has
   room for `ChargesWh`.
4. **A save every five seconds and on every adoption, only while the world module answers.** Five seconds is "every
   few seconds" (16.9); with the 20 s allowance of Ruling 8 its age costs a player nothing. The 2 s rule keeps a frozen
   server that wakes from writing its stale players over the taker's. *If wrong:* one figure each.
5. **Newer wins by the server turn; the fencing number is stored, not checked.** All servers share one turn clock
   (`TurnClock`), so the turn orders saves across servers. Refusing a save from an older fencing number is batch 25
   (C8: "the saving, the ledger and the gateway refuse an old one"). Until then a server that hangs for less than 2 s
   and wakes after being replaced could save once; the kill and the 8 s freeze cannot. *If wrong:* batch 25 adds the
   check here as in the ledger.
6. **Rows are never deleted while a world runs; a new world is a new database.** A player that leaves keeps its row;
   it is never loaded for anyone (only expected players are taken up) and expires unused. `tools/cluster.sh` now takes
   its cluster down with its volumes before it starts (`docker compose down -v`), as `tools/bot-check.sh` does
   at its end, however it ends (its `finish` runs `down -v`), so every start of a cluster begins empty. What a logged-out player's save means waits for concept 3.4
   (logging out). *If wrong:* a `Gone` list in `SaveRequest`.
7. **A killed server is replaced by the neighbour, as a frozen one is; the bot check keeps the freeze and adds a
   kill.** 16.9 allows "a new one or the neighbours", and `Registry.ReplaceSilent` already gives a silent server's
   cells to the live server with the fewest. The killed server is started again, empty, by the script after 8 s. The
   freeze stays because the standing fault `drill/23-fencing-unchecked` is caught only by a frozen server that wakes
   ("stale writes"), and batch 25 builds on it. The kill is of cellserver-2 at 34 s: after the freeze it holds the
   most players, and cellserver-1, started again by then, is the live server with the fewest cells, so it is the
   taker. *If wrong* (course 3 read as "a new process in its place"): a server started again within 3 s already
   re-registers with its own cells (`Registry.Register` keeps them and the gateway's `taken` follows), and loads its
   own save by the same code; only the script's timing changes.
8. **A take-up from a save is judged as a step over the time since the save, at most 20 s.** The existing step check
   credits at most 50 client turns (3.3 s), and a fall takes about 3 s on top of a save up to 5 s old: honest players
   would be put back, and the bot check would go red on "honest bots put back". `StepCheck.Check` gains an overload
   with the longest credit, used only for this take-up, and the credit is also bounded by the server's own clock since
   the save, so a client claiming more turns gains nothing. A cheater can thus move during a fall only as far as a
   runner could have. *If wrong:* one figure (300 client turns).
9. **The taker waits at most one second for the load.** The load is one indexed `SELECT`; a second is far above it and
   is a third of the fall. A saving service that does not answer leaves the take-up as it is today. *If wrong:* one
   figure; it adds at most 1 s to measurement 6.
10. **A shadow bridge wins over a save for the state; the save adds what the bridge lacks.** The neighbour's last shadow
    of a player is at most a turn older than the fall, the save up to five seconds; a bridge has no carried list and no
    client turn, so those come from the save. *If wrong:* the save's state would be judged from instead, with the 20 s
    allowance; nothing else changes.
11. **A taken-up member is told its backpack with the first things answer after its take-up, changed or not.** Today
    a member is told only when its carried list changes, so a player taken up empty-handed whose ledger list is also
    empty is never told, and a player whose save copy matches the ledger is never told either; the bots could then not
    tell "kept" from "not told". *If wrong:* one `BackpackNow` per take-up, nothing more.
12. **The economy keeps its tables across a restart, and says how many transfers it kept.** `PostgresLedgerStore`
    makes its tables if they are missing and no longer drops them; with Ruling 6 a new world still starts empty. This
    mends the proposal of #78 and #79: a restarted economy finds its crates where they were. `FORM=full
    RESTART_ECONOMY=1 tools/bot-check.sh` restarts `module-economy` at 12 s and is red if it says it kept 0 transfers.
    The registry is still emptied when the world module starts (16.9 wants that restart lossless too; not in this
    batch). *If wrong:* a PostgreSQL kept from an older build with an older schema would fail at the first booking;
    `down -v` is what guards against it.
13. **Seconds lost are the seconds without world states.** That is what a player waits before playing again (18.2: "from
    fall to playable"). A step put back would also cost seconds, but with Ruling 8 no honest player is put back, and
    the bot check is already red when more than 2 honest steps are. *If wrong* (the owner counts the walk lost too):
    the bots' put-backs within the fall's settle window added to the line.
14. **The floor `secondsLostAtMost` is whole seconds, red above it, and the line rounds up to a tenth.** Rounding up
    never shows less than was lost, so a line that reads "5.0" is never red and one above 5 000 ms never reads "5.0".
    The owner's line for `thresholds/bot-check.json`, after `"ledgerTransfersAtLeast": 200` (which then takes a comma):

    ```json
      "secondsLostAtMost": 5
    ```

    so that the whole file reads:

    ```json
    {
      "handOversAtLeast": 15,
      "cellMovesAtLeast": 1,
      "ledgerTransfersAtLeast": 200,
      "secondsLostAtMost": 5
    }
    ```

    The bot check reads the key from PR 24.3 on; before that, the file with the key is still read (unknown keys are
    ignored today). *If wrong:* the name is one string in `Verdict.ParseFloors`.
15. **"Nothing carried is lost" is the bot's own view, 3 s after it plays again.** The bot check's existing ledger lines
    (things in two places, nowhere, astray) already judge the ledger; measurement 6 judges what the player is shown:
    every thing carried before the fall is in the backpack its new server sends. A bot that carried nothing need not be
    told. *If wrong:* a ledger-side comparison at the kill's time needs a booking history per player, which the bot
    check reads already.
16. **No coverage exclusion is asked for up front.** `PostgresSaveStore.cs` and `src/Gametest.BotCheck/SaveReader.cs`
    have no unit test (PostgreSQL), as `PostgresLedgerStore.cs` and `LedgerReader.cs` before them, and are kept thin. If
    Sonar's new-code coverage of PR 24.1 is under 80 %, the AI stops at that pull request and asks the owner for a yes
    to add the two files to the coverage exclusions in `ci.yml` (locked). *If wrong:* a stop of one pull request.
17. **The bot check counts the saved players (PR 24.1), red when fewer than the bots welcomed.** Every bot is a member
    for 60 s, so every bot is saved at least eleven times; rows are never deleted (Ruling 6). It is the owner's
    read-off for a pull request that has nothing to play. *If wrong:* one line.

---

## PR 24.1: the saving service keeps each player's last state (`batch24/pr1-saving`)

### Task 1: the save's messages and the save book (pure)

**Files:**
- Create: `src/Gametest.Rules/Protocol/Saving.cs` (the five messages), `src/Gametest.Rules/Saving/SaveBook.cs`,
  `src/Gametest.Rules/Saving/ISaveStore.cs` (`ISaveStore`, `ISavingModule`, `SavedRow`, `SaveCounts`),
  `src/Gametest.Rules/Saving/MemorySaveStore.cs`
- Modify: `src/Gametest.Rules/Protocol/Subjects.cs` (`SavingSave`, `SavingLoad`)
- Test: create `tests/Gametest.Rules.Tests/Saving/SaveBookTests.cs`, `tests/Gametest.Rules.Tests/Protocol/SavingCodecTests.cs`

**Interfaces:**
- Produces (namespace `Gametest.Rules.Protocol`, all `[MessagePackObject]`, `IInternalMessage`):
  - `sealed record SavedPlayer([property: Key(0)] HandOver Player, [property: Key(1)] int CellLevel, [property: Key(2)]
    int CellX, [property: Key(3)] int CellZ, [property: Key(4)] uint Turn = 0, [property: Key(5)] long Fence = 0)` —
    `Turn` and `Fence` are filled in a load answer only. `IsValid()`: `Player` valid and `CellLevel` from −1 to
    `CellKey.DeepestLevel`.
  - `sealed record SaveRequest([property: Key(0)] int Server, [property: Key(1)] long Fence, [property: Key(2)] uint
    Turn, [property: Key(3)] SavedPlayer[] Players)` — `IsValid()`: `Server` ≥ 1, `Fence` ≥ 0, `Players` not null,
    each valid, no player id twice.
  - `sealed record SaveReply([property: Key(0)] uint Turn, [property: Key(1)] int Saved, [property: Key(2)] int Kept)`
    — valid when both counts are ≥ 0.
  - `sealed record LoadRequest([property: Key(0)] int Server)` — valid when `Server` ≥ 1.
  - `sealed record LoadReply([property: Key(0)] int Server, [property: Key(1)] SavedPlayer[] Players)` — valid when
    `Players` is not null and each is valid.
- `Subjects.SavingSave = "service.saving.save"`, `Subjects.SavingLoad = "service.saving.load"`.
- Produces (namespace `Gametest.Rules.Saving`):
  - `sealed record SavedRow(int PlayerId, int Server, long Fence, uint Turn, int CellLevel, int CellX, int CellZ,
    byte[] State)` — `State` is `Codec.EncodeInternal` of the player's `HandOver`; the store never reads it.
  - `readonly record struct SaveCounts(int Saved, int Kept)`.
  - `interface ISaveStore { Task<SaveCounts> SaveAsync(IReadOnlyList<SavedRow> rows, CancellationToken
    cancellationToken); Task<IReadOnlyList<SavedRow>> LoadAsync(int server, CancellationToken cancellationToken); }`
  - `interface ISavingModule { Task<byte[]?> AnswerSavingAsync(string subject, byte[] payload, CancellationToken
    cancellationToken); }`
  - `sealed class SaveBook`: `SaveCounts Save(IReadOnlyList<SavedRow> rows)` (a row is written when there is none for
    its player or the stored one's `Turn` is at most the new one's, else kept; null throws);
    `IReadOnlyList<SavedRow> Load(int server)` (the rows whose `Server` is `server`, by player id); `int Count`.
  - `sealed class MemorySaveStore : ISaveStore` — a `SaveBook` behind a lock, as `MemoryLedgerStore`.

- [ ] **Step 1: Write the failing tests.**
  - `SaveBookTests` (rows built by a helper `Row(player, server, turn)` with `State` = `[1, 2, 3]`):
    - `AFirstSaveIsWritten`: `Save([Row(7, 1, 1025)])` is (1, 0); `Load(1)` has one row, player 7, turn 1025, state
      `[1, 2, 3]`; `Load(2)` is empty; `Count` 1.
    - `ANewerTurnOverwritesAndTheSameTurnToo`: after turn 1025 by server 1, `Save([Row(7, 2, 1075)])` is (1, 0), `Load(1)`
      is empty and `Load(2)` has player 7 at 1075; `Save([Row(7, 2, 1075)])` again is (1, 0).
    - `AnOlderTurnIsKept`: after 1075 by server 2, `Save([Row(7, 1, 1050)])` is (0, 1) and the row is still server 2,
      turn 1075.
    - `ASaveOfManyCountsEach`: rows 7 (newer), 8 (new), 9 (older than stored) give (2, 1).
    - `LoadIsInPlayerOrder`: players 9, 3, 7 saved by server 1 load as 3, 7, 9.
    - `SaveOfNullThrows` (`ArgumentNullException`).
  - `SavingCodecTests`:
    - a `SaveRequest(1, 7, 1025, [SavedPlayer(handOver, 0, -1, 0)])` with a `HandOver` carrying `Carried` [3, 18] round
      trips and its player `Equals` the original; a `LoadReply` with `Turn` 1025 and `Fence` 7 round trips;
    - `IsValid`: `SaveRequest` with `Server` 0 is not; with two players of id 7 is not; with a player of `CellLevel` −2
      or 4 is not; with `Players` null is not; `LoadRequest(0)` is not; `SaveReply(1025, -1, 0)` is not;
    - `Subjects.SavingSave` is `service.saving.save` and `Subjects.SavingLoad` is `service.saving.load`;
    - `Protocol.Version` is still 14.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~SaveBook|FullyQualifiedName~SavingCodec"` — fails to compile on the new names.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Rules tests and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The save's messages, and a save book in which the newer turn wins".

### Task 2: the saving module answers save and load, over PostgreSQL

**Files:**
- Modify: `src/Gametest.Services.Saving/SavingModule.cs` (takes an `ISaveStore`; implements `ISavingModule`),
  `src/Gametest.Services.Saving/Gametest.Services.Saving.csproj` (`Npgsql` 11.0.0, as the economy's),
  `src/Gametest.ServiceHost/ServiceModules.cs` (`Create(ILedgerStore, ISaveStore)`, `OpenSavesAsync`),
  `src/Gametest.ServiceHost/ServiceEndpoints.cs` (endpoints `save` and `load` for an `ISavingModule`),
  `src/Gametest.ServiceHost/Program.cs` (the data source is built for the saving too, and the saving module is given its
  store), `cluster/compose.full.yml` (`module-saving` gets `REGISTRY` and `depends_on` postgres healthy, as
  `module-economy`)
- Create: `src/Gametest.Services.Saving/PostgresSaveStore.cs`
- Test: create `tests/Gametest.Rules.Tests/Services/SavingModuleTests.cs`; modify `ServiceModulesTests.cs`

**Interfaces:**
- Produces: `sealed class SavingModule(ISaveStore saves) : ServiceModule("saving", "The only one that writes state and
  condition to storage"), ISavingModule` — the responsibility text unchanged. `AnswerSavingAsync`:
  - on `Subjects.SavingSave`: a valid `SaveRequest` becomes one `SavedRow` per player (server, fence and turn from the
    request; `State` = `Codec.EncodeInternal(player.Player)`), `SaveAsync`, and the reply `SaveReply(request.Turn,
    saved, kept)`; an invalid or unreadable one gets null.
  - on `Subjects.SavingLoad`: a valid `LoadRequest` gets `LoadReply(server, players)`, each row's state decoded to a
    `HandOver` with its leaf, `Turn` and `Fence`; a row whose state does not decode, or decodes invalid, is left out.
  - any other subject: null.
- `ServiceModules.Create(ILedgerStore ledger, ISaveStore saves)`; `ServiceModules.All` = `Create(new MemoryLedgerStore(),
  new MemorySaveStore())`; `static Task<ISaveStore> OpenSavesAsync(NpgsqlDataSource? dataSource, TextWriter log,
  CancellationToken cancellationToken)` — in memory when null, else `PostgresSaveStore.ConnectAsync`; logs the line of
  the Global Constraints.
- `PostgresSaveStore : ISaveStore`: `static Task<PostgresSaveStore> ConnectAsync(NpgsqlDataSource, TextWriter,
  CancellationToken)` (the table and index of the Global Constraints, created if missing; tries once a second for 30 s
  saying `waiting for PostgreSQL` once, as the ledger); `int KeptAtStart` (the row count at start); `SaveAsync` in one
  transaction, one `INSERT … ON CONFLICT (player) DO UPDATE SET server = EXCLUDED.server, fence = EXCLUDED.fence,
  turn = EXCLUDED.turn, cell_level = EXCLUDED.cell_level, cell_x = EXCLUDED.cell_x, cell_z = EXCLUDED.cell_z, state =
  EXCLUDED.state, saved_at = now() WHERE saved_players.turn <= EXCLUDED.turn` per row (1 row affected = saved, 0 =
  kept); `LoadAsync` = `SELECT player, server, fence, turn, cell_level, cell_x, cell_z, state FROM saved_players WHERE
  server = $1 ORDER BY player`.
- `ServiceEndpoints`: the ledger's endpoint helper becomes `AddEndpointAsync(service, Func<string, byte[],
  CancellationToken, Task<byte[]?>> answer, name, subject, cancellation)`; an `ISavingModule` gets `save` and `load`.
- `Program.cs`: the data source is built when the world, the economy or the saving is selected and `REGISTRY` is set;
  when the saving is selected, its module is replaced by `ServiceModules.Create(ledger, saves)`'s, as the economy's is
  today (a `NpgsqlException` stops the host with `the service host stops: PostgreSQL did not answer: …`).

- [ ] **Step 1: Write the failing tests** (`SavingModuleTests`, over a `MemorySaveStore`):
  - `ASaveIsAnsweredWithItsCounts`: a `SaveRequest(1, 7, 1025, [player 7, player 8])` answers `SaveReply(1025, 2, 0)`.
  - `ALoadGivesBackWhatWasSaved`: then `LoadRequest(1)` answers `LoadReply(1, …)` with players 7 and 8, each `Player`
    equal to what was saved (`Carried` [3] for 7), `Turn` 1025, `Fence` 7, the leaf as saved.
  - `AnOlderSaveIsKept`: `SaveRequest(2, 9, 1000, [player 7])` after that answers `SaveReply(1000, 0, 1)`; `LoadRequest(2)`
    is empty.
  - `ABrokenRequestGetsNoAnswer`: bytes `[0xC1]`, a `SaveRequest` with server 0, and a `LoadRequest(0)` each answer null;
    an unknown subject answers null.
  - `AStoredStateThatDoesNotReadIsLeftOut`: a `MemorySaveStore` given a row with state `[0xC1]` directly loads as an
    empty `LoadReply`.
  - `HelloIsStillAnswered`: `Answer(HelloRequest)` is `HelloReply("saving", "The only one that writes state and
    condition to storage")`.
  - `ServiceModulesTests`: the existing two tests unchanged and passing; `ServiceModules.All`'s saving module is an
    `ISavingModule`.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.** `PostgresSaveStore` has no unit test (Ruling 16); the controller's bot check proves it.
- [ ] **Step 4: Run all three test projects and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The saving service keeps each player's last saved state in PostgreSQL".

### Task 3: the cell server saves every five seconds and when it adopts a player

**Files:**
- Modify: `src/Gametest.Rules/Cell.cs` (`SaveEveryTurns`, `SaveAtTurn`, `SavesAt`, `Saves`, `SaveOf`),
  `src/Gametest.Rules/Partition.cs` (`LeafOf`), `src/Gametest.CellServer/CellHost.cs` (`CellInbox`: `SavedSubject`,
  `TryReadSaveReply`; `SaveAsync`; the log line)
- Create: `src/Gametest.Rules/Saving/Saves.cs`
- Test: create `tests/Gametest.Rules.Tests/CellSaveTests.cs`, `tests/Gametest.Rules.Tests/Saving/SavesTests.cs`; modify
  `PartitionTests.cs`

**Interfaces:**
- `Cell`: `const uint SaveEveryTurns = 50`; `const uint SaveAtTurn = 25`; `static bool SavesAt(uint turn) => turn %
  SaveEveryTurns == SaveAtTurn`; `IReadOnlyList<HandOver> Saves()` — every member, in id order, as `Release` would
  hand it over but **changing nothing** (`ChargesWh` and `DrawnWh` empty; no charge released, no bridge made);
  `HandOver? SaveOf(int playerId)` — the same for one member, null for a non-member.
- `Partition`: `CellKey? LeafOf(int xCm, int zCm)` — the leaf at the point, null in the default area (the private
  `LeafAt` made public under this name).
- `static class Saves` (namespace `Gametest.Rules.Saving`): `static SavedPlayer Of(HandOver player, Partition
  partition)` — the leaf of the player's state, or level −1, x 0, z 0; `static SaveRequest Request(int server, long
  fence, uint turn, IEnumerable<HandOver> players, Partition partition)`.
- `CellHost`: `static readonly TimeSpan SaveFreshFor = TimeSpan.FromSeconds(2)`. In `TurnAsync`, after `AskThingsAsync`,
  `SaveAsync(turn)`: when `Cell.SavesAt(turn)`, or players were adopted this turn, and `DateTimeOffset.UtcNow −
  verdictAt ≤ SaveFreshFor`, it publishes `Saves.Request(server, fence, turn, players, partition)` (all members on a
  save turn; else only the adopted ones) to `Subjects.SavingSave` with `replyTo: inbox.SavedSubject`; a `NatsException`
  is ignored (the next save comes). The adopted players of a turn are collected in `Adopt` and cleared in `SaveAsync`.
  Replies are read with the ledger's (`TryReadSaveReply`), counted, and logged every 10 s as in the Global Constraints.
  `CellInbox` gains a core subscription on a new inbox for the save replies, disposed with the others.

- [ ] **Step 1: Write the failing tests.**
  - `CellSaveTests` (a cell with crate 3 and pack 18 at 30 Wh laid, as `CellChargeTests` lays them; member 1 joined at
    place number 2 with a good helmet, member 2 joined; member 1 picked up 3 and 18, settled):
    - `SavesFallHalfWayBetweenTheLumps`: `SavesAt(25)`, `SavesAt(75)`, `SavesAt(1025)` true; `SavesAt(0)`, `SavesAt(50)`,
      `SavesAt(24)` false.
    - `ASaveHoldsTheWholePlayer`: `Saves()` lists players 1 and 2 in that order; player 1's has its state, last turn,
      `Place` 2, the helmet's byte, suit 100, body 0, `ShotTurn` 0, `Carried` [3, 18], `ChargesWh` [] and `DrawnWh` [];
      it is valid.
    - `ASaveChangesNothing`: with 3 Wh drawn by the lamp, after `Saves()` `ChargeOf(18)` and the next `Lumps` are as
      without it (3 Wh lumped); player 1 is still a member; `Release(1)` afterwards still gives `DrawnWh` [3].
    - `ADownedPlayerIsSavedDowned`: a member downed by hits (as `CellShotTests` downs one) saves with its body byte.
    - `SaveOfANonMemberIsNull`.
  - `SavesTests`: on a `Partition.SplitAtX(0, 1, 2)` a player at (−15 000, 0) is saved with its leaf's level, x and z
    (those of `LeafOf(−15 000, 0)`); on `Partition.SingleServer()` with level −1, x 0, z 0; `Request(1, 7, 1025, [p1, p2],
    partition)` is valid and holds both, in order.
  - `PartitionTests`: `LeafOf` of a point in a leaf is that leaf; on a single-server partition it is null.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement** `Cell`, `Partition`, `Saves`, then wire `CellHost`.
- [ ] **Step 4: Run all three test projects and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "A cell server saves its players every five seconds, and a player it adopts at once".

### Task 4: the bot check counts the saved players

**Files:**
- Create: `src/Gametest.BotCheck/SaveReader.cs`, `src/Gametest.Rules/BotCheck/SavedCounts.cs`
- Modify: `src/Gametest.Rules/BotCheck/Verdict.cs` (`Lines` and `IsGreen` gain `SavedCounts? saved = null`),
  `src/Gametest.BotCheck/Program.cs`
- Test: `tests/Gametest.Rules.Tests/BotCheck/VerdictTests.cs`

**Interfaces:**
- `sealed record SavedCounts(int Players, int Servers)` (namespace `Gametest.Rules.BotCheck`).
- `SaveReader.ReadAsync(string connection, CancellationToken)` → `SavedCounts` from `SELECT COUNT(*),
  COUNT(DISTINCT server) FROM saved_players`.
- `Verdict.Lines(Counts, Figures, Floors?, LedgerCounts, SavedCounts? saved = null)`: with `saved`, the line `bot check:
  saved: {Players} of {BotsConnected} players, by {Servers} cell servers` right after the burned line; `Reasons` adds
  `saved {Players} of {BotsConnected} players` when `Players < BotsConnected`. Without `saved`, nothing changes.
- `Program.cs` reads the saves after the ledger (a failure is `bot check: red: could not read the saves in PostgreSQL:
  …`, exit 2, as the other readers) and passes them on.

- [ ] **Step 1: Write the failing tests** (`VerdictTests`): with `SavedCounts(30, 2)` and 30 bots connected the line
  reads exactly `bot check: saved: 30 of 30 players, by 2 cell servers` and comes right after the burned line, and the
  verdict is as without it; `SavedCounts(28, 2)` is red with `saved 28 of 30 players`; `SavedCounts(31, 3)` is not red;
  every older test (no `saved`) keeps its lines and verdict.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all three test projects and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The bot check counts the players the saving service holds".

**The controller then, not an implementer** (on the AI's own isolated network, as before):
- runs the bot check, small form. Expected green, and:
  - the service host logs `saving: in PostgreSQL, 0 players kept` and `ledger: in PostgreSQL`;
  - each cell server logs `saving: sent <s> saves, <s> answered; <p> players saved, <k> kept as older` (s ≥ 1);
  - `bot check: saved: 30 of 30 players, by <k> cell servers` with k 1 or 2;
  - batch 22–23's lines as before: `bot check: things: crates 19, …`, `bot check: cells: things charged 3, …`,
    `bot check: burned: … holds`; the ledger `holds`; transfers ≥ 200, hand-overs ≥ 15, cell moves ≥ 1; `bot check:
    green`;
- runs the full form: the same lines with k from 1 to 3; `module-saving` logs `saving: in PostgreSQL, 0 players kept`
  and `every service answered: saving`;
- draws the two-close frames: expected byte-identical;
- checks Sonar's new-code coverage; under 80 %, it stops here and asks the owner (Ruling 16);
- opens PR 24.1 with the body below.

**The PR body opens with "What the owner plays, and answers":**

Nothing to play: the saves are written, and nothing reads them until PR 24.2. What the owner can start and read off:

1. *Given* this pull request's code, *when* I start the bot check (`tools/bot-check.sh`) and it ends,
   *then* it says `bot check: saved: 30 of 30 players, by <k> cell servers`, every older line reads as before, and the
   last line is `bot check: green`: every bot's state was saved while it played.
2. *Given* the same, *when* I start the full form (`FORM=full tools/bot-check.sh`),
   *then* the same line reads `30 of 30`, and the last line is `bot check: green`.

Reply form, pasted as a comment:

```
1. holds / does not hold: …
2. holds / does not hold: …
The figures feel: … (a save every 5 s)
```

Below the sentences: the bot check's lines, the table of the AI's first figures labelled as the AI's first, the
Rulings, and "No locked path; nothing to approve."

---

## PR 24.2: a killed cell server is replaced from the last save (`batch24/pr2-replace`)

### Task 5: a step may cover the seconds since a save (pure)

**Files:**
- Modify: `src/Gametest.Logic/Ground/StepCheck.cs`
- Test: `tests/Gametest.Logic.Tests/StepCheckTests.cs`

**Interfaces:**
- `const uint StepCheck.LongestTakeUpClientTurns = 300` (20 s at 15 client turns a second; the AI's first figure of
  20 December 2026, in its summary).
- `static StepVerdict StepCheck.Check(Ground ground, int fromXCm, int fromZCm, int toXCm, int toZCm, uint
  elapsedClientTurns, int clientTurnsPerSecond, int topSpeedCmPerSecond, IReadOnlyList<Obstacle> obstacles, uint
  maxClientTurns)` — as the existing `Check`, with `MaxStepClientTurns` replaced by `maxClientTurns` in both the
  longest-step guard (`LimitCmPerSecond × maxClientTurns`) and the credit (`min(elapsedClientTurns, maxClientTurns)`);
  `maxClientTurns` below 1 or above `LongestTakeUpClientTurns` throws `ArgumentOutOfRangeException`. The existing
  9-argument `Check` calls it with `MaxStepClientTurns`, so every caller today is unchanged.

- [ ] **Step 1: Write the failing tests** (on the flat ground `StepCheckTests` already uses; 15 client turns a second,
  top speed 800, so the limit is 1 000 cm/s):
  - `ATakeUpStepMayCoverTheSecondsSinceTheSave`: from (0, 0) to (4 500, 0) over 135 client turns with `maxClientTurns`
    300 is `Taken`; the same with the 9-argument `Check` is `TooFast`.
  - `ATakeUpStepIsCreditedWithAtMostItsLongest`: to (21 000, 0) over 400 turns with 300 is `TooFast`; to (19 500, 0) over
    400 turns with 300 is `Taken`.
  - `ATakeUpStepStillSamplesTheGround`: a 4 500 cm step over 135 turns ending in water (the water point the existing
    impassable test uses, moved to 4 500 cm away) is refused as the existing check refuses it.
  - `TheLongestIsFromOneToThreeHundred`: `maxClientTurns` 0 and 301 throw; 1 and 300 do not.
  - `FiftyIsTheOldCheck`: for the existing test's steps (one `Taken`, one `TooFast`, one `Stale`) the overload with 50
    gives the same verdicts as the 9-argument `Check`.
  - `LongestTakeUpClientTurns` is 300 by name, and `LongestTakeUpClientTurns / 15` is 20.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Logic.Tests --filter
  "FullyQualifiedName~StepCheck"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the Logic tests, the strict build and Stryker** on `StepCheck.cs`; ≥ 80 %. Expected: green, 0
  warnings.
- [ ] **Step 5: Commit** "A step taken up from a save may cover the seconds since it was saved, at most twenty".

### Task 6: the cell takes a player up from its save

**Files:**
- Modify: `src/Gametest.Rules/Cell.cs`
- Test: create `tests/Gametest.Rules.Tests/CellTakeUpTests.cs`; modify `CellThingsTests.cs` (the telling)

**Interfaces:**
- `Cell`: `const uint SaveWaitTurns = 10`; `const uint SavedLifetimeTurns = 100`.
  - `void AwaitSave(uint untilTurn)` — until the tick passes `untilTurn`, or until `TakeSave` is called, an expected
    player's state is `UpdateResult.Ignored` (not refused, nothing changes).
  - `int TakeSave(IReadOnlyList<SavedPlayer> saved)` — ends the wait; keeps each saved player that is not a member here
    (a later save of the same player replaces an earlier only when its `Turn` is at least the earlier's), with the turn
    it was taken; returns how many were kept. Null throws.
  - `uint? SavedAgeOf(int playerId)` — for a member taken up from a save, the server turns from the save to the take-up;
    null otherwise.
  - In `Update` for an expected player (the take-up), in this order:
    1. awaiting a save and none kept for the player: `Ignored`;
    2. a bridge (from shadows): as today, and if a save is kept for the player, the member also carries the save's
       carried ids (Ruling 10);
    3. a save kept for it, not older than `SavedLifetimeTurns` since it was taken: a state whose `Turn` is not above the
       saved `LastTurn` is `Ignored`; a saved body of `Downed` takes the player up at the **saved** state and last turn
       (its own state is not taken); otherwise the state is judged as a step from the saved state with
       `StepCheck.Check(…, credited, …, StepCheck.LongestTakeUpClientTurns)` and the load of the saved carried things,
       where `credited` = min(`message.Turn − saved LastTurn` (or `MaxStepClientTurns` when the saved last turn is null),
       `(Turn − save's Turn) × 15 / 10 + ClockSlackClientTurns` (0 + slack when the save's turn is ahead), 
       `LongestTakeUpClientTurns`). Taken: a member with the state and turn sent, the saved place number, helmet,
       condition and last shot, a fresh `TurnCredit(Turn)`, the saved carried ids (distinct, known recipes only) taken
       off this cell's ground, **without** marking them changed (the next things answer may correct them);
       `TakenUp`. Refused: `Refused`, with a put-back to the saved state and last turn, at the refusal rate of today;
    4. no bridge and no save: as today (`Stands`).
  - A saved player is dropped when it becomes a member, or `SavedLifetimeTurns` after it was taken.
  - **Telling** (Ruling 11): every take-up marks the member to be told; `TakeThings` returns a `BackpackNow` for each
    marked member with the first answer it takes after the take-up, changed or not, and unmarks it; a cell that knows no
    thing (no recipe) tells at the take-up (`Update` cannot return messages, so `TakeUpBackpacks()` returns and clears
    them; `CellHost` sends them in the turn).
  - `IReadOnlyList<(int PlayerId, BackpackNow Message)> TakeUpBackpacks()`.

- [ ] **Step 1: Write the failing tests** (`CellTakeUpTests`; the flat ground of `CellStepTests`; crate 3 known; a
  saved player 7 built from a `HandOver` at (0, 0), `LastTurn` 100, `Place` 2, helmet good, suit 60, body standing,
  `ShotTurn` 0, `Carried` [] unless a test says, with the save's `Turn` 1000; the cell ticked to the turn named; player 7
  expected):
  - `APlayerIsTakenUpFromItsSave`: at turn 1030, `TakeSave([7 with Carried [3]])` returns 1; a state at client turn 145
    at (300, 0) is `TakenUp`; the member's place number is 2, its helmet good, its suit 60; `CarriedBy(7)` is [3]; crate
    3 is no longer among `GroundThings`; `SavedAgeOf(7)` is 30.
  - `AStepMayCoverTheSecondsSinceTheSave`: at turn 1090, a state at client turn 235 at (4 500, 0) is `TakenUp`.
  - `TheServersClockBoundsTheStep`: at turn 1020 (2 s after the save), the same state is `Refused` with a put-back to
    (0, 0) at client turn 100.
  - `AStepIsNeverLongerThanTwentySeconds`: at turn 1400, a state at client turn 500 at (21 000, 0) is `Refused`.
  - `AnOlderStateIsIgnored`: a state at client turn 100 is `Ignored`, and 7 is still expected.
  - `ADownedPlayerStaysWhereItFell`: saved with body downed, a state at (300, 0) is `TakenUp`, the member's state is
    (0, 0) and its body downed; the next state is `Ignored`.
  - `ABridgeWinsForTheStateAndTheSaveAddsWhatItCarries`: with a bridge for 7 at (100, 0) (from `DropShadowsOf`, as
    `CellTests` makes one) and a save with `Carried` [3], a state at (400, 0) is judged from the bridge (`TakenUp`) and
    `CarriedBy(7)` is [3].
  - `TheTakeUpWaitsForTheSave`: `AwaitSave(Turn + 10)`; a state before `TakeSave` is `Ignored`; after `TakeSave` the
    same is `TakenUp` from the save. Without a `TakeSave`, after eleven ticks a state is taken up as today (helmet
    simple, `SavedAgeOf` null).
  - `ASaveForAMemberIsNotKept`: `TakeSave` of a member's save returns 0 and the member's state is unchanged.
  - `AnOldSaveIsDropped`: a save taken and then 101 ticks: the state is taken up as today.
  - `TheNewerOfTwoSavesIsKept`: saves of 7 at turns 1000 and 1050 taken in either order: the one at 1050 is judged from.
  - `TheLedgerWinsOverTheSavedCopy` (`CellThingsTests`): taken up with `Carried` [3], a things answer asked after the
    take-up listing `crate-3` on the ground at (500, 0) leaves `CarriedBy(7)` [] and returns a `BackpackNow` with no
    carried thing.
  - `ATakenUpMemberIsToldWithTheNextAnswer` (`CellThingsTests`): taken up with `Carried` [3], an answer listing
    `crate-3` held by `player:7` returns a `BackpackNow` for 7 with [3]; a second such answer returns none for 7. A
    player taken up with no bridge and no save, carrying nothing, is told [] with the next answer. A cell with no crate
    known: `TakeUpBackpacks()` after the take-up holds 7's empty backpack once.
  - Every older `CellTests`, `CellStepTests`, `CellThingsTests`, `CellBurnTests` and `CellSaveTests` case passes
    unchanged.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all three test projects and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "A replacing cell server takes each player up from its last save, judged, and tells it what it
  carries".

### Task 7: the taker loads the save; the economy keeps its tables

**Files:**
- Modify: `src/Gametest.CellServer/CellHost.cs` (the load and its log lines; `TakeUpBackpacks`; the take-up log line),
  `src/Gametest.Services.Economy/PostgresLedgerStore.cs` (no `DROP`; `CREATE TABLE IF NOT EXISTS` and `CREATE UNIQUE
  INDEX IF NOT EXISTS`; `KeptAtStart`), `src/Gametest.ServiceHost/ServiceModules.cs` (the ledger's log line),
  `docs/next-roadmap-proposals.md` (the economy row: "put right by PR 24.2")
- Test: `tests/Gametest.Rules.Tests/Services/EconomyModuleTests.cs` only if a name there changes; no new unit test (both
  files are PostgreSQL or the excluded host)

**Interfaces:**
- `CellHost`: when a `PartitionChanged` it takes (this instance is current) lists a `Move` whose `To` is this server, for
  each such `From`: log `asks for the save of cell server <From>`, publish `LoadRequest(From)` to `Subjects.SavingLoad`
  with `replyTo: inbox.LoadedSubject`, and call `cell.AwaitSave(turn + Cell.SaveWaitTurns)`. A `LoadReply` read from the
  inbox (`TryReadLoadReply`, in `TakeLedgerReplies`) is given to `cell.TakeSave` and logged `loads the save of cell
  server <Server>: <n> players, the newest <t> s old`. A `TakenUp` with `cell.SavedAgeOf(id)` not null logs `took up
  <id> from the save`. `cell.TakeUpBackpacks()` go out reliably each turn after the inbox is read. `CellInbox` gains the
  load replies' inbox subscription.
- `PostgresLedgerStore.KeptAtStart` — `SELECT COUNT(*) FROM ledger_transfers` after the schema; `OpenLedgerAsync` logs
  `ledger: in PostgreSQL, <n> transfers kept`. The store's summary says the tables are made if missing and kept across
  a restart; a new world is a new database (Ruling 12).

- [ ] **Step 1: Read** the existing `EconomyModuleTests` and `ServiceModulesTests`; no new unit test is written here
  (both changed files are PostgreSQL or the coverage-excluded host, and are proved by the controller's live runs), and
  those tests must pass unchanged.
- [ ] **Step 2: Implement.**
- [ ] **Step 3: Run all three test projects and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 4: Commit** "The cell server given a fallen server's cells loads its last save, and the ledger keeps its
  tables when the economy restarts".

### Task 8: the bot check kills a cell server; the owner's kill script and preset

**Files:**
- Modify: `tools/bot-check.sh`, `tools/cluster.sh` (`docker compose -f "$compose_file" down -v` before `up`, with a
  comment: every start of a cluster is a new world)
- Create: `tools/kill-cell-server.sh`, `cluster/presets/kill-carry.json`
- Test: create `tests/Gametest.Rules.Tests/KillCarryPresetTests.cs` (loads the file as `LampValleyPresetTests` does)

**Interfaces:**
- `tools/bot-check.sh` (both forms), after the freeze's unpause:
  - `launched=$SECONDS` is taken when the bots start; `kill_after=34`, `kill_latest=38`, `kill_for=8`.
  - It waits until the world log has `cell server 1 registered` at least twice (the start, and again after the freeze),
    checking every 0.5 s, and until 34 s since `launched`; past 38 s without the second registration it prints `bot
    check: red: cellserver-1 did not register again after its freeze, so nothing was killed`, sets the status red and
    skips the kill.
  - The kill: `docker update --restart no "$(docker compose ps -q cellserver-2)"`, `killed_at="$(date -u
    +%Y-%m-%dT%H:%M:%S.%3NZ)"`, `echo "bot check: killing cellserver-2"`, `docker compose kill -s KILL cellserver-2`;
    after `kill_for` s: `echo "bot check: starting cellserver-2 again"`, `docker compose start cellserver-2`, `docker
    update --restart on-failure "$(docker compose ps -q cellserver-2)"`. `finish` starts it again if it was killed
    and not yet started.
  - After the run: red `bot check: red: cellserver-2 was not replaced after it was killed` without the world line
    `cell server 2 is silent`; the `is silent; its cells go to` lines are printed in both forms (today only in the full
    form); red `bot check: red: the save of cell server 2 was not loaded` when no cell server logged `loads the save of
    cell server 2`, and that line, prefixed `bot check: `, is printed when one did.
  - `RESTART_ECONOMY=1` (full form only; refused in the small form with `RESTART_ECONOMY needs FORM=full`): at 12 s
    after `launched`, `echo "bot check: restarting module-economy"`, `docker compose restart module-economy`; after the
    run, red `bot check: red: the economy kept no transfers when it restarted` when its log's second `ledger: in
    PostgreSQL` line says `0 transfers kept`.
  - The header comment says what the run does now: the freeze, the kill, and the option.
- `tools/kill-cell-server.sh <pull-request> <server> [seconds]` (server 1 or 2; seconds before it is started again,
  default 8): as `tools/freeze-cell-server.sh` finds the cluster; sets the restart policy to `no`, kills with SIGKILL,
  says `killed cellserver-<n>; starting it again in <s> s`, sleeps, starts it, sets the policy back, waits 5 s, and
  prints the cluster's lines since the kill matching `silent|asks for the save|loads the save|took up|registered`. A
  stop during the sleep starts the server again (trap).
- `cluster/presets/kill-carry.json`: name `kill-carry`; no seed (the ground of `across-the-border`); clock `10:00`
  fixed; weather clear, not turning; border `{ "xCm": 0, "west": 1, "east": 2 }`, `showBorder` true; places
  (−15 000, 0) and (−15 000, 200), heading −9000; one crate `{ "xCm": -15100, "zCm": 0 }` (1 m ahead of the first
  window); one checkpoint `{ "frame": 120, "name": "kill-carry" }`.

- [ ] **Step 1: Write the failing test** (`KillCarryPresetTests`): the name; the two places and heading; the
  partition's owner of both places is 1; both places are more than `Partition.ShadowRangeCm` (10 000 cm) from the
  border, so no shadow covers them; one crate, `CrateRecipe` as `crate-give`'s, 100 cm from place 1 (within
  `Cell.PickUpReachCm`) and 224 cm from place 2 (outside it); both places and the crate stand on passable ground of the
  preset's ground (as `PresetPlacesTests` checks); the fixed 10:00 and the clear weather that does not turn; the
  checkpoint at frame 120.
- [ ] **Step 2: Run it to see it fail.**
- [ ] **Step 3: Implement** the preset and the scripts. Check both scripts with `bash -n` and `shellcheck` if present.
- [ ] **Step 4: Run all three test projects and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The bot check kills a cell server after the freeze, and the owner can kill one by hand".

**The controller then, not an implementer:**
- runs the bot check, small form. Expected green, and, in this order among the script's lines:
  - `bot check: freezing cellserver-1 for 8 s`, then `bot check: killing cellserver-2`, then `bot check: starting
    cellserver-2 again`;
  - `bot check: cell server 1 is silent; its cells go to cell server 2 (fencing number <f1>)` and `bot check: cell server
    2 is silent; its cells go to cell server 1 (fencing number <f2>)`, f2 > f1;
  - `bot check: loads the save of cell server 2: <n> players, the newest <t> s old`, n ≥ 1, t ≤ 5.0 (in cellserver-1's
    log, after `asks for the save of cell server 2`), and `took up <id> from the save` lines there;
  - `bot check: saved: 30 of 30 players, by <k> cell servers`; batch 22–23's lines as before; the ledger `holds`;
    put-backs: honest ≤ 2; transfers ≥ 200, hand-overs ≥ 15, cell moves ≥ 1; `bot check: green`;
  - the bots' own line `measurement 6, from a fall to playable: <n> gaps over 1 s; …` with gaps from both the freeze
    and the kill, the longest under 5 000 ms;
- runs the full form: the same, the taker of cell server 2's cells being 1;
- runs the full form once with `RESTART_ECONOMY=1`: `bot check: restarting module-economy`, its log `ledger: in
  PostgreSQL, <n> transfers kept` with n > 0 the second time, the things line `crates 19, …`, `bot check: green`;
- starts a scratch `kill-carry` cluster on its own network, sends two bots into it (`--count 2 --seconds 40`), and at
  15 s runs the kill script's steps against it (the script itself needs a pull request's download; the controller runs
  its commands by hand in the cluster's directory). Expected the lines `cell server 1 is silent; its cells go to cell
  server 2`, `asks for the save of cell server 1`, `loads the save of cell server 1: 2 players, …`, and `took up <id>
  from the save` twice, and the bots' `measurement 6, from a fall to playable: 2 gaps over 1 s; …` under 5 000 ms;
- draws the two-close frames: expected byte-identical; draws one scratch run of `kill-carry` with a scratch timeline
  (not committed), `pick_up` at frame 10, checkpoint at 120: the crate in the backpack line, the border line and the
  number of cell server 1 shown; the frame goes in the PR body;
- opens PR 24.2 with the body below.

**The PR body opens with "What the owner plays, and answers":**

1. *Given* `tools/play.ps1 <this pull request> -Preset kill-carry`, two windows 150 m west of the border on cell server
   1, a crate one metre ahead of the first,
   *when* I pick up the crate with **E**,
   *then* the backpack line shows it, and the screen says cell server 1.
2. *Given* that, *when* I run `tools/kill-cell-server.sh <this pull request> 1` on the development machine while I
   walk,
   *then* in the second window the first stands still for a few seconds (about three) and then walks on; the first
   window is never put back to where it stood; the screen says cell server 2; and the backpack line shows the crate as
   before.
3. *Given* that, *when* I read what the script printed,
   *then* it says `loads the save of cell server 1: 2 players, …` and `took up <id> from the save` for both windows.
4. *Given* that, *when* I put the crate down with **G** and pick it up again,
   *then* both work as before the kill: nothing about the crate was lost.
5. *Given* this pull request's code, *when* I start the bot check (`tools/bot-check.sh`) and it ends,
   *then* it says `bot check: killing cellserver-2`, `bot check: cell server 2 is silent; its cells go to cell server
   1 …`, `bot check: loads the save of cell server 2: …`, and the last line is `bot check: green`.
6. *Given* this pull request's code, *when* I start `FORM=full RESTART_ECONOMY=1 tools/bot-check.sh` and it ends,
   *then* it says `bot check: restarting module-economy`, the things line says `crates 19`, and the last line is `bot
   check: green`: the economy kept its crates when it restarted.

Reply form, pasted as a comment:

```
1. holds / does not hold: …
2. holds / does not hold: …
3. holds / does not hold: …
4. holds / does not hold: …
5. holds / does not hold: …
6. holds / does not hold: …
The figures feel: … (a few seconds standing still / a save every 5 s / 20 s of allowance)
```

Below the sentences: the frame, the bot check's lines, the table of the AI's first figures, the Rulings, the
questions of the report, and "No locked path; nothing to approve."

---

## PR 24.3: measurement 6 in the bot check (`batch24/pr3-measure6`)

### Task 9: each bot logs its falls (pure)

**Files:**
- Create: `src/Gametest.Rules/BotCheck/FallLog.cs`
- Modify: `src/Gametest.Rules/BotCheck/OwnershipCounts.cs` (`BotRecord.Falls`, `Equals`, `GetHashCode`),
  `src/Gametest.Rules/BotCheck/BotTally.cs` (feeds a `FallLog`; `Record` fills `Falls`; `ToLine` and `ParseLine` carry
  them)
- Test: create `tests/Gametest.Rules.Tests/BotCheck/FallLogTests.cs`; modify `BotTallyTests.cs`

**Interfaces:**
- `sealed record Fall(DateTimeOffset From, int Ms, int Server, IReadOnlyList<int> Before, IReadOnlyList<int> After, bool
  Told)` with `Equals` comparing the lists in order.
- `sealed class FallLog`: `static readonly TimeSpan SettleAfter = TimeSpan.FromSeconds(3)`; `void Server(int server)`;
  `void Backpack(IReadOnlyList<int> carried, DateTimeOffset at)`; `void WorldState(DateTimeOffset at)`; `void
  Tick(DateTimeOffset at)`; `IReadOnlyList<Fall> Falls(DateTimeOffset now)`.
  - A fall is a gap of more than `BotMeasures.FallGap` (1 s) between two `WorldState` calls. `From` is the earlier
    call's time, `Ms` the gap in whole milliseconds, `Server` the last server given before `From`, `Before` the carried
    list at `From`. It settles at the first `Tick`, `Backpack`, `WorldState` or `Falls` at or after the gap's end +
    `SettleAfter`: `After` is the carried list then, `Told` whether a `Backpack` came after the gap's end and at or
    before it.
  - `Falls(now)` lists the settled falls in order; a fall whose settling is not yet due at `now` is listed with the
    carried list and `Told` as they stand; a fall still open at `now` (the last world state more than 1 s old) is listed
    with `Ms` up to `now`, `After` as it stands and `Told` false.
- `BotRecord.Falls { get; init; } = []`. `BotTally.Take`: `WorldState` where it counts a new world state; `Server` on
  `TestInfo`; `Backpack` on `BackpackNow`; `Tick` on every message. `Record(now)` sets `Falls = log.Falls(now)`.
- The record line gains `"falls":[{"from":"…Z","ms":3080,"server":2,"before":"3","after":"3","told":true}]` (lists as
  `carried` is written, "-" for none); `ParseLine` of a line without `falls` gives none.

- [ ] **Step 1: Write the failing tests** (`FallLogTests`; t0 a fixed `DateTimeOffset`, world states every 100 ms
  unless a test says):
  - `AGapOfMoreThanASecondIsAFall`: server 2; backpack [3] at t0 + 1 s; states to t0 + 2 s, none until t0 + 5.1 s, then
    to t0 + 10 s; backpack [3] at t0 + 6 s → one fall: `From` t0 + 2 s, `Ms` 3100, `Server` 2, `Before` [3], `After` [3],
    `Told` true.
  - `ASecondExactlyIsNoFall`: gaps of 900 and 1000 ms give none; one of 1001 ms gives one.
  - `NoBackpackAfterIsNotTold`: as the first without the backpack at t0 + 6 s: `After` [3], `Told` false.
  - `AnEmptyBackpackAfterIsWhatIsCarried`: backpack [] at t0 + 6 s: `After` [], `Told` true.
  - `TheBackpackBeforeIsTheOneAtTheLastState`: a backpack [3, 5] at t0 + 4 s, inside the gap: `Before` [3], and `After`
    [3, 5] with `Told` false (it came before the gap's end).
  - `ABackpackLaterThanThreeSecondsDoesNotCount`: backpack [] at t0 + 8.2 s: `After` [3], `Told` false.
  - `AnOpenFallRunsToTheEnd`: states stop at t0 + 2 s; `Falls(t0 + 10 s)` has `Ms` 8000 and `Told` false.
  - `TheServerIsTheOneBeforeTheFall`: server 2 before the gap and 1 after it: `Server` 2.
  - `TwoFallsAreListedInOrder`.
  - `BotTallyTests`: a tally fed a `Welcome`, `TestInfo` of server 2, a `BackpackNow` [3], `Positions` chunks every 100
    ms with a 3.1 s gap, and a `BackpackNow` [3] after, records one fall as above; the record line round-trips through
    `ToLine` and `ParseLine` with the fall equal; an older line without `falls` parses with none and its other fields as
    before.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all three test projects and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "Each bot logs its falls: how long, on which server, and what it carried before and after".

### Task 10: measurement 6, its line and its floor

**Files:**
- Create: `src/Gametest.Rules/BotCheck/MeasurementSix.cs`
- Modify: `src/Gametest.Rules/BotCheck/Verdict.cs` (`Floors.SecondsLostAtMost`; `ParseFloors`; `Lines` and `IsGreen`
  gain `MeasurementSix? six = null`; the line and the reasons)
- Test: create `tests/Gametest.Rules.Tests/BotCheck/MeasurementSixTests.cs`; modify `VerdictTests.cs`

**Interfaces:**
- `sealed record Floors(int HandOversAtLeast, int CellMovesAtLeast, int LedgerTransfersAtLeast = 0, int?
  SecondsLostAtMost = null)`; `ParseFloors` reads `secondsLostAtMost` when present: a whole number of at least 1, else
  `InvalidDataException("The floors have no secondsLostAtMost that is a whole number of at least 1.")`.
- `sealed record MeasurementSix(string Fault, int Server, int BotsOnIt, IReadOnlyList<int> LostMs, int CarriedBefore,
  int CarriedAfter, int ThingsLost, int NotTold)`:
  - `static readonly TimeSpan Window = TimeSpan.FromSeconds(1)`;
  - `static MeasurementSix Of(IReadOnlyList<BotRecord> bots, string fault, int server, DateTimeOffset at)` — per bot,
    its first fall with `Server == server` and `From` within `Window` of `at`; `CarriedBefore` = Σ `Before.Count`,
    `CarriedAfter` = Σ `After.Count`, `ThingsLost` = Σ |`Before` \ `After`|, `NotTold` = the bots with `Before` not empty
    and `Told` false; `fault` is `killed` or `frozen`;
  - `static MeasurementSix None { get; }` — no fault given (`Fault` empty);
  - `int LongestMs` (0 with none), `int MedianMs` (nearest rank, as `BotMeasures.Rank`; 0 with none);
  - `static string Tenths(int ms)` — rounded up to a tenth: `(ms + 99) / 100` tenths, written `<whole>.<tenth>`.
- `Verdict.Lines(…, SavedCounts? saved = null, MeasurementSix? six = null)`: with `six`, right after the saved line (or
  the burned line without one):
  - no fault: `bot check: measurement 6: no cell server was killed`;
  - no bot on it: `bot check: measurement 6: cell server {Server} {Fault}; no bot was on it`;
  - else: `bot check: measurement 6: cell server {Server} {Fault}; {BotsOnIt} bots on it lost median {Tenths(MedianMs)}
    s, longest {Tenths(LongestMs)} s` + (with the floor: ` (at most {F} s)`) + `; carried {CarriedBefore} things before,
    {CarriedAfter} after, {ThingsLost} lost`.
  - Reasons (only with a fault): `measurement 6: no bot on the killed cell server` (`BotsOnIt` 0); `measurement 6:
    {Tenths(LongestMs)} s lost, over the floor secondsLostAtMost {F}` (`LongestMs > F × 1000`); `measurement 6:
    {ThingsLost} carried things lost` (> 0); `measurement 6: {NotTold} of {BotsOnIt} bots not told what they carry`
    (> 0).

- [ ] **Step 1: Write the failing tests.**
  - `MeasurementSixTests` (the kill at k; records with one fall each):
    - `OnlyTheKillsFallsOnTheKilledServerCount`: A (from k − 0.1 s, 3080 ms, server 2, [3] → [3], told), B (from k −
      0.05 s, 3400 ms, server 2, [] → [], not told), C (from k − 14 s, 3000 ms, server 1: the freeze), D (from k + 1.5 s,
      2000 ms, server 2) → `BotsOnIt` 2, `LostMs` [3080, 3400], `MedianMs` 3080, `LongestMs` 3400, `CarriedBefore` 1,
      `CarriedAfter` 1, `ThingsLost` 0, `NotTold` 0.
    - `AThingNotCarriedAfterIsLost`: [3, 5] → [3]: `ThingsLost` 1.
    - `ABotThatCarriedAndWasNotToldCounts`: [3] → [3], not told: `NotTold` 1; [] → [], not told: 0.
    - `TenthsRoundUp`: 3080 → "3.1", 3400 → "3.4", 5000 → "5.0", 5001 → "5.1", 999 → "1.0", 0 → "0.0".
    - `NoFallsIsNoBots`: `BotsOnIt` 0, `LongestMs` 0, `MedianMs` 0.
  - `VerdictTests`:
    - the line for the first case without a floor reads exactly `bot check: measurement 6: cell server 2 killed; 2 bots
      on it lost median 3.1 s, longest 3.4 s; carried 1 things before, 1 after, 0 lost`, after the saved line, and the
      verdict is green; with `SecondsLostAtMost` 5 it reads `… longest 3.4 s (at most 5 s); carried …`;
    - a longest of 5000 ms with the floor 5 is not red; 5001 ms is red with `measurement 6: 5.1 s lost, over the floor
      secondsLostAtMost 5`; 6200 ms without a floor is not red;
    - `ThingsLost` 2 is red with `measurement 6: 2 carried things lost`; `NotTold` 1 of 2 with `measurement 6: 1 of 2
      bots not told what they carry`; no bot on it is red with `measurement 6: no bot on the killed cell server`;
    - `MeasurementSix.None` prints `bot check: measurement 6: no cell server was killed` and is never red;
    - `ParseFloors`: the three keys and `"secondsLostAtMost": 5` give 5; without it null; 0, −1, 4.5 and `"5"` throw
      with the message above; every older floors test passes unchanged;
    - every older test (no `six`) keeps its lines and verdict.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all three test projects and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "Measurement 6: the seconds a player loses when its cell server is killed, and that nothing
  carried is lost".

### Task 11: the bot check passes the kill to the verdict

**Files:**
- Modify: `src/Gametest.BotCheck/Program.cs` (`--fault <killed|frozen> --fault-server <n> --fault-at <ISO time>`, all
  three or none; any one alone, an unknown fault word, a server below 1 or a time that does not parse is the usage
  error, exit 2), `tools/bot-check.sh` (passes `--fault killed --fault-server 2 --fault-at "$killed_at"` when it killed;
  none when the kill was skipped)
- Test: none new (`Program.cs` is excluded from coverage; its parts are tested in Task 10)

**Interfaces:**
- `Program.cs`: with the three options, `MeasurementSix.Of(bots, fault, server, at)`; without, `MeasurementSix.None`;
  both passed to `Verdict.Lines` and `Verdict.IsGreen` with the saved counts. The usage line gains `[--fault
  <killed|frozen> --fault-server <n> --fault-at <time>]`.

- [ ] **Step 1: Implement** the options and the script's arguments.
- [ ] **Step 2: Run all three test projects and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 3: Commit** "The bot check measures the seconds lost to the cell server it killed".

**The controller then, not an implementer:**
- runs the bot check, small form, three times (the measurement is new). Expected green each time, and:
  - `bot check: measurement 6: cell server 2 killed; <n> bots on it lost median <m> s, longest <l> s; carried <c> things
    before, <c> after, 0 lost`, with n ≥ 5 (after the freeze cellserver-2 holds most bots), l ≤ 5.0 (expected 3.0
    to 3.6), c ≥ 1 (lamp bots and crate receivers carry);
  - right before it, `bot check: saved: 30 of 30 players, by <k> cell servers`;
  - every line of PR 24.2's run as before; `bot check: green`;
- runs the full form once: the same line with n ≥ 1, l ≤ 5.0; `bot check: green`;
- runs the small form once with a scratch copy of `thresholds/bot-check.json` that has the owner's line of Ruling 14
  (by `--floors` on the scratch file through a scratch copy of the script, never the locked file): the line ends
  `longest <l> s (at most 5 s); …` and the run is green; and once with a scratch floor of 1: red with `measurement 6:
  <l> s lost, over the floor secondsLostAtMost 1` (the floor is read and judged);
- runs the standing fault `drill/23-fencing-unchecked` against this code if the weekly tools allow it locally: still
  caught with `stale writes` (the freeze is unchanged);
- draws the two-close frames: expected byte-identical;
- opens PR 24.3 with the body below.

**The PR body opens with "What the owner plays, and answers":**

1. *Given* this pull request's code, *when* I start the bot check (`tools/bot-check.sh`) and it ends,
   *then* it says `bot check: measurement 6: cell server 2 killed; <n> bots on it lost median <m> s, longest <l> s;
   carried <c> things before, <c> after, 0 lost`, with the longest at most 5 s, and the last line is `bot check:
   green`: a server was killed while bots carried crates and cells; they lost a few seconds and nothing else.
2. *Given* that I have added `"secondsLostAtMost": 5` to `thresholds/bot-check.json` (Ruling 14), *when* I start the
   bot check again, *then* the line ends `longest <l> s (at most 5 s); …` and the last line is `bot check: green`.
3. *Given* the cluster of this pull request with `tools/play.ps1 <this pull request> -Preset kill-carry`, *when* I
   carry the crate and run `tools/kill-cell-server.sh <this pull request> 1`, *then* the second window shows the first
   standing still for about as long as the bot check's median says, and I walk on with the crate: the owner's sentence
   of C7.

Reply form, pasted as a comment:

```
1. holds / does not hold: …
2. holds / does not hold: …
3. holds / does not hold: …
The figures feel: … (about three seconds lost / the floor of 5 s)
```

Below the sentences: the three runs' measurement 6 lines, Ruling 14's line for `thresholds/bot-check.json`, the table
of the AI's first figures, the Rulings, and "No locked path; the floor line is the owner's to add."

---

## Questions only the owner can answer (for the morning report)

1. **Seconds lost (Ruling 13).** The AI counts the seconds without world states, and nothing for a step put back,
   since no honest step is put back after a save. (A) Yes, as built — the AI's recommendation; (B) also count a step put
   back after the fall as seconds lost.
2. **Who takes a killed server's cells (Ruling 7).** (A) The neighbour with the fewest cells, as a frozen server's
   today, and the killed one started again empty — the AI's recommendation, as 16.9 allows; (B) a new program in its
   place that takes its own cells back and loads its own save (16.10 course 3 read strictly; the code path exists, only
   the starter and the script change).
3. **Only if Sonar needs it (Ruling 16):** a yes to add `src/Gametest.Services.Saving/PostgresSaveStore.cs` and
   `src/Gametest.BotCheck/SaveReader.cs` to the coverage exclusions in `ci.yml`, with no other change to it.
