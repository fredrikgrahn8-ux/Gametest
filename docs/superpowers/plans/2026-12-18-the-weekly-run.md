# The weekly run Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Once a week, on GitHub's machine, the full form runs with bots, and every judge is put to every planted
fault of its own and one line is printed: *caught N of N* (hand-over 4 and 8).

**Architecture:** A list of standing faults (`tools/standing-faults.txt`: a `drill/…` branch and the judge it is
for) and one script (`tools/standing-fault.sh`) that lays one fault on today's code by a three-way apply of the
drill branch's own change, runs that one judge, and says *caught*, *missed* or *no longer applies*. A new workflow
`.github/workflows/weekly.yml` (a locked path: the owner's yes of 18 December 2026) runs the full form and the
list. Faults that no longer apply are planted again on today's `main` as new `drill/…` branches; the old ones stay.

**Tech Stack:** bash, git, Docker Compose, GitHub Actions; the judges already in the repository.

**Spec:** `docs/superpowers/specs/2026-12-17-the-border-design.md` (goal 12, pull request 7, call 7);
`docs/ai-handover.md` sections 4 and 8. The owner's answers of 18 December 2026: weekly on Monday plus a button;
the fault laid on today's `main`; one plan, approved before it is built.

## Global Constraints

- Locked paths are touched only where this plan names them: `.github/workflows/weekly.yml` (new). Nothing else under `.github/`, `thresholds/` (read only), `sentences/`, `CLAUDE.md`, `docs/ai-handover.md`, …
- Drill branches are never changed or deleted (a ruleset forbids it). A fault planted again is a **new** branch, `drill/<row>-<what>-2`, cut from today's `main`, one commit `drill <row>: <what> (planted fault, never merged)`, pushed once and never opened as a pull request.
- The workflow: `permissions: contents: read`; actions pinned by commit like `ci.yml`; `on: schedule: cron "17 3 * * 1"` (Monday 03:17 UTC) and `workflow_dispatch`; no secrets.
- *caught* means the judge went red on the fault. A fault that no longer applies counts as **not caught** and names itself; it is the next week's first task (hand-over 8).
- Live runs on the development machine only on isolated Compose projects on their own bridge network (as in pull request 7), never the host network.

## Review Focus

1. A judge that goes red for another reason than the fault (a broken build in the bot-check row, Docker failing to start): must read as *the judge did not run*, not as *caught*.
2. A fault whose three-way apply leaves conflict markers: must be *no longer applies*, never a build that fails on the markers and is counted *caught*.
3. A list line naming a branch that does not exist, or a judge that is not known: refused, counted as not caught.
4. The full form and the faults in one run must not share Docker state (one Compose project at a time, taken down between).
5. A green week prints *caught 3 of 3*; one missed prints *caught 2 of 3* and the workflow is red.

---

### Task 1: One fault, one judge: `tools/standing-fault.sh` and the list

**Files:** Create `tools/standing-fault.sh`, `tools/standing-faults.txt`.

- `tools/standing-fault.sh <drill-branch> <judge>`, run from a clean checkout with full history (`fetch-depth: 0`):
  1. `base=$(git merge-base origin/<branch> HEAD)`; the fault is `git diff $base origin/<branch>`; lay it with `git apply -3`. Conflict or failure → print `<branch>: no longer applies to today's code`, restore the tree, exit 2.
  2. Run the judge on the changed tree. Judges: `build` (the strict build of `ci.yml`: `dotnet build -c Release` with `$STRICT`'s flags), `botcheck` (`tools/publish-cluster.sh` to a temporary directory, then `tools/bot-check.sh` on it, small form).
  3. For `botcheck`, *caught* only if the bot check printed its verdict line `bot check: red: …` from a count or a floor; a failure before the verdict (cluster not ready, publish failed) is `the judge did not run` (exit 3). For `build`, *caught* only if the build failed with a compiler diagnostic (`error CS` or `error CA`/`IDE`), not a restore or network error.
  4. Print one line `<branch>: caught by <judge>` (exit 0) or `<branch>: MISSED by <judge>` (exit 1). Restore the tree (`git checkout -- . && git clean -fd` limited to what the apply touched) before exit.
- `tools/standing-faults.txt`: one line per fault, `<branch> <judge>`, `#` comments allowed, in row order.
- [ ] Run it by hand on the development machine for each line (botcheck isolated as in pull request 7, with `BOT_CHECK_GATEWAY`/`BOT_CHECK_REGISTRY`), and on today's `main` with an invented branch name (refused) — record the lines in the report.
- [ ] Commit: "One planted fault is laid on today's code and put to its judge".

### Task 2: The faults planted again where they no longer apply, and row 9

- `drill/23-copied-by-handover` no longer applies (the hand-over code changed in #26). Plant the same fault on today's `main`: `drill/23-copied-by-handover-2`.
- Add row 9, which has no branch yet: `drill/9-compiler-warning`, an unused local variable in `src/Gametest.Rules` (a warning the strict build turns red).
- The list: `drill/23-fencing-unchecked botcheck`, `drill/23-copied-by-handover-2 botcheck`, `drill/24-bots-stand-still botcheck`, `drill/9-compiler-warning build`.
- [ ] Each new branch: verify with `tools/standing-fault.sh` that it is *caught* locally before pushing it; push each once (`git push origin <branch>`), never a pull request.
- [ ] Commit the list: "The standing faults: rows 9, 23 and 24".

### Task 3 (locked path, the owner's yes): `.github/workflows/weekly.yml`

Two jobs, both `runs-on: ubuntu-latest`, checkout with `fetch-depth: 0` and `persist-credentials: false`, setup-dotnet with `global-json-file`:

- `full form` (timeout 30 min): `tools/publish-cluster.sh out/cluster`, then `FORM=full tools/bot-check.sh out/cluster`.
- `standing faults` (timeout 60 min): fetch the drill branches (`git fetch origin 'refs/heads/drill/*:refs/remotes/origin/drill/*'`), run `tools/standing-fault.sh` for each line of `tools/standing-faults.txt`, one after another, and print `caught N of M`; red unless N = M.

The weekly line's other parts (mutation run, ledger sum, pull-request counts) are not here: they belong to later steps.

- [ ] Run it once by hand (`workflow_dispatch`) from the pull request's branch and record both jobs' last lines in the pull request.
- [ ] Commit: "The weekly run: the full form and the standing faults".

---

**Not in this plan:** rows 10 (SonarQube), 11 (Stryker), 12 (smoke), 13–14 (scene frames), 31 — their judges are not
callable outside `ci.yml` today, or not decided (#16); the line *caught N of N* covers the listed rows only, and the
pull request says so.
