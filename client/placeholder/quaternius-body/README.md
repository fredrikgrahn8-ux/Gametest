# The Quaternius placeholder body

**This body is a placeholder. MPFB2's base body replaces it.** The movements are bound to Godot's humanoid profile
(`SkeletonProfileHumanoid`), not to this body's joint names, so the body that replaces it plays the same movements.

## What is here

- `body.gltf` and `body.bin`: the male body of Quaternius *Universal Base Characters*
  (`Base Characters/Godot - UE/Superhero_Male_FullBody.gltf` and `.bin`). Its images, textures and texture
  references are removed; its meshes, skin and 65 joints are as they came (`body.bin` is the source's buffer
  byte for byte). Every material is one flat colour, albedo `0.85, 0.55, 0.25`, today's capsule colour.
- `body.gltf.import`: Godot's import settings for the body. The skeleton has a `BoneMap` to
  `SkeletonProfileHumanoid`, so Godot imports it the same way everywhere: its bones get the profile's names
  (`Hips`, `LeftUpperLeg`, ...) and the skeleton is the unique node `%GeneralSkeleton`.
- `locomotion.tres`: an `AnimationLibrary` with exactly `Idle_Loop`, `Walk_Loop`, `Jog_Fwd_Loop` and
  `Sprint_Loop`, from Quaternius *Universal Animation Library* (`Unreal-Godot/UAL1_Standard.glb`, the file without
  root motion). It was imported through the same `BoneMap`, so every track names a `SkeletonProfileHumanoid` bone
  (`%GeneralSkeleton:Hips` and so on). Tracks of joints the profile has no bone for are removed.

## Sources

Both were downloaded from itch.io without a login, and verified on 19 December 2026.

| Pack | URL | Upload id | Zip sha256 starts |
|---|---|---|---|
| Universal Animation Library (Standard) | https://quaternius.itch.io/universal-animation-library | 17958403 | `cc73fc4e495b8295` |
| Universal Base Characters (Standard) | https://quaternius.itch.io/universal-base-characters | 15861669 | `fdbf1804c90dfc1e` |

The zips are not committed; only the reduced files above are.

## Licence

Both packs are CC0 1.0 Universal (public domain dedication,
https://creativecommons.org/publicdomain/zero/1.0/), by Quaternius. The CC0 text is in each zip's `License.txt` /
`License_Standard.txt`.

## How to make these files again

With the two zips unzipped, from the repository root:

```sh
godot --headless --path client --script "$PWD/tools/quaternius/extract.gd" -- \
  "<unzipped>/Universal Animation Library[Standard]" \
  "<unzipped>/Universal Base Characters[Standard]" \
  "$PWD/client/placeholder/quaternius-body"
```

The tool also prints the four movements' natural speeds, measured from `UAL1_Standard_RM.glb`. See
`tools/quaternius/README.md`.
The game does not use these root-motion speeds: it uses the speeds measured from the planted foot, in
`src/Gametest.Rules/Bodies/Gait.cs`.
