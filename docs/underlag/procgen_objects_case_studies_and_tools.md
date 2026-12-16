# Procedural objects: case studies (SWG crafting, shipped games) and runtime tooling for Godot 4 C# (state as of 2026-12-16)

Method note: gap-filling round after `procgen_objects_and_materials.md` (not repeated here: ArrayMesh vs SurfaceTool threading, Manifold CSG, geometry3Sharp/4Sharp, ManifoldNET, Goshapes/PathMesh3D, Borderlands part counts, Material Maker MIT license, SVG via ThorVG). About 55 tool calls; over 40 distinct URLs. Several sites blocked fetching (swg.fandom.com returned HTTP 402, massivelyop.com 403, swgemu scrapbook 403 on one page), so SWG detail comes from the SWG Restoration wiki (swgr.org), SWG Infinity (private-server) pages, archived SWGEmu guides seen only as search snippets, and Raph Koster's blog. Many page fetches were summarized by a small model; direct quotes below are as that summary rendered them and should be treated as paraphrase unless the report writer re-opens the page. Where a claim comes only from a search-result snippet it is marked "(snippet)". Things I did NOT manage to research are listed under Gaps in each section and in the final "Not covered" list.

---

## 1. Star Wars Galaxies crafting in detail (resources, schematics, experimentation, factories, appearance, structures, cities)

### Takeaway
SWG crafting was a stat-driven economy, not an appearance-driven one: finite, randomly spawned resources with 11 numeric attributes (OQ, SR, UT, ...) fed weighted-average "experimentation lines" that gambled on item quality; crafters differentiated by name/brand and reputation, while item geometry stayed a fixed model per schematic, with late-added color kits and "appearance" components. The design lesson for a recipe-based game is that SWG's depth lived in the numbers and the economy loop (resource spawns, factories, vendors, decay), and that visual personalization was the part SWG left thin.

### Cited Findings

Resources and stats
- Resource attributes: OQ (Overall Quality) is the most used and most schematics weight it; CD conductivity (electronics); CR cold resistance; DR decay resistance (food); FL flavor (food); HR heat resistance; MA malleability (storage items use it with UT); PE potential energy (harvesters/factories, food quantity); SR shock resistance and UT unit toughness (items taking hard wear: armor, weapons, vehicles). ER is not described on the page. — [SWG Restoration wiki: Crafting Resources](https://swgr.org/wiki/crafting_resources/)
- Resources appear and deplete on a random schedule through the week; a resource has a unique name and appears only once, old ones never respawn. Typical availability: non-JTL inorganics 6-10 days, organics 6-21 days, JTL (space-expansion) resources 13-21 days on one planet at a time. — [SWG Restoration wiki: Crafting Resources](https://swgr.org/wiki/crafting_resources/)
- Resource-type counts per class are in the 8-14 range (e.g. Steel 14, Iron 10, Aluminum 9, Copper 12, Inert gas 13). — [SWG Restoration wiki: Crafting Resources](https://swgr.org/wiki/crafting_resources/)
- Koster's own account: "seventy-nine different subclasses of resources," 474 distinct types in total; a resource mined out was gone forever; a mass-production blueprint naming a specific resource could become "literally never craftable again" when that resource ran out. — [Raph Koster, Designing a Living Society in SWG, part one](https://www.raphkoster.com/?p=25717) (fetched; small-model summary)
- Harvesters ran unattended, players built map-covering networks; structure "lots" allowed shared permissions ("people built collectives"). Extraction rate on the Restoration server = server multiplier x resource concentration x harvester rate (BER); example 1.50 x 0.85 x 14 = 17.85 per minute. — [Koster part one](https://www.raphkoster.com/?p=25717); [SWG Restoration wiki: Crafting Resources](https://swgr.org/wiki/crafting_resources/)
- Resource-quality scale: perfect quality 1000; a weighted average of 960 before buffs makes a 100% experimentation result possible; an Entertainer buff gives up to +4%. — [SWG Restoration wiki: Crafting](https://swgr.org/wiki/crafting)

Schematics, experimentation, assembly
- Crafting loop: survey resources, pick a crafting tool, select a schematic, select resources ("each recipe calls for its own resource type and quantity"; some schematics need a generic class like "metal", others a specific one), then spend experimentation points. When one experiment line affects several attributes, "each attribute has an individual success state rolled." — [SWG Restoration wiki: Crafting](https://swgr.org/wiki/crafting)
- Experimentation outcome table (Restoration server): Lucky success 8.40%, Amazing 8.05%, Great 7.00%, Good 3.50%, Success 1.75%, Moderate 1.05%, Critical failure -14.00% (quality change); skills: Assembly (assembly roll, socketing; "above +160 guarantees a socket"), Experimentation (10 skill points = 1 experimentation point; most professions cap at 12), Opportune Chance (improves LUCKY rolls). — [SWG Restoration wiki: Crafting](https://swgr.org/wiki/crafting)
- Experimentation lines are weighted averages of resource attributes, e.g. a resist line = OQ 50% + SR 50%; droid chassis durability = SR 50% + UT 50%, effectiveness = OQ. — [archived SWGEmu guide (Estei), snippet](https://www.swgemu.com/archive/scrapbookv51/data/20070204174832); [SWG wiki: Droid crafting, snippet](https://swg.fandom.com/wiki/Droid_crafting)
- Koster's framing: the economy was designed as a game; crafters "gambled" with experimentation points, "the input into random rolls included both the stats on the resource, and the targets you were setting." Item decay and repair "created obsolescence" on purpose. — [Koster part one](https://www.raphkoster.com/?p=25717) (fetched; small-model summary). Corroborated at lower fidelity by the GDC 2021 postmortem coverage (resources spawned for a limited time and vanished; the system tracked the variables behind each crafted object) — [search snippet pointing to MassivelyOP's GDC 2021 report](https://massivelyop.com/2021/07/23/gdc-2021-star-wars-galaxies-was-a-complex-game-of-corporate-greed-and-fan-love/) (page itself returned HTTP 403, not read).

Factories, crates, serial numbers (archival, snippet-level)
- Factory runs produce crates of 25 items; items that must match (e.g. identical panels) need the same serial number, i.e. the same factory run; crafters add a date to a schematic name (e.g. "Synthetic Cloth 10/2") to track which crates share a serial. "Create factory schematic" lets the crafter customize the item, set a factory limit and name it (a manufacturing schematic); a factory must hold money to stay up; factory production gives no XP but hand-crafting the final item does. — [archived SWGEmu scrapbook guides via search snippet](https://www.swgemu.com/archive/scrapbookv51/data/20070127213347/index.html) (could not open the page body; classic-era 2007 rules)
- SWG Infinity (a private server, later rules): by default crafted items carry their maker's name, shown permanently in the tooltip; you can name an item at finalization; "factory items skip experimentation and are always at the base floor quality" (so factories suit commodities). — [SWG Infinity: schematics](https://www.swginfinity.com/server-information/schematics) (private-server rules, may differ from original SWG)
- Koster: "we allowed the crafter to create a brand of their own, and give names to models"; strong crafters "could effectively build up very real fame on the server." — [Koster part one](https://www.raphkoster.com/?p=25717)

Components and appearance
- Armorsmith: armor is built from segments, cores and layers (layers modify a segment's base stats); looted components (e.g. Kimogila scales) go in slots; "Armor Color Kits can be used to re-color player armor"; a final "appearance" craft step takes "appearance enhancements" and appearance types tied to specific organic resources (e.g. Chitin appearance uses Bone, Ubese uses Leathery Hide). — [SWG Restoration wiki: Armorsmith](https://swgr.org/wiki/armorsmith/) (Restoration is an emulated server with its own additions; page gives no detail on how color is applied)
- Ship colors: applied at a starship terminal with a color-customization kit choosing primary or secondary color (snippet from an emulator archive). — [search snippet, SWGEmu archive](https://www.swgemu.com/archive/scrapbookv51/data/20070130133729)
- Architect makes harvesters, factories, crafting stations and access locks. — [SWG Restoration wiki: Crafting](https://swgr.org/wiki/crafting)

Structures, cities
- Koster part two: territory control was the intended endgame; a city-management skill tree gradually gave player cities the capabilities of handcrafted cities; letting cities lay roads and retexture terrain was "too expensive for the dynamic terrain system," so it was dropped; in-city apartments never shipped (access and real-estate pricing unsolved); players abused cities by building over handcrafted dungeon entrances. — [Koster, part two](https://www.raphkoster.com/?p=25743) (fetched; small-model summary). Part one: "we had no player housing in the cities" at first; shops and "the buildings the shops were in" were all crafted. — [Koster part one](https://www.raphkoster.com/?p=25717)
- City ranks: five (Outpost, Village, Township, City, Metropolis) in the classic manual; citizen thresholds differ by source: 2007 developer docs 20/35/55/85 citizens for ranks 2-5; the Restoration wiki lists 5/10/15/30/40 with six tiers; bank and garage at rank 2, cloning at rank 3; cantina rank 2 (placed by a Master Musician or Dancer), hospital rank 3, theater rank 4; Corellia City Hall upkeep 3,500 credits/week at rank 1 to 13,500 at rank 5; a city lacking citizens is demoted. — [search snippets: SWG Restoration player cities](https://swgr.org/wiki/player_cities), [SWG fandom Corellia City Hall](https://swg.fandom.com/wiki/Corellia_City_Hall), [SWGEmu archived manual](https://www.swgemu.com/archive/scrapbookv51/data/20070128130746/manual_printview_103.html) (sources conflict; rank thresholds are version- and server-specific)

What players valued / what later designers took away
- Koster says removing merchanting professions in SWG hurt players, that about half of players in his 2004 stats ran a shop, and that wealth concentration is a lesson he applies to his newer Stars Reach. — [search summary of Koster interviews, incl. 80.lv interview](https://80.lv/articles/interview-mmo-pioneer-raph-koster-on-stars-reach-and-the-future-of-sandbox-game-design/) (snippet-level; not opened)
- Stars Reach (Playable Worlds, in development as of the page read): materials have varying stats "as in SWG" but also affect the simulated world's physics; artisans can experiment to make "unique, one-off branded goods" that can be sold only in player shops, not on the market; players craft anything from "an armoire, or a starship; a house, or an antigravity device"; all items decay; character appearance customization is described as planned, not confirmed. — [A Tour of Stars Reach](https://starsreach.com/a-tour-of-stars-reach); [search summary of Koster Massively interviews](https://massivelyop.com/2024/07/25/stars-reachs-raph-koster-were-going-into-space-and-its-going-to-be-awesome)

### Inferences
- SWG's "recipe" was effectively (schematic id, resource ids with stats, experimentation rolls, name) with a fixed model per schematic; appearance was an add-on. That matches your recipe design except that you want crafter style choices to change the mesh, which SWG never did at scale. The proven parts to copy: named finite/rotating resource instances with stat vectors, weighted-average experiment lines, per-item crafter name/brand, serial/run grouping for factory output, decay.
- Rotating, never-recurring resource names made every crafted item's provenance unique and created markets; this is a server-side economy design choice independent of rendering.
- Stars Reach (the SWG designer's successor) keeps the same shape ("branded one-off goods" in player shops), which suggests the crafter's mark is expected to be sold through player-run commerce, not a global market.

### Gaps
- swg.fandom.com (the canonical SWG wiki) was unreachable (HTTP 402) so draft vs manufacturing schematic mechanics, crate/serial rules and crafter-name rules rest on archived guides seen only as snippets plus private-server pages; original-SWG vs emulator differences are not separated.
- Whether original SWG armor/weapons had per-item visual variation beyond color kits: not established. Fixed-model-per-schematic is my reading of absence, not a sourced statement.
- Pre-NGE vs post-NGE (2005) changes to crafting and cities: not researched.
- Not researched: New World, Albion Online, Fallout 76, Wurm, Eco crafting/appearance systems; Mortal Online 2 search gave only generic claims (see section 8).

---

## 2. Visual variety from parts: shipped games (kitbash vs parametric)

### Takeaway
Across what I could source, shipped variety is overwhelmingly discrete authored parts with rule/probability selection plus color/pattern layers (No Man's Sky, Warframe, Starfield, Townscaper, EVE SKINR); continuous parametric deformation appears mainly in Spore-style editors and in Tiny Glade-style per-element generators. Primary sources for part counts are thin; the strongest numbers found are Townscaper (~500 tiles to re-skin) and Bad North (300+ tiles).

### Cited Findings
- No Man's Sky: an analysis of the game's code (3D Game Dev Blog, as summarized by Game Developer) says creatures, ships and other models are built by combining multiple parts from assets, each part chosen by a predetermined chance value; artists supplied multiple textures per part and a descriptor file determines how they combine into the final diffuse texture; identical geometry can differ in color, marks and shape; parts can be added post-release to expand combinations. — [Game Developer: What the code of No Man's Sky says](https://gamedeveloper.com/programming/what-the-code-of-i-no-man-s-sky-i-says-about-procedural-generation) (secondary summary; original blog post not read, so no part counts)
- Grant Duncan's GDC 2015 "How I Learned to Love Procedural Art": the Game Developer page is only a teaser (small team using procedural tools to make large amounts of content); a report says he used handmade blueprints as templates for the generator and quipped that procedural generation is "incredibly good and incredibly fast at making really shit art." — [Game Developer video page](https://gamedeveloper.com/production/video-learning-to-love-procedural-art-while-making-i-no-man-s-sky-i-) (talk itself not viewed; quote from a search summary, unverified wording)
- Warframe Zaws: three parts (Strike, Grip, Link); any Strike pairs with any Grip, resulting weapon type depends on parts; one guide counts 11 strikes, 10 grips, 16 links (so ~1,760 raw combinations before stat variants). — [TheGamer Zaw guide, snippet](https://www.thegamer.com/warframe-zaws-crafting-best-parts-guide/); [Warframe wiki Grips, snippet](https://warframe.fandom.com/wiki/Grips) (guide counts, not official; Kitgun counts not found)
- Townscaper: irregular grid (hex grid split into quads, then perturbed); Marching Cubes decides which corner tiles fill each cell; Wave Function Collapse picks valid tiles; decoration (windows, chimneys, gardens) is a separate pass, windows cut by stencil buffer; the article estimates "somewhere in the region of 500 tiles" to re-skin the game; Bad North had over 300 tiles; player-chosen color per block feeds some rules; about 3 months prototype-to-working. — [Game Developer: How Townscaper works](https://www.gamedeveloper.com/game-platforms/how-townscaper-works-a-story-four-games-in-the-making)
- Tiny Glade: each building element has its own generator and pipeline for creation, assembly, morphing or deforming ("no single algorithm that does everything"); generation runs in real time on the GPU; Rust on a modified Bevy; two developers; no asset counts given. — [80.lv: Tiny Glade developers on Bevy and proceduralism](https://80.lv/articles/exclusive-tiny-glade-developers-discuss-bevy-proceduralism-publishers-cozy-games) (the dedicated tech-talk was not found)
- EVE Online SKINR (Equinox, 11 June 2024): per design, five slots (four nanocoatings, one pattern); patterns can be moved/rotated/resized; elements have rarity and limited-use vs unlimited (needing "sequence binders"); designs are "sequenced" into SKIN licenses for PLEX; player SKINs sold in Paragon Hub; five saved designs; excludes capsules, Tech III, special-edition ships. — [CCP: Equinox in Focus: Personalized Ship SKINs](https://www.eveonline.com/news/view/equinox-in-focus-personalized-ship-skins) (article says nothing on moderation); [EVE University wiki: Ship SKINR](https://wiki.eveuniversity.org/Ship_SKINR)
- SKINR scale: "multiples of thousands" of player skins reported in a developer interview (date unconfirmed); an Oct 2024 forum aggregate mentions two patterns per design and 45 new patterns. — [Shacknews interview, snippet](https://shacknews.com/article/140477/eve-online-vanguard-solstice-developer-interview); [EVE forum aggregate thread, snippet](https://forums.eveonline.com/t/aggregate-thread-for-all-skinr-related-changes-proposals/465504.md)
- Starfield ship builder: modules attach at highlighted snap points; module class must be at or below reactor class; players report mis-snaps when two snap points sit close together. — [GameSpot guide, snippet](https://Gamespot.com/articles/starfield-upgrade-modify-ships-guide/1100-6517298/); [Overclockers forum, snippet](https://forums.overclockers.co.uk/threads/the-official-starfield-thread-as-endorsed-by-tna.18921754/post-36688148)
- Spore: Chris Hecker's team built real-time animation retargeting for user-created morphologies (SIGGRAPH 2008 paper); a SIGGRAPH 2007 talk by Hecker, Quigley et al. covers "player-driven procedural texturing"; the creature editor went through three generations (CE1-CE3). — [Chris Hecker: Real-time Motion Retargeting to Highly Varied User-Created Morphologies](https://www.chrishecker.com/Real-time_Motion_Retargeting_to_Highly_Varied_User-Created_Morphologies); [SIGGRAPH history: Player-driven procedural texturing](https://history.siggraph.org/learning/player-driven-procedural-texturing-by-debry-goffin-hecker-quigley-shodhan-et-al/); [Beyond Sims Q&A with Hecker](https://beyondsims.com/2009/05/ask-maxis-interview-with-spore-s-chris-hecker-answers-here/) (titles/snippets only; slides not read)
- Emblem/livery moderation lesson: APB's Symbol Designer output is reused on tattoos, vehicle decals and graffiti; I found no official APB moderation rule; a secondary article says Call of Duty's emblem editor was pulled after offensive player cards and describes emblem moderation as report-driven. — [Ten Ton Hammer: APB symbol designer](https://www.tentonhammer.com/guides/apb/symbol-designer); [berkeleyhistoricalsociety.org article, low-quality source](https://berkeleyhistoricalsociety.org/?p=4502)

### Inferences
- For a small team the proven spectrum is: (a) discrete parts + data-driven stats (Borderlands, Warframe), (b) discrete parts + rule solver (Townscaper's WFC, NMS descriptors), (c) per-element generators (Tiny Glade). Authored count for (b) was hundreds of tiles for a whole building game (Townscaper ~500 estimated, Bad North 300+), not thousands.
- EVE SKINR is the closest analogue to "crafter's visual stamp": limited slots (4 colors + 1 pattern) from a curated element library rather than free-form art, which constrains moderation to curated assets, and it monetizes through a license step. Whether CCP moderates SKINR names or content: not found.
- Color/pattern layers over fixed meshes were the cheapest per-item personalization in every case where the system was described.

### Gaps
- Not researched or not reachable: Spore's mesh-generation internals (metaball/skinning), Space Engineers and Kerbal part counts, Elite Dangerous ship kits, Destiny and Fallout 4 weapon mods, Black Desert / Guild Wars dye systems, Star Citizen modular outposts, Shadows of Doubt, Enshrouded/Valheim building pieces, Galactic Civilizations ship designer.
- NMS original 3D Game Dev Blog post and the GDC 2015 talk video: not read; authored part counts for NMS ships unknown here.
- Authored-part counts for Warframe Kitguns and SKINR element library size: not found.

---

## 3. Parametric deformation of authored parts at runtime (Godot 4)

### Takeaway
Godot 4 offers blend shapes (per-instance weights, but GPU readback to bake), skeleton bone scaling (with unstable "here be dragons" helpers), and your own vertex shader/instance uniforms; I found no worked Godot example of non-uniform "scale bone" modular stretching, so it needs a prototype. A mesh built by your own generator avoids deformation altogether.

### Cited Findings
- `MeshInstance3D.set_blend_shape_value(idx, value)` sets a weight at runtime; `find_blend_shape_by_name` returns the index or -1; `bake_mesh_from_current_blend_shape_mix` requires reading mesh data back from the GPU and stalls the RenderingServer (use occasionally); docs advise reusing a Mesh across instances and a MultiMesh when instancing more than thousands of times at close proximity. — [Godot docs: MeshInstance3D](https://docs.godotengine.org/en/stable/classes/class_meshinstance3d.html) (via search summary of 4.6-4.8 pages)
- A GitHub issue reports blend shapes may not work properly with MultiMeshInstance (commenter unsure; unconfirmed). — [godotengine/godot #15778](https://github.com/godotengine/godot/issues/15778)
- Skeleton3D has per-bone pose scale and a "skin scale" path; `BoneSpaceAdjuster3D` repositions child bones to follow a bone's skin scale (for adjusting bone length or multiple children), but its page carries the "Attention: here be dragons" banner (i.e., latest-branch page, may change); `BoneAttachment3D` copies or overrides a bone's transform and may misbehave combined with SkeletonModifier3D. — [Godot docs: BoneSpaceAdjuster3D (latest)](https://docs.godotengine.org/en/latest/classes/class_bonespaceadjuster3d.html); [BoneAttachment3D](https://docs.godotengine.org/en/4.3/classes/class_boneattachment3d.html) (search summaries)
- Instance uniforms (per-node shader parameters) are explicitly offered as the way to vary a parameter without a unique material; vertex colors are the alternative but require unique mesh copies. — [Godot docs: Shading language](https://docs.godotengine.org/en/stable/tutorials/shaders/shader_reference/shading_language.html)
- Tiny Glade uses per-element "morphing or deforming" generators on the GPU (see section 2). — [80.lv interview](https://80.lv/articles/exclusive-tiny-glade-developers-discuss-bevy-proceduralism-publishers-cozy-games)

### Inferences
- Choose one of: (1) C# generators that take dimensions directly (no deformation); (2) a vertex shader taking a few per-instance parameters (stretch along an axis with protected end caps; length/width/taper) for authored parts; (3) blend shapes for a small number of named axes. Deformation of authored parts conflicts with MultiMesh sharing unless it is shader-side with instance data.
- Server validation of shape: send only the numeric parameters, never vertices.

### Gaps
- No performance numbers for blend shapes vs vertex-shader deformation vs skeleton scaling in Godot 4.x; no FFD/lattice deformer addon found; nothing on spline-stretch examples in Godot; MultiMesh + blend shape support unresolved.

---

## 4. Offline part-library pipelines (Blender Geometry Nodes, Houdini) and glTF sockets

### Takeaway
Houdini Engine for Godot exists only as a community GDExtension (HEGo, MIT) requiring a commercial Houdini license, with the plugin page unchanged since July 2025; Blender to glTF is the practical free offline route, and Godot can read glTF "extras" at import via GLTFDocumentExtension or at runtime through GLTFDocument.

### Cited Findings
- HEGo (Houdini Engine for Godot): C++ GDExtension by Peter Prickarz, MIT, version 0.5.2, listed for Godot 4.4, dated 2025-07-23; page states "THIS NEEDS A COMMERCIAL HOUDINI LICENSE TO RUN AT THIS MOMENT"; uses HDAs with a scriptable API; forum users report no Indie support and the author talking to SideFX; I found no 2026 release notes and no official SideFX Godot plugin. — [Godot Asset Library: HEGo](https://godotengine.org/asset-library/asset/4176); [SideFX forum thread (snippet)](https://www.sidefx.com/forum/topic/101121/)
- Houdini Indie (SideFX FAQ): available to entities with under $100,000 annual revenue and under $1,000,000 funding in the last 24 months; max 3 Indie and 3 Engine Indie seats; Indie uses its own file format and cannot share a pipeline with commercial Houdini; Houdini Engine Indie is a free non-graphical version for running the engine inside other apps; a community post claims Apprentice cannot create HDAs openable in Unreal/Unity and a forum commenter says Indie excludes third-party plugins (both unverified here). Price quoted only from a 2019 forum post ($269/yr), outdated. — [SideFX: Indie FAQs](https://sidefx.com/faq/indie-new); [SideFX: Houdini Indie restrictions](https://www.sidefx.com/faq/question/indie-restrictions/) (search summaries; EULA not read)
- Godot runtime glTF: `GLTFDocument`/`GLTFState` `append_from_file` / `append_from_buffer` + `generate_scene()` work in exported projects; saving via `append_from_scene` + `write_to_filesystem`/`generate_buffer`; docs call it less efficient than imported resources and not for shipped assets. — [Godot docs: Runtime file loading and saving](https://docs.godotengine.org/en/stable/tutorials/io/runtime_file_loading_and_saving.html)
- Blender "Custom Properties" import option brings custom properties in as glTF extras; an editor plugin registering a GLTFDocumentExtension can set node metadata at import. — [Godot docs: Import configuration](https://docs.godotengine.org/en/stable/tutorials/assets_pipeline/importing_3d_scenes/import_configuration.html)
- Community reports: extras show up via `get_meta("extras")` on the mesh (one forum post) and `GLTFDocumentExtension._import_node(state, gltf_node, json, node)` receives the raw node JSON containing `extras`; `state.get_additional_data()` can be null when no custom properties exist; no source on Blender empties as sockets. — [Godot forum: GLTF import extras](https://forum.godotengine.org/t/gltf-import-how-does-one-get-metadata-extras/105711); [GLTFDocumentExtension 4.3 docs](https://docs.godotengine.org/de/4.3/classes/class_gltfdocumentextension.html)

### Inferences
- Houdini route costs a commercial license (or Indie within the $100k/$1M limits) and is offline/editor-time; for a small team generating thousands of parts it is optional. Blender Geometry Nodes to glTF is free; either way, define sockets as named node transforms plus extras in your own blueprint data, and verify in a 1-day test that Blender empties with custom properties survive export and reach `_import_node`.
- Runtime glTF load is available but the recipe design (parts compiled to arrays) can skip it.

### Gaps
- Blender-to-Godot addon status 2026 (e.g., Blender glTF exporter node-extras behavior for empties): not verified. HEGo repository page returned 404; whether HEGo runs in exported games (vs editor) is not stated anywhere I read (assume editor/offline).
- Houdini current price/EULA text on third-party plugins: not read.

---

## 5. .NET geometry building blocks: licenses and status

### Takeaway
Clipper2 (Boost) was archived read-only on 28 Oct 2026 per its own repo page, with a successor repo and an announced move to C++ only; LibTessDotNet uses the SGI Free License B and MIConvexHull is MIT; Triangle.NET is NOT safely usable commercially; Sceelix is mixed MIT/LGPL; ProceduralToolkit is MIT but Unity-bound.

### Cited Findings
- Clipper2: license BSL-1.0 (Boost); C# is one of three languages (.NET Standard 2.0 library); NuGet `Clipper2`; the repo page shows it archived and read-only as of Oct 28, 2026, author retiring, Seth Hillibrand taking over at github.com/PolyClipping/Clipper2, and states Clipper "will, however, become a C++ only library," so C# support may not continue in the successor. — [AngusJohnson/Clipper2](https://github.com/AngusJohnson/Clipper2)
- LibTessDotNet: "SGI FREE SOFTWARE LICENSE B (Version 2.0)" (permissive, MIT-like but its own text, check legal fit), .NET Standard 2.0, 145 commits, no releases on GitHub (NuGet package listed), tagged for Unity. — [speps/LibTessDotNet](https://github.com/speps/LibTessDotNet)
- Triangle.NET: the Triangle project files carry Shewchuk's proprietary copyright header; the author says "I recommend not using this code in a commercial context"; no NuGet release because of the unclear license; companion viewer/rendering projects are MIT. **Avoid for a commercial game.** — [wo80/Triangle.NET](https://github.com/wo80/Triangle.NET)
- MIConvexHull: MIT; convex hull in 2, 3 and higher dimensions; page shows no releases or NuGet and does not mention Delaunay/Voronoi on that page. — [DesignEngrLab/MIConvexHull](https://github.com/DesignEngrLab/MIConvexHull)
- Sceelix: per-component licenses: Sceelix Engine MIT, Sceelix Designer LGPL v3, Sceelix Unity Plugin MIT; described as standalone procedural-generation software; repo page shows 97 commits, no clear recent activity date. **Designer is LGPL**; usability as a runtime library in Godot not established. — [Sceelix LICENSE.md](https://raw.githubusercontent.com/Sceelix/Sceelix/master/LICENSE.md); [Sceelix repo](https://github.com/Sceelix/Sceelix)
- ProceduralToolkit (Unity): MIT; MeshDraft, straight skeleton, building generator, Clipper and LibTessDotNet wrappers; README now requires Unity 6.6 or later; no lathe/sweep listed; Unity-specific shaders and packaging. — [Syomus/ProceduralToolkit](https://github.com/Syomus/ProceduralToolkit)
- Hypar Elements, geometry3Sharp/4Sharp, ManifoldNET: see the earlier note (license of Hypar not verified there either).

Godot built-ins
- `CSGPolygon3D` has three modes: Depth (extrude along -Z), Spin (rotate profile around Y, `spin_degrees`, `spin_sides` = lathe) and Path (extrude along a Path3D with `path_interval`, `path_rotation`, `path_joined`, UV settings); docs say CSG nodes are intended for level prototyping and have significant CPU cost versus a MeshInstance3D with a PrimitiveMesh. — [Godot docs: CSGPolygon3D](https://docs.godotengine.org/en/stable/classes/class_csgpolygon3d.html)
- `CSGShape3D.bake_static_mesh()` returns a baked static ArrayMesh from a CSG root (materials become extra surfaces); `bake_collision_shape()` returns a ConcavePolygonShape3D; `get_meshes()` returns [Transform3D, Mesh]; CSG updates are deferred one rendered frame, so await `process_frame` before baking; empty result if the node is not a CSG root. — [Godot docs: CSGShape3D](https://docs.godotengine.org/en/stable/classes/class_csgshape3d.html) (version added not stated)
- `Curve3D`/`PathMesh3D`/Goshapes: see earlier note. I did not fetch TubeTrailMesh, PrimitiveMesh classes or `Curve3D.get_baked_points` docs.

### Inferences
- A small in-house C# lathe/extrude/sweep/loft library (profile polylines, Clipper-style offsetting only if needed) plus LibTessDotNet or ear clipping for caps is license-clean. If Clipper2 C# is needed, vendor the last archived Boost-licensed source (permitted by BSL-1.0) rather than depend on an unmaintained NuGet feed; confirm the NuGet package's status separately.
- CSGPolygon3D Spin/Path with `bake_static_mesh()` is a no-dependency way to produce a lathe or sweep ArrayMesh at runtime (needs a scene-tree node, main thread, a one-frame delay), but docs discourage CSG beyond prototyping; engine-free C# generators are better for threaded generation.

### Gaps
- Not researched: marching cubes / dual contouring C# libraries and their licenses, Net3dBool, Hypar Elements license, TubeTrailMesh, existing C# lathe/loft/sweep helper libraries, whether the Clipper2 NuGet package is delisted or has a successor on NuGet.

---

## 6. Sockets/attachments and existing Godot modular builders

### Takeaway
No standard exists; the sources show glTF extras + a GLTFDocumentExtension as the import route and Starfield-style snap points as the UX model. I found no Godot modular-ship/weapon builder addon with a verifiable license in this pass.

### Cited Findings
- glTF extras reach Godot as metadata (see section 4); `GLTFDocumentExtension._import_node` can read them per node. — [Godot forum](https://forum.godotengine.org/t/gltf-import-how-does-one-get-metadata-extras/105711)
- `BoneAttachment3D` is Godot's built-in way to pin a node to a bone (warning about SkeletonModifier3D interactions). — [Godot docs: BoneAttachment3D](https://docs.godotengine.org/en/4.3/classes/class_boneattachment3d.html)
- Starfield uses snap points with class-compatibility rules (section 2). — [GameSpot guide (snippet)](https://Gamespot.com/articles/starfield-upgrade-modify-ships-guide/1100-6517298/)

### Inferences
- Define sockets in your blueprint data (id, local Transform, size class, allowed tags, mirror pairing) so the server can validate attachments without loading meshes; mesh-side markers are only a convenience for authoring. Starfield's mis-snap complaint suggests keeping sockets well spaced and adding a priority rule.

### Gaps
- No search for Godot addons ("modular weapon", "ship builder", Marker3D conventions) returned a usable project; not verified either way.

---

## 7. Procedural materials and stamps at runtime in Godot 4

### Takeaway
Godot supports up to 16 per-instance shader uniforms (scalars/vectors only) so a single shared material can carry recipe parameters; textures are chosen with a per-instance index into a texture array. Decals are Forward+/Mobile only with an 8-per-mesh cap on Mobile, so for stamps prefer baking into a texture or a shader. ambientCG and Poly Haven are CC0.

### Cited Findings
- "There is a practical maximum limit of 16 instance uniforms per shader"; only scalar/vector types, no textures or arrays; for texture selection pass a texture array as a normal uniform and a per-instance integer index (Compatibility renderer needs a `switch` for sampler arrays); `instance_index(0-15)` avoids clashes in multi-material meshes; set at runtime with `set_instance_shader_parameter` on a GeometryInstance3D (docs show GDScript only; the C# equivalent is `SetInstanceShaderParameter`, unconfirmed from this page). — [Godot docs: Shading language](https://docs.godotengine.org/en/stable/tutorials/shaders/shader_reference/shading_language.html)
- Decal: supported only in Forward+ and Mobile; "only 8 decals can be displayed on each mesh resource" on Mobile (flickers beyond that); no documented per-cluster limit; decals can't change a material's transparency; `albedo_mix`, `normal_fade`, `distance_fade_*`, `cull_mask` and `upper_fade/lower_fade` exist; filter mode is a global project setting. — [Godot docs: Decal](https://docs.godotengine.org/en/stable/classes/class_decal.html)
- Material Maker 1.4 is the Godot 4 port (Godot 4.4.1 target) with refined Godot/Unity/Unreal exports; export targets are user-definable templates; older docs say Godot export produced a SpatialMaterial `.tres`; I found nothing on exposing runtime parameters of an exported shader. — [DigitalProduction: Material Maker 1.4](https://digitalproduction.com/2025/10/13/material-maker-1-4-godot-4-port-flexible-ui-32-bit-baking.md); [Material Maker docs: Exporting Materials](https://rodzill4.github.io/material-maker/doc/export.html); [Material Maker docs: Material nodes](https://rodzill4.github.io/material-maker/doc/material_nodes.html) (snippets)
- ambientCG: all assets CC0 1.0, including commercial use and inclusion of raw files in a game; credit not required. — [ambientCG license](https://docs.ambientcg.com/license/)
- Poly Haven: all assets (HDRIs, textures, models) CC0, no attribution required, redistribution allowed; website content other than assets is protected; Terms prohibit scraping/data-mining the site without permission. — [Poly Haven license](https://polyhaven.com/license)
- Spore's player-driven procedural texturing (SIGGRAPH 2007) is the classic precedent for per-creature procedural texture assembly. — [SIGGRAPH history entry](https://history.siggraph.org/learning/player-driven-procedural-texturing-by-debry-goffin-hecker-quigley-shodhan-et-al/)

### Inferences
- Material design that fits 16 instance uniforms: e.g. 4 floats (hue/primary tint packed, secondary tint, wear amount, pattern index/scale) plus 2 vec4 for palette; pass crafter stamp as an atlas index plus UV transform, rendered in-shader from a texture array, avoiding Decals for typical items. A Decal is a good fit only for one-off big marks on structures.
- Triplanar/wear-from-vertex-color/baked-curvature details were not sourced; treat as common practice, to be prototyped.

### Gaps
- Not researched: texture-array size limits and mobile compatibility, triplanar performance, vertex-color wear masks, baked curvature, per-cluster Decal limits in Forward+, Material Maker graph evaluation at runtime (my read: not offered).

---

## 8. Modern crafting-heavy successors (what exists as of late 2026)

### Takeaway
Quality-from-input-stats crafting is back in 2026 games (Star Citizen 4.7, Stars Reach, Dune: Awakening in a reduced form); appearance remains handled by fixed models, variants and customization stations.

### Cited Findings
- Star Citizen Alpha 4.7 (second major 2026 update) added crafting through an Item Fabricator; first version covers FPS weapons and armor; hundreds of blueprints incl. variants; blueprints are account-bound and kept through death, mostly from missions; mined resources carry quality 0-1000 (sources disagree on 0 vs 1), higher input quality yields better outputs, some blueprints can give negative stats below a threshold, mixed qualities average; refining preserves quality; items can be dismantled; CIG calls it a foundation, and only some resources feed blueprints so far. — [Neowin: Alpha 4.7](https://www.neowin.net/news/star-citizen-alpha-47-lands-with-an-inventory-rework-crafting-system-and-more/); [The Impound guide](https://theimpound.com/blogs/guides/star-citizen-crafting-guide) (secondary guide)
- Dune: Awakening: weapons/armor come in five quality tiers; higher-difficulty dungeons raise odds of better schematics; augment slots limited by crafting specialization traits; appearance via "Recustomizer" rooms and trainer-armor customization variants (fan guide says variants are full visual redesigns applicable to one item or all of a type); vehicles (sandbike, ornithopter, quad, tank) crafted in Vehicle Fabricators with per-part customization via a Customization Module (fan guide). — [Dune Awakening Chapter 3 notes (hosting blog)](https://www.bisecthosting.com/blog/dune-awakening-chapter-3-update-patch-notes-specs-gear-augments); [DTGRE customization guide](https://www.dtgre.com/2025/06/dune-awakening-customization-guide-gear-vehicles.html?m=1) (secondary sources)
- Pax Dei: building uses server-side "area managers" controlling props/pieces and integrity calculations; no source found on sub-component quality effects. — [Pax Dei: Tech Insights, our Building System](https://playpaxdei.com/en-us/news/behind-the-scenes/tech-insights-our-building-system) (title and snippet only; page not read)
- Mortal Online 2: official site claims thousands of materials and "billions of possible combinations"; item quality rises with skill; extraction output quality fixed, amount varies. — [MO2 forum: crafting information update](https://www.mortalonline2.com/forums/threads/website-update-crafting-information.451) (snippet; marketing claim)

### Inferences
- The 0-1000 quality range used by Star Citizen 2026 mirrors SWG's 0-1000 resource scale; averaging-of-inputs and refine-preserves-quality are the same ideas. Visual change from quality in these titles is limited; none found generates mesh from crafting inputs.

### Gaps
- No primary source read for New World, Albion Online, Fallout 76, Wurm, Eco; Pax Dei and MO2 appearance systems unresolved; Funcom official notes not read.

---

## 9. Determinism, caching and instancing

### Takeaway
Basic IEEE-754 arithmetic is reproducible across common hardware, but transcendental functions (sin/cos/sqrt via libm, FMA contraction) are not; for a recipe that must produce the same mesh on every client, hash the integer recipe and either tolerate cross-machine float differences in visuals (never in game rules) or use fixed-point/own trig. Cache generated meshes under `user://`; reuse Mesh resources and MultiMesh for identical items.

### Cited Findings
- Basic IEEE-754 ops are generally consistent; transcendental functions are only required to be accurate within a few ULPs and can differ across libraries; compilers using fused multiply-add can change results; Box2D's author required disabling FMA (`-ffp-contract=off`), avoiding fast-math and implementing `atan2f` in software for cross-platform determinism; Frontier's GDC 2024 talk concluded cross-platform determinism is possible with constraints and tooling. — [Box2D: Determinism](https://box2d.org/posts/2024/08/determinism/); [Gaffer On Games: Floating Point Determinism](https://gafferongames.com/post/floating_point_determinism); [GDC 2024 slides: Cross-Platform Determinism (Frontier)](https://media.gdcvault.com/gdc2024/Slides/GDC+slide+presentations/Pollard_Bradley_CrossPlatformDeterminism+2024-03-26+09.34.19.pdf) (snippets)
- Godot: no determinism guarantee for its physics engines (forum Q&A); the Klotho Godot .NET addon uses 32.32 fixed-point and a seeded RNG with hash-verified sync (needs Godot 4.4+ .NET). — [Godot Q&A: client and server same physics](https://ask.godotengine.org/53987/feasible-run-physics-simulation-client-server-same-result); [Klotho asset](https://godotengine.org/asset-library/asset/5234) (snippets)
- Saving a generated ArrayMesh: the docs example uses `ResourceSaver.save(mesh, path, FLAG_COMPRESS)` (compression applies to binary formats like `.res`); after export, only `user://` is writable; save the mesh resource, not the MeshInstance3D node. No benchmark of load vs regeneration found. — [Godot docs: Using the ArrayMesh](https://docs.godotengine.org/en/4.5/tutorials/3d/procedural_geometry/arraymesh.html); [Godot forum: auto-save generated resources](https://forum.godotengine.org/t/how-to-auto-save-generated-resources-with-rest-of-scene/92204); [ResourceSaver docs](https://docs.godotengine.org/en/latest/classes/class_resourcesaver.html) (snippets)
- Godot docs recommend sharing a Mesh across instances and MultiMesh for "thousands" of instances at close range (see section 3). — [MeshInstance3D docs](https://docs.godotengine.org/en/stable/classes/class_meshinstance3d.html)
- NMS fan/analyst claim that all players share the same seed (so same contents), and that the seed fully determines parts, colors, textures, decals (fan observation). — [Rolling Stone summary](https://www.rollingstone.com/culture/culture-news/no-mans-sky-how-games-are-building-themselves-104779/); [Game Developer](https://gamedeveloper.com/programming/what-the-code-of-i-no-man-s-sky-i-says-about-procedural-generation)

### Inferences
- Make the recipe the canonical record (blueprint id, integer parameters, material ids, stamp id, 64-bit seed) and hash it with a fixed serializer (e.g. SHA-256 truncated) for cache keys and for dedup across players. Use an integer-seeded PRNG you own (not `System.Random` across runtime versions) and keep generator math in `double` with a final quantization of vertex positions (e.g. to 1/1024 units) so small cross-machine differences vanish; collision/physics-relevant shapes should come from parameters the server also knows.
- Whether a cache load beats regeneration depends on mesh size; measure both.

### Gaps
- No Godot-specific data on float differences between Windows/Linux/ARM in .NET; no ArrayMesh save/load timings; `System.Random` stability across .NET versions not sourced here.

---

## 10. Vehicles in Godot 4.4-4.8 with Jolt

### Takeaway
Jolt is built in since 4.4 and the default for new projects in 4.8 docs; `VehicleBody3D` is documented as having known issues and not meant for realistic physics; the practical open-source route is a raycast-suspension addon (GEVP, MIT) or custom RigidBody3D integration. I found no source on cross-machine determinism of Godot vehicle physics.

### Cited Findings
- Jolt was added as an alternative physics engine in 4.4; 4.8 docs: "By default, new projects will use it"; the old Godot Jolt extension is in maintenance mode; Jolt differences: ray-cast `face_index` is -1 unless enabled (costs ~25% more memory for ConcavePolygonShape3D), some joint properties unsupported, contact impulses estimated, "Run On Separate Thread" experimental. — [Godot docs: Using Jolt Physics (4.8)](https://docs.godotengine.org/en/4.8/tutorials/physics/using_jolt_physics.html)
- In 4.5 docs the built-in Jolt module was described as not finished and lacking parity (now superseded by the 4.8 text above). — [Godot docs 4.5: Using Jolt Physics](https://docs.godotengine.org/en/4.5/tutorials/physics/using_jolt_physics.html) (snippet)
- `VehicleBody3D` = RigidBody3D with a raycast-vehicle system; "known issues and is not designed to provide realistic 3D vehicle physics"; advises writing your own integration with CharacterBody3D or RigidBody3D for advanced physics; gears not simulated; keep origin (center of gravity) low. — [Godot docs: VehicleBody3D](https://docs.godotengine.org/en/stable/classes/class_vehiclebody3d.html)
- A godot-jolt maintainer declined to add Jolt's own vehicle constraints (focus on the drop-in physics API); a commenter offered an implementation. — [godot-jolt discussion #741](https://www.Github.com/godot-jolt/godot-jolt/discussions/741) (snippet; older)
- Godot Easy Vehicle Physics (GEVP): MIT, raycast rigid-body vehicle, tire grip assists, traction control, ABS; works in Godot Physics and Jolt; README says Godot 4.2+; recommends physics tick of 120 Hz or more and notes behavior changes with tick rate; no stated support for tracked or hover vehicles; no releases listed. — [DAShoe1/Godot-Easy-Vehicle-Physics](https://github.com/DAShoe1/Godot-Easy-Vehicle-Physics)
- Far-from-origin float precision worsens physics accuracy in Godot (troubleshooting docs), relevant to large worlds. — [Godot docs: Troubleshooting physics](https://docs.godotengine.org/en/4.5/tutorials/physics/troubleshooting_physics_issues.html) (snippet)

### Inferences
- For player-built modular vehicles with server validation: use a very simple authoritative model (server-side mass, thrust, drag computed from parts; client prediction with the same parameter-driven code) rather than depending on engine vehicle physics; engine raycast vehicles are a client feel layer at best given no determinism guarantee.

### Gaps
- No tracked/hover vehicle examples in Godot found; no sources on Godot Jolt VehicleBody3D behavior (4.4-4.8 issue tracker) or on Jolt's own determinism claims (Jolt supports cross-platform determinism when built for it, but Godot's build is not documented to enable it; not sourced here).

---

## Not covered (explicit list for the report writer)
Spore mesh internals; Space Engineers/KSP/Elite/Destiny/Fallout 4/Black Desert/Guild Wars dye/Enshrouded/Valheim/Star Citizen modular tooling; New World, Albion, Wurm, Eco, Fallout 76 crafting; NMS original code-analysis post and GDC video; Tiny Glade dedicated tech talk; SKINR moderation policy; marching-cubes/dual-contouring C# libs; Hypar license; texture-array/triplanar/wear-mask practice; Godot modular-ship/weapon addons; Blender Geometry Nodes pipeline details; any Godot determinism/ArrayMesh load-time benchmark.
