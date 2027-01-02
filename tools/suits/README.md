# How a suit is made

1. The two people's `.blend` files, from `tools/person` (`make_person.py`).
2. The pose that the cloth is hung in, in `poses/<who>-hunter-AtRest.pose`: a name, twelve numbers for the bone's rest and twelve for its pose, a line for each bone, as Godot has them. They were written out of the client once, from
   `Skeleton3D.GetBoneGlobalRest` and `GetBoneGlobalPose` in `client/WeaponHands.cs` after the hands had been laid on the longest weapon, and lie here so that a suit can be made again without that.
3. `hang_coat.py` hangs the loose cloth on the person: whole garments, simulated from the bound form into the pose, and kept as they come to rest. Some minutes for each piece.
   The coat is hung once more in `hunter-Aiming` and the trousers with bent `knees`; from those come the shapes that the cloth has at a bent joint.
4. `make_suit.py` brings the cloth back to the bound form, lays everything else on it (`suit_coat.py`), makes the coarse forms, bakes the folds, paints the seams and the wear (`coat_paint.py`, `surface.py`), and writes the `.glb`,
   the two pictures and the measures. With a folder and a list of views after the size it only draws the forms in plain colours, in some minutes, to see faults of form before anything is baked.
   In those drawings the skirt and the bag hang at rest from the hips, whatever the legs do: how they follow the legs is reckoned by the client (`SkirtCloth`), and is seen only there.
5. `make_weaves.py` makes the small patterns that all suits share.

The commands, for the man's coat; the woman's are the same with her name, and with his `body.import`, which holds the bones' names for both:

```sh
B="blender -b --offline-mode --factory-startup --python-exit-code 7 -P"
$B tools/suits/hang_coat.py -- man.blend tools/suits/poses client/people/man.glb.import hung trousers,coat,skirt,cape
$B tools/suits/hang_coat.py -- man.blend tools/suits/poses client/people/man.glb.import hung coat hunter-Aiming
$B tools/suits/hang_coat.py -- man.blend tools/suits/poses client/people/man.glb.import hung trousers knees
$B tools/suits/make_suit.py -- man.blend tools/suits/poses client/people/man.glb.import hung made coat 4096
```

They read and write only in this repository, in `~/.cache/gametest-work` and in the machine's temporary folder (`tools/tool_paths.py`).

**The hung cloth is not in the repository**: twelve `.npz` files, 14 MB. They come out of the first three commands, and lie on the machine that the suits were made on in `~/.cache/gametest-work/suits-scratch/cache`, with the two `.blend`
files in `people` beside it. The simulation has nothing of chance in it, but it has not been tried whether another version of Blender hangs the cloth quite the same.

How many triangles: a person has 12,000 near by, suit included and weapon apart (`docs/game-concept.md` 17.10); `tests/Gametest.Rules.Tests/SuitFilesTests.cs` counts them. Folds go into the picture, and only what is seen against something
else has a form.

The colours are in `dyes.py`, and are written into each suit's `.json`. To change them alone: `python3 tools/suits/dyes.py`.

The people of the match wear `hunter` (`suit_hunter.py`, `hunter_paint.py`): the coat's hung cloth, with parts and surfaces of its own over it. So it needs no cloth of its own: the commands are the coat's, with `hunter` for `coat` in the
last one. `coat` is still made, and `Worn` in `client/PersonDress.cs` says which of them people have on.

The combat suits (`suit_light.py`, `suit_medium.py`, `suit_heavy.py`) are put together from the kit in `armour.py` over the same hung trousers; how, and in what style, is in `docs/superpowers/specs/2026-12-25-combat-suits-design.md`.

How far out a weapon's butt is held over a suit is its `stock`: millimetres beyond the coat with the weapon up, and let down, and after them, for a suit with a deep chest, how many degrees less a weapon that is let down is turned in
across it, and how many millimetres nearer to the neck one that is up is held, past the plates on the arm. With a suit's room the butt is never let
down beside the chest, for the forearm has nowhere to go there but into the stock; and while the weapon goes up or down it is carried that much ahead of what is worn. After a change to what is on a chest, a forearm or a head,
`godot --headless --fixed-fps 60 --path client -- --stock-check` says how deep each stock is in each suit, standing, walking, aiming and on the way up and down. It measures in two ways. On the trunk it asks how deep the stock is behind
what is worn, and how long the shortest way out is. On the trunk, the forearms and the head it also asks how far an edge of the stock goes on behind the surface that it cuts, and an edge of what is worn in the stock; there no rim and
no open sleeve is a way out. It fails where either is more than 5 mm in what is stiff or 10 mm through a sleeve, and where a stock before the shoulder is deeper in what is soft than in the hunter's coat, or than 10 mm where the coat gives less. The
cheek is meant to be pressed on the stock, so there it asks how deep the cloth is in the stock, by the same measure, and that it does not come out more than 10 mm on the stock's right side, as a face does that has swallowed it. That is
all: whether a cheek lies well on a stock is judged by eye. The limits are in `StockLimits`. `--stock-check=medium` asks one suit.
A stock lies on the right cheek of whoever aims: nothing stiff may be there from 20 to 95 mm under the eye, which is why the faces of the suits are not the same on both sides.

A new suit is a new `suit_<name>.py` with a class `Suit`: `make()`, `bones()`, `weights()`, `measures()`, its colours in `dyes.py`, and a line in `client/Suit.cs`. Its parts are named by their slots, its own bones `skirt_<i>_<0 or 1>`,
`bag`, `collar` and `gaiter`, and if what is on its head is closed all round its measures say `"sealed": true`.
