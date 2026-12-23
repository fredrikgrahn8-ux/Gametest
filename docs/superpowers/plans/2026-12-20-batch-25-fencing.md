# Batch 25: the fencing number refuses a stale server (C8) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A cell server that hung, was replaced and wakes up gets nothing through: the ledger and the saving refuse
everything it sends under its old fencing number, and the refused server stops itself. The bot check proves it in every
run (measurement 5) while bots carry crates across the border (measurement 4). A last, separate pull request makes the
hand-over safe at the moment its target is killed, so a player handed over then is never in no claim.

**Architecture:**
- **What exists today.** The registry (`Registry`, world module) gives each cell server a fencing number at
  registration and a higher one when its cells change; `Fencing.IsCurrentInstance(map, server, fence)` says whether a
  number belongs to the server's running instance (not replaced, and at least its registered number), and the gateway
  and the cell servers already refuse other servers' old numbers with it. The registry's own writes are fenced
  (`Fencing.AcceptsWrite`). The ledger (`EconomyModule` over `PostgresLedgerStore`) takes the number only inside some
  keys (`trial-<server>-<fence>-…`, `burn-…-<server>-<fence>-…`); a `BookRequest` carries no server and no number,
  and nothing is refused for being old. The saving module stores the number of each save and checks nothing (batch 24,
  Ruling 5); a woken server saves nothing only because of `CellHost.SaveFreshFor` (2 s). A woken server stops when its
  next report's verdict is `Replaced`, but in the turn it wakes it handles what queued while it was frozen and sends
  its bookings before that verdict comes.
- **PR 25.1, the refusal.** A `FenceBook` (new, `Gametest.Rules`) keeps, per cell server, the newest `ServerFence` the
  world module's maps have shown (registered number and replaced mark); it merges entries so that the order and loss of
  maps never matter, and accepts a number as `IsCurrentInstance` does. The economy and saving modules each keep one,
  fed by `partition.changed` and, at their start, by a new request `world.map`. A `BookRequest` gains the sending
  server and its number (stamped by the cell server when it sends); a booking from a server that is not current is
  answered with the new outcome `BookOutcome.Fenced` and written to `ledger_rejected`; a booked transfer records its
  server and number. A save from a server that is not current is not written and is answered `SaveReply.Fenced`. A
  cell server answered `Fenced` by either stops itself, as on a `Replaced` verdict.
- **PR 25.2, measurement 5 in the bot check.** A crate carrier whose world states stop for a second (a fall) tries
  once to put its crate down, as a player in a hang would. In the bot check's freeze, those put-downs queue for the
  frozen cellserver-1, which handles them when it wakes, so the woken server always tries to book something. The bot
  check reads every booking and save of cellserver-1 under a number older than its registration at the end, from 3 s
  after the freeze, and is red if any was booked or taken, or if the woken server sent nothing (the fence was not put
  to the test). It also counts the hand-overs made with crates carried (measurement 4).
- **PR 25.3, the claim in transit (the owner's option C, a leaf).** The giver of a hand-over keeps claiming the player,
  marked "in transit to T", until T claims it; the world module then moves the claim from the giver to T in the one
  transaction that writes T's claim. A target killed before it adopts leaves the player in the giver's claim until the
  giver's kept hand-over reaches the new owner. The bot check's 1 s nowhere limit is not touched.

**Tech Stack:** .NET 10, MessagePack, NATS.Net / NATS.Client.Services, Npgsql, PostgreSQL 17 (the cluster's existing
container), Docker Compose, xUnit, Stryker.NET. No new package.

**Spec:** the roadmap `docs/superpowers/specs/2026-12-20-batches-21-37-roadmap.md` (on `main`), section "Batch 25: the
fencing number refuses a stale server (C8)", approved by the owner on 20 December 2026; proposal 1 of
`docs/next-roadmap-proposals.md` (on `main`; from batch 19's question 1, answered "Alternativ A" on 19 December 2026),
with its draft sentence; `docs/steps.md` C8 ("bots cross the border with crates … while servers are frozen; the sum
holds"; 16.3, 16.10; measurements 4, 5); concept 16.10 ("Everything it wants to save or book carries the number, and the
saving, the ledger and the gateway refuse an old one. A cell server that has hung, been replaced and wakes up again is
rejected and shuts itself down") and 18.2 measurements 4 and 5; batch 24's plan
`docs/superpowers/plans/2026-12-20-batch-24-saving.md`, Rulings 5 and 7 (the save's fencing check deferred to here; the
freeze kept for this batch); the owner's approval of the drill `drill/23-one-sided-transfer` on 19 December 2026 (to be
made from `main` once #75 and #76 are merged); and `docs/ai-handover.md` section 8, row 23 of the drill ("a transfer
that books one side only … the bot check red, with the count").

## Global Constraints

- **Branches.** PR 25.1 = Tasks 1–4 on `batch25/pr1-fence-ledger` (on batch 24's last PR, `batch24/pr3-measure6`);
  PR 25.2 = Tasks 5–7 on `batch25/pr2-measure5` (on PR 25.1); PR 25.3 = Tasks 8–10 on `batch25/pr3-claim-in-transit`
  (on PR 25.2). **PR 25.3 is a leaf:** batch 26 stacks on PR 25.2, not on 25.3, so 25.3 can be closed unmerged without
  touching 25.1, 25.2 or anything after them (Ruling 13).
- **Each PR stands on its own and keeps the bot check green**, small and full form.
- **The drill step (Step D at the end) runs only once #75 and #76 are merged into `main`.** On 20 December 2026 both
  are open. The controller checks (`gh pr view 75 --json state`, the same for 76) before it, skips it while either
  is not `MERGED`, and says so in the morning report. No task and no PR depends on it. No other drill branch is created
  or changed by this batch.
- **`src/Gametest.Rules/Fencing.cs` is not edited** (the standing fault `drill/23-fencing-unchecked` is laid on it by
  a three-way apply; an edit nearby could make it "no longer applies"). The new rule lives in a new file.
- **The wire stays at version 14** (`Protocol.Version`): no client message changes. Changed or new internal messages
  only, each with a default so an older sender decodes: `BookRequest` keys 8 and 9, `SaveReply` key 3, `OwnedReport`
  key 5 and `OwnedReply` key 4 (PR 25.3), and the new `InTransit` (PR 25.3). The new subject `world.map` is internal.
- **The AI's first figures, one table** (labelled as the AI's first of 20 December 2026 in code, in the PR bodies and in
  the report):

  | Figure | Value |
  |---|---|
  | A fence entry is newer | a higher registered number; or the same registered number newly marked replaced. A replaced mark is never undone for the same number |
  | A number is current | no entry for the server, or the entry is not replaced and the number is at least its registered number (`Fencing.IsCurrentInstance`'s rule) |
  | Not fenced | a booking or save with server 0 (from no cell server) |
  | `world.map` at a module's start | asked once a second until answered; the module serves meanwhile, refusing nothing it has no entry for |
  | A refusal is logged | once per server and number, per module |
  | A fall, for a carrier's put-down | no world state for 1 s (`CrateSchedule.FallPutDownAfter`); one `PutDown(0)` per fall, only by a bot carrying a crate and not a lamp bot |
  | Measurement 5's window | a booking or save of the frozen server under a number below its registered number at the end, at or after the freeze's start plus `Registry.ReplaceAfter` (3 s) |

- **The new log lines** (exact; each contains "fencing number", which `tools/freeze-cell-server.sh` already greps):
  - service host / `module-economy`: `ledger: refused a booking of cell server <n>: fencing number <f> is old`;
  - service host / `module-saving`: `saving: refused a save of cell server <n>: fencing number <f> is old`;
  - each of the two, once, when the first map comes: `<ledger|saving>: fencing numbers from the map of version <v>, <k> cell servers`;
  - cell server: `cell server <n>: the ledger refused <key>: fencing number <f> is old; it stops`, and
    `cell server <n>: the saving refused a save: fencing number <f> is old; it stops`.
- **The bot check's new lines** (PR 25.2), after the measurement 6 line:
  `bot check: measurement 4: <c> of <h> hand-overs carried crates` and
  `bot check: measurement 5: cell server 1 frozen; woken after it was replaced, it sent <s> bookings, <b> booked; <v> saves taken`;
  new red reasons `no hand-over carried a crate`, `stale bookings <b>`, `stale saves <v>`,
  `measurement 5: the woken server sent nothing, so the fence was not put to the test`; script line
  `bot check: red: cellserver-1 did not stop after it woke`.
- **Unchanged:** the freeze of cellserver-1 at 20 s for 8 s and the kill of cellserver-2 at 34 s; every floor and line of
  batches 19–24; `OwnershipCounts.NowhereLimit` (1 s); the standing faults; every committed preset; the two-close frames
  (no client file changes).
- **Every build and test:** TDD; no `==` on floats in tests; no `System.Random`; no underscores in test names; strict
  build `dotnet build Gametest.slnx -warnaserror -p:TreatWarningsAsErrors=true -p:EnableNETAnalyzers=true
  -p:AnalysisLevel=latest-recommended -p:EnforceCodeStyleInBuild=true` with 0 warnings; coverage ≥ 80 %; Stryker
  ≥ 80 % on the changed `Gametest.Logic` files. The only one is `src/Gametest.Logic/Ledger/BookOutcome.cs` (an enum
  member, no mutant); if an implementer changes another Logic file, Stryker runs on it with a temporary config
  (`mutate` limited to it, never committed).
- **No locked path** is touched: not `.github/`, `.claude/`, `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`,
  `sentences/`, `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`, `bank/`,
  `Directory.Build.*`, `.editorconfig`, `*.globalconfig`. `tools/*.sh`, `tools/standing-faults.txt` and
  `cluster/compose*.yml` are not locked. Never `git add -A`; every commit names its paths.
- **Every PR body** starts with `## What the owner plays, and answers` (numbered Given/When/Then sentences and a fenced
  reply form) or a line beginning `Nothing to play: `. The sentences are below each PR.

## Review Focus

1. **A running server whose cells just changed is never refused.** Its outbox re-sends bookings stamped before its
   number rose, and a module may hold an older map than the booking's number: any number from the registered one up is
   current (Task 1, `ANumberFromBeforeTheCellsChangedStillCounts`, `ANumberNewerThanTheMapIsAccepted`).
2. **Maps that come late, twice, out of order, or after a module restarted** never un-replace a server or lower its
   registered number (Task 1, `AnOlderEntryChangesNothing`; Task 3, the start-up `world.map`).
3. **A booking or save with no server** (server 0: tools, tests, an older sender) is booked as before (Task 2,
   `ABookingFromNoServerIsNotFenced`).
4. **A refused server sends nothing more after it learns it:** no hand-over, route, save or second booking in that
   turn (Task 4: the turn returns right after the replies that stop it, as it does after a `Replaced` verdict).
5. **The claim in transit never makes a player twice:** a taker that hands the player on, or back to the giver, before
   the giver's next report, and a giver whose transit target changes after a fall (Task 8,
   `ATakerThatHandsOnBeforeTheGiversNextReportIsNeverTwice`, `APlayerHandedBackIsTheGiversOwnAgain`).

## Rulings (the AI's, recorded for the owner's morning report)

1. **"The newest fencing number of each cell server" is the newest registered number with its replaced mark, from the
   world module's maps.** A server's number also rises when its cells change, and its outbox re-sends bookings stamped
   under the older one; keeping the highest number seen and refusing anything lower would stop a healthy server after
   every cell move. Registration is what tells instances apart, as `Fencing.IsCurrentInstance` already says for the
   gateway and the cell servers. *If wrong:* refusing below the current number needs every booking re-stamped at each
   re-send; one line in `FenceBook.Accepts`.
2. **The fences reach the economy and the saving by the world module's maps, kept in memory.** Each module subscribes
   to `partition.changed` and asks `world.map` at its start; a merge that only ever moves forward makes order, repeats
   and losses harmless. A booking and the map that replaces its sender are not one transaction: a server woken within
   milliseconds of its replacement could book once before the map arrives. In the bot check the woken server sends 5 s
   after its replacement. *If wrong:* the ledger's booking transaction reads the registry's `servers` row `FOR SHARE`
   (same database), at the price of the economy reading the world module's tables.
3. **A booking or save from no server is not fenced.** Server 0 is what an older sender and every test and tool send;
   every cell server stamps its own number on each send. *If wrong:* refusing server 0 is one line, once nothing sends it.
4. **A fenced booking is a new outcome, `Fenced` (5), written to `ledger_rejected` with the server and number; every
   booked transfer records its server and number too.** The bot check needs both to judge measurement 5. The columns are
   added with `ADD COLUMN IF NOT EXISTS`, so a ledger kept from batch 24 still opens.
5. **Saves refuse an old number too (batch 24's Ruling 5 is closed here).** 16.10 names the saving first. The saving
   module checks its own `FenceBook` before it writes, and answers `Fenced`. `CellHost.SaveFreshFor` stays as a second
   guard: it keeps a woken server from even trying, which the fence then never has to catch in the bot check; the fence
   is what holds when the guard does not (a hang shorter than 2 s that still lost the cells).
6. **The refused server stops itself as a replaced one does:** its held hand-overs are dropped, it sends nothing more,
   exits 1, and Compose starts it again, empty. Whichever comes first, the `Replaced` verdict or a `Fenced` answer,
   stops it.
7. **The gateway needs nothing new.** It already refuses routes and envelopes from a server that is not current
   (`GatewayHost.IsCurrent`), so the third of 16.10's refusers exists.
8. **A carrier in a fall tries once to put its crate down.** Without it the woken server usually has nothing to book in
   the one or two turns before its verdict, and the fence would go untested in most runs. A player whose game hangs
   presses keys; the bot does the one press that would move value. A put-down sent to a killed server is simply lost,
   and the carrier still carries its crate, so measurement 6's "0 lost" is unchanged.
9. **Measurement 5 is red when the woken server sent nothing.** As "ledger duplicates refused 0" is red because the key
   was never exercised, a run in which the fence was never put to the test proves nothing. *If wrong* (the owner finds
   it flaky): it becomes a printed figure only; one reason in `Verdict`.
10. **Measurement 5 judges saves by the saved rows still there.** A stale save that got through would stay in
    `saved_players` until a newer turn overwrites it, so the count can miss one that was overwritten within the run; the
    unit tests of the saving module cover the refusal itself. *If wrong:* a `saving_refused` table, written as
    `ledger_rejected` is.
11. **Measurement 4 gains one figure:** the hand-overs a bot made while it carried a crate, red when none did while
    crates were picked up. It is what C8's "a hand-over with things carried" asks; the longest gap around each hand-over
    is already measurement 4's line.
12. **PR 25.3 is the owner's option C, without touching the 1 s check.** The giver keeps the player in its claim as
    "in transit" until the target claims it, and the world module moves the claim in the target's write. The bot check
    is unchanged, so 25.3 does not wait for the owner's answer to change a check; it waits only for the answer itself: A
    or B closes it unmerged, C merges it.
13. **PR 25.3 is a leaf of the chain.** Batch 26 stacks on PR 25.2, so closing 25.3 changes nothing after it. If the
    owner merges 25.3, the next chain PR is updated onto `main` as the owner allowed on 19 December 2026.
14. **The drill `drill/23-one-sided-transfer` plants one change: the ledger writes the giver's entry and not the
    taker's.** Its judge is the bot check, caught by `ledger one-sided transfers` (the count is in the reason). Its line in
    `tools/standing-faults.txt` is added only once the branch exists, so the weekly run never reads "no branch".
15. **No new drill branch for the ledger's fence** without the owner's yes (question 1): row 23's "the fencing number
    no longer checked" is the registry's today.
16. **No coverage exclusion is asked for up front.** The new PostgreSQL code (`PostgresLedgerStore`, `PostgresSaveStore`,
    `PostgresRegistryStore`, the bot check's readers) has no unit test, as before. Under 80 % new-code coverage, the AI
    stops at that PR and asks the owner.

---

## PR 25.1: the ledger and the saving refuse an old fencing number (`batch25/pr1-fence-ledger`)

### Task 1: the fence book, the outcome and the message fields (pure)

**Files:**
- Create: `src/Gametest.Rules/FenceBook.cs`
- Modify: `src/Gametest.Logic/Ledger/BookOutcome.cs` (`Fenced = 5`), `src/Gametest.Rules/Protocol/Internal.cs`
  (`BookRequest`), `src/Gametest.Rules/Protocol/Saving.cs` (`SaveReply`), `src/Gametest.Rules/Protocol/Subjects.cs`
  (`WorldMap`)
- Test: create `tests/Gametest.Rules.Tests/FenceBookTests.cs`; modify `tests/Gametest.Rules.Tests/Protocol/CodecTests.cs`,
  `tests/Gametest.Rules.Tests/Protocol/SavingCodecTests.cs`, `tests/Gametest.Rules.Tests/Protocol/SubjectsTests.cs`

**Interfaces:**
- Produces:
  - `BookOutcome.Fenced = 5` — "The sender is not the running instance of its cell server; nothing changes."
  - `BookRequest(... , [property: Key(6)] int XCm = 0, [property: Key(7)] int ZCm = 0, [property: Key(8)] int Server = 0,
    [property: Key(9)] long Fence = 0)`; `IsValid()` also needs `Server >= 0`.
  - `SaveReply(uint Turn, int Saved, int Kept, [property: Key(3)] bool Fenced = false)`.
  - `Subjects.WorldMap = "world.map"`.
  - `public sealed class FenceBook` (namespace `Gametest.Rules`, thread-safe behind one lock):
    - `public static bool IsNewer(ServerFence? kept, ServerFence offered)` — true when `kept` is null, or
      `offered.Registered > kept.Registered`, or equal and `offered.Replaced && !kept.Replaced`.
    - `public int Take(PartitionMap map)` — takes each `map.Servers` entry that `IsNewer` says is; returns how many
      changed. Null throws.
    - `public bool Accepts(int server, long fence)` — true for server 0, for a server with no entry, and when the entry
      is not replaced and `fence >= Registered`.
    - `public ServerFence? Of(int server)`.
    - `public static string StopLine(int server, long fence, string refuser, string? key)` — `cell server <n>: the
      <refuser> refused <key>: fencing number <f> is old; it stops`, or with `key` null `… the <refuser> refused a save:
      …` (invariant culture).

- [ ] **Step 1: Write the failing tests.**
  - `FenceBookTests` (maps built by a helper `Map(params ServerFence[] servers)` with one default owner):
    - `AnUnknownServerIsAccepted`: an empty book accepts (1, 1) and (2, 0).
    - `AServerZeroIsNeverFenced`: after taking `ServerFence(1, 5, 5, true)`, `Accepts(0, 0)` is true.
    - `TheRunningInstanceIsAccepted`: after `ServerFence(1, 5, 5, false)`, `Accepts(1, 5)` true, `Accepts(1, 4)` false.
    - `ANumberFromBeforeTheCellsChangedStillCounts`: after `ServerFence(1, 5, 9, false)`, `Accepts(1, 5)` and
      `Accepts(1, 7)` are true.
    - `ANumberNewerThanTheMapIsAccepted`: after `ServerFence(1, 5, 5, false)`, `Accepts(1, 12)` is true.
    - `AReplacedInstanceIsRefused`: after `ServerFence(1, 5, 5, true)`, `Accepts(1, 5)` and `Accepts(1, 9)` are false.
    - `ANewInstanceIsAcceptedAndTheOldOneNot`: after `(1, 5, 5, true)` then `(1, 12, 12, false)`, `Accepts(1, 12)` true,
      `Accepts(1, 5)` false.
    - `AnOlderEntryChangesNothing`: after `(1, 12, 12, false)`, taking `(1, 5, 5, true)` returns 0 and `Accepts(1, 12)` is
      still true; after `(1, 5, 5, true)`, taking `(1, 5, 5, false)` returns 0 and `Accepts(1, 5)` stays false.
    - `TakeCountsTheChanges`: a map with servers (1, 5, 5, false) and (2, 6, 6, false) taken twice returns 2, then 0.
    - `TheStopLineNamesTheRefuserTheKeyAndTheNumber`: `StopLine(1, 7, "ledger", "pick-3-12-900")` is
      `cell server 1: the ledger refused pick-3-12-900: fencing number 7 is old; it stops`; `StopLine(2, 9, "saving",
      null)` is `cell server 2: the saving refused a save: fencing number 9 is old; it stops`.
    - `TakeOfNullThrows` (`ArgumentNullException`).
  - `CodecTests`: a `BookRequest` with `Server` 2 and `Fence` 17 round trips with both; one encoded without keys 8 and
    9 (a `BookRequest` from before, built as today) decodes with 0 and 0; `Server` −1 is not valid;
    `BookReply("k", 5)` is valid (`Fenced` is defined).
  - `SavingCodecTests`: `SaveReply(1025, 0, 0, true)` round trips with `Fenced` true; one without key 3 decodes
    `Fenced` false. `Protocol.Version` is still 14.
  - `SubjectsTests`: `Subjects.WorldMap` is `world.map`.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~FenceBook|FullyQualifiedName~Codec|FullyQualifiedName~Subjects"` — fails to compile on the new names.
- [ ] **Step 3: Implement** the signatures above. `FenceBook` keeps a `Dictionary<int, ServerFence>`.
- [ ] **Step 4: Run the Rules and Logic tests and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "A fence book keeps each cell server's newest registered number, and a booking carries its sender".

### Task 2: the economy and the saving refuse an old number

**Files:**
- Modify: `src/Gametest.Rules/Ledger/ILedgerStore.cs`, `src/Gametest.Rules/Ledger/MemoryLedgerStore.cs`,
  `src/Gametest.Services.Economy/EconomyModule.cs`, `src/Gametest.Services.Economy/PostgresLedgerStore.cs`,
  `src/Gametest.Services.Saving/SavingModule.cs`, `src/Gametest.ServiceHost/ServiceModules.cs`
- Create: `src/Gametest.Rules/Services/IFenceKeeper.cs`
- Test: modify `tests/Gametest.Rules.Tests/Services/EconomyModuleTests.cs`,
  `tests/Gametest.Rules.Tests/Services/SavingModuleTests.cs`, `tests/Gametest.Rules.Tests/Services/ServiceModulesTests.cs`

**Interfaces:**
- Consumes: `FenceBook`, `BookOutcome.Fenced`, `BookRequest.Server/Fence`, `SaveReply.Fenced` (Task 1).
- Produces:
  - `public readonly record struct BookedBy(int Server, long Fence) { public static readonly BookedBy None = new(0, 0); }`
    in `ILedgerStore.cs`.
  - `ILedgerStore` gains `Task<BookOutcome> BookAsync(Transfer transfer, int xCm, int zCm, BookedBy by, CancellationToken
    cancellationToken)` and `Task RefuseAsync(Transfer transfer, BookOutcome outcome, BookedBy by, CancellationToken
    cancellationToken)`; the existing overloads call the first with `BookedBy.None`.
  - `public interface IFenceKeeper { FenceBook Fences { get; } string FenceName { get; } }` (`FenceName` is `ledger` or
    `saving`, for the log lines).
  - `EconomyModule(ILedgerStore ledger, TextWriter? log = null) : …, IFenceKeeper`; `SavingModule(ISaveStore saves,
    TextWriter? log = null) : …, IFenceKeeper`; each `new FenceBook()` of its own.
  - `ServiceModules.Create(ILedgerStore ledger, ISaveStore saves, TextWriter? log = null)`.
- PostgreSQL: after the `CREATE TABLE`s, `ALTER TABLE ledger_transfers ADD COLUMN IF NOT EXISTS server int NOT NULL
  DEFAULT 0, ADD COLUMN IF NOT EXISTS fence bigint NOT NULL DEFAULT 0;` and the same two columns on `ledger_rejected`.
  `InsertTransfer` and `InsertRejected` write them. `RefuseAsync` writes one `ledger_rejected` row with the outcome.
  `MemoryLedgerStore.RefuseAsync` records nothing (the memory ledger keeps no refusals).

- [ ] **Step 1: Write the failing tests.**
  - `EconomyModuleTests`:
    - `ABookingFromAReplacedInstanceIsFenced`: the module's `Fences.Take` of a map with `ServerFence(1, 5, 5, true)`;
      `Grant("a") with { Server = 1, Fence = 5 }` answers `BookReply("a", 5)`; then the ledger sum's `Transfers` is 0.
    - `ABookingFromTheRunningInstanceIsBooked`: with `ServerFence(1, 5, 9, false)`, a grant with `Server` 1 and
      `Fence` 5 answers `Booked`.
    - `ABookingFromNoServerIsNotFenced`: with `ServerFence(1, 5, 5, true)`, `Grant("a")` (server 0) answers `Booked`.
    - `AFencedBookingIsLoggedOncePerServerAndNumber`: with a `StringWriter` log, two fenced bookings of (1, 5) and one of
      (1, 6) give exactly the lines `ledger: refused a booking of cell server 1: fencing number 5 is old` and `… 6 is old`.
    - `AFencedBookingIsNotBookedEvenWithAFreshKey`: after a fenced `a`, the same request from (1, 12) after
      `ServerFence(1, 12, 12, false)` is `Booked` (the fenced one left no key behind).
  - `SavingModuleTests`:
    - `ASaveFromAReplacedInstanceIsNotWritten`: with `ServerFence(1, 5, 5, true)`, a `SaveRequest(1, 5, 1025, [player 7])`
      answers `SaveReply(1025, 0, 0, true)` and a `LoadRequest(1)` answers no players; the log has `saving: refused a
      save of cell server 1: fencing number 5 is old`.
    - `ASaveFromTheRunningInstanceIsWritten`: with `ServerFence(1, 5, 9, false)`, the same save from fence 9 answers
      `SaveReply(1025, 1, 0, false)`.
  - `ServiceModulesTests`: the economy and saving modules of `Create` are `IFenceKeeper` with `FenceName` `ledger` and
    `saving`, each with its own `FenceBook` (not the same instance).
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~EconomyModule|FullyQualifiedName~SavingModule|FullyQualifiedName~ServiceModules"`.
- [ ] **Step 3: Implement.** `EconomyModule`: decode, then `Fences.Accepts(request.Server, request.Fence)`; refused →
  `RefuseAsync(…, Fenced, by)`, log once, reply `Fenced`; else `BookAsync(…, by)`. `Program.cs` of the service host
  passes `Console.Out` to `Create`. `PostgresLedgerStore` has no unit test (Ruling 16).
- [ ] **Step 4: Run the Rules tests and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The ledger and the saving refuse a booking or save from a cell server that is not current".

### Task 3: the fences reach the modules

**Files:**
- Modify: `src/Gametest.ServiceHost/WorldHost.cs` (`world.map`), `src/Gametest.ServiceHost/ServiceEndpoints.cs`
- Create: `src/Gametest.Rules/Services/FenceFeed.cs`
- Test: create `tests/Gametest.Rules.Tests/Services/FenceFeedTests.cs`; modify
  `tests/Gametest.Rules.Tests/Services/WorldHostClockTests.cs` (or a new `WorldHostMapTests.cs` beside it)

**Interfaces:**
- Consumes: `IFenceKeeper`, `FenceBook.Take`, `Subjects.WorldMap`.
- Produces:
  - `WorldHost.MapAnswer()` → `byte[]`: `Codec.EncodeInternal(registry.Map)`; `world.map` requests (`Kind.Map` in the
    queue) are answered with it on their reply subject.
  - `public static class FenceFeed { public static IReadOnlyList<string> Take(IReadOnlyList<IFenceKeeper> keepers,
    byte[] data, ISet<string> said) }` — decodes a `PartitionChanged` or a bare `PartitionMap`; for each keeper,
    `Fences.Take(map)`; returns the line `<FenceName>: fencing numbers from the map of version <v>, <k> cell servers`
    for each keeper not yet in `said` (and adds it). Undecodable data returns none and takes nothing.
  - `ServiceEndpoints.RunAsync`: when any module is an `IFenceKeeper`, it subscribes `partition.changed` and, in the
    background, requests `world.map` (1 s timeout) once a second until one answer is taken; both go through `FenceFeed`.

- [ ] **Step 1: Write the failing tests.**
  - `FenceFeedTests`: a `PartitionChanged` whose map has `ServerFence(1, 5, 5, true)` fed to an economy and a saving
    module makes both refuse (1, 5) and returns two lines (`ledger: fencing numbers from the map of version 3, 1 cell
    servers`, the same for `saving`); fed again, it returns none; a bare `PartitionMap` is taken the same way;
    `[1, 2, 3]` takes nothing and returns none.
  - `WorldHostMapTests.TheMapAnswerIsTheRegistrysMap`: after `host.Register(1, 1)` and `host.Register(2, 2)`, decoding
    `MapAnswer()` gives a map whose `Servers` are (1, 1, 1, false) and (2, 2, 2, false), equal to the registry's.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~FenceFeed|FullyQualifiedName~WorldHostMap"`.
- [ ] **Step 3: Implement.** The world module's subscription is `world.>` already; add `Subjects.WorldMap => Kind.Map`.
- [ ] **Step 4: Run all tests and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The economy and the saving take each cell server's fencing number from the world module's maps".

### Task 4: the cell server stamps its bookings and stops when refused

**Files:**
- Modify: `src/Gametest.CellServer/CellHost.cs`
- Test: none new (the cell host has no unit tests; `FenceBook.StopLine` is tested in Task 1; the bot check proves the
  rest)

**Interfaces:**
- Consumes: `BookRequest.Server/Fence`, `BookOutcome.Fenced`, `SaveReply.Fenced`, `FenceBook.StopLine`.
- Changes:
  - `SendBookingsAsync` sends `booking with { Server = server, Fence = fence }` (stamped at each send, the outbox keeps
    the unstamped request).
  - `TakeLedgerReplies`: a reply with outcome `Fenced` logs `FenceBook.StopLine(server, fence, "ledger", reply.Key)`
    once and calls a new private `Stop()` (the `Replaced` branch of `TakeVerdict` moves into it: `hold.Drop()`,
    `replaced = true`). `TurnAsync` returns right after `TakeLedgerReplies` when `replaced`.
  - `SaveAsync`: a reply with `Fenced` logs `FenceBook.StopLine(server, fence, "saving", null)` and calls `Stop()`;
    it then sends no save, and `TurnAsync` returns right after it when `replaced`.
- [ ] **Step 1: Implement** the three changes.
- [ ] **Step 2: Run all tests and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 3: Commit** "A cell server stamps its number on every booking, and stops when the ledger or the saving refuses it".

**The controller then, not an implementer** (on the AI's own isolated network, never while the owner plays):
- runs the bot check, small form. Expected green, and: the service host logs `ledger: fencing numbers from the map of
  version <v>, 2 cell servers` and the same for `saving`; every line of batch 24's run as before (measurement 6 ≤ 5 s,
  `saved: 30 of 30`, the ledger `holds`, transfers ≥ 200); after the freeze, cellserver-1 logs `it stops` (the verdict's
  line or the ledger's) and registers again. If the economy logs `ledger: refused a booking of cell server 1: …` the
  fence was met already; either way green;
- runs the full form once, and once with `RESTART_ECONOMY=1`: `module-economy` logs the fencing line again after its
  restart (from `world.map`, or from the next map); green;
- with the cluster of this PR (`tools/cluster.sh`, small form, its default preset), runs
  `tools/freeze-cell-server.sh` against it for 10 s: expected `cell server 1 is silent` and, after it wakes, either the
  economy's `refused a booking … fencing number … is old` with cellserver-1's `the ledger refused … it stops`, or only
  `was replaced …; it stops` (the verdict came first; the bots put nothing down in a fall before PR 25.2); it records
  which;
- runs the standing fault `drill/23-fencing-unchecked` locally if the weekly tools allow: still `caught by botcheck`;
- draws the two-close frames: byte-identical; checks Sonar's new-code coverage (Ruling 16);
- opens PR 25.1 with the body below.

**The PR body opens with:**

Nothing to play: the refusal is in the ledger and the saving, and the bot check puts it to the test from PR 25.2. What
the owner can start and read off:

1. *Given* this pull request's code, *when* I start the bot check (`tools/bot-check.sh`) and it ends, *then* every
   line reads as in batch 24, and the last line is `bot check: green`: the fence refuses nothing a running server sends.
2. *Given* the cluster of this pull request (`tools/cluster.sh <this pull request>`), *when* I run
   `tools/freeze-cell-server.sh <this pull request> 1 10`, *then* the lines it prints include `cell server 1 is silent`
   and, after it wakes, a line with `fencing number` and `it stops`: the woken server stopped itself.

Reply form, pasted as a comment:

```
1. holds / does not hold: …
2. holds / does not hold: …
```

Below the sentences: the bot check's lines, the table of the AI's first figures labelled as the AI's first, the
Rulings, and "No locked path; nothing to approve."

---

## PR 25.2: measurement 5 — a woken server books nothing (`batch25/pr2-measure5`)

### Task 5: a carrier in a fall puts its crate down; hand-overs with crates (bots, pure)

**Files:**
- Modify: `src/Gametest.Rules/BotCheck/CrateSchedule.cs`, `src/Gametest.Rules/BotCheck/BotTally.cs`,
  `src/Gametest.Rules/BotCheck/OwnershipCounts.cs` (`BotRecord`)
- Test: modify `tests/Gametest.Rules.Tests/BotCheck/BotTallyTests.cs`

**Interfaces:**
- Produces:
  - `CrateSchedule.FallPutDownAfter` = `TimeSpan.FromSeconds(1)` (the AI's first figure of 20 December 2026).
  - `BotTally.Actions(now, next)`: when the bot is not a lamp bot, carries a crate, has had a world state, and none for
    `FallPutDownAfter` or longer, it adds one `PutDown(0)` (counted in `PutDowns`) and none more until a world state
    comes again.
  - `BotTally.HandOversCarrying` — the hand-overs it counted while its carried list was not empty.
  - `BotRecord.HandOversCarrying` (`init`, default 0); `ToLine` writes `"handOversCarrying":<n>` after `"handOvers"`;
    `ParseLine` reads it, 0 when absent; it takes part in `Equals`.
- [ ] **Step 1: Write the failing tests** (`BotTallyTests`, with the existing helpers for welcome, world states and
  backpacks):
  - `ACarrierInAFallPutsItsCrateDownOnce`: a crate bot carrying crate 3 whose last world state was at 20.0 s sends no
    action at 20.9 s, one `PutDown(0)` at 21.0 s, none at 22 s; after a world state at 28 s and another gap from 30 s,
    one more at 31 s; `PutDowns` counts both.
  - `ABotCarryingNothingPutsNothingDownInAFall`, `ALampBotPutsNothingDownInAFall`, `NoPutDownBeforeTheFirstWorldState`.
  - `AHandOverWhileCarryingIsCounted`: two hand-overs, the second after a `BackpackNow` with crate 3, give
    `HandOversCarrying` 1 of `HandOvers` 2.
  - `TheRecordLineCarriesTheHandOversCarrying`: `ParseLine(ToLine(record))` keeps 4; a line without the field reads 0.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter FullyQualifiedName~BotTally`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all tests and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "A bot carrying a crate tries to put it down in a fall, and counts the hand-overs it made carrying".

### Task 6: measurement 5 and measurement 4's crates in the verdict (pure)

**Files:**
- Create: `src/Gametest.Rules/BotCheck/MeasurementFive.cs`
- Modify: `src/Gametest.Rules/BotCheck/Verdict.cs` (`Figures`, `Lines`, `IsGreen`, `Reasons`)
- Test: create `tests/Gametest.Rules.Tests/BotCheck/MeasurementFiveTests.cs`; modify
  `tests/Gametest.Rules.Tests/BotCheck/VerdictTests.cs`

**Interfaces:**
- Produces:
  - `public sealed record FencedRow(int Server, long Fence, DateTimeOffset At)`.
  - `public sealed record MeasurementFive(int Server, int Sent, int Booked, int SavesTaken)` with
    `public static MeasurementFive Of(int server, DateTimeOffset frozenAt, long registeredNow, IReadOnlyList<FencedRow>
    booked, IReadOnlyList<FencedRow> refused, IReadOnlyList<FencedRow> saves)` — a row is the woken server's when its
    `Server` is `server`, its `Fence` is below `registeredNow`, and its `At` is at or after `frozenAt +
    Registry.ReplaceAfter`; `Booked` counts such rows of `booked`, `Sent` those of `booked` and `refused` together,
    `SavesTaken` those of `saves`.
  - `Figures` gains `int HandOversCarrying = 0`.
  - `Verdict.Lines(…, MeasurementSix? six = null, MeasurementFive? five = null)` and `IsGreen` the same; after the six
    line: `bot check: measurement 4: <c> of <h> hand-overs carried crates`, and, when `five` is given, `bot check:
    measurement 5: cell server <n> frozen; woken after it was replaced, it sent <s> bookings, <b> booked; <v> saves
    taken`.
  - New reasons: `no hand-over carried a crate` (when `HandOvers > 0`, `ledger.ThingsPickedUp > 0` and
    `HandOversCarrying == 0`); `stale bookings <b>` (b > 0); `stale saves <v>` (v > 0); `measurement 5: the woken server
    sent nothing, so the fence was not put to the test` (s == 0).
- [ ] **Step 1: Write the failing tests.**
  - `MeasurementFiveTests` (frozen at 20:00:20, registered now 40, server 1):
    - `OnlyTheWokenServersOldNumbersAfterTheReplacementCount`: refused rows (1, 7, 20:00:28), (1, 7, 20:00:28.1),
      (2, 7, 20:00:28), (1, 40, 20:00:30), (1, 7, 20:00:22.9) give `Sent` 2, `Booked` 0.
    - `ABookedRowOfTheWokenServerCounts`: a booked row (1, 7, 20:00:28) gives `Booked` 1 and `Sent` 1.
    - `ARowBeforeTheReplacementDoesNotCount`: a booked row (1, 7, 20:00:21) (in flight at the freeze) gives 0 and 0.
    - `ASaveTakenFromTheWokenServerCounts`: a save row (1, 7, 20:00:28) gives `SavesTaken` 1.
  - `VerdictTests`:
    - `MeasurementFiveIsGreenWhenEverythingWasRefused`: `MeasurementFive(1, 3, 0, 0)` adds the line `bot check:
      measurement 5: cell server 1 frozen; woken after it was replaced, it sent 3 bookings, 0 booked; 0 saves taken`
      and keeps the run green.
    - `AStaleBookingIsRed` (`(1, 3, 1, 0)` → reason `stale bookings 1`), `AStaleSaveIsRed` (`stale saves 1`),
      `AWokenServerThatSentNothingIsRed` (`(1, 0, 0, 0)` → the "not put to the test" reason).
    - `MeasurementFourCountsTheHandOversWithCrates`: `HandOvers` 20, `HandOversCarrying` 6 gives `bot check:
      measurement 4: 6 of 20 hand-overs carried crates`, green; `HandOversCarrying` 0 with crates picked up is red with
      `no hand-over carried a crate`; with no crate picked up it is not.
    - Without `five`, no measurement 5 line and no measurement 5 reason (a run that froze nothing).
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~MeasurementFive|FullyQualifiedName~Verdict"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all tests and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "Measurement 5: the bot check is red if a woken server books or saves anything, or sends nothing".

### Task 7: the bot check reads the woken server's bookings and saves

**Files:**
- Modify: `src/Gametest.BotCheck/LedgerReader.cs`, `src/Gametest.BotCheck/SaveReader.cs`,
  `src/Gametest.BotCheck/HistoryReader.cs`, `src/Gametest.BotCheck/Program.cs`, `tools/bot-check.sh`
- Test: none new for the readers (PostgreSQL; Ruling 16); `BotOptionsTests` if the options are parsed there

**Interfaces:**
- Consumes: `MeasurementFive.Of`, `FencedRow`, `Verdict.Lines(…, five)`, `BotRecord.HandOversCarrying`.
- Produces:
  - `LedgerReader.FencedAsync(connectionString, ct)` → `(IReadOnlyList<FencedRow> Booked, IReadOnlyList<FencedRow>
    Refused)` from `ledger_transfers (server, fence, booked_at)` and `ledger_rejected (server, fence, at)`, server > 0.
  - `SaveReader.FencedAsync(…)` → `IReadOnlyList<FencedRow>` from `saved_players (server, fence, saved_at)`.
  - `HistoryReader.RegisteredAsync(connectionString, server, ct)` → `long?` from the registry's `servers.registered`.
  - `Program.cs`: new options `--frozen-server <n> --frozen-at <time>` (both or neither); with them it builds the
    `MeasurementFive` and passes it; `Figures.HandOversCarrying` is the records' sum. The usage line names them.
  - `tools/bot-check.sh`: records `frozen_at` (UTC, ms) right before `docker compose pause cellserver-1`; passes
    `--frozen-server 1 --frozen-at "$frozen_at"`; after the bots end, red `bot check: red: cellserver-1 did not stop
    after it woke` unless cellserver-1's log since the unpause has a line with `it stops`. The header comment says so.
- [ ] **Step 1: Implement.**
- [ ] **Step 2: Run all tests and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 3: Commit** "The bot check reads what the woken cell server sent, and judges measurements 4 and 5".

**The controller then, not an implementer:**
- runs the bot check, small form, three times. Expected green each time, and: `bot check: measurement 4: <c> of <h>
  hand-overs carried crates` with c ≥ 1; `bot check: measurement 5: cell server 1 frozen; woken after it was replaced,
  it sent <s> bookings, 0 booked; 0 saves taken` with s ≥ 1; the economy's `refused a booking of cell server 1:
  fencing number <f> is old`; cellserver-1's `it stops`; every earlier line as before. **If s is 0 in any run**, the
  controller stops at this PR and reports it (Ruling 9's red is then a real flake, not to be hidden);
- runs the full form once: the same two lines, green;
- runs once with Task 2's refusal switched off in a scratch copy (never committed: `Accepts` returning true): red with
  `stale bookings <b>` (b ≥ 1). This is the check seen going red; the output goes in the PR body;
- runs the standing faults it can locally (`drill/23-fencing-unchecked`, `drill/23-copied-by-handover-2`,
  `drill/24-bots-stand-still-2`): each still caught;
- draws the two-close frames: byte-identical; checks coverage;
- opens PR 25.2 with the body below.

**The PR body opens with "What the owner plays, and answers":**

1. *Given* this pull request's code, *when* I start the bot check (`tools/bot-check.sh`) and it ends, *then* it says
   `bot check: measurement 5: cell server 1 frozen; woken after it was replaced, it sent <s> bookings, 0 booked; 0 saves
   taken` with s at least 1, and the last line is `bot check: green`: I read in the bot check that a cell server woken
   up after it was replaced books nothing, and stops.
2. *Given* the same run, *then* it says `bot check: measurement 4: <c> of <h> hand-overs carried crates` with c at least
   1, and the ledger line ends `holds`: bots crossed the border with crates while a server was frozen, and the sum held.
3. *Given* the cluster of this pull request with `tools/play.ps1 <this pull request> -Preset kill-carry`, *when* I pick
   up the crate, run `tools/freeze-cell-server.sh <this pull request> 1 10`, and press G (put down) while the window
   stands still, *then* after the freeze I still carry the crate in both windows, and the script's lines include
   `refused a booking of cell server 1: fencing number … is old` or `was replaced …; it stops`.

Reply form, pasted as a comment:

```
1. holds / does not hold: …
2. holds / does not hold: …
3. holds / does not hold: …
The figures feel: … (a put-down tried after 1 s of standing still)
```

Below the sentences: the three runs' measurement 4 and 5 lines, the red run with the refusal switched off, the table of
the AI's first figures, the Rulings, and "No locked path; nothing to approve."

---

## PR 25.3: the claim in transit — a hand-over safe when its target is killed (`batch25/pr3-claim-in-transit`)

The owner was asked, for batch 24's residual (a player handed over to a cell server at the very moment it is killed
stands in no claim for about 2.5 s, until the giver's kept hand-over is sent again; `nowhere` red about one full-form
run in three to five), whether to (A) count it under measurement 6, (B) accept it, or (C) make the hand-over safe. This
PR is C, the AI's recommendation. It does not change the bot check, so it waits for nothing but the answer: A or B closes
it unmerged; C merges it (Rulings 12, 13).

### Task 8: the messages and the claims in transit (pure)

**Files:**
- Create: `src/Gametest.Rules/ClaimsInTransit.cs`
- Modify: `src/Gametest.Rules/Protocol/Internal.cs` (`InTransit`, `OwnedReport.Transit`, `OwnedReply.Taken`),
  `src/Gametest.Rules/KeptHandOvers.cs` (`InTransit()`), `src/Gametest.Rules/HandOverHold.cs` (`Targets`)
- Test: create `tests/Gametest.Rules.Tests/ClaimsInTransitTests.cs`; modify `CodecTests.cs`, `KeptHandOversTests.cs`,
  `HandOverHoldTests.cs`

**Interfaces:**
- Produces:
  - `[MessagePackObject] public sealed record InTransit([property: Key(0)] int PlayerId, [property: Key(1)] int Target)
    : IInternalMessage` — valid when both are > 0.
  - `OwnedReport`: `[Key(5)] public InTransit[] Transit { get; init; } = Transit ?? [];` (constructor parameter
    `InTransit[]? Transit = null` after `Number`); valid only if each entry is valid and no player is both in `Players`
    and in `Transit`.
  - `OwnedReply`: `[Key(4)] public int[] Taken { get; init; } = Taken ?? [];` (parameter `int[]? Taken = null`).
  - `public sealed record ClaimRelease(int Server, IReadOnlyList<int> Players)` — players to take out of `Server`'s claim.
  - `public sealed class ClaimsInTransit` (single-threaded, in the world module):
    - `IReadOnlyList<int> ClaimOf(int server, IReadOnlyList<int> players, IReadOnlyList<InTransit> transit)` — records
      the server's open transits (player → target), forgets its completed ones no longer listed, and returns, in
      order, `players` with every transit player not completed for this server.
    - `IReadOnlyList<ClaimRelease> ReleasesFor(int taker, IReadOnlyList<int> players)` — for each player of `players`
      with an open, not completed transit to `taker` from another server: one release per giver, givers and players in
      order. Changes nothing.
    - `void Commit(IReadOnlyList<ClaimRelease> releases)` — marks each (giver, player) completed.
    - `IReadOnlyList<int> TakenFrom(int giver, IReadOnlyList<InTransit> transit)` — the listed players already completed
      for `giver`, in order (for `OwnedReply.Taken`).
    - `void Forget(int server)` — a replaced server's transits and completions are dropped.
  - `KeptHandOvers.InTransit()` → `IReadOnlyList<InTransit>`, each kept player with its current target, in player order.
  - `HandOverHold.Targets` → `IReadOnlyList<InTransit>`, each held player with its target, in player order.

- [ ] **Step 1: Write the failing tests.**
  - `ClaimsInTransitTests`:
    - `AGiverKeepsClaimingAPlayerInTransit`: `ClaimOf(1, [4], [InTransit(7, 2)])` is [4, 7].
    - `TheTargetsClaimReleasesTheGiver`: after it, `ReleasesFor(2, [7, 9])` is [`ClaimRelease(1, [7])`]; after `Commit`,
      `ClaimOf(1, [4], [InTransit(7, 2)])` is [4] and `TakenFrom(1, [InTransit(7, 2)])` is [7].
    - `AnotherServersClaimReleasesNothing`: `ReleasesFor(3, [7])` is empty while the transit is to 2.
    - `ATargetThatFellIsReplacedByTheNextTarget`: after `ClaimOf(1, [], [InTransit(7, 2)])`, `Forget(2)`, then
      `ClaimOf(1, [], [InTransit(7, 3)])`: the claim is [7]; `ReleasesFor(2, [7])` is empty; `ReleasesFor(3, [7])` is
      [`ClaimRelease(1, [7])`].
    - `ATakerThatHandsOnBeforeTheGiversNextReportIsNeverTwice`: 1 → 2 committed; 2's `ClaimOf(2, [], [InTransit(7, 3)])`;
      1's late report `ClaimOf(1, [], [InTransit(7, 2)])` is [] (completed); `ReleasesFor(3, [7])` releases 2 only.
    - `APlayerHandedBackIsTheGiversOwnAgain`: 1 → 2 committed; 1's next report lists 7 as a member and no transit:
      `ClaimOf(1, [7], [])` is [7], and the completion is forgotten, so a later transit of 7 from 1 to 2 releases again.
    - `ReplayedThroughTheHistoryNoPlayerIsNowhereOrTwice`: rows written as Task 9's store would (giver [4, 7] at t;
      giver [4, 7] at t + 2.5 s while the target is replaced; release row [4] and taker [7] both at t + 2.6 s) given to
      `OwnershipCounts.Count` with a bot of player 7 from t − 5 s to t + 10 s: `Counts(0, 0, 0)`.
  - `CodecTests`: an `OwnedReport` with `Transit` [(7, 2)] and an `OwnedReply` with `Taken` [7] round trip; ones from
    before decode with empty lists; a report with 7 in both `Players` and `Transit` is not valid.
  - `KeptHandOversTests.InTransitListsEachKeptPlayerWithItsTarget` (also after `TargetsFell` moves one to a new target);
    `HandOverHoldTests.TargetsListsEachHeldPlayerWithItsTarget`.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter
  "FullyQualifiedName~ClaimsInTransit|FullyQualifiedName~Codec|FullyQualifiedName~KeptHandOvers|FullyQualifiedName~HandOverHold"`.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run all tests and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "A player in transit stays in the giver's claim until its target claims it".

### Task 9: the registry moves the claim in one transaction

**Files:**
- Modify: `src/Gametest.Rules/IRegistryStore.cs`, `src/Gametest.Rules/MemoryRegistryStore.cs`,
  `src/Gametest.ServiceHost/PostgresRegistryStore.cs`, `src/Gametest.ServiceHost/WorldHost.cs`
- Test: modify `tests/Gametest.Rules.Tests/MemoryRegistryStoreTests.cs`

**Interfaces:**
- Consumes: `ClaimsInTransit`, `ClaimRelease`, `OwnedReport.Transit`, `OwnedReply.Taken` (Task 8).
- Produces:
  - `IRegistryStore.WriteOwnedAsync(int server, long fence, long version, IReadOnlyList<int> players,
    IReadOnlyList<ClaimRelease> releases, CancellationToken cancellationToken)`; the old signature calls it with none.
    After the fence check of `server`, and in the same transaction, before the server's own rows: for each release
    whose server is not replaced, its players are deleted from its owned rows and one history row is appended for it
    with its remaining players (ordered), `fence` and `current_fence` both its current number, `replaced` false. A
    refused write writes no release either.
  - `WorldHost.HandleOwnedAsync`: on `Accepted`, `claim = transit.ClaimOf(...)`, `releases =
    transit.ReleasesFor(report.Server, report.Players)`, write; on success `transit.Commit(releases)`; the reply carries
    `Taken = transit.TakenFrom(report.Server, report.Transit)`. A server the registry replaces is `Forget`-ed.
- [ ] **Step 1: Write the failing tests** (`MemoryRegistryStoreTests`):
  - `AReleaseIsWrittenBeforeTheTakersClaim`: servers 1 and 2 current; 1 wrote [4, 7]; 2 writes [7] with
    `ClaimRelease(1, [7])`: the history's last two rows are server 1 [4] then server 2 [7], in `Seq` order, with server 1's
    fence its current number.
  - `ARefusedWriteReleasesNothing`: 2 writing under an old number with the same release returns false and leaves the
    history as it was.
  - `AReleaseOfAReplacedServerIsSkipped`: with 1 replaced, the write of 2 appends only its own row.
- [ ] **Step 2: Run them to see them fail.** `dotnet test tests/Gametest.Rules.Tests --filter FullyQualifiedName~MemoryRegistryStore`.
- [ ] **Step 3: Implement**, the PostgreSQL store as the memory one (no unit test, Ruling 16).
- [ ] **Step 4: Run all tests and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 5: Commit** "The world module moves a claim from giver to taker in the taker's own write".

### Task 10: the cell server reports its players in transit

**Files:**
- Modify: `src/Gametest.CellServer/CellHost.cs`

**Interfaces:**
- Consumes: `HandOverHold.Targets`, `KeptHandOvers.InTransit()`, `OwnedReport.Transit`, `OwnedReply.Taken`.
- Changes: `PublishReportAsync` sends `Transit` = the held players' targets and the kept players that are not members,
  without duplicates (a held player's own target wins), in player order; `ReportAsync` also reports when the transit
  list changed since the last report; `TakeReply` calls `kept.Forget(p)` for each `Taken` player. The hold still
  releases a hand-over only on an accepted report, which now lists the player in transit.
- [ ] **Step 1: Implement.**
- [ ] **Step 2: Run all tests and the strict build.** Expected: green, 0 warnings.
- [ ] **Step 3: Commit** "A cell server reports the players it is handing over, and forgets them once taken".

**The controller then, not an implementer:**
- runs the full form five times and the small form three times. Expected green every time with `nowhere 0`, and
  measurements 4, 5 and 6 as in PR 25.2. It counts, over all runs, the lines `handed over <id> to <n> again: cell server
  <m> fell` (the path this PR mends): when there is at least one, the run that had it is green; when there is none, the
  report says the path was not met in these runs;
- runs the standing faults it can locally: `drill/23-copied-by-handover-2` still caught (`twice`);
- draws the two-close frames: byte-identical; checks coverage;
- opens PR 25.3, based on PR 25.2, with the body below, and its first line after the sentences: "A leaf: batch 26 does
  not stack on this pull request. Close it if your answer is A or B."

**The PR body opens with:**

Nothing to play: the change is in who claims a player during a hand-over, and only the bot check sees it. What the owner
can start and read off:

1. *Given* this pull request's code, *when* I start the full form five times (`FORM=full tools/bot-check.sh`), *then*
   each ends `bot check: green` with `nowhere 0`: a player handed over at the moment its target is killed is never in
   no claim, and the 1 s limit is unchanged.

Reply form, pasted as a comment:

```
1. holds / does not hold: …
My answer on the residual: A / B / C
```

Below: the eight runs' first lines, the count of "again" hand-overs, the Rulings, and "No locked path; nothing to approve."

---

## Step D: the drill `drill/23-one-sided-transfer` — only once #75 and #76 are merged into `main`

The controller does this itself, and only when `gh pr view 75 --json state -q .state` and the same for 76 both say
`MERGED`. Until then it skips this step and says in the morning report: "drill/23-one-sided-transfer: waiting, #75 and
#76 are not merged". Nothing else waits for it.

- [ ] **D1: Make the branch from `main`.** `git fetch origin main`; `git switch -c drill/23-one-sided-transfer
  origin/main`.
- [ ] **D2: Plant the fault.** In `src/Gametest.Services.Economy/PostgresLedgerStore.cs` on that branch, the booking
  writes the giver's `ledger_entries` row and not the taker's (the second `InsertEntry` call is removed; nothing else
  changes). Commit "drill 23: a transfer that books one side only (planted fault, never merged)".
- [ ] **D3: Push the branch** (`git push -u origin drill/23-one-sided-transfer`; the AI's account may create a `drill/`
  branch, not change one). Never open a PR from it.
- [ ] **D4: Put it to its judge** from a clean checkout of the then-top chain branch: `tools/standing-fault.sh
  drill/23-one-sided-transfer botcheck "ledger one-sided transfers"`. Expected `drill/23-one-sided-transfer: caught by
  botcheck` (exit 0). If it reads "no longer applies" or "MISSED", the controller stops and reports; the branch is not
  changed again without the owner.
- [ ] **D5: Add its line** `drill/23-one-sided-transfer botcheck ledger one-sided transfers` to
  `tools/standing-faults.txt` (after `drill/23-copied-by-handover-2`) on the then-top open chain branch, as its own
  commit "The standing faults: a transfer that books one side only (drill row 23)", and name it in that PR's body.

---

## Questions only the owner can answer (for the morning report)

1. **A drill row for the ledger's fence (Ruling 15).** Today row 23's "the fencing number no longer checked" plants the
   fault in the registry only. (A) Yes: the AI creates `drill/25-ledger-fence-unchecked` (the economy's
   `FenceBook.Accepts` always true), caught by the bot check with `stale bookings`, once PR 25.2 is merged into `main`,
   and adds its line to `tools/standing-faults.txt` — the AI's recommendation, since measurement 5 is a new judge and the
   drill is how a judge is seen to go red; (B) no, the one red run in PR 25.2's body is enough.
2. **The residual of batch 24 (already asked; PR 25.3 waits for it).** (A) count it under measurement 6; (B) accept
   it; (C) make the hand-over safe — PR 25.3, the AI's recommendation: it removes the cause without loosening the 1 s
   check, and it is a leaf, so A or B costs only closing it.
3. **Measurement 5 red when the woken server sent nothing (Ruling 9).** (A) Red, as built — the AI's recommendation, as
   "duplicates refused 0" is; (B) a printed figure only.
