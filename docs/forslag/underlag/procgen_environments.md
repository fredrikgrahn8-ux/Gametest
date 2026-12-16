# Procedural generation of environments for a Godot 4 C# sci-fi MMO (as of 2026-12-16)

Method note: ~14 tool calls; web search is US-only and returned thin snippets. Several items (Zylann C# status, HTerrain/MTerrain, Open World Database, Red Blob/Tectonics.js/WorldEngine/Sebastian Lague, Houdini/World Machine pricing, SpeedTree pricing, space-colonization libs, WFC Godot addons, Daggerfall Unity, Sir You Are Being Hunted, Dual Universe, Star Citizen) were NOT verified and are listed under Gaps. Where I add background knowledge from memory it is marked "(unverified, from memory)". Release dates on GitHub fetches came without years; treat as probably 2025/2026 and verify.

## Terrain in Godot 4 (Terrain3D, godot_voxel, HTerrain, MTerrain, large world coordinates)

### Takeaway
Terrain3D (C++ GDExtension, MIT per my memory, unverified) is the mature heightmap-terrain addon and now ships C# bindings, but it is a client-side renderer: it cannot run in a plain .NET server, so the server must generate the same heightfield with its own pure-C# code and Terrain3D should only be fed the result. Terrain3D's documented max world is 65.5 x 65.5 km (extendable up to 100x with vertex_spacing), double precision requires building Godot AND Terrain3D from source, and it is a flat-heightmap system (not a spherical planet). godot_voxel is MIT and supports Transvoxel LOD smooth/blocky editable terrain but has no multiplayer sync and is a C++ module/extension (not usable server-side without Godot).

### Cited Findings
- Terrain3D latest stable found: v1.1.0 (released "30 Oct", year not shown; RC1 on 17 Oct), supports Godot 4.5 to 4.8+; features listed: C# bindings, ocean mesh, texture height displacement, AO texture support, improved web/mobile support, slope colorizer, contour shader, region rendering limit in Terrain3DMaterial. — [GitHub releases](https://github.com/TokisanGames/Terrain3D/releases)
- Terrain3D v1.0.2-stable (19 May) supported Godot 4.4 to 4.7; v1.0 announced ~April 2025. — [GitHub releases](https://github.com/TokisanGames/Terrain3D/releases); [Digital Production, 1 Apr 2025](https://digitalproduction.com/2025/04/01/terrain3d-1-0-godots-landscape-tool-levels-up.md)
- Terrain3D project status page (search snippet) says GDScript, C++, C# all work. v1.1.0 release notes list "C# bindings" explicitly. — [Project status](https://terrain3d.readthedocs.io/en/latest/docs/project_status.html) (direct fetch 404'd; from search summary only)
- Terrain3D max world size: "currently supports a maximum world size of 65.5x65.5km"; `vertex_spacing` can expand up to 100x; regions can be placed around origin with own meshes/shader terrain beyond that. — [Terrain3D double precision doc](https://terrain3d.readthedocs.io/en/latest/docs/double_precision.html)
- Terrain3D double precision: single-precision Godot breaks down ~10k-40k m from origin; both Godot and Terrain3D must be built from source with double-precision flags; shaders do not support double precision (camera/model matrices emulated automatically); the doc does not mention C#. — [same doc](https://terrain3d.readthedocs.io/en/latest/docs/double_precision.html)
- Godot large world coordinates: enabled via SCons `precision=double` for editor and export templates; binaries get a .double suffix; performance/memory penalty; GDExtensions must be rebuilt (incompatible API, `REAL_T_IS_DOUBLE`); server and clients must use same build type; 2D rendering does not benefit; shader world-space math remains single precision. — [Godot docs LWC](https://docs.godotengine.org/en/stable/tutorials/physics/large_world_coordinates.html); [Godot article on emulating double precision](https://godotengine.org/article/emulating-double-precision-gpu-render-large-worlds)
- godot_voxel (Zylann): MIT; Godot 4; editable 3D terrain with overhangs/tunnels, chunked meshes, Godot physics, infinite terrain via chunk paging, streamed voxel data with custom generators, blocky and smooth (Transvoxel LOD) terrain, 8/16-bit storage, foliage/decoration instancing; "Multiplayer synchronization" only a roadmap item; CI badges include Mono and GDExtension builds; ~5,059 commits, 252 open issues; non-profit volunteer project. — [GitHub](https://github.com/Zylann/godot_voxel)
- godot_voxel follows Godot's version numbers with no separate release schedule; users typically use prebuilt custom Godot binaries; Mono builds exist on GitHub Actions. — [Voxel Tools docs](https://voxel-tools.readthedocs.io/en/latest/getting_the_module/)
- Godot .NET: GodotSharp NuGet latest stable seen 4.7.2; Godot 4.8 in beta/RC per one source and "stable 10 Dec 2026" per a Wikipedia snapshot — sources conflict, verify. — [NuGet GodotSharp](https://packages.nuget.org/packages/GodotSharp/); [Wikipedia](https://en.wikipedia.org/wiki/Godot_(game_engine))
- godot-dotnet (new bindings) is still a work in progress and unstable; a "C# GDExtension Bindgen" addon (Godot 4.4+) generates C# wrappers for GDExtension classes from ClassDB. — [godot-dotnet](https://www.github.com/raulsntos/godot-dotnet); [Bindgen asset](https://godotengine.org/asset-library/asset/edit/17235)

### Inferences
- Because Terrain3D and godot_voxel are native Godot code, the server-side "same heightfield from same seed" requirement means: write the heightfield function in a pure netstandard/.NET library (shared by client and server), and push baked heightmaps/regions into Terrain3D (via its data API) on the client. Terrain3D is then only a renderer/collision/instancer.
- 65.5 km per side is small for planets; spherical planets need either a cube-sphere chunked-LOD system you write/adopt, or Terrain3D used only for a local patch around the player around a re-based floating origin. No cited Godot addon was found for spherical planet terrain (gap).
- Double precision Godot + C# + GDExtension means building the engine, godot-cpp bindings and Terrain3D yourself: heavy for a small team. Alternative: keep Godot single precision and do floating origin / local frames in game code with `double` in domain logic (server and client logic in pure C#).
- godot_voxel is attractive for diggable/player-modifiable terrain, but lack of multiplayer sync and server-side usage means deltas must be your own layer.

### Gaps
- Zylann godot_voxel latest release/date, official C# usage status (only inferred via ClassDB/reflection), and Voxel Tools runtime multiplayer approaches: not verified.
- HTerrain (Zylann, GDScript) and MTerrain status/licenses: search returned nothing.
- Terrain3D runtime editing API specifics (Terrain3DData.set_height etc.), region size options (my memory: 64..2048), license text, streaming from disk: not verified from sources.
- Other clipmap/quadtree/spherical planet addons for Godot 4: not found.

## Noise, erosion, tectonics, hydrology; offline vs runtime generation

### Takeaway
FastNoiseLite (MIT, C# single-file port) is the simplest noise library that runs identically in Godot and plain .NET; FastNoise2 has C# bindings via native libraries (usable in .NET but native = deployment burden and possible cross-platform float differences). Tectonics and erosion references exist mostly as academic papers; no turnkey .NET library was verified. For determinism, runtime-from-seed with pure managed integer/fixed-point-careful code is the standard approach (NMS, Valheim); offline baking is a fallback for expensive stages.

### Cited Findings
- FastNoiseLite: MIT license, C# listed first among supported languages; project states it focuses on high performance while avoiding platform/language specific features; no explicit cross-platform bit-determinism claim; no releases/NuGet on the repo page (single-file drop-in). — [Auburn/FastNoiseLite](https://github.com/Auburn/FastNoiseLite)
- FastNoise2 (Auburn): MIT per badge; SIMD, node-graph; C# via Auburn/FastNoise2Bindings and NuGet packages AlvorKit.FastNoise2 1.1.1.4 / AlvorKit.FastNoise2.Native 1.1.1.9 (native binaries). — [NuGet AlvorKit.FastNoise2](https://www.nuget.org/packages/AlvorKit.FastNoise2/); [Auburn/FastNoise2](https://github.com/Auburn/FastNoise2)
- Other .NET noise packages exist: DotnetNoise, NoiseDotNet 1.0.2, VL.FastNoiseLite (MIT wrapper). — [NuGet NoiseDotNet](https://www.nuget.org/packages/noisedotnet)
- Gaea (BenjaTK fork / gaea-godot/gaea) 2.0 is a node-graph generator for Godot 4.4, "early development" on the 2.0 branch; license, runtime generation and C# not stated on page. — [Gaea fork](https://github.com/BenjaTK/Gaea)
- Academic: Cordonnier et al. 2016 couples tectonic uplift with stream power erosion for large-scale terrain; Cortial et al. 2019 "Procedural Tectonic Planets" (EG 2019) approximates plate subduction/collision on planets. — [Eurographics 2019](https://diglib.eg.org/items/d7b74043-dcb2-4b18-b128-5ec43b73548d/full); [Cordonnier 2016 PDF](https://www.cs.purdue.edu/homes/bbenes/papers/Cordonier16CGF.pdf); [Cordonnier 2018 PDF](https://www.cs.purdue.edu/homes/bbenes/papers/Cordonnier18TVCG.pdf)
- A gamedev.net dev blog applies Mei et al. 2007 GPU hydraulic erosion hierarchically across LOD tiles for planet-scale erosion. — [gamedev.net blog](https://turbo.gamedev.net/blogs/entry/2275217-real-time-planet-scale-erosion)
- No Man's Sky: GDC talk "Continuous World Generation in No Man's Sky" (Innes McKendrick) covers voxel generation, polygonization, texturing, population, in real time; Sean Murray GDC 2017 "Building Worlds Using Math(s)". — [GDC Vault](https://gdcvault.com/play/1024265/); [Game Developer](https://gamedeveloper.com/programming/video-how-continuous-world-generation-works-in-i-no-man-s-sky-i-)
- Elite Dangerous: Stellar Forge generates stars/planets from physics-like rules and some hand-typed real data (Braben: ~160,000 worlds typed in); Odyssey rebuilt planets. — [80.lv](https://80.lv/articles/generating-the-universe-in-elite-dangerous/); [PC Gamer](https://www.pcgamer.com/au/heres-how-frontier-rebuilt-a-galaxys-worth-of-planets-for-elite-dangerous-odyssey/)
- Valheim: community sources describe seeded Perlin-noise sampling per biome with seed-derived offsets; generation can change between versions (a seed is not stable across patches). — [Gamepressure](https://www.gamepressure.com/valheim/world-how-is-it-generated/zfe2ce); [valheim-map.world](https://valheim-map.world/about.html)
- Outerra: real elevation data refined by fractal algorithms to centimeter detail, also fully fractal planets possible. — [PC Gamer](https://pcgamer.com/outerra-engine-renders-entire-planets)

### Inferences
- Valheim's note (seed output drifts between code versions) implies: version the generator and pin it by algorithm version number in the world record, and keep it pure integer-hash + double math in a shared library.
- Sebastian Lague droplet erosion is easy to port to C# and deterministic if single-threaded with a seeded RNG, but is per-tile and sequential; erosion across tile borders needs a coarse-to-fine scheme or a baked low-res base. A pragmatic "causal" pipeline: coarse global stage (plates -> uplift -> stream-power/hydrology on a coarse grid, run once per planet on server and cached/baked), then runtime detail noise on top (as Outerra/NMS do: coarse authoritative data plus fractal refinement).
- Bit-identical float results between client and server: use managed `double`, avoid SIMD/native noise (FastNoise2) for authoritative data; client may use fancier visuals as long as server only needs height/walkability within tolerance.

### Gaps
- Red Blob Games articles (polygon/planet map generation, noise), Tectonics.js, WorldEngine, Sebastian Lague erosion repo license, Mei 2007 paper link, "Fast hydraulic erosion on GPU": not retrieved (search tool did not return them).
- Gaea 1.x/2.x license, World Machine / Houdini (Indie) pricing and licensing: not verified.
- Star Citizen planet tech, Dual Universe voxel planets, Daggerfall Unity, Sir You Are Being Hunted: no sources retrieved.
- LibNoise.NET status: not checked.

## Vegetation (trees, scattering, impostors, grass)

### Takeaway
Godot-side tree generation addons exist (Tree3D, Cosmo Tree Gen, EZ-Tree Godot port); for scattering, ProtonScatter (MIT) is most common but reported slow at scale, Spatial Gardener needs a patch for 4.6, and Terrain3D has its own instancer. Octahedral impostors addon is old/WIP.

### Cited Findings
- ProtonScatter (HungryProton): MIT, rewritten for Godot 4, modifier stack of placement rules; asset library lists 4.1; a forum user reported poor performance; repo mirrored on Codeberg. — [GitHub scatter](https://www.github.com/HungryProton/scatter); [Godot forum 4.6 scatter thread](https://forum.godotengine.org/t/mesh-scatter-paint-tools-for-godot-4-6/135963)
- Spatial Gardener 1.3.3 (Godot 4.2.2, 2024-05-21); works in 4.6 only after a community patch per forum. — [GitHub releases](https://www.github.com/dreadpon/godot_spatial_gardener/releases); [forum](https://forum.godotengine.org/t/mesh-scatter-paint-tools-for-godot-4-6/135963)
- EZ-Tree (dgreenheck): free open-source browser tree generator (Three.js), Godot port exists; license reported as MIT by most sources but one article says Apache 2.0 — conflict, check repo LICENSE. — [GitHub ez-tree](https://github.com/dgreenheck/ez-tree); [Godot port](https://store.godotengine.org/asset/leomclaughlin4/ez-tree-godot-port/); [Digital Production](https://digitalproduction.com/2025/05/07/ez-tree-your-next-trees-just-a-click-away/)
- Tree3D procedural tree addon for Godot (asset library 3141); Cosmo Tree Gen (bakes billboard/octahedral impostor as last LOD); SIsilicon Godot-Octahedral-Impostors (WIP, version support unconfirmed). — [Tree3D](https://gamefromscratch.com/tree3d-procedural-tree-add-on-for-godot/); [Cosmo Tree Gen](https://store.godotengine.org/asset/cosmonaut-frog/cosmo-tree-gen/); [Octahedral](https://github.com/SIsilicon/Godot-Octahedral-Impostors)
- godot_voxel includes a foliage/decoration instancing system; forum mentions Godot 4.7 built-in mesh painting (unverified detail). — [godot_voxel](https://github.com/Zylann/godot_voxel); [forum](https://forum.godotengine.org/t/mesh-scatter-paint-tools-for-godot-4-6/135963)

### Inferences
- For per-biome vegetation on a deterministic server-agnostic basis: place trees by deterministic hash-based Poisson/blue-noise sampling per chunk in shared C# (so the server knows tree footprints if needed), render via MultiMesh/Terrain3D instancer on client. Editor-time scatter addons (ProtonScatter, Spatial Gardener) are authoring tools, not runtime-from-seed systems.
- Tree meshes: generate a handful of variants per biome offline (EZ-Tree/Tree3D), bake LODs/impostors, reuse.

### Gaps
- SpeedTree pricing/licensing, proctree.js, Sapling, Tree It, space-colonization C# libraries, Terrain3D instancer details, grass shader options: not verified.

## Procedural cities and buildings; WFC

### Takeaway
No mature Godot 4 megacity/building-generator addon was found. Best building blocks are algorithmic references (Shadows of Doubt hierarchy, Townscaper/Bad North WFC talks, ProbableTrain tensor-field-style road generator) plus DeBroglie (MIT, C#, runs in plain .NET) for WFC. Expect to write a lot of district/block/lot logic yourself, in a shared C# library.

### Cited Findings
- DeBroglie (BorisTheBrave): MIT, C# WFC library with overlapped model, non-local constraints, backtracking, 2D tiles, hexes and 3D voxels; no GitHub releases or NuGet listed on repo page (430 commits); target framework not stated. — [GitHub DeBroglie](https://github.com/BorisTheBrave/DeBroglie); [docs](https://boristhebrave.github.io/DeBroglie)
- CityCrafter3D: Godot 4 3D city generator on slot-based grid with noise/random district types, updated to Godot 4.5, MIT (per search summary; itch.io product, verify). — [itch.io](https://immaculate-lift-studio.itch.io/citycrafter3d-for-godot-4)
- Other: godot-watabou-city (imports Watabou JSON), Godot Road Generator (TheDuckCow, roads), Home Builder (C# manual building plugin), citygen-godot (t-mw). — [asset 1720](https://godotengine.org/asset-library/asset/1720); [road generator](https://github.com/TheDuckCow/godot-road-generator); [citygen-godot](https://github.com/t-mw/citygen-godot)
- Shadows of Doubt hierarchy: City > District > Block > Building > Floor > Address > Room > Tile (devblog #13, procedural interiors). — [ColePowered devblog](https://colepowered.com/2019/02/)
- Townscaper: concept explained in Game Developer interview with Oskar Stalberg; Bad North used WFC (Stalberg's talk); Townscaper's behaviour differs from typical WFC. — [Game Developer](https://www.gamedeveloper.com/game-platforms/how-townscaper-works-a-story-four-games-in-the-making); [80.lv](https://80.lv/articles/using-the-wave-function-collapse-algorithm-for-infinite-procedural-cities)
- ProbableTrain City Generator: grid-style city map generator with algorithm overview devlog (tensor fields not confirmed in my results; from memory it is tensor-field based, unverified). — [Algorithm overview](https://probabletrain.itch.io/city-generator/devlog/140896/algorithm-overview)
- Parish & Müller, CityEngine (proprietary Esri): not retrieved.

### Inferences
- A megacity pipeline districts -> blocks -> lots -> buildings maps cleanly onto the Shadows of Doubt hierarchy; the server only needs footprints/lot polygons (cheap geometry), clients expand into meshes with shape grammar or WFC in a shared library.
- DeBroglie suits modular kit assembly/interiors (grid-based) and runs in plain .NET; license is permissive. Seed-determinism depends on its RNG usage — must be tested server vs. client.
- Player-built modular structures in five styles: a kit-of-parts with socket constraints (WFC-style adjacency rules) is the proven approach; no addon found.

### Gaps
- Godot-specific WFC addons, Tessera licensing (paid Unity asset, from memory), Houdini building generators, Cyberpunk-style kit articles, Parish & Müller paper, tensor-field road references (Chen et al. 2008): not verified.

## Chunk streaming, persistence of player modifications, threading, reference projects

### Takeaway
Little verified evidence was found: godot_voxel offers streamed edit-able data with its own save streams, and Terrain3D has region files, but neither provides multiplayer-aware delta persistence; plan the delta layer yourself (sparse per-chunk overrides on top of the seeded base).

### Cited Findings
- godot_voxel: streamed voxel data, chunk paging, editable terrain; multiplayer sync is a roadmap item only. — [GitHub](https://github.com/Zylann/godot_voxel)
- Terrain3D uses regions with a "region rendering limit" setting and a 65.5 km size cap. — [releases](https://github.com/TokisanGames/Terrain3D/releases); [doc](https://terrain3d.readthedocs.io/en/latest/docs/double_precision.html)

### Inferences
- Safe pattern: base = f(seed, version); delta = sparse list of (chunk, edit-op) stored in the server DB and replayed on client chunk load. Both sides apply base then deltas.

### Gaps
- Open World Database addon, "Chunk Manager" addons, Godot 4 C# threading guidance (WorkerThreadPool, thread-safety of SceneTree), open-source procedural planet projects in Godot 4 worth studying: searches returned nothing relevant; not verified.
