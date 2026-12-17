# The border, pull request 2: the registry in PostgreSQL, and the fencing number — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The ownership registry lives in PostgreSQL, every cell server carries a fencing number, and a cell server that is frozen and replaced is refused by the registry, the gateway and the other cell server, and shuts itself down, while its players go on playing on the survivor.

**Architecture:**
- **Pure parts in the rule library.**
  - The registry's decisions: who has which fencing number, whether a write is accepted, and when a silent server's cells go to the survivor.
  - The fencing rule every receiver applies.
  - The partition map that travels in messages.
  - All tested without a network or a database.
- **The service host** keeps the registry, mirrors it into PostgreSQL through Npgsql, and writes the players each cell server reports, only under its current fencing number.
- **The cell servers** report their players every second, take a new fencing number or map when told, and stop when told they were replaced.
- **The gateway** refuses messages under an old fencing number, and moves a fallen server's players to the survivor.

**Tech Stack:** .NET 10, NATS.Net 3.4.1, MessagePack 4.1.1, LiteNetLib 2.1.5, Npgsql 11.0.0 (new; PostgreSQL License, added to the concept by the owner on 16 December 2026), PostgreSQL 17 (`postgres:17` image), Docker Compose.

**Spec:** `docs/superpowers/specs/2026-12-17-the-border-design.md` (approved by the owner on 17 December 2026): Goals 5 and 6, "Order of pull requests" item 2, and "Calls the AI made" 1 to 3. Read it with the concept's 16.10, the ownership-registry table and the fencing-number bullet.

**Stacking:** branch `border/pr2` from `border/pr1` (#17). The pull request's base is `border/pr1`.

## Global Constraints

- **The fencing number** (concept 16.10): "A cell server gets a fencing number when it is started and a new one every time its cells change. Everything it wants to save or book carries the number, and … the gateway refuse[s] an old one. A cell server that has hung, been replaced and wakes up again is rejected and shuts itself down. The number sits on the cell server and not on the cell."
- **Calls 1 to 3 of the design:**
  - **Call 1, a silent server is replaced.** When a cell server's reports have been missing for a set time, the world module gives its cells to the surviving server, with a new fencing number. Docker Compose's restart policy brings the stopped program back, empty, and it joins as a new server. The service host never touches Docker.
  - **Call 2, take-up from the next message.** With no saving, the new owner takes up a player from the client's next message.
  - **Call 3, reports written with the fencing number.** Each cell server writes, every second, the players it owns, with its fencing number. Shadows are not ownership and are not written.
- **"Two cell servers, always":** the cluster starts `cellserver-1`, `cellserver-2`, `servicehost`, `gateway`, `nats` and, new, `postgres`.
- **"Who owns this point?"** is still asked only of `Partition.OwnerOf` or `OwnerWithInertia`.
- **The client notices nothing of a hand-over.**
  - Its own player gets no new `Welcome` and no `PlayerLeft`, also when a fallen server's players are taken up by the survivor.
  - `TestInfo` is still sent on adoption and take-up when the preset asks for it (`"showBorder": true`).
- **"The modules in the service host speak as strangers … only through messages that can be sent over a wire"** (16.1). The PostgreSQL store is the world module's own storage, not a channel between modules.
- **Licence.** Each component's licence file is read again before the pull request that brings it in. Npgsql's licence file is read in Task 3 and quoted in the report.
- **Strict build.** Warnings are errors, analyzers are latest-recommended, and nothing is silenced.
- **Locked paths** are never written by an implementer. `.github/workflows/ci.yml` is written by the controller, with the owner's yes of 17 December 2026 ("the smoke run adds PostgreSQL"), and at most 3 fix pushes.
- **The owner's cluster** (containers named `5e395c7…`, host network, 127.0.0.1:7777/4222) is never touched or joined. Live runs use the implementer's own compose project on a Docker bridge network with other ports.

## Decisions this plan makes (left to the builder by the design)

| What | Value |
|---|---|
| Fencing numbers | `long`, from one sequence for all servers (PostgreSQL `fence_seq`; a counter in the in-memory store), so any two can be compared. |
| Report interval | every 1 s (each 10th turn), on `world.owned`, request/reply. |
| Replace after | 3 s without an accepted report, and only a server that has registered at least once. |
| Which survivor | the live registered server with the fewest cells, the lowest id on a tie. |
| PostgreSQL in the cluster | `postgres:17` on the host network, `127.0.0.1` port **55432** only, user and database `gametest`, `POSTGRES_HOST_AUTH_METHOD=trust`, no volume; a `pg_isready` health check. The service host waits for it to be healthy. |
| Registry connection | the environment variable `REGISTRY` (a Npgsql connection string). Unset means the in-memory store, and the service host says `registry: in memory`. |
| Start of the world | the service host empties the registry's tables and writes the preset's starting map. The fencing sequence is kept. |
| Restart policy | `cellserver-1` and `cellserver-2` get `restart: on-failure`. A replaced server exits with 1 and comes back. |
| `tools/cluster.sh` | runs `docker compose up` **without** `--abort-on-container-exit`, because a replaced cell server exits by design. Ctrl+C still stops everything. |

## Review Focus

1. **The survivor's own report races its new fencing number.** It is answered *stale* with the new number and map, and the survivor keeps running; it is not told it was replaced. (Task 2, `AReportFromBeforeACellChangeIsStaleNotReplaced`)
2. **A frozen server that wakes up** is refused everywhere:
   - its owned-players write;
   - its world states to clients at the gateway;
   - its route changes;
   - its hand-overs and shadows at the other cell server.

   (Task 1, `AReplacedServerIsNotTheCurrentInstance`; Task 2, `AReplacedServerIsTold`; Task 5 live run)
3. **A server that is slow to start at the cluster's start** keeps its cells. Only a server that registered and then went silent is replaced. (Task 2, `AServerThatNeverRegisteredKeepsItsCells`)
4. **A crashed server that is back before it was replaced.** It registers again as a new instance. Its earlier instance's number is refused, and its players are taken up again from their next message. (Task 2, `AnEarlierInstanceIsReplaced` and `ARestartedServerMovesItsPlayersToItself`)
5. **When no server is alive** (the whole machine paused), no cells are given to a dead server. (Task 2, `NoCellsGoToASilentServer`)

---

### Task 1: The partition map, the fencing rule and the messages

**Files:**
- Modify:
  - `src/Gametest.Rules/Partition.cs`
  - `src/Gametest.Rules/Protocol/Internal.cs`
  - `src/Gametest.Rules/Protocol/Subjects.cs`
- Create: `src/Gametest.Rules/Fencing.cs`
- Test:
  - `tests/Gametest.Rules.Tests/PartitionTests.cs`
  - `tests/Gametest.Rules.Tests/FencingTests.cs`
  - `tests/Gametest.Rules.Tests/Protocol/` (the existing round-trip tests' file)

**Interfaces:**
- Produces, `Partition`:
  - `IReadOnlyDictionary<CellKey, int> Owners` and `int DefaultOwner`;
  - `Partition Reassign(int from, int to)`, which gives every cell of `from` to `to`, and the default owner too when it was `from`;
  - `int CellsOf(int server)`, the number of explicit cells, plus 1 when the server is the default owner;
  - `static Partition FromMap(PartitionMap map)` and `PartitionMap ToMap(long version, ServerFence[] servers)`.
- Produces, internal messages (MessagePack, in `Internal.cs`; each with `IsValid()`):
  - `CellOwner(int X, int Z, int Server)`.
  - `ServerFence(int Server, long Registered, long Current, bool Replaced)`. `Registered` is the number the running instance got at registration. `Current` is its number now: equal to `Registered`, or higher after its cells changed.
  - `PartitionMap(long Version, CellOwner[] Cells, int DefaultOwner, ServerFence[] Servers)`.
  - `Move(int From, int To)`. `From == To` means a server that started again.
  - `PartitionChanged(PartitionMap Map, Move[] Moves)`.
  - `AssignmentRequest(int Server)`. This replaces the empty request.
  - `AssignmentReply(string PresetJson, long Fence, PartitionMap Map)`.
  - `OwnedReport(int Server, long Fence, int[] Players)`.
  - `enum Verdict { Accepted, Stale, Replaced }` and `OwnedReply(Verdict Verdict, long Fence, PartitionMap Map)`.
  - New keys on existing messages, each with default 0, so old fields keep their keys:
    - `HandOver` gains `[Key(3)] long Fence`;
    - `Route` gains `[Key(2)] long Fence`;
    - `ShadowCopies` gains `[Key(2)] long Fence`;
    - `Envelope` gains `[Key(3)] int Server` and `[Key(4)] long Fence`, both 0 when the gateway is the sender.
- Produces, `Subjects`:
  - `WorldOwned = "world.owned"`;
  - `PartitionChanged = "partition.changed"`, outside `world.>` so the world module does not hear its own news;
  - the cell kind `"taken"`.
- Produces, `Fencing` (static):
  - `bool IsCurrentInstance(PartitionMap? map, int server, long fence)`.
    - With no map, or no entry for the server, it is true: nothing is known to refuse.
    - Otherwise it is `!Replaced && fence >= Registered`.
    - Receivers of messages (the gateway, the other cell server) use this. A survivor's message sent just before it learned its new number is not lost.
  - `bool AcceptsWrite(ServerFence entry, long fence)` is `!entry.Replaced && fence == entry.Current`. The registry uses this for writes, as 16.10 says.

- [ ] **Step 1: Write the failing tests.**
  - `ReassignGivesEveryCellAndTheDefault`: `SplitAtX(0, 1, 2).Reassign(2, 1)` gives `OwnerOf(150_000, 0) == 1`, `OwnerOf(-150_000, 0) == 1`, and `Servers` is `{1}`.
  - `ReassignOfTheDefaultOwner`: reassigning the default owner moves `DefaultOwner`.
  - `TheMapRoundTrips`: `Partition.FromMap(p.ToMap(7, []))` gives the same `OwnerOf` for x in −1 000 000, −1, 0 and 1 000 000 cm, and `Version` 7.
  - `CellsOfCountsTheDefault`.
  - `NoMapRefusesNothing`: `IsCurrentInstance(null, 1, 1)` is true.
  - `AReplacedServerIsNotTheCurrentInstance`: an entry `(1, 5, 5, true)` with fence 5 is false.
  - `AnEarlierInstanceIsNotTheCurrentInstance`: an entry `(1, 8, 8, false)` with fence 5 is false.
  - `AFenceFromBeforeACellChangeIsStillTheInstance`: an entry `(1, 5, 9, false)` with fence 5 is true, while `AcceptsWrite` with fence 5 is false.
  - `OwnedReportRoundTrips`, `PartitionChangedRoundTrips` and `EnvelopeWithoutServerDecodesAsZero`. The last one encodes an envelope without the new keys, decodes it, and gets Server 0 and Fence 0.
  - `InvalidMessagesAreRefused`:
    - `OwnedReport` with server 0, or with `Players` null;
    - `PartitionMap` with `Cells` or `Servers` null;
    - `AssignmentRequest(0)`.
- [ ] **Step 2: Run them and see them fail.** `dotnet test -c Release --filter "FullyQualifiedName~Partition|FullyQualifiedName~Fencing|FullyQualifiedName~Protocol"`
- [ ] **Step 3: Implement.**
  - Keep the hosts compiling with the smallest changes:
    - `AssignmentRequest` now needs the server id, which the cell server already knows;
    - the reply's new fields are not used yet.
  - Behaviour changes in the hosts belong to Tasks 3 to 5.
- [ ] **Step 4: Run the full suite and the strict build.** `dotnet build -c Release -warnaserror` and `dotnet test -c Release` both pass.
- [ ] **Step 5: Commit.** `git commit -m "The partition map, the fencing rule, and the messages that carry the fencing number"`

### Task 2: The registry's decisions, and the world module on top of them

**Files:**
- Create:
  - `src/Gametest.Rules/Registry.cs`
  - `src/Gametest.Rules/IRegistryStore.cs`
  - `src/Gametest.Rules/MemoryRegistryStore.cs`
- Modify: `src/Gametest.Rules/World.cs`
- Test:
  - `tests/Gametest.Rules.Tests/RegistryTests.cs`
  - `tests/Gametest.Rules.Tests/MemoryRegistryStoreTests.cs`
  - `tests/Gametest.Rules.Tests/WorldTests.cs`

**Interfaces:**
- Consumes: Task 1's `Partition` additions, the messages and `Fencing`.
- Produces, `Registry`. It is pure, single-threaded, and takes time and fencing numbers as arguments:
  - Constructor: `Registry(Partition start)`.
  - `public static readonly TimeSpan ReplaceAfter = TimeSpan.FromSeconds(3)`.
  - `Partition Partition { get; }` and `PartitionMap Map { get; }`.
    - The map's `Version` starts at 1.
    - The version grows by one with every change: a registration, a replacement, or a new number after a cell change.
  - `PartitionChanged Register(int server, long fence, DateTimeOffset now)`.
    - It sets `Registered = Current = fence` and clears `Replaced`.
    - It counts `now` as the last report.
    - Its `Moves` are `[(server, server)]` when the server owns cells, otherwise empty.
  - `Verdict Report(int server, long fence, DateTimeOffset now)`:
    - **Accepted** when `Fencing.AcceptsWrite`. Only an accepted report counts as alive.
    - **Stale** when the entry is not replaced and `fence >= Registered`. That is the same instance, whose cells have changed since.
    - **Replaced** otherwise, and for an unknown server.
  - `PartitionChanged? ReplaceSilent(DateTimeOffset now, Func<long> nextFence)`:
    - **Which server is replaced:** one that owns cells, has registered, is not replaced, and whose last accepted report is older than `ReplaceAfter`.
    - **Where its cells go:** to the live server with the fewest cells, the lowest id on a tie. A server is live when it has registered, is not replaced, and its last report is within `ReplaceAfter`.
    - **New numbers:** the survivor gets `Current = nextFence()`, and the silent server gets `Replaced = true`.
    - **Return:** the change with `Moves = [(silent, survivor)]`, or null when no server is silent or none is live.
    - At most one server is replaced per call.
- Produces, `IRegistryStore`:
  - `Task ResetAsync(CancellationToken)`;
  - `Task<long> NextFenceAsync(CancellationToken)`;
  - `Task SaveMapAsync(PartitionMap map, CancellationToken)`, which replaces the stored cells and servers;
  - `Task<bool> WriteOwnedAsync(int server, long fence, long version, IReadOnlyList<int> players, CancellationToken)`.
    - It replaces that server's owned rows.
    - It is false, and writes nothing, unless the stored entry for the server has `Current == fence` and is not replaced. The store checks the number itself, not only the registry.
- Produces, `MemoryRegistryStore : IRegistryStore`. It has the same behaviour, a counter starting at 1, and `IReadOnlyList<(int Server, int Player, long Fence)> Owned` for tests.
- Produces, `World` changes:
  - Constructor: `World(Preset preset, Registry registry)`.
  - `Join` takes the owner from `registry.Partition.OwnerOf`, not from the preset.

- [ ] **Step 1: Write the failing tests.**
  - **`RegistryTests`**, with `start = Partition.SplitAtX(0, 1, 2)` and t0 a fixed time:
    - `ARegisteredServerIsAccepted`: Register(1, 3, t0), then Report(1, 3, t0+1 s) is Accepted.
    - `AReportFromBeforeACellChangeIsStaleNotReplaced`:
      - Register(1, 1) and Register(2, 2).
      - At t0+4 s, server 2 is silent: ReplaceSilent gives server 1 the number 3.
      - Report(1, 1) is then Stale, and the map's entry for 1 has `Current` 3.
    - `AReplacedServerIsTold`: in the same scene, Report(2, 2) is Replaced.
    - `AServerThatNeverRegisteredKeepsItsCells`: only server 1 registers and reports. At t0+10 s, ReplaceSilent is null, and server 2 still owns x > 0.
    - `AnEarlierInstanceIsReplaced`: Register(1, 1), then Register(1, 5). Report(1, 1) is Replaced, and Report(1, 5) is Accepted.
    - `ARestartedServerMovesItsPlayersToItself`: the second Register(1, …) returns `Moves` `[(1, 1)]`.
    - `NoCellsGoToASilentServer`: both servers register at t0, and neither reports. At t0+4 s, ReplaceSilent is null.
    - `TheVersionGrowsWithEveryChange`.
    - `AcceptedReportsKeepAServerAlive`: reports every second for 10 s mean no replacement.
  - **`MemoryRegistryStoreTests`:**
    - `AWriteUnderTheCurrentFenceIsKept`.
    - `AWriteUnderAnOldFenceIsRefusedAndWritesNothing`.
    - `AWriteFromAReplacedServerIsRefused`.
    - `ResetEmptiesEverythingButTheFenceCounter`.
  - **`WorldTests`:** `AJoinAfterAReplacementGoesToTheSurvivor`. The existing World tests are adapted to the new constructor.
- [ ] **Step 2: Run them and see them fail.**
- [ ] **Step 3: Implement.** Keep `WorldHost` compiling: build a `Registry` from the preset's partition. Task 3 does the rest.
- [ ] **Step 4: Run the full suite and the strict build.** Both pass.
- [ ] **Step 5: Commit.** `git commit -m "The registry decides fencing numbers, refuses old ones, and gives a silent server's cells to the survivor"`

### Task 3: The service host with PostgreSQL

**Files:**
- Modify:
  - `src/Gametest.ServiceHost/Gametest.ServiceHost.csproj` (Npgsql 11.0.0)
  - `src/Gametest.ServiceHost/Program.cs`
  - `src/Gametest.ServiceHost/WorldHost.cs`
  - `cluster/compose.yml`
- Create: `src/Gametest.ServiceHost/PostgresRegistryStore.cs`

**Interfaces:**
- Consumes: `Registry`, `IRegistryStore`, `MemoryRegistryStore` and `World` (Task 2), and the messages (Task 1).
- Produces, `PostgresRegistryStore : IRegistryStore`, over an `NpgsqlDataSource`.
  - **Schema**, made at start with `CREATE … IF NOT EXISTS`:
    - `fence_seq`, a sequence;
    - `cells(x int, z int, server int, primary key (x, z))`;
    - `world(id int primary key check (id = 1), version bigint, default_owner int)`;
    - `servers(server int primary key, registered bigint, current_fence bigint, replaced boolean)`;
    - `owned(server int, player int, fence bigint, version bigint, written_at timestamptz, primary key (server, player))`.
  - **`ResetAsync`** truncates `cells`, `world`, `servers` and `owned`, and keeps `fence_seq`.
  - **`WriteOwnedAsync`** runs in one transaction:
    - `SELECT … FROM servers WHERE server = @s FOR UPDATE`;
    - then `Fencing.AcceptsWrite`;
    - then a delete of the server's rows and an insert of the new ones.
  - **Connecting at start:** it tries once a second for 30 s, saying `waiting for PostgreSQL` once. After that it ends with exit 1 and the line `the service host stops: PostgreSQL did not answer: <message>`.
- Produces, `WorldHost` with `IRegistryStore` and `Registry`. It handles:
  - **`world.assignment`** with `AssignmentRequest(Server)`:
    - `fence = NextFenceAsync`;
    - `Register`;
    - `SaveMapAsync`;
    - reply `AssignmentReply(presetJson, fence, Map)`;
    - publish the `PartitionChanged` on `partition.changed`;
    - log `cell server <n> registered with fencing number <f>`.
  - **`world.owned`** with `OwnedReport`:
    - `Report`;
    - when Accepted, `WriteOwnedAsync`. A store that refuses turns the verdict into Replaced, which is logged;
    - reply `OwnedReply(verdict, entry.Current or the request's fence, Map)`;
    - log `cell server <n> writes its players with fencing number <f>` the first time each number is accepted;
    - log `refused cell server <n>: fencing number <f> is old` the first time each refused number is seen.
  - **A check once a second**, queued into the one loop:
    - it runs `ReplaceSilent(now, …)`, where the next numbers come from the store before the call;
    - on a change it runs `SaveMapAsync` and publishes `PartitionChanged`;
    - it logs `cell server <n> is silent; its cells go to cell server <m> (fencing number <f>)`.
  - **At start:** `ResetAsync`, then `SaveMapAsync(registry.Map)`. Then it logs `registry: PostgreSQL` or `registry: in memory`.
- **`Program.cs`:**
  - It reads `REGISTRY`. Set means `PostgresRegistryStore`; unset means `MemoryRegistryStore`.
  - It starts with the preset's partition.
- **`compose.yml`:**
  - A `postgres` service as in the decisions table, with the health check `pg_isready -h 127.0.0.1 -p 55432 -U gametest`.
  - `servicehost` gets `REGISTRY: Host=127.0.0.1;Port=55432;Username=gametest;Database=gametest`, and `depends_on: postgres: condition: service_healthy`.

- [ ] **Step 1: Read Npgsql's licence file.** It is in the package (`~/.nuget/packages/npgsql/11.0.0/`) or the repository's `LICENSE`. Quote its first lines in the report, and confirm it is the PostgreSQL License. Confirm that 11.0.0 targets net10.0.
- [ ] **Step 2: Implement.** The world module's logic is already tested in Task 2. `PostgresRegistryStore` and `WorldHost` are tested live, below.
- [ ] **Step 3: Build** strict.
- [ ] **Step 4: Live check against your own `postgres:17`** on a bridge network with another port, and your own NATS. Use a scratch probe in the scratchpad, not committed, that speaks NATS:
  - **Register servers 1 and 2:** both are answered, with numbers 1 and 2.
  - **Report server 1's players:** the reply is Accepted, and the rows are in `owned` with fence 1 (read with `psql`).
  - **Stop reporting for server 2:** after about 3 s the log says its cells go to server 1, and `cells` in PostgreSQL shows server 1 everywhere.
  - **Report again as server 2 with fence 2:** the reply is Replaced, and nothing new is in `owned`.
  - **Report as server 1 with fence 1:** the reply is Stale with its new number. With that number, the reply is Accepted.
  - **Start the service host before PostgreSQL is up:** it waits and then runs.
  - Report the commands and outputs. Take everything down.
- [ ] **Step 5: Commit.** `git commit -m "The service host keeps the ownership registry in PostgreSQL and writes each cell server's players under its fencing number"`

### Task 4: Cell servers that carry their fencing number, report, and stop when replaced

**Files:**
- Modify:
  - `src/Gametest.Rules/Cell.cs`
  - `src/Gametest.CellServer/Program.cs`
  - `src/Gametest.CellServer/CellHost.cs`
  - `cluster/compose.yml` (restart policy)
- Test: `tests/Gametest.Rules.Tests/CellTests.cs`

**Interfaces:**
- Consumes: the messages and `Fencing` (Task 1), and the service host's subjects (Task 3).
- Produces, `Cell`:
  - `void Expect(int playerId)`.
  - `UpdateResult Update(int playerId, PlayerState message)`, with `enum UpdateResult { Updated, Ignored, TakenUp }`.
    - A state for an unknown player that is expected makes it a member, with that state and turn. That is `TakenUp`, and it produces no `Welcome`.
    - An unknown player that is not expected is still ignored.
  - `Leave` also forgets an expected player.
- Produces, cell server behaviour:
  - **At start:** `AssignmentRequest(server)`. It keeps `fence` and the map from the reply, and builds its partition with `Partition.FromMap`.
  - **Reporting:** a third `Supervisor` part sends `OwnedReport(server, fence, members)` on `world.owned` every second.
    - It reads a snapshot that the turn loop publishes. The cell is touched only by the turn loop.
    - The verdict goes back to the turn loop through the queue.
    - **Stale:** take the reply's number and map.
    - **Replaced:** log `cell server <n> was replaced (fencing number <f> is old); it stops`. The host then returns false, so the exit code is 1.
    - **No answer:** say once `the world module does not answer the report`, and go on.
  - **`partition.changed`:**
    - apply it when its `Map.Version` is newer than the one held;
    - take the new `Current` for this server;
    - for each move whose `To` is this server, nothing more is needed: the gateway sends `taken`.
  - **`cell.<n>.taken`** (an `Envelope` naming the player): `cell.Expect(id)`.
    - On `TakenUp`, log `took up <p>`, and send `TestInfo` when the preset asks for it.
  - **Outgoing messages:** every envelope to players carries `Server` and `Fence`, and so do `Route`, `HandOver` and `ShadowCopies`.
  - **Incoming messages:** a `HandOver` or `ShadowCopies` whose sender fails `Fencing.IsCurrentInstance` against the held map is dropped. This is logged once per server and number: `refused a hand-over from cell server <n>: fencing number <f> is old` (and likewise for shadows).
  - **The current partition** replaces `preset.Partition` everywhere: owners, neighbours, shadows and `TestInfo` borders.
- **`compose.yml`:** both cell servers get `restart: on-failure`.

- [ ] **Step 1: Write the failing tests** (`CellTests`):
  - `AnExpectedPlayerIsTakenUpFromItsState`: Expect(4), then Update(4, state at turn 9) gives TakenUp. The next Tick lists 4 to the others at that state.
  - `AnUnexpectedUnknownPlayerIsStillIgnored`.
  - `TakeUpSendsNoWelcome`: no `Welcome` or `PlayerLeft` is produced for anyone.
  - `LeaveForgetsAnExpectedPlayer`.
- [ ] **Step 2: Run them and see them fail.**
- [ ] **Step 3: Implement** in `Cell`, then `Program.cs` and `CellHost.cs`.
- [ ] **Step 4: Run the full suite and the strict build.** Both pass.
- [ ] **Step 5: Commit.** `git commit -m "Cell servers carry their fencing number, report their players every second, and stop when they were replaced"`

### Task 5: The gateway refuses old numbers and moves a fallen server's players; the owner's freeze tool

**Files:**
- Modify:
  - `src/Gametest.Rules/Routes.cs`
  - `src/Gametest.Gateway/GatewayHost.cs`
  - `tools/cluster.sh`
- Create: `tools/freeze-cell-server.sh`
- Test: `tests/Gametest.Rules.Tests/RoutesTests.cs`

**Interfaces:**
- Consumes: `Fencing`, `PartitionChanged` and `Move` (Task 1), the `taken` kind, and the cell servers' fences (Task 4).
- Produces, `Routes`: `IReadOnlyList<int> Move(int from, int to)`. It routes every player on `from` to `to`, and returns them in ascending order.
- Produces, gateway behaviour:
  - **`partition.changed`:** it subscribes, and keeps the newest map by `Version`. For each move it calls `routes.Move` and, for each moved player, publishes `cell.<to>.taken` with `Envelope(player, true, [])`. It logs `moved <p> from cell server <a> to <b>`.
  - **What it refuses:** a to-player envelope or a `Route` whose `(Server, Fence)` fails `Fencing.IsCurrentInstance`.
    - It is dropped and not delivered.
    - The first refusal per server and number is logged: `refused a message from cell server <n>: fencing number <f> is old`.
- **`tools/cluster.sh`:** `docker compose up` without `--abort-on-container-exit`, with a comment saying why.
- **`tools/freeze-cell-server.sh <pull-request> <server> [seconds]`** is the owner's own check of the fencing number. The seconds default to 10.
  - It finds the cluster's folder as `cluster.sh` does, and needs no download: when the folder is missing, it says to start `cluster.sh` first.
  - It runs `docker compose pause cellserver-<server>`, sleeps, then runs `unpause`.
  - It waits 5 s, then prints the lines of `servicehost`, `gateway` and both cell servers that contain `fencing number`, `silent`, `moved`, `took up` or `replaced`.
  - It touches nothing else.

- [ ] **Step 1: Write the failing tests** (`RoutesTests`):
  - `MoveRoutesEveryPlayerOfTheServer`: players 1 and 3 on server 2 and player 2 on server 1. `Move(2, 1)` returns [1, 3], and all three are now on server 1.
  - `MoveOfAnEmptyServerIsEmpty`.
- [ ] **Step 2: Run them and see them fail. Then implement.**
- [ ] **Step 3: Run the full suite and the strict build.** Both pass.
- [ ] **Step 4: Live run on your own bridge cluster** with `across-the-border`.
  - **Setup:**
    - a scratch probe walker (as in pull request 1, Task 4) holds place 1, on server 1;
    - a Godot client recorded with Movie Maker under xvfb watches from place 2, on server 2;
    - pause `cellserver-1` for 10 s with your scratch compose project, the same steps as `freeze-cell-server.sh`.
  - **Expected:**
    - about 3 s after the pause, the service host says server 1 is silent and its cells go to server 2;
    - the gateway says `moved <walker> from cell server 1 to cell server 2`;
    - server 2 says `took up <walker>`;
    - the walker's probe receives world states again, without a new `Welcome`, and its `TestInfo` says `cell server 2`;
    - the watcher's frames show the walker standing still for about 3 s, then moving, with no doubling;
    - after the unpause:
      - `cellserver-1` says it was replaced and exits;
      - the gateway logs a refusal, if the woken server sent anything before it stopped;
      - Compose restarts `cellserver-1`;
      - it registers with a new number and owns no cells;
    - no player appears twice, and no row in `owned` carries server 1's old number after the unpause (read with `psql`).
  - **Report:** the frame numbers and log lines. Take everything down.
- [ ] **Step 5: Commit.** `git commit -m "The gateway refuses old fencing numbers and moves a fallen server's players to the survivor; a tool to freeze a cell server"`

### Task 6: CI: the smoke run with PostgreSQL (controller; the owner's yes of 17 December 2026)

**Files:**
- Modify: `.github/workflows/ci.yml`, written by the controller through the shell.

**Interfaces:**
- **The smoke job:**
  - requires `cellserver-1 cellserver-2 gateway nats postgres servicehost` running at the end;
  - waits up to 30 s for `writes its players with fencing number` in the `servicehost` logs, which shows that a write reached PostgreSQL under a fencing number;
  - updates its header comment.
- **The coverage exclusion:** add `src/Gametest.ServiceHost/PostgresRegistryStore.cs` to `sonar.coverage.exclusions`, beside the hosts, **only if the owner says yes to it**. Otherwise this pull request's new code is measured without it.
- `judges.needs` is unchanged.

- [ ] **Step 1: Edit.** Validate the YAML.
- [ ] **Step 2: Commit.** `git commit -m "CI: the smoke run starts PostgreSQL and needs a fenced write"`

### Task 7: The pull request

- [ ] **Step 1: Push `border/pr2` and open the pull request** with base `border/pr1`.
- [ ] **Step 2: Write the description.**
  - **What the owner can check:**
    - with the cluster from `tools/cluster.sh <n>` and two windows, run `tools/freeze-cell-server.sh <n> 1`;
    - the player on server 1 stands still for about 3 s and walks on, and the corner says `cell server 2`;
    - the line disappears, because one server now owns everything;
    - the tool's printout shows the replacement, the refusal and the restart.
  - **What changed in `tools/cluster.sh`.**
  - **The AI's own look**, which is not evidence.
  - **The push count** against the 3 fix pushes.
  - **What this does not yet do:**
    - cells never go back to a restarted server (the cell manager, pull request 3);
    - the three counts are not computed yet (the bot check, pull request 5).
- [ ] **Step 3: Wait for CI.** Report each check by name.
