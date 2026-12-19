# Batch 10: a person, not a capsule (A7) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every player in the test match is drawn as a plain human body that stands, walks and runs to the speed
it is shown at. Its feet are set on the ground. The movements are bound to Godot's humanoid profile, so a later
body (MPFB2) plays the same movements.

**Architecture:**
- **Components, taken ready-made** (rule 3; the owner's yes on 19 December 2026):
  - Quaternius *Universal Base Characters* (CC0): the male body, as `PlaceholderBody`;
  - Quaternius *Universal Animation Library* (CC0): four clips.
- **A tool script imports them once, headless, and writes small committed files.** The script is
  `tools/quaternius/extract.gd`. It writes:
  - the body without its textures;
  - an `AnimationLibrary` in text form (`.tres`) whose tracks name only `SkeletonProfileHumanoid` bones.
- **Rule library:** pure gait maths. From the shown speed and the clips' natural speeds, it picks the blend and the
  play rate, so the feet do not slide. It also scales the play rate by leg length for another body.
- **Client:** `Player.tscn` gets the placeholder body, an `AnimationTree` and foot IK on the drawn ground. The
  capsule goes. The id label and the nose's meaning (facing) stay.

**Tech Stack:** .NET 10, Godot 4.7.1 .NET (glTF import, `BoneMap`, `SkeletonProfileHumanoid`, `AnimationTree`,
`SkeletonModifier3D` / `TwoBoneIK3D`), xUnit.

**Spec:** `docs/superpowers/specs/2026-12-19-batches-7-20-roadmap.md`, batch 10 (approved 19 December 2026 with the
clarification on `PlaceholderBody` and `BoneMap`). Also concept 17.3 and `docs/steps.md` step A7.

## Global Constraints

- **Sources, verified on 19 December 2026.** Both were downloaded from itch.io without a login. Their CC0 text
  is in each zip's `License.txt` / `License_Standard.txt`.
  - `universal-animation-library` (upload 17958403): zip sha256 starts `cc73fc4e495b8295`;
    `Unreal-Godot/UAL1_Standard.glb` (no root motion) and `UAL1_Standard_RM.glb` (root motion).
  - `universal-base-characters` (upload 15861669): zip sha256 starts `fdbf1804c90dfc1e`;
    `Base Characters/Godot - UE/Superhero_Male_FullBody.gltf` and `.bin`.
  - The zips stay in the scratchpad (`scratchpad/q10/`). Only the extracted, reduced files are committed.
- **The rig** is the Unreal-mannequin naming (`root`, `pelvis`, `spine_01`, `thigh_l`, …, 65 joints), the same
  in both packs.
- **Committed, under `client/placeholder/quaternius-body/`:**
  - the body `.gltf` and `.bin`, with images, textures and texture references removed by the tool;
  - `locomotion.tres`, an `AnimationLibrary` with exactly `Idle_Loop`, `Walk_Loop`, `Jog_Fwd_Loop` and
    `Sprint_Loop`, retargeted through a `BoneMap` to `SkeletonProfileHumanoid`;
  - `README.md`, which says:
    - what it is, the source URLs, the upload ids and the sha256 prefixes;
    - that it is CC0;
    - **that it is a placeholder, and MPFB2's base body replaces it**;
    - how to rerun the tool.
  - Nothing over 2 MB in total per file. No textures.
- **The body is plain:** one flat material (albedo `0.85, 0.55, 0.25`, today's capsule colour) on every surface.
  The class is called `PlaceholderBody`.
- **Bound to the profile, not to Quaternius names.** Every track path in `locomotion.tres` names a bone of
  `SkeletonProfileHumanoid` (Godot 4.7's list: `Root`, `Hips`, `Spine`, `Chest`, `UpperChest`, `Neck`, `Head`,
  …, `LeftFoot`, `LeftToes`, `RightFoot`, `RightToes` and the finger bones). No track names `pelvis`, `thigh_l` or any
  other source name.
- **Natural speeds** are measured once by the tool from `UAL1_Standard_RM.glb`: the root's horizontal travel over one
  loop, divided by the loop's length. They are written into the rule library as constants with a comment giving the
  source file and how they were measured. They are not guessed.
- **Speeds in the match are today's:** walk 5 m/s and run 8 m/s (`client/Match.cs`). The gait picks:
  - shown speed 0 to 0.2 m/s: `Idle_Loop`;
  - above that: a blend between neighbouring clips by natural speed (walk, jog, sprint), with a play rate equal to
    shown speed divided by the blended natural speed. So the feet do not slide.
  - Above sprint's natural speed, sprint plays faster, capped at 1.5 times.
  These limits are the AI's first figures, labelled, for the owner to change by playing.
- **Shown speed:**
  - for another player, the speed of their interpolated position (batch 6's `Interpolator`), smoothed over
    150 ms;
  - for yourself, your body's horizontal speed.
- **Feet on the ground (10.2):** each foot's height is `GroundView.DrawnHeight` under it. The hips drop by the lower
  foot's difference, at most 0.5 m. Godot 4.7's IK modifiers do the legs. The capsule's collision for the own body
  stays as it is (physics is unchanged).
- **The scene frames change.** The owner approves them with *approve*, the second of the two approves agreed on 19
  December 2026. The AI never writes `baselines/`.
- **Build and analyzers:** the strict build gives 0 warnings. CA1707 means no underscores in test names. Sonar: no
  float `==`, no `System.Random`. Coverage of new code must be at least 80 % (`client/**` and `tools/**` are
  excluded).
- **No locked path is touched.** Live runs only on the AI's own Docker bridge networks.
- **Commits** end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Never `git add -A`. The untracked
  `client/*.cs.uid` files are left alone.

## Review Focus

- **A player standing still on a slope:** idle, both feet on the ground, no foot inside the hill, no float.
- **A player who is put back** (batch 8's 150 ms glide): the glide's speed is not shown as a sprint. The shown
  speed is capped at `RunSpeed × 1.25` for the gait.
- **Another player whose packets stop** (batch 6 holds the last state): goes to idle, not frozen mid-stride.
- **A body far away** (beyond about 100 m): no IK, to save time. The animation still plays.
- **The library has a bone the body lacks, or the body has one the library lacks:** the retarget leaves it at
  rest. No error spam.

---

### Task 1: the tool, and the committed placeholder files

**Files:**
- Create: `tools/quaternius/extract.gd`, a headless Godot `SceneTree` script. Arguments: the two unzipped
  folders and the output folder. It:
  - imports the body and the non-root-motion library with a `BoneMap` to `SkeletonProfileHumanoid` (Godot's
    importer can generate the map for this naming; check it maps all of the profile's required bones);
  - saves the four clips as `locomotion.tres`;
  - writes the reduced body `.gltf` and `.bin` (images, textures and texture references removed; meshes,
    skin and joints unchanged);
  - prints the natural speeds measured from the root-motion file.
- Create: `tools/quaternius/README.md`, saying how to run it.
- Create: `client/placeholder/quaternius-body/`: the body, `locomotion.tres` and `README.md` (the text of
  Global Constraints).
- Create: the body's `.import` file, with the `BoneMap` set to `SkeletonProfileHumanoid`, so Godot imports
  it the same way everywhere.
- Test: `tests/Gametest.Rules.Tests/PlaceholderBodyTests.cs`:
  - `LocomotionNamesOnlyProfileBones`: parse `locomotion.tres` and check that every track path's bone is in the
    profile list (a constant in the test, copied from Godot 4.7's `SkeletonProfileHumanoid`) and that
    no source name appears;
  - `LocomotionHasExactlyTheFourClips`;
  - `PlaceholderFilesAreSmall`: every committed file is under 2 MB;
  - `PlaceholderReadmeSaysItIsReplaced`: the README names MPFB2, CC0 and both sha256 prefixes.
- [ ] Failing tests first (no files yet). Then run the tool. Then green.
- [ ] Commit: "The Quaternius placeholder body and four movements, bound to Godot's humanoid profile".

### Task 2: the gait, in the rule library

**Files:**
- Create: `src/Gametest.Rules/Bodies/Gait.cs`:
  - the four natural speeds from Task 1's output, as constants with their source comment;
  - `public static GaitPick Pick(double shownSpeedMetresPerSecond, double legLengthRatio = 1.0)`, returning
    `(string ClipA, string ClipB, double Blend, double PlayRate)`.
    `legLengthRatio` scales the natural speeds, since a longer leg makes a longer stride.
  - `public static double ShownSpeed(...)`: the smoothing and the cap of Review Focus.
- Test: `tests/Gametest.Rules.Tests/GaitTests.cs`:
  - `StandingIsIdle`: 0 and 0.19 m/s;
  - `AtAClipsNaturalSpeedItPlaysAloneAtRateOne`: each of the three;
  - `BetweenTwoClipsTheBlendIsLinearInSpeed`;
  - `PlayRateTimesNaturalSpeedIsShownSpeed`: the no-sliding identity, over 0.3 to 12 m/s, up to the 1.5 cap;
  - `ALongerLegPlaysSlower`: ratio 1.2 at 5 m/s gives a play rate 1/1.2 of ratio 1's in the same blend;
  - `AGlideIsNotASprint`: the cap;
  - `ShownSpeedFallsToZeroWhenStatesStop`.
- [ ] TDD; Stryker on `Gait.cs` with a temp config, as in batch 8. Report the score.
- [ ] Commit: "The gait picks the movement and its pace from the speed shown, so the feet do not slide".

### Task 3: the match draws people

**Files:**
- Create: `client/PlaceholderBody.cs`: loads the body scene and the library, sets the flat material, and drives an
  `AnimationTree` (a blend over the four clips) from `Gait.Pick` each frame.
- Modify: `client/Player.tscn` and `client/Player.cs`:
  - the capsule mesh goes, and `PlaceholderBody` comes in its place;
  - the nose is kept as a small marker at the chest, so facing is still plain in the frames;
  - the `Id` label stays.
- Modify: `client/Match.cs`: feeds each `Player` its shown speed (others from their interpolator, yourself from the
  body). Nothing else in the match changes.

Verify on the GPU, in the AI's Weston set-up (`scratchpad/b9-t2/frames.sh` pattern, own bridge network):
- the two-close frames show two people, standing at `after-loading` and moving at `after-walking` and
  `after-strafing`;
- save them for the pull request body;
- a 60 s run of the match with the frame time logged, with no frame over 33 ms caused by the bodies (compare with
  the capsule build on the same machine).

**PR 10.1 ends here** (Tasks 1 to 3), stacked on batch 9's last pull request. Its CI run is the *approve* run.
The owner plays:
1. "Another player is a person who walks and runs, not a capsule that slides."
2. "When the other window stops, the person stands still and does not freeze mid-stride."

### Task 4: feet on the ground

**Files:**
- Modify: `client/PlaceholderBody.cs`: two-bone IK for each leg (Godot 4.7's `TwoBoneIK3D`, or the equivalent
  4.7 modifier; check the class reference of the installed version), targets at `DrawnHeight` under each foot,
  the hips lowered as in Global Constraints, and no IK beyond 100 m.
- Create: `src/Gametest.Rules/Bodies/FootPlacement.cs`, the pure part: from the two feet's ground heights and the
  body's ground height, the hip drop and each foot's target height, with its limits.
- Test: `tests/Gametest.Rules.Tests/FootPlacementTests.cs`:
  - flat ground gives drop 0;
  - a 0.3 m step gives the hips 0.3 m lower and the high foot raised 0.3 m;
  - a 2 m cliff is capped at 0.5;
  - the result does not depend on which foot is the lower.
- [ ] Commit: "The feet stand on the ground, on slopes too".

### Task 5: the binding holds on another body

**Files:**
- Create: `client/BodyCheck.cs` and a command-line flag `--body-check`, like `Terrain3DCheck`. It is a
  headless-capable check that:
  - builds the placeholder body twice, once at rest proportions and once with the thighs and calves scaled 1.2
    (bone rest lengths, not the node's scale);
  - plays `Walk_Loop` through `Gait.Pick` at 2 m/s with the matching `legLengthRatio`;
  - measures each foot's world drift while it is planted (lowest 3 cm of its cycle);
  - prints `body-check: <body> <foot> drift <cm> cm`, then `body-check: ok` if every drift is under 3 cm, and exits
    1 otherwise.
- Run it locally on the GPU kit and paste the lines in the PR.
- [ ] Commit: "The walk plays on a body with longer legs, and the feet do not slide".

**PR 10.2 ends here** (Tasks 4 and 5), stacked on 10.1. The frames change again only if the feet move visibly. If
they do, 10.2's CI run is the approve run instead, and 10.1's body says to wait. The owner plays:
3. "On the slope below the ridge both feet stand on the ground; none floats and none is in the hill."
