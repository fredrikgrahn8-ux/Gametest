# Batch 1, pull request 5: the aimed shot and the suit — implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** key `1` fires an *Aimed Shot* at the marked target. Its damage follows the lock. The suit takes it first,
then the body goes *damaged* and then *downed*. Whoever is hit loses lock on the shooter, and whoever shoots is easy
to notice for 5 s. A downed player can neither move nor shoot.

**Architecture:**
- **The rules** go in `src/Gametest.Logic/AimedShot.cs` and `src/Gametest.Logic/Condition.cs` (suit and body).
- **The cell** holds each member's condition, cooldown and last shot turn. It handles a new client message,
  `Fire`.
- **To the client:** `WorldState` gains a `You` record (key 2): your suit, your body, and the damage of a hit that
  landed on you this turn. `Other` gains the other's suit (key 10) and body (key 11). The condition travels with a
  hand-over and on shadows.

**Tech Stack:** .NET 10, MessagePack, Godot 4.7.1 .NET, xunit.

**Spec:** `docs/superpowers/specs/2026-12-18-batch-1-roadmap.md`, pull request 5. The owner's
`sentences/aimed-shot.feature` on `main` is binding word for word.

## Global Constraints

- **Damage:** `40 * quality / 1000`, in integer arithmetic, where quality is the lock in tenths. So 40 on a full lock,
  16 at 40 % and 20 at 50 %.
- **The shot's conditions:**
  - range 10000 cm;
  - cooldown 30 server turns (3 s);
  - the shooter has a mark held on the target;
  - the shooter is not downed.
  - A shot that fails any of these does nothing, and does not start the cooldown.
- **Suit and body:**
  - A medium suit starts at 100.
  - While the suit is above 0, a hit takes the suit down by the damage, never below 0.
  - With the suit at 0, a hit moves the body one step: `Healthy` → `Damaged` → `Downed`. `Downed` stays `Downed`.
  - The damage of that hit does not matter; any hit over 0 counts.
  - A hit of 0 (a lock under 2.5 %) does nothing.
- **Whoever is hit loses lock:** the target's own lock on the shooter, if it holds one, drops by 300 tenths, never
  below 0. The mark stays.
- **Shooting shows:** for 50 server turns after a shot, the shooter counts as `Running` for perception and for locks
  on them, whatever their speed.
- **Downed:**
  - The server ignores the player's `PlayerState` (their position stays put), `Fire` and `Mark`.
  - Their own lock is cleared.
  - The client stops reading movement input when `You.Body` is `Downed`.
- **The texts on screen are exact:**
  - your own: `Suit <s>`, and when not healthy, `Suit <s> · damaged` or `Suit <s> · downed`, at the bottom left;
  - for the marked target, next to the lock: `Lock on Player <n>: <q> % · suit <s>`;
  - a hit on you flashes `Hit: -<d>` in red for 1 s.
  - The roadmap's "both screens show Player 2's suit" is met by these two lines.
- **Wire:**
  - `Fire` is union tag 7, an empty record, client to server, reliable.
  - `WorldState` key 2 is `You(byte Suit, byte Body, byte HitDamage)`, nullable for old encoders.
  - `Other` key 10 is `Suit` and key 11 is `Body`.
  - Hand-over and shadows carry the suit and body as new keys. Keys are only added.
- **Input:** a new action, `fire`, on physical `1`. The timeline action list is updated.
- **Locked paths are untouched.** Strict build. New `src/` code is at least 80 % covered. The bot check stays green:
  bots never fire.
- Commit messages are in English and end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

- **Two shots in the same turn,** or a second `Fire` within the cooldown: only one hit.
- **The target crosses a border** between shots. Its condition survives the hand-over, and the next shot still
  lands. The shooter's cell may hold the target as a shadow: decide where the hit is applied. The target's own cell
  owns its condition, so a hit on a shadow travels to the owner. Find the simplest correct way, for example as part
  of the locker's shadow, the way the lock travels in pull request 4. If it is too large, apply hits only when both
  are on the same cell, and report the cross-border shot as deferred. Never a wrong hit.
- **The shooter's 5 s of high signature** ends exactly after 50 turns, and also counts for locks on the shooter.
- **A downed player's client** keeps no stale movement: input is ignored, and the server holds the position.
- **A `HitDamage` lost in an unreliable `WorldState`** only costs the flash. The suit value in the next state is
  right.

---

### Task 1: The rules of the shot and the condition

**Files:**
- Create: `src/Gametest.Logic/AimedShot.cs` and `src/Gametest.Logic/Condition.cs`
- Test: `tests/Gametest.Logic.Tests/AimedShotTests.cs` and `ConditionTests.cs`

**Interfaces (produces):**
- `public static class AimedShot`:
  - `const int RangeCm = 10000`, `const int CooldownTurns = 30`, `const int MaxDamage = 40`,
    `const int LockLossOnHit = 300`, `const int ShowsForTurns = 50`;
  - `int Damage(int quality)`;
  - `bool CanFire(bool hasMark, int distanceCm, int turnsSinceLastShot, BodyState shooter)`;
  - `int LockAfterHit(int quality)`;
  - `Movement Shown(Movement measured, int turnsSinceLastShot)`.
- `public enum BodyState { Healthy, Damaged, Downed }`
- `public readonly record struct Condition(int Suit, BodyState Body)`:
  - `static Condition Fresh` is (100, Healthy);
  - `Condition Hit(int damage)`.

- [ ] Write the tests:
  - `Damage` at 1000, 400, 500, 24 and 25;
  - `CanFire` against each failing condition, and at turns 29 and 30;
  - `LockAfterHit` at 1000 → 700 and 200 → 0;
  - `Shown` at turns 49 and 50;
  - the hit sequence 100 → 60 → 20 → 0 → Damaged → Downed → Downed;
  - a hit of 0 changes nothing;
  - negative input throws.

  See them fail. Implement. Run the mutation check. Commit.

### Task 2: The cell, the wire and `Fire`

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (`Fire`, `You`, `WorldState` key 2, `Other` keys 10 and 11) and
  the internal messages (hand-over and shadows: suit and body, and the hit if it has to cross a border)
- Modify: `src/Gametest.Rules/Cell.cs`:
  - each member's `Condition`, last shot turn and the hit damage of this turn;
  - `Fire(shooterId)`;
  - the 5 s shown signature in perception and in the lock steps;
  - downed members' states ignored;
  - `You` and `Other` filled in.
- Modify: `src/Gametest.CellServer/CellHost.cs`: route `Fire` the way `Mark` is routed.
- Test: the cell and codec tests.

- [ ] Write the failing tests, one for each rule in Global Constraints and each line of Review Focus that can be
  tested in the cell:
  - full lock: suit 60;
  - 40 % lock at 60 m: suit 84;
  - three full shots and two more: 0, Damaged, Downed;
  - the target's lock on the shooter drops from 1000 to 700;
  - a second `Fire` within 30 turns does nothing;
  - the shooter reads as `Running` for 50 turns;
  - a downed member's state is ignored, and its `Fire` and `Mark` too;
  - the condition survives a hand-over;
  - the codec round trips.

  Implement. Run the strict build and all tests. Commit.

### Task 3: The client

**Files:**
- Modify: `client/project.godot` (the action `fire` on physical `1`), `client/TimelinePlayer.cs` and the timeline
  action list
- Modify: `client/Match.cs`:
  - `1` sends `Fire`;
  - the suit line at the bottom left;
  - ` · suit <s>` after the lock line;
  - the red hit flash for 1 s;
  - no movement while downed.
- Modify: `src/Gametest.Rules/PerceptionText.cs`: `SuitLine(byte suit, byte body)`, `HitLine(byte damage)`, and
  `LockLine` gains the target's suit, tested. The existing `LockLine` stays for the pilot's tests, or is updated
  with them.

- [ ] **Unit tests** for the texts.
- [ ] **A live check on an isolated bridge network** (172.31.92.0/24) with `two-apart`, and a timeline client that
  walks to 20 m, marks, waits, and presses `1` five times with the cooldown between. Read in the logs: suit 60, 20,
  0, damaged, downed. Stop only what you started.
- [ ] Run the strict build, the tests and Godot `--import`. Commit.

### Task 4: The pull request

- [ ] Push `batch1/pr5-shot`, based on `batch1/pr4-helmet`, and open a pull request into `batch1/pr4-helmet`.
- [ ] **Body:**
  - "What the owner plays, and answers", with the four scenarios of `sentences/aimed-shot.feature`, numbered, each
    with Given, When and Then, and the reply form;
  - how to play, with the waits: a full lock at 20 m takes about 20 s, and the cooldown is 3 s;
  - rulings and deferred items.
- [ ] Watch CI. At most 12 pushes.
