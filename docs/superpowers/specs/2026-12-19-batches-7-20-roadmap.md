# Batches 7 to 20: the sheets judge, the body on real ground, signature, and the ledger — roadmap

Written 19 December 2026, for the owner to review once. Approved by the owner on 19 December 2026, with the two
clarifications of batches 8 and 10 and points 1 to 4 below. After the owner's yes, the AI writes each batch's detailed
task plan just before building it, and builds the batches in order without asking again, overnight and on.

Its own decisions and the questions only the owner can answer are collected in a report each morning, as before.

## Where we are

On 19 December 2026 these steps of `docs/steps.md` are on `main`:

| Step | Done by |
|---|---|
| 0.1–0.8 | the skeleton, the border and batch 3 (load, measurement 1) |
| A1 | the pilot, batch 1 |
| A2 | the carbine, batch 2: form J (c5), approved on 19 December 2026 |
| A3 | the ground's numbers, batch 4 (measurement 2) |
| A4 | Terrain3D, batch 5; 2.3 m holds, so 150 × 150 km stands (measurement 9) |
| A9 | the filter by distance, batch 6 |
| A10 | three rates, with the owner's adaptive delay for far others, batch 6 |

Left in stage A: A5, A6, A7 and A8. Then come stage B (signature, 9 steps) and stage C (things and the ledger,
9 steps).

## The batches

| Batch | Step | What the owner gets | Pull requests |
|---|---|---|---|
| 7 | (tools) | the carbine's sheets judge every pull request; drills 18, 19, 20 and 22 | 2 |
| 8 | A5 | the test match on the small world's ground; the server checks speed and slope | 3 |
| 9 | A6 | the third-person camera, on keyboard and mouse and on a gamepad | 2 |
| 10 | A7 | a person who walks and runs, not a capsule | 2 |
| 11 | A8 | a world clock, a day of four hours, dusk in both windows at once | 2 |
| 12 | B1, B2 | the four channels of a person on foot; the test buoy stands in the valley | 2 |
| 13 | B3 | the buoy loses me behind the ridge | 1 |
| 14 | B4, B5 | "the buoy does not see you" on the screen; the channels one key away | 2 |
| 15 | B6 | a creeping player far off is not sent to my client at all | 2 |
| 16 | B7 | fog, rain and a clear night change every signature | 2 |
| 17 | B8 | traces that fade with time and rain | 2 |
| 18 | B9 | a strong signature beyond the ridge as a coarse marker | 1 |
| 19 | C1 | the ledger: double entry, sources and sinks, the weekly sum | 2 |
| 20 | C2, C3 | a crate as a recipe with frozen measures; the backpack; handing over is booked | 3 |

In all, 14 batches and about 28 pull requests.

**How fast.** Last night held three batches and eight pull requests, with their fixes. So 14 batches are about
four nights, not one. The AI builds in order and does not stop between batches. Whatever is open in the morning
is listed in the report with where it stands.

**One chain, in order.** Batches 8 to 20 build on each other and touch the same files: the match, the cell
server and the outbox. They are therefore one stacked chain from `main`. Batch 7 is a stack of its own from
`main`, because it touches only CI and the drills. The owner merges each chain in order, as before.

**The rules of the earlier batches hold for every pull request:**
- never a merge;
- at most 12 pushes;
- a broken link ends the chain;
- a locked path is touched only with the yes asked for below;
- live runs only on the AI's own isolated networks, never while the owner plays;
- every pull request has its sentences, or "Nothing to play:", and the reply form.

---

## Batch 7: the sheets judge (tools)

This was agreed on 18 December 2026 and stopped on 19 December 2026. Claude Code's auto mode refused the edit to
`ci.yml` because it makes the checks stricter. **The owner's yes is asked again below, by name.**

- **7.1, `ci.yml`:**
  - `sheets` and `sheets-compare` go into the jobs `judges` needs.
  - The measures are red when a run differs from run 1 or from `measures/carbine.tsv`.
  - The sheets are red when they differ from the approved sheet by more than `thresholds/frames.json` allows.
  - The header comment says so.
- **7.2, the weekly run and the drills:**
  - `weekly.yml` gets Godot and the sheet drawing, so that it can run the drill branches.
  - `tools/standing-fault.sh` gets their lines.
  - Four new drill branches:
    - `drill/18-longer-form`: the barrel 20 % longer; both sheets red;
    - `drill/19-material`: the material changed; the lit sheet red, the silhouette green;
    - `drill/20-measure-moved`: an attachment point moved 1 mm; the measures red;
    - `drill/22-five-times`: the same commit drawn five times; green five times.
  - The weekly line then says *caught N of N* with them included.

**The owner reads:** "Nothing to play". The weekly line on the pull request shows the four drills caught.

## Batch 8: the match on real ground; the server checks the walker (A5)

Today the test match is played on a flat floor. A5 needs the ground of batches 4 and 5 under the players.

- **8.1, the test match on the small world:**
  - The client draws the small world with Terrain3D at 2.3 m, the spacing the owner chose.
  - The capsule stands on it.
  - The preset `two-close` places the two players in the valley.
  - Everything else stays as it is.
- **8.2, the server checks each step, with no physics engine** (concept 16.6). The client moves with Godot's
  physics and shows its own character at once. The server checks each step, from the last good state to the new
  one, deterministically against `Ground` (the same code and integers as batch 4):
  - **top speed:** the distance over the time, walking and running, with a small margin; the speeds are constants
    in the rule library;
  - **the line between start and end:** sampled about every metre; at each point `Passable` must hold, so no slope
    above 45° and nothing under water;
  - **height:** within a few centimetres of the ground.

  That is a handful of look-ups per step, with no mesh and no physics: cheap at 300 players and ten steps a second.
  - **Prepared for simple volumes:** the check takes a list of obstacles (boxes and capsules), empty for now. Things
    from C2 and structures from stage M join it without the check being rewritten.
  - **A step that breaks a rule is corrected back:** the server sends the player its last good state, reliably,
    and the client glides back to it. Repeated breaches are logged with the player's id.
- **8.3, a cheat to prove it:**
  - `--cheat-speed` and `--cheat-climb` are client flags for tests only. They make the client claim a step it may
    not take.
  - The bot check gets one cheating bot, and the server must put it back every time.
  - No CI rule changes.

**The scene frames change** in 8.1, because the floor becomes ground. frames-compare is red until the owner
approves the new frames with *approve*, as on 19 December 2026. The pull request says exactly which run to
approve.

**The owner plays:**
1. I cannot run up the cliff west of the ridge.
2. With `play <pull request> -Cheat` (a new switch of `play.ps1`) the second window jumps back each time it claims too much.

## Batch 9: the camera (A6)

- **9.1, the camera in third person** (concept 2.5):
  - behind the character, with free rotation and zoom;
  - it does not go through the ground;
  - its settings are constants in the client.
- **9.2, keyboard and mouse and a gamepad on equal terms.**
  - Godot's own input map carries both.
  - Every action of the match has a key and a button, and a test checks that.
  - The start menu can be used with the gamepad.

**The owner plays:** I walk and look around with both, and neither lacks a control. This needs a gamepad on the
target machine. If there is none, the pull request says so and the sentence waits.

## Batch 10: a person, not a capsule (A7)

The concept names the components (17.3): **one skeleton and a limited number of movements for all humans, with
Quaternius as the base.** The base body of MPFB2 belongs to character creation, which comes later.

- **Components, taken ready-made** (rule 3; the owner's yes asked below):
  - Quaternius *Universal Animation Library*, CC0;
  - Quaternius *Universal Base Characters*, CC0. It is made for the same rig, and its plain body stands in until
    the characters' trial (rule 4).
- **The body is a placeholder, marked as such:**
  - it lives in `client/placeholder/quaternius-body/`, with a README saying that MPFB2's base body replaces it;
  - the code calls it `PlaceholderBody`;
  - the pull request says the same.
- **The movements are bound to Godot's humanoid profile, not to Quaternius's bone names.**
  - On import, a `BoneMap` maps the rig to `SkeletonProfileHumanoid`.
  - When MPFB2's body comes, it gets its own `BoneMap` to the same profile, and the same movements play on it.
    Retargeting against the rest pose takes the different proportions.
- **10.1, the body and three movements:**
  - standing, walking and running, blended by the speed each player is shown at;
  - another player's movement follows the interpolated state of batch 6.
- **10.2, the feet on the ground:** the feet are placed by Godot's IK on the ground of batch 8, so no one floats
  on the slope.
- **10.3, tests of the binding:**
  - the animation library uses only the profile's bone names;
  - the walk cycle is played on a second body with other proportions, for example the same body with longer legs,
    and the feet do not slide.

**The scene frames change again**, and the owner approves them again.

**The owner plays:** another player is a person who walks, not a capsule that slides.

**If the download needs a login** that the AI cannot do, the batch stops there. The report says which file the
owner should fetch, and the chain goes on with batch 11.

## Batch 11: the world clock (A8)

- **11.1, the world clock:**
  - The world module of the service host keeps the cluster's clock.
  - A day is four hours (concept 4.4).
  - Every cell server and client gets the time with the turn number, so dusk falls at the same moment everywhere.
- **11.2, the light follows the clock:** the sun's angle and colour, and the night's darkness. The look is the
  AI's, plain, and judged by the owner.
- **The scene frames** are drawn at a fixed time of day given by the preset, so they do not change with the clock.

**The owner plays:** dusk falls at the same moment in both windows.

## Batch 12: the four channels, and the buoy (B1, B2)

The pilot of batch 1 gives a walker's sound as one number. Stage B makes it whole.

- **12.1, the channels of a person on foot:**
  - heat, sound, vibration and light, in the rule library;
  - from speed (creep, walk, run), carried load (zero until batch 20) and the ground under the feet (from the
    coarse map).

  Each is an integer strength with a fall-off with distance. The figures are the AI's first guess. They are written
  in one table and labelled as such in the report.
- **12.2, the test buoy as a thing in the world:**
  - It stands on the valley floor.
  - It has senses (sound and vibration) and a range for each.
  - The server decides whether it notices each player, every few turns.
  - The client shows the buoy as a plain post (rule 4).

**The owner plays:** I find the distance at which the buoy stops hearing me, and it is farther when I run.

## Batch 13: line of sight (B3)

- **The line from a sense to a mover** is tested against the coarse height map, in the rule library. Sound and
  vibration go around the ridge, weakened.
- **A sense remembers what it noticed** for a couple of seconds, so nothing blinks at the crest.

**The owner plays:** behind the ridge the buoy loses me, and I do not blink at the crest.

## Batch 14: the assessment and the channels (B4, B5)

- **14.1, one line on the screen:** who notices you, for example "the buoy does not see you". It works on
  keyboard and mouse and on a gamepad.
- **14.2, the channels, one key away:** what each channel gives and which one gave you away.

**The owner plays:** I read "the buoy does not see you" without opening anything. I open the channels and see
which channel gave me away.

## Batch 15: the filter by signature (B6)

- **The outbox of batch 6** sends a mover to a client only when one of the client's senses reaches the mover's
  signature.
- **Range** (1 km) stays the outer limit.
- **The bandwidth line** of measurement 1 is read again, and the pull request shows it.

**The owner plays:** a creeping player at 200 m is not in my client at all; when they run, they are.

## Batch 16: time of day and weather (B7)

- **The weather:** clear, fog and rain, turning about once an hour (concept 4.4). It is kept by the world module,
  like the clock.
- **Every channel is changed** by time of day and weather, through one table in the rule library.
- **The client shows the weather** plainly: fog and rain.
- **The scene frames** are drawn at fixed weather.

**The owner plays:** the same walk past the buoy succeeds in fog and fails on a clear night.

## Batch 17: traces (B8)

- **A strong signature leaves a trace** on the ground: a footstep of heat and pressure, with a time.
- **It fades** with time and rain. The server keeps them in a coarse grid with a ceiling per cell.
- **Anyone reads fresh traces;** the client shows them near the player.

**The owner plays:** I follow a friend's track across the valley ten minutes after they ran it, and rain takes it.

## Batch 18: the coarse marker (B9)

- **A signature strong enough to reach a client's senses beyond the range of batch 6** is sent as a coarse marker:
  a direction and a rough distance, at a low rate.
- **The client shows a plain marker,** not the mover.

**The owner plays:** I see that something is working beyond the ridge before I can see what.

## Batch 19: the ledger (C1)

- **The ledger is a service,** with PostgreSQL as since the border:
  - every change is two rows in one transaction;
  - a key refuses a double delivery;
  - every source and every sink has a name.
- **The weekly run gets a line:** the sum of all that exists equals the sources minus the sinks.
- **Bots book changes** while cell servers are frozen and replaced. The sum must hold.

**The owner reads:** the weekly line, and the line on the pull request.

## Batch 20: a thing, and the backpack (C2, C3)

- **20.1, a thing is a recipe with frozen measures:** size, weight and footprint. The first thing is a crate, a
  plain box (rule 4), with no trial.
- **20.2, the backpack:**
  - It has weight and volume.
  - Pick up, put down and hand over are each one booked change of owner in the ledger.
- **20.3, a thing is never in two backpacks or in none,** across hand-overs between cell servers. A bot run checks
  it.

**The owner plays:** I give a crate to a friend and it is in one backpack, never two and never none.

The roadmap stops here. The next plan starts at C4, carried weight in the signature.

---

## What the owner is asked, once, with this roadmap

1. **`ci.yml`, batch 7:** `sheets` and `sheets-compare` among the jobs `judges` needs, red on a difference as
   above, and the header comment changed. Also `weekly.yml` and the four drill branches, as agreed on 18 December
   2026.
2. **Components, batch 10:** Quaternius *Universal Animation Library* and *Universal Base Characters*, both CC0.
3. **The scene frames:** batches 8 and 10 change the test match's look, so each asks for one *approve*. Batch 11
   pins the time and batch 16 pins the weather in the presets, so they change nothing.
4. **The AI's first figures:** channels, ranges, top speeds and the weather table go in as the AI's guess in
   one table each. They are labelled, and the owner changes them by playing.
5. **`docs/game-concept.md`:** no change from the AI. Batch 8 plays at 2.3 m, as measurement 9 decided.

## What this roadmap does not do

- **It does not start stage D.** D needs the table of the tools' abilities (concept 3.8), which only the owner
  writes.
- **It does not draw a look beyond plain boxes:** the buoy, the crate, the marker and the body of batch 10 are
  plain, until each kind's trial.
- **It sets no thresholds.** `thresholds/` stays the owner's.
- **It touches no locked path** other than those named in point 1.
