# Batch 1, pull request 4: the helmet's warning — implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** a player being locked is warned according to their helmet.
- A **simple helmet** warns from 50 % with "Someone is locking you".
- A **sensor helmet** warns from 30 % with the direction, the distance and the lock: "Locked from the west, 60 m,
  34 %". A sensor helmet is itself locked 1.5 times faster.

**Architecture:**
- **The rules** go in `src/Gametest.Logic/Helmet.cs`.
- **The preset** gives each place a helmet.
- **The cell server** knows each member's helmet. It sends the target, on the locker's `Other` entry, the lock's
  percentage, but only once it has passed the target's helmet's threshold (a new key, 6).
- **The client** learns its own helmet in `Welcome` (a new key, 4) and writes the warning.

**Tech Stack:** .NET 10, MessagePack, Godot 4.7.1 .NET, xunit.

**Spec:** `docs/superpowers/specs/2026-12-18-batch-1-roadmap.md`, pull request 4. The owner's
`sentences/helmet-warning.feature` on `main` is binding word for word.

## Global Constraints

- **The thresholds:** simple 500 tenths (50 %), sensor 300 tenths (30 %). The warning shows when the lock is at or
  above the threshold, and never below it. The server decides this: below the threshold it sends 0.
- **The sensor helmet's penalty:** a lock on a target in a sensor helmet climbs at `RatePerTurn(movement) * 3 / 2`,
  in integer arithmetic. That is 7, 15 or 37 tenths a turn. The ceilings are unchanged.
- **The texts on screen are exact:**
  - simple: `Someone is locking you`;
  - sensor: `Locked from the <direction>, <d> m, <q> %`.
    - `<direction>` is one of 8 compass points (`north`, `north-east`, `east`, `south-east`, `south`, `south-west`,
      `west`, `north-west`), of the locker as seen from the target.
    - `+X` is east and `-Z` is north.
    - `<d>` is whole metres, rounded to the nearest.
    - `<q>` is the lock's percentage.
  - Both are shown in orange, under the lock line.
- **Presets:**
  - Each place gains `"helmet": "simple"` or `"sensor"`; a missing value means `simple`.
  - `two-apart` gets simple on both places.
  - A new `two-apart-sensor` has the same places as `two-apart`, with place 1 simple and place 2 sensor.
  - Every other preset is untouched, so it reads as simple.
- **Wire:** `Welcome` key 4 `Helmet` (a byte, 0 simple, 1 sensor) and `Other` key 6 `WarnPercent` (a byte, 0 means
  no warning). The helmet is carried across a hand-over and on shadows, the way the place number is. Keys are
  only added.
- **Locked paths are untouched.** Strict build. New `src/` code is at least 80 % covered. The bot check stays green.
- Commit messages are in English and end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

- **Two lockers on one target:** each locker's entry carries its own warning. The client shows the strongest, and
  for a sensor helmet it shows that locker's direction.
- **A locker on the neighbouring cell server:** the target still gets the warning. The locker's cell holds the
  lock, so the target's cell needs it. Find whether the lock can travel with the locker's shadow (a new field on
  the shadow) and do that.
- **The warning goes** at once when the lock is cleared or drops below the threshold.
- **Direction at exactly 22.5°** boundaries is deterministic and tested.
- **A preset with an unknown helmet name** is refused at load, as other bad preset values are.

---

### Task 1: The helmet's rules

**Files:**
- Create: `src/Gametest.Logic/Helmet.cs`
- Test: `tests/Gametest.Logic.Tests/HelmetTests.cs`

**Interfaces (produces):**
- `public enum HelmetKind { Simple, Sensor }`
- `public static class Helmet`:
  - `int WarnsAt(HelmetKind h)`: 500 or 300;
  - `bool Warns(HelmetKind h, int quality)`;
  - `int RatePerTurn(HelmetKind target, Movement m)`: the base rate for a simple helmet, `* 3 / 2` for a sensor one;
  - `string Compass(int dxCm, int dzCm)`: the locker's offset from the target. One of the 8 names.
- `SensorLock.Step` gains an overload, or a parameter, taking the target's `HelmetKind`. The existing callers and
  tests stay as they are, with simple as the default.

- [ ] Write the tests:
  - both thresholds, at 299, 300, 499 and 500;
  - the rates for all six cases;
  - each compass point, and the boundaries at 22.5° and 67.5°;
  - (0, 0) gives `north`, documented.

  See them fail. Implement. Run the mutation check. Commit.

### Task 2: Preset, wire and cell

**Files:**
- Modify: `src/Gametest.Rules/Preset.cs`: a helmet per place; refuse an unknown value.
- Create: `cluster/presets/two-apart-sensor.json`. Modify: `cluster/presets/two-apart.json`, giving both places
  simple, explicitly.
- Modify: `src/Gametest.Rules/Protocol/Messages.cs` (`Welcome` key 4, `Other` key 6) and the internal messages as
  needed (the shadow carries the locker's lock and target, and the helmet travels on join and hand-over).
- Modify: `src/Gametest.Rules/Cell.cs`:
  - the lock uses the target's helmet;
  - `Tick` fills in `WarnPercent` on the locker's entry in the target's `WorldState`;
  - the gateway's or the cell server's `Welcome` carries the helmet.
- Test: the preset, codec and cell tests.

- [ ] Write the failing tests:
  - a running target in a simple helmet (the lock climbs 25 tenths a turn) is sent 0 below 50 % and the percentage
    from 50 %;
  - a sensor target shows it from 30;
  - a sensor target reaches 100 after 27 turns while running, against 40 turns for a simple one;
  - clearing the lock puts it back to 0;
  - a locker that is a shadow;
  - the preset parses, and refuses `"helmet": "hat"`;
  - `Welcome` and `Other` round-trip through the codec.

  Implement. Run the strict build and all tests. Commit.

### Task 3: The client's warning line

**Files:**
- Modify: `src/Gametest.Rules/PerceptionText.cs`: `WarningLine(byte helmet, byte warnPercent, int dxCm, int dzCm)`,
  tested. It returns the exact texts above, or "" for a `warnPercent` of 0.
- Modify: `client/Match.cs`: keep the helmet from `Welcome`; show the strongest warning in orange under the lock
  line; hide it when none.

- [ ] **Unit tests** for the line: both helmets, the compass and rounding in the text, and an empty string for 0.
- [ ] **A live check on an isolated bridge network** (172.31.91.0/24), with `two-apart-sensor` and a timeline client
  that marks. Read in the logs that player 2's warning starts at 30 %. Stop only what you started.
- [ ] Run the strict build, the tests and Godot `--import`. Commit.

### Task 4: The pull request

- [ ] Push `batch1/pr4-helmet`, based on `batch1/pr3-lock`, and open a pull request into `batch1/pr3-lock`.
- [ ] **Body:**
  - "What the owner plays, and answers", with the three scenarios of `sentences/helmet-warning.feature`, numbered,
    each with Given, When and Then, and the reply form;
  - how to play: `play <n> -Preset two-apart` and `play <n> -Preset two-apart-sensor`, with the waits;
  - rulings and deferred items.
- [ ] Watch CI. At most 12 pushes.
