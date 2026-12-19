# Batch 15: the filter by signature (B6) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The server sends a mover to a client only when the client's player can perceive it: it is near, or one of
the player's senses reaches its signature over a clear enough line. Range (1 km) stays the outer limit. A creeping
player 200 m away is not in the other's client at all; running, they are.

**Architecture:**
- **Pure rules in `Gametest.Logic`:** a person's senses (`Perceiving.Person`, the AI's first figures) and a
  `Sensing.Notices` overload over a list of senses, so a player perceives the way a buoy notices (batches 12–13:
  reach, sightline, blocked-line weakening).
- **The cell server decides, per receiver, which others it perceives,** at the buoys' decision turns, and keeps each
  verdict in a `SenseMemory` (two seconds), so nothing blinks. An other it does not perceive is left out of that
  receiver's `WorldState`. The outbox of batch 6 already sends an `OutOfRange` for an other missing from the full
  state, and sends a newly present one at once; it is not changed.
- **Others from neighbouring cell servers** (shadows) carry their pace and ground in two new server-only keys of
  `Other`, so the receiving cell can work out their signature. They are always 0 to a client, like the other
  server-only keys, so the protocol version does not change.

**Tech Stack:** .NET 10, MessagePack, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-19-batches-7-20-roadmap.md`, batch 15 (approved 19 December 2026); concept
16.4 ("The server sends an entity to a client only if the client can perceive it: it is near, or its signature reaches
the client's sensors … What has once been perceived stays for a couple of seconds"); `docs/steps.md` B6. It builds on
batches 12–14: `FootSignature`, `Sense`, `Sensing`, `Sightline`, `SenseMemory`, `Member.Signature`.

## Global Constraints

- **Branch.** PR 15.1 = Tasks 1–3, on `batch15/pr1-filter`, stacked on `batch14/pr2-channels`. One pull request: the
  roadmap's second one (the bandwidth line) is the controller's measurement, shown in this one's body.
- **A person's senses** (`Perceiving.Person`, an `IReadOnlyList<Sense>`; the AI's first figures, labelled as such):
  `Heat` 400 %, `Sound` 300 %, `Vibration` 100 %, `Light` 100 %. So: standing (heat 20) is perceived to 80 m, creeping
  to 88 m, walking to 100 m by heat and 90 m by sound on firm ground, running to 270 m by sound on firm ground.
- **Near:** `Perceiving.NearCm = 1000`. An other within 10 m on the ground plane is always perceived, whatever its
  signature and the line.
- **`Sensing.Notices(IReadOnlyList<Sense> senses, ChannelStrengths strengths, int distanceCm, bool clearLine)`**: the
  same rule as the `Sensor` overload (which now calls it).
- **`Perceiving.Perceives(ChannelStrengths other, int distanceCm, bool clearLine)`** returns the channels noticed:
  `Channels.Heat` (any non-None value) when `distanceCm <= NearCm`, else `Sensing.Notices(Person, …)`.
- **The verdict in the cell:**
  - At each decision turn (`turn % Buoy.DecideEveryTurns == 0`) and when a member is added, for each member
    (receiver) and each other in `Seen()` within `Outbox.RangeCm`: the other's strengths from its pace and ground and
    load 0; the line from the receiver to the other by `Sightline.Clear` (clear in a cell without ground; skipped when
    a clear line would notice nothing, as for the buoys); the verdict through that receiver's `SenseMemory` for that
    other (one per pair, kept on the receiver's `Member`, dropped when either leaves the receiver's view).
  - Between decisions the last verdicts hold. An other within `NearCm` is perceived on every turn.
  - **Always kept, whatever the verdict:** the other the receiver holds a mark on, and an other whose lock on the
    receiver warns it (`WarnPercent > 0`). A lock and its warning do not vanish because the locker creeps.
  - A receiver's `WorldState.Others` holds only the others it perceives. Nothing else in the cell (locks, shots,
    shadows between servers, the buoys) uses the filtered list.
- **The others' signature:**
  - An own member: its `Member.Signature` (batch 14).
  - A shadow: `Other` gets `[property: Key(15)] byte Pace = 0` and `[property: Key(16)] byte Ground = 0`, set in
    `Copy` from the member's signature and zeroed in `Perceived` like keys 7–9 and 12–14 (always 0 to a client). Pace 0
    is `Still`, Ground 0 is `Firm`.
  - A bridge (a player being handed over): `Still`, on the ground at its place. It lasts a few turns, and the memory
    covers it.
- **The preset `two-far.json`:** two places 200 m apart on the ground plane, z = 0, facing each other, on ground where
  a run reaches at least 230 m, a creep at most 150 m, and the line between them is clear. Task 3 picks the x values
  by asking `Ground.KindAt` and `Sightline.Clear` in a test and records them there.
- **Unchanged:** strict build 0 warnings; coverage ≥ 80 %; Stryker ≥ 80 % on `Perceiving.cs`; no locked path; no
  `sentences/` file (the owner adds `filter.feature`); the two-close frames stay byte-identical (5 m apart: near).

## Review Focus

1. **Exactly 10 m** is near (≤); 10.01 m with a standing, line-blocked other is not perceived (a creeper behind a
   ridge is still heard to 12 m: sound 8, halved, at 300 %).
2. **A creeping other at 200 m** is absent from the receiver's `WorldState`; the same other running is present after
   the next decision; after it stops 200 m away it stays present for 20 turns (memory), then is gone.
3. **A marked other, or one warning the receiver,** stays in the receiver's `WorldState` while creeping at 200 m.
4. **A shadow** (from a neighbouring cell) with `Pace = Run` at 200 m is perceived; with `Pace = Creep` it is not; and
   keys 15–16 are 0 in every `Other` a client gets.
5. **Perception is per receiver and one-way:** A running and B standing 200 m apart: B perceives A, A does not
   perceive B.

---

### Task 1: a person's senses (rules)

**Files:**
- Modify: `src/Gametest.Logic/Signature/Sensing.cs`: the list overload; the `Sensor` overload calls it.
- Create: `src/Gametest.Logic/Signature/Perceiving.cs`: `public static class Perceiving` with `Person`, `NearCm`,
  `Perceives`.
- Test: `PerceivingTests`, `SensingTests` (the overload).

**Interfaces:**
- Produces: `Perceiving.Person`, `Perceiving.NearCm`, `Perceiving.Perceives(ChannelStrengths, int, bool)`,
  `Sensing.Notices(IReadOnlyList<Sense>, ChannelStrengths, int, bool)` (Task 2 uses them).

- [ ] **Failing tests first:** each reach figure in Global Constraints (standing 80 m in and 80.01 m out; a runner on
  firm at 270 m by sound; a creeper at 200 m nothing); near at exactly 1000 cm with zero strengths and a blocked line;
  a blocked line loses heat; Review Focus 1.
- [ ] **Implement, run, Stryker on `Perceiving.cs`.**
- [ ] **Commit:** "A person perceives by the same rule as a buoy, with their own senses".

### Task 2: the filter in the cell (rules and cell)

**Files:**
- Modify: `src/Gametest.Rules/Protocol/Messages.cs`: `Other` keys 15–16 and their doc lines.
- Modify: `src/Gametest.Rules/Cell.cs`: `Copy`, `Perceived`, the per-receiver verdicts and memory, the filtered
  `WorldState.Others`.
- Test: a new `CellFilterTests` (Review Focus 2–5 and the near rule); keep every existing cell test green. An
  existing test that placed others far apart and expected them in the receiver's state is changed only by moving the
  others near or making them run, never by weakening what it checks; list each such change in the report.

**Interfaces:**
- Consumes: Task 1; `Member.Signature`; `SenseMemory`; `Sightline.Clear`; `Outbox.RangeCm`.

- [ ] **Failing tests, implement, run the suites and the strict build.** The controller runs the small-form bot
  check.
- [ ] **Commit:** "A client is sent only the others its player perceives".

### Task 3: the preset (cluster)

**Files:**
- Create: `cluster/presets/two-far.json` (Global Constraints), no timeline.
- Test: a `TwoFarPresetTests` that reads the preset and checks, with `Ground.SmallWorld`, the run, creep and line
  conditions of Global Constraints.

- [ ] **Failing test, the preset, run, commit:** "Two places 200 m apart, to see a creeper vanish".
- [ ] **The controller:** the frames kit (two-close byte-identical; a scratch `two-far` walk with a frame of player 1
  absent while creeping and present while running, seen from player 2's window); the bot check; and measurement 1's
  bandwidth line with the crowd walk before (at `batch14/pr2-channels`) and after, both on its own bridge network.

**PR 15.1 ends here.** The owner plays with `-Preset two-far`:
1. "Creeping, my other window does not show me at all at 200 m; when I run, I appear."
