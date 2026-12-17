# The border, pull request 1: two cell servers and the hand-over — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Two cell servers own the two sides of a fixed border, and a player who walks across it is handed over and switched by the gateway with nothing seen to break, while a player on the other side keeps seeing them through shadows.

**Architecture:**
- **Partition.** The pure part lives in the rule library: cells of 2 km on the flat plane, *who owns this point*, the inertia band, and the shadow range.
- **Service host.** A new program whose world module holds the partition and answers the gateway's join requests over NATS.
- **Cell servers.** Each cell server knows its id, gets the assignment from the world module, hands players over to its neighbour, and publishes shadows to it.
- **Gateway.** The gateway keeps a route per player and switches it when told; the client is told nothing about the switch.

**Tech Stack:** .NET 10, NATS.Net 3.4.1 (request/reply and subjects), MessagePack 4.1.1, LiteNetLib 2.1.5, Godot 4.7.1 .NET, Docker Compose.

**Spec:** `docs/superpowers/specs/2026-12-17-the-border-design.md` (approved by the owner 17 December 2026). Built on `docs/superpowers/specs/2026-12-16-walking-skeleton-design.md`.

**Stacking:** branch `border/pr1` from `skeleton/renderer` (#15) with `border/design` merged in. The pull request's base is `skeleton/renderer`.

## Global Constraints

- "Two cell servers, always" (concept 16.1): the cluster starts `cellserver-1` and `cellserver-2`, and every test of the cluster runs both.
- "One question, one answer … *who owns this point?*" (16.3): all other code asks only `Partition.OwnerOf`, or `OwnerWithInertia` built on it.
- "Hand-over. When an entity changes cell server, the old owner sends the whole state to the new one, and the gateway switches the client over. The client notices nothing." The client gets no new Welcome, no PlayerLeft and no message about the switch for its own player.
- "The modules in the service host speak as strangers … only through messages that can be sent over a wire." (16.1)
- The registry is in memory in this pull request; PostgreSQL and the fencing number join in pull request 2.
- The preset `across-the-border`:
  - the two players stand 10 m apart on either side of the border;
  - a thin line is drawn on the ground where the border is;
  - the match shows `cell server N` in a corner;
  - both appear only when the preset asks for them (`"showBorder": true`).
- Shapes kept from the skeleton:
  - integers in centimetres;
  - the client sends its own state 10 to 20 times a second, unreliable;
  - cell servers send others' state 10 times a second, unreliable.
- Godot 4.7.1 returns an empty `OS.GetCmdlineArgs()`. Read only `OS.GetCmdlineUserArgs()`.
- Warnings are errors, analyzers latest-recommended, and no silencing. Locked paths are never written by an implementer; `.github/workflows/ci.yml` is written by the controller with the owner's yes of 17 December 2026, at most 3 fix pushes.

## Review Focus

1. **A player who crosses and turns back at once** (standing on the border) — the inertia band keeps them on one server; no hand-over back and forth inside the band. (Task 1, `StandingOnTheBorderDoesNotFlip`)
2. **A hand-over must not tell anyone that the player left** — the old server's release sends no `PlayerLeft`, so the watching client's roster never marks the id departed and keeps showing the shadow, then the player. (Task 2, `ReleaseSendsNoLeave`)
3. **Turn numbers jump between servers** — a client's roster drops world states whose turn is not newer, so both servers number turns from one clock, and the client keeps receiving after the switch. (Task 2, `TurnsComeFromTheClock`; Task 4 live run)
4. **A state that arrives at the old owner after the hand-over** — it is ignored, not resurrecting the player there. (Task 2, `AStateForAReleasedPlayerIsIgnored`)
5. **A player who disconnects while being handed over** — the left message follows the route; no server keeps a ghost. (Task 4, live check: connect, cross, quit; `docker compose logs` show the player gone from both)

---

### Task 1: The partition and the preset's border

**Files:**
- Create: `src/Gametest.Rules/Partition.cs`
- Modify: `src/Gametest.Rules/Preset.cs`
- Create: `cluster/presets/across-the-border.json`
- Test: `tests/Gametest.Rules.Tests/PartitionTests.cs`, `tests/Gametest.Rules.Tests/PresetTests.cs`

**Interfaces:**
- Produces:
  - `public readonly record struct CellKey(int X, int Z)` with `public static CellKey Of(int xCm, int zCm)` (floor division by `Partition.CellSizeCm`).
  - `public sealed class Partition`:
    - `public const int CellSizeCm = 200_000`;
    - `public const int InertiaCm = 200`;
    - `public const int ShadowRangeCm = 10_000`;
    - ctor `Partition(IReadOnlyDictionary<CellKey, int> owners, int defaultOwner)`;
    - `int OwnerOf(int xCm, int zCm)`;
    - `int OwnerWithInertia(int current, int xCm, int zCm)`: returns another owner B only when `OwnerOf` gives B at the point and at the point moved ±`InertiaCm` along x and along z, otherwise `current`;
    - `IReadOnlySet<int> NeighboursWithin(int owner, int xCm, int zCm, int rangeCm)`: the other owners at the point moved ±range along x, along z and along both diagonals;
    - `IReadOnlyList<BorderSegment> Borders()`: each edge between two listed cells with different owners;
    - `IReadOnlySet<int> Servers`.
  - `public readonly record struct BorderSegment(int X1Cm, int Z1Cm, int X2Cm, int Z2Cm)`.
  - The `Preset` record gains:
    - `Partition Partition`, from the file's `"border": { "xCm": 0, "west": 1, "east": 2 }`. That fills cells X from −5 to 4 and Z from −5 to 4, by `X < xCm / CellSizeCm` → west, else east, with `defaultOwner` = west. `xCm` must be a multiple of `CellSizeCm`.
    - `bool ShowBorder` (`"showBorder"`, default false).
  - A preset without `"border"` gets a partition where every cell is server 1.
- `across-the-border.json`:
  - `name` "across-the-border";
  - places `(-500, 0, 9000)` and `(500, 0, -9000)`;
  - `"border": { "xCm": 0, "west": 1, "east": 2 }`;
  - `"showBorder": true`.
- `two-close.json` is unchanged; it parses to one server.

- [ ] **Step 1: Write the failing tests.**
  - `TheWestSideIsServerOne`: `OwnerOf(-1, 0) == 1`, `OwnerOf(0, 0) == 2`.
  - `StandingOnTheBorderDoesNotFlip`: `OwnerWithInertia(1, 150, 0) == 1` and `OwnerWithInertia(1, 201, 0) == 2`.
  - `CrossingBackNeedsTheBandToo`: `OwnerWithInertia(2, -150, 0) == 2`.
  - `NeighboursAreSeenWithinRange`: `NeighboursWithin(1, -9_000, 0, ShadowRangeCm)` contains 2, and `NeighboursWithin(1, -11_000, 0, ShadowRangeCm)` is empty.
  - `TheBorderIsOneLineAtXZero`: every segment of `Borders()` has `X1Cm == X2Cm == 0`.
  - `AcrossTheBorderParses`: two servers, `ShowBorder` true, two places 10 m apart on either side.
  - `APresetWithoutABorderIsOneServer`: two-close's servers are `{1}`.
  - `ABorderOffTheGridIsRefused`: `xCm: 100` throws `InvalidDataException`.
- [ ] **Step 2: Run them to see them fail.** `dotnet test --filter "FullyQualifiedName~Partition|FullyQualifiedName~Preset"`, which fails to compile.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the full suite and the strict build.** `dotnet build -c Release -warnaserror` and `dotnet test -c Release`: 0 warnings, all pass.
- [ ] **Step 5: Commit.** `git commit -m "The partition: who owns a point, with an inertia band, and the preset's border"`

### Task 2: The messages, the turn clock and the cell's hand-over

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs`, `src/Gametest.Rules/Protocol/Subjects.cs`, `src/Gametest.Rules/Protocol/Codec.cs`, `src/Gametest.Rules/Cell.cs`
- Create: `src/Gametest.Rules/TurnClock.cs`
- Test: `tests/Gametest.Rules.Tests/CellTests.cs`, `tests/Gametest.Rules.Tests/Protocol/*` (as existing), `tests/Gametest.Rules.Tests/TurnClockTests.cs`

**Interfaces:**
- Consumes: `Partition`, `Preset` (Task 1).
- Produces — client messages (union tags):
  - `TestInfo(int CellServer, BorderSegment[] Borders)` as union tag 4. It is sent reliable to a player on join and on adoption, only when the preset's `ShowBorder` is true. `BorderSegment` gains MessagePack keys.
- Produces — internal NATS messages (MessagePack, not in the client union):
  - `JoinRequest(int PlayerId)` and `JoinReply(int Server, State Place)`;
  - `AssignmentRequest()` and `AssignmentReply(string PresetJson)`, so the cell servers parse the same preset as the world module;
  - `HandOver(int PlayerId, State State, uint? LastTurn)`;
  - `Route(int PlayerId, int Server)`;
  - `Shadows(int FromServer, Other[] Players)`.
- Produces — `Subjects`:
  - `string Cell(int server, string kind)`, which gives `cell.<n>.joined|left|state|handover|shadows`;
  - `WorldJoin = "world.join"`, `WorldLeft = "world.left"`, `WorldAssignment = "world.assignment"`;
  - `GatewayRoute = "gateway.route"`;
  - `ToPlayer` unchanged.

  The old `cell.1.*` constants are removed.
- Produces — `Codec`: `byte[] EncodeInternal<T>(T message)` and `T DecodeInternal<T>(byte[] data)` for the internal messages (throwing `MessagePackSerializationException` on bad data, as `Decode` does).
- Produces — `TurnClock`: `public static uint TurnAt(DateTimeOffset now)` = whole 100 ms periods since 1 January 2026 00:00 UTC. Every cell server uses it, so turns agree across servers.
- Produces — `Cell` changes:
  - `Welcome Join(int playerId, State place, string serverCommit)`: the place now comes from the world module.
  - `HandOver? Release(int playerId)`: removes the player **without** any `PlayerLeft`, and returns its whole state.
  - `void Adopt(HandOver handOver)`.
  - `IReadOnlyList<(int PlayerId, State State)> Members`.
  - `void SetShadows(int fromServer, Other[] players, uint turn)`: replaces that server's shadows. Shadows older than 5 turns are dropped.
  - `Tick(uint turn)`: takes the turn from the host, and lists own members and live shadows as `Other`s.

  The `Leave` behaviour is unchanged.

- [ ] **Step 1: Write the failing tests.**
  - `ReleaseSendsNoLeave`: after `Release`, the other member's next `Tick` lists no released player, and no `PlayerLeft` was produced anywhere.
  - `AdoptKeepsTheWholeState`: state and `LastTurn` are carried, so an older `PlayerState` is still ignored after adoption.
  - `AStateForAReleasedPlayerIsIgnored`.
  - `ShadowsAppearInTheWorldState` and `ShadowsExpireAfterFiveTurns`.
  - `TurnsComeFromTheClock`: 1 January 2026 00:00:00.250 UTC gives turn 2.
  - `TestInfoRoundTrips` and `HandOverRoundTrips` through the codec.
  - Existing Cell tests updated to `Join(id, place, commit)` and `Tick(turn)`.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement.** The server programs will not compile until Task 3 and Task 4. Keep the solution building by adapting `CellHost` and `GatewayHost` minimally, so that they still run one server. The real change is in the next tasks.
- [ ] **Step 4: Run the full suite and the strict build.** Both pass.
- [ ] **Step 5: Commit.** `git commit -m "The border's messages, one turn clock for all servers, and a cell that hands a player over"`

### Task 3: The service host and its world module

**Files:**
- Create: `src/Gametest.ServiceHost/Gametest.ServiceHost.csproj`, `src/Gametest.ServiceHost/Program.cs`, `src/Gametest.ServiceHost/WorldHost.cs`
- Create: `src/Gametest.Rules/World.cs`
- Modify: `Gametest.slnx`
- Test: `tests/Gametest.Rules.Tests/WorldTests.cs`

**Interfaces:**
- Consumes: `Preset`, `Partition` (Task 1); `JoinRequest`, `JoinReply`, `AssignmentReply`, `Subjects` (Task 2).
- Produces:
  - `World` (pure, in the rule library):
    - ctor `World(Preset preset)`;
    - `JoinReply Join(int playerId)`: the lowest free place index, as the cell did before, and `Server = preset.Partition.OwnerOf(place)`;
    - `void Leave(int playerId)`;
    - throws on a double join, as `Cell.Join` did.
  - `WorldHost` answers NATS requests on `world.join` and `world.assignment`, and subscribes to `world.left`. Its stamp line is `service host <commit>, preset <name>`. Same structure as `CellHost`: one loop touches `World`, and the subscriptions queue. A failed part ends the program non-zero.
  - The project references the rule library and NATS.Net, as the cell server does.
- [ ] **Step 1: Write the failing tests.**
  - `PlayersGetPlacesInOrder`: the first player is server 1 at the west place, the second is server 2 at the east place.
  - `ALeftPlaceIsGivenAgain`.
  - `ADoubleJoinThrows`.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement** `World`, then `WorldHost` and `Program`. `Program` reads `PRESET` and `NATS_URL` like the cell server, and SIGTERM ends it cleanly.
- [ ] **Step 4: Run the strict build, the full suite, and a run** against a local `nats:2`:
  - `dotnet run --project src/Gametest.ServiceHost` prints its stamp line;
  - `nats req world.assignment ''`, or a 10-line C# probe that is not committed, gets the preset back.
- [ ] **Step 5: Commit.** `git commit -m "The service host and its world module, which places players and owns the partition"`

### Task 4: Cell servers that hand over and cast shadows, and a gateway that switches

**Files:**
- Modify: `src/Gametest.CellServer/CellHost.cs`, `src/Gametest.CellServer/Program.cs`, `src/Gametest.Gateway/GatewayHost.cs`, `src/Gametest.Gateway/Program.cs`
- Create: `src/Gametest.Rules/Routes.cs`
- Modify: `cluster/compose.yml`, `tools/publish-cluster.sh`, `tools/cluster.sh` (default preset `across-the-border`)
- Test: `tests/Gametest.Rules.Tests/RoutesTests.cs`

**Interfaces:**
- Consumes: Tasks 1 to 3.
- Produces — `Routes` (pure):
  - `void Set(int playerId, int server)`;
  - `int? ServerOf(int playerId)`;
  - `bool Remove(int playerId)`.
- Produces — the cell server:
  - reads `CELL_SERVER_ID` (1 or 2, required; any other value exits 1 with a line in words);
  - requests `world.assignment`, retrying every second until answered, and parses the preset from the reply;
  - subscribes to `cell.<id>.>`.
- On a join (`cell.<id>.joined`, whose envelope payload carries the `JoinReply`'s place), the cell server:
  - logs `client joined <id>`;
  - sends `Welcome`;
  - sends `TestInfo` if `ShowBorder`.
- Each turn, with `TurnClock.TurnAt(now)`, the cell server:
  1. for each member whose `OwnerWithInertia(id, pos)` is another server B: calls `Release`, publishes `HandOver` to `cell.<B>.handover`, and logs `handed over <player> to <B>`;
  2. publishes to `cell.<B>.shadows`, for each neighbour B, the members within `ShadowRangeCm` of B;
  3. ticks.
- On `cell.<id>.handover`, the cell server:
  - calls `Adopt`;
  - publishes `Route(player, id)` to `gateway.route`;
  - logs `adopted <player> from <A>`;
  - sends `TestInfo` if `ShowBorder`.
- Produces — the gateway:
  - **On connect:** requests `world.join` (2 s timeout; on no answer, disconnects the peer with the reason "no world server"), stores the route, and publishes `cell.<server>.joined` with the place.
  - **Messages from the client:** sends states to `cell.<route>.state`.
  - **On `gateway.route`:** changes the route and logs `switched <player> to cell server <n>`.
  - **On disconnect:** publishes `cell.<route>.left` and `world.left`.
  - It sends nothing new to the client.
- `compose.yml`:
  - adds `servicehost`, `cellserver-1` and `cellserver-2` (`CELL_SERVER_ID` 1 and 2), all on the host network, with `PRESET` passed to the service host and both cell servers;
  - the service `cellserver` is removed;
  - the default preset is `across-the-border`.
- `publish-cluster.sh` publishes the service host to `servicehost/`.
- [ ] **Step 1: Write the failing tests** for `Routes`: `ARouteIsSetAndChanged` and `ARemovedRouteIsGone`.
- [ ] **Step 2: Run them to see them fail. Implement `Routes`, then the two hosts.**
- [ ] **Step 3: Strict build and full suite.**
- [ ] **Step 4: Live run** on a compose project of your own, on a Docker bridge network, never touching the owner's containers:
  - publish the cluster to a scratch folder;
  - start it with `across-the-border`;
  - start two smoke clients (`--smoke --smoke-seconds=60`) and one timeline client walking player 1 across the border. Use a scratch timeline file: `move_forward` from frame 30 to frame 90, which is 10 m east, so player 1 crosses x = 0.

  **Expected:**
  - `client joined` on both cell servers;
  - `handed over 1 to 2` on cell server 1, `adopted 1 from 1` on cell server 2, and `switched 1 to cell server 2` on the gateway;
  - the timeline client exits 0, and its own log shows world states received after the switch.

  Quit a client during a second crossing. The logs then show it gone, with no repeated warnings.
- [ ] **Step 5: Commit.** `git commit -m "Two cell servers: a player walking across the border is handed over, and the gateway switches"`

### Task 5: The border on the client's screen

**Files:**
- Modify: `client/Match.cs`
- Create: `client/BorderView.cs`

**Interfaces:**
- Consumes: `TestInfo` (Task 2).
- Produces:
  - On `TestInfo`, the match shows `cell server <n>` in the top-right corner (the top-left already shows `Player <id>`), and draws each `BorderSegment` as a thin line, 5 cm wide and 1 cm above the ground, in a colour that stands out from the grid.
  - A later `TestInfo` replaces both.
  - Without a `TestInfo`, nothing is drawn: two-close looks as before.
  - Nothing else in the client changes. In particular, no reaction to a hand-over exists, because the client is told nothing.
- [ ] **Step 1: Build** strict and Debug.
- [ ] **Step 2: Under `xvfb-run`, against your own bridge cluster** with `across-the-border`, record a movie of a timeline client that walks across.
  - **Expected:** the frames before and after the crossing show the line on the ground, and the corner changes from `cell server 1` to `cell server 2`.
  - **The other window:** a smoke client watching, recorded too, shows player 1 moving across the line without a jump. Read the positions from the frames around the crossing.
  - **Report:** the frame numbers you looked at.
- [ ] **Step 3: Commit.** `git commit -m "The test match shows the border and which cell server owns the player"`

### Task 6: CI — the cluster with two cell servers (controller; the owner's yes of 17 December 2026)

**Files:**
- Modify: `.github/workflows/ci.yml`, written by the controller through the shell.

**Interfaces:**
- The `cluster` job's step name and the header comment say that the service host is published too.
- The `smoke` job:
  - waits for `client joined` in the logs of `cellserver-1` or `cellserver-2`;
  - requires `cellserver-1 cellserver-2 gateway nats servicehost` running at the end.
- `judges.needs` is unchanged.
- [ ] **Step 1: Edit.** Validate the YAML.
- [ ] **Step 2: Commit.** `git commit -m "CI: the cluster with a service host and two cell servers"`

### Task 7: The pull request

- [ ] **Step 1: Push and open the pull request.** Push `border/pr1`. The pull request has base `skeleton/renderer`.
- [ ] **Step 2: Write the description.** It covers:
  - what the owner plays: the first sentence, in the steps of the design;
  - that `cluster.sh`'s default preset is now `across-the-border`;
  - the AI's own look at the frames, which is not evidence;
  - the push count against the 3 fix pushes.
- [ ] **Step 3: Wait for CI.** Report each check by name.
