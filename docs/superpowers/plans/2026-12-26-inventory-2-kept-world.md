# A World That Is Kept (inventory, pull request 2) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** "I earn cells, close everything, start the same world again, and both windows have what they had."

**Architecture:** A named world is a folder on the development machine with PostgreSQL's own files in it, put into the cluster by an extra Compose file that is read only when a name is given. The three programs hear `WORLD` and then read back what they already write: the ledger as it is, the saves by player and by thing, and a new table with the hash of each window's key. Without a name nothing is read, asked or written that is not today.

**Tech Stack:** bash, Docker Compose, `postgres:17`, C#/.NET 10, NATS, MessagePack, Npgsql, xunit, Windows PowerShell 5.1.

**Spec:** `docs/superpowers/specs/2026-12-26-inventory-design.md`, "A world that is kept" (part 7), part 11 "Saved worlds", part 12 row 2.

## Global Constraints

- **Without a world name everything is as today**: same containers, same subjects asked, same log lines, `down -v` before each start. CI and the bot checks give no name.
- Locked paths are never edited: `.github/`, `.claude/`, any `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`, `sentences/`, `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`, `bank/`, `Directory.Build.*`, `.editorconfig`, `*.globalconfig`. `docs/game-concept.md` is not touched.
- `~/.local/bin/cluster.sh` and `~/.local/bin/remote-cluster.sh` are installed copies outside the repository. They are replaced only in Task 6, step 8, after the owner's yes to that.
- No cluster is started while one runs (`docker ps`), and the owner's are never touched. Heavy jobs go through `/home/fredrik/.cache/gametest-work/heavy CMD…`. No sudo, no new outside service. At most 12 pushes.
- Nothing personal is stored: no key, address, computer name or user name. A hash is never written in a log.
- Nothing is ever erased by a program: not a world, not one put aside, not a copy.
- New SQL goes only in `PostgresSaveStore.cs` and `PostgresLedgerStore.cs`: the locked `ci.yml` leaves those files out of the coverage by name, and a new file would need a change there.
- Code, comments, tests and commits in English; dates in full; no names of AI models. Commits end with `Co-Authored-By: Claude Code <noreply@anthropic.com>`.

## Review Focus

1. The stop comes in the middle of something (a booking, the making of a world, the putting aside): the next start opens the world as it was before or after that thing, never half. *Tasks 1 and 4.*
2. Two start at once, or a killed script has left its database running: the second is told "busy: …" and touches nothing. PostgreSQL does not protect a folder shared by two containers (tried on 26 December 2026: the second was let in). *Task 1.*
3. The saving service is slow or silent when a window comes in: no one is let in as a stranger to their own goods, and nothing is booked to a player whose hash is not kept. *Task 2.*
4. One lay down when everything was closed: it is not a way home with the ore. *Task 3.*
5. The second window comes in with a lower number than the first: the first window does not say that the second never joined. *Task 2.*

## What there is after a restart

| Kept | From where |
|---|---|
| Cells, ore, the buyer's purse and price, the order and its pay | the ledger, as today |
| Things carried, in the locker, in the vault | the ledger |
| Things and backpacks on the ground, with their places | the ledger |
| The silo: steps done, the lock, the ore left, an open door | the saved silo row, now asked for by thing |
| Who each window is | **new:** the hash of its key |
| What is worn and in which hand | the saved player's row, **new:** read when one joins |
| The charge of a lamp or tool | the ledger, less at most 5 s of use |

| Not kept | What one sees |
|---|---|
| Where one stood | in town, as the spec says, also for one who stood far out with ore. **Changed by step E6** (`2026-12-26-log-out.md`): with `"logOut": true`, as in `evening`, one stands where one stood |
| The wear of the suit and the body | whole again; with `"logOut": true` as they were for one who closed out of town, and whole for one in town: a town mends (the owner, 27 December 2026) |
| One who lay down | awake in town at once; the backpack lies where one fell |
| A half-done step | begins over; done steps stay done |
| Alarms, the safe run, footprints, who had seen whom | gone |
| The clock and the weather | 17:10, as always |
| The taker of an order, when away for more than 5 minutes | the order hangs there again, as today |

The silo and the order are not filled anew: on evening two there is nothing new to earn until pull request 7 brings the day's turn. A window without a key (the bots, the smoke run) is a new player each time.

**A stop in the middle of a booking.** Not yet received: it never happened. In its transaction: PostgreSQL rolls it back at the next start (tried with `docker kill` in an open transaction of 3 million rows: 0.5 s, the finished ones kept, the cut one gone). Finished but not answered: it happened, and the answer is read from the ledger at the next start. Ore lifted from the silo is booked first and the silo row written after: a stop between them shows the ore in the silo again, and the second booking of it is refused as a duplicate, so nothing is minted.

## File Structure

| File | Is responsible for |
|---|---|
| `tools/kept-world.sh` (new) | The world's folder: names, lock, refusals, make, put aside, copy, the lines the owner reads |
| `cluster/compose.world.yml` (new) | The database's folder and `WORLD` for the programs. Never called `compose.override.yml`: CI runs a bare `docker compose up` in that folder |
| `cluster/world-form` (new) | One number: how things are written. Now `1` |
| `src/Gametest.Rules/Persons.cs` | Who is who, now also from disk |
| `src/Gametest.Rules/Saving/RepeatedAsks.cs` (new) | Asks again until answered; no clock and no network of its own |
| `src/Gametest.Rules/People/Cell.WearAgain.cs` (new) | Puts what was worn back on, when the ledger says it is carried |

On the machine, under `~/.local/share/gametest/worlds/` (mode 700):

```
kept/<name>/world        name, form, preset, begun, last, evenings, pull-request, commit; one "key value" a line
kept/<name>/data/        PostgreSQL's files, owned by the user, so that no sudo is needed
aside/<name>-<date>[-2]  put aside with -New
copies/<name>-form<N>-<date>   taken before a build that writes differently
making/                  half-made; emptied by the next start
.lock
```

---

### Task 1: The world's folder and its way into the cluster

**Files:**
- Create: `tools/kept-world.sh`, `tools/kept-world.test.sh`, `cluster/compose.world.yml`, `cluster/world-form`
- Modify: `tools/cluster.sh`, `tools/publish-cluster.sh`
- Test: `tools/kept-world.test.sh`, `tools/cluster.test.sh`, `tools/publish-cluster.test.sh`

**Interfaces:**
- Produces: `WORLD=<name> [WORLD_NEW=1] tools/cluster.sh <pull-request> [preset]`; the programs get a non-empty environment variable `WORLD`.
- `kept-world.sh` is sourced by `cluster.sh` from its own folder, and only when `WORLD` is set. Functions: `kept_check_name`, `kept_lock`, `kept_open <build-dir> <pr> <sha> <preset-or-empty> <new 0|1>` (sets `kept_preset`; refuses, touching nothing), `kept_ready` (makes, puts aside, copies, writes `world`; exports `WORLD`, `WORLD_DATA`, `WORLD_USER`).
- Test hooks: `KEPT_WORLDS` (the folder), `KEPT_TODAY` (`YYYY-MM-DD`), `KEPT_FREE_MB`.

**The words, exactly.** Refusals go to standard error, and nothing is changed. A line with "busy:" goes to standard output, as today's.

| When | Line |
|---|---|
| First start | `a new world, "fjord"` |
| Later | `"fjord", day 4, 3 evenings, last played 29 December 2026` (`1 evening`) |
| `WORLD_NEW`, and it exists | `"fjord" is put aside as fjord-2026-12-30, and a new one begins` |
| More than three put aside | `4 worlds are put aside, 612 MB in all; ask to have old ones cleared away` |
| Before a new form | `"fjord" is copied first, as fjord-form1-2026-12-30: this build writes things in another way` |
| Name not `^[a-z0-9][a-z0-9-]{0,31}$` | `a world's name is a-z, 0-9 and -, at most 32 signs, such as fjord; '<X>' is not` |
| `WORLD_NEW` without `WORLD` | `WORLD_NEW needs WORLD` |
| `FORM=full` | `a kept world runs only in the small form` |
| No `compose.world.yml` or `world-form` in the build | `the build of pull request #150 is from before worlds could be kept: use a later one, or play without -World` |
| The world's form is higher | `"fjord" was last played with pull request #160: use that or a later one, or -New` |
| `world` missing or unreadable, or `data` missing | `the world "fjord" cannot be read (<folder>): it is left as it is` |
| Another preset is asked for | `"fjord" is a world of the preset evening: play it without -Preset, or begin a new one with -New` |
| Too little room | `too little room for "fjord": 640 MB free, 1024 needed` |
| The lock is held | `busy: a kept world is open on this machine; wait until it has stopped, then start again` |
| A container has the folder | `busy: the database of "fjord" is still running (<container>); wait until it has stopped, then start again` |

**Values.**
- Day = today − `begun` + 1. Evenings = the number of dates it has been played, before this start; `evenings` grows by one when `last` is not today. Dates from `date +%F`.
- Preset: a new world takes the one given, else (`WORLD_NEW`) the old world's, else `evening`. The rest of `cluster.sh` gets `kept_preset`, so today's check that the build has it still holds.
- Room: 1024 MB free in the worlds' folder; when a copy is to be taken, the size of `data` more. (A new world is 46 MB; 142 MB was the most it grew to in the trial.)
- `WORLD_NEW` passes over the three refusals about what is in the old world (its form, its preset, its unreadable file): it is moved aside as it is, so `-New` is always a way on. The locks and the room hold for it too. An unreadable one gives the new world the preset `evening`.
- `LEDGER_TRIAL` is emptied for a named world: the trial's bookings are not to stay in it.

**Order.** Name → form → build → lock (`flock -n`, held by the open descriptor until `cluster.sh` and all it started have ended) → today's busy check → the container check (`docker ps -q --filter volume=<data>`) → every other refusal → only now `kept_ready`: empty `making/`; make the new world whole in `making/` (`docker compose -f compose.yml -f compose.world.yml run --rm --no-deps --entrypoint docker-ensure-initdb.sh postgres`); move the old one aside; move the new one in. A database is never made in its final folder: a half-made one refuses for ever ("exists but is not empty"). `world` is written to a temporary name, synced and moved, before the start, so a stop needs nothing done afterwards.

`compose.world.yml`:

```yaml
# Read only when a world is named (tools/cluster.sh with WORLD): the database lies in a folder that is kept.
services:
  postgres:
    user: ${WORLD_USER:?}
    # A clean stop took 0.3 s; the time is for a slow disk.
    stop_grace_period: 60s
    volumes:
      - type: bind
        source: ${WORLD_DATA:?}
        target: /var/lib/postgresql/data
        bind:
          create_host_path: false
    command: ["postgres", "-c", "listen_addresses=127.0.0.1", "-c", "max_wal_size=128MB", "-c", "min_wal_size=32MB"]
  servicehost:
    environment:
      WORLD: ${WORLD:?}
  gateway:
    environment:
      WORLD: ${WORLD:?}
  cellserver-1:
    environment:
      WORLD: ${WORLD:?}
  cellserver-2:
    environment:
      WORLD: ${WORLD:?}
```

`docker compose down -v` does not remove a bind mount, so today's `down -v` lines stay as they are, also in `remote-cluster.sh`, which knows only `compose.yml`.

- [ ] **Step 1: Write the failing tests** in `tools/kept-world.test.sh`, in the form of `tools/cluster.test.sh` (stub `gh` and `docker`; the stub `docker` makes `PG_VERSION` in `$WORLD_DATA` when it sees `docker-ensure-initdb.sh`, and logs its arguments). One `check` each:
  - `a first start says a new world, and makes it` (the line; `data/PG_VERSION`; `form 1`, `preset evening`, `evenings 1`, `pull-request 5`)
  - `the fourth day says day 4, 3 evenings, last played 29 December 2026` (starts with `KEPT_TODAY` 2026-12-27, -28, -29, and -30)
  - `two starts on one day are one evening`
  - `-New puts the old one aside whole, and the new one has the old one's preset`; `a second on the same day is put aside as -2`
  - `four put aside are all there, and one line says so`
  - `each refusal says its line, exits 1 and leaves the folder as it was` (one per refusal of the table; compare `find … -printf '%P %s %T@\n'` before and after, without `.lock`; no `docker compose` in the log)
  - `-New puts aside a world of a newer form, of another preset, and one that cannot be read`
  - `a held lock is busy` and `a container with the folder is busy`
  - `a start that dies while the world is made leaves no world, and the next start makes it` (the stub `docker` exits 1 once)
  - `a start that dies between putting aside and moving in loses nothing` (`aside/` holds the old one; the next start says a new world)
  - `a higher form copies first and then writes the new number`; `a copy that fails leaves the world with its old form` (stub `cp` on `PATH` exits 1)
  - `the file of the world holds only its eight keys`
- [ ] **Step 2: Run them.** `bash tools/kept-world.test.sh`. Expected: every line `FAIL`.
- [ ] **Step 3: Add to `tools/cluster.test.sh`:** `without a name the calls to docker are as before` (the whole log equals `docker compose -f compose.yml down -v` and `docker compose -f compose.yml up --remove-orphans`, and `KEPT_WORLDS` is not made); `with a name both files are read` (`-f compose.yml -f compose.world.yml` in both); `the line that says how to start again names the world, without WORLD_NEW`; `without kept-world.sh beside it, a named world is refused` (`kept-world.sh is not beside cluster.sh; install it too`). **To `tools/publish-cluster.test.sh`:** `the world's compose file and form are published`. Run both; the new ones fail.
- [ ] **Step 4: Implement** the four files and the two changes. In `cluster.sh` the name is dealt with before the preset check, and the Compose files become an array.
- [ ] **Step 5: Run the three test scripts, and `shellcheck tools/kept-world.sh tools/cluster.sh` if it is installed.** Expected: only `ok`.
- [ ] **Step 6: Commit** by path: `A named world is a folder of its own, and the cluster can be started on it`.

---

### Task 2: The windows are known again

**Files:**
- Modify: `src/Gametest.Rules/Persons.cs`, `src/Gametest.Rules/Protocol/Subjects.cs`, `src/Gametest.Rules/Protocol/Saving.cs`, `src/Gametest.Rules/Saving/ISaveStore.cs`, `src/Gametest.Rules/Saving/MemorySaveStore.cs`, `src/Gametest.Services.Saving/PostgresSaveStore.cs`, `src/Gametest.Services.Saving/SavingModule.cs`, `src/Gametest.ServiceHost/ServiceEndpoints.cs`, `src/Gametest.Gateway/GatewayHost.cs`, `src/Gametest.Gateway/Program.cs`, `src/Gametest.Rules/SecondWindow.cs`, `client/Match.cs`
- Test: `tests/Gametest.Rules.Tests/PersonsTests.cs`, `tests/Gametest.Rules.Tests/SecondWindowTests.cs`, `tests/Gametest.Rules.Tests/Saving/KnownPersonsTests.cs` (new), `tests/Gametest.Rules.Tests/Protocol/SavingCodecTests.cs`, `tests/Gametest.Services.Tests/GatewayKeepsTests.cs` (new)

**Interfaces** (records are `[MessagePackObject]` with keys in this order, and `IInternalMessage`):

```csharp
public sealed record KnownPerson(byte[] KeyHash, int PlayerId);          // valid: 32 bytes, PlayerId >= 1
public sealed record PersonsRequest;
public sealed record PersonsReply(KnownPerson[] Persons, int HighestPlayer); // the highest number of any person or saved player
public sealed record RememberReply(int PlayerId, bool Kept);             // the request is a KnownPerson
public sealed record LoadPlayersRequest(int[] PlayerIds);                // none = all
public sealed record LoadPlayersReply(int[] Asked, SavedPlayer[] Players);

// Subjects
SavingPersons = "service.saving.persons"; SavingRemember = "service.saving.remember"; SavingLoadPlayers = "service.saving.loadplayers";

// ISaveStore
Task<PersonsReply> LoadPersonsAsync(CancellationToken cancellationToken);
Task<bool> RememberAsync(KnownPerson person, CancellationToken cancellationToken); // true also when just that was kept before
Task<IReadOnlyList<SavedRow>> LoadPlayersAsync(IReadOnlyList<int> playerIds, CancellationToken cancellationToken);

// Persons
public void Know(PersonsReply kept);
public KnownPerson? ToRemember(int playerId);  // null without a key, or when it is kept already
public void Remembered(int playerId);

// GatewayHost: one more parameter, last
bool keepsWorld = false
// SecondWindow, in place of HighestAtWelcome and HasJoined(int?, …)
public static bool HasJoined(IReadOnlySet<int>? thereAtWelcome, IEnumerable<int> othersPresent);
```

The table, in `PostgresSaveStore`'s schema (it is made for every world, and stays empty without a name):
`CREATE TABLE IF NOT EXISTS persons (key_hash bytea PRIMARY KEY CHECK (octet_length(key_hash) = 32), player int NOT NULL UNIQUE);` No date, no address, no name.

**Behaviour with `keepsWorld`:** `NumberPlayersAsync` asks for the persons too, once a second until answered, before it listens. For a window whose `ToRemember` is not null, `AskWhereToJoinAsync` first asks `SavingRemember` (3 times, 2 s each, as the join); without `Kept` the join is not asked and the window is let go with today's words. The answer goes to the loop with the join's, and only the loop calls `Remembered`. Without `keepsWorld` neither subject is asked.

`HighestPlayer` is there because a window without a key can have a saved row and nothing in the ledger: its number must not be given to someone else, who would then wear or lie as the stranger did.

- [ ] **Step 1: Write the failing tests.**

```csharp
// PersonsTests
[Fact]
public void OneKnownFromDiskIsTheSamePlayerAndDoesNotWait()
{
    persons.Know(new PersonsReply([new KnownPerson(SHA256.HashData(Two), 1), new KnownPerson(SHA256.HashData(One), 2)], 4));

    Assert.Equal((2, true, 0L, false), persons.Come(One, 0));   // today: KeyNotFoundException, for it has never left
    Assert.Equal((2, true, Persons.QuietMs, true), persons.Come(One, 10));
    Assert.Equal((5, false, 0L, false), persons.Come([], 0));   // above the highest of the saves
    Assert.Null(persons.ToRemember(2));
}

[Fact]
public void ANewPersonIsToBeRememberedUntilItIs()
{
    persons.Come(One, 0);
    persons.Come([], 0);
    Assert.Equal(SHA256.HashData(One), persons.ToRemember(1)!.KeyHash);
    Assert.Null(persons.ToRemember(2));
    persons.Remembered(1);
    Assert.Null(persons.ToRemember(1));
}

// SecondWindowTests
[Fact]
public void ASecondWindowWithALowerNumberHasJoined()
{
    Assert.True(SecondWindow.HasJoined(new HashSet<int> { 2, 7 }, [7, 1]));
    Assert.False(SecondWindow.HasJoined(new HashSet<int> { 2, 7 }, [7]));
    Assert.False(SecondWindow.HasJoined(null, [1]));
}
```

  `KnownPersonsTests`, through `SavingModule` over `MemorySaveStore`: `APersonIsKeptAndGivenBack`; `TheSameTwiceIsKept` (true, true, one person); `ANumberThatAnotherHasIsNotKept` and `AKeyThatHasAnotherNumberIsNotKept` (false, and the first stands); `TheHighestIsOfPersonsAndSaves`; `PlayersAreLoadedWhicheverServerSavedThem`; `NoNumbersLoadsAll`. `SavingCodecTests`: each record goes round, and a hash of 31 bytes is not valid.

  `GatewayKeepsTests`, on the `Cluster` of `GatewayLeavesTests` (moved to a file of its own so that both use it; its two tests stay as they are): `NothingIsAskedOfTheSavingWithoutAName` (no subject beginning `service.saving.`); `NoOneIsLetInBeforeThePersonsAreRead` (the first answer is withheld; the port does not answer until it comes); `ANewWindowIsRememberedBeforeItsJoinIsAsked` (order of the subjects); `AWindowThatCannotBeRememberedIsLetGoAndNeverJoins` (`Kept` false three times; `Asked` is 0); `NoLogLineHasTheHash` (the whole log holds neither the key nor its hash in hex or base64).
- [ ] **Step 2: Run.** `/home/fredrik/.cache/gametest-work/heavy dotnet test tests/Gametest.Rules.Tests --filter "PersonsTests|SecondWindowTests|KnownPersonsTests|SavingCodecTests"` and the same with `tests/Gametest.Services.Tests --filter Gateway`. Expected: they do not build, for want of the names above.
- [ ] **Step 3: Implement.** `Program.cs`: `keepsWorld = WORLD is not empty`. `Match.cs`: the set is its own number and `others.Keys` at the Welcome.
- [ ] **Step 4: Run both again, then both projects whole.** Expected: PASS, with none changed but those named.
- [ ] **Step 5: Commit** by path: `A window is known again after a night, by the hash of its key`.

---

### Task 3: Worn again, the silo as it was, and no way home lying down

**Files:**
- Create: `src/Gametest.Rules/People/Cell.WearAgain.cs`, `src/Gametest.Rules/Saving/RepeatedAsks.cs`
- Modify: `src/Gametest.Rules/Cell.cs` (`TakeThings` calls it), `src/Gametest.Rules/World.cs`, `src/Gametest.Rules/Saving/Saves.cs`, `src/Gametest.CellServer/CellHost.cs`, `src/Gametest.CellServer/Program.cs`, `src/Gametest.ServiceHost/WorldHost.cs`, `src/Gametest.ServiceHost/Program.cs`
- Test: `tests/Gametest.Rules.Tests/Saving/WearAgainTests.cs`, `RepeatedAsksTests.cs`, `SavesTests.cs`, `tests/Gametest.Rules.Tests/WorldTests.cs`, `tests/Gametest.Services.Tests/CellHostKeepsTests.cs` (new)

**Interfaces:**
- Consumes: `LoadPlayersRequest/Reply`, `Subjects.SavingLoadPlayers`, `LoadThingRequest/Reply` (exists).
- Produces:

```csharp
// Asks at once, and again every so many turns, until each is answered.
public sealed class RepeatedAsks(uint everyTurns)
{
    public void Want(int id);
    public IReadOnlyList<int> Due(uint turn);
    public bool Answered(int id);      // whether it was waited for
    public void Forget(int id);
    public bool Any { get; }
}

public void WearAgain(int playerId, HandOver saved);                  // Cell
public void Resume(IReadOnlyList<SavedPlayer> saved);                 // World
public static bool TakesSiloOf(int from, int server, bool keepsWorld); // Saves: false for its own rows in a kept world
public bool KeepsWorld { get; init; }                                 // CellHost, WorldHost
```

**Rules, all only with `KeepsWorld`:**
1. **Worn again.** When a player joins, the cell server asks for its saved row (every 10 turns until answered). `WearAgain` keeps the places until the first ledger answer asked for in the join's turn or later, puts on each thing that the ledger then says is carried, and forgets the rest. A thing is put on only when its kind goes there (`GearPlaces.Goes`), the place is free, and it still lies in the backpack with no move begun. `TakeThings` returns that player's `BackpackNow` with the new `Places`. It takes no time and makes no booking.
2. **Saved at once** also in the turn when a move of gear ends, when one wakes, and before one leaves; else every 5 s, as today. The demand for a fresh verdict holds for these too.
3. **The silo.** The owner of its place asks for the row by the silo's thing id at its first turn (every 10 turns until answered), since last evening's row may have been written by the other server. Until then it saves no silo. The silo in the answer about its *own* rows is passed over. A takeover from a fallen server during the evening goes as today.
4. **Those who lay down.** Before its loop, the world module asks for all saved players until answered, and `World.Resume` does `Saw(id, new LastSeen(State, Suit, Downed, CalledAt or the save's turn))` for each whose body is `Downed`, in a preset with the outpost and distress. When such a one joins, today's waking has long been due: its goods are booked to a backpack where it fell, and it stands in town. All others are left out, and so begin in town, whole.

- [ ] **Step 1: Write the failing tests.** `WearAgainTests` (on `OutpostWorld`, things from the player's locker):
  - `WhatWasWornIsWornAgain`: ledger says carried, saved places chest and right hand → `TakeThings` gives a `BackpackNow` with just those `Places`
  - `AThingTheLedgerDoesNotGiveIsNotWorn`
  - `AnAnswerAskedForBeforeTheJoinDoesNotPutAnythingOn`; the next one does
  - `TheSavedRowMayComeAfterTheLedger`
  - `ATakenPlaceAndAThingOnItsWayAreLeftAlone`
  - `APlaceTheKindDoesNotGoToIsPassedOver`, and `PlacesOfAnotherLengthThanTheThingsAreReadAsNone`
  - `ItIsDoneOnce`: taken off afterwards, the next answer does not put it on

  `RepeatedAsksTests`: due at once, not after 9 turns, due after 10, not after an answer; `Answered` is false the second time.

  `WorldTests`: `OneSavedLyingDownWakesAtOnceInTown` (`Resume`, `Join`, then `Cell.Join` with the reply and a ledger answer: the backpack is booked at the fall's place, the player stands at `DistressSignal.WakesAt`); `OneSavedStandingFarOutBeginsInTown`; `WithoutDistressNooneIsResumed`.

  `SavesTests`: `ItsOwnSiloIsPassedOverOnlyInAKeptWorld` (own/kept false; own/not kept true; other/kept true).

  `CellHostKeepsTests` (as `CellHostWakesTests`; the answers are put in the inbox by hand, since a silent connection never answers): `WithoutANameNoRowIsAskedForAtAJoin`; `ALeaverIsSavedBeforeItIsGone` (one `SaveRequest` with the player, before the cell forgets it); `NoSiloIsSavedBeforeItsRowHasCome`.
- [ ] **Step 2: Run** both projects with `--filter "WearAgain|RepeatedAsks|WorldTests|SavesTests|CellHostKeeps"`. Expected: they do not build.
- [ ] **Step 3: Implement.** The inbox gets one more reply channel of the same make as `loadThingReplies`.
- [ ] **Step 4: Run both projects whole.** Expected: PASS, with no older test changed.
- [ ] **Step 5: Commit** by path: `After a night one wears what one wore, and the silo is as it was left`.

---

### Task 4: Two evenings in one test, and a guard on how things are written

**Files:**
- Modify: `src/Gametest.Services.Economy/PostgresLedgerStore.cs`, `src/Gametest.Services.Saving/PostgresSaveStore.cs` (`Schema` becomes `public const`)
- Test: `tests/Gametest.Services.Tests/KeptWorldTests.cs`, `WorldFormTests.cs`, `KeptWorldPostgresTests.cs` (all new)

**Interfaces:** consumes Tasks 2 and 3. Produces the rule pull request 3 meets.

**When the form is raised.** `cluster/world-form` goes up by one in the pull request whose worlds an earlier build would read wrongly: a changed table, a field with a new meaning, a thing or account written in a new way. A field added at the end that an older build may pass over does not raise it. `WorldFormTests` fails when a table or a row changes, and says: `How things are written has changed. If an earlier build would read it wrongly, raise cluster/world-form and convert older worlds; then renew this value.`

- [ ] **Step 1: Write the tests.** `KeptWorldTests` (runs in CI): a helper `Evening(MemorySaveStore, MemoryLedgerStore)` that starts a gateway with `keepsWorld`, the world module and the saving module anew over the same two stores, and is stopped between.
  - `BothWindowsHaveWhatTheyHad`: evening 1, keys A and B get 1 and 2, and 90 000 and 45 000 Wh are booked to them; evening 2, **B comes first**: B is 2 with 45 000, A is 1 with 90 000
  - `ANewKeyOnTheSecondEveningIsAThirdPlayer`
  - `AStopAfterTheBookingAndBeforeItsAnswerIsBookedOnce`: the same key again on evening 2 is `Duplicate`, and the balance is as after one

  `WorldFormTests`: `TheFormIsOne` (reads `cluster/world-form`); `TheTablesAreThoseOfTheForm` (SHA-256 of the two schema texts, line breaks as `\n`); `ASavedSiloIsWrittenAsTheForm` and `ASavedPlayerIsWrittenAsTheForm` (the bytes of one with every field set against a hex constant; the older `DistressRow` in `KeysAndSavedRowsTests` stays).

  `KeptWorldPostgresTests` (`[PostgresFact]`, by hand):
  - `TheStoresOpenedAgainGiveBackPersonsPlayersAndBalances`
  - `ABookingCutInItsTransactionLeavesNothing`: the session is ended with `pg_terminate_backend` before the commit; reopened, the sum holds and the key can be booked
  - `NothingPersonalIsStored`: every table and column in `information_schema.columns` equals a written list, so that a new column makes someone look
- [ ] **Step 2: Run** `heavy dotnet test tests/Gametest.Services.Tests --filter "KeptWorld|WorldForm"`. Expected: the form's tests fail on empty constants. Put in the values. A failing `KeptWorldTests` is a fault in Task 2 or 3: it is mended there.
- [ ] **Step 3: Run the Postgres tests** against a throwaway `postgres:17` of one's own (`--network` bridge, a free port on 127.0.0.1, stopped by its id afterwards), with `GAMETEST_TEST_POSTGRES` set. Expected: PASS, none skipped.
- [ ] **Step 4: Break it on purpose, once:** take away the call of `Know` in the gateway → `BothWindowsHaveWhatTheyHad` fails. Put it back.
- [ ] **Step 5: Commit** by path: `Two evenings on one world are tested, and a change of how things are written is noticed`.

---

### Task 5: From the owner's machine

**Files:**
- Modify: `tools/remote-cluster.sh`, `tools/play.ps1`
- Create: `tools/play.test.sh`
- Test: `tools/remote-cluster.test.sh`, `tools/play.test.sh`

**Interfaces:**
- Consumes: `WORLD`, `WORLD_NEW` of `cluster.sh`.
- Produces: the line `cluster <pr>[ small|full[ <preset>]][ world <name>[ new]]`, by
  `^cluster ([0-9]{1,6})( (small|full)( ([a-z0-9][a-z0-9-]*))?)?( world ([a-z0-9][a-z0-9-]{0,31})( new)?)?$`; and `play.ps1 <pr> [-World <name> [-New]]`.

`play.ps1` makes the name lower case and says these itself, before anything is fetched:

| When | Words |
|---|---|
| `-New` without `-World` | `-New needs -World: it puts that world aside and begins a new one.` |
| `-World` without `GAMETEST_SERVER` | `-World needs GAMETEST_SERVER: the world is kept on the development machine.` |
| `-World` with `-Full` | `-World cannot be used with -Full.` |
| A bad name | `-World '<X>' is not a name for a world: a-z, 0-9 and -, at most 32 signs, such as fjord.` |
| `refused`, with `-World` | `The development machine refused the command: its scripts may be from before worlds could be kept. Ask the AI.` |
| `not ready`, with `-World` | `The cluster did not get ready: see the line above.` |

- [ ] **Step 1: Write the failing tests.** `remote-cluster.test.sh`: `a world is passed on` and `a new world is passed on` (the stub `CLUSTER_SH` writes its environment); `a line without a world passes none on`, also when `WORLD` is set in the environment; `refused:` for `world`, `world Fjord`, `world a/b`, `world fjord;id`, `world fjord old`, `world fjord new new`, and a name of 33 signs; `what the world says is shown before ready`; `a refusal of the world ends with not ready, and its line is shown`. `play.test.sh` (in the form of `cluster.test.sh`; `pwsh` with stubs for `gh` and, through `GAMETEST_SSH`, `ssh`; `LOCALAPPDATA` in the test's folder with a `Gametest.exe` that ends at once; says `skipped: no pwsh` without it): the line sent for `151`, `151 -World Fjord`, `151 -World fjord -New`, `151 -World prov -New -Preset outpost-sell`; each of the words above.
- [ ] **Step 2: Run both.** Expected: the new ones fail.
- [ ] **Step 3: Implement.** The world comes after the preset; `-World` without `-Preset` sends no form. Only what Windows PowerShell 5.1 also knows is used.
- [ ] **Step 4: Run both.** Expected: only `ok`.
- [ ] **Step 5: Commit** by path: `play takes the name of a world to keep`.

---

### Task 6: Played: the guide, the rehearsal, the pull request and the scripts put in place

**Files:**
- Modify: `src/Gametest.PlayGuide/PlayTest.cs`, `PlayFiles.cs`, `PlayRules.cs`, `Section.cs`; `README.md` (the lines on `play` and `cluster.sh`, if any); the spec's part 7 (below)
- Create: `plays/<number>.json`, `plays/<number>.md`
- Test: `tests/Gametest.Rules.Tests/PlayGuide/PlayRulesTests.cs`, `SectionTests.cs`

**Interfaces:**

```csharp
public sealed record KeptWorld(string Name, bool New = false);
// Start: last parameter
KeptWorld? World = null
public static string PlayLine(int pull, string? preset, KeptWorld? world = null);
```

`PlayLine(151, "outpost-sell", new("prov", true))` is `play 151 -World prov -New -Preset outpost-sell`; `PlayLine(151, "outpost-sell", new("prov"))` is `play 151 -World prov`: the preset is still named in the file, for the rules, but not typed. `PlayRules` compares the step's `run` with the whole line.

**The test, about 20 minutes, one person:**
1. `play N -World prov -New -Preset outpost-sell` (`-New` so that it can be played over). Both sell their ore. The first puts on the suit from the locker and lays a tool on the ground. Both write down their cells. Close with Esc and with the cross.
2. `play N -World prov`. PowerShell says `"prov", day 1, 1 evening, last played <the day>`. Both have their cells, the suit is on, the tool lies there.
3. `play N -World prov -New`. PowerShell says that it is put aside; both begin anew.

**The sentences,** for the owner to put on `main` as `sentences/kept-world.feature` (locked; this is the draft):

```gherkin
Feature: A world that is kept

  Scenario: What we earned is there the next time
    Given both windows have sold ore in the world "prov" and I know their cells
    When I close everything and start the same world again
    Then each window has the cells it had

  Scenario: What I wore I wear again
    Given I wore the suit when I closed
    When I start the same world again
    Then I stand in the town with the suit on

  Scenario: What I laid down lies there
    Given I laid a tool on the ground when I closed
    When I start the same world again and go there
    Then the tool lies there

  Scenario: The world says which one it is
    Given I have played the world "prov" before
    When I start it again
    Then PowerShell says its name, its day, its evenings and when it was last played

  Scenario: I can begin anew without losing the old one
    Given the world "prov"
    When I start it with -New
    Then PowerShell says what the old one is put aside as, and both windows begin anew
```

- [ ] **Step 1: Write the failing tests:** `AKeptWorldIsInThePlayLine` (the two lines above, and the two of today unchanged); `AStartWithAWorldRunsJustThatLine` (`-Preset` typed on the second start breaks the rule).
- [ ] **Step 2: Implement; run the `PlayGuide` tests.** Expected: PASS, also over the files that are there.
- [ ] **Step 3: Amend the spec** in part 7: nothing put aside is cleared away by itself, and from the fourth a line says so (in place of "the three last put aside are kept"); one who lay down wakes in town and the backpack lies where one fell; the kept preset is `evening`.
- [ ] **Step 4: Run everything that CI runs,** through `heavy`, and all `tools/*.test.sh`. Expected: PASS.
- [ ] **Step 5: Rehearse on this machine,** with no other cluster running: `HOME` in a folder of one's own, a stub `gh`, the published cluster, real Docker, two clients of one's own (`HEAVY_ALONE=1`). Play the three starts. Then, on the same world, and noted with what was seen:
  - `docker kill` of the database while ore is being sold → the next start opens, and cells plus ore are as before or after the sale
  - closed while lying down in the silo, in a world of `evening` → in town, and the backpack lies there
  - closed with the silo half open → its steps are done, and the ore is what was left
  - a second start during the first → `busy:`, and the first goes on
  - a start without a name → no folder is touched (`find -newer`)
- [ ] **Step 6: Write `plays/<number>.json`** from the nearest one, make its section, and open the pull request into `main` with the numbered sentences, the form for the answer and the line `Sentences: sentences/kept-world.feature`. The same body names what is needed outside the repository (below).
- [ ] **Step 7: Commit** by path, push, and wait for CI.
- [ ] **Step 8 (only after the owner's yes to this very thing, and with no cluster running): put the scripts in place.** Keep the two old ones beside as `*.before-kept-world`, then install `cluster.sh`, `remote-cluster.sh` and `kept-world.sh` from the pull request's head into `~/.local/bin` (mode 755) and compare with `cmp`. `~/.ssh/authorized_keys` is not changed: the forced command has the same path. Older builds and plain `play` go on working with them.

**Needed outside the repository, in this order:** the yes to step 8; `sentences/kept-world.feature` on `main`, by the owner; and on Windows, once, before the test:

```powershell
gh api "repos/fredrikgrahn8-ux/Gametest/contents/tools/play.ps1?ref=inventory/pr2-kept-world" -H "Accept: application/vnd.github.raw" | Set-Content -Encoding utf8 $HOME\play.ps1
```

After the merge the usual line with `ref=main` gives the same.

---

## What pull request 3 must do

It changes the saved data (a stack is a thing with a number, slots, the mint cancelled). Then it:
1. raises `cluster/world-form` to `2`. That alone makes older builds refuse, and makes `cluster.sh` copy the world first.
2. converts in the service host before any module answers, in **one** transaction that also writes the form to a table `world_form` (no table means 1). `world` on disk says 2 already before the start, so the table is what tells whether the conversion was done; a conversion that is cut starts over.
3. says in words, and stops, when a row cannot be read. Today such a row is silently left out (`SavingModule.Read`), and the player would seem to have lost everything.
4. tests it on a world made by this pull request, kept as a dump among its tests.

## Self-review

- **Coverage.** Every row of the spec's table: Tasks 1 and 5; the copy: Task 1; `Persons`: Task 2; "what one wore is worn again": Tasks 3 and 6; the rest "left alone": Global Constraints, and the tests that nothing is asked without a name.
- **Settled against the spec.** "The three last put aside are kept" would erase the fourth, against "nothing is erased": all are kept, and a line says how many. "Hashes beside the ledger" means the same database, in saving's tables. An older build is told by the form's number and not by the pull request's, since a lower number can be the newer build.
- **Not made:** no list of worlds, no clearing away, no way to open one put aside, no kept world in the full form, no daily silo (pull request 7).
- **Names** checked across the tasks: `PersonsReply`, `KnownPerson`, `LoadPlayersRequest/Reply`, `keepsWorld`/`KeepsWorld`, `WORLD`, `WORLD_NEW`, `KeptWorld`.
