# The border: a hand-over waits for the giver's accepted report — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The bot check's *twice* can no longer come from a cell move. A cell server sends a hand-over only after the world module has accepted a report of its players without the player it hands over.

**The fault (seen on #25, push 1: `twice 1`, with 2 cell moves).**
1. A cell move gives a server a new fencing number.
2. In the same turn, the giver releases a player and reports its players without them, under its earlier number.
3. The world module answers *Stale* and writes nothing.
4. The hand-over has already gone, so the taker's report with the player is accepted.
5. Until the giver's next accepted report, the registry's history has the player under both servers.

Nothing was seen in the game, but the bot check is right to count it: the registry said two owners.

**Architecture:**
- A report gets a number. The world module's reply echoes it.
- Each released player's hand-over is **held** with the number of the first report that leaves them out.
- A hand-over is sent only when a report with that number or a later one is **accepted**.
- In a turn with a held hand-over, the report goes as a NATS request and is awaited for at most 40 ms. So in the usual case the hand-over still leaves in the same turn, right after the report's write.
- If the reply is *Stale*, the server takes its new number and map, reports again under the new number, and awaits that reply within the same 40 ms.
- If no accepted reply comes in time, the hand-over stays held. The server then reports every turn, and the hand-over goes with the first accepted reply.
- The world module writes before it replies, so the giver's claim without the player is in the history before the hand-over leaves.

**Tech Stack:** .NET 10, NATS.Net 3.4.1, MessagePack 4.1.1. No new component.

**Spec:** `docs/superpowers/specs/2026-12-17-the-border-design.md`:
- goal 10 and call 3 (*a player twice* is owned by two servers in the same registry history);
- goal 6 (the client notices nothing).

**Stacking:** branch `border/hand-over-after-report` from `border/pr6` (#25), with the pull request's base `border/pr6`. **No change to `ci.yml`** (the owner's condition).

## Global Constraints

- **The three counts must be zero:** twice, nowhere, stale writes (design, call 3). The fix may not loosen how the bot check counts.
- **The client notices nothing** (goal 6). The hand-over may be delayed only by the report's round trip. Measurement 4 is compared before and after.
- **PR5's order holds:** within a turn, a server's report goes out before any of its hand-overs.
- **The world module writes before it replies,** and it keeps doing so.
- **Strict build.** Warnings are errors, the analyzers are latest-recommended, nothing is silenced, and CA1707 applies to test names.
- **Locked paths are not touched:** `.github/` and `thresholds/` among them.
- **The owner's cluster** (containers named `5e395c7…`, or any the owner starts on the host network) is never touched. Live runs use scratch compose projects on their own bridge network.

## Decisions

| What | Value |
|---|---|
| Report number | `long Number`, counted from 1 by each cell server. It is `OwnedReport` key 4 and `OwnedReply` key 3. The default is 0, which a held hand-over never matches. |
| Wait | 40 ms in all, for the report's reply and one re-report after a *Stale*, inside the 100 ms turn. |
| Release rule | An *Accepted* reply for report *n* sends every hand-over held at a number ≤ *n*. *Stale* sends nothing. *Replaced* drops every held hand-over, because the server stops. |
| Held too long | A hand-over held for more than 10 turns (1 s) is logged once: `cell server <n> holds the hand-over of <player>: no accepted report`. It stays held. |
| Forwarding | The gateway keeps sending the player's states to the giver until the hand-over is sent, and the giver's bridge follows them as before. The `forwards` entry is set when the hand-over is sent, not when the player is released. |

## Review Focus

1. **The world module is slow to answer** (PostgreSQL busy). The hand-over waits a turn or more and is still sent once, not twice. Test: `HandOverHoldTests`, a late accepted reply (Task 1).
2. **A Stale reply, then an accepted one, within the 40 ms.** The hand-over goes in the same turn. Test: Task 1 at the rule level; the live runs at the host level.
3. **The giver is replaced while a hand-over is held.** Nothing is sent, and the player is taken up by the survivor as before. Test: `ReplacedDropsAll` (Task 1).
4. **A reply for an older report arrives after a newer one** (the inbox path). Releasing by "≤ n" makes the order harmless. Test: `AnOlderAcceptedReplyReleasesOnlyItsOwn` (Task 1).
5. **Measurement 4 grows.** The hold adds only the round trip. The bot check's measurement 4 median should stay within about 50 ms of #25's (119–199 ms in CI). Task 2's live runs report it.

---

### Task 1: The hold, and the report's number (rule library)

**Files:**
- Create: `src/Gametest.Rules/HandOverHold.cs`
- Modify: `src/Gametest.Rules/Protocol/Internal.cs` (`OwnedReport.Number`, `OwnedReply.Number`)
- Test: `tests/Gametest.Rules.Tests/HandOverHoldTests.cs`, plus additions to `tests/Gametest.Rules.Tests/Protocol/CodecTests.cs`

**Interfaces:**
- Produces:
  - `OwnedReport(int Server, long Fence, int[] Players, CellLoad[]? Loads = null, long Number = 0)`, with Number at key 4.
  - `OwnedReply(Verdict Verdict, long Fence, PartitionMap Map, long Number = 0)`, with Number at key 3.
  - `public sealed class HandOverHold`, with:
    - `void Hold(int target, HandOver handOver, long report, uint turn)`. A second hold of the same player replaces the first.
    - `IReadOnlyList<(int Target, HandOver HandOver)> Release(long report, Verdict verdict)`, which follows the release rule.
    - `void Drop()`, `bool IsEmpty` and `int Count`.
    - `IReadOnlyList<int> HeldLongerThan(uint turn, uint turns)`, the players held more than `turns` turns at `turn`, each named once only, across calls.

- [ ] **Step 1: Write the failing tests:**
  - `AnAcceptedReplyReleasesWhatWasHeldAtOrBeforeIt`: hold players 4 at report 3 and 5 at report 5. `Release(4, Accepted)` gives 4 only. `Release(5, Accepted)` gives 5. A further release gives nothing.
  - `StaleReleasesNothing`.
  - `ReplacedDropsAll`: after `Release(9, Replaced)` the hold is empty, and nothing was returned.
  - `AnOlderAcceptedReplyReleasesOnlyItsOwn`: hold player 4 at report 7. `Release(6, Accepted)` gives nothing, and `Release(7, Accepted)` gives 4.
  - `AHoldOfTheSamePlayerReplacesTheEarlier`.
  - `HeldLongerThanNamesEachOnce`: held at turn 100, then checked at turns 105, 111 and 120 with 10 turns. That gives `[]`, then `[4]`, then `[]`.
  - `ReportAndReplyKeepTheirNumber`, in CodecTests: both round-trip `Number`, and an old encoding without it reads as 0.
- [ ] **Step 2: Run** `dotnet test tests/Gametest.Rules.Tests --filter "FullyQualifiedName~HandOverHold|FullyQualifiedName~CodecTests"`. Expected: the build fails, or CodecTests fails on `Number`.
- [ ] **Step 3: Implement** `HandOverHold` and the two keys.
- [ ] **Step 4: Run** the filter, then run the strict build and the whole suite. Expected: 0 warnings, all pass.
- [ ] **Step 5: Commit:** "A hand-over can be held until a numbered report is accepted".

### Task 2: The cell server holds, and the world module echoes the number

**Files:**
- Modify:
  - `src/Gametest.CellServer/CellHost.cs` (`HandOverLeavers`, `ReportAsync`, `TurnAsync`, `TakeVerdict`);
  - `src/Gametest.ServiceHost/WorldHost.cs` (`HandleOwnedAsync`, which echoes `report.Number` in its `OwnedReply`).

**Interfaces:**
- Consumes `HandOverHold` and the two `Number` keys from Task 1.

- [ ] **Step 1: The cell server.**
  - `HandOverLeavers` releases as now, but puts each hand-over in a `HandOverHold` at the number of this turn's coming report, instead of adding it to `toServers`.
  - `ReportAsync`:
    - numbers each report;
    - also reports when the hold is not empty, even if nothing changed.
  - When the hold is not empty, the report goes as `RequestAsync` on `Subjects.WorldOwned`, with a total budget of 40 ms:
    - its reply goes through `TakeVerdict`, and then `hold.Release(number, verdict)`;
    - after a *Stale* the server takes the new number and map, as `TakeVerdict` does today, and reports once more within the budget;
    - the released hand-overs are added to `toServers` after the report, with `forwards` set then. This keeps PR5's order: the report first, then the hand-overs.
  - When the hold is empty, the report goes as now, with `replyTo` set to the inbox.
  - A reply from the inbox (`IncomingKind.Verdict`) also calls `hold.Release` with its number, so a late reply sends the hand-overs in the turn that reads it.
  - *Replaced* calls `Drop()` before the server stops.
  - Log the message from the decisions table through `HeldLongerThan(turn, 10)`, once a turn.
- [ ] **Step 2: The world module** echoes `report.Number` in its `OwnedReply`. Nothing else in it changes.
- [ ] **Step 3: Strict build and all tests.** Expected: 0 warnings, all pass.
- [ ] **Step 4: Live checks** in a scratch compose project on its own bridge network. Run `tools/bot-check.sh` **5 times**, giving it the gateway's and the registry's bridge addresses through `BOT_CHECK_GATEWAY` and `BOT_CHECK_REGISTRY`.
  - Expected each time: green with `twice 0, nowhere 0, stale writes 0`, and hand-overs and cell moves at or over the owner's floors (15 and 1).
  - Put all five runs' lines in the report, including measurement 4, with the median compared to #25's.
  - If any run shows `twice` above 0, stop and report it, with the cluster's log lines around it.
- [ ] **Step 5: Commit:** "A cell server hands a player over only after the world module has accepted its report without them".

### After the tasks (the controller)

- The pull request goes into `border/pr6`, with no `ci.yml` change. Its description gives:
  - the fault and the fix;
  - the five local runs;
  - measurement 4 before and after.
- The owner reads `botcheck` on the pull request itself. Whether the fault comes back is shown by later pull requests' runs.
