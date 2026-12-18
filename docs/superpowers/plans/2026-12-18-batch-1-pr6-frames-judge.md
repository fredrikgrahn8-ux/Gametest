# Batch 1, pull request 6: the scene frames become a judge — implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** a frame of `two-close` that differs from the approved one by more than the owner's tolerance turns CI red.

**Architecture:**
- **The judging** goes in `tools/frames-judge.sh`, a script outside the locked paths, with its own test script.
- **The change to `ci.yml`** is small, and the controller makes it, as the owner said yes on 18 December 2026 (batch 1
  roadmap, item 4):
  - `frames-compare` calls the script;
  - `frames` and `frames-compare` join the jobs `judges` needs.

**Tech Stack:** bash, node 20, reg-cli 0.18.16 (already used by `frames-compare`).

**Spec:** `docs/superpowers/specs/2026-12-18-batch-1-roadmap.md`, pull request 6. The owner's
`thresholds/frames.json` (`{"framesDifferAtMostPercent": 0.01}`) and `baselines/scenes/two-close/*.png` are on
`main` and merged into this branch.

## Global Constraints

- **The tolerance is read from `thresholds/frames.json`,** key `framesDifferAtMostPercent`, a percentage of the
  frame's pixels.
  - reg-cli's `-T` takes a share: 0.01 % is `-T 0.0001`.
  - A missing file, a missing key, or a value that is not a number from 0 to 100 is red, with a line saying which.
- **Red when any of these holds:**
  - a frame of run 1 fails against its baseline at the tolerance;
  - a frame of runs 2 to 5 fails against run 1's at the tolerance;
  - a frame has no counterpart: a new checkpoint without a baseline, or a baseline without a frame;
  - `baselines/scenes/two-close` is missing.
- **The script prints one line per frame**, `<checkpoint>\t<against>\t<ok|over|no counterpart>`, and a last line
  `frames: N of N within <p> %` or `frames: K over <p> %`.
- **The existing ladder table** stays as it is. It is the owner's reading of how much a frame differs.
- **Locked paths:** only `.github/workflows/ci.yml` is touched. The AI never writes in `baselines/` or `thresholds/`.
- Commit messages are in English and end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

- **A tolerance of 0** means identical, and must still work.
- **A frame name with a space or an odd character** must not break the loop.
- **reg-cli exits non-zero both on a difference and on an error.** The script reads its JSON report, and a missing or
  malformed report is red, never green.

---

### Task 1: `tools/frames-judge.sh` and its test

**Files:**
- Create: `tools/frames-judge.sh` and `tools/frames-judge.test.sh`

**Interfaces (produces):**
- `tools/frames-judge.sh <frames-root> <baselines-dir> <thresholds-json>`.
  - `<frames-root>` holds `frames-1` to `frames-5`.
  - Exit 0 when green, 1 when red, 2 when used wrongly.

- [ ] **Write `tools/frames-judge.test.sh`** in the style of `tools/mutation-summary.test.sh`. It makes small PNG
  pairs in a temporary directory with node, and checks:
  - identical frames are green;
  - one pixel changed in a 100×100 frame (0.01 %) is green at 0.01 and red at 0;
  - a frame of run 3 that differs is red;
  - a missing baseline, an extra baseline, and a missing baselines directory are red;
  - a missing thresholds file, a missing key and a value of -1 are red;
  - a frame name with a space works.
- [ ] Run the test, and see it fail.
- [ ] Implement the script, then run the test until it passes.
- [ ] Commit.

### Task 2: `ci.yml` (the controller)

- [ ] In `frames-compare`, after the ladder table, add the step `The frames judged at the owner's tolerance`:
  `bash tools/frames-judge.sh out baselines/scenes/two-close thresholds/frames.json`.
- [ ] Add `frames` and `frames-compare` to `judges`' `needs`.
- [ ] Update the header comment: the frames now sit under judges.
- [ ] Commit.

### Task 3: The pull request

- [ ] Push `batch1/pr6-frames` and open a pull request into `batch1/pr5-shot`.
- [ ] Write the body:
  - what the owner checks: that `frames-compare` is green and its last line reads `frames: 15 of 15 within 0.01 %`;
  - the drill: row 13, red, comes when the weekly standing faults are next added; not in this pull request.
- [ ] Watch CI. At most 12 pushes.
