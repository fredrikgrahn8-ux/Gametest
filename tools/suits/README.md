# How a suit is made

1. The two people's `.blend` files, from `tools/person` (`make_person.py`).
2. The pose that the cloth is hung in, in `poses/<who>-hunter-AtRest.pose`: a name, twelve numbers for the bone's rest and twelve for its pose, a line for each bone, as Godot has them. They were written out of the client once, from
   `Skeleton3D.GetBoneGlobalRest` and `GetBoneGlobalPose` in `client/WeaponHands.cs` after the hands had been laid on the longest weapon, and lie here so that a suit can be made again without that.
3. `hang_coat.py` hangs the loose cloth on the person: whole garments, simulated from the bound form into the pose, and kept as they come to rest. Some minutes for each piece.
   The coat is hung once more in `hunter-Aiming` and the trousers with bent `knees`; from those come the shapes that the cloth has at a bent joint.
4. `make_suit.py` brings the cloth back to the bound form, lays everything else on it (`suit_coat.py`), makes the coarse forms, bakes the folds, paints the seams and the wear (`coat_paint.py`, `surface.py`), and writes the `.glb`,
   the two pictures and the measures. With a folder and a list of views after the size it only draws the forms in plain colours, in some minutes, to see faults of form before anything is baked.
5. `make_weaves.py` makes the small patterns that all suits share.

How many triangles: a person has 12,000 near by, suit included and weapon apart (`docs/game-concept.md` 17.10); `tests/Gametest.Rules.Tests/SuitFilesTests.cs` counts them. Folds go into the picture, and only what is seen against something
else has a form.

The colours are in `dyes.py`, and are written into each suit's `.json`. To change them alone: `python3 tools/suits/dyes.py`.

A new suit is a new `suit_<name>.py` with a class `Suit`: `make()`, `bones()`, `weights()`, `measures()`, its colours in `dyes.py`, and a line in `client/Suit.cs`. Its parts are named by their slots, its own bones `skirt_<i>_<0 or 1>` and
`bag`, and if what is on its head is closed all round its measures say `"sealed": true`.
