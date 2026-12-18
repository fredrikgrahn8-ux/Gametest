# Batch 1: the pilot and the first fight — roadmap

Written 18 December 2026, for the owner to review once. After the owner's yes, the AI writes the detailed task
plans from this document and builds the whole batch without asking again. Its own decisions (rulings) and the
questions only the owner can answer are collected in a daily report.

## Why this batch

The skeleton and the border are on `main`. The hand-over's next step is the pilot (section 4, step 8): one small
feature through the whole flow, a rule of the game. The pilot also counts pushes, CI minutes, minutes of play
and the time of a mutation run, so that the owner can set the push figure.

The batch continues past the pilot along the shortest path to the first thing a player can *do* to another
player: notice, lock, warn, shoot. Each step is small, each is a rule in the logic project where Stryker judges
it, and the sentences of all four can be played at the target machine in one sitting.

## The pull requests, in order (a stack)

Each pull request is based on the one before it. The rules of section 3 hold. In particular, **a broken link ends
the chain**: if a pull request passes 12 pushes, shows a red *locked paths* the owner did not ask for, or ends on a
question only the owner can answer, the AI stops there and stacks nothing on it.

| # | Pull request | Kind | Locked path | Owner's work |
|---|---|---|---|---|
| 1 | **Stryker weekly** over a new logic project | tools | `.github/workflows/weekly.yml` (yes asked below) | read the first report by file |
| 2 | **The pilot: signature on foot** | game | none | play 3 sentences |
| 3 | **Marking and the lock** | game | none | play 4 sentences |
| 4 | **The helmet's warning** | game | none | play 3 sentences |
| 5 | **The aimed shot and the suit** | game | none | play 4 sentences |
| 6 | **The scene frames become a judge** | tools | `.github/workflows/ci.yml` (yes asked below) | approve the frames once, write the tolerance into `thresholds/` |

### 1. Stryker weekly, and the logic project

- **New project `src/Gametest.Logic`.** It is the hand-over's "logic project" (stop rule 4): the rules of the game
  and nothing else. It has no reference to the engine and no network code.
  - `src/Gametest.Rules` keeps the infrastructure: cells, registry, protocol, presets. The bots judge that.
  - A test project `tests/Gametest.Logic.Tests` goes with it.
- **Stryker.NET** is added as a local dotnet tool (`.config/dotnet-tools.json`), pointed at `Gametest.Logic` only.
  - Its thresholds: high 80, low 60. A file under 60 % is red.
- **`weekly.yml`** gains a job, `mutation`. It runs Stryker every Monday (and on the button) and uploads the HTML
  report as the artifact `mutation-report`.
  - The weekly summary gets one line per file: green, yellow or red. That is the owner's weekly reading (section 2).
- **Drill row 11:** a new drill branch, `drill/11-hollow-test`. It adds a file to the logic project whose only test
  asserts nothing, and it deletes one existing test. It is a standing fault in `tools/standing-faults.txt`, and the
  weekly run must report those files red.
  - The logic project starts with one small, well-tested file (the signature table of pull request 2's rule) so that
  row 11 has a real test to delete.
- Nothing to play. The owner reads the first `mutation-report` and the line *caught N of N* (now 5 of 5).

### 2. The pilot: signature on foot

- **The rule** (`Gametest.Logic`): a character on foot has a signature from how it moves:

  | Movement | Signature | Noticed out to |
  |---|---|---|
  | standing still | low | 10 m |
  | walking (W A S D, today's speed, 5 m/s) | medium | 25 m |
  | running (Shift held, 8 m/s) | high | 80 m |

  Another player notices you when the distance between you is within your signature's range. Inside 10 m everyone
  is noticed, even standing still (concept 3.7: "at close range everything can be locked").
- **Who decides:** the cell server computes each player's signature from movement and sends each client who
  notices them. The client only shows the result.
- **What the player sees:** one line at the top of the screen, the assessment and not the numbers (concept 3.1):
  "Player 2 does not notice you", "Player 2 hears you" (over 10 m) or "Player 2 sees you" (10 m or closer).
- **New preset `two-apart`:** the two players 60 m apart, facing each other, on one cell server.
- **`Shift` runs.** It is a new action in the input map, so it can be bound on a gamepad later.

### 3. Marking and the lock

- **The rule** (`Gametest.Logic`): marking is locking (concept 3.7).
  - `Tab` marks the other player if they are within 100 m. The lock then grows each second, from 0 to 100 %.
  - It grows by 5 % a second on a still target, 10 % on a walking one and 25 % on a running one.
  - **The ceiling:** beyond 30 m, a still target can be locked to at most 40 % and a walking one to at most 70 %.
    A running target can always reach 100 %. Inside 30 m everything can reach 100 %.
  - `Tab` again clears the mark, and the lock drops to 0.
  - If the target goes beyond 100 m, the mark is lost.
- **Who decides:** the cell server holds the lock. The client sends only "mark" and "clear".
- **What the player sees:** under the assessment line, "Lock on Player 2: 37 %". The marked player's capsule gets a
  ring.

### 4. The helmet's warning

- **The rule** (`Gametest.Logic`): each helmet warns at a lock level (concept 3.7).
  - A **simple helmet** warns at 50 % and only says that someone is locking.
  - A **sensor helmet** warns at 30 % and shows the direction, the distance and how far the lock has come. Its
    wearer is locked 1.5 times faster.
- **Presets:**
  - `two-apart` gives both players a simple helmet.
  - A new preset, `two-apart-sensor`, gives player 2 a sensor helmet.
- **What the player sees:**
  - With a simple helmet: "Someone is locking you", in orange.
  - With a sensor helmet: "Locked from the west, 60 m, 34 %".

### 5. The aimed shot and the suit

- **The rule** (`Gametest.Logic`):
  - **Key `1`, *Aimed Shot*,** fires at the marked target if it is within 100 m. The cooldown is 3 s.
  - **Damage:** 40 × the lock's quality. A shot on a full lock does 40, and one on a half lock does 20.
  - **The suit takes it first.** A medium suit has 100. When the suit is at 0, the next hit makes the body
    *damaged*, and the hit after that makes it *downed*.
  - **Whoever is hit loses lock:** the target's own lock on the shooter drops by 30 percentage points.
  - **Shooting shows:** for 5 s after a shot, the shooter's signature is that of running.
  - **A downed player cannot move or shoot.** The test match is started again to reset. Rescue, death and the
    clinic come later.
- **Who decides:** the cell server, as always. The client sends "fire".
- **What the player sees:** your own "Suit 100" and your state at the bottom of the screen, and the target's suit
  next to the lock line. A short line flashes on a hit.

### 6. The scene frames become a judge

You kept the judge on 18 December 2026. When the screen is settled after pull request 5, the frames of
`two-close` change for the last time in this batch. Then:

1. The AI starts *approve* for that run's frames, and you let it through. The frames go into `baselines/` by the
   workflow, never by the AI.
2. You write the tolerance into `thresholds/` by hand. The AI writes the exact text for you in the daily report.
3. The pull request moves `frames` and `frames-compare` among the jobs `judges` needs. A frame that differs from
   the approved one by more than the tolerance is then red.

This pull request waits on your two steps. It is the last of the batch, so nothing stands behind it.

## The sentences, for the owner to put on `main`

One file per feature, in `sentences/`, with these names and texts. They can be added by hand on GitHub's page in
one sitting, before the AI starts pull request 2. **Change any number or word that is not what you mean**. The
numbers in the rules above follow whatever stands here.

`sentences/signature-on-foot.feature`

```
Feature: Signature on foot

  Scenario: Standing still far away is not noticed
    Given the preset two-apart, the two players 60 metres apart
    When player 1 stands still
    Then player 1's screen says "Player 2 does not notice you"

  Scenario: Running is heard far away
    Given the preset two-apart
    When player 1 holds Shift and runs towards player 2 for two seconds
    Then player 1's screen says "Player 2 hears you" within a second, and "Player 2 does not notice you" again within a second of standing still

  Scenario: Close up everyone is seen
    Given the preset two-apart
    When player 1 walks up to less than 10 metres from player 2 and stands still
    Then player 1's screen says "Player 2 sees you"
```

`sentences/sensor-lock.feature`

```
Feature: Marking is locking

  Scenario: A runner can be fully locked
    Given the preset two-apart
    When player 1 presses Tab, and player 2 holds Shift and runs sideways
    Then player 1's screen shows the lock on Player 2 climbing to 100 %

  Scenario: A still target far away cannot be fully locked
    Given the preset two-apart
    When player 1 presses Tab and player 2 stands still
    Then player 1's lock on Player 2 stops at 40 % and stays there

  Scenario: Close up even a still target can be fully locked
    Given the preset two-apart, player 2 walked to 20 metres from player 1 and standing still
    When player 1 presses Tab
    Then player 1's lock on Player 2 climbs to 100 %

  Scenario: Tab again lets go
    Given player 1 has a lock on Player 2
    When player 1 presses Tab again
    Then the lock line disappears from player 1's screen and the ring leaves player 2
```

`sentences/helmet-warning.feature`

```
Feature: The helmet warns of a lock

  Scenario: A simple helmet warns at half a lock
    Given the preset two-apart, both players in a simple helmet
    When player 1 locks player 2 while player 2 runs
    Then player 2's screen says "Someone is locking you" when player 1's lock passes 50 %, and not before

  Scenario: A sensor helmet warns earlier and says more
    Given the preset two-apart-sensor, player 2 in a sensor helmet
    When player 1 locks player 2 while player 2 runs
    Then player 2's screen says where the lock comes from, how far away and how far it has come, from 30 %

  Scenario: The sensor helmet is itself easier to lock
    Given the preset two-apart-sensor and the preset two-apart, played one after the other
    When player 1 locks a running player 2 in each
    Then the lock reaches 100 % visibly sooner on the player in the sensor helmet
```

`sentences/aimed-shot.feature`

```
Feature: The aimed shot and the suit

  Scenario: A shot on a full lock takes the suit first
    Given the preset two-apart, player 2 walked to 20 metres from player 1
    When player 1 locks player 2 to 100 % and presses 1 once
    Then both screens show Player 2's suit at 60, and player 2's body unharmed

  Scenario: A half lock does half the damage
    Given the preset two-apart, player 2 standing still 60 metres away
    When player 1 locks player 2, waits until the lock stops at 40 % and presses 1 once
    Then both screens show Player 2's suit at 84

  Scenario: The suit spent, the body goes down
    Given the preset two-apart, player 2 walked to 20 metres from player 1
    When player 1 fires on a full lock until the suit is at 0, and twice more
    Then player 2's screen says "damaged" after the first of those two shots and "downed" after the second, and player 2 can no longer move

  Scenario: Whoever is hit loses lock
    Given both players locking each other at 20 metres, both locks at 100 %
    When player 1 presses 1 once
    Then player 2's lock on Player 1 drops to 70 % and starts climbing again
```

## How the owner plays the batch

At the target machine, in one sitting, about 30 minutes: `play 2`, `play 3`, `play 4`, `play 5`. Each starts its own
cluster and client from that pull request's build, as `play` does now. After each one, write a comment with the reply
form in that pull request. Then merge from the bottom up: 2, 3, 4, 5. Pull request 1 has nothing to play and can be
merged as soon as you have read its first report.

## What the AI does while the owner is away

- It writes the task plans from this document, builds with subagents and pushes. It keeps going in real time with
  check-ins it schedules itself, every six hours, until the batch is done or a stop rule ends it.
- **The daily report**, in this conversation, about 18:00 Swedish time:
  - what was pushed;
  - the push count of each pull request;
  - CI's minutes;
  - the rulings made;
  - the questions only the owner can answer;
  - what waits on the owner.
- It never merges, never touches a locked path except the two asked for here, never writes in `sentences/`,
  `thresholds/` or `baselines/`, and never runs anything on the development machine's host network.

## The owner's yes, asked for

1. This batch and its order.
2. The sentences, as they stand or changed, put on `main` by the owner.
3. **`.github/workflows/weekly.yml`**: the `mutation` job (pull request 1).
4. **`.github/workflows/ci.yml`**: `frames` and `frames-compare` among the jobs `judges` needs (pull request 6), after
   the frames are approved and the tolerance is written.
5. A new drill branch, `drill/11-hollow-test`.

## What comes after (not in this batch)

- **Batch 2, the first generator:** the suit as the first generated kind. It brings the sheet drawer, the
  fingerprints, the pictures on the telephone and the test bench (hand-over section 4, "the first generator"). It is
  mostly looking at pictures on the telephone, which the owner says is cheap, so it suits long runs well.
- Cover and the cover arc; smoke; heat from shooting; the eight ability slots.
