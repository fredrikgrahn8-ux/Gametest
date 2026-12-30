# The sounds: where each comes from

All recordings are **CC0 1.0** (free for all use, no credit needed), fetched on 23 December 2026 without an account. The licence was
read before each was used; where it was read is in the table. The rest is made by arithmetic. `tools/sound/make.py` makes every
file from these recordings and writes the measured levels in `levels.tsv`; `tools/sound/inputs.sha256` names each recording that was
used, with its checksum. The recordings themselves are not in the repository.

## The sources

| Mark | What | Author | Address | Licence, and where it was read |
|---|---|---|---|---|
| K1 | Impact Sounds 1.0 | Kenney (www.kenney.nl) | copy at github.com/lavenderdotpet/CC0-Public-Domain-Sounds, `kenney_impactsounds`, commit f2b6264 | CC0: the author's `License.txt` in the pack |
| K2 | RPG Audio | Kenney Vleugels (Kenney.nl) | the same copy, `kenney_rpgaudio` | CC0: the author's `License.txt` in the pack |
| B1 | Smol Mechanisms (May 2021) | Ben Burnes (Abstraction) | the same copy, `bb - Smol Mechanisms (May 2021)` | CC0: the author's `_README.txt` in the pack |
| B2 | Toolbox Rummaging (Sept 2021) | Ben Burnes (Abstraction) | the same copy, `bb - Toolbox Rummaging (Sept 2021)` | CC0: the author's `_README.txt` in the pack |
| B3 | Fans and Drones (Jul 2021) | Ben Burnes (Abstraction) | the same copy, `bb - Fans and Drones (Jul 2021)` | CC0: the author's `_README.txt` in the pack |
| F | The Free Firearm Sound Library | Ben Jaszczak, Brian Nelson, Kevin Heras, Matthew Nanney | copy at github.com/petroulacl/fps-asset-kit, `sfx/firearm_sfx`, commit a19b745 | CC0: the authors' words on opengameart.org/content/the-free-firearm-sound-library ("Our team holds CC0 NO RIGHTS RESERVED for this library") |
| W | Howling wind.ogg | Tvabutzku1234 | commons.wikimedia.org/wiki/File:Howling_wind.ogg | CC0: the file's page, "own work" |
| R | RAIN07072014BCN (a field recording of rain in Barcelona) | _blank (null66913.net) | archive.org/details/rain-bcn-07-07-2014 | CC0: the item's own licence field |
| A | Arithmetic | the AI, `tools/sound/make.py` | | none needed |

**Copies, said openly.** The sites of Kenney and OpenGameArt ask machines like this one to stay away (`robots.txt`), and so
nothing was downloaded there; K1, K2, B1 to B3 and F come from public copies, which CC0 allows. Kenney's licence text lies in each pack. The
firearm library's was read on its OpenGameArt page, before that site's wish was known.

**Looked at and left:** Freesound (asks machines to stay away), BigSoundBank (its licence is "CC0-like", and its file folder is closed to
machines), Meta's Oculus Audio Pack (CC BY 4.0, not CC0), Signature Sounds and itch.io (a purchase form or an account), and copies of
Freesound recordings on archive.org, whose licence could not be read at the source.

## Each sound

**Sure** means that a real recording of the thing itself is the main part. **Likely** means a recording of something near, or
arithmetic that has the right build on the picture. **Guess** means that only an ear can tell. The marks are from
before anybody had listened. The owner did on 26 December 2026: the sounds come at the right times, and stand in for better ones.

| Sound | From | What was done | How sure |
|---|---|---|---|
| `wind-low` | A | noise in 70 to 500 Hz that swells with the gusts, stereo, 24 s, goes round | likely |
| `wind-high` | A | the same with a narrow edge that wanders between 420 and 1100 Hz | guess |
| `wind-hood` | A | noise under 170 Hz that flutters | guess |
| `wind-walls` | W | 20 s of it, 180 to 1800 Hz, its end laid over its start | sure |
| `rain-ground` | R, A | 20 s over 450 Hz, with small drops laid in | sure |
| `rain-stone` | A | 420 small clicks a second, 2 to 9 kHz | likely |
| `rain-metal` | A | 75 drops a second, each on a short plate tone of its own | guess |
| `rain-hood` | A | 150 soft thuds and ticks a second, close by | likely |
| `night-air` | A | very low noise, 90 to 420 Hz, with a breath of 3 kHz | guess |
| `fog-drip` (3) | A | one falling drop, 940 to 1480 Hz, rising | guess |
| `step-grass` (5) | K1 | `footstep_grass`, cut, over a soft thud | sure |
| `step-gravel` (5) | A, K1 | 38 grains in 0.15 s, over the heel of `footstep_concrete` | likely |
| `step-rock` (5) | K1, A | `footstep_concrete`, with six grains of grit | sure |
| `step-mud` (5) | A, K1 | a squelch that rises, small pops, a soft thud | guess |
| `step-metal` (5) | K1 | `footstep_concrete` over `impactPlate_light`, slower | likely |
| `step-water` (5) | A | a splash that falls, and bubbles | guess |
| `gear` (4) | K2 | `cloth1` to `cloth4`, cut | sure |
| `gear-heavy` (4) | K2 | `clothBelt`, `clothBelt2`, `beltHandle1`, `beltHandle2` | sure |
| `breath-easy` (3), `breath-hard` (3) | A | noise through a mouth's hollows: in, a pause, out | guess |
| `torch-light` | B2, A | the click of a torch, then a rush | likely |
| `torch-burn` | A | hiss of 0.9 to 9 kHz over a fluttering low roar, with crackle | likely |
| `torch-bind` | K2, K1, A | `creak2` at 0.42 of its speed, sparks, a plate | guess |
| `torch-out` | A, B2 | a short puff and the click | likely |
| `breach-tool` | A, B1 | four strokes of a small motor with the teeth of `Ratchet Muted 4` | guess |
| `lock-tick` | B1, A | `Click Button 1`, with a thin ring | sure |
| `lock-answer` | B1, B2 | a click, a spring (`Spring Loaded Blade 5`), `Good Thunk` | likely |
| `alarm` | A | a two-note horn that rises, twice in 4 s | guess |
| `bolt` (3) | B1 | `Ratchet Muted 1` and `2`, `Ratchet Harsh 1` | sure |
| `bolt-drop` (2) | K1 | `impactMetal_light`, bouncing five times | likely |
| `hatch` | B2, K2, K1 | `Metal Hinge 1`, `creak1` slower, `Big Thump`, a heavy plate | likely |
| `yoke` | K2, K1, B1 | `creak3` slower, a heavy plate, `Pipe Wrench 5` | guess |
| `tank-loose` | K1, B1, B2, A | a heavy plate slower, `Pipe Wrench 7`, `Big Thump`, steam | guess |
| `lift-strain` | K2, A | slow creaks over a winch's hum | guess |
| `set-down` | B2, K1, A | `Big Thump`, a heavy plate, a rattle, gravel | likely |
| `repair` | B1, B2 | `Pipe Wrench 3`, `Ratchet Muted 5`, `Metal Hinge 2`, with rests | sure |
| `tool-up` | K2 | `beltHandle2`, `metalClick` | likely |
| `tool-down` | K1 | `impactPlate_light`, `impactSoft_medium` | likely |
| `crate-up` | K2, A | `creak3`, `cloth1`, a little grit | likely |
| `crate-down` | K1, A | `impactSoft_heavy`, `impactPlate_medium` slower, grit | likely |
| `lamp` | B2 | `Flashlight Clicky 1` | sure |
| `buoy-call` | A | two soft tones, 740 and 988 Hz | guess |
| `work-far` | A | a thump each 0.8 s over a low motor | guess |
| `carbine-near` (2) | F | `D_32P` (AR-15, near), the first 0.55 s of each shot | sure |
| `carbine-far` (2) | F | `D_24P` (AR-15, at a distance), 1.9 s | sure |
| `rifle-near` (2) | F | `W_29P` (Tikka T3, near), 0.55 s | sure |
| `rifle-far` (2) | F | `W_24P` (Tikka T3, at a distance), 1.9 s | sure |
| `tail-open` | F | what comes after the shot in `D_24P`, duller | sure |
| `tail-valley` | F, A | the same shot come back six times, over a rumble | likely |
| `action` (2) | B1 | `Spring Loaded Blade 3` and `1` | likely |
| `action-bolt` (1) | B1 | four clacks of `Jagged Scissors 1`: up, back, forward, down | guess |
| `casing` (2) | K1 | `impactMetal_light` faster, bouncing | likely |
| `suit-hit` (3) | K1 | `impactPunch_heavy` with a plate | likely |
| `ui-tick`, `ui-yes` | B1 | `Click Button 3`, once and twice | sure |
| `ui-no` | A | two dull taps | likely |
| `ui-notice` | A, B1 | a short soft tone with a click | likely |
| `outpost-hum` | B3 | `Outdoor AC Unit`, 20 s, duller, its end laid over its start | sure |
| `generator` | A, B3 | 24 low knocks a second, with `Dehumidifier` for its fan | likely |
| `flag-line` | A | a line that strikes its pole, and cloth | guess |
| `aim-tone` | A | a soft tone of 330 Hz with three overtones, 2 s; the game plays it faster and faster | guess |

There is no dog: no free recording of one could be had, and one made by arithmetic would be worse than none.
