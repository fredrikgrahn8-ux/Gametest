# Batches 3 to 5: load, the ground's numbers, the ground drawn — roadmap

Written 18 December 2026, for the owner to review once. After the owner's yes, the AI writes the detailed task plans
from this document and builds all three batches without asking again, overnight and on. Its own decisions and the
questions only the owner can answer are collected in the daily report, as in batches 1 and 2.

## Why these three, in this order

`docs/steps.md` gives the order after the carbine (A2):

| Batch | Step of `docs/steps.md` | What the owner gets | Measurement of 18.2 |
|---|---|---|---|
| 3 | **0.7** A cell server under load: 300 bots, ten turns a second | figures, started from the target machine | 1 |
| 4 | **A3** The ground's chain baked to a coarse map for the small world; height and passability in the rule library | a check on the pull request: the same heights on Windows and Linux | 2 |
| 5 | **A4** Terrain3D draws that ground at 1 m, 1.5 m and 2.3 m between its points | a walk from the ridge to the valley floor at each spacing | 9 |

- **Batch 3 needs no playing at all.** One command from the target machine, and a line to read off.
- **Batch 4 needs no playing either.** The owner reads a check and looks at one picture of the ground on the
  telephone.
- **Batch 5 is played**, at the computer, whenever the owner has time.

The three are **three separate stacks from `main`**, not stacked on batch 2. They touch other files, so none waits
for the carbine's merges. Batch 5 stands on batch 4.

**What this replaces.** "The carbine in the hand" was proposed earlier in the conversation. It is dropped:
- rule 4 of `docs/steps.md` keeps things as plain boxes in the game until their stage;
- the carbine is held first in stage F, combat.

The rules of batches 1 and 2 hold for every pull request:
- never a merge;
- at most 12 pushes;
- a broken link ends the chain;
- a locked path only with the yes asked below;
- live runs only on the AI's own isolated networks, never while the owner plays.

---

## Batch 3: a cell server under load (step 0.7, measurement 1)

Measurement 1 asks for three figures, with 300 bots against one cell server at ten turns a second:
- the time per turn;
- the garbage collector's longest pause;
- the bandwidth per client.

Risk 6 of the concept: ".NET in the simulation is unproven at this scale … the garbage collector's pauses are the
known danger. Measurement 1 decides."

### What is built

- **The cell server counts its own figures.** Over a window it counts:
  - the time each turn took (the median, the 99th percentile and the longest);
  - the longest pause of the garbage collector, read from .NET's own count of paused time;
  - the bytes it sent to and received from each client.

  The counting is a small class in the rule library with tests. The cell server only feeds it.
- **The figures reach the bots.**
  - Every 5 s the cell server sends one small message with its figures to every client on its cells. The message
    is reliable and has no effect on the game.
  - The bot keeps the last figures it received.
  - The client ignores the message for now.
  - It is a protocol change, so the protocol's version number goes up by one.
  - *The AI's call:* this keeps "started from the target machine and read off there" without a second connection
    to the development machine. The other way would be to read the figures over SSH from the server's log.
- **`bots.ps1` takes up to 300 bots.** Today the limit is 200. After the run it prints a new line beside
  measurements 4, 6 and 7:

  ```
  measurement 1: 300 bots on cell server 1, turn median 3.1 ms, p99 7.4 ms, longest 12.0 ms (a turn is 100 ms);
  longest GC pause 4.2 ms; per client down 11.3 kB/s (ceiling 30), up 1.6 kB/s (ceiling 4)
  ```

  The ceilings are the concept's (16.5). Bandwidth is counted on both sides:
  - the bot counts what it received and sent;
  - the server counts what it sent and received.

  Both are printed if they differ by more than 10 %.
- **300 bots in one place.** The bots of the bot check walk across the border. For this run all 300 are put
  on one cell server's cells (`--load`), so that one server carries them all.
- **The bot check in CI is unchanged.** The 300-bot run is the owner's measurement. It is not a judge, and no
  threshold is set (`thresholds/` stays empty). If the figures show a problem, fixing it is a new step.

### The pull requests

| # | Pull request | Locked path | Owner's work |
|---|---|---|---|
| 3.1 | **The figures counted** in the rule library, fed by the cell server, sent every 5 s; the bot keeps them | none | none |
| 3.2 | **300 bots and the line**: `--load`, `bots.ps1` up to 300, measurement 1 printed | none | `bots <PR> 300` from the target machine against the cluster on the development machine; paste the lines in a comment |

**The AI's own alarm** (not evidence): before 3.2 is handed over, the AI runs 300 bots against a cluster on its
own isolated network on the development machine. Its figures go in the pull request body, marked as the AI's.

**The owner's sentence**, drafted for `sentences/load.feature` (the owner puts it on `main` before playing 3.2):

```gherkin
Feature: A cell server under load

  Scenario: Three hundred bots on one cell server
    Given the cluster of the pull request on the development machine
    When I send three hundred bots at it from the target machine for ninety seconds
    Then I read the time per turn, the longest pause and the bandwidth per client, and none of the three is past its ceiling
```

---

## Batch 4: the ground's numbers (step A3, measurement 2)

**The small world** is about 4 by 4 km of the Fjord World (`docs/steps.md`): a corner of the megacity's starting
district, a valley, a ridge, and the border between two cell servers through the middle.

### What is built

- **The ground in the rule library.** Layers 0 and 1 of the chain in 14.2 are in this batch:
  - the planet's base numbers;
  - tectonics and macro-topography: a ridge, a valley and a fjord's arm, shaped by a few rules from the seed.
  - Hydrology, biomes and the rest come later.
- **The coarse map is baked once**, as in 16.6:
  - a grid of heights at 8 m over the 4 by 4 km, made from the seed when the world is made;
  - held in memory by the server and by the client.
- **The detail on top** is worked out from the seed at any point, to centimetres.
- **Height and passability at a point** are the rule library's answer:
  - `Ground.HeightCm(x, y)`, in whole centimetres from the map's corner;
  - `Ground.Passable(x, y)`, by slope: on foot up to 45°, as a first rule.
- **Noise comes from FastNoiseLite**, as the concept names it (17.2). It is MIT-licensed, a single C# file, with its
  own users. Under rule 3 it is taken whole, never rewritten, in a folder of its own with its licence file.
- **The danger is the one measurement 2 is for.** Floating-point mathematics can give different last digits on
  Windows and Linux, mainly in `Math.Sin`, `Math.Pow` and their kin.
  - The rule library avoids those functions in the height. Only additions and multiplications are used, which
    IEEE 754 makes the same everywhere, and the result is rounded to whole centimetres.
  - FastNoiseLite's own use of them is checked first. If it uses them in the chosen noise type, that noise type is
    not used.
- **The known answers.**
  - A file of 1,000 test points is kept in the repository: `tests/ground/known-heights.tsv`, not a locked path.
  - Each point has the height and passability that Linux works out.
  - A test compares the test points with the file on whichever machine it runs.
- **The check on the pull request** (measurement 2):
  - a new CI job, `ground-same`, runs that test on `windows-latest` and on `ubuntu-latest`;
  - it is red if any point differs by even 1 cm;
  - its line reads `ground: 1000 of 1000 points the same on Windows and Linux`.
- **A picture of the ground for the telephone.** The sheet drawer draws the small world from above as a grey
  height picture, shaded from the west, with the ridge, the valley and the border marked. CI's comment carries it
  like the carbine's sheets.

### The pull requests

| # | Pull request | Locked path | Owner's work |
|---|---|---|---|
| 4.1 | **FastNoiseLite brought in**, licence checked; the planet's base numbers and the coarse map in the rule library | none | none |
| 4.2 | **Height and passability at a point**, the known answers, the test | none | none |
| 4.3 | **The check on Windows and Linux**, and the picture on the telephone | `.github/workflows/ci.yml` (yes asked below) | read the check and the picture on #4.3 |

**The owner's sentence**, drafted for `sentences/ground-numbers.feature`:

```gherkin
Feature: The same ground everywhere

  Scenario: Windows and Linux agree
    Given the pull request with the small world's ground
    When I open its checks
    Then "ground-same" says a thousand of a thousand points are the same on Windows and Linux

  Scenario: The small world from above
    Given the comment on the pull request
    When I look at the picture of the ground
    Then I see a ridge, a valley and the border between the two cell servers running through it
```

---

## Batch 5: the ground drawn (step A4, measurement 9)

### What is built

- **Terrain3D is brought in.**
  - It is the terrain drawer the concept names (17.6). It is MIT-licensed, a GDExtension with its own users.
  - Its addon files go into `client/addons/terrain_3d/` with their licence.
  - The first task checks two things: which Terrain3D release supports Godot 4.7.1, and that CI's Windows export
    carries the addon.
  - **If no release supports Godot 4.7.1, batch 5 stops there** and the owner is told. Nothing is built around it.
- **The client feeds Terrain3D from the rule library's heights:**
  - at 1 m, 1.5 m or 2.3 m between its points;
  - over the whole 4 by 4 km;
  - with Terrain3D's own finer cells near the camera.
- **"Walk the ground" in the start menu:**
  - a new scene of its own, with no server;
  - the owner's character, a plain capsule as today, starts on the ridge;
  - a choice of spacing: 1 m, 1.5 m, 2.3 m;
  - the frames a second shown in a corner, with the lowest of the last 10 s beside it;
  - the character stands on the ground through Godot's physics, as 16.6 says the client does.
- **The test match is untouched.** Its scene frames, approved on 18 December 2026, stay valid: no new approve is
  needed for batch 5.
- **The server's check of a walker against the ground is step A5.** It is the next batch, not this one.

### The pull requests

| # | Pull request | Locked path | Owner's work |
|---|---|---|---|
| 5.1 | **Terrain3D brought in**, the version found, the Windows export checked | none | none |
| 5.2 | **The ground drawn** at the three spacings, the scene "Walk the ground" | none | play at the computer; say whether 2.3 m holds |

**The owner's sentence**, drafted for `sentences/ground-drawn.feature`:

```gherkin
Feature: The ground at three spacings

  Scenario: From the ridge to the valley floor
    Given "Walk the ground" in the start menu, the spacing 1 m
    When I walk from the ridge down to the valley floor, and again at 1.5 m and at 2.3 m
    Then the frames a second stay at 30 or more all the way, and I say whether the ground at 2.3 m looks like ground up close
```

**The answer at 2.3 m is the owner's.** It decides 150 by 150 km (17.6). If 2.3 m does not hold, the concept's next
choice is 100 by 100 km at 1.5 m (risk 10). That change is to the concept, and only the owner makes it.

---

## What the owner is asked now

1. **A yes to this roadmap,** so the AI builds batches 3, 4 and 5 without asking again.
2. **A yes to one locked-path change:** in `.github/workflows/ci.yml`, the job `ground-same` (Windows and Linux),
   placed among the jobs `judges` needs (pull request 4.3).
3. **A yes to two components under rule 3:**
   - FastNoiseLite (C#, MIT), for the ground's noise;
   - Terrain3D (GDExtension, MIT), for drawing the ground.

   Both are named in the concept (17.2, 17.6), and their licences are read again in their own files before they
   come in.
4. **Later, not tonight:** the three sentences files above on `main`, when the owner wants to play or read off.

## What is not in these batches

- Hydrology, biomes, weather, settlement: layers 2 to 6 of 14.2.
- The server's check of a walker against the ground (A5).
- The camera of A6 and the body of A7.
- The full 150 by 150 km: only the small world is made.
- A threshold or a judge for load: measurement 1 is read, not judged, in this step.
- The carbine in the game.
