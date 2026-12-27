# tools/quaternius

`extract.gd` writes the placeholder body under `client/placeholder/quaternius-body/` from the two Quaternius packs,
and prints the movements' natural speeds. It is a headless Godot `SceneTree` script; it is run by hand, once per
change of source, not by CI.

## Running it

1. Download the two zips (sources, upload ids and sha256 prefixes are in
   `client/placeholder/quaternius-body/README.md`) and check their sha256 starts as written there.
2. Unzip each into its own empty folder outside the repository.
3. From the repository root, with Godot 4.7.1 .NET on `PATH`:

```sh
godot --headless --path client --script "$PWD/tools/quaternius/extract.gd" -- \
  "<unzipped>/Universal Animation Library[Standard]" \
  "<unzipped>/Universal Base Characters[Standard]" \
  "$PWD/client/placeholder/quaternius-body"
```

The output folder must lie inside `client/`. The script exits with 0 when everything was written.

With `moves` first it writes instead what the two people of `client/people` do beside standing and walking, from the
animation library alone. The calm walk among it is worked out here, from two of the library's walks: how is said by the comments
at `STROLL` in the script, and it prints how far a leg is drawn out at the most, which must stay below 100 %. The jog and
the run are worked out too, from the table `RUNS`: the library's own leap high from foot to foot. For each it also prints the
steps a minute, how long a foot stands, how long both are in the air, and how far the hips go up and down. When their lengths
or speeds are changed, `Gait.TrotSpeed`, `Gait.RunSpeed` and the times in `StepSounds` follow; the body check
(`--body-check=man` and `=woman`) says where the feet stand stillest:

```sh
godot --headless --path client --script "$PWD/tools/quaternius/extract.gd" -- moves \
  "<unzipped>/Universal Animation Library[Standard]" "$PWD/client/people"
```

## What it does

1. Builds a `BoneMap` from the Unreal-mannequin joints (`root`, `pelvis`, `spine_01`, `thigh_l`, ...) to
   `SkeletonProfileHumanoid`, and stops if a bone the profile requires has no joint. It prints the profile bones
   left unmapped (the mannequin has no eyes or jaw).
2. Writes `body.gltf` and `body.bin` from `Superhero_Male_FullBody`: images, textures and texture references removed,
   every material the flat albedo `0.85, 0.55, 0.25`, meshes, skin and joints unchanged. It writes the bone map into
   `body.gltf.import` (an existing file keeps its uid and other settings).
3. Copies `UAL1_Standard.glb` into a temporary folder in the project, with the same bone map in its `.import`, and
   runs `godot --headless --path <project> --import`. That imports the body too.
4. Takes `Idle_Loop`, `Walk_Loop`, `Jog_Fwd_Loop` and `Sprint_Loop` from the imported library (Godot's importer
   drops the `_Loop` ending; the library keeps it), checks that every track names a profile bone and each clip
   loops, and saves them as `locomotion.tres`.
5. Reads `UAL1_Standard_RM.glb` (root motion) and prints each clip's natural speed: the `root` joint's horizontal
   travel from the loop's start to its end, in metres, divided by the loop's length.
   These figures are no longer the ones the game uses: since 19 December 2026 the natural speeds in
   `src/Gametest.Rules/Bodies/Gait.cs` are measured from the planted foot (the speed at which it stands still), as
   its comment says.
6. Removes the temporary folder and its imported files.

Nothing from the downloads is executed: the glTF files are read as data by Godot's importer.
Running it again on the same downloads writes the same bytes.
