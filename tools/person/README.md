# The person's tools

They make a person out of MPFB's free base body, without a window, and write what the game's client can read. They come
from the trial of 23 December 2026 (task 0 of `docs/superpowers/plans/2026-12-23-the-person.md`). Nothing in the game
uses them yet, and nothing that they make is in the repository.

MPFB's code is GPL and is a tool only. The body, the sliders, the skins, eyes, brows, lashes and hair that these scripts
use are CC0 by their makers' own words: https://static.makehumancommunity.org/about/license.html. **Only the pack
`makehuman_system_assets` is used.** Other packs come from many hands, and about half of them are CC-BY.

| Script | What it does |
|---|---|
| `range_zip.py` | Takes only the wanted files out of a large zip on a server, and prints the hash of each |
| `body_bones.py` | Writes where today's body has its joints |
| `make_person.py` | A person from `people.json`: form, skeleton with today's names and rest pose, undersuit. `reduce`: about 9,600 triangles instead of 30,000 |
| `skin.py` | The skin's colour and form for head and hands, a little older than its source, with nothing kept of the rest of the body |
| `fit.py` | What the weapon holds need of a body: palm, fingers' thickness, eye, cheek, chest |
| `cloth.py` | Hangs a sleeve and a trouser leg on the person, bends the limbs, and keeps the folds as pictures and as a shape key |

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
  https://files.makehumancommunity.org/asset_packs/makehuman_system_assets/makehuman_system_assets_cc0.zip <folder> \
  'packs/*' 'eyes/*' 'eyebrows/*' 'eyelashes/*' 'hair/*' 'skins/middleage_caucasian_*' 'skins/old_caucasian_*'

b() { blender -b --offline-mode --factory-startup --python-exit-code 7 -P "tools/person/$1" -- "${@:2}"; }
b body_bones.py client/placeholder/quaternius-body/body.gltf bones.json
b make_person.py "$PWD/tools/person/people.json" bones.json man out reduce
b skin.py "$PWD/tools/person/people.json" man out/man-reduced.blend <folder>/skins out
b fit.py out/man-reduced.blend out/man-reduced.fit.json
b cloth.py out/man-reduced.blend out 60
```

In Godot the `.glb` gets today's `BoneMap` (`client/placeholder/quaternius-body/body.gltf.import`), with `head` for `Head`
and `eye_l` and `eye_r` for the eyes.

## What the skeleton must have

- **The rest pose of the nodes is today's body's,** joint by joint, also where that is not straight: the shin leans 6
  degrees. With straight shins the feet slid 5 cm; as today's, under 1 cm at a walk and a jog.
- **The bind pose is MPFB's own,** with the arms half down, so that the form is not bent twice.
- **The root is in the origin.** The movements reckon the hips' height from there.
- **The finger's joints are in the middle of the finger.** MPFB's lie near its back, and a closed hand then sinks into
  what it holds.
