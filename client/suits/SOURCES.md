# The suits

Everything in this folder is made by the scripts in `tools/suits` and has no source outside this repository. No picture, form or pattern in it was taken from anywhere.

| File | What it is | Made by |
|---|---|---|
| `<who>_<suit>.glb` | the suit's parts by slot, each with three levels of detail, on the person's skeleton with the suit's own bones | `make_suit.py`, from cloth hung by `hang_<suit>.py` |
| `<who>_<suit>_form.webp` | the form of folds, seams and stitches; how hollow it is; where latches, stripes and glass are | the same |
| `<who>_<suit>_made.webp` | tone (and what of the glass is lit), wear, where mud and where rain comes first | the same |
| `<who>_<suit>.json` | what the client has to know: the soles, how far out the back reaches, where the hat goes round the head | the same |
| `weaves.webp` | sixteen small patterns: weaves, leather, felt, metal, drops, mud | `make_weaves.py` |

They are cut on the two people of `client/people`, whose form is CC0 (see the SOURCES.md there), and carry their skeleton.

Blender 5.3.1, with nothing added to it.
