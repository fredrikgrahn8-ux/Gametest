# The scene frames onto today's main: implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Pull request #16 (the scene frames, on trial) merges into today's `main` and works against today's cluster. The owner can then play it with `play 16`, and read the frames trial off CI.

**Architecture:** #16 was built on the skeleton's cluster: one cell server, no NATS, no service host. Since then, `main` has gained the border: two cell servers (`cellserver-1`, `cellserver-2`), NATS, PostgreSQL and the service host. It has also gained the `botcheck` job and the `owner plays` check. The branch is brought onto `main` with a merge, not a rebase. The scene-frames code is then adapted to the new cluster, and the pull request is retargeted to `main`.

**Tech Stack:** bash, Docker Compose, Godot 4.7.1 .NET, .NET 10, GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-16-walking-skeleton-design.md`, section "The scene frames", and the plan of #16, `docs/superpowers/plans/2026-12-16-walking-skeleton-pr3-frames.md`.

## Global Constraints

- Branch `skeleton/frames`, pull request #16. The base changes from `skeleton/renderer` (already merged) to `main`.
- The AI never merges into `main`. Every "merge main into the branch" push is the AI's, so the owner never presses "Update branch".
- `.github/workflows/ci.yml` is locked. The owner's yes, given in the conversation of 18 December 2026, covers only:
  - (a) resolving the merge conflict by keeping both sides: `botcheck` under judges, and `frames` / `frames-compare` on trial;
  - (b) the change the owner picks for question 1 below.
- At most 3 fix pushes after the first push.
- `frames` and `frames-compare` stay on trial and outside `judges`' needs.
- Nothing is written to `thresholds/` or `baselines/`.
- Live runs on the development machine use their own Docker bridge network, never the host network. Nothing runs while the owner is playtesting.

## Questions for the owner (answered before building)

1. **`approve-candidates` from two jobs.** Should `build`'s upload of `approve-candidates` be removed, so that only `frames-compare` makes it?
   - Recommended: yes. It is one deleted step in `ci.yml`, and nothing uses `build`'s upload today.
2. **The small hardening of `frames-compare`.** Should a missing field in reg-cli's report print "no report" instead of stopping the step?
   - Recommended: yes. It is a few lines in `ci.yml`.

## Review Focus

- A cluster with two cell servers: the checkpoint frames must still be drawn. The player in slot 1 may land on `cellserver-1` or `cellserver-2`.
- `two-close` is today used by the smoke job too. The added timeline must not change what smoke or `play` does for a player at the keys.
- A preset file with `timeline` and `checkpoints` must still parse wherever today's `main` reads presets: the service host, the cell servers and the bots.
- `draw-frames.sh` must still stop only its own compose project, `gametest-frames`.

---

### Task 1: Merge `main` into `skeleton/frames` and resolve the conflict

**Files:**
- Merge: everything.
- Conflict, by hand: `.github/workflows/ci.yml`.
  - The header keeps main's `bot`, `cluster`, `smoke` and `botcheck` lines under "Jobs under judges", plus the branch's "On trial" block.
  - The jobs keep `botcheck` whole, then `frames` and `frames-compare` whole.

- [ ] Step 1: `git merge origin/main`. The only expected conflict is `ci.yml`.
- [ ] Step 2: Resolve as above. Check that `judges` needs exactly `[build, sonarqube, client, bot, cluster, smoke, botcheck]`, and that neither `frames` job is listed there.
- [ ] Step 3: Build strictly and run the tests:
  - `dotnet build -warnaserror`
  - `dotnet test`

  Expected: everything green, including `TimelineTests` and `CommandLineTests`.
- [ ] Step 4: Commit the merge. Do not push yet.

### Task 2: Make the scene frames work against today's cluster

**Files:**
- Modify: `tools/draw-frames.sh`
- Possibly modify: `src/Gametest.Rules/Preset*` and `cluster/presets/two-close.json`, if today's preset reader rejects `seed`, `timeline` or `checkpoints`.
- Test: `tests/Gametest.Rules.Tests/PresetTests.cs`

- [ ] Step 1: Write the failing test `TwoCloseWithTimelineParses`. It reads `cluster/presets/two-close.json` with today's preset reader and asserts:
  - 2 places;
  - the 4 timeline entries;
  - the 3 checkpoints `after-loading`, `after-walking`, `after-strafing`.
- [ ] Step 2: Make it pass, if it fails.
- [ ] Step 3: In `draw-frames.sh`, the join count reads `client joined` from every cell server, not from the service `cellserver`, which no longer exists. The cluster counts as ready when the gateway logs `listening on udp`, the same signal `remote-cluster.sh` uses.
- [ ] Step 4: Run `tools/draw-frames.sh` locally twice. Run it on a Docker bridge network of its own, with `GAMETEST_ADDRESS`, the way the earlier live runs were isolated.

  Expected:
  - three frames per run, 1280 × 720;
  - `after-loading` ≠ `after-walking` ≠ `after-strafing`;
  - both runs alike.
- [ ] Step 5: Commit.

### Task 3: The owner's answers in `ci.yml`, and the pull request

**Files:**
- Modify: `.github/workflows/ci.yml`, only if the owner said yes to question 1 and/or 2.

- [ ] Step 1: If the owner said yes to question 1, delete `build`'s `approve-candidates` upload step.
- [ ] Step 2: If the owner said yes to question 2, add the guards for a missing reg-cli report field: "no report", and the step goes on.
- [ ] Step 3: Commit, retarget #16 to `main`, and push (push 1).
- [ ] Step 4: Rewrite #16's body.
  - Add "What the owner plays, and answers", with the real number 16 and these sentences:
    1. Given `play 16`, when the owner walks with W A S D and opens the menu with F1, then it feels exactly as in #31 (the timeline is not running for a player at the keys).
    2. Given CI run of #16, when the owner opens frames-compare, then the table has one line per checkpoint and run, and the owner decides keep or strike.
  - Add the reply form.
  - Update the questions section with the owner's answers.
  - Move the remaining deferred items over.
- [ ] Step 5: Watch CI until it is green. `owner plays`, `locked paths` (red is expected, because `ci.yml` is locked), the judges and `frames-compare`. At most 3 fix pushes.
