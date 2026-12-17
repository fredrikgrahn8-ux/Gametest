# The border, pull request 3: the cell manager — the border moves by load — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The world module's cell manager reads each cell server's load, splits a crowded cell in four down to 250 m and merges quiet ones again, moves cells at the edge from a loaded server to its neighbour, and lets cells drift back to the preset's assignment when the load is gone, so that the border moves by load and the drawn line moves with it.

**Architecture:**
- **The partition becomes a quadtree of leaves.**
  - Each leaf is a cell of 2 km, 1 km, 500 m or 250 m, with one owner.
  - `OwnerOf` still answers the one question, and nothing else in the cluster changes how it asks.
- **The cell manager is pure, in the rule library.**
  - Given the partition, the starting partition, each server's load per leaf and the time, it decides at most one change per call: a split, a merge, a move or a drift back.
  - The registry applies the change and gives new fencing numbers when ownership moves.
- **The hosts carry it.**
  - Cell servers add their load per leaf to the report they already send every second.
  - The service host runs the cell manager once a second, after the silence check.
  - A cell server whose players stand in a cell it no longer owns hands them over by the hand-over that already exists.
  - With `"showBorder"`, each player gets a fresh `TestInfo` when the map changes.

**Tech Stack:** .NET 10, NATS.Net 3.4.1, MessagePack 4.1.1, Npgsql 11.0.0, LiteNetLib 2.1.5, Godot 4.7.1 .NET, Docker Compose. No new component.

**Spec:** `docs/superpowers/specs/2026-12-17-the-border-design.md` (approved by the owner on 17 December 2026), read together with concept 16.3. The parts that apply:
- Goals 3 and 4;
- "Order of pull requests", item 3;
- "Calls the AI made", item 5 (the preset pins the start; drift back);
- "Left to the builder" (ceiling, floor, band; how cells are keyed).

**Stacking:** branch `border/pr3` from `border/pr2` (#18). The pull request's base is `border/pr2`.

## Global Constraints

- **Concept 16.3:**
  - "The cells can be split. A cell is 2 km at the largest. A cell over its ceiling is split in four, and those in four again, down to 250 m … Four cells with low load become one again."
  - "A cell server owns a contiguous group of cells. A server over its ceiling hands cells at the edge to a neighbor."
  - "Inertia. The assignment changes slowly, and an entity changes owner only when it is a bit into the neighbor's side."
- **"One question, one answer … who owns this point?"** All code outside `Partition` asks only `OwnerOf`, or `OwnerWithInertia` built on it.
- **Design call 5:**
  - The preset pins the starting assignment.
  - The cell manager moves cells only over the ceiling.
  - When the load falls under the floor, cells drift back, slowly.
  - The first sentence can still be played after this pull request.
- **Fencing (concept 16.10):** "a new one every time its cells change". Here that means a server gets a new number when its owned **area** changes: a move or a drift. A split or a merge changes the map's version, not the area.
- **The client notices nothing of a hand-over.** A moved cell's players are handed over by the existing hand-over, with no new `Welcome` and no `PlayerLeft`.
- **The border line follows the map** (design: "When the border moves, the drawn line moves with it"), only when the preset asks for it (`"showBorder": true`).
- **Strict build.** Warnings are errors, analyzers are latest-recommended, and nothing is silenced.
- **No `ci.yml` change in this pull request** (design: "Order of pull requests", item 3). Locked paths are never written.
- **The owner's cluster** (containers named `5e395c7…`) is never touched.

## Decisions this plan makes (left to the builder by the design)

| What | Value |
|---|---|
| Cell keys | `CellKey(int Level, int X, int Z)`. Level 0 is 2 km, 1 is 1 km, 2 is 500 m and 3 is 250 m. X and Z count cells of that level from the origin, with floor division. The old two-argument key becomes level 0. |
| Load | the number of a server's own players in a leaf. Shadows and bridges do not count. NPCs and fights come later. |
| Split ceiling | a leaf with **more than 8** players splits, unless it is at level 3. |
| Merge floor | four sibling leaves with one owner and **4 or fewer** players together merge. |
| Server ceiling | a server with **more than 20** players moves cells to a neighbour. |
| Move rule | One leaf moves per call. It must be on the edge, adjacent to the live neighbour that has the fewest players. With G the giver's players, R the receiver's and l the leaf's, a leaf may move only when G − l ≥ R + l: the giver stays at or above the receiver, so no move can call for its mirror. The edge leaves are tried from the most players down, and the first that fits moves. The giver must stay contiguous. An empty leaf never moves. A crowd that fills one 250 m leaf alone does not move: moving it would only move the overload. |
| Loads after a change of the map | A load entry whose key is not a current leaf is ignored. A leaf with no load entry from a report sent after the map's last change counts as unknown, and is neither merged nor moved. |
| Server floor | when every live server has **10 or fewer** players, one leaf whose owner differs from the starting partition's owner at that place goes back. |
| Pace | at most one move or drift every **5 s** in the whole world, which is the inertia of the assignment. A split or merge is allowed every second. |
| Where the figures live | in an optional `"cellManager"` block in the preset, with these defaults, so that the owner can move them without code. |
| Cells without players | they keep an owner. Concept 16.3's "cells without players have no server" is left for the milestone that starts cell servers on demand: an empty cell costs nothing today. |
| PostgreSQL schema | `cells` gains `level`. At start the service host drops and recreates the registry's tables; only `fence_seq` is kept. |

## Review Focus

1. **The border never oscillates.** A crowd that sits right on a moved cell's edge does not make the cell move back and forth. The 5 s pace, the gap between ceiling and floor, and the move rule's "giver stays above the receiver" all stop it. (Task 2, `ACrowdOnTheEdgeDoesNotMoveACellBackAndForth`)
2. **A move hands over every player in the moved leaf, and only those.** No player is lost or doubled. (Task 3, live run with the crowd probe; the counts are read from `owned` in PostgreSQL)
3. **The first sentence still plays.** With two players and no crowd, nothing splits, nothing moves, and the line is where the preset put it. (Task 2, `TwoPlayersChangeNothing`)
4. **A server that came back after a replacement** gets its cells back by drift, one leaf every 5 s, and the line comes back. (Task 2, `ARestartedServerGetsItsCellsBackByDrift`; Task 3 live run)
5. **Leaves of different sizes meet.** `OwnerOf`, `NeighboursWithin`, `Borders` and contiguity are right where a 250 m leaf touches a 2 km one, and on negative coordinates. (Task 1, `MixedLevelsMeetCorrectly`)

---

### Task 1: The partition as a quadtree of leaves

**Files:**
- Modify:
  - `src/Gametest.Rules/Partition.cs`
  - `src/Gametest.Rules/Protocol/Internal.cs` (`CellOwner` gains `[Key(3)] int Level = 0`)
- Test:
  - `tests/Gametest.Rules.Tests/PartitionTests.cs`
  - the protocol round-trip tests

**Interfaces:**
- Produces, `CellKey(int Level, int X, int Z)`:
  - `static CellKey Of(int level, int xCm, int zCm)`;
  - `int SizeCm` (200 000 >> Level);
  - `CellKey Parent`;
  - `IReadOnlyList<CellKey> Children` (four, in a fixed order);
  - `const int DeepestLevel = 3`.
- Produces, `Partition`:
  - **Constructor:** `Partition(IReadOnlyDictionary<CellKey, int> leaves, int defaultOwner)`. Leaves must not overlap; an overlap throws `ArgumentException`.
  - **`OwnerOf`** finds the leaf holding the point, from the deepest level up, else the default owner.
  - **`Leaves`** replaces `Owners`.
  - **`Partition Split(CellKey leaf)`** gives four children with the leaf's owner.
  - **`Partition Merge(CellKey parent)`** works only when all four children are leaves with one owner.
  - **`Partition Move(CellKey leaf, int to)`.**
  - **`IReadOnlyList<CellKey> EdgeLeaves(int owner, int neighbour)`**: the owner's leaves that share an edge, or part of one, with the neighbour's area, the default area included.
  - **`bool IsContiguous(int owner)`**: the owner's leaves are joined edge to edge. The default owner's unbounded area counts as one piece joined to every leaf that touches it.
  - **`Borders()`** handles mixed levels. It returns each stretch of edge between areas of different owners, joined into the longest straight segments, and the edge against the default area too.
  - **`Reassign`**, **`CellsOf`** (now counting leaves), **`FromMap`** and **`ToMap`** carry the level.
- Unchanged: `OwnerWithInertia` and `NeighboursWithin`, which are built on `OwnerOf`.

- [ ] **Step 1: Write the failing tests.**
  - **`SplitKeepsTheOwnerEverywhere`:** after splitting level-0 cell (−1, 0), `OwnerOf` is the same at 100 points spread over it.
  - **`SplitAndMergeRoundTrip`.**
  - **`MergeRefusesMixedOwners`.**
  - **`MoveOfA250mLeaf`:**
    - setup: split (0, −1, 0), then (1, −1, 0), then (2, −1, 0), then move (3, −1, 0), which is x −25 000..0 and z 0..25 000 cm, to server 2;
    - `OwnerOf(-100, 100)` is 2;
    - `OwnerOf(-30_000, 100)` is 1;
    - `Borders()` has a segment at x = −25 000 cm from z = 0 to 25 000, and one at z = 25 000 cm from x = −25 000 to 0;
    - the stretch of x = 0 from z = 0 to 25 000 is no longer a border.
  - **`MixedLevelsMeetCorrectly`:** `OwnerOf` and `NeighboursWithin` across a 250 m leaf beside a 2 km leaf, on both sides of the origin.
  - **`EdgeLeavesAreOnlyThoseTouchingTheNeighbour`.**
  - **`IsContiguousFindsAnIsland`:** a leaf of server 1 surrounded by server 2's leaves makes `IsContiguous(1)` false.
  - **`OverlappingLeavesAreRefused`.**
  - **`TheMapCarriesTheLevel`:** a round trip; an old `CellOwner` without the level key decodes as level 0.
  - The existing `Partition` tests still pass, with the level-0 key.
- [ ] **Step 2: Run them and see them fail.**
- [ ] **Step 3: Implement.** Keep the hosts compiling. The PostgreSQL `level` column is Task 3.
- [ ] **Step 4: Run the full suite and the strict build.** Both pass.
- [ ] **Step 5: Commit.** `git commit -m "The partition is a quadtree of leaves from 2 km down to 250 m, still answering who owns a point"`

### Task 2: The cell manager

**Files:**
- Create:
  - `src/Gametest.Rules/CellManager.cs`
  - `src/Gametest.Rules/CellManagerSettings.cs`
- Modify:
  - `src/Gametest.Rules/Registry.cs`
  - `src/Gametest.Rules/Preset.cs` (the optional `"cellManager"` block)
  - `src/Gametest.Rules/Protocol/Internal.cs`
- Test:
  - `tests/Gametest.Rules.Tests/CellManagerTests.cs`
  - `tests/Gametest.Rules.Tests/RegistryTests.cs`
  - `tests/Gametest.Rules.Tests/PresetTests.cs`

**Interfaces:**
- Consumes: Task 1's `Partition`.
- Produces, the messages:
  - `CellLoad(int Level, int X, int Z, int Players)`;
  - `OwnedReport` gains `[Key(3)] CellLoad[] Loads`, defaulting to empty, so an older report decodes.
- Produces, `CellManagerSettings`:
  - fields `SplitAbove = 8`, `MergeAtMost = 4`, `ServerCeiling = 20`, `ServerFloor = 10` and `Pace = 5 s`;
  - `Preset.CellManager`, parsed from `"cellManager": { "splitAbove", "mergeAtMost", "serverCeiling", "serverFloor", "paceSeconds" }`, each optional;
  - a bad value (negative, or a floor not under the ceiling) makes `Preset.Parse` throw `InvalidDataException`.
- Produces, `CellManager`:
  - **The call:** `CellChange? Decide(Partition now, Partition start, IReadOnlyDictionary<int, IReadOnlyDictionary<CellKey, int>> loads, IReadOnlySet<int> live, DateTimeOffset at)`.
  - **It is pure:** the time of the last move or drift is kept in the instance.
  - **Order:**
    1. **Split:** the most loaded leaf over `SplitAbove` and above level 3.
    2. **Merge:** quiet siblings at `MergeAtMost` or fewer.
    3. **Move**, by the move rule in the decisions table, only when the pace allows.
    4. **Drift**, only when every live server is at `ServerFloor` or under, and the pace allows. The leaf that goes back is the one closest to the start's border. If the start's owner there is not live, nothing drifts.
  - **What it returns:** `CellChange` is a record of `Kind` (Split, Merge, Move, Drift), `Key` and `To`. It is null when nothing is to change.
  - A move or drift that would make the giver non-contiguous is skipped. The next candidate is tried.
- Produces, `Registry` changes:
  - `Report` keeps the latest `Loads` of an accepted report;
  - a new method `PartitionChanged? Manage(DateTimeOffset now, Func<long> nextFence)` asks `CellManager` and applies the change;
  - a move or drift gives both servers new `Current` numbers and lists `Move(from, to)` in `Moves`;
  - a split or merge only raises the version;
  - `Registry(Partition start, CellManagerSettings settings)`.

- [ ] **Step 1: Write the failing tests** (`CellManagerTests`, with `start = SplitAtX(0, 1, 2)`):
  - **`TwoPlayersChangeNothing`:** one player on each side; 60 calls a second apart all give null.
  - **`ACrowdedCellSplitsDownTo250m`:**
    - 30 players in a 250 m square just west of x = 0;
    - the calls split the leaf holding them, level by level, until a level-3 leaf holds them;
    - after that there are no further splits of that leaf.
  - **`ACrowdMovesTheBorderPastThePlayers`:**
    - 40 players at x = −150 000 + i × 3 750 cm for i = 0..39 (z = 100), one player at −500 and one at +500;
    - the leaves split down to 250 m (about 7 players each);
    - then (3, −1, 0) moves, and 5 s later (3, −2, 0); then the rule stops further moves (20 − 7 < 15 + 7);
    - in the end `OwnerOf(-500, 100)` and `OwnerOf(500, 100)` are both 2, server 1 has 27 players and server 2 has 15, and nothing moves for 60 more calls;
    - this is the second sentence's scene.
  - **`OneCrowdedLeafDoesNotMove`:** 41 players in one 250 m leaf next to the border; it splits down to level 3, and no move follows.
  - **`ACrowdOnTheEdgeDoesNotMoveACellBackAndForth`:**
    - 24 players straddling x = 0, moving across it each call;
    - over 120 calls, no leaf is moved and then moved back within the next 10 calls;
    - at most one move per 5 s.
  - **`QuietSiblingsMerge`.**
  - **`TheCrowdGoneCellsDriftBack`:** after the crowd leaves, the leaves go back one per 5 s, and in the end the partition equals the start, after merges.
  - **`ARestartedServerGetsItsCellsBackByDrift`:** server 2 was replaced, and everything is server 1's. Then server 2 is live again with load 0. Cells drift back to it one per 5 s.
  - **`NoMoveToADeadServer`.**
  - **`TheGiverStaysContiguous`.**
  - **Preset tests:**
    - `TheCellManagerBlockIsOptional`;
    - `ABadCellManagerBlockIsRefused`.
  - **Registry tests:**
    - `AMoveGivesBothServersNewNumbers`;
    - `ASplitOnlyRaisesTheVersion`;
    - `LoadsOfARefusedReportAreNotUsed`.
- [ ] **Step 2: Run them and see them fail.**
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run the full suite and the strict build.** Both pass.
- [ ] **Step 5: Commit.** `git commit -m "The cell manager splits crowded cells, merges quiet ones, moves cells at the edge by load and lets them drift back"`

### Task 3: The hosts carry the cell manager; the live run

**Files:**
- Modify:
  - `src/Gametest.CellServer/CellHost.cs`
  - `src/Gametest.ServiceHost/WorldHost.cs`
  - `src/Gametest.ServiceHost/PostgresRegistryStore.cs`
  - `src/Gametest.ServiceHost/Program.cs` (settings from the preset)

**Interfaces:**
- Consumes: Tasks 1 and 2.
- **The cell server:**
  - Its report carries `Loads`: own members per leaf of the current partition.
  - **On a newer map:**
    - its players now in another server's area are handed over by the existing `HandOverLeavers`, with the inertia;
    - with `"showBorder"`, each member gets a new `TestInfo` with the new borders;
    - log `the map is now version <v>: <n> leaves, <m> of them mine`.
- **The service host:**
  - It runs `Manage` once a second in the same queued tick as the silence check, after it.
  - On a change, it saves the map and publishes `PartitionChanged`.
  - It logs one line per change, for example:
    - `split cell <level>/<x>/<z>`;
    - `merged cell <level>/<x>/<z>`;
    - `moved cell <level>/<x>/<z> from cell server <a> to <b> (load <a-load> against <b-load>)`;
    - `cell <level>/<x>/<z> drifts back to cell server <b>`.
- **`PostgresRegistryStore`:**
  - `cells` has `level int` in its key `(level, x, z)`;
  - at start the registry's tables are dropped and made again, and `fence_seq` is kept.

- [ ] **Step 1: Implement.** Hosts are coverage-excluded. The pure parts are tested in Tasks 1 and 2.
- [ ] **Step 2: Build strict, and run the full suite.**
- [ ] **Step 3: Live run on your own bridge cluster** with `across-the-border`.
  - **Setup:**
    - a scratch crowd probe, not committed, runs 40 protocol clients near x = −50 m, and later walks them away;
    - a Godot client is recorded watching from place 1, and a probe player holds place 2.
  - **Expected:**
    - splits down to 250 m, then moves of edge leaves from server 1 to server 2, at most one per 5 s;
    - the watcher's frames show the line move west past both players, and its corner change to `cell server 2` without a new `Welcome`;
    - after the crowd leaves, merges and drift bring the line back;
    - `owned` in PostgreSQL never lists a player under two servers in one version, nor a connected player under none for more than a second (read with `psql` during the run).
  - **Also:** freeze and replace cell server 1 with `tools/freeze-cell-server.sh` steps. After it restarts, its cells drift back, and the line comes back.
  - **Report:** frame numbers, log lines and the `psql` readings. Take everything down.
- [ ] **Step 4: Commit.** `git commit -m "The cell servers report their load per cell, the service host runs the cell manager, and the line follows the map"`

### Task 4: The pull request

- [ ] **Step 1: Push `border/pr3` and open the pull request** with base `border/pr2`.
- [ ] **Step 2: Write the description.**
  - **What the owner can check:**
    - the first sentence plays as before;
    - after `tools/freeze-cell-server.sh <n> 1`, the line comes back within about half a minute as the cells drift back to the restarted server.
  - **What waits for the bots:** the second sentence (bots crowd one side) waits for pull request 5. Until then, the AI's crowd run is its own look, not evidence.
  - **The figures** of the decisions table, and how the owner changes them in the preset.
  - **The push count.**
- [ ] **Step 3: Wait for CI.** Report each check by name.
