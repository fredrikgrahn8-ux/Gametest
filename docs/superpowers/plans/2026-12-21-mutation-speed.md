# Mutation Speed and the Channels Mutant Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The weekly run's mutation job finishes well inside its 60 minutes on the chain's code, and is green on `main` again.

**Architecture:** Two changes, neither in a locked path. Stryker's own config tells it to use all four cores of the GitHub runner instead of its default of two. One test pins the message of `ChannelStrengths.Of`'s refusal, which kills the one surviving mutant in `Channels.cs`.

**Tech Stack:** Stryker.NET 5.2.0 (`.config/dotnet-tools.json`), xUnit, bash.

**Spec:** none beyond the owner's answer of 21 December 2026 ("Ja, liten PR mot main") and these facts from the weekly runs:
- `main`, schedule, 21 December 2026 (run 50783299787): mutation red after 41 min 7 s, 1000 mutants, the only red line `src/Gametest.Logic/Signature/Channels.cs 0 of 1 (0 %)`. The survivor is a string mutation at line 40: the message "not exactly one channel" replaced by "".
- `batch20/pr3-bots`, by hand (run 50884395015): mutation cancelled at the 60-minute limit.

## Global Constraints

- No locked path is touched: not `.github/`, not `weekly.yml`'s 60-minute limit, not `sentences/`.
- No check is weakened: no file, mutator or mutant is excluded, and the 60 % threshold (`tools/mutation-summary.sh`) is unchanged.
- Tests stay narrow: one case per behaviour.
- `Nothing to play:` line in the PR body; the hand-run tests and timings are reported there.

## Review Focus

1. A higher concurrency that runs out of memory on the runner (7 GB on ubuntu-latest) and turns the job red for another reason: the timing run in Task 2 shows it.
2. More timeouts at higher concurrency (47 at concurrency 2 on `main`), each costing a full timeout: Task 2 compares the counts.

---

### Task 1: The Channels mutant is killed

**Files:**
- Modify: `tests/Gametest.Logic.Tests/FootSignatureTests.cs` (it already tests `ChannelStrengths`), or the test file a reviewer finds owns `ChannelStrengths.Of`.

- [ ] **Step 1:** Add the test `Of_refuses_a_set_of_channels_by_name`: `ChannelStrengths.Of(Channels.Heat | Channels.Sound)` throws `ArgumentOutOfRangeException` whose `ParamName` is `"channel"` and whose `Message` starts with `"not exactly one channel"`.
- [ ] **Step 2:** Show it fails with the message mutated by hand to `""`, then passes with the code as on `main`. The code in `src/` does not change.
- [ ] **Step 3:** Run `dotnet test tests/Gametest.Logic.Tests` and see every test pass.
- [ ] **Step 4:** Commit.

### Task 2: Stryker uses the runner's four cores

**Files:**
- Modify: `tests/Gametest.Logic.Tests/stryker-config.json`

- [ ] **Step 1:** Add `"concurrency": 4` to `stryker-config`. Four is the GitHub runner's core count.
- [ ] **Step 2:** Time a full `tools/mutation.sh` on this machine with the config as on `main`, restricted to 4 cores (`taskset -c 0-3`), on `batch20/pr3-bots`' code. Then time it again with the change. Note the minutes, the mutant counts by status, and the peak memory of each.
- [ ] **Step 3:** If the gain is under one third, stop and report to the controller instead of committing. The fix then needs another lever, and the owner is asked again.
- [ ] **Step 4:** Commit with the timings in the message.

## After the merge

Nothing to copy. The owner reads the next weekly run (Monday 28 December 2026, or started by hand on `main`): the mutation job is green and under 60 minutes.
