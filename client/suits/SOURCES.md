# The suits

Everything in this folder is made by the scripts in `tools/suits` and has no source outside this repository. No picture, form or pattern in it was taken from anywhere.

| File | What it is | Made by |
|---|---|---|
| `<who>_<suit>.glb` | the suit's parts by slot, each with three levels of detail, on the person's skeleton with the suit's own bones, and the cloth's shapes at bent elbows, knees and hips | `make_suit.py`, from cloth hung by `hang_coat.py` |
| `<who>_<suit>_form.webp` | the form of folds, seams and stitches; how hollow it is; where something of another colour is: mirror cloth, wire, stripes, glass, the signal colour | the same |
| `<who>_<suit>_made.webp` | tone (and what of the glass is lit), wear, where mud and where rain comes first | the same |
| `<who>_<suit>.json` | what the client has to know: the soles, how far out the back reaches, where the hat goes round the head, how bent a joint is when its shape comes, where the lamp is and which way it shines, the colours of its stuffs (`dyes.py`) | the same |
| `weaves.webp` | sixteen small patterns: membrane, mirror cloth, weaves, mould, sheet, drops, mud | `make_weaves.py` |

`coat` is the long coat with the half cape; `hunter` is the waxed coat with leather, a cap and goggles, over the same hung cloth.

`light`, `medium` and `heavy` are the three combat suits, put together from one kit of parts (`armour.py`, `heads.py`, `plates.py`, `armour_paint.py`) over trousers of the hunter's hung cloth; `docs/superpowers/specs/2026-12-25-combat-suits-design.md` says what each has and why.
They are placeholders: their cloth is to be made anew. Nobody wears them but in a match whose preset says so (`"clothes"` in `cluster/presets`).

`woman_counter` is no suit but one garment, the front that the outpost's seller wears; `tools/suits/suit_counter.py` says what it is and why it looks so. It hangs no cloth, and has only one slot.

They are cut on the two people of `client/people`, whose form is CC0 (see the SOURCES.md there), and carry their skeleton.

Blender 5.3.1, with nothing added to it.
