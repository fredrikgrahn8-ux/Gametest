# Gap-filling round: world/planet/city generation case studies and layered gear / creature pipelines for a Godot 4 C# + .NET-server sci-fi MMO (as of 2026-12-16)

Scope note: this note adds to `procgen_environments.md` and `characters_creatures_animation.md` and does not repeat them (Terrain3D, godot_voxel, FastNoiseLite, DeBroglie basics, Humanizer/MPFB2, Quaternius animation, blend-shape VRAM, IK modifiers). Tool access was WebSearch and WebFetch only. Several primary pages (GDC Vault talks, Redblob repo LICENSE files, Synty EULA, Kitbash3D terms, FFXIV and GW2 developer material) could not be fetched or returned thin content. Each such item is called out under Gaps rather than filled from memory. "Secondary" marks fan wikis, forums and blogs.

---

## Q1. Reusable world-generation codebases (Red Blob, Azgaar, WorldEngine, Tectonics.js, erosion repos): licences and direct reusability

### Takeaway
Almost every candidate is permissively licensed (Apache-2.0, MIT) but written in TypeScript, JavaScript, Python or C++, never C#. They are algorithm references to port, not libraries to drop in. The licence exceptions to flag are Tectonics.js (CC-BY-4.0, attribution) and ProbableTrain MapGenerator (LGPL-3.0, which is a poor fit for porting into a closed C# client). Red Blob's planet-on-sphere code is an unlicensed "messy code" demo.

### Cited Findings
- mapgen4 (Red Blob Games) is Apache-2.0. The README says "Mapgen4 and helper libraries I wrote (dual-mesh, prng) are licensed under Apache v2" and "You can use this code in your own project, including commercial projects". It is TypeScript/JavaScript. Files include `map.ts` (generation algorithms), `dual-mesh/` and `worker.ts`. Third-party parts carry their own licences (Delaunator ISC, simplex-noise MIT, gl-matrix MIT). — [mapgen4 repo](https://github.com/redblobgames/mapgen4)
- mapgen4's page says it simulates evaporation, wind and rainfall, which drive biomes and rivers. Lowering raininess dries the rivers up. Rivers are stored with binary trees (a blog post, "River representation"). The page does not itself explain the algorithms and does not name a rain shadow model. The tool's output may be used freely, with credit appreciated. — [mapgen4 page](https://www.redblobgames.com/maps/mapgen4/)
- Red Blob's sphere planet post: points placed evenly on a sphere and jittered, Delaunay/Voronoi on the sphere, 10 to 50 random Voronoi regions seed plates, random-order flood fill assigns regions to plates, a random direction vector per plate, convergent boundaries give mountains, distance fields give interior elevation, moisture is random per continental plate (not simulated), temperature at poles is unfinished, and river code from mapgen4 works on the sphere graph unchanged. The code is at github.com/redblobgames/1843-planet-generation. The page says it is "messy code", states no licence, and the boundary logic is admitted to be buggy with parameters tuned around the bug. The RNG is seeded. — [Red Blob 1843 planet generation](https://www.redblobgames.com/x/1843-planet-generation/)
- Azgaar's Fantasy Map Generator is MIT (Copyright 2017-2024 Max Haniyeu). It is a mix of JavaScript and TypeScript with layers for world data, generators, editors and renderers. The repo page does not itemise the climate, biome, river or burg modules, and does not state seed determinism. — [LICENSE](https://raw.githubusercontent.com/Azgaar/Fantasy-Map-Generator/master/LICENSE); [repo](https://github.com/Azgaar/Fantasy-Map-Generator)
- WorldEngine (Mindwerks) is MIT, Python 3.9 to 3.14, version 0.20.0. The documented pipeline is plate simulation (via pyplatec), noise, precipitation from latitude and rain shadow, erosion, humidity, permeability and biomes by the Holdridge life-zones model. Seeded (`-s 1`), and saved parameters regenerate "the same world". No cross-platform bit-exactness is promised. — [WorldEngine](https://github.com/Mindwerks/worldengine)
- Tectonics.js (davidson16807) is "3d plate tectonics in your web browser", licence CC-BY-4.0 (attribution required), 1,755 commits, no releases. — [repo](https://github.com/davidson16807/tectonics.js)
- Sebastian Lague's Hydraulic-Erosion is MIT. It is a Unity project (the language was not confirmed on the page but the folders are Unity's). The page does not state the algorithm. The linked source is an iterative droplet erosion, but that was not verified in the fetch. — [repo](https://github.com/SebLague/Hydraulic-Erosion)
- Nicholas McDonald's SimpleHydrology is MIT, C++ (gcc, glm). It is particle-based hydrology that adds momentum and discharge maps, which gives river meandering (January 2023 update), takes an optional seed and drops the earlier flood-fill lake system. SoilMachine is MIT, C++, a layered-sediment geomorphology simulator that the author says "will probably not be done soon". — [SimpleHydrology](https://github.com/weigert/SimpleHydrology); [SoilMachine](https://github.com/weigert/SoilMachine)
- ProbableTrain MapGenerator (city road maps) is LGPL-3.0 (the repo sidebar also lists GPL-3.0), TypeScript. The README does not mention tensor fields, so the algorithm needs confirming from its blog or the Chen 2008 paper. — [repo](https://github.com/ProbableTrain/MapGenerator)
- DeBroglie is MIT, C#, with no GitHub releases (430 commits). The fetch did not mention Tessera or seed determinism. — [repo](https://github.com/BorisTheBrave/DeBroglie)

### Inferences
- Port targets in priority order for a C# project:
  1. mapgen4's elevation, wind, rainfall and river logic (Apache-2.0, easy to port; graph-based, so it also works on a sphere dual mesh per Red Blob's sphere post).
  2. WorldEngine's pipeline order (plates, then noise, then precipitation with rain shadow, then erosion, then Holdridge biomes) as the "causal pipeline" skeleton.
  3. Azgaar for settlement and state placement (after reading the code; the repo page gave no module list).
- Treat Tectonics.js as a reference only: CC-BY-4.0 requires attribution, and a port is a derivative work.
- Avoid copying from ProbableTrain without legal review: LGPL linkage rules do not map cleanly onto a ported C# class. Re-implement from Chen et al. 2008 instead.
- Particle-erosion repos (Lague, SimpleHydrology, SoilMachine) are MIT and usable as references. All are sequential-random-particle algorithms, so they are bit-reproducible only if you control the RNG and the order of operations. See Q3 for why that suits an offline bake, not per-chunk runtime.

### Gaps
- I could not open Azgaar's module code to confirm how its biomes, rivers and burg placement work, and did not confirm its seed determinism.
- No Job Talle or Experilous planet-generator licence was found. Searches returned unrelated results and `Experilous/Planet-Generator` returned 404. Treat both as unverified and exclude them.
- I did not confirm whether `redblobgames/1843-planet-generation` carries a LICENSE file.
- WorldEngine and Tectonics.js last-commit dates were not shown on the pages. I cannot call either maintained.

---

## Q2. How shipped games reconcile seed-based generation with global features (NMS, Star Citizen, Minecraft, Dwarf Fortress, Sir You Are Being Hunted, Dual Universe, Elite, Outerra)

### Takeaway
Shipped seed-driven games either (a) have no truly global features, using per-position noise with domain-warp/derivative tricks so that "erosion-like" structure is local (NMS, Minecraft), or (b) run a global simulation once offline at world creation and store a coarse map (Dwarf Fortress, Star Citizen's hand-authored planet data). For a server that must match client heightfields, the lowest-risk hybrid is: an offline-baked coarse planet map with rivers, climate and plates, plus integer-hash-seeded per-chunk detail noise on top.

### Cited Findings
- Inigo Quilez's "More noise" shows the standard erosion-like trick: accumulate noise derivatives in the fBm loop and divide each octave's contribution by `1.0 + dot(d,d)`, so steep areas get smoothed and gentle slopes keep fine detail. The article links Shadertoy examples (MdX3Rr), and no licence was stated for that code. It also notes the cubic fade has a continuity artefact that the quintic avoids. — [iquilezles.org/articles/morenoise](http://iquilezles.org/articles/morenoise/)
- Derivative-based erosion approximations without simulation also exist in Rune Skovbo Johansen's gist (curl-of-derivative direction for gully channels) and as "Swiss/erosion noise" nodes in tools. These are secondary sources found in search results. — [runevision gist](https://gist.github.com/runevision/c867c458f06284ad4c0f8aa3b974bc59); [PCGEx Swiss noise](https://pcgex.gitbook.io/pcgex/node-library/utilities/noise/noise-swiss-erosion)
- No Man's Sky: Sean Murray's GDC 2017 talk is "Building Worlds Using Math(s)" on the GDC Vault. A secondary DEV Community article says it covers domain warping and filtering. I could not verify the "uber noise" term from any source I opened, so treat "uber noise" as unconfirmed. — [GDC Vault](https://gdcvault.com/play/1024514/Building-Worlds-Using); [DEV Community (secondary)](https://dev.to/dubeykartikay/how-no-mans-sky-creates-18-quintillion-planets-with-just-math-3fgf)
- Minecraft (Java) uses six multi-noise climate parameters (temperature, humidity, continentalness, erosion, depth, weirdness/ridges). Continentalness is higher inland, with low values giving oceans. Higher erosion gives flatter terrain and lower erosion more mountainous terrain, and peaks/valleys contribute more at low erosion. Per a Mojang bug report these biome-source noises are sampled at a different scale than the same-named noises used in terrain. Exact presets must be read from the game's data files for a given version. These are secondary summaries. — [Sponge API](https://jd.spongepowered.org/spongeapi/9.1.0-SNAPSHOT/org/spongepowered/api/world/biome/BiomeAttributes.html); [Minecraft Wiki Terrain](https://minecraft.wiki/w/Terrain); [Mojang MC-239790](https://bugs-legacy.mojang.com/browse/MC-239790); [Custom world generation tutorial](https://minecraft.wiki/w/Tutorial%3ACustom_world_generation)
- A 2025 arXiv paper (N=15 user study) compared four Godot planet generators, including the authors' own "Minecraft-inspired" planet. Its structure is four 2D Perlin layers (continentalness, erosion, peaks and valleys, temperature) remapped by splines, height = continentalness + peaks/valleys, multiplied by inverse erosion, displacing a quadsphere. It generates in real time in Godot with a quadtree LOD, and the longer load times for the complex variant were noted. The paper does not discuss determinism, seeding or tectonics. — [arXiv 2510.24764](https://arxiv.org/html/2510.24764v1)
- Dwarf Fortress: per interviews and fan wikis (secondary), the order is elevation, then rainfall adjusted by rain shadow and orographic precipitation, then biomes, then erosion and rivers carving valleys, then simulated history. The 40d wiki page describes an older version. Tarn Adams wrote "Simulation Principles from Dwarf Fortress" in Game AI Pro (chapter 41), which I did not retrieve. — [Gamasutra Q&A](https://gamasutra.com/design/q-a-dissecting-the-development-of-i-dwarf-fortress-i-with-creator-tarn-adams); [DF wiki 40d World](https://dwarffortresswiki.org/index.php/40d:World); [Game AI Pro ch. 41](https://www.oreilly.com/library/view/game-ai-pro/9781482254792/K23980_C041.xhtml)
- Sir, You Are Being Hunted: Tom Betts's GDC 2014 talk "Creating FPS Open Worlds Using Procedural Techniques" covers terrain, architecture, prop placement and biome definition, and the landscape is generated at the start of each new game. I only saw the session description, not the slides. — [GDC Vault](https://gdcvault.com/play/1020340/contactUs); [Game Developer](https://gamedeveloper.com/design/video-procedurally-generating-the-worlds-of-i-sir-you-are-being-hunted-i-)
- Star Citizen: a CitizenCon-era description says Planet Tech v4 builds terrain from temperature and humidity. The fan wiki describes v5 as a planned update (Alpha 3.9.0 era) with a "point-of-interest generator" fed by v5 datasets. Per the fan wiki, server meshing went live in the 4.0 preview in December 2024, and Pyro (six planets, six moons) shipped with it. I could not retrieve a 2026 source on whether v5 flat-planet changes shipped. — [Star Citizen Tools: Planet Tech V5 search result](https://starcitizen.tools/Planet_Tech_V5); [PC Gamer](https://pcgamer.com/star-citizens-procedurally-generated-planets-showcased-at-citizencon); [PC Gamer UK 2024-25](https://www.pcgamer.com/uk/games/11-years-and-usd750-million-later-star-citizen-now-has-a-new-star-system-and-mmo-scale-server-sizes/)
- Dual Universe: PC Gamer says Novaquark's voxel tech supports editable large structures on a single shard. I found no source on whether its planets come from a server-wide seed or stored voxel data. — [PC Gamer](https://pcgamer.com/dual-universe-dev-diary-shows-off-the-voxel-technology-that-powers-the-game)
- Practitioner guidance on cross-platform determinism (secondary): IEEE 754 float results are not guaranteed identical across CPUs, compilers and optimisation levels. Operation order matters. Software trig is a risk. Recommended: keep the PRNG, hash and noise lattice in integer or fixed-point and convert to float only at the output, hash the master seed with a per-subsystem id, and compare server and client outputs in tests. — [abratabia: seeds and determinism](https://abratabia.com/procedural-generation/seeds-and-determinism.php); [Unity forum: State of Determinism](https://discussions.unity.com/t/state-of-determinism-in-unity/867770); [FixedMathSharp NuGet](https://www.nuget.org/packages/FixedMathSharp/6.0.0)
- The cuberact Godot planet project explicitly keeps a CPU replica of the GPU terrain noise (`terrain_noise.gd`) that must match the GPU shader exactly, using an integer hash, because collision uses the CPU copy. This is a direct example of the dual-implementation determinism problem. — [cuberact repo](https://github.com/cuberact/godot-cuberact-planet-chunked-lod)

### Inferences
- Minecraft's model is the simplest proven pure-function pipeline: every output is a function of (seed, x, z) with no neighbour dependency, so a plain .NET server and Godot client can agree if the noise is integer-hash based.
- Dwarf Fortress's order (elevation, rain shadow, biomes, rivers, history) is the closest published match to the requested causal chain (tectonics, erosion/hydrology, climate, biomes, ore, settlements, interiors). It works because it runs once per world, offline.
- The recommended hybrid, which is my synthesis and not any single source's claim:
  1. Bake a coarse planet map once per world on the server (plates, uplift, a few erosion/hydrology passes, rainfall and rain shadow, biomes, river polylines, settlement sites). Store it as integers or quantised values and ship it to clients as data. Do not regenerate it on the client.
  2. At runtime, use only integer-hash noise (and derivative-damped fBm for erosion-look) to add detail between coarse samples.
  3. Make server walkability read the same coarse data plus the same detail function, and write cross-platform golden-vector tests for the heightfield.
- Derivative-damped fBm mixes fine with this because it is local, but anything involving Math.Sin/Math.Cos, `float` FMA contraction or SIMD reordering is a divergence risk between Godot (possibly GPU) and .NET. The sample code is shader code written in float. Port with explicit control, or in fixed-point or double with golden tests.

### Gaps
- I did not obtain the contents of the NMS 2017 talk (so "uber noise" is unverified), Betts's GDC slides, or the Game AI Pro chapter.
- No primary source on Elite Dangerous or Outerra beyond what the earlier note already cites.
- Dual Universe planet generation was not found.
- No source on whether the Star Citizen planet pipeline bakes offline or generates at runtime.

---

## Q3. Chunk streaming, LOD and threading in Godot 4

### Takeaway
There is no turnkey spherical-planet streaming addon in Godot 4 that is production-proven. The two open-source starting points are small and young (cuberact, MIT, GDScript, 2 commits). Threading rules are clear from the official docs. Generate off the main thread, build nodes off-tree, attach on the main thread.

### Cited Findings
- cuberact "Procedural Planet - Chunked LOD": MIT, Godot 4.6+, GDScript with two GLSL shaders, quadtree chunked LOD on a cube-to-sphere, skirts for cracks, horizon and frustum culling, origin shifting, chunk pooling, triplanar texturing. The repo shows only 2 commits. — [repo](https://github.com/cuberact/godot-cuberact-planet-chunked-lod)
- hoimar/planet-generator: MIT, quadtree LOD patches, tested only with Godot 3.x. — [repo](https://github.com/hoimar/planet-generator); jujedie "Planet Generator" is a Godot 4 GPU/compute-shader planet-data generator whose LOD renderer was not confirmed. — [store listing](https://store.godotengine.org/asset/jujedie/planet-generator/)
- Open World Database (OWDB, DigitallyTailored): listed MIT in the Godot asset library (version 0.6h, Godot 4.4) with an optional multiplayer mode. It chunks and loads scene content based on camera position. One forum user reports it did not show content at runtime on Godot 4.6 and another says it does not use threads. Both are anecdotal. Chunx (SlashScreen) is a separate MIT alpha chunk-streaming plugin. — [OWDB repo](https://github.com/DigitallyTailored/Godot-Open-World-Database); [asset library](https://godotengine.org/asset-library/asset/4166); [Chunx](https://github.com/SlashScreen/chunx)
- Godot's thread-safety doc: the active scene tree is not thread-safe (use `call_deferred`). Building node hierarchies off-tree in a thread is fine, then add the finished chunk on the main thread. Use one thread to load or generate scene data, and do not modify one resource from several threads. Global-scope servers are generally thread-safe, but the rendering and physics servers need their thread-safe options enabled. Instantiating render nodes such as MeshInstance3D off-thread is not thread-safe by default. AStar objects must not be shared across threads. — [Thread-safe APIs](https://docs.godotengine.org/en/stable/tutorials/performance/thread_safe_apis.html)
- WorkerThreadPool: `AddTask` and `AddGroupTask`, every task must be waited for (`WaitForTaskCompletion` / `WaitForGroupTaskCompletion`) or resources leak, and cheap work should not be offloaded. C# example uses `Callable.From<int>(...)`. — [WorkerThreadPool docs](https://docs.godotengine.org/en/stable/classes/class_workerthreadpool.html)
- Godot "Optimizing 3D performance" docs say identical mesh and material instances are batched, which helps clones but not unique outfits. — [Optimizing 3D performance](https://docs.godotengine.org/en/stable/tutorials/performance/optimizing_3d_performance.html)

### Inferences
- Because noise functions must be shared with a plain .NET server, the clean architecture is a pure-C# `Spacemmo.Worldgen`-style library (no Godot types) producing height and splat arrays on `WorkerThreadPool` threads, with the main thread only uploading arrays into `ArrayMesh`/Terrain3D heightmaps. (Terrain3D region details are in the earlier note.) The server calls the same library.
- Do not use GPU noise as the authority for gameplay. Use the cuberact lesson: if both a GPU and a CPU version exist, the CPU/.NET one is the authority and the GPU is visual only, with a golden-vector test between them.

### Gaps
- I did not verify any Godot 4 CDLOD addon. Searches found none that is explicitly CDLOD on a sphere.
- OWDB's real behaviour on Godot 4.7/4.8 is unverified. Do not rely on a single forum report.
- No documented benchmark of generating a chunk on `WorkerThreadPool` in C# was found.

---

## Q4. City and building generation: papers, tools, WFC addons, modular kits and their licences

### Takeaway
No open-source CGA/shape-grammar library in C# was found. The practical, proven path is hand-authored modular kits assembled by a constraint solver (WFC as used by Stålberg) or simple lot-and-grammar code written in-house, with road networks from tensor fields or Parish-Müller style growth. Kenney is clearly CC0. Synty's licence carries a "metaverse" prohibition that needs a written answer before an MMO uses it.

### Cited Findings
- Townscaper (Stålberg): irregular quad grid built from a hex grid split twice then relaxed, a marching-cubes-like step for corner pieces, and WFC (from Bad North) to pick the valid module per cell from neighbours, with hard and soft constraints, module priorities, decorations added afterwards and windows cut by stencil. WFC can fail silently, and larger structures take longer to update. — [Game Developer: How Townscaper works](https://www.gamedeveloper.com/game-platforms/how-townscaper-works-a-story-four-games-in-the-making)
- Stålberg's Bad North WFC talk was at Breda's Everything Procedural Conference 2018 and used handcrafted tilesets for island dioramas. — [80.lv](https://80.lv/articles/using-wave-function-collapse-algorithm-for-dioramas)
- Godot 4 WFC addons: AlexeyBond/godot-constraint-solving (listed MIT, supports TileMapLayer, GridMap and scene tiles; its README says 3D generation for GridMap or multi-layer maps is not yet implemented, so the listing and README disagree), Mazzel's "WFC 2D/3D Generator" (C#, MIT, Godot 4.2, with GridMap support), pietru2004's "Godot WFC generator 2.0" (MIT, Godot 4.1), and CRWTILES (listed Proprietary). — [godot-constraint-solving](https://www.Github.com/AlexeyBond/godot-constraint-solving); [asset 2473](https://godotengine.org/asset-library/asset/2473); [asset 3886 CRWTILES](https://www.godotengine.org/asset-library/asset/3886)
- Müller et al. 2006 "Procedural Modeling of Buildings" introduced CGA Shape as an extension of Wonka et al.'s set grammars ("Instant Architecture", ACM TOG 22(3), 2003). CGA is proprietary in Esri CityEngine. I found only a Brown undergraduate thesis implementing a CGA subset as a Maya plug-in (no licence stated) and Lipp's 2007 TU Wien thesis. — [Müller et al. (PDF)](https://course.ccs.neu.edu/cs5150f13/readings/muller_buildings.pdf); [Brown thesis](https://cs.brown.edu/research/pubs/theses/ugrad/2013/zweig.pdf); [Lipp thesis](https://www.cg.tuwien.ac.at/research/publications/2007/LIPP-2007-CGA/LIPP-2007-CGA-Thesis.pdf); [CityEngine CGA intro](https://doc.arcgis.com/en/cityengine/2019.1/cga/cityengine-cga-introduction.htm)
- Watabou's Medieval Fantasy City Generator: an early version's source is on GitHub (`watabou/TownGeneratorOS`), and an aggregator lists it as GPL-3.0 (I did not open the LICENSE). The developer's FAQ says he keeps code private until finished. A forum reply says the current generator is not open source. — [Watabou FAQ](https://watabou.github.io/faq.html); [aggregator listing](https://awesome.ecosyste.ms/projects/github.com%2Fwatabou%2FTownGeneratorOS)
- Cyberpunk 2077: a 2019 pre-release statement said Night City was hand-built with no procedural elements. A GDC Vault session "Building Night City: The Technology" exists, but its contents were not retrieved. The Matrix Awakens city used a Houdini-based workflow (SideFX talk). — [80.lv](https://80.lv/articles/interview-how-cyberpunk-2077-s-night-city-was-built-almost-entirely-by-hand/); [GDC Vault](https://gdcvault.com/play/1028981/Building-Night-City-The-Technology); [SideFX Matrix Awakens](https://www.sidefx.com/ja/learn/talks/the-matrix-awakens-generating-a-world/)
- Kenney: "all game assets on the asset pages are public domain licensed (CC0)", commercial use allowed and no attribution required. Quaternius is described as CC0 (one guide says you may not resell the raw assets), and KayKit is described inconsistently (CC0 for the free packs, paid expansions), so check each pack. — [Kenney support](https://kenney.nl/support); [licenseorg Quaternius (secondary)](https://licenseorg.com/guide/3d-assets/quaternius)
- Synty: its FAQ allows commercial games and bars resale of edited assets, and says "creation of content for Metaverse-related projects and products is prohibited". A third-party guide says metaverse products need a custom licence. Neither defines "metaverse". I did not read the EULA text. — [Synty FAQ](https://syntystore.com/community/faq); [Synty licences overview](https://syntystore.com/pages/licences-overview)

### Inferences
- "Distinct architectural languages" is best built by authoring one small kit per style (a dozen to thirty modules with socket/adjacency rules) and letting WFC or a plain grammar assemble them. Both Townscaper and Bad North succeed because the module set is small and hand-tuned. WFC failure handling (contradictions) must be designed in, since the article reports silent failure.
- DeBroglie (MIT, C#) can run on the plain .NET server for city layout and be shared with the client, but the earlier note's finding that it has no releases still stands, so vendor it. Determinism with a seed was not confirmed by any source.
- Synty-style kits are a licence risk for an MMO until Synty confirms in writing. Prefer CC0 kits (Kenney) as seeds or commission your own modules.

### Gaps
- I did not retrieve the Parish and Müller 2001 paper or the Chen et al. 2008 tensor-field paper directly, nor confirm that ProbableTrain uses tensor fields.
- Kitbash3D terms: the licence page returned 404, so nothing is verified. Treat as unknown.
- No open-source CGA shape-grammar engine was found for C# or Godot.
- Specific Kenney/KayKit sci-fi kit names were not confirmed in this round.
- Shadows of Doubt interiors are covered in the earlier note and were not re-researched. Spider-Man (Insomniac) procedural city material was not found.
- Citygen was not researched.

---

## Q5. Shipped layered gear without clipping (WoW, GW2, Star Citizen, Fallout, others)

### Takeaway
The shipped answer is not geometry avoidance but hiding. A skeleton-sharing body mesh is split into regions (geosets in WoW, biped slots in Fallout), and equipment turns regions off and gear meshes on, with per-slot conflict rules and under/over layers. Weight-class fit (GW2) is solved by re-authoring per body type, and the community reports that clipping persists anyway.

### Cited Findings
- WoW geosets: character meshes contain every hairstyle, armour piece and accessory variant, and the client enables the matching geosets and disables the rest. A geoset ID is a 2-digit group plus 2-digit variant (for example 05xx boots, 13xx robe, 22xx torso, 28xx upper arm, 30xx legs replace, 31xx feet replace). Some IDs such as 701 "do not exist in any skin files", and the game references them so that nothing in that group draws. Skin textures are composed from layers (base type 1; overlays types 6, 8, 10, 19-22, 24). The wiki page does not explain how equipment drives geosets (it defers to ItemDisplayInfo). — [WoWDev: Character Customization](https://wowdev.wiki/Character_Customization); [WoWDev: M2 texture types](https://wowdev.wiki/M2)
- Fallout 4/Creation Kit (secondary, not Fallout 76): slots are a fixed set of biped objects with [U] under-armour and [A] over-armour variants. Items covering the same parts are mutually exclusive. Slot 33 (BODY) used for a coat hides the body below the neck, a known failure mode. Modders note you cannot add new biped slots, and layering a coat over armour is the worst clipping case. — [CK Biped Slots](https://falloutck.uesp.net/wiki/Biped_Slots); [Nexus forum](https://forums.nexusmods.com/topic/8502318-trying-to-make-a-dang-coat)
- Star Citizen: the fan wiki's armour set tables show separate Undersuit, Helmet, Core, Backpack, Arms and Legs slots, with undersuits described as a base layer compatible with many armour sets. I found no developer statement on clipping or body hiding. — [A23 Helmet (wiki)](https://starcitizen.tools/A23_Helmet_Woodland); [GCD-Army Undersuit](https://starcitizen.tools/GCD-Army_Undersuit)
- GW2 (secondary, player forums): clipping complaints persist across light, medium and heavy and across races (charr, asura). One forum reply says cross-weight wearing "requires re-rigging" each weight class per piece. Devs said new legendary armours would fit every race. Patch notes mention individual clip fixes such as medium armour with charr tails. — [GW2 forum: weight restriction thread](https://en-forum.guildwars2.com/topic/101483-armor-weight-restriction-removal-thoughts/); [GW2 wiki: Game updates/2017-05-16](https://wiki.guildwars2.com/wiki/Game_updates/2017-05-16)
- Previously cited (earlier note, not repeated): inZOI's "masking system" with covering regions that hide lower layers.

### Inferences
- A 17-slot system is workable by combining three rules from the cited evidence: (1) each slot is declared with the body regions it hides (WoW geosets and Fallout biped slots are the evidence), (2) each slot has a layer (under/over, per Fallout [U]/[A] and Star Citizen's undersuit/core split), (3) a slot-conflict matrix is data, not code. Generate the matrix and the hidden-region masks at content-build time.
- The cheapest way to avoid clipping on outer layers is to author them against a fixed "inflated" shell of the layer beneath (size-class or push-out margin). That is my synthesis, since no shipped developer talk was found documenting it for these games.
- Choose a single body skeleton and a small number of body types. GW2's reported rework cost grows with each weight-class and race combination.

### Gaps
- I found no FFXIV, ESO, Star Wars Galaxies, Destiny, Warframe, Starfield or Tarkov documentation on layered gear and clipping. Searches returned only GW2 and Fallout material.
- No GDC talk or developer post on Star Citizen's layered armour clipping.
- WoW's armour-to-geoset mapping (ItemDisplayInfo) was not fetched.
- Fallout 76 specifically was not found (Fallout 4 material is by analogy).

---

## Q6. Godot 4 specifics for modular skinned equipment, cloaks and crowd cost

### Takeaway
Godot supports several MeshInstance3D nodes bound to one Skeleton3D via a `skeleton` NodePath and a Skin, but I found no authoritative recipe for assigning this at runtime, and no measured Godot benchmark for merging outfit meshes. For capes, SpringBoneSimulator3D (documented in the 4.8 docs) is the practical bone-chain option, and SoftBody3D is possible but heavier.

### Cited Findings
- MeshInstance3D exposes `skeleton` (NodePath to the Skeleton3D) and `skin` properties, plus `get_skin_reference()`. In Godot 4.6 the default for the skeleton path changed, and the old behaviour returns if `animation/compatibility/default_parent_skeleton_in_mesh_instance_3d` is enabled. `bake_mesh_from_current_skeleton_pose()` stalls the RenderingServer and drops blend shapes and materials. — [MeshInstance3D docs](https://docs.godotengine.org/en/stable/classes/class_meshinstance3d.html)
- A Godot 4.4 forum thread on assigning a Skeleton3D to a MeshInstance3D at runtime ended without a solution (users reported errors with `set_skeleton_path`; suggestions were bone attachments instead). — [Forum thread](https://forum.godotengine.org/t/gdscript-how-to-assign-a-skeleton3d-to-a-meshinstance3d/119829)
- Official retargeting docs: animations cannot be shared between skeletons by bone name alone, because bone rest poses must match, and accessories may stop animating depending on import options (the Unique Node option helps). — [Retargeting 3D skeletons](https://docs.godotengine.org/en/stable/tutorials/assets_pipeline/retargeting_3d_skeletons.html)
- Forum thread "Managing scalability of skeleton, animation and outfits": two approaches are weighed (one GLB per outfit, bound to the skeleton in Blender, or one GLB with all outfits toggled as MeshInstance3D nodes, where unused outfits still cost VRAM). The only reply covers splitting GLBs in-editor. The runtime-attach question went unanswered. — [Forum](https://forum.godotengine.org/t/managing-scalability-of-skeleton-animation-and-outfits-for-3d-characters-from-blender-to-godot/130681)
- Crowd cost (forum anecdotes, Godot 4.5/4.6): one user reports over 50 animated characters on screen, rising to over 200 after disabling the AnimationPlayer on off-screen units, and states Godot has no skeleton culling. A 190K-triangle skinned model ran slower than a 19K-triangle version. Same-mesh-and-material instances batch, but unique outfits do not. — [Forum: crowd performance](https://forum.godotengine.org/t/performance-of-crowds-of-animated-rigged-characters-in-3d/130409)
- SpringBoneSimulator3D (a SkeletonModifier3D) animates hair, cloth and tails by inertia and tries to return bones to the original pose. It has child SpringBoneCollision3D colliders independent of PhysicsServer3D. Limits: no branched chains, scaled simulators misbehave, nonzero gravity or zero stiffness prevents returning to pose, and twisting forces are ignored. The page I fetched is the 4.8 documentation and does not state when it was added (the earlier note says 4.5). — [SpringBoneSimulator3D docs](https://docs.godotengine.org/en/stable/classes/class_springbonesimulator3d.html)
- SoftBody3D is for cloth and elastic objects. Points can be pinned and attached to a Node3D through `attachment_path`. The docs recommend Jolt over GodotPhysics, and note `simulation_precision` (default 5) trades cost for quality. The page does not discuss skinning. — [SoftBody3D docs](https://docs.godotengine.org/en/stable/classes/class_softbody3d.html)

### Inferences
- For a networked game with hundreds of visible characters, server-authoritative gameplay should never depend on SpringBone or SoftBody (client-only visuals). Capes via SpringBoneSimulator3D on 3 to 6 bone chains are the lowest-cost choice. SoftBody3D is likely too expensive for crowds (not benchmarked here).
- The reliable runtime recipe, given no documented runtime-assignment recipe: pre-bind every equipment mesh to the shared skeleton in Blender and import, then at runtime instantiate the equipment scene as a child of the skeleton and toggle visibility. Verify that the 4.6 default-skeleton-path change does not break it.
- Equip-time mesh merging is an optimisation to test only after profiling (no Godot evidence either way).

### Gaps
- No measured Godot 4.7/4.8 benchmark of N skinned MeshInstance3D per character times hundreds of characters.
- No official statement of runtime skin or skeleton rebinding best practice.
- No open-source Godot 4 modular-character project beyond those in the earlier note was found in this round (licence and status unknown).
- Skinned-mesh LOD in Godot was not confirmed beyond a forum anecdote.

---

## Q7. Creature pipelines (NMS, Spore, Rosen, Rain World) and fallbacks

### Takeaway
The proven shipped approach is authored skeleton templates plus randomly varied parts and size-adaptive animation (NMS), or morphology-independent authored animation solved by IK at runtime (Spore). Both rely on authored art and an IK retarget layer, not metaball/SDF meshing. For a small team, a handful of body-plan templates with part swapping and bone scaling is the supported path.

### Cited Findings
- No Man's Sky creatures (Game Informer, Dec 2014, from Hello Games art director Grant Duncan): in-house procedural tools; "real-world skeletal templates" called blueprints, flexible enough that a chicken and a T-rex share a foundation; random values vary fins, colours, textures and head shapes; a tagging system links appearance to behaviour; an animation system adjusts movement to each creature's values, so there is no per-creature rig, and a template animation adapts to size. This is a 2014 pre-release article. — [Game Informer](https://gameinformer.com/b/features/archive/2014/12/24/a-look-at-no-mans-skys-creature-features)
- Duncan's GDC 2015 talk on procedural art is the closest conference source, and I could not confirm it covers animation in depth. — [Game Developer coverage](https://gamedeveloper.com/production/video-learning-to-love-procedural-art-while-making-i-no-man-s-sky-i-)
- Spore (Hecker et al., SIGGRAPH 2008, ACM TOG 27(3)): animators author in familiar posing and key-framing tools, and at runtime the motion yields body-dependent pose constraints fed to an inverse-kinematics solver. A final draft and videos are on Hecker's site, which was down when I tried to fetch it. — [ACM DOI](https://doi.org/10.1145%2f1360612.1360626); [Hecker's page](https://chrishecker.com/Real-time_Motion_Retargeting_to_Highly_Varied_User-Created_Morphologies); [CGW summary](https://www.cgw.com/Press-Center/Siggraph/2008/Spore-Experts-Share-Animation-Techniques-at-SIGG.aspx)
- David Rosen (Wolfire), GDC 2014 Animation Bootcamp: simple procedural techniques for fluid animation from very few keyframes (Overgrowth, Receiver, Black Shades), free video on the GDC Vault. Community posts say Overgrowth blends procedural with keyed poses. I did not watch it. — [GDC Vault 1020583](https://www.gdcvault.com/play/1020583/Advanced-Animation-with); [GDC Vault 1020049](https://gdcvault.com/play/1020049/Animation-Bootcamp-An-Indie-Approach)
- Quaternius and Kenney packs are described as CC0 (see Q4), but no specific "animated animals" pack was confirmed in this round. — [licenseorg Quaternius (secondary)](https://licenseorg.com/guide/3d-assets/quaternius)

### Inferences
- A small team can follow the NMS pattern: perhaps 4 to 6 body plans (biped, quadruped, hexapod/arthropod, serpent, flier, swimmer), each with one authored rig and animation set, 3 to 5 swappable part slots (head, limbs, tail, back features) and a per-creature scale profile applied to bones. Foot-planting uses IK (Godot's modifiers from the earlier note) in the Spore manner.
- Metaball/SDF creature meshing has no shipped-game evidence in my sources, so I would not choose it.
- Species traits driven by climate/biome parameters (the "ecology" layer) can reuse the same climate fields (temperature, humidity) that choose biomes (Q2). NMS's tag system (appearance to behaviour) is the one cited design.

### Gaps
- No primary GDC source on NMS creature animation was retrieved. The Rain World GDC 2016 talk was not re-researched (already in the earlier note).
- I did not research open-source Godot 4 procedural walker demos (licences), boids or flying creatures, Dwarf Fortress creature raws, "Ecosystem" or "Species: ALRE", or CC0 animated-animal packs by name.
- Hecker's own page was down, so the Spore technique rests on the ACM abstract as quoted by search.

---

## Cross-cutting implications for a .NET server that must match the client heightfield

### Takeaway
Treat the heightfield as data and integer-hash functions, owned by a shared pure-C# library. Never as GPU or engine output.

### Cited Findings
- Float determinism warnings and mitigations are in Q2 (secondary sources). The cuberact project is the concrete Godot example where the GPU and CPU noise must match for collision (Q2/Q3). Godot's thread rules are in Q3.

### Inferences
- Concretely: shared netstandard/net8 library for noise, hashing and climate. No `Math.Sin/Cos/Pow` on the authority path, or use tabulated or fixed-point versions. Golden test vectors over (seed, x, z) checked on every platform in CI. A baked coarse map with integer fields for global features. All numbers are my recommendations from the above evidence, not tested.

### Gaps
- I found no authoritative .NET statement on cross-platform `double` determinism between server (x64 Linux) and clients (possibly ARM or Windows). The sources are blogs and forums. Treat this as a test to run, not a settled fact.
