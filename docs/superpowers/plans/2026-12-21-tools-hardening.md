# Tools Hardening Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The ten worst weaknesses found in `tools/` on 21 December 2026 are fixed, so that a script the owner runs
says plainly what went wrong, never looks ready when it is not, and leaves nothing behind.

**Architecture:** Two pull requests. **PR A** (branch `side/tools-hardening`, base `main`) holds the scripts that are
on `main`: `cluster.sh`, `remote-cluster.sh`, `play.ps1`, `draw-frames.sh` and `owner-notes.sh`. **PR B** (branch
`side/tools-hardening-kill`, base `side/silo-move`, #122) holds `kill-cell-server.sh` and `freeze-cell-server.sh`,
which exist only in the chain. Every bash fix gets a test in the style of `tools/remote-cluster.test.sh`: a stub
`docker`/`gh` on `PATH` and never the real ones.

**Tech Stack:** bash, PowerShell 7 (`pwsh` is on the AI's machine for parsing), jq, Docker Compose.

**Spec:** the survey `scratchpad/side/tools-survey.md` (rows 1–10), and the owner's answer of 21 December 2026:
"Alla 10, i två PR:er".

## Global Constraints

- **No locked path** is touched: not `.github/` (so CI does not start running the new tests; they are run by hand and
  named in each PR body), `.claude/`, `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`, `sentences/`,
  `recipes/`, `look/`, `proportions/`, `thresholds/`, `baselines/`, `measures/`, `bank/`, `Directory.Build.*`,
  `.editorconfig`, `*.globalconfig`.
- **Every script's usage and arguments stay as they are.** A message that changes is plain English for a
  non-programmer and names the next step.
- **Every existing `tools/*.test.sh` passes unchanged** (`remote-cluster.test.sh` 39/39, `bot-check.test.sh` 15/15,
  `trial.test.sh` 30/30, `mutation-summary.test.sh` 19/19, `frames-judge.test.sh`, `owner-notes.test.sh`,
  `sentences-missing.test.sh`). A new check goes in a new test case, never by changing an old one.
- **Tests never run real Docker, gh, ssh or a cluster**; `bash -n` is clean on every script; `pwsh -NoProfile -Command
  "[System.Management.Automation.Language.Parser]::ParseFile(...)"` reports no errors for `play.ps1`.
- The game code, presets and protocol are untouched; no C# file changes.
- Commits end with the session's Co-Authored-By trailer; never `git add -A`, `.` or `-f`; never push from a subagent.

## Review Focus

1. **A preset name with a slash or `..`** (`-Preset ../x`) must be refused, not looked up outside `presets/`. Test:
   Task A1 `refuses a preset with a slash`.
2. **The busy check must not refuse the owner's own play cluster restarting** (the lock it already holds). Test: Task A2
   `a cluster started by play itself is not busy after it stopped`.
3. **`down -v` must only remove the play cluster's own volumes**, never a named volume of another project. Test: Task
   A3 asserts the exact `docker compose -f … down -v` call inside the cluster's own folder.
4. **The kill verdict when the line comes late** (after 20 s, before 60 s) must be "seen", not "NOT seen". Test: Task
   B1 `a line after 25 seconds is seen`.
5. **Two running clusters** (a play cluster and a frames cluster) must make the kill script name both and pick none.
   Test: Task B2 `two running clusters are named, none is touched`.

---

## PR A — on `main`

### Task A1: the preset is checked before anything starts (`cluster.sh`, `remote-cluster.sh`)

**Files:** Modify `tools/cluster.sh`, `tools/remote-cluster.sh`. Create `tools/cluster.test.sh`. Modify
`tools/remote-cluster.test.sh` only by adding cases.

- [ ] Failing tests: `cluster.test.sh` (stub `gh`, `docker`, `curl`/download step stubbed as the script does it, a
  fake cached cluster dir with `presets/across-the-border.json` and `presets/silo-kill.json`):
  - `an unknown preset is refused and the names are listed`: `cluster.sh 5 silo-kil` exits 1, prints
    `there is no preset 'silo-kil'; the presets are: across-the-border, silo-kill`, and never calls `docker compose up`.
  - `refuses a preset with a slash`: `../x` and `a/b` exit 1 with the same message form; no `docker` call.
  - `a known preset starts`: `silo-kill` reaches `docker compose … up`.
  - In `remote-cluster.test.sh`, a new case: an unknown preset ends in exit 1 with the same message and the lock freed.
- [ ] Implement: in `cluster.sh`, after the cluster folder is ready and before `down -v`/`up`, refuse a name that is
  empty of `.json`, contains `/` or `..`, or has no `$dir/presets/$preset.json`; list `presets/*.json` basenames sorted,
  joined by ", ". `remote-cluster.sh` passes the message on unchanged (it already prints the cluster's lines).
- [ ] All tool tests green; commit.

### Task A2: a cluster already running anywhere makes play say "busy" (`cluster.sh`, `remote-cluster.sh`)

- [ ] Failing tests (stub `docker ps` output through a file, as `remote-cluster.test.sh` does):
  - `remote-cluster.test.sh`: `a frames cluster running makes play busy`: `docker ps` lists a container whose label
    `com.docker.compose.service` is `gateway` and whose working dir is not under `~/.cache/gametest/cluster` → exit 1,
    `busy: a cluster is already running on this machine (project gametest-frames); stop it first`.
  - `cluster.test.sh`: the same with `cluster.sh` → exit 1, the same line, no `up`.
  - `a cluster started by play itself is not busy after it stopped`: no running gateway → starts.
- [ ] Implement: one check in both scripts, `docker ps --filter label=com.docker.compose.service=gateway --format
  '{{.Label "com.docker.compose.project"}}'`; any line → busy, naming the projects. Keep `remote-cluster.sh`'s existing
  working-dir check (the new one covers it; remove it only if its test cases still pass with the new check).
- [ ] All tool tests green; commit.

### Task A3: stopping a cluster removes its database volume (`remote-cluster.sh`, `draw-frames.sh`)

- [ ] Failing tests: in `remote-cluster.test.sh`, `stopping removes the cluster's volumes`: the stub docker log shows
  `docker compose -f compose.yml down -v` run in the cluster's own folder. A new `tools/draw-frames.test.sh` (stub
  `docker`, `godot`, `dotnet`, `jq` real) asserts both of `draw-frames.sh`'s `down` calls carry `-v` and `-p
  gametest-frames`.
- [ ] Implement: `down -v` at `remote-cluster.sh:107` and `draw-frames.sh:76, 121`.
- [ ] All tool tests green; commit.

### Task A4: play says what it is doing while it stops (`play.ps1`)

- [ ] Implement: before `WaitForExit(60000)` print `stopping the cluster on <host> (up to a minute)…`; after it,
  `the cluster has stopped` when it exited, or `the cluster did not say it stopped within a minute; if the next start
  says busy, wait a minute and try again` when it did not. No other behaviour changes.
- [ ] Check: `pwsh` parse with no errors; a review of the diff (no PowerShell test harness exists; this is said in the
  PR body). Commit.

### Task A5: owner notes are read from reviews too (`owner-notes.sh`)

- [ ] Failing tests in `owner-notes.test.sh` (new cases; it already feeds JSON through a stub `gh`): a `Note:` in a
  review body (`pulls/<n>/reviews`) and one in an inline review comment (`pulls/comments`) are both listed, with their
  pull request number and link, in the same form as an issue comment's note.
- [ ] Implement: page `repos/$repo/pulls/comments` the same way as `issues/comments`; for reviews, page
  `repos/$repo/pulls?state=all` and then each pull request's `reviews`, keeping only the owner's (the same author rule
  the script already uses for comments). Merge into the one list before printing.
- [ ] All tool tests green; commit.

### Task A6: frame drawing never fills `/tmp` and blames the disk when it is full (`draw-frames.sh`)

- [ ] Failing tests in `draw-frames.test.sh`:
  - `the movie is written under the output folder`: the stub godot records its `--write-movie` path; it is under
    `$out/.draw-`, not `/tmp`; the folder is gone after the run.
  - `too little free space is refused before drawing`: a stub `df` reporting 100 MB free under the output folder →
    exit 1, `there is too little free space under <out> (100 MB); the drawing needs about 3 GB`, no godot call.
  - `a full disk is named, not the client`: the stub godot exits 0 but the draw log cannot be written (the work folder
    made read-only) → the message names the disk, not "the client never printed it".
- [ ] Implement: `work="$(mktemp -d "$out/.draw-XXXXXX")"`; before drawing, `df -Pm "$out"` must show at least
  `DRAW_MIN_FREE_MB` (default 3000) free; if `draw.log` is missing or empty after the draw, say that the drawing's log
  could not be written (often a full disk) instead of listing every checkpoint as never printed.
- [ ] All tool tests green; commit.

## PR B — on `side/silo-move` (#122)

### Task B1: the kill script waits for the lines it needs and gives a verdict (`kill-cell-server.sh`)

- [ ] Failing tests in a new `tools/kill-cell-server.test.sh` (stub `gh`, `docker`, `sleep` fast-forwarded through a
  fake clock file):
  - `the lines come and are seen`: after the restart, the stub logs gain `loads the save of cell server 1` at 3 s →
    prints the lines and `seen: the save was loaded`, exit 0.
  - `a line after 25 seconds is seen`.
  - `no line within 60 seconds is NOT seen`: prints `NOT seen within 60 s: nothing loaded the save of cell server 1`,
    exit 1.
- [ ] Implement: replace `sleep 20` with a loop of up to 60 s (by `$SECONDS`) that reads the logs since the kill once a
  second and stops when `loads the save of cell server <n>` is there; with a silo preset (`"silo": true` in the
  running preset) it waits for `loads the silo of cell server` or `the silo moved here has no save` as well, up to the
  same 60 s. Print the matching lines once, then the verdict.
- [ ] All tool tests green; commit.

### Task B2: the kill and freeze scripts find the cluster that is running (`kill-cell-server.sh`, `freeze-cell-server.sh`)

- [ ] Failing tests:
  - `the running cluster is found after a new commit`: the pull request's head is `bbb…`, the running project's working
    dir is the cached `aaa…` folder → it is used, with the line `the running cluster is commit aaa1234; the pull
    request is now at bbb1234`.
  - `two running clusters are named, none is touched`: exit 1, both named.
  - `no running cluster`: exit 1, `no cluster is running; start it with: tools/cluster.sh <pr>`.
- [ ] Implement: find running projects by `docker ps --filter label=com.docker.compose.service=gateway --format
  '{{.Label "com.docker.compose.project.working_dir"}}'`, keep those under `~/.cache/gametest/cluster/`; exactly one
  → use it; else the messages above. The pull request argument stays and is used for the commit comparison and the
  messages.
- [ ] All tool tests green; commit.

### Task B3: both forms of the cluster, and a missing container named (`kill-cell-server.sh`, `freeze-cell-server.sh`)

- [ ] Failing tests:
  - `the full form reads the world and saving modules`: the running project has `module-world` and `module-saving`
    services and no `servicehost` → the logs are read from those, and server 3 is accepted.
  - `server 3 in the small form is refused` with `the small form has cell servers 1 and 2`.
  - `freeze with no container says so`: exit 1, `the cluster has no container for cellserver-1; is it running?`.
- [ ] Implement: read the services of the running project (`docker compose ps --services`), choose `servicehost` or
  `module-world module-saving` for the logs, accept the cell servers that exist; reuse `container_of` in
  `freeze-cell-server.sh` before `pause`.
- [ ] All tool tests green; commit.

## After the tasks (the controller)

- Every `tools/*.test.sh` green, `bash -n` on every script, `pwsh` parse of `play.ps1`.
- PR A into `main`; PR B into `side/silo-move`. Each body lists the survey row it fixes, the tests run by hand (CI runs
  none of them; `.github/` is locked), and what the owner will see differently, with one short check the owner can do.

## Left out (rows 11–14 of the survey, for a later choice)

- `bot-check.sh` and `standing-fault.sh` share the Compose project name "cluster".
- `draw-frames.sh`'s 90 s wait counts loop turns; `draw-frames.sh` would empty a `baselines/` output folder.
- No tests for `draw-sheet.sh`, `publish-cluster.sh` and `standing-fault.sh`.
