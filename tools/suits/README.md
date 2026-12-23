# How a suit is made

1. The two people's `.blend` files, from `tools/person` (`make_person.py`).
2. The pose that the cloth is hung in: a text file with each bone's rest and pose, `<who>-hunter-AtRest.pose`: a name, twelve numbers, twelve numbers, a line for each bone, as Godot has them.
3. `hang_coat.py` hangs the loose cloth on the person: whole garments, simulated from the bound form into the pose, and kept as they come to rest. Some minutes for each piece.
   The coat is hung once more in `hunter-Aiming` and the trousers with bent `knees`; from those come the shapes that the cloth has at a bent joint.
4. `make_suit.py` brings the cloth back to the bound form, lays everything else on it (`suit_coat.py`), makes the coarse forms, bakes the folds, paints the seams and the wear (`coat_paint.py`, `surface.py`), and writes the `.glb`,
   the two pictures and the measures. With a folder and a list of views after the size it only draws the forms in plain colours, in some minutes, to see faults of form before anything is baked.
5. `make_weaves.py` makes the small patterns that all suits share.

A new suit is a new `suit_<name>.py` with a class `Suit`: `make()`, `bones()`, `weights()`, `measures()`; and a line in `client/Suit.cs` and in `client/SuitColours.cs`.
