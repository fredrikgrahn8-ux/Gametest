# The walking skeleton: design

*16 December 2026. The first milestone of [the hand-over](../../ai-handover.md) (section 4), due 10 January 2027.
Read with the hand-over's sections 4 and 7 and the concept's 16.1, 16.5, 16.6 and 17.10.*

## Intent

The skeleton is the path every later feature is built and played on, and nothing else. When it stands, the owner
can take any pull request's build from CI, start the cluster on the development machine with one command, fetch
the client to the target machine with one command, press one button and play a sentence in two windows, having
read that the build is the pull request's. If that loop is a chore, it is mended before any feature (hand-over 7).

The sentence played: **two players see each other move.**

## Goals

1. A **gateway**, one **cell server** and a **client**, built by CI from the pull request's head commit.
2. **One command on the development machine** starts the cluster of a given pull request's CI build, with a preset.
3. **One command on the target machine** fetches that pull request's Windows client from CI and starts it.
4. The client's **start menu** shows the client's commit and the cluster's commit, and the button
   **"Start test match (2 windows)"**.
5. The button opens **two windows side by side**, each a client logged in and standing in the preset's place, in
   seconds. **One key hands the controls** from one window to the other.
6. Each player moves with the keyboard and mouse and **sees the other move**, smoothly.
7. **The smoke run** joins CI as a check: the built cluster and one client are started on GitHub's machine; red
   if a program fails to start or stops, or if the cell server has not logged that a client joined within a time
   limit.
8. **Measurement 11, the renderer**: the same test scene in Godot's Mobile and Forward+ renderers, started from
   the start menu on the target machine, with the frame rate on screen. The owner chooses.
9. **The scene frames**: the preset drawn on GitHub's machine with Godot's movie writer and compared with
   reg-cli; five clean runs compared; the judge kept or struck by the owner (hand-over 4 and 7.4).
10. Drill rows **12, 13, 14, 15 and 31** seen by the owner.

## Non-goals

Not in the skeleton, and not begun in it:

- A second cell server, the ownership registry, shadows, hand-over: the second milestone.
- PostgreSQL, the service host, the ledger, accounts, login tickets, the encryption layer (16.12): they join when
  they have something to do. The gateway lets in any client with the right protocol version.
- Ground, terrain, generated forms, animation, a real camera system, gamepad. A player is a capsule on a flat
  plane.
- Bots, load figures, delay and loss added on purpose.
- Anything on the network beyond the home network: no NAT, no internet play.

## Anti-goals

What would make this a failure even if it ran:

- **A client built on the development machine** being what the owner plays, or a start menu whose numbers are
  not the pull request's (row 31).
- **A cheat panel or a channel into the running game.** A scene is set up by a preset and nothing else (hand-over
  7).
- **Two windows that are one process sharing state.** Each window is its own client process with its own
  connection, as two players' machines would be; the test match is a convenience, not a shortcut.
- **Infrastructure of our own** beyond the list of section 1: no custom transport, discovery, serialisation or
  messaging. LiteNetLib, MessagePack-CSharp and NATS are taken whole.
- **A judge that grows**: the player of timelines presses named input actions at named frames and does nothing
  else; if it grows, it is struck.

## Constraints

- **Engine and runtime**: Godot 4.7.1 .NET (installed on the development machine; tried on GitHub's machines in
  the pre-flight). The client is built for Windows, the servers for Linux (17.10). The solution is on .NET 10; if
  Godot 4.7.1's C# projects cannot reference a .NET 10 library, the rule library and the servers move to the
  newest framework Godot supports, and that is said in the pull request.
- **Components** (16.2, licences read 16 December 2026): LiteNetLib (MIT) client to gateway, MessagePack-CSharp
  (MIT) for messages, NATS with the NATS.Net client (Apache-2.0) between programs, Docker Compose to start them.
- **Shape of the messages** (16.5, 16.6), kept from the start because they are cheap now and costly later: a
  protocol version the gateway checks; the server's turn number on every message; state as integers in
  centimetres; the client sends its own state 10 to 20 times a second, unreliable; the cell server sends others'
  state 10 times a second, unreliable; the client shows others 150 ms behind, smoothed, and its own character at
  once.
- **The two machines are on the same home network.** The development machine's address is dynamic
  (192.168.50.55 on 16 December 2026), so the client finds the gateway by LiteNetLib's own LAN discovery; no
  address is typed.
- **What is played is CI's build** of the pull request's last commit (hand-over 7). On a `pull_request` run the
  commit stamped into the builds is the pull request's head commit, not the merge commit GitHub runs on, so that
  it matches the number GitHub shows on the pull request.
- **The owner's setup on the target machine** is one-time: GitHub CLI installed (`winget install GitHub.cli`) and
  logged in with a **fine-grained token that can only read** this repository's contents and Actions
  (`gh auth login --with-token`), never with the owner's full account: `play` and the client are the AI's code and
  run as the owner's Windows user, so whatever token gh holds is within their reach. Both chosen by the owner,
  16 December 2026; the CLI over public releases, so that CI gets no write access and nothing is published.
- **The owner's setup on the development machine** is one line, once: the firewall (`ufw`, active) opened for the
  gateway's ports from the home network only, with `sudo`. On the target machine, Windows' firewall asks on the
  client's first start; the answer is *allow* on private networks.
- **The judges join through the CI file**, a locked path: each pull request that adds one is merged by the owner
  over a red *locked paths*, expected and counted (hand-over 4). A new check joins `judges` in `ci.yml`, so the
  ruleset does not change.
- **Stop rules** (hand-over 3) hold for every pull request here: twelve pushes after the first CI run; three
  failed plays.

## Approaches

**How the client reaches the target machine** (the owner's choice):

1. **GitHub CLI on the target machine** — *chosen*. One-time setup of five minutes; then one command fetches the
   pull request's artifact. CI keeps read-only rights and nothing is published.
2. A public release per pull request: no setup, but CI runs the pull request controls get write access, and the
   releases must be cleaned up.
3. The development machine fetches the build and serves it on the home network — *struck*: what is played would
   pass through the machine the AI works at.

**How gateway and cell server talk** (the AI's call): through NATS, as the concept says, rather than a direct
socket. NATS is taken whole, and the second cell server in the second milestone joins the same way.

**How the cluster runs on the development machine** (the AI's call): CI publishes the servers for Linux as an
artifact; a script fetches the pull request's artifact and starts NATS, the gateway and the cell server with
Docker Compose on stock images (NATS's, Microsoft's .NET runtime), with the published programs mounted. No image
registry.

## The parts, as decided

**Projects.**

| Project | What it is |
|---|---|
| `src/Gametest.Rules` | The rule library: the protocol version, the message types, the preset's data, the integer position. No engine types. |
| `src/Gametest.Gateway` | Holds client connections (LiteNetLib), answers LAN discovery, checks the protocol version, forwards to the cell server over NATS and back. Prints its commit. |
| `src/Gametest.CellServer` | Holds the players in its cell, runs the turn at ten a second, sends each player the others' state. Logs `client joined` with the player's id. Loads the preset it is started with. Prints its commit. |
| `client/` | The Godot project: the start menu, the test match, the player, the renderer test scene. |
| `tests/…` | Tests of the rule library and of the servers' logic that needs no network. |
| `cluster/` | The Docker Compose file and the presets. |
| `tools/` | The two commands: `cluster.sh` (development machine) and `play.ps1` (target machine). |

**The start menu.** Text and buttons, nothing drawn:

```
  Gametest
  Client  commit 7992672   (pull request #14)
  Cluster commit 7992672   found at 192.168.50.55
                           — or: "no cluster found on the network"

  [ Start test match (2 windows) ]     preset: two-close
  [ Measure renderer: Forward+ ]  [ Measure renderer: Mobile ]
```

The cluster's commit comes from the gateway's answer to discovery. If discovery finds nothing within five
seconds, the menu offers a field for the address, which `cluster.sh` prints when it starts: a fallback, so that a
blocked broadcast is not a failed play. When the two commits differ, the line says so
in red; the owner does not play (row 31).

**The test match.** The button starts a second client process with the same build, and both log in. The windows
take the left and right halves of the screen. The window that has the controls holds the mouse; one key (proposed:
F1) releases it and gives the controls to the other window. Each player is a capsule with a name above it, on a
flat plane with a grid, the camera behind it. WASD moves, the mouse turns.

**The preset.** A small file in `cluster/presets/`: two places five metres apart, facing each other. The cluster
command takes its name; the default is `two-close`. Clients are placed in the preset's places in the order they
join. The cell server loads it through the same code that will load every world.

**The two commands.**

- *Development machine*, in a terminal: `tools/cluster.sh 14` fetches the CI artifact of pull request 14's last
  successful run and starts the cluster with the default preset; `tools/cluster.sh 14 two-close` names the preset.
  Ctrl+C stops it.
- *Target machine*, in PowerShell: `play 14` fetches pull request 14's Windows client from its last successful CI
  run into a folder of its own and starts it. How `play` gets onto the machine the first time is one line the
  owner runs once, given with the first pull request, which fetches it from that pull request's branch; after the
  first merge it is fetched from `main` only, and a pull request that changes it says so.

**The checks.** CI gains, inside `ci.yml` and under `judges`: the Godot export of the Windows client as an
artifact; the servers published for Linux as an artifact; the **smoke run** (cluster started with its compose file
from the artifact, one headless client that joins and sends its own state for a few seconds without moving, red unless the cell
server's log says `client joined` within 30 seconds and every program is still running at the end). The client
has no mode that moves by itself: input comes from the keys, or from the player of timelines in the third pull
request, and from nothing else. Later, in its own pull
request: the **scene frames**.

**Measurement 11.** Each renderer button starts a new client process with that renderer, showing one test scene:
sun, sky, one shadow at close range, a few hundred boxes and the two capsules, the frame rate and the renderer's
name on screen. The owner reads the rate and looks at both on the target machine, and chooses; the choice is
written into the concept's 17.10 by the owner.

**The scene frames** (goal 9). The preset is drawn on GitHub's machine: the cluster started, the client started
with Godot's movie writer at a fixed rate, a timeline in the preset pressing named input actions at named frames
(the player of timelines), frames kept at the preset's checkpoints, compared with reg-cli against the approved
baselines. Five clean runs of one commit are compared with each other first; if no frame holds still, or no
tolerance parts five clean runs from the smallest planted fault, the judge is struck (hand-over 7.4). Until the
owner keeps it, the frames job runs and reports but is not one of the jobs `judges` needs, so a judge on trial
blocks nothing; keeping it is then one small pull request over the lock that adds it there. The tolerance is a
threshold: the owner puts the figure in `thresholds/` by hand once the runs are read. The frames job's candidate
images for *approve* go in the artifact `approve-candidates`, which `approve.yml` reads; only one job of a run
makes that artifact.

## Order of pull requests

1. **The skeleton and the smoke run**: the projects, the start menu, the test match, the preset, the two
   commands, and the CI additions (client export, servers' artifact, smoke run). Locked path: `ci.yml`. The owner
   plays the sentence from it.
2. **Measurement 11**: the renderer buttons and the test scene. No CI change.
3. **The scene frames**: the movie writer, the player of timelines, reg-cli, the five clean runs. Locked path:
   `ci.yml`. The owner keeps or strikes the judge.

Then the drill rows 12 to 15 and 31, each fault a `drill/…` branch with a pull request into `main` that is never
merged; `ci.yml` is not changed for them. Row 15, the fault no machine sees, is chosen by the owner: **the other
player's movement mirrored**, left for right, which every check passes and two windows side by side show at
once. Row 31 plants a cluster started from another commit than the client's.

## Left to the builder

- Ports, message layouts, the discovery handshake, how the gateway and the cell server name their NATS subjects.
- The F1 key and how the controls are handed between two processes on Windows, as long as one key does it
  without a click; if Windows will not let one process give the focus to another, say so in the pull request.
- How the commit is stamped into the client and the servers.
- The smoke run's exact time limits.
- Whether a pull request's CI caches Godot and its export templates.
