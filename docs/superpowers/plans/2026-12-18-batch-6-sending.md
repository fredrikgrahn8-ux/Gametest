# Batch 6: What Is Sent to Each Player — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A cell server's message to each player fits in packets of at most 1000 bytes, carries only the players within 1 km, and sends each at a rate set by its distance, so measurement 1 with 300 bots gets world states through instead of 0.0 a second.

**Architecture:**
- The game rules are untouched. `Cell.Tick` still builds a full `WorldState` per player in memory.
- A new pure class in Rules, `Outbox` (one per receiver, kept by `CellHost`), turns that full state into wire messages:
  - positions, unreliable, in chunks;
  - what changes rarely, reliable, on change;
  - effects, reliable, on change;
  - entering and leaving range.
- A new pure class `View` (one per client and per bot) merges those messages back into the same `WorldState` snapshot the client's `Roster`, `PerceptionShown` and `BotMeasures` already read. So the client and the bot change only at their message switch.

**Tech Stack:** .NET 10, MessagePack, LiteNetLib (through the gateway, unchanged), Godot 4.7.1 .NET client, xUnit.

**Spec:**
- The owner's "Ja" of 18 December 2026 to the batch 6 proposal (the conversation; recorded in memory `batches-3-5.md`).
- `docs/game-concept.md` 16.4 and 16.5 (the three kinds of message; the rates by distance).
- `docs/steps.md` steps A9 and A10, pulled forward.
- The finding that prompted it: batch 3's live run (#47). At about 40 players and up, the gateway dropped every `WorldState` ("Unreliable packet size exceeded maximum"), and received was 0.0 a second.

## Global Constraints

- Strict build, CA1707 (no underscores in test names), no float `==` (S1244), no `System.Random` (S2245), new-code coverage ≥ 80 %.
- `Protocol.Version` becomes 3 in PR 6.1.
- New union tags on `IMessage`:
  - 9 `Positions`
  - 10 `Rarely`
  - 11 `Effect`
  - 12 `OutOfRange`

  Tags 0–8 keep their meaning. `WorldState` (tag 2) stays in the union but is no longer sent to clients.
- Every unreliable message to a client encodes (`MessagePackSerializer.Serialize<IMessage>`) to **at most 1000 bytes**, and each is complete on its own: it never needs another packet to be read.
- Server-to-server traffic (`ShadowCopies`, `Other`, NATS) is unchanged.
- `Cell`, its locks, shots and perception are unchanged. Every existing Rules and Logic test passes unedited, except tests that assert what `CellHost` sends.
- Range: an other within **100 000 cm (1 km)** of the receiver is in range. Membership is recomputed every **5 turns** (2 a second at 100 ms a turn). An other that drops out of range stays for **20 turns (2 s)** before `OutOfRange` is sent. An other back in range within those 20 turns is not re-entered.
- Rates, by the distance at the last recompute:
  - under 10 000 cm (100 m): every turn (10/s);
  - 10 000–30 000 cm: every 2nd turn (5/s);
  - 30 000–100 000 cm: every 10th turn (1/s).
- Ceiling: the `Positions` bytes to one receiver in one turn are at most **3000** (30 kB/s). When the others due exceed it, the farthest are left out. They stay due, and they go first in the next turn's order (nearest first among the overdue).
- Others are shown 150 ms behind through the existing `Interpolator` (unchanged).
- Owner-facing text and code are in English. Commits end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **A player who leaves the game while out of range or lingering** must get `PlayerLeft` and never come back from a stale `Rarely`, `Effect` or `Positions`. The `View` drops every id it has seen `PlayerLeft` for, as `Roster` does.
2. **Order:** reliable `Rarely`/`Effect` can arrive before or after the unreliable `Positions` of the same turn. A `View` that has `Rarely` but no position yet shows nothing for that id. One that has a position but no `Rarely` shows the other with default rarely-values (place 0, suit 100, body 0).
3. **An old `Positions` chunk after a newer one** (unreliable reordering) never moves an other backwards: the `View` keeps the highest turn per other.
4. **The full-form bot check** (30 bots, the border, cellserver-1 frozen and replaced) still finds no one twice and no one nowhere. Shadows across the border are others like any other. Bots that walk more than 1 km apart stop seeing each other, and that must not count as "nowhere" if they are still on a server.
5. **Effects of a hit** (`You.HitDamage`) are lost if they ride on an unreliable chunk that is dropped. `You` rides on every turn's first chunk, as today. A lost `You` only loses the flash, as the protocol already says.

---

## Pull request 6.1: three kinds of message, packets of at most 1000 bytes

Branch `batch6/pr1-split`, from `batch3/pr2-bots` (#47).

### Task 1: the messages, `Outbox` without range, `View`

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs`: Version 3 and the records below.
- Create: `src/Gametest.Rules/Sending/Outbox.cs`, `src/Gametest.Rules/Sending/View.cs`
- Test: `tests/Gametest.Rules.Tests/Sending/OutboxTests.cs`, `tests/Gametest.Rules.Tests/Sending/ViewTests.cs`

**Interfaces (Produces):**
```csharp
[MessagePackObject] public readonly record struct Moved([property: Key(0)] int PlayerId, [property: Key(1)] State State);
[MessagePackObject] public sealed record Positions([property: Key(0)] uint Turn, [property: Key(1)] Moved[] Others, [property: Key(2)] You? You = null) : IMessage;      // tag 9, unreliable
[MessagePackObject] public sealed record Rarely([property: Key(0)] int PlayerId, [property: Key(1)] byte Place, [property: Key(2)] byte NoticesYou, [property: Key(3)] byte Suit, [property: Key(4)] byte Body) : IMessage; // tag 10, reliable
[MessagePackObject] public sealed record Effect([property: Key(0)] int PlayerId, [property: Key(1)] byte YourLock, [property: Key(2)] bool Marked, [property: Key(3)] byte WarnPercent) : IMessage; // tag 11, reliable
[MessagePackObject] public sealed record OutOfRange([property: Key(0)] int PlayerId) : IMessage; // tag 12, reliable (used from PR 6.2)

public sealed class Outbox(int receiverId)
{
    public const int MaxPacketBytes = 1000;
    // Everything to send to the receiver after this turn's full state, reliable ones first.
    public IReadOnlyList<(bool Reliable, IMessage Message)> Next(WorldState full, State receiver);
}

public sealed class View(int ownId)
{
    // Takes any message from the gateway; returns the snapshot when a Positions made it news (null otherwise),
    // and which ids got a new state from it.
    public (WorldState Snapshot, IReadOnlySet<int> Moved)? Take(IMessage message);
}
```

- [ ] **Step 1: failing tests**

`OutboxTests`:
- `AFirstTurnSendsRarelyAndEffectForEveryOtherThenPositions`: 3 others give 3 `Rarely`, 3 `Effect` (all reliable), then one `Positions`.
- `AnUnchangedOtherSendsOnlyItsPosition`: the second `Next` with the same values gives only `Positions`.
- `ASuitChangeSendsOneRarely`: suit 100 → 70 gives one `Rarely`.
- `ALockStepSendsOneEffect`: `YourLock` 3 → 4 gives one `Effect`.
- `ThreeHundredOthersSplitIntoPacketsOfAtMostAThousandBytes`: every unreliable message serialized as `IMessage` is ≤ 1000 bytes; the union of the chunks' ids is all 300 exactly once; every chunk has the same `Turn`; only the first carries `You`.
- `NoOthersStillSendsOnePositionsWithYou`

`ViewTests`:
- `RarelyThenPositionsShowsTheMergedOther`: the `Other` in the snapshot has the place, suit, body, notices, lock, mark, warn and state.
- `PositionsWithoutRarelyShowsDefaults` (Review Focus 2).
- `AnOlderChunkNeverMovesAnOtherBack` (Review Focus 3).
- `PlayerLeftIsNeverShownAgainEvenAfterALateRarely` (Review Focus 1).
- `MovedListsOnlyTheIdsInThisPositions`
- `TwoChunksOfOneTurnGiveTwoSnapshots`: each snapshot has `Turn` = the chunk's turn and all known others. The second has the same turn and is not "older".

- [ ] **Step 2:** run and see them fail: `dotnet test tests/Gametest.Rules.Tests --filter "FullyQualifiedName~Sending"`.
- [ ] **Step 3: implement.**
  - `Outbox` keeps the last `Rarely` and `Effect` it sent per id.
  - Chunking adds `Moved` entries while `MessagePackSerializer.Serialize<IMessage>(chunk).Length <= 1000`. Measure, don't estimate.
  - `View` keeps per id the newest `(Turn, State)`, the last `Rarely`, the last `Effect` and the departed set.
  - Its snapshot is a `WorldState(turn, Other[], You)`. It lists every known id with a state, built with `new Other(id, state, NoticesYou, Place, YourLock, Marked, WarnPercent, Suit: s, Body: b)`.
  - `PlayerLeft` goes into the departed set and removes the id.
- [ ] **Step 4:** tests pass. Run the strict build.
- [ ] **Step 5:** commit "A player's world goes out as positions, rare changes and effects, in packets of at most 1000 bytes".

### Task 2: the cell server sends through `Outbox`; the client and the bot read through `View`

**Files:**
- Modify:
  - `src/Gametest.CellServer/CellHost.cs` (line ~213: the `cell.Tick` loop; an `Outbox` per player created on join and dropped on leave);
  - `client/Match.cs` (`OnReceived`);
  - `src/Gametest.Rules/BotCheck/BotTally.cs`;
  - `src/Gametest.Bot/Program.cs` if it switches on messages;
  - every other place that pattern-matches `WorldState` on the client side (`grep -rn "case WorldState" src client`).
- Test: `tests/Gametest.Rules.Tests/BotCheck/BotTallyTests.cs` (extend).

**Interfaces (Consumes):** `Outbox.Next`, `View.Take` from Task 1.

- [ ] **Step 1: failing tests.**
  - `BotTallyCountsTurnsNotChunks`: two `Positions` of turn 7 and one of turn 8 give `WorldStates == 2`.
  - `BotTallyFeedsMeasuresTheMergedSnapshot`.
- [ ] **Step 2: implement.**
  - `CellHost` replaces `toPlayers.Add((playerId, false, message))` with the outbox's list in order. The down-byte count for `ServerFigures` keeps counting every encoded payload it sends.
  - `Match.OnReceived` routes `Positions`/`Rarely`/`Effect`/`OutOfRange`/`PlayerLeft` into `View.Take`. When it returns a snapshot, it runs the existing `WorldState` branch body on the snapshot, but adds an interpolator sample only for ids in `Moved`. `PlayerLeft` keeps its own branch as well (`roster.Leave`).
  - `BotTally` does the same, counting distinct turns.
- [ ] **Step 3: verify, live.**
  - On the isolated bridge network (`scratchpad/full7/iso.py`, a new subnet 95), publish the cluster (`tools/publish-cluster.sh`). Run 300 crowd bots for 60 s.
  - Record measurement 1's lines, especially `received:`.
  - Run the full-form bot check once (`tools/bot-check.sh` in the bridge set-up): no one twice, no one nowhere.
- [ ] **Step 4:** run the strict build and all tests. Build the client (`dotnet build client/`). Draw the frames (`tools/draw-frames.sh`, GPU Weston) and compare with the last approved baselines through `tools/frames-judge.sh`: they must be within tolerance (nothing visible should change).
- [ ] **Step 5:** commit "The cell server sends each player its world in the three kinds, and the client and the bot put it back together".

**PR 6.1 body:** the owner plays one match with two windows (`play.ps1`): others move as before, the place label, suit and lock still show. Run `bots <n> 300 -Load` and read `received`. The sentences and the reply form are below.

## Pull request 6.2: only those within 1 km

Branch `batch6/pr2-range`, on `batch6/pr1-split`.

### Task 3: range in `Outbox`, with a grid

**Files:**
- Create: `src/Gametest.Rules/Sending/Neighbourhood.cs`, a grid of 100 000 cm squares built once per recompute turn from every player's and other's state; `Within(State at, int radiusCm)` returns ids.
- Modify: `Outbox.cs`. `Next(WorldState full, State receiver, Neighbourhood? grid)`: on turns where `full.Turn % 5 == 0` the in-range set is recomputed from the grid.
- Modify: `CellHost.cs` builds one `Neighbourhood` per recompute turn from the union of all receivers' full states and their own states.
- Test: `NeighbourhoodTests.cs`, `OutboxRangeTests.cs`

- [ ] **Step 1: failing tests.**
  - `AnOtherBeyondAKilometreIsNeverSent`
  - `AnOtherAtExactlyAKilometreIsInRange` (≤ 100 000 cm)
  - `EnteringSendsRarelyAndEffectOnce`
  - `LeavingSendsOutOfRangeAfterTwentyTurns`
  - `ComingBackWithinTheLingerSendsNothingNew`
  - `RangeIsOnlyRecomputedEveryFifthTurn`
  - `NeighbourhoodFindsAcrossSquareEdges`: a point 1 cm on either side of a square's edge.
  - In `ViewTests`: `OutOfRangeRemovesButALaterRarelyBringsBack`. This differs from `PlayerLeft`: a later `Rarely` + `Positions` shows the other again.
- [ ] **Step 2: implement.** Distances use the same integer `DistanceCm` as `Cell`: move it to a shared internal helper if needed, without changing it.
- [ ] **Step 3:**
  - Run all tests and the strict build.
  - Live: 300 crowd bots, and the full-form bot check once (Review Focus 4). If the bot check counts players more than 1 km apart as nowhere, `BotMeasures`' "nowhere" must mean "on no server", as its definition says. Fix the reading, not the range.
- [ ] **Step 4:** commit "Each player is sent only the others within a kilometre, recomputed twice a second".

## Pull request 6.3: rates by distance and the 30 kB/s ceiling

Branch `batch6/pr3-rates`, on `batch6/pr2-range`.

### Task 4: rates and the ceiling in `Outbox`

**Files:**
- Modify: `Outbox.cs` (bands from the distance at the last recompute; a per-id "last sent turn"; the 3000-byte ceiling per turn over all chunks).
- Test: `OutboxRateTests.cs`

- [ ] **Step 1: failing tests.**
  - `NearIsSentEveryTurn`, `MiddleEveryOtherTurn`, `FarEveryTenthTurn`. Use 50 m, 200 m and 600 m, and count over 20 turns: 20, 10, 2.
  - `TheBandEdgesBelongToTheFartherBand`: 10 000 cm is middle; 30 000 cm is far.
  - `OverTheCeilingTheFarthestWaitAndGoFirstNextTurn`: 300 near others at 1 m apart exceed 3000 bytes. The left-out ids are sent in the next turn before others that are due.
  - `ANewlyEnteredOtherIsSentInItsFirstTurn`
- [ ] **Step 2:** implement.
- [ ] **Step 3:**
  - Run all tests and the strict build.
  - Live: 300 crowd bots (measurement 1). Expect down ≤ 30 kB/s per client.
  - Run the full-form bot check once.
  - Draw the frames and judge them (two-close: both players within 100 m, so nothing changes).
- [ ] **Step 4:** commit "Others are sent ten, five or once a second by distance, and never more than 30 kB/s".

### After the tasks (controller)

- **Three pull requests, stacked:**
  - 6.1 on `batch3/pr2-bots` (#47);
  - 6.2 on 6.1;
  - 6.3 on 6.2.

  Each body has the owner's play section and the AI's live figures (labelled as the AI's report, not evidence).
- **6.3's body:** the owner runs `bots <n> 300 -Load` and reads measurement 1 (median, p99, longest, down, up, received).
- **A finding to report, not fix:** at 1/s a far other's interpolated movement lags up to about 1.15 s.
- **Drafted sentences** for `sentences/sending.feature`. The owner puts these on main; the AI never edits `sentences/`:
  ```
  Feature: What is sent to each player
    Scenario: Three hundred bots get their world
      Given the cluster of this pull request
      When I run "bots <n> 300 -Load"
      Then measurement 1 says each bot got at least 9 world states a second of 10
      And per client down is at most 30 kB/s
    Scenario: A match looks as before
      Given two windows on the match
      When one walks around the other
      Then the other moves smoothly and its place, suit and lock show as before
  ```
- **The scene frames:** if a frame differs beyond tolerance, stop and tell the owner before any re-approve.
