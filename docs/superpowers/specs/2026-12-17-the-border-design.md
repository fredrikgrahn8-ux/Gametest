# The border: design

*17 December 2026. The second milestone of [the hand-over](../../ai-handover.md) (section 4), due 7 February 2027.
Read with the hand-over's sections 1, 3, 4, 7.1 and 8 (rows 23 and 24) and the concept's 16.1 to 16.3, 16.9,
16.10, 16.14 and 18.2. Built on the walking skeleton (`2026-12-16-walking-skeleton-design.md`).*

## Intent

The second milestone exists so that the game is never built on one server and split afterwards (hand-over 4). It
puts the hardest part of the network first (concept 18.1, risk 1). When it stands, every later feature is built
and played across a border that moves by itself, judged on every pull request by bots that walk across it.

The sentence played by the owner: **a player walks across the border between two cell servers while the other
watches, and neither sees a break.**

A second sentence follows from the owner's choice that the border moves by load: **while bots crowd one side, the
border moves past the two players, and neither sees a break.**

## The owner's answers (17 December 2026)

- **The border moves by load in this milestone**, as concept 16.3 describes, rather than a fixed line.
- **PostgreSQL joins in the second pull request**, for the ownership registry and the fencing number
  (measurement 5).
- **The bots are started by the owner from the target machine** with a `bots` command fetched like `play`, aimed
  at the cluster on the development machine.
- **The service host gets a skeleton for every service** of 16.2, not only the world server.
- **Drill row 23 is adapted**: "a player copied by hand-over" stands in for "a carried thing copied", and "a
  transfer that books one side only" waits for the first feature with a ledger. The owner writes that deferral
  into the hand-over's section 10 (a locked file).
- **The bot check is on trial first**, outside `judges`, like the scene frames: it reports and blocks nothing
  until the owner has put its floors in `thresholds/`; then one small pull request puts it under `judges`.
- **The owner's yes for every `ci.yml` change this design lists** (pull requests 1, 2, 5, 6 and 7), each with at
  most three fix pushes, and a word to the owner at every push.

## Goals

1. **Two cell servers, always.** `tools/cluster.sh` starts two cell servers, the service host, the gateway, NATS
   and PostgreSQL. A second compose file, the full form, starts three cell servers and every module as a program
   of its own (16.1).
2. **The partition answers one question:** *who owns this point?* (16.3). All other code asks only that.
3. **Cells split and merge.** The flat plane is divided into cells of 2 km. A cell over its load ceiling splits in
   four, down to 250 m. Four cells under their floor merge again.
4. **The cell manager** in the world server reads the cell servers' load reports over NATS, and moves cells at the
   edge from a loaded server to its neighbour. A cell without a player has no server (16.3, 16.10).
5. **The ownership registry and the fencing number**:
   - in memory in the first pull request;
   - in PostgreSQL from the second (16.10).

   A cell server's every write carries its fencing number, and the gateway and the registry refuse an old one.
6. **Hand-over** (16.3). When a player crosses into another server's cell by more than the inertia band, or when
   their cell is moved to another server, the old owner sends the whole state to the new one, and the gateway
   switches the client. The client notices nothing.
7. **Shadows.** Each cell server gets a read copy of the neighbour's entities near the border, so a player sees
   the other player on the other side. The shadows go through NATS first; measurement 7 decides between NATS and a
   direct connection.
8. **The service host**: the world server (partition, cell manager, registry) and a skeleton of every other
   service of 16.2. The skeleton covers:
   - NPC strategy;
   - economy and ledger;
   - contracts and market;
   - structures and production;
   - delta layer;
   - social;
   - saving;
   - accounts and characters;
   - shuttle traffic.

   Each is a module that speaks only through messages on NATS, and a test holds that rule.
9. **The bot** (16.14, hand-over 7.1): a console program with no picture. It uses the rule library and the
   client's network code, logs in through the gateway and walks. It walks across the border, back and forth.
10. **The bot check**, on trial first and then a judge on every pull request (hand-over 7.1):
    - **Run:** CI starts the small cluster with two cell servers and some tens of bots that walk across the
      border while one cell server is frozen and replaced.
    - **Counts that must be zero:** a player who exists twice, a player who is nowhere, a write accepted from the
      replaced cell server.
    - **Floor:** it also prints the number of hand-overs, and is red under a locked floor.
11. **The `bots` command** on the target machine, for measurements 4, 6 and 7. The owner starts it and reads the
    figures off the screen.
12. **The weekly run**: the full form with bots, and the standing faults (hand-over 4 and 8).

## Non-goals

- **Fights, NPCs with a body, parties and anchors.** Anchors and events across the border join with the first
  feature that has a party or a fight. The partition's code leaves room for them: it answers *who owns this
  entity*, not only *this point*.
- **The emergency brake** (16.3): it needs fights. Splitting stops at 250 m.
- **The services' content**:
  - no ledger entries;
  - no contracts;
  - no structures;
  - no saving of anything but the ownership registry;
  - no accounts or logins.

  The skeleton of each service holds its place and answers a call, nothing more.
- **Orleans, k3s, OpenTelemetry**: after measurement (16.1).
- **Measurement 1** (a cell server under load): the milestone after this one.
- **Ground and terrain.** The world stays a flat plane. Cells are laid out on it in metres from the origin.

## Anti-goals

- **A border that can be seen.** The sentence is the judge: any stutter, jump, vanishing or doubling at the
  border fails it, whatever the machines say.
- **Shared memory between modules.** The service host's modules reach each other only through messages that
  could go over a wire (16.1). A module that calls another's object is the failure the test guards against.
- **A bot with a back door.** A bot sends only what a client can send (hand-over 7.1).
- **A bot check that checks itself.** A bot that stands still makes every count zero, so the hand-over count has
  a floor, and the drill plants both faults (rows 23 and 24).
- **A cluster framework of our own** beyond the list of section 1: the cell manager, the ownership registry and
  the fencing number are ours (16.10). Discovery, messaging, storage and starting programs are taken whole
  (NATS, PostgreSQL with Npgsql, Docker Compose).
- **Empty services that grow without a feature.** The skeleton of each service is a module with a name, a NATS
  subject and an answer to one call; anything more waits for the feature that needs it.

## Constraints

- **Everything of the skeleton's design still holds:**
  - the shape of the messages (16.5, 16.6);
  - what is played is CI's build;
  - two machines on one home network;
  - the owner's one-time setup on the target machine;
  - judges join through `ci.yml`, over a red *locked paths*, expected and counted;
  - the stop rules (hand-over 3).
- **Components**: PostgreSQL and Npgsql (PostgreSQL License, added by the owner on 16 December 2026), NATS (with
  JetStream if a subscription needs to survive a restart), Docker Compose. Each licence is read again before the
  pull request that brings it in.
- **Godot 4.7.1 gives an empty `OS.GetCmdlineArgs()`.** Everything a client or bot needs is passed after `--`.
- **The simulation rate stays 10 a second**; cell servers run their turn on a thread of their own (16.10).
- **The milestone has a date**, 7 February 2027. A build the owner has played by then, or stop rule 5.

## Approaches

**How the border moves** (the owner's choice): *by load*. A fixed straight line was the AI's recommendation,
because a moving border needs load and only the bots make load. The owner chose the concept's form now, so the
cell manager and splitting are in this milestone, and the bots are what move the border in the test.

**Where the registry lives first** (the owner's choice): in memory in the first pull request, then PostgreSQL in
the second. The first pull request can then be played before storage exists.

**How much the service host holds** (the owner's choice): *a skeleton of every service*. The AI recommended only
the world server. The owner chose every service, so that the boundaries between modules exist from the start.
The cost is code that no sentence plays yet. The rule against growth is in the anti-goals.

**How shadows travel** (left to measurement 7): through NATS first, because NATS is already there. A direct
connection is added behind a switch only for the measurement, and the loser is removed afterwards.

**How the gateway switches a client** (the AI's call): the gateway keeps one LiteNetLib connection per client.
On hand-over it changes which cell server's NATS subject the client's messages go to. Nothing in the client
changes, and the client is told nothing (16.3, "the client notices nothing").

## The parts, as decided

**Projects added.**

| Project | What it is |
|---|---|
| `src/Gametest.ServiceHost` | The service host: the world server's module (partition, cell manager, registry) and one module per service of 16.2, each behind its NATS subjects. |
| `src/Gametest.Bot` | The bot: a console program with the rule library and LiteNetLib, no Godot. |
| `src/Gametest.Rules` | Gains the partition's pure parts: cells, splitting and merging, *who owns this point*, the inertia band, the fencing number's rule. These parts are tested here without a network. |

**The preset `across-the-border`**, the new default:
- The two players stand 10 m apart, on either side of the line between two cells owned by different cell servers.
- A thin line is drawn on the ground where the border is.
- The match shows, in a corner, which cell server owns this window's player: `cell server 1`.

When the border moves, the drawn line moves with it.

**What the owner plays.**

1. `tools/cluster.sh <n>` on the development machine, as before.
2. `play <n>` on the target machine, then *Start test match (2 windows)*.
3. Walk one player across the line while watching from the other window. The corner line changes from
   `cell server 1` to `cell server 2`, and nothing else may be seen to change.
4. **For the second sentence:** `bots <n> 40` on the target machine sends forty bots to crowd one side. The line
   on the ground moves past the two players. Again, nothing else may be seen to change.

**The bot check in CI.**
- **Where it runs:** a job in `ci.yml`, on trial outside `judges` until the owner has written its floors, then
  under `judges` (the owner's answer). It runs the built cluster with two cell servers on GitHub's machine.
- **The bots:** some tens of them, walking across the border for about a minute. One cell server is frozen
  (`docker pause`) and replaced while they walk.
- **What it prints:**
  - the three counts, each of which must be zero;
  - the number of hand-overs, and the number of times a cell moved.

  It is red when a count is not zero or a number is under its floor. The floors are thresholds the owner puts in
  `thresholds/` by hand after reading the first runs.

Whether GitHub's machines carry it is not known (hand-over 7.1). If they do not, the check runs where the owner
starts it, and section 10 of the hand-over says so; the owner changes that document.

**The `bots` command.** `bots <n> <count>` fetches pull request `<n>`'s bot build like `play` does, and finds
the cluster the same way. It starts `<count>` bots and prints, when done:
- the hand-over times (measurement 4);
- for a killed cell server, the time until its players move again (measurement 6);
- the shadow delay through NATS and, if built, direct (measurement 7).

**The fencing number** (measurement 5): the bot check freezes a cell server and gives its cells to another. It
then releases the frozen one. The registry and the gateway must refuse everything it sends, and it must shut
itself down.

## Order of pull requests

Each is stacked on the one before. The owner plays from the first that has a sentence.

1. **Two cell servers and the hand-over.**
   - Contents: the service host with the world server's module (cells, a fixed assignment, the registry in
     memory), the gateway's switch-over, hand-over, shadows through NATS, the preset `across-the-border`, and the
     corner line.
   - The first sentence is playable here.
   - `ci.yml`: the cluster artifact gains the service host, and the smoke run starts both cell servers.
2. **The registry in PostgreSQL, and the fencing number.**
   - Contents: Npgsql; a cell server that is frozen and replaced is refused and shuts down.
   - `ci.yml`: the smoke run adds PostgreSQL.
3. **The cell manager: the border moves.**
   - Contents: load reports, cells moved at the edge, splitting down to 250 m and merging, the inertia band.
   - The second sentence is played from here, once the bots exist (pull request 5).
4. **The service skeleton.** Every other service of 16.2 as a module with its subjects and one call answered,
   and the test that holds the "strangers" rule. No CI change.
5. **The bot and the bot check.**
   - `ci.yml`: the bot check, on trial outside `judges`.
   - Then drill rows 23 (the fencing number unchecked; a player copied by hand-over) and 24, each fault a
     `drill/…` branch that is never merged.
   - Once the owner has written the floors: a small pull request that puts the bot check under `judges`.
6. **The `bots` command and measurements 4, 6 and 7.** The direct shadow path behind a switch, for measurement 7
   only. `ci.yml`: the bot built for Windows as an artifact, which `bots` fetches.
7. **The full form and the weekly run.**
   - Contents: the second compose file with three cell servers and every module as a program of its own; a
     scheduled workflow once a week, running the full form with bots and the standing faults.
   - `ci.yml`, or a new workflow file: the owner's yes.

## Calls the AI made (for the owner to check)

1. **A cell server that stops answering is replaced by the survivor.** From pull request 2, the world server
   gives a cell server's cells to the surviving one, with a new fencing number, when that server's load reports
   have been missing for a set time. Docker Compose's restart policy brings the stopped program back, empty, and
   it joins as a new server. The service host never touches Docker. The bot check freezes a server with
   `docker pause`, which is the check's own step and not a channel into the game.
2. **With no saving, the new owner takes up a player from the client's next message.** The client already sends
   its own state 10 to 20 times a second, so a player whose owner fell is playing again within a fraction of a
   second of the new owner taking the cell. That time is measurement 6.
3. **The three counts are read from PostgreSQL.** From pull request 2, each cell server writes, every second, the
   players it owns, with its fencing number. Shadows are not ownership and are not written.
   - *A player twice* means owned by two servers in the same registry version.
   - *A player nowhere* means a connected player owned by no server for more than a second.
   - *A write accepted from the replaced server* means a row with a fencing number older than the registry's.
4. **The `bots` command measures only what a client can see**, so no new channel into the cluster is built:
   - All bots of one run share one clock on the target machine.
   - **Measurement 4, hand-over:** the longest gap in the world states a bot receives while crossing the drawn
     border line.
   - **Measurement 6, from a fall to playable:** the time from a cell server's stop until its bots receive world
     states again.
   - **Measurement 7, shadows:** the time from one bot's move until another bot across the border sees it.
5. **The preset pins the starting assignment.** In `across-the-border` each server owns one side while the load is
   under the ceiling. The cell manager moves cells only over the ceiling. When the load falls under the floor, the
   cells drift back, slowly, by the inertia band. So the first sentence can still be played after pull request 3.
6. **The border's pull requests stack on #15** (`skeleton/renderer`), which carries the smoke run into `main`, not
   on #16, which ends on questions to the owner.
7. **The weekly run puts every judge to every `drill/…` branch** and prints *caught N of N* (hand-over 8). That
   includes the scene frames, the smoke run and the rows of the first milestone.

## Left to the builder

- Message layouts and NATS subject names.
- The load ceiling and floor for splitting, and the width of the inertia band. Each starts at a figure the builder
  states in the pull request, and the owner moves them after the bots' runs.
- How cells are keyed (a quadtree path or a grid index), as long as *who owns this point* is the only question
  asked.
- How the drawn border line and the corner line reach the client: from the partition through the gateway, and only
  when the preset asks for them (the client never sees the cluster's inside in a real game, 16.2).
- Whether NATS JetStream is needed.
- The bot check's time limits.
