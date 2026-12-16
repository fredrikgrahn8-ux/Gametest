# Characters, clothing/armor, creatures and animation resources for a Godot 4 C# MMO (as of 2026-12-16)

Method note: ~18 web searches/fetches, mostly search snippets (few full pages read). Items marked "(training knowledge, unverified)" are NOT sourced and are listed under Gaps only.

## 1. Parametric humans (base body + sliders, runtime, licenses)

### Takeaway
No turnkey, maintained, commercially clean "one base body with sliders + modular gear" exists for Godot 4 C#. The closest is the Humanizer addon (MakeHuman-derived, GDScript, AGPL-3.0 code, targets Godot 4.3) and MPFB2/MakeHuman as an offline Blender pipeline whose exported output is CC0. Ready Player Me is dead; MetaHuman is license-usable in Godot but heavy and revenue-tied; Mixamo is allowed only embedded.

### Cited Findings
- Humanizer (NitroxNova): "3D Character Creator for Godot 4.3", converts MakeHuman to Godot 4; AGPL-3.0 licence; GitHub shows no formal Releases, 1,067 commits, ~302 stars/25 forks; no C# mention. AGPL-3.0 is a copyleft risk for a closed commercial game (code only; check asset licences separately). — [GitHub](https://github.com/NitroxNova/humanizer)
- Humanizer Asset Library listing: v2.2.0, Godot 4.3, listed as CC0 (conflicts with GitHub's AGPL-3.0; verify the LICENSE file and per-asset licences before use), submitted 2025-02-13. — [Asset Library](https://www.godotengine.org/asset-library/asset/3699); contradicted by [GitHub](https://github.com/NitroxNova/humanizer)
- Humanizer user threads exist for Godot 4.4.1 (animating characters, signal issues); no official statement of support beyond 4.3 found. — [Forum](https://forum.godotengine.org/t/humanizer-animating/112736)
- MPFB2 (Blender MakeHuman plugin): code GPLv3; bundled assets CC0; MakeHuman FAQ says exported models are CC0, no credit or commercial licence needed. The CC0 coverage does not extend to assets downloaded from user-contributed repositories (CC-BY ones need attribution). Pre-Sept-2020 base mesh/targets were AGPL (exception for GUI export). — [MakeHuman licence](https://static.makehumancommunity.org/about/license.html), [MakeHuman FAQ](https://static.makehumancommunity.org/oldsite/faq/can_i_sell_models_created_with_makehuman.html), [Blender extension](https://extensions.blender.org/add-ons/mpfb/), [CGChannel on MPFB 2](https://www.cgchannel.com/2025/03/check-out-open-source-blender-character-generation-plugin-mpfb-2), [ScanCode exception](https://scancode-licensedb.aboutcode.org/make-human-exception.html)
- Legal nuance: a forum thread questions whether CC0 can be applied to exports at all (opinion only). — [Unity forum](https://discussions.unity.com/t/makehuman-license/639763)
- Important: shipping the MakeHuman base mesh + targets *inside the game for runtime sliders* is redistribution of the assets (CC0 post-2020), distinct from exporting a fixed mesh; this is the Humanizer model.
- Ready Player Me: acquired by Netflix (announced 2025-12-19); services wound down 2026-01-31, including PlayerZero. Not usable. — [TechCrunch](https://techcrunch.com/2025/12/19/netflix-acquires-gaming-avatar-maker-ready-player-me/), [PocketGamer.biz](https://www.pocketgamer.biz/netflix-acquires-avatar-creation-platform-ready-player-me)
- MetaHuman: since June 2025 usable with any engine (incl. Unity/Godot) as "non-engine products" without Epic's 5% royalty; included under standard Unreal licence terms (free under $1M revenue, per a secondary source). Characters are heavy (facial rigs, high poly); exact current EULA text not read. — [CGChannel](https://www.cgchannel.com/2025/06/you-can-now-sell-metahumans-or-use-them-in-unity-or-godot/), [DigitalProduction](https://digitalproduction.com/2025/06/05/metahumans-graduate-ready-for-unity-godot-and-the-fab-cash-register/), [metahuman.com/license](https://www.metahuman.com/license)
- godot-vrm (V-Sekai): VRM importer/exporter + MToon, Godot 4.0+; Asset Library says MIT (a third-party mirror claims AGPLv3; unresolved; check repo LICENSE); a maintained fork by AzPepoze for 4.3+. VRM is an avatar interchange format, not a slider system. — [GitHub](https://www.Github.com/V-Sekai/godot-vrm), [Asset Library](https://godotengine.org/asset-library/asset/2031)
- Mixamo: forum-relayed reading of Adobe's FAQ: free for commercial games, royalty-free, but assets must be embedded in the product, not redistributed as standalone files and not resold; bulk download disallowed; standalone licence text no longer posted. Primary FAQ not fetched. — [Adobe community FAQ thread](https://community.adobe.com/t5/mixamo-discussions/mixamo-faq-licensing-royalties-ownership-eula-and-tos/td-p/13234775), [commercial games thread](https://community.adobe.com/questions-696/mixamo-characters-for-commercial-games-589934)
- Godot forum evidence of demand/no standard: custom character-creation questions recur (e.g. "Character Generator Prototype", "Managing scalability of skeleton, animation and outfits"). — [Forum](https://forum.godotengine.org/t/managing-scalability-of-skeleton-animation-and-outfits-for-3d-characters-from-blender-to-godot/130681)

### Inferences
- Simplest proven path: author (or MPFB2-export) ONE base body in Blender with a small set of shape keys (height, mass, muscle, face ~10-20), one humanoid skeleton, export glTF; do all gear fitting in Blender/offline. Use Humanizer only as a study reference unless AGPL is acceptable (verify before any code reuse).
- Avoid Ready Player Me, Mixamo-as-redistributed-files, and anything where licence is unverified for an MMO (client downloads = redistribution).
- Daz, Character Creator/Reallusion, VRoid licence terms were not researched (see Gaps).

### Gaps
- Daz, Reallusion CC/iClone, VRoid Studio licences not verified in this pass.
- Blender Studio human base meshes, Kenney and Quaternius character packs (CC0 claimed from memory) not verified.
- Humanizer's current maintenance date, whether it works in 4.6/4.7, and actual repo licence (AGPL vs CC0 listing) need direct check.

## 2. Godot 4 character pipeline facts

### Takeaway
Godot GPU-skins and blends shapes on GPU but has no documented limits; community evidence says blend-shape-heavy meshes can consume huge VRAM, so bake shapes after character creation and keep few active. Shared skeleton + retargeting infrastructure exists (SkeletonProfileHumanoid, RetargetModifier3D).

### Cited Findings
- Godot 4.5.1 user: model with 237 blend shapes used excessive VRAM because Godot stores shape data for all vertices; another reports ~200 blend shapes x 10 characters ≈ 1 GB VRAM. — [Forum: Extreme VRAM use for meshes with blendshapes](https://forum.godotengine.org/t/extreme-vram-use-for-meshes-with-blendshapes/128808), [Forum: dynamic rigging advice](https://forum.godotengine.org/t/want-advise-for-dynamic-3d-characters-rigging-in-godot/129691)
- Practice: customise live, then bake with `bake_mesh_from_current_blend_shape_mix()` to a static mesh once creation is done. — [Forum: Extreme VRAM](https://forum.godotengine.org/t/extreme-vram-use-for-meshes-with-blendshapes/128808)
- SkeletonModifier3D system arrived in 4.4 together with LookAtModifier3D and RetargetModifier3D; SpringBoneSimulator3D and BoneConstraint3D in 4.5; the IK family in 4.6. — [Godot 4.6 IK article](https://godotengine.org/article/inverse-kinematics-returns-to-godot-4-6/), [gamedev.net](https://gamedev.net/news/740-inverse-kinematics-returns-to-godot-46/)
- Godot 4.7 released (2026); 4.7 dev notes mention animation/AnimationTree optimisation; no 4.7-specific IK/skeleton headline found. — [Godot 4.7 page](https://godotengine.org/releases/4.7/), [4.7 beta 1](https://godotengine.org/article/dev-snapshot-godot-4-7-beta-1/)
- Docs for physical bones/ragdolls: PhysicalBoneSimulator3D with `influence` for partial ragdoll blending. — [Ragdoll docs](https://docs.godotengine.org/en/stable/tutorials/physics/ragdoll_system.html)

### Inferences
- No benchmarked "N skinned parts per character" figures exist; profile on target hardware. For an MMO: share ONE Skeleton3D, give each equipped piece its own MeshInstance3D skinned to it, or bake a merged mesh per character after equipment change (merge surfaces via ArrayMesh/SurfaceTool; community-implemented, no engine helper found).
- Per-piece shape keys are costly; prefer baking per-piece fits offline or at equip time (CPU) rather than runtime blend shapes on every piece.

### Gaps
- No authoritative numbers for Godot GPU-skinning bone/mesh limits, LOD for skinned meshes, or runtime surface merging; no Godot-specific sources found.
- RetargetModifier3D / SkeletonProfileHumanoid details not fetched from docs.

## 3. Modular clothing/armor without clipping

### Takeaway
Industry standard is cheap: split the body into zones and hide the covered zones when a piece is equipped, plus fixed layer zones and pieces authored/offset to float off the body. Runtime weight-transfer/cage fitting is not available as a Godot library. 17 slots with per-crafter variation will need a custom, constrained system.

### Cited Findings
- Common practice (forum sources): cut body mesh into pieces and hide those covered by armour (per-piece flags like "coversTorso"); weighting clothes to the skeleton makes consistent deformation hard so parts of the body clip; workaround is hiding body parts; garments are often made to hover away from the body. — [UE forum: hide player model under clothing](https://forums.unrealengine.com/t/do-video-games-hide-the-player-model-underneath-the-clothing/33335), [SS3D art guide: Body Clipping](https://ss3d.gitbook.io/art-guide/3d/rigging/rig-formatting/body-clipping), [UE forum: advice on cutting up a character](https://forums.unrealengine.com/t/advice-on-cutting-up-a-character/333822)
- inZOI modkit documents a "Masking System": drawing regions of an outfit hide body parts, covering regions list which lower-layer parts are hidden - i.e. a layered mask scheme. — [inZOI Mod docs](https://mod-docs.playinzoi.com/ModKit/project/CAZ/Guide/03.%20Masking%20System.html)
- Alpha-masking the base body texture instead of splitting the mesh is discussed but unresolved in sources. — [UE forum](https://forums.unrealengine.com/t/hide-specific-body-parts-on-a-mesh/461476)
- SpringBoneSimulator3D (Godot 4.5) is the built-in secondary-motion tool (capes, hair); docs flag SpringBoneCollision limitations (forum). — [Godot class docs](https://docs.godotengine.org/uk/4.x/classes/class_springbonesimulator3d.html), [Forum: SpringBoneCollision limits](https://forum.godotengine.org/t/springbonecollision-and-its-limitations/139431)
- Godot 4.6 IK article cited by this search for pattern: animation drives base pose, IK/modifiers adjust. — [strayspark](https://www.strayspark.studio/blog/godot-46-inverse-kinematics-procedural-animation) (low-quality blog)

### Inferences
- Proposed minimal system: (1) body split into ~8 region meshes/vertex-groups matching the armour slots; (2) each piece declares covered regions; (3) fixed radial "layer offset" per slot ordering (undersuit < chest < harness < cloak < backpack) enforced as a design constraint on the generator (inflate along normals by a fixed shell per layer, baked at generation); (4) per-crafter variation limited to texture/colour/trim/parametric scale within bounds so shells cannot intersect; (5) cloaks via SpringBoneSimulator3D chain with collision capsules, not SoftBody3D.
- No evidence found of any open-source cage/shrinkwrap runtime fitter for Godot; treat as "build it, but keep it to region-hiding + shell offsets".

### Gaps
- Could not source WoW geosets, GW2, ESO, FFXIV, SWG or Star Citizen layered-armour specifics (search returned only generic forum material). Known from training knowledge, unverified: WoW uses geosets to toggle body/clothing sub-meshes; Star Citizen uses layered armour with bone-driven fit.
- SoftBody3D/Jolt cloth state in 2026 not researched.

## 4. IK and procedural animation in Godot 4 (2026 state)

### Takeaway
Godot 4.6 (January 2026) restored built-in IK on the SkeletonModifier3D stack: IKModifier3D with TwoBoneIK3D, SplineIK3D, FABRIK3D, CCDIK3D, JacobianIK3D (plus BoneTwistDisperser3D etc.). This covers hand-on-grip and foot placement natively; community addons are now mostly legacy. Motion matching exists only as young, rough GDExtensions.

### Cited Findings
- 4.6 IK: IKModifier3D with child solver classes (TwoBoneIK3D, SplineIK3D deterministic; FABRIK3D/CCDIK3D/JacobianIK3D iterative); contributor Tokage; also BoneTwistDisperser3D and LimitAngularVelocityModifier3D. — [Godot article](https://godotengine.org/article/inverse-kinematics-returns-to-godot-4-6/), [Godot 4.6 release](https://godotengine.org/releases/4.6/), [gamefromscratch](https://gamefromscratch.com/inverse-kinematics-ik-return-to-godot/)
- All SkeletonModifier3D nodes have an `influence` property for blending; a baked clip can be overlaid with IK. — [Forum: overlay baked animations over IK](https://forum.godotengine.org/t/how-do-i-overlay-baked-animations-over-ik/133059)
- Known 4.6 IK rough edges: joint limits cause lock-up rather than bending the other way; forum reports on limited customisation. — [Forum](https://forum.godotengine.org/t/limited-in-customizing-inverse-kinematics-all-solvers-would-rather-allow-joints-to-lock-up-than-bend-the-other-way/136996), [Forum: joint limitation](https://forum.godotengine.org/t/the-new-ik-solvers-dont-work-as-expected-with-a-joint-limitation/130095)
- Hand-on-weapon: forum pattern = a grip target node, IK arms toward it; no official tutorial found. — [Forum: FPS rig with IK](https://forum.godotengine.org/t/what-is-the-best-way-to-setup-a-fps-rig-with-ik/139099), [Forum: aligning guns](https://forum.godotengine.org/t/3d-3rd-person-shooter-aligning-different-guns-to-reticle/143482)
- SkeletonIK3D deprecated (still usable per forum). — [Forum](https://forum.godotengine.org/t/how-to-implement-foot-leg-ik-in-godot-4-4/112274)
- Community IK addons: monxa/GodotIK (MIT, GDExtension, 4.3+), Twisted IK 2 (itch, FABRIK/CCDIK, Godot 4 since 2.7.0, March 2023), EasyIK (Asset Library). — [awesome.ecosyste.ms](https://awesome.ecosyste.ms/projects/github.com%2Fmonxa%2Fgodotik), [Twisted IK 2](https://twistedtwigleg.itch.io/twistedik2), [EasyIK](https://godotengine.org/asset-library/asset/5324)
- Motion matching: GuilhermeGSousa/godot-motion-matching (GDExtension, MIT, v0.2.1, Godot 4.4+, in development; forum report of a bug on 4.5.1); solenya "Godot Motion Matching" (asset 3822, MIT, 4.4); Remi123/MotionMatching (4.2, last updated Aug 2024); V-Sekai C++ module port (pre-release). — [Asset Library](https://godotengine.org/asset-library/asset/3822), [Remi123](https://github.com/Remi123/MotionMatching), [relatedrepos](https://relatedrepos.com/gh/GuilhermeGSousa/godot-motion-matching)
- Active ragdoll with Jolt: forum reports of instability/poor results in 4.4-4.6; no official guidance; advice = keep AnimationTree running and blend PhysicalBoneSimulator3D influence. — [Forum 4.5](https://forum.godotengine.org/t/active-ragdoll-in-godot-4-5-how-to-achieve-good-results/128728), [Forum 4.6](https://forum.godotengine.org/t/active-ragdoll-godot-4-6/140387), [Forum: Jolt](https://forum.godotengine.org/t/active-ragdolls-in-godot-jolt-is-it-even-possible/117047)

### Inferences
- For (c): TwoBoneIK3D per arm, targets = weapon grip Marker3Ds, `influence` blended per weapon; C# works because these are nodes/properties of the engine (no C#-specific addon needed).
- Motion matching is not needed for a limited shared animation set; skip it.
- Active ragdoll: skip; use plain death ragdoll.

### Gaps
- Did not read official 4.6 class docs for TwoBoneIK3D C# property names, nor verify whether 4.7/4.8 changed IK.
- Foot-placement example projects with 4.6 IK not found.

## 5. Procedural locomotion and body generation for creatures

### Takeaway
There is no turnkey procedural creature framework for Godot. Proven approach: author a few body-plan rigs (kitbash of authored parts + parametric scale), drive legs with IK (Godot 4.6 modifiers) and a footstep/gait controller; reference material exists (Spore, Rain World, NMS, procedural spider projects).

### Cited Findings
- Spore: Hecker et al., SIGGRAPH 2008: animators author in standard tools; data stored in a morphology-independent form and mapped at runtime onto each creature to give pose goals for a robust IK solver; retargeting works only for a limited set of annotated topologies. — [Hecker's page](https://chrishecker.com/Real-time_Motion_Retargeting_to_Highly_Varied_User-Created_Morphologies), [ACM](https://doi.org/10.1145%2f1360612.1360626), [2016 critique paper](https://www.cs.purdue.edu/homes/bbenes/papers/Abdul17CGF.pdf)
- No Man's Sky: creature generation by in-house tools; described by Game Informer as animation system that adapts to creature size; Hello Games creature work is procedural assembly from authored parts (journalistic sources only; no GDC creature-animation talk located). — [Game Informer](https://gameinformer.com/b/features/archive/2014/12/24/a-look-at-no-mans-skys-creature-features), [GDC Vault: Continuous World Generation](https://gdcvault.com/play/1024265/), [Game Developer: Learning to love procedural art](https://gamedeveloper.com/production/video-learning-to-love-procedural-art-while-making-i-no-man-s-sky-i-)
- Rain World: GDC 2016 Animation Bootcamp talk by Joar Jakobsson and James Therrien on procedural animation; bodies are chains of points/spheres with soft constraints. — [Game Developer](https://gamedeveloper.com/art/video-animating-i-rain-world-i-and-its-many-squishy-stretchy-creatures)
- Godot procedural spider: "IK-Driven Procedural Spider Locomotion in Godot 4.5" (dacaffee, 80.lv); University of Tartu project (repo p4triko/CG-2025-Project-Procedural-Animation) with raycast foot targets, diagonal-pair gait groups and body height from average foot positions; mech-leg forum thread. — [80.lv](https://80.lv/articles/ik-driven-procedural-spider-locomotion-in-godot-4-5), [Tartu course](https://courses.cs.ut.ee/2025/cg/fall/Main/Project-ProceduralAnimation), [Forum: procedural mech leg](https://forum.godotengine.org/t/need-some-help-with-making-a-good-3d-procedural-mech-leg-system/124271), [LeonStansfield/Godot-IK-Legs](https://relatedrepos.com/gh/LeonStansfield/Godot-IK-Legs)
- Spore/RW/NMS support the same lesson: variation comes from a small set of topologies with parameters, not arbitrary morphology.

### Inferences
- Plan: 4 rig templates (quadruped, hexapod, serpentine, flier) each = authored skeleton + a gait controller (stance/swing foot targets with raycast ground-snap, gait phase offsets per body plan) driving TwoBoneIK3D (legs) or SplineIK3D (serpentine); flying = procedural wing flap parameters + body sway. Variation by scaling bone lengths/mesh parts per descriptor (NMS-style part kitbash).
- Machine creatures are easier than organic (rigid parts, no skin deformation).
- Metaball/SDF/marching-cubes body generation exists as generic technique but I found no maintained Godot C# library; skin quality and rigging of generated meshes is the hard part. Prefer kitbash with parametric scale.

### Gaps
- David Rosen/Overgrowth GDC talk, NMS animation GDC specifics, Wobbledogs, Ecosystem/evolved creatures, open-source "procedural creature generator", metaball-to-mesh libraries: nothing found/searched adequately.
- I did not open the 80.lv article, nor check licences of the spider repos.

## 6. Animation assets and retargeting

### Takeaway
Quaternius' Universal Animation Library 1 and 2 (CC0, one universal humanoid rig, Godot-ready) cover the "limited shared human set" almost entirely; Mixamo is usable only embedded; AMASS is non-commercial.

### Cited Findings
- Quaternius Universal Animation Library (v1): 120+ animations, universal humanoid rig compatible with UE/Godot/Unity; CC0; free Standard tier has no Godot project; paid Pro $9.99/Source $14.99 on itch. — [Quaternius page](https://quaternius.com/packs/universalanimationlibrary.html), [itch.io](https://quaternius.itch.io/universal-animation-library), [Godot store listing](https://store.godotengine.org/asset/quaternius/universal-animation-library/)
- Universal Animation Library 2 (January 2026): 130+ animations, free for personal/educational/commercial; free Standard plus Source tier at $14.99+; reviews say free portion ~60-70%. — [Quaternius UAL2](https://quaternius.com/packs/universalanimationlibrary2.html), [itch.io](https://quaternius.itch.io/universal-animation-library-2), [DigitalProduction](https://digitalproduction.com/2026/02/10/130-animations-one-rig-zero-drama/)
- Ultimate Animation Library (Fabbio Mendoza) is NOT CC0 (custom licence). — [Godot store](https://store.godotengine.org/asset/fabbio-mendoza/ultimate-animation-library/)
- AMASS: licence restricts to non-commercial research/education/artistic projects and bans training commercial models; commercial licence via ps-license@tue.mpg.de. — [AMASS licence](https://amass.is.tue.mpg.de/license.html)
- Mixamo: see section 1 (embedding condition).

### Inferences
- Choose a skeleton that matches the Quaternius Universal rig (for the shared base body) so UAL clips apply directly; use Godot's SkeletonProfileHumanoid import retargeting for other sources.
- Avoid AMASS; CMU/Truebones/Rokoko/AccuRIG/Auto-Rig Pro not verified.

### Gaps
- CMU mocap licence, Truebones, Rokoko free packs, Kenney, AccuRIG, Auto-Rig Pro licences not verified.
- Whether UAL's rig naming imports cleanly into Humanizer/MPFB2 skeletons not tested.

## 7. Open-source Godot 4 projects with customization/modular equipment

### Takeaway
Few; none found as a maintained, C#, MMO-grade reference.

### Cited Findings
- Humanizer (see 1) is the principal one; Godot Character Creation Suite on itch (Thowsen Media) is a paid/commercial option. — [itch.io](https://thowsenmedia.itch.io/godot-character-creation-suite)
- Godot forum "Character Generator Prototype" thread. — [Forum](https://forum.godotengine.org/t/character-generator-prototype/139610)
- Tomcat's MakeHuman-to-Godot tutorial series from the MakeHuman community. — [MakeHuman community](https://static.makehumancommunity.org/relatedsystems/godot/tomcat/tomcat1.html)

### Inferences
- Study Humanizer's equipment/hide-body-region code (GDScript) and port concepts to C#; do not copy AGPL code into a closed client.

### Gaps
- No open-source MMO-style Godot 4 equipment projects verified; licences not checked.

## Honest summary of turnkey coverage
- (a) Parametric humans: partial (Humanizer/MPFB2), licences need checking; build a small shape-key base.
- (b) 17-slot non-clipping gear: no turnkey; use region hiding + layer shells + generator constraints.
- (c) Hand IK: native Godot 4.6 TwoBoneIK3D; low risk.
- (d) Creatures: no turnkey; 4 rig templates + IK gait controller, reference projects only.
- (e) Shared human animations: Quaternius UAL 1/2 (CC0) solves it.
