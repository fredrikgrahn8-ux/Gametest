# Play starts the cluster Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `play <n>` on the target machine starts pull request `<n>`'s cluster on the development machine, starts
the client when the cluster is ready, and stops the cluster when the client is closed, or when the connection
breaks.

**Architecture:** OpenSSH, built into Windows and already running on the development machine, carries one
command. A key made on the target machine is accepted on the development machine **only** for a forced command,
`tools/remote-cluster.sh`, which reads the one line the client sent (`cluster <n> [small|full] [preset]`), refuses
anything else, starts `tools/cluster.sh` in the background, prints `ready` when the gateway listens, and stops the
cluster when its input closes. `tools/play.ps1` opens that connection when told where the server is, waits for
`ready`, starts the client, waits for it to close, and closes the connection.

**Tech Stack:** bash and Docker Compose on the development machine; PowerShell 5.1/7 and Windows OpenSSH on the
target machine. Nothing new is built where a ready-made tool does it (SSH, its forced command, its key options).

**Spec:** the owner's request and choice of 18 December 2026 (option A: play starts the cluster over SSH; the key
locked to one command; a broken connection stops the cluster). Hand-over section 1, rule 3.

## Global Constraints

- `play <n>` without the new setting behaves exactly as today (downloads and starts the client only).
- The setting: `$env:GAMETEST_SERVER` (e.g. `fredrik@192.168.50.55`) and the key `$HOME\.ssh\gametest_play`; both set once by the owner. With `-Full`, the full form (`FORM=full`).
- The key can do nothing but start and stop a cluster: in `authorized_keys` it carries `restrict,command="<path>/remote-cluster.sh"`. The line is shown to the owner, who adds it or says yes to it being added; the AI never adds a key without that yes.
- `remote-cluster.sh` accepts exactly `cluster <digits 1-6> [small|full] [preset of a-z, 0-9 and -]`; anything else: one line `refused` and exit 1. It never passes text from the line to a shell unvalidated.
- The cluster stops on: the client closed (play closes the connection), Ctrl+C in the play window, the connection broken, or 8 hours. Stopping means `docker compose down` of that cluster, and nothing else is touched.
- One cluster at a time: if a cluster started by `remote-cluster.sh` is already up, the new one is refused with a line saying so (a second `play` does not tear down the first).
- No locked path is touched. Documents, comments and commit messages in English; commits end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. The connection breaks (Wi-Fi drops) while the cluster runs: it is down within a minute.
2. The client closes before the cluster was ready (or the cluster never gets ready): nothing is left running.
3. A line with shell characters (`cluster 28; rm -rf ~`, `cluster $(id)`, a preset `../x`) is refused before anything runs.
4. `play` run twice while the first cluster runs: the second says the cluster is busy; the first keeps running.
5. CI's build for the pull request is missing: `play` says so before it opens the connection, as today.

---

### Task 1: The forced command: `tools/remote-cluster.sh`

**Files:** Create `tools/remote-cluster.sh`, `tools/remote-cluster.test.sh`.

- Reads the command from `$SSH_ORIGINAL_COMMAND` (or, for tests, `$1`). Validates as in Global Constraints with bash regular expressions, never `eval`.
- Starts `${CLUSTER_SH:-$HOME/.local/bin/cluster.sh} <n> [preset]` with `FORM` set, in a process group of its own (`setsid`), logging to a file under `${XDG_RUNTIME_DIR:-/tmp}/gametest-remote/`. A lock file there (`flock`) makes one cluster at a time.
- Prints the cluster's lines as they come, and `ready` once the gateway logs `listening on udp` (from the started compose project's logs), within 180 s; otherwise `not ready`, stops it, exit 1.
- Then blocks on its standard input; at end of input (or after 8 h) stops the cluster: SIGINT to the group, then `docker compose -f <the form's file> down` in the cluster's directory (`~/.cache/gametest/cluster/<sha>`, read from cluster.sh's first lines or from compose's project), and prints `stopped`.
- `tools/remote-cluster.test.sh` runs it against a stub `CLUSTER_SH` (a script that prints the lines cluster.sh prints and then sleeps; and a stub `docker` on `PATH` answering `compose logs` with `listening on udp` and recording `down`) for: the four kinds of refused lines of Review Focus 3; a good line to `ready`, then closed input to `stopped` with `down` recorded; a second start while the first holds the lock refused; a stub that never gets ready to `not ready` and nothing left. Prints `ok N of N`.
- [ ] Write the test first, see it fail, write the script, see `ok`. `bash -n` both.
- [ ] Commit: "A forced command starts and stops one cluster for the target machine".

### Task 2: `play` starts and stops the cluster: `tools/play.ps1`

**Files:** Modify `tools/play.ps1`.

- New switch `-Full`. When `$env:GAMETEST_SERVER` is set: after the client is ready on disk, start `ssh -T -i $HOME\.ssh\gametest_play -o BatchMode=yes -o ServerAliveInterval=15 -o ServerAliveCountMax=4 $env:GAMETEST_SERVER "cluster <n> [full]"` as a process with redirected standard input and output; show its lines; on `ready` start the client; on `refused`, `not ready` or the process ending, say so and stop.
- Wait until every client process started from this build's folder has exited (the test match opens two windows), then close the SSH process's input, wait up to 60 s for `stopped`, and exit. A `try/finally` closes the input on Ctrl+C or an error.
- Without `$env:GAMETEST_SERVER`: exactly today's behaviour.
- [ ] Parse-check with `pwsh -NoProfile -Command "[scriptblock]::Create((Get-Content -Raw tools/play.ps1)) | Out-Null"`; and a dry run on the development machine against a local SSH-less stub is not required (the target machine is the only place it is judged: the owner plays it).
- [ ] Commit: "play starts the pull request's cluster on the development machine and stops it when the game closes".

### Task 3 (controller): a live check on the development machine, and the owner's setup

- [ ] No live run by the AI: `cluster.sh` uses the host network, which is the owner's, so the real start and stop is checked only by the owner on the target machine. The AI's check is Task 1's stub test.
- [ ] The pull request's description gives the owner's one-time setup, exactly: on the target machine `ssh-keygen -t ed25519 -f $HOME\.ssh\gametest_play -N '""'`, then paste the `.pub` line into the conversation; the AI shows the `authorized_keys` line with `restrict,command=…` and adds it only after the owner's yes; then `setx GAMETEST_SERVER fredrik@192.168.50.55`, a new window, and the new `play.ps1` installed as before.
- [ ] The description's sentence for the owner: *play starts and stops the cluster* (with this pull request's own number), with the reply form.
