# Procedural generation of objects and materials for a Godot 4 C# game (state as of 2026-12-16)

Method note: about 14 tool calls, mostly standard web searches whose results were thin. Many items below were NOT verified (licenses, versions, dates) and are listed under Gaps, with "from training memory, unverified" where I mention them. The report writer should treat Gaps items as leads, not facts.

## 1. Runtime mesh generation in Godot 4 (SurfaceTool/ArrayMesh, threading, CSG, LOD)

### Takeaway
Build vertex arrays on worker threads and create the Mesh/collision on the main thread; the official docs say ArrayMesh is slightly faster than SurfaceTool. CSG is documented as editor/prototyping-oriented and Manifold-based since 4.4, with no benchmark numbers found. Automatic LOD is documented only as an import-time feature; runtime LOD via `ImporterMesh.generate_lods()` has an unresolved bug report on 4.4.

### Cited Findings
- Official docs: using an ArrayMesh is slightly faster than using a SurfaceTool, but the API is more challenging. SurfaceTool keeps helpers such as generate_normals() and index(). — [Godot procedural geometry docs](https://docs.godotengine.org/en/4.7/tutorials/3d/procedural_geometry/index.html) (as summarized by search; the 4.7 docs page exists)
- Forum consensus: generate chunks on a thread, add MeshInstances / collision shapes on the main thread. Generate the PackedVector3Array of collision triangles in the background, then build the shape on the main thread. — [Godot forum: SurfaceTool thread safety in Godot 4](https://forum.godotengine.org/t/is-surfacetool-thread-safe-in-godot-4/3812); [Stutters generating terrain collision on separate thread](https://forum.godotengine.org/t/stutters-generating-terrain-collision-on-separate-thread/137983)
- One C# voxel developer reported crashes calling SurfaceTool.commit() on a worker thread; moving commit to the main thread fixed it at about 2 ms per chunk. Single anecdote, unconfirmed. — [Godot forum: Running surface tools from thread](https://forum.godotengine.org/t/running-surface-tools-from-thread/23376) and [godotforums thread-safety thread](https://godotforums.org/d/22211-thread-safety-of-surfacetool-commit-arraymesh-addsurfacefromarrays)
- Godot's CSG now uses the Manifold library (proposal issue fixed by godotengine/godot#94321). — [godot-proposals #9711](https://github.com/godotengine/godot-proposals/issues/9711)
- Official CSG docs advise keeping geometry simple and using separate CSG trees rather than one big tree; the 4.5 page was flagged as not updated. — [CSG docs 4.5](https://docs.godotengine.org/en/4.5/tutorials/3d/csg_tools.html)
- Community anecdotes: CSG not designed for runtime use (2021 reply); a 2026 poster doing dynamic subtraction called performance "kind of acceptable". Anecdotes only, not measurements. — [CSG Nodes Slowing Performance](https://forum.godotengine.org/t/csg-nodes-slowing-performance/9190)
- LOD: Godot uses meshoptimizer behind the scenes; LOD generation is described as an import-time feature (glTF, .blend, Collada, FBX; not OBJ); the docs page does not mention any runtime API. — [Mesh LOD docs 4.7](https://docs.godotengine.org/en/4.7/tutorials/3d/mesh_lod.html), [4.4](https://docs.godotengine.org/ja/4.4/tutorials/3d/mesh_lod.html)
- A forum report says `ImporterMesh.generate_lods()` produced no LODs on 4.4 stable; no confirmed fix found. — [forum thread](https://forum.godotengine.org/t/unable-to-generate-lods-on-importermesh-automatically-or-manually/111326)

### Inferences
- For the recipe design: do the whole generation (profile lathe/extrude/sweep -> arrays) in plain C# on a worker thread into float/int arrays (engine-free, unit-testable), then `ArrayMesh.AddSurfaceFromArrays` on the main thread (or time-sliced). Skip CSG for per-item generation; do booleans by kitbashing (separate meshes at sockets) or bake in a geometry lib.
- Runtime LOD is not a safe assumption; plan to produce LODs yourself (cheaper parametric re-generation with fewer segments per LOD, since your generators control tessellation) rather than depend on meshoptimizer at runtime.
- Production-series instancing is easy: cache `ArrayMesh` by hash(blueprint, materials, parameters, seed) and share the Resource; MultiMeshInstance3D for many identical items.

### Gaps
- No measured numbers for ArrayMesh creation cost, CSG runtime cost on 4.5-4.7, or whether SurfaceTool.commit is thread-safe in 4.7.
- Whether MeshDataTool/ImmediateMesh offer advantages: not researched.
- Whether meshoptimizer is reachable at runtime (e.g. via Mesh.generate_lods-like API or a NuGet wrapper): not found.
- Disk caching via ResourceSaver at runtime in exported games: not researched.
- Godot-specific determinism of float math across machines: not researched (see section 7).

## 2. Godot addons for procedural / parametric modeling

### Takeaway
Existing addons are path/shape oriented (roads, fences, curve extrusion) and mostly editor-time or GDScript; none found is a lathe/loft/grammar kit for items. A small in-house C# generator library is the realistic path.

### Cited Findings
- Goshapes (GDScript, Asset Library): extends Path3D to build block meshes and path meshes; "Line" mode extrudes a shape along a path; twist option. — [daleblackwood/goshapes](https://www.github.com/daleblackwood/goshapes)
- godot-curvemesh-csharp: C# port of curvemesh, builds cylindrical meshes along 3D curves; MIT; maintained as of 08/03/24 per its README. — [stealingudc/godot-curvemesh-csharp](https://github.com/stealingudc/godot-curvemesh-csharp)
- PathMesh3D: C++ GDExtension, MIT, extrudes 2D profile or 3D meshes along Path3D in real time with "Bake Mesh"; listed for Godot 4.5. — [Godot store listing](https://store.godotengine.org/asset/joseph-martin/pathtools3d/) (search summary)
- Hoodie: visual-scripting parametric geometry plugin, open source, not C#. GoBuild: mesh editing tool. — [80.lv article](https://80.lv/articles/this-godot-4-plug-in-makes-generating-procedural-geometry-easier), [GoBuild asset](https://www.godotengine.org/asset-library/asset/5038)
- No dedicated lathe/revolve addon was found in this search.

### Inferences
- Writing lathe/extrude/sweep/loft generators is small (hundreds of lines each) and can be engine-independent; addon reuse is mainly for reading as reference.

### Gaps
- Not verified: Proton Scatter, Cyclops Level Builder, "Godot Procedural Geometry", GDProcMesh, "Geometry Nodes for Godot" (existence, license, status). Not searched.
- GDExtension (C++) addons need per-platform binaries and a C toolchain; fit for an exported C# game on each platform not verified for any addon.

## 3. .NET geometry libraries

### Takeaway
geometry3Sharp (Boost license, permissive) is the best-known C# mesh library but upstream is unmaintained; forks exist (geometry4Sharp, Boost, New Wheel Technology). Manifold has a C# binding, ManifoldNET, still alpha. Other libraries were not verified.

### Cited Findings
- geometry3Sharp: Boost-license C# library for geometric computation and mesh algorithms; author Ryan Schmidt (gradientspace) has not maintained it for years; forks have active maintainers. NuGet latest listed 1.0.324. — [geometry3Sharp on NuGet](https://www.nuget.org/packages/geometry3sharp), [geometry4Sharp mirror on Codeberg](https://codeberg.org/repzilon/geometry4Sharp)
- geometry4Sharp is a fork, Boost license, developed by New Wheel Technology (github.com/NewWheelTech/geometry4Sharp; page not viewed directly). — same Codeberg source via search summary
- One Unity fork of geometry3Sharp is archived. — [unitycoder/geometry3Sharp](https://github.com/unitycoder/geometry3Sharp)
- ManifoldNET: C# binding for Manifold, latest listed 1.0.7-alpha (prerelease); base package cannot export glb, MeshIO adds that. — [ManifoldNET NuGet](https://www.nuget.org/packages/ManifoldNET), [MeshIO](https://www.nuget.org/packages/ManifoldNET.MeshIO/)
- Upstream Manifold lists C# among bindings maintained externally. — [elalish/manifold](https://github.com/elalish/manifold)
- Hypar Elements: C# building-element library with its own geometry kernel, on NuGet as Hypar.Elements (2.3.0 stable, 2.4.0-alpha prerelease on publisher profile); depends on Unofficial.LibTessDotNet; stated requirement of no proprietary geometry kernel. — [Hypar.Elements NuGet](https://www.nuget.org/packages/Hypar.Elements), [hypar-io/Elements](https://github.com/hypar-io/Elements)

### Inferences
- ManifoldNET is a native-library wrapper: needs per-platform natives in the export; alpha status makes it a risk for a shipping game. Fine for offline/server-side validation tools.
- geometry3Sharp gives a managed, engine-free mesh class with booleans, smoothing, remeshing, reduction, which could serve for baking/decimating, but expect to vendor and maintain a fork.

### Gaps
- Licenses not confirmed by sources: ManifoldNET, upstream Manifold (training memory: Apache-2.0, unverified), Hypar Elements (training memory: MIT, unverified).
- Not researched at all: Clipper2 C#, Triangle.NET, LibTessDotNet (only seen as Elements dependency), MIConvexHull, Net3dBool, CGAL/OpenCascade wrappers, C# marching cubes/dual contouring, ProceduralToolkit (Unity, MIT claimed in brief), Archimatix, Sceelix.
- Netskip-style runtime fit with Godot's .NET load context for native libs not tested.

## 4. What shipped games did (kitbash vs parametric)

### Takeaway
The best-documented shipped model is Borderlands: discrete slotted parts with a stat/prefix system, not parametric deformation. No Man's Sky ship/building specifics were not found in this pass.

### Cited Findings
- Borderlands 2 guns: random mix and match of parts; about 250 weapon parts in BL2, 1300-1600 weapon parts in BL3; BL3 dropped cross-manufacturer part crossing. — [GamesRadar on BL3 gun count](https://www.gamesradar.com/does-borderlands-3-have-too-many-guns-we-definitely-reached-a-threshold-where-it-doesnt-matter-how-big-the-number-is), [Kill Screen BL2 interview](https://www.killscreen.com/interview-gearbox-software-explains-their-love-guns-and-borderlands-2/)
- Borderlands 4 reintroduced mixing through "Licensed Parts" (a gun not made by a manufacturer shares that manufacturer's traits); Gearbox claims about 30 billion weapons. — [Borderlands Wiki parts system](https://borderlands.fandom.com/wiki/Borderlands_4_Parts_System), [GamesRadar](https://www.gamesradar.com/games/borderlands/borderlands-4-laughs-in-the-face-of-borderlands-3s-1-billion-guns-as-gearbox-says-theres-30-billion-this-time-which-the-devs-kept-track-of-using-a-matrix-style-wall-of-weapons)
- Gearbox extended the modular gun system to spells and melee in Tiny Tina's Wonderlands and tied sounds to parts. — [Game Developer: Wonderlands modular sound design](https://www.gamedeveloper.com/marketing/creating-a-complex-sonic-ecosystem-with-modular-design-in-tiny-tina-s-wonderlands)
- A GDC 2020 talk by Steven Strobel covers optimizing BL3 content for its gun count (asset optimization, not generation logic). — [GDC news](https://gdconf.com/news/attend-gdc-and-see-how-borderlands-3-was-optimized-bazillions-guns)
- McKendrick's GDC 2017 No Man's Sky talk is about planets (voxels, polygonization), not ships. — [GDC Vault 1024265](https://gdcvault.com/play/1024265/)

### Inferences
- Borderlands shows that discrete parts plus data-driven stats gives huge variety with little hand-modelling per variant, and that the cost shifts to making parts (about 1,500 modeled parts). It fits a "blueprint + part choices + seed" recipe. Parametric deformation (your proposed addition) is the extra step the shipped titles mostly avoided; it reduces part count but needs generators.

### Gaps
- Not researched: Spore, Space Engineers, Kerbal, Star Wars Galaxies crafting appearance, Dual Universe, Empyrion, Warframe, Fallout 4, Elite Dangerous, Star Citizen, Caves of Qud, Shadows of Doubt, NMS ship/multitool generation, Houdini Engine pipelines, Blender Geometry Nodes to glTF workflow.

## 5. Sockets and attachment data formats

### Takeaway
Nothing was found in this pass on glTF extras for sockets or on Godot modular-weapon/vehicle addons.

### Cited Findings
- None.

### Inferences
- Do not rely on a standard: define sockets in your own blueprint data (id, local transform, allowed part tags) instead of in glTF. Use plain Node3D/Marker3D or Transform3D values at runtime.

### Gaps
- glTF extras/extensions for sockets, BoneAttachment3D, Godot modular weapon templates: not researched. Godot's glTF import of node extras into metadata (and runtime GLTFDocument) not verified.

## 6. Procedural materials and player emblems

### Takeaway
Material Maker is MIT-licensed and exports to Godot shaders, but whether its graphs can be evaluated at runtime was not established. Godot loads SVG at runtime through ThorVG (rasterized, subset of SVG), a workable base for maker's stamps.

### Cited Findings
- Material Maker is under the MIT license (stated in the Godot showcase article) and is a Godot-based tool. — [Godot showcase: Material Maker](https://godotengine.org/article/godot-showcase-material-maker/)
- It exports to Godot, Unity, Unreal; dynamic PBR materials export as a shader plus optional textures; GLSL is translated for Unity/Unreal. — [Material Maker on itch.io](https://rodzilla.itch.io/material-maker)
- Runtime SVG: modify SVG text then call `Image.load_svg_from_string()`; the SVG file's import mode must be "Keep (No Import)" to read the text; ThorVG supports a subset of SVG (no Inkscape filters, no SVG 2 mesh gradients); output is rasterized. — [Godot forum: SVG sprites](https://forum.godotengine.org/t/svg-sprites-in-godot/82504), [How to leverage scalability of SVG](https://forum.godotengine.org/t/how-to-leverage-the-scalability-of-svg-in-godot/82292)
- Godot error code 30 reported when loading SVG from buffer on 4.3 (check return codes). — [forum](https://forum.godotengine.org/t/failing-error-code-30-when-trying-to-load-svgs-at-runtime/101615)
- Third-party godot-svg renders SVG at runtime via shaders; warns buffer loading blocks the main thread for complex files. — [Giwayume/godot-svg](https://github.com/Giwayume/godot-svg)

### Inferences
- Pattern: ship a small set of hand-written shared shaders (parameters = roughness, metallic, tint, wear, pattern ids) that read material properties as uniforms; do not depend on Material Maker at runtime, but use it offline to author the shader/texture bases (MIT).
- Maker's stamp: store the stamp as a compact vector (path list, not SVG text) over the network, rasterize client-side (via your own rasterizer or ThorVG through an SVG string you build) to a small texture/atlas, apply with Decal or UV-space blend. Validate/limit path count server-side for moderation.

### Gaps
- Not researched: Material Maker runtime evaluation, Godot Decal node limits, triplanar / texture arrays, SubViewport baking cost, wear shaders, ambientCG/Poly Haven licensing (training memory: CC0, unverified), Substance runtime, NodeToCode.
- Emblem editor precedents (Forza, Black Ops, APB) and moderation lessons: not researched.

## 7. Determinism and recipe replication

### Takeaway
Nothing sourced. Design guidance is inference only.

### Cited Findings
- None found.

### Inferences
- Visual meshes need only be visually equal, not bit-identical, across machines; keep any value that affects gameplay (stats) computed from the recipe in integer/fixed or server-authoritative arithmetic and send results rather than regenerating them. Use a self-implemented PRNG (not System.Random or Godot's RandomNumberGenerator, whose algorithm could change between versions) with the recipe seed. This matches the project's existing "ordnance deterministic" law mindset.

### Gaps
- No source on float determinism of .NET across CPUs/OSes or on recipe-replication practice in networked games.

## 8. Vehicles (physics only as it informs generation)

### Cited Findings
- None found in this pass.

### Inferences
- Because the project is a space MMO (the working directory's CLAUDE.md mentions Godot 4.7 .NET and a space setting), ship/vehicle physics will likely be custom; the generator only needs to output mesh plus collision hulls (convex decomposition or primitive shapes assembled from parts) and mass/center-of-mass from part data.

### Gaps
- Jolt integration status in Godot 4.4+ (training memory: Jolt became selectable in 4.4 and the 3D default later; unverified), VehicleBody3D vs community addons: not researched.

## Overall simplest proven approach (inference)
Borderlands-style slotted parts (sourced above) plus parametric generators you write yourself in engine-free C# (lathe/extrude/sweep are small), data-driven blueprints with sockets, cached by recipe hash, a handful of shared shaders, and a bounded vector stamp. Reusable pieces: geometry3Sharp fork (Boost, offline baking/decimation), Material Maker (MIT, authoring only), Godot's ThorVG SVG loading. Highest-value follow-up research: sockets in glTF, Spore/Space Engineers/SWG precedents, Clipper2/LibTessDotNet/Triangle.NET licenses, Godot Decal and shader wear techniques, runtime LOD options.
