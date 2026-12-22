# Tools Loose Ends Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Close what the tools hardening of 21 December 2026 left open: rows 11–14 of the tools survey and the small
findings the reviews of #123 and #124 deferred.

**Architecture:** Two pull requests. They are split by where each script's latest form lives, so the chain does not
conflict with `main` when it is merged.
- **PR C** goes to `main`. It covers `draw-frames.sh`, `play.ps1`, `owner-notes.sh`, and new tests for
  `publish-cluster.sh` and `standing-fault.sh`. The chain does not touch any of these.
- **PR D** is stacked on #124 (`side/tools-hardening-kill`). It covers `bot-check.sh`, `kill-cell-server.sh` and
  `freeze-cell-server.sh`, which the chain has changed and `main` has not.

**Tech Stack:** bash, PowerShell 7, Docker Compose v2. The tests are bash scripts with stub tools on `PATH`.

**Spec:** the survey `side/tools-survey.md` (the AI's scratch notes, rows 11–14). The deferred lines come from the
ledger of `docs/superpowers/plans/2026-12-21-tools-hardening.md` and the deferred items in the bodies of #123 and #124.
This plan quotes every row and finding it uses.

## Global Constraints

- **No locked path is touched.** That covers `.github/`, `.claude/`, `CLAUDE.md`, `docs/ai-handover.md`,
  `docs/first-day.md`, `sentences/`, `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`,
  `bank/`, `Directory.Build.*`, `.editorconfig` and `*.globalconfig`. CI therefore runs none of the new tests. They are
  run by hand, and each PR body names them.
- **Every script keeps its usage and arguments.** A message that changes is plain English for a non-programmer and
  names the next step.
- **Every existing `tools/*.test.sh` passes, and its old cases are not changed.** A new check goes in a new case.
  - Only stubs may grow, and the old cases must give the same results with them.
  - Tests stay narrow, one case per behaviour. This is the owner's wish.
- **Tests never run real Docker, gh, ssh, dotnet, Godot or a cluster.**
- `bash -n` is clean on every script.
- For `play.ps1`, this pwsh parse reports 0 errors:
  `pwsh -NoProfile -Command "[System.Management.Automation.Language.Parser]::ParseFile(...)"`.
- The game code, presets and protocol are untouched, and no C# file changes.
- **Commits:** end with the session's Co-Authored-By trailer, add files by path, and never push from a subagent.
- **Waiting:** a wait in a script is measured with `date +%s`, as `kill-cell-server.sh` already does, so tests can
  move a fake clock through stub `date` and `sleep`.

## Review Focus

1. **A drawing into `baselines/`** must be refused before anything is deleted. That includes `./baselines/x`, a path
   through a symlink, and `baselines` itself. Test: C1 `an out folder under baselines is refused`.
2. **A slow Docker during the gateway wait** must end the wait at 90 seconds of clock time, not after 90 loop turns.
   Test: C1 `the gateway wait counts seconds, not turns`.
3. **Two bot checks started at once** must get different Compose projects, so one cannot take the other down. Test:
   D1 `two bot checks get two projects`.
4. **A cell server that is already down when kill starts** must still have its lines read, through `ps -a`. Test: D2
   `a stopped cell server is still read`.
5. **The shared lookup moved into one file** must give byte-identical messages in kill and freeze. Test: D3 runs every
   old kill and freeze case unchanged.

---

## PR C — on `main` (branch `side/loose-ends`)

### Task C1: frame drawing waits by the clock, never draws into `baselines/`, names an unreadable disk, and clears its leftovers (`draw-frames.sh`)

Survey rows 12 and 13, and the final review of #123, minors 7 and 8.

**Files:** Modify `tools/draw-frames.sh`. Test `tools/draw-frames.test.sh`, adding four cases.

- [ ] **Step 1: Write four failing cases**
  - `the gateway wait counts seconds, not turns`
    - Stub `date` reads a clock file. Stub `sleep 1` adds 1 to it. The stub `docker … logs gateway` adds 10 and never
      prints "listening on udp".
    - Expect exit 1 and "the gateway did not log 'listening on udp' within 90 seconds".
    - Expect at most 10 `logs` calls for the gateway in `docker.log`.
  - `an out folder under baselines is refused`
    - Give `<cluster> "$root/baselines/frames"`. A stub `root` is not possible, so the case passes a path under the
      real repo's `baselines/` that does not exist yet.
    - Expect exit 1 and the message `draw-frames.sh does not draw into baselines/ (it is locked); give a folder under out/`.
    - Expect no docker call, and no folder created there.
  - `free space that cannot be read is named`
    - A stub `df` exits 1. Expect exit 1 and `could not read the free space of <out>; is the folder on a disk that is
      mounted?`.
  - `a leftover drawing folder is removed`
    - Put `$out/.draw-old123/x.png` in place before the run. After the run it must be gone. The run uses the existing
      partner-quits stub.
- [ ] **Step 2: Run** `bash tools/draw-frames.test.sh` and confirm that the 4 new cases fail and the 7 old ones pass.
- [ ] **Step 3: Implement in `tools/draw-frames.sh`**
  - Both waits, `ready_wait` and `join_wait`, use `start=$(date +%s)` and compare `$(date +%s) - start`.
  - The out folder is refused when its real path, resolved with `realpath -m`, is `$root/baselines` or lies under it.
    This check runs before `mkdir`, before `rm -f "$out"/*.png`, and before any docker call.
  - `df` is read with `|| true`. An empty or non-numeric result gives the message above.
  - Before `mktemp`, the script removes any `"$out"/.draw-*` folders, which can only be its own leftovers after a hard
    kill.
  - The header comment gets one line saying so.
- [ ] **Step 4: Run** `bash tools/draw-frames.test.sh`. Expected: `ok 11 of 11`.
- [ ] **Step 5: Commit** `tools/draw-frames.sh tools/draw-frames.test.sh`.

### Task C2: play says "busy" even when "not ready" arrives with it, and says when it stops a half-started cluster (`play.ps1`)

The final review of #123, minor 4, and the minor from its fix wave.

**Files:** Modify `tools/play.ps1`.

- [ ] **Step 1: In `Show-Lines`, a `busy*` line wins over every other result seen in the same batch.**
  - It is kept even when "not ready" comes after it.
  - "ready" never replaces a "busy" that was already seen.
- [ ] **Step 2: Add a message for `not ready` and `timeout`.**
  - In these two cases a cluster may have started. The `finally` block prints
    `stopping the half-started cluster on the development machine...` before closing stdin.
  - It then waits as for `ready`, up to 60 s, and prints the same "has stopped" or "the connection has ended" line.
  - After `busy`, `refused` or `ended` it stays silent, as it does now.
- [ ] **Step 3: Verify.** The pwsh parse reports 0 errors. Read the result handling once more against the five results:
  `ready`, `busy*`, `refused`, `not ready` and `timeout`/`ended`. PowerShell has no test harness here, so the PR body
  says so.
- [ ] **Step 4: Commit** `tools/play.ps1`.

### Task C3: the owner-notes tests cover a second page and an empty review (`owner-notes.test.sh`)

The deferred minors of task A5 in #123.

**Files:** Modify `tools/owner-notes.test.sh` only.

- [ ] **Step 1: Add two cases.**
  - `a note on the second page is listed`. The stub's `pulls/comments` endpoint returns a page 2 that holds a Note.
  - `a review with no text is not listed`. The fixture `review2` has an empty body and must be absent from the
    output.
- [ ] **Step 2: Simplify the stub path.** Replace `"$stub/data/../fail-$f"` with `"$stub/fail-$f"`. This is a stub
  change, so the old cases must keep their results.
- [ ] **Step 3: Run** `bash tools/owner-notes.test.sh`. Expected: `19 of 19 passed`.
  - Both new cases should pass at once, because the script already does this. Confirm that each one fails when its
    fixture line is removed, then put the line back.
- [ ] **Step 4: Commit** `tools/owner-notes.test.sh`.

### Task C4: tests for `publish-cluster.sh` and `standing-fault.sh` (survey row 14)

**Files:** Create `tools/publish-cluster.test.sh` and `tools/standing-fault.test.sh`.

- [ ] **Step 1: Write `publish-cluster.test.sh` with one case,
  `publishes five programs and copies the compose files and presets, and an old preset is removed`.**
  - The script is copied into a temporary "repo" with a fake `cluster/` folder.
  - Stub `dotnet` logs its arguments and makes the `-o` folder.
  - Expected:
    - five `dotnet publish` calls;
    - `compose.yml` and `compose.full.yml` copied;
    - `presets/*.json` copied;
    - a stale `presets/old.json` from before the run gone.
- [ ] **Step 2: Write `standing-fault.test.sh` with two cases.**
  - **Setup:** a temporary git repo has a bare `origin`, a commit holding `tools/standing-fault.sh`, and stub
    `tools/publish-cluster.sh` and `tools/bot-check.sh`. The bot-check stub prints `bot check: red: stale writes`.
    The branch `fault` changes `a.txt` and adds `new.txt`, and is pushed to `origin`.
  - **Case 1:** `a caught fault reads caught and the tree is restored`.
    - Run `tools/standing-fault.sh fault botcheck "stale writes"`.
    - Expect exit 0 and `fault: caught by botcheck`.
    - Afterwards `a.txt` equals HEAD, `new.txt` is gone, and `git status --porcelain` is empty.
  - **Case 2:** `an untracked file the fault also adds is kept`.
    - An untracked `new.txt` holding `mine` exists before the run.
    - Afterwards it still holds `mine`.
- [ ] **Step 3: Run both.** Both should pass against today's scripts. Confirm that each case can fail by breaking its
  expectation once, then restore it.
- [ ] **Step 4: Commit** the two test files.

---

## PR D — on #124 (branch `side/loose-ends-kill`, from `side/tools-hardening-kill`)

### Task D1: each bot check runs in its own Compose project (`bot-check.sh`, survey row 11)

**Files:** Modify `tools/bot-check.sh`. Test `tools/bot-check.test.sh`, adding one case.

- [ ] **Step 1: Write the failing case `two bot checks get two projects`.**
  - Run the script twice on a stub cluster folder.
  - The stub `docker` writes `$COMPOSE_PROJECT_NAME` to a file on its first call, then exits 1, so the script stops
    early.
  - Expect two names, both starting `gametest-botcheck-`, and different from each other.
- [ ] **Step 2: Run it.** It must fail, because today both runs use the folder name `cluster`.
- [ ] **Step 3: Implement.** Next to `export COMPOSE_FILE=…`, add `export COMPOSE_PROJECT_NAME="gametest-botcheck-$$"`.
  Every compose call in the script, including `finish`'s `down -v`, uses it. `standing-fault.sh` gets the fix through
  `bot-check.sh`.
- [ ] **Step 4: Run** `bash tools/bot-check.test.sh`. Expected: `16 of 16 passed`.
- [ ] **Step 5: Commit.**

### Task D2: kill and freeze read stopped servers, end their waits cleanly, and name the next step (`kill-cell-server.sh`, `freeze-cell-server.sh`)

The final review of #124, minors 6–9, and the deferred lines of tasks B1–B3.

**Files:** Modify both scripts. Test `kill-cell-server.test.sh` and `freeze-cell-server.test.sh`.

- [ ] **Step 1: Write the failing cases.**
  - kill: `a stopped cell server is still read`. The stub `compose ps --services` without `-a` leaves out
    `cellserver-2`, and with `-a` it lists it. The save line is written by cellserver-2, so expect `seen:`.
  - kill: `a line in the last second is still read`. The fake clock puts the drift line exactly at the deadline.
    Expect `seen:`.
  - kill: `a frames cluster alone is not taken for a play cluster`. The only running gateway has project
    `gametest-frames`. Expect `no cluster is running; start it with: tools/cluster.sh <pr>`.
  - freeze: `two running clusters are named, none is paused`.
  - freeze: `server 3 in the small form is refused`.
- [ ] **Step 2: Run them.** They must fail. The freeze cases may already pass; if one does, say so in the report.
- [ ] **Step 3: Implement.**
  - The service lists use `docker compose ps -a --services`.
  - Every `docker ps` and `docker compose ps` call runs under `timeout 10`. A timeout gives `Docker did not answer
    within 10 s; is Docker running? (try: docker ps)`, with exit 1.
  - The lookup skips project `gametest-frames`.
  - The wait loop reads the logs once more after the deadline, before it gives a verdict.
  - Each `NOT seen` verdict gets this ending: `; the lines above are what the cluster said: paste them into the pull
    request`.
- [ ] **Step 4: Run both tests.** Expected: kill `15/15`, freeze `5/5`.
- [ ] **Step 5: Commit.**

### Task D3: kill and freeze share one lookup (`tools/cell-server-lookup.sh`)

The final review of #124, minor 9: about 45 lines duplicated.

**Files:**
- Create `tools/cell-server-lookup.sh`. It is sourced, not run.
- Modify both scripts so they source it.

**Interfaces:** `cell-server-lookup.sh` defines functions only. They are:
- `find_running_cluster <pr>`: sets `dir` and prints the commit messages, or exits 1 with the existing messages;
- `read_form`: sets `form`, `log_services` and `cell_services`;
- `check_server <server>`: exits 1 with the existing messages;
- `container_of <service>`.

The scripts keep their own argument parsing, their traps and everything after the lookup.

- [ ] **Step 1: Move the shared blocks.** No message, exit code or order of calls may change.
- [ ] **Step 2: Run** every kill and freeze case unchanged. Expected: kill `15/15`, freeze `5/5`, and `bash -n` clean.
- [ ] **Step 3: Commit.**

## After the tasks (the controller)

- Every `tools/*.test.sh` passes on both branches; `frames-judge.test.sh` is expected to fail here, because node is
  not installed. `bash -n` is clean, and `play.ps1` parses.
- Each PR body:
  - lists what it closes;
  - gives the tests run by hand, with short results, as the owner asked;
  - has a line starting `Nothing to play:`, so the check "owner plays" reads it.
- After PR C is merged, `play.ps1` needs no copy: it runs on Windows from the owner's checkout.

## Left out, and why

- **`draw-sheet.sh` gets no test.** It does nothing without Godot, and its only own logic is the choice of drawer,
  which CI's sheets jobs run five times on every pull request.
- **`bot-check.sh`'s kill and registration loop gets no test.** It needs a cluster's timing to mean anything, and CI's
  botcheck job runs it on every pull request.
- **The busy line stays on stdout and the preset error on stderr.** `play.ps1` reads the busy line from stdout.
- **The busy probe stays written out in `cluster.sh` and `remote-cluster.sh`.** They are installed as separate files.
- **A disk that fills mid-drawing** still shows the old "never printed" lines. Only an empty log is named, by design
  in #123.
- **`frames-judge.test.sh` fails on this machine** because node is not installed. That is a machine setup matter and
  needs no code change. It has been left as is.
