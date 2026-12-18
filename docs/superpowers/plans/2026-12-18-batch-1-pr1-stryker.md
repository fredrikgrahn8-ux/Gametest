# Batch 1, pull request 1: Stryker weekly over the logic project — implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A new logic project holds the game's rules. Stryker.NET mutation-tests it every week and prints one line per
file, and a planted hollow test (drill row 11) is caught by it.

**Architecture:**
- `src/Gametest.Logic` is a plain C# library: no engine, no network, no reference to `Gametest.Rules`. Its tests
  are in `tests/Gametest.Logic.Tests`.
- Stryker.NET is a local dotnet tool. Its JSON report is turned into one line per file by `tools/mutation-summary.sh`.
- `weekly.yml` gains a job `mutation`. `tools/standing-fault.sh` gains a third judge, `mutation`, for drill row 11.

**Tech Stack:** .NET 10, xunit 2.9.3, coverlet, dotnet-stryker 5.2.0 (or the newest 5.x that runs on .NET 10), jq, GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-18-batch-1-roadmap.md`, pull request 1. Also the hand-over, section 6 ("Mutation testing is not a gate") and section 8, row 11.

## Global Constraints

- **Thresholds:** a file is **red under 60 %** caught, **yellow from 60 % to under 80 %**, and **green from 80 %**. Stryker's thresholds are high 80, low 60, break 0. The job's own red comes from the summary, not from Stryker's average.
- Stryker runs on `src/Gametest.Logic` only.
- **The owner said yes (18 December 2026)** to a change to `.github/workflows/weekly.yml` that adds the `mutation` job, and to the new drill branch `drill/11-hollow-test`. No other locked path is touched: not `ci.yml`, `thresholds/` or `baselines/`.
- The build is strict: `dotnet build -warnaserror` with the analyzers of `Directory.Build.props`. New code in `src/` must be ≥ 80 % covered for SonarCloud's gate. The new test project references `coverlet.collector` exactly as `tests/Gametest.Rules.Tests` does.
- Drill branches are never updated or deleted once pushed.
- Commit messages are in English and end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

- The JSON report lists files by path. The summary must print paths relative to the repository, so that the
  standing-fault judge can match a file name.
- The weekly job must be red when one file is red, even if the average is high. This is the hand-over's point.
- `standing-fault.sh mutation` must restore the tree on every exit, as the other judges do. That includes a file
  the fault added.
- A Stryker run that fails to start (tool restore, build error) is "did not run" (exit 3), never "MISSED" and
  never "caught".
- A mutant Stryker reports as `NoCoverage` counts as not caught. `Ignored` and `CompileError` count neither way.

---

### Task 1: The logic project and its first rule

**Files:**
- Create: `src/Gametest.Logic/Gametest.Logic.csproj`, `src/Gametest.Logic/Signature.cs`
- Create: `tests/Gametest.Logic.Tests/Gametest.Logic.Tests.csproj`, `tests/Gametest.Logic.Tests/SignatureTests.cs`
- Modify: `Gametest.slnx` (both projects)

**Interfaces (produces, for pull request 2):**
- `public enum Movement { Still, Walking, Running }`
- `public static class Signature`:
  - `int NoticeRangeCm(Movement m)`: Still 1000, Walking 2500, Running 8000.
  - `const int CloseRangeCm = 1000`.
  - `bool IsNoticed(Movement m, int distanceCm)`: true when `distanceCm <= NoticeRangeCm(m)`. It throws
    `ArgumentOutOfRangeException` for a negative distance.
  - `Perception Perceive(Movement m, int distanceCm)`: `NotNoticed`, `Heard` (noticed and beyond 10 m) or `Seen`
    (`distanceCm <= CloseRangeCm`).
- `public enum Perception { NotNoticed, Heard, Seen }`

- [ ] **Step 1:** Write the failing tests in `SignatureTests.cs`:
  - each range;
  - the boundary at exactly the range (noticed) and 1 cm past it (not);
  - `Perceive` at 1000 (Seen), 1001 walking (Heard), 2501 walking (NotNoticed), 6000 running (Heard), 6000 still
    (NotNoticed), 0 still (Seen);
  - a negative distance throws.
- [ ] **Step 2:** Run `dotnet test tests/Gametest.Logic.Tests`. Expected: FAIL, because nothing exists yet.
- [ ] **Step 3:** Implement. Copy the project settings from `Gametest.Rules.csproj` (net10.0). The project has no
  reference to any other project.
- [ ] **Step 4:** Run `dotnet build -warnaserror` and `dotnet test`. Expected: all green.
- [ ] **Step 5:** Commit.

### Task 2: Stryker and the summary per file

**Files:**
- Create: `.config/dotnet-tools.json` (dotnet-stryker, pinned)
- Create: `tests/Gametest.Logic.Tests/stryker-config.json`:
  - `project: Gametest.Logic.csproj`;
  - thresholds high 80, low 60, break 0;
  - reporters `html`, `json` and `progress`.
- Create: `tools/mutation-summary.sh` and its stub-based test `tools/mutation-summary.test.sh`

**Interfaces (produces, for Tasks 3 and 4):**
- `tools/mutation.sh <out-dir>` runs `dotnet tool restore` and then Stryker in `tests/Gametest.Logic.Tests` with
  that config. It copies `mutation-report.html` and `mutation-report.json` into `<out-dir>`.
  - Exit 3, with "stryker did not run: <why>", when the tool or the build fails.
- `tools/mutation-summary.sh <mutation-report.json>` prints one line per file, sorted by path:
  `<colour> <repo-relative path> <caught> of <counted> (<percent> %)`, where `<colour>` is `green`, `yellow` or `red`.
  - Caught means `Killed` + `Timeout`. Counted means caught + `Survived` + `NoCoverage`.
  - A file with 0 counted reads `green <path> 0 of 0 (no mutants)`.
  - The last line is `files: <g> green, <y> yellow, <r> red`.
  - Exit 1 if any file is red, 0 otherwise, and 3 when the report is missing or unreadable.

- [ ] **Step 1:** Write `mutation-summary.test.sh` against three hand-written small JSON reports in the same shape
  Stryker writes (`files` → path → `mutants[].status`):
  - all green;
  - one file at 59 % among files at 100 % (red, exit 1);
  - one file at exactly 60 % (yellow) and one at exactly 80 % (green).
  - Also a missing file (exit 3).
  - It prints `ok N of N` the way `tools/remote-cluster.test.sh` does.
- [ ] **Step 2:** Run it. Expected: FAIL.
- [ ] **Step 3:** Implement `mutation-summary.sh` (bash + jq) and `mutation.sh`.
- [ ] **Step 4:** Run the test (all ok). Then run `tools/mutation.sh out/mutation` and
  `tools/mutation-summary.sh out/mutation/mutation-report.json` for real. Expected: `Signature.cs` green, exit 0.
  Note the run's time in the report.
- [ ] **Step 5:** Commit. `out/` is already ignored; check that it is.

### Task 3: The weekly `mutation` job

**Files:**
- Modify: `.github/workflows/weekly.yml` (the owner's yes)

- [ ] **Step 1:** Add the job `mutation` (`name: mutation`, `ubuntu-latest`, `timeout-minutes: 60`), pinned with the
  same action SHAs the file already uses. Its steps:
  1. checkout;
  2. setup-dotnet;
  3. `tools/mutation.sh out/mutation`;
  4. `tools/mutation-summary.sh out/mutation/mutation-report.json | tee out/mutation/summary.txt`, with
     `set -o pipefail`, so that a red file makes the job red;
  5. `actions/upload-artifact` (the SHA ci.yml uses) named `mutation-report`, with `if: always()`, holding
     `out/mutation/`.
- [ ] **Step 2:** Add `tools/mutation.sh` and `tools/mutation-summary.sh` to the `pull_request` paths, and nothing
  else. The weekly run stays off ordinary game pull requests. This pull request runs it anyway, because it changes
  `weekly.yml`.
- [ ] **Step 3:** Update the header comment's job list with one line for `mutation`.
- [ ] **Step 4:** Validate with `python3 -c 'import yaml; yaml.safe_load(open(".github/workflows/weekly.yml"))'`.
  Commit.

### Task 4: Drill row 11, a standing fault for the mutation judge

**Files:**
- Modify: `tools/standing-fault.sh` (judge `mutation`), `tools/standing-faults.txt`
- Create (pushed as the drill branch, never merged): `drill/11-hollow-test`, off this branch's Task 1 commit. It
  holds:
  - `src/Gametest.Logic/Hollow.cs`: a small rule with a few branches, for example `public static int Clamp(...)`;
  - `tests/Gametest.Logic.Tests/HollowTests.cs`: one test that calls it and asserts nothing;
  - one existing test in `SignatureTests.cs` deleted. Choose the one whose loss drops `Signature.cs` under 60 %;
    if no single deletion does, delete enough of them and say so in the report.

**Interfaces:**
- `standing-fault.sh <branch> mutation "<file> [<file> ...]"`: lays the fault, runs `tools/mutation.sh` into a
  temporary directory, then `tools/mutation-summary.sh`.
  - **Caught** (exit 0) only if every named file is `red`.
  - **MISSED** (exit 1) if any named file is not red.
  - **Did not run** (exit 3) if Stryker did not run.
- The line in `standing-faults.txt` is
  `drill/11-hollow-test mutation src/Gametest.Logic/Hollow.cs src/Gametest.Logic/Signature.cs`.

- [ ] **Step 1:** Create and push the drill branch: `git push origin drill/11-hollow-test`. A new branch name only;
  never force.
- [ ] **Step 2:** Add the `mutation` judge. Update the header comment's judge list and the `case` of allowed judges.
- [ ] **Step 3:** Run `tools/standing-fault.sh drill/11-hollow-test mutation src/Gametest.Logic/Hollow.cs src/Gametest.Logic/Signature.cs`.
  Expected: `caught by mutation`. Then `git status` shows a clean tree. Also run it with `src/Gametest.Logic/Nope.cs`
  added to the expected files. Expected: MISSED.
- [ ] **Step 4:** Add the line to `standing-faults.txt`. Commit.

### Task 5: The pull request

- [ ] Push `batch1/pr1-stryker` and open a pull request into `main`. The body has:
  - `Nothing to play: ...` with a reason of at least 10 characters;
  - what the owner reads: the `mutation-report` artifact of this pull request's weekly run, the summary lines, and
    `caught 5 of 5`;
  - the locked path and the owner's yes;
  - the rulings and the deferred items.
- [ ] Watch CI and the weekly run on the pull request. At most 12 pushes.
