# The person's tools

They make the bench's two people out of MPFB's free base body, without a window, and write what the game's client reads. What they made is in `client/people/`, with its sources. MPFB is a tool and is never in the game.

MPFB's code is GPL. The body, the sliders, the skins and the eyes that these scripts use are CC0 by their makers' own words: https://static.makehumancommunity.org/about/license.html. **Only the pack
`makehuman_system_assets` is used.** Other packs come from many hands, and about half of them are CC-BY.

| Script | What it does |
|---|---|
| `range_zip.py` | Takes only the wanted files out of a large zip on a server, and prints the hash of each |
| `body_bones.py` | Writes where today's body has its joints |
| `make_person.py` | A person from `people.json`: form, skeleton with today's names, rest pose, hips and feet, bones for eyes and lids, undersuit, three levels of detail |
| `hair.py` | The hair's form, and the map of the head that its form, its picture and the roots on the skin share. Used by the one before and the one after |
| `skin.py`, with `paint.py` | The pictures: skin with all that weather and years have done to it, hair strand by strand, the eye |
| `packing.json` | Where head and hands lie in their picture |
| `fit.py` | What the weapon holds need of a body: palm, fingers, eye, cheek, chest. Writes `client/people/<who>.json` |
| `cloth.py` | From the trial: hangs a sleeve and a trouser leg on the person, bends the limbs, and keeps the folds as pictures and as a shape key. The next task's |

**The face is only sliders.** `people.json` has them, with colours, lines, spots, brows and hair as numbers; no picture of anybody is read. Do not aim it at anybody.

## From nothing to a person

Blender 5.3 with an add-on folder of its own, so that nobody's own settings are touched:

```sh
export BLENDER_USER_RESOURCES=<a folder>
# MPFB 2.0.18: https://github.com/makehumancommunity/mpfb2, tag v2.0.18, 44 MB,
# sha256 2909fdf3de140d7ba13b024f3316e8c9862b312d80b39469dfeaba25af30d1c8; its src/mpfb goes to
#   $BLENDER_USER_RESOURCES/extensions/user_default/mpfb
# and the system assets, unpacked, to
#   $BLENDER_USER_RESOURCES/extensions/.user/user_default/mpfb/data
python3 -I tools/person/range_zip.py get \
  https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip <assets> \
  'packs/*' 'eyes/*' 'eyebrows/*' 'skins/middleage_caucasian_*' 'skins/old_caucasian_*'

b() { blender -b --offline-mode --factory-startup --python-exit-code 7 -P "tools/person/$1" -- "${@:2}"; }
people="$PWD/tools/person/people.json"; today="$PWD/client/placeholder/quaternius-body/body.gltf"
b body_bones.py "$today" bones.json
b make_person.py "$people" bones.json man out                                   # 40 s: out/man.glb, .blend, .json
b skin.py "$people" man out <assets> out                                        # 80 s: out/man_*.webp
b fit.py "$people" man out "$today" client/people/man.json                      # 5 s
cp out/man.glb out/man_*.webp client/people/
```

They read and write only in this repository, in `~/.cache/gametest-work` and in the machine's temporary folder (`tools/tool_paths.py`); so that is where `<assets>` and `out` lie.

The same numbers give the same person. In Godot the `.glb` has today's `BoneMap`, with `head` for `Head`, `eye_l` and `eye_r` for the eyes, and without levels of detail of the engine's own; the pictures are
for 3D, with smaller sizes of themselves, and a form is not marked as a normal map, for it has two parts more.

`--body-check=man` prints how far the feet slide; `--bench=hands --hands-check --hands-figure=man` prints how every weapon is held.

## What the skeleton must have

- **The rest pose of the nodes is today's body's,** joint by joint, also where that is not straight: the shin leans 6 degrees. With straight shins the feet slid 5 cm; as today's, under 1 cm at a walk and a jog.
- **The hips' bone turns where today's does,** between the hips' joints. MPFB's is 4 cm higher.
- **The ball of the foot is as far from the ankle as today's,** for the legs' length. The sprint's feet are told to have landed by its height: with MPFB's own, 1 cm nearer, the man's foot was counted as standing while it still came down, and slid 5 cm.
- **The bind pose is MPFB's own,** with the arms half down, so that the form is not bent twice.
- **The root is in the origin.** The movements reckon the hips' height from there.
- **The finger's joints are in the middle of the finger.** MPFB's lie near its back, and a closed hand then sinks into what it holds.
- **The face has three ways beside its own** (`SAYS` in `make_person.py`), as sliders of the nearest form: `strains`, `braces` against cold and rain, and `aims`. `client/PersonFace.cs` asks for them by name.
- **The lids' bones turn about the eye's middle.** How much each point takes of the turn is read off MPFB's own slider for a shut eye. The eye's ball is as large as fills the lids; MPFB's own is larger and lies behind them.
