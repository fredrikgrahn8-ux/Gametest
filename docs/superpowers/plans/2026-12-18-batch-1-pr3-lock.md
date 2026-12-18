# Batch 1, pull request 3: marking and the lock — implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Tab marks the other player. The cell server builds a lock from 0 to 100 %, at a pace and up to a ceiling
set by how the target moves and how far away it is. The marker sees "Lock on Player 2: 37 %", and the marked
capsule gets a ring. Tab again lets go.

**Architecture:**
- **The lock's rule** goes in `src/Gametest.Logic/Lock.cs`.
- **The cell** (`src/Gametest.Rules/Cell.cs`) holds one lock per marking member and steps it every server turn
  (10 a second). It uses the target's movement, which it already computes from speed for the pilot.
- **The client** sends two new reliable messages, `Mark` and `ClearMark`. The `WorldState` to the marker carries
  the lock's quality on the target's `Other` entry, as a new key, 4.

**Tech Stack:** .NET 10, MessagePack, Godot 4.7.1 .NET, xunit.

**Spec:** `docs/superpowers/specs/2026-12-18-batch-1-roadmap.md`, pull request 3. The owner's
`sentences/sensor-lock.feature` on `main` is binding word for word.

## Global Constraints

- **Rates, in percentage points a second, by the target's movement:** still 5, walking 10, running 25. A server turn
  is 0.1 s.
- **The ceiling:**
  - Beyond 3000 cm (30 m), a still target can be locked to at most 40 % and a walking one to at most 70 %.
  - A running target can always reach 100 %.
  - Within 3000 cm, everything can reach 100 %.
  - When the ceiling falls below the lock, the lock sinks to the ceiling at the same rate.
- **Marking:** Tab (the new input action `mark`) marks the nearest other player within 10000 cm (100 m). The mark is
  lost when the target goes beyond 100 m or leaves. Tab again clears it, and the lock falls to 0 at once.
- **The text on screen is exact:** `Lock on Player <n>: <q> %`. `<q>` is the quality as a whole number, rounded down.
- **Integer arithmetic only.** Quality is kept in tenths of a percentage point (0 to 1000), so a still target gains
  5 tenths per turn.
- **The rules go in `src/Gametest.Logic`.** MessagePack keys are only added, never renumbered: new union tags 5
  (`Mark`) and 6 (`ClearMark`) on `IMessage`, and `Other` key 4 (`YourLock`, a byte from 0 to 100).
- **Locked paths are untouched.** Strict build. New `src/` code is at least 80 % covered. The bot check stays green.
- Commit messages are in English and end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

- **The target is on the neighbouring cell server**, a shadow. The lock still steps, using the shadow's movement.
  If the shadow's speed is not computed today, compute it the same way.
- **The marker is handed over to another cell server.** The lock is cleared, and the client shows no stale line,
  because the next `WorldState` has `YourLock` 0. This is written as a deferred item, not built further.
- **Tab with nobody within 100 m** does nothing, and does not throw.
- **A target that stops running at 60 m** with a full lock: the lock sinks to 40 % over 12 s. It does not jump.
- **`Mark` arriving twice, or `ClearMark` with no mark,** are both harmless.

---

### Task 1: The lock's rule

**Files:**
- Create: `src/Gametest.Logic/Lock.cs`
- Test: `tests/Gametest.Logic.Tests/LockTests.cs`

**Interfaces (produces):**
- `public static class Lock`:
  - `const int Full = 1000`, `const int MarkRangeCm = 10000`, `const int CloseRangeCm = 3000`;
  - `int RatePerTurn(Movement target)`: 5, 10 or 25 tenths per turn;
  - `int Ceiling(Movement target, int distanceCm)`: tenths;
  - `int Step(int quality, Movement target, int distanceCm)`: moves toward the ceiling by the rate, never past it,
    and clamped to 0 to 1000;
  - `bool InMarkRange(int distanceCm)`: true when `distanceCm <= 10000`.

- [ ] Write the tests:
  - every rate;
  - the ceiling at 3000 and 3001 cm for each movement;
  - a step up that stops exactly at the ceiling;
  - a step down from 1000 to 400 for a still target at 6000 cm, as a sequence;
  - `InMarkRange` at 10000 and 10001;
  - negative input throws.

  Run them and see them fail. Implement. Run them and see them pass. Commit.

### Task 2: The cell holds the locks, and the messages

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs`:
  - `Mark` (union tag 5, an empty record) and `ClearMark` (tag 6);
  - `Other` key 4, `YourLock`, a byte that defaults to 0.
- Modify: `src/Gametest.Rules/Cell.cs`:
  - one lock per marker: the target id and the quality;
  - `Mark(markerId)` picks the nearest other, members and shadows both, within range;
  - `ClearMark(markerId)`;
  - `Tick` steps every lock once per turn before it builds the `WorldState`s, drops a lock whose target is out of
    range or gone, and fills in `YourLock` as quality / 10 on the target's entry for the marker.
- Modify: `src/Gametest.CellServer/CellHost.cs`: route `Mark` and `ClearMark` from a client to the cell. Find how
  `PlayerState` is routed now.
- Modify: `src/Gametest.Gateway/GatewayHost.cs`, if the gateway filters messages by type: let both through to the
  player's cell server.
- Test: the cell tests and the codec tests.

- [ ] Write the failing tests:
  - mark, then 20 turns against a still target at 60 m gives 10 %;
  - 80 turns against a still target at 60 m stops at 40 %;
  - a running target reaches 100 % after 40 turns;
  - a still target at 20 m reaches 100 %;
  - clearing gives `YourLock` 0;
  - the target out of range drops the lock;
  - mark with nobody in range does nothing;
  - a shadow target;
  - the codec round trips of `Mark`, `ClearMark` and `Other` key 4.

  Implement. Run the strict build and all tests. Commit.

### Task 3: The client: Tab, the line and the ring

**Files:**
- Modify: `client/project.godot`: the input action `mark`, on physical Tab.
- Modify: `client/Match.cs`:
  - Tab sends `Mark` when there is no lock, and `ClearMark` when there is one. The client knows it has a lock from
    the last `WorldState` with `YourLock > 0`, or from having just sent `Mark`.
  - Show `Lock on Player <n>: <q> %` under the perception line, using a helper.
  - A flat ring (a `TorusMesh` or a `CylinderMesh` ring, orange) at the feet of the marked capsule, while
    `YourLock > 0` or the mark is pending.
- Modify: `src/Gametest.Rules/PerceptionText.cs`: a tested helper `LockLine(byte yourLock, byte place)`.
- Modify: `client/TimelinePlayer.cs` and the timeline action list, so that the `mark` action is known. This has to
  match `TimelineTests`' list.

- [ ] **Unit tests for the helper:** `Lock on Player 2: 37 %`, and an empty string for place 0.
- [ ] **A live check on an isolated bridge network** (172.31.90.0/24, with `scratchpad/full7/iso.py`), with a
  timeline client that presses Tab. Read in the client's or the server's logs that the lock climbs and stops at 40
  against a still target. Stop only what you started.
- [ ] Run the strict build, all tests and Godot `--import`. Commit.

### Task 4: The pull request

- [ ] Push `batch1/pr3-lock`, based on `batch1/pr2-signature`, and open a pull request into `batch1/pr2-signature`.
- [ ] **Body:**
  - "What the owner plays, and answers", with the four scenarios of `sentences/sensor-lock.feature`, numbered 1 to
    4, each with Given, When and Then, and the reply form;
  - how to play it: `play <number> -Preset two-apart`;
  - rulings and deferred items.
- [ ] Watch CI. At most 12 pushes.
