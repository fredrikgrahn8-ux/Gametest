# Spatial partitioning, seamless-world server architectures, interest management and Godot MMOs (as of 2026-12-16)

Coverage note: about 20 tool calls, mostly search snippets plus a few page fetches. Many systems named in the brief (Coherence, HyperScale, WoW/GW2, Pax Dei, BitCraft, New World, ESO, Kinetic/HeroEngine, Unreal Iris/multi-server, Unity distributed authority, Pitaya, NoahGameFrame, Zinx, Nakama, Lightyear/naia, Rivet) were NOT researched and are listed under Gaps. Unverified items are marked.

## 1. Commercial and known systems: what each chose, and the lessons

### Takeaway
Shipped seamless-world designs are rare. Only BigWorld-style dynamic cells and EVE-style static node-per-system are proven in production. Star Citizen's server meshing is static and live (Dec 2024) with dynamic still not live in Aug 2026. SpatialOS, Dual Universe and Ashes of Creation (dynamic gridding) are failures or unproven. No source found shows Voronoi cells in any shipped game.

### Cited Findings
- **BigWorld (dynamic cells, 2012 docs)**
  - Cells divide a space geometrically and do not overlap. Each cell owns the entities inside its boundaries. A CellApp runs one or more cells. — [BigWorld server overview ch04 (3rd-party mirror of 2.1 docs)](https://howarduong.github.io/github.io/doc/html/server_overview/ch04.html)
  - A ghost is a copy of a neighbour cell's entity. An entity within "ghost distance" of a boundary gets a ghost on the neighbouring cell. Ghost distance equals AoI distance. The real entity updates its ghosts. — [same](https://howarduong.github.io/github.io/doc/html/server_overview/ch04.html)
  - CellAppMgr balances load by resizing cells: an overloaded cell shrinks, an underloaded one grows. Client update packets go out about 10 times a second by default. Each CellApp runs on its own CPU in production. — [same](https://howarduong.github.io/github.io/doc/html/server_overview/ch04.html)
  - Cells re-check their real entities about once a second and message neighbours to add or remove ghosts. — [BigWorld server overview PDF](https://howarduong.github.io/github.io/doc/server_overview.pdf)
  - A Chinese blog says the cells are managed with a BSP tree, split and merged periodically by load. Secondary source; the BSP claim was not confirmed in official docs, and the kd-tree term in the brief is unconfirmed. — [Juejin blog](https://juejin.cn/post/7429306052069326848)
  - The 2.1 docs say nothing on boundary hysteresis or numeric limits.
- **Star Citizen (static meshing live, dynamic not)**
  - Definitions: static = servers pre-allocated and unchangeable. Dynamic = a busy area is subdivided across as many servers as needed. — [Star Citizen Wiki: Server meshing](https://starcitizen.tools/index.php?title=Server_meshing)
  - Mar 2024: 800-player test. Oct 2024: Test E at 1,000 concurrent, pushed to a 2,000 cap to "shake-out new crashes". Dec 2024: meshing live in Alpha 4.0 preview at 500 players per shard. — [same](https://starcitizen.tools/index.php?title=Server_meshing)
  - Aug 2026 Chairman letter: instancing in patch 4.10 is the first dynamic-meshing use case. CIG calls the current state "Quasi Dynamic Server Meshing" because persistent-universe territories are not yet subdivided. — [Chairman letter 2026-08-27](https://starcitizen.tools/Comm-Link%3ALetter_from_the_Chairman_-_2026-08-27) (via search summary; the page itself was not fetched)
  - Feb 2026: the CTO reported 51 of about 73 DSM issues resolved. — [MassivelyOP 2026-02-06](https://massivelyop.com/2026/02/06/star-citizen-cto-outlines-progress-on-server-meshing/)
  - Reported loss of key meshing staff and layoffs; the date is unconfirmed. — [Wccftech](https://wccftech.com/star-citizen-dev-has-reportedly-lost-integral-staff-on-server-meshing-team-hit-with-more-layoffs/)
  - The wiki's Criticisms section says dynamic meshing has been called technically impossible and unnecessary. — [wiki](https://starcitizen.tools/index.php?title=Server_meshing)
  - The wiki page gave no replication-layer detail (only a link). The replication layer and entity graph were not read.
- **SpatialOS (Improbable)**
  - Jan 2019: Unity-Improbable ToS dispute. Improbable said existing SpatialOS-on-Unity games were in breach; Unity disputed this. Improbable set up a partner fund and pledged to open-source the GDK under MIT. — [The Register](https://www.theregister.com/2019/01/10/unity_cloud_improbable), [PC Gamer](https://www.pcgamer.com/uk/spatialos-games-on-unity-are-at-risk-because-of-a-licensing-change/)
  - Automaton went into administration; Worlds Adrift and Mavericks were cancelled or ended. — [MassivelyOP](https://massivelyop.com/2019/01/10/improbable-and-unitys-spat-over-spatialos-threatens-dozens-of-mmos-including-worlds-adrift/), [Yahoo/Bloomberg](https://au.finance.yahoo.com/news/softbank-backed-effort-revolutionize-gaming-060025319.html)
  - A later critical piece says that after five years practically all SpatialOS games failed without much attention. — [mein-mmo](https://mein-mmo.de/en/a-new-mmo-should-save-the-genre-but-scavengers-flops-on-steam-and-the-dream-of-vast-worlds-dies,825739)
  - Improbable's own GDC 2018 comments leaned toward smaller, lobby-based games. — [MassivelyOP GDC 2018](https://massivelyop.com/2018/03/29/gdc-2018-exploring-spatialos-with-improbable-cco-bill-roper/)
  - Current (2026) SpatialOS/GDK status was not established.
- **Hadean / Aether Engine**
  - Aether Engine is now "Hadean Simulate", a cloud-first distributed simulation engine. It divides spatial simulations into cells with octree technology. The company now markets mainly to defence. This is vendor marketing, with no independent scale evidence. — [Hadean](https://hadean.com/hadean-our-technology), [Hadean defence](https://hadean.com/hadean-for-defence)
  - EVE: Aether Wars (a CCP/Hadean tech demo) exists as a devblog. Its numbers were not read. — [EVE forum devblog](https://forums.eveonline.com/t/devblog-introducing-a-new-tech-demo-eve-aether-wars/144320.md)
- **EVE Online (static: one solar system per node, plus time dilation)**
  - TiDi slows the in-system game clock when a node is overloaded; the floor is 10% speed. Large fights ran at the 10% floor. CCP moves other systems on the node away from the fight. CCP says TiDi does not solve everything. — [CCP: Introducing TiDi](https://eveonline.com/article/introducing-time-dilation-tidi), [PC Gamer](https://www.pcgamer.com/eve-onlines-mad-time-dilation-tech-beats-lag/), [Slashdot 3,000-player battle](https://games.slashdot.org/story/13/01/29/2157234/how-eve-online-dealt-with-a-3000-player-battle)
  - One report puts a fight above 6,000 pilots. A "6VDT-H" battle summary exists at [CCP](https://www.eveonline.com/de/news/view/battle-for-6vdt-h) and was not read.
- **Dual Universe (Novaquark)**
  - Original pitch: one universe, no instances, regions subdivided by population density. Official servers closed 2025-08-27. The game continues as community-hosted "myDU" using released server code. — [MassivelyOP 2022 launch](https://massivelyop.com/2022/09/24/some-assembly-required-what-to-expect-from-dual-universes-september-27-wipe-and-launch/), [mein-mmo](https://mein-mmo.de/en/scifi-mmo-wanted-to-compete-with-star-citizen-announces-its-end-after-just-3-years-now-players-are-supposed-to-keep-it-alive,1514369)
  - No technical post-mortem was found, and "CSSC" was not found at all.
- **Ashes of Creation (Intrepid, "dynamic gridding" / IntrepidNET)**
  - Dynamic gridding means splitting and merging game-server "grids" within a realm. It was first shown in the 2024 Alpha Two preview. — [Icy Veins](https://www.icy-veins.com/ashes-of-creation/news/accomplishments-and-focus/)
  - Early Access launched 2025-12-11. Game Informer reported in Feb 2026 that Intrepid was shutting down, with layoffs. A June 2026 headline mentions cross-complaints. Whether dynamic gridding ever worked live was not established. — [Game Informer 2026-02-02](https://gameinformer.com/2026/02/02/report-ashes-of-creation-developer-intrepid-studios-shuts-down-weeks-after-the-mmos), [Notebookcheck](https://www.notebookcheck.net/Entire-studio-shuttered-One-of-the-most-ambitious-MMOs-of-recent-years-collapses-two-months-after-launch.1217876.0.html)
- **MultiPaper / Folia (Minecraft)**
  - Folia splits loaded chunks into independently ticking regions. Regions that border each other eventually merge, and regions holding multiple independent areas split where possible. On a split, the new regions inherit the parent's tick; on a merge, an offset keeps relative deadlines. Cross-region data access is forbidden, so plugins must use region-aware schedulers. — [Folia region logic](https://docs.papermc.io/folia/reference/region-logic), [Folia overview](https://docs.papermc.io/folia/reference/overview)
  - MultiPaper was not researched.
- **Photon in-house MMO backend (Go, 2026 blog)**
  - Dynamic node partitioning that can take any shape. Nodes start and stop at runtime, and a hot node can move to an isolated process. An overlap zone lets neighbours predict and reconcile entities they do not own. Per-player gateway doing AOI at 30 Hz. 30 Hz ECS node simulation. Double-precision coordinates. A layer guarantees exactly-once operations during transfer, and a shared clock lets in-flight objects carry their time. — [Photon blog](https://blog.photonengine.com/building-a-seamless-mmo-backend-across-machines/)
  - Demo was two star systems on two machines. It states that 10,000 players forced into one spot would overload a node. It gave no benchmarks. It says layering (duplicate zone copies) is the hotspot fallback. It reports that .NET GC pauses made C# unreliable for the sustained simulation loop (vendor claim, one team's experience) and chose Go. This is directly relevant to the .NET server plan and should be measured.

### Inferences
- The ones that work in production (BigWorld games, EVE) accept a hard cap per space and use either resizing along simple geometric cuts or time dilation. The ones that promised "no limit" (SpatialOS, Dual Universe, Ashes) did not deliver commercially.
- Even CIG, with years of funding, shipped static meshing first and still has not shipped dynamic subdivision of one territory as of Aug 2026.
- A dense-spot fallback (layering, TiDi or a cap) is needed whatever the partition scheme, because no partition splits a single point.

### Gaps
- Not researched: Coherence, MetaGravity/HyperScale, WoW/GW2 megaserver and phasing, Pax Dei, BitCraft/SpacetimeDB, New World, ESO, Kinetic/HeroEngine, Unreal Iris and multi-server replication, Unity distributed authority.
- Star Citizen replication layer and entity-graph internals were not read.
- 2026 SpatialOS status; Dual Universe CSSC; BigWorld official source on BSP versus kd-tree and hysteresis.

## 2. Is Voronoi used in shipped MMOs, and how does it compare with kd-tree/BSP and grid

### Takeaway
Voronoi appears in academic P2P overlay work (VON, VAST, Voronoi State Management). I found no shipped MMO using Voronoi cells. Production systems use BSP-like cuts (BigWorld), static zones, or fixed grids with dynamic assignment.

### Cited Findings
- VON (Hu, Chen, Chen, IEEE Network 2006) is a Voronoi-based overlay that keeps peer topology by exploiting locality of interest. — [VON paper](https://typeset.io/pdf/von-a-scalable-peer-to-peer-network-for-virtual-environments-34llq742sv.pdf)
- Voronoi State Management (Hu, Chang, Jiang, VAST TR 2007) splits the world into Voronoi regions, picks capable clients as arbitrators for each region, and shifts boundaries and adds arbitrators to balance load. It is a P2P design aimed at replacing server clusters. — [VAST-TR-02-2007](https://vast.sourceforge.net/docs/pub/VAST-TR-02-2007.pdf)
- Hu's later work moved to spatial publish-subscribe overlays. A 2020 Stellenbosch thesis tested VAST on Minecraft traffic. — [VAST publications](https://vast.sourceforge.net/publication.php.html), [Smith 2020](https://scholar.sun.ac.za/bitstream/handle/10019.1/108007/smith_vast_2020.pdf?sequence=2)
- Sirikata (research virtual world) used a distributed split-axis kd-tree for its space server partitioning, for comparison. — [Sirikata USENIX 2012](https://www.cs.princeton.edu/~mfreed/docs/sirikata-usenix12.pdf) (surfaced in search; not read in depth)
- Hadean's engine uses an octree for cells (see section 1), so even the most visible modern "spatial engine" is not Voronoi. — [Hadean](https://hadean.com/hadean-our-technology)
- The search found no newer VSM implementation and no commercial use.

### Inferences
- Voronoi's main attractions (easy neighbour discovery by Delaunay duality, shapes that follow load centroids) come from P2P settings where there is no central authority. With a central cell manager, a BSP/kd-tree or grid gets the same balancing with simpler geometry.
- Likely costs of Voronoi cells (my reasoning, not from sources): ownership is a global function of all sites, so every site move re-assigns entities along several borders at once. Borders are arbitrary-angle, so ghost-region and "which cell owns this point" tests are costlier than axis-aligned ones. Moving sites cause a constant migration flux. Weighted power diagrams add more state. Kd-tree and grid cut cleanly, and their border sets are small and predictable.
- A fixed grid with dynamic square assignment (the fallback in the proposal) is the best-matched pattern to what the shipped systems do (static zones, node assignment by load). It avoids moving borders altogether; only assignment changes.
- Folia is the closest proven analogue of "merge/split on load with a hard no-cross-access rule"; it works because Minecraft regions are chunk-aligned squares, not Voronoi.

### Gaps
- No quantitative comparison (hand-off rate, ghost overhead, rebalancing cost) of Voronoi versus kd-tree versus grid was found. The 2000s dynamic load-balancing surveys and papers were not retrieved.

## 3. Open-source implementations

### Takeaway
Nothing found is a drop-in .NET seamless-world solution. Channeld (Go) is the closest in concept. KBEngine and GoWorld are BigWorld-like but not .NET. AOI libraries for .NET are small and immature.

### Cited Findings
- **channeld** (Go; repo at metaworking/channeld, mirrored at channeldorg and indiest)
  - Apache-2.0, 66 stars, 17 forks, 454 commits, 3 open issues, 12 open PRs when fetched. The page showed no last-commit date. — [GitHub](https://github.com/metaworking/channeld)
  - A gateway built around channels and pub/sub interest management. Its goal is a seamless world composed of distributed dedicated servers. "Backend servers load-balancing with auto-scaling" is listed as work in progress. Integrations: Unity (Mirror) and Unreal plug-ins, protobuf over TCP, KCP or WebSocket. Its target of 10K connections and 100K messages per second on one node is a goal, not a measurement. — [GitHub](https://github.com/metaworking/channeld)
  - The Go docs show a spatial controller that checks entity handover between channels. — [pkg.go.dev](https://pkg.go.dev/github.com/metaworking/channeld/pkg/channeld)
  - There are no Godot or .NET integrations. Maintenance state is unclear (low star count).
- **KBEngine** (C++ core, Python logic): an open-source MMO server engine described as multi-process distributed with dynamic load balancing. The README claims were seen only on forks; maintenance status and AOI algorithm were not verified. — [kbengine fork README](https://github.com/isuhao/kbe)
- **GoWorld** (Go): a dispatcher, games and gates architecture; spaces and entities with AOI; hot reload. Maintenance status was not verified. — [xiaonanln/goworld](https://github.com/xiaonanln/goworld)
- **Godot Tiny MMO** (SlayHorizon): MIT, 301 stars, 82 forks, GDScript. Gateway, master and world servers; a world server hosts multiple maps and instances; grid-based interest management on large maps; calls itself experimental. No player-count claims, and no seamless cross-server partition. — [GitHub](https://github.com/SlayHorizon/godot-tiny-mmo)
- **.NET and Unity AOI pieces:** SetNet.StateSync.SpatialGrid on NuGet (grid AOI for a small .NET state-sync library); GridForge (C# spatial-hash NuGet, voxel focus); benjitrosch/spatial-hash (MIT, tiny). — [NuGet SetNet](https://www.nuget.org/packages/SetNet.StateSync.SpatialGrid), [GridForge](https://github.com/mrdav30/gridforge)
- **Mirror** (Unity, C#) ships spatial hashing and hex spatial hashing interest management. Its docs say that in early uMMORPG tests the hash was 30x faster than distance checks. — [Mirror docs](https://mirror-networking.gitbook.io/docs/manual/interest-management/spatial-hashing)

### Inferences
- For a .NET stack, expect to write the cell manager, ghosting and handover yourself. The reusable parts are algorithms and architecture (BigWorld's real/ghost split, Folia's merge/split rules, channeld's handover concept), not code.
- A grid AOI is about 100 lines of C#, so a dependency is probably not worth it.

### Gaps
- Not researched: Pitaya, NoahGameFrame, Zinx, Nakama, Lightyear/Bevy, naia, Rivet. Maintenance dates and licenses for KBEngine and GoWorld were not checked. Any .NET fork of channeld was not checked.

## 4. Interest management (AOI) algorithms and costs

### Takeaway
Grid or spatial-hash AOI is the common, cheap choice. I found no hard published cost figures at 150-300 players per process or siege scale.

### Cited Findings
- Mirror documents spatial hashing and hex spatial hashing; the 30x speed-up over distance checks is its own early-test claim. — [Mirror](https://mirror-networking.gitbook.io/docs/manual/interest-management/spatial-hashing)
- BigWorld ties ghost distance to AoI distance and updates clients about 10 times a second by default. — [BigWorld](https://howarduong.github.io/github.io/doc/html/server_overview/ch04.html)
- The Photon backend uses a per-player gateway doing AOI at 30 Hz with changed-field deltas. — [Photon](https://blog.photonengine.com/building-a-seamless-mmo-backend-across-machines/)
- A guide notes that siege-scale zones make each tick costlier but gives no figure (low-authority source). — [Albion search result, low authority](https://mmos.com/news/albion-online-new-outland-zones-midseason)
- Fiat: the Godot forum tech-demo post found the built-in ENet high-level API failing at about 80-100 clients. — see section 6.

### Inferences
- An in-game "signature" (detectability) rule can be an extra predicate on top of a grid or spatial-hash candidate set: coarse spatial filter first, then the signature test. It fits the BigWorld model, where AoI radius sets ghost distance. In that model ghost distance must be at least the largest possible detection radius, so a long-range signature rule inflates ghost zones. That coupling is my reasoning, not from a source.
- Tab-target combat relaxes requirements: no lag-compensated hit tests, no rewind of physics, and a cross-cell ability can be an event sent to the owning cell. The sources did not discuss this.

### Gaps
- Cross-linked-list and tower AOI (KBEngine) were not confirmed. No benchmark of AOI cost per process was found. Octree and visibility-based AOI libraries were not surveyed.

## 5. Entity handoff and cross-boundary interaction

### Takeaway
Patterns that appear in sources: ghosts with a real owner (BigWorld), overlap-zone prediction (Photon), and Folia's no-cross-region-access rule with deferred merges. Duplication exploits and transactions were not covered by any source I read.

### Cited Findings
- BigWorld: the real entity migrates when it leaves its cell and tells its base its new address, so the base and any proxy can still reach it. — [BigWorld](https://howarduong.github.io/github.io/doc/html/server_overview/ch04.html)
- Photon: clients only see authoritative state. A layer ensures each entity operation executes exactly once and is never lost during transfer. A shared clock carries in-flight objects. A persistence service sits between nodes and the database. — [Photon](https://blog.photonengine.com/building-a-seamless-mmo-backend-across-machines/)
- Folia: merges can be deferred until the source region finishes ticking, and a deferred merge goes only from a non-ticking region into a ticking one. On a split or merge, tick state is carried so scheduled deadlines stay the same. — [Folia region logic](https://docs.papermc.io/folia/reference/region-logic)
- channeld has a spatial controller that checks entity handover between channels as spatial info changes. — [pkg.go.dev](https://pkg.go.dev/github.com/metaworking/channeld/pkg/channeld)
- The Star Citizen instancing, hand-off and transit work is mentioned only as a bug source ("transit work", freight elevator issues) in news. — [MassivelyOP](https://massivelyop.com/2026/02/06/star-citizen-cto-outlines-progress-on-server-meshing/)

### Inferences
- Two-phase handover (prepare at destination, commit, then drop at source), with a persistent owner record updated once, is the standard way to avoid duplication, but I have no source here and it should be checked against the BigWorld source or a distributed-systems reference.
- Border hysteresis is needed to stop ping-pong handovers. Sources did not state what values to use.
- Keeping a group in one cell is not documented by any source I read; it is a proposal-specific choice.

### Gaps
- No source on duplication exploits, cross-cell transactions or hysteresis values. A GDC or CCP/CIG talk on handover failures was not located.

## 6. Godot MMO projects and experience reports

### Takeaway
I found no shipped commercial MMO on Godot. Evidence is hobby demos, templates and forum reports. The one concrete scale datum says the high-level API over ENet broke at roughly 80-100 clients in a single world instance.

### Cited Findings
- A Godot 4.4.1 C# MMO tech demo: client and server from one project with two export presets; first ENet via the high-level API, then Telepathy TCP with a custom layer. With ENet, around 80-100 concurrent clients caused CPU spikes then mass disconnects on a 2 vCPU, 2 GB Linux VM with bots on six machines. Telepathy was more stable and moved the bottleneck to the client; no max count or tick rate was given. The team found C# profiling in Godot lacking and concluded that the high-level API plus ENet is insufficient for high-concurrency single-instance MMOs. They did not optimise replication filtering. — [Godot forum post](https://forum.godotengine.org/t/our-experience-building-an-mmo-tech-demo-with-godot-4-4-1-net-c/134348)
- Godot Tiny MMO (MIT, GDScript, 301 stars): gateway/master/world servers, grid interest management; experimental, no benchmarks. — [GitHub](https://github.com/SlayHorizon/godot-tiny-mmo)
- Godot supports headless dedicated-server exports. Guides advise keeping the server stateless and putting persistence in a separate backend via REST. — [Supercraft guide](https://gsb.supercraft.host/blog/godot-multiplayer-dedicated-server-backend/) (vendor guide, low authority)
- Other pointers found but not read: a Godot 3D MMO architecture dev.to series — [DEV](https://dev.to/petervanderhook/godot-3d-mmo-server-and-network-infrastructure-authentication-and-security-gameserver-sharding-48kh); DVMMO — [GitHub](https://github.com/ProfessionallyEvil/DVMMO); a Godot forum architecture thread — [forum](https://forum.godotengine.org/t/multiplayer-server-architecture-question/143338).

### Inferences
- Since the stack is Godot clients with standalone .NET servers, the Godot networking limit mostly falls on the client side; the cell servers do not need Godot at all, which sidesteps the headless-server limits.
- The Photon post's GC finding is about a similar server-side loop and is a risk to test early in .NET (allocation-free tick loops, server GC settings). The Photon post is one team's account and unverified.

### Gaps
- No shipped Godot MMO with a known player count was found. Godot showcase, itch and Steam searches were not done. Whether Godot 4.7 changed networking was not checked.

## 7. Realistic numbers: players per process and tick rates

### Takeaway
Few hard numbers exist. Only EVE's TiDi floor, Star Citizen's per-shard counts, BigWorld's 10 Hz default and Photon's 30 Hz are sourced.

### Cited Findings
- BigWorld: about 10 Hz client updates by default; one CellApp per CPU. — [BigWorld](https://howarduong.github.io/github.io/doc/html/server_overview/ch04.html)
- Photon backend: 30 Hz simulation and replication; no player-per-node figure. — [Photon](https://blog.photonengine.com/building-a-seamless-mmo-backend-across-machines/)
- Star Citizen: 500 players per shard (Dec 2024); tests with 800 (Mar 2024) and 1,000 to 2,000 (Oct 2024). — [SC wiki](https://starcitizen.tools/index.php?title=Server_meshing)
- EVE: 3,000-player battle ran at the 10% TiDi floor; one report of 6,000+ pilots in a system. — [Slashdot](https://games.slashdot.org/story/13/01/29/2157234/how-eve-online-dealt-with-a-3000-player-battle), [PC Gamer](https://www.pcgamer.com/eve-onlines-mad-time-dilation-tech-beats-lag/)
- Albion Online: a secondary summary says each regional simulation runs on a single server core (not verified against a primary source). A 2016 Quo Vadis talk by David Salz exists. No official players-per-instance or tick figure was found. — [Unity case study](https://unity.com/blog/albion-online-cross-platform-pvp-mmo-architecture), [Quo Vadis slides](https://es.slideshare.net/davidsalz54/albion-online-software-architecture-of-an-mmo-talk-at-quo-vadis-2016-berlin)
- Generic norm quoted by one guide: 15-30 Hz for open-world combat. Not Albion-specific, low authority.
- Godot ENet breakdown at about 80-100 clients in one instance (see section 6).

### Inferences
- A budget of 150-300 players per process at 10-30 Hz is consistent with what the sources show (BigWorld one cell per CPU, Photon 30 Hz), but no source states a verified per-process player figure for target-based combat.
- A siege of hundreds in one spot cannot be fixed by partition. Plan for TiDi-style slowdown or a per-cell cap; the Photon post says the same about a 10,000-player spot.

### Gaps
- No sourced WoW, SWG, or Albion players-per-process or tick numbers. The Albion Quo Vadis slides were not fetched.
