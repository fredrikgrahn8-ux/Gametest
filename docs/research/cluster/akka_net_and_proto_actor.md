# Akka.NET and Proto.Actor as the cluster runtime for a .NET MMO server cluster (research as of 2026-12-16)

Method note: primary pages (getakka.net docs, GitHub API/releases, NuGet, petabridge.com, proto.actor-related GitHub files) were fetched and read; WebSearch snippets were used only to find pages. Several fetches returned 404 or were summarized by a small model, so exact wording is paraphrase. Anything not confirmed is in the Gaps lists. The earlier notes (`Godot MMO befintliga resurser/backend_frameworks_and_services.md`) only covered license/overview and said versions were not retrieved; this note supplies them.

Capability legend used in Inferences: **OOTB** = provided out of the box; **CUSTOM(n)** = possible with custom code (n = small/medium/large); **NOT SUITABLE**.

---

## 1. Version, cadence, license, governance, support pricing, .NET requirements, Hosting/Management

### Takeaway
Akka.NET is very actively released: stable 1.5.76 (2026-11-30) and the 1.6.0 beta line (beta10 on 2026-12-15, .NET 10 only, new Artery transport still experimental). It is Apache-2.0 and unaffected by Lightbend's BSL change, but a company (Petabridge) sells support and observability, and the Akka.Hosting repo was archived into core for 1.6. Proto.Actor (.NET) is Apache-2.0 but much slower-moving: last stable 1.8.0 (2025-10-11), last repo push 2026-03-13, and about 1,400 of its commits come from one person, so bus factor is the main risk.

### Cited Findings
**Akka.NET versions and cadence**
- NuGet version history for Akka.Remote lists stable 1.5.69 (2026-06-12), 1.5.70 (2026-07-03), 1.5.71 (2026-08-27), 1.5.72 (2026-10-03), 1.5.73 (2026-10-05), 1.5.74 (2026-11-05), 1.5.75 (2026-11-16), 1.5.76 (2026-11-30); 1.6.0-beta1 (2026-10-02) through beta9 (2026-12-11), beta10 (2026-12-15). That is roughly 1-2 stable patch releases a month in 2H 2026. Total downloads of Akka.Remote 10.0M. 1.5.x packages target netstandard2.0 and net6.0 and depend on DotNetty — [NuGet Akka.Remote](https://www.nuget.org/packages/Akka.Remote/#versions-body-tab)
- GitHub release API shows 1.6.0-beta10 published 2026-12-15 (prerelease): adds Artery bind address, bindable remoting/TLS options, TLS cert rotation, and a breaking change making default Ask timeout 5 s instead of infinite, plus moves Serialization V2 to MessagePack 4.1.1 — [GitHub releases API](https://api.github.com/repos/akkadotnet/akka.net/releases?per_page=12)
- Repo: 5,093 stars, 1,055 forks, 399 open issues, not archived, pushed 2026-12-16 (day of research) — [GitHub API](https://api.github.com/repos/akkadotnet/akka.net)
- 1.6 roadmap (Petabridge, written ~Jan 2025): performance-focused release with AOT, code-generated serialization, "Remoting V2" over QUIC (Artery); targeted alpha/beta by end Q1 2025 and completion "early Q1 2026" — i.e. it slipped; betas only began 2026-10-02. v1.5 to be maintained in parallel — [Petabridge 1.6 roadmap](https://petabridge.com/blog/akkadotnet-v1.6-roadmap/)
- 1.6.0-beta1 notes: every package targets .NET 10 only; Hosting merged into core repo; Artery is experimental, off by default, TCP only, not wire-compatible with classic remoting, "not to be used in production"; classic DotNetty stays default — [1.6.0-beta1 notes](https://newreleases.io/project/github/akkadotnet/akka.net/release/1.6.0-beta1)
- 1.6.0-beta7 (2026-11-10): Artery still marked experimental; TLS via `ArteryTlsSetup`; new guide "Migrating From DotNetty to Artery"; 8 commits, one contributor (Aaron Stannard) — [1.6.0-beta7 notes](https://newreleases.io/project/github/akkadotnet/akka.net/release/1.6.0-beta7)
- 1.5.0 stable released 2023-03-02; dual-targets netstandard2.0 and .NET 6; claimed up to 50% faster in-memory messaging on .NET 6; introduced Akka.Hosting and Akka.Management — [Petabridge v1.5 release](https://petabridge.com/blog/akkadotnet-v1.5-release/)

**License and governance**
- Petabridge (2022-09-10): Lightbend's license change "has no impact on Akka.NET"; Akka.NET remains Apache 2.0; future ports from JVM Akka must come from commit a646027 (Akka 2.6.20, last Apache-licensed). Post also asks readers to buy support/Phobos to sustain the project — [Petabridge license post](https://petabridge.com/blog/lightbend-akka-license-change/)
- GitHub's API reports the akka.net license as `NOASSERTION`/"Other" (not auto-detected as Apache-2.0) — [GitHub API](https://api.github.com/repos/akkadotnet/akka.net). Fetching `LICENSE.md` on `dev` returned 404, so the license file text was not read directly. Prior note: .NET Foundation project page lists it — [.NET Foundation](https://dotnetfoundation.org/projects/akkadotnet) (listed in earlier notes; not re-fetched)
- Akka.Hosting repo is Apache-2.0 (SPDX) — [GitHub API Akka.Hosting](https://api.github.com/repos/akkadotnet/Akka.Hosting)
- Proto.Actor .NET is Apache-2.0 (SPDX) — [GitHub API protoactor-dotnet](https://api.github.com/repos/asynkron/protoactor-dotnet)

**Paid vs free (Petabridge)**
- Support plans: Design-Time Support $3,995/yr; Production Support $9,995/yr (SLA 1 business day, patch priority, incident troubleshooting, private Slack, customer source access); unlimited seats and incidents; covers Akka.NET, Cluster, Streams, Persistence, Phobos and official plugins; claims 1,000+ tickets resolved since 2015 — [Petabridge support](https://petabridge.com/services/support/)
- Phobos (commercial observability) listed at $4,000/yr per organization (page snippet and NuGet description; confirm on phobos.petabridge.com) — [Petabridge Phobos search results incl. phobos.petabridge.com/articles/buy.html](https://phobos.petabridge.com/articles/buy.html); [Akka.Monitoring NuGet](https://packages.nuget.org/packages/Akka.Monitoring/)
- All framework modules (Remote, Cluster, Sharding, DData, Persistence, Streams) are open source; paid parts are support, training and Phobos.

**Akka.Hosting and Akka.Management**
- Akka.Hosting repo is archived (flag `archived: true`; last push 2026-09-09; GitHub page says archived 2026-11-13) because the code moved into the main akka.net repo under `src/contrib/hosting` for 1.6, package IDs unchanged and versions now in lockstep with Akka.*; the old repo keeps history through 1.5.71 — [GitHub API Akka.Hosting](https://api.github.com/repos/akkadotnet/Akka.Hosting); [1.6.0-beta1 notes](https://newreleases.io/project/github/akkadotnet/akka.net/release/1.6.0-beta1). On NuGet, hosting packages (Akka.Hosting, Akka.Cluster.Hosting) were still at 1.5.70+ in 1.5 line — [NuGet Akka.Hosting](https://www.nuget.org/packages/Akka.Hosting/)
- Akka.Hosting provides `AddAkka`, `WithRemoting`, `WithClustering`, `WithShardRegion`, ActorRegistry/DI, OpenTelemetry trace correlation, liveness/readiness health checks, persistence hosting packages (SQL Server, PostgreSQL, Azure) — [Akka.Hosting GitHub](https://github.com/akkadotnet/Akka.Hosting)
- Akka.Management (cluster bootstrap since 1.0 in the core package) with discovery for Kubernetes API, Azure Table Storage, AWS EC2/ECS, DNS, Redis (new in 1.5.70, with Aspire integration `Akka.Aspire.Hosting`), plus lease coordination for Kubernetes (CRD) and Azure Blob. Releases: 1.5.70 (2026-08-18), 1.5.73 (2026-10-05), 1.6.0-beta3 (2026-10-07; net10.0-only, requires Akka.NET 1.6), 1.6.0-beta5 (2026-11-05) — [Akka.Management GitHub](https://github.com/akkadotnet/Akka.Management); [Akka.Management releases API](https://api.github.com/repos/akkadotnet/Akka.Management/releases?per_page=5)
- Akka.Management repo shows only 30 stars / 14 forks (small community for this piece) — [Akka.Management GitHub](https://github.com/akkadotnet/Akka.Management)

**Proto.Actor activity and bus factor**
- Releases: 1.8.0 (2025-10-11; .NET 8 only; cluster reliability fixes, etcd provider), 1.7.0 (2024-08-31), 1.6.0 (2024-01-24), 1.5.0 (2023-10-11)... cadence slowed from ~every 2-3 months in 2023 to ~annual in 2024-2025; no stable release in 2026 found — [Proto.Actor releases API](https://api.github.com/repos/asynkron/protoactor-dotnet/releases?per_page=8)
- NuGet shows only a 1.8.1-alpha.0.2 prerelease dated 2026-01-05 after 1.8.0 (from cached search snippets) — [NuGet Proto.Actor prerelease](https://www.nuget.org/packages/Proto.Actor/1.8.1-alpha.0.2)
- Repo: 1,896 stars, 24 open issues, last push 2026-03-13, default branch `dev`, not archived — [GitHub API protoactor-dotnet](https://api.github.com/repos/asynkron/protoactor-dotnet)
- Contributors: rogeralsing 1,422 commits, dependabot 250, cpx86 197, potterdai 117, mhelleborg 91 — heavily concentrated in one founder — [contributors API](https://api.github.com/repos/asynkron/protoactor-dotnet/contributors?per_page=10)
- Asynkron AB is founder/owner; Helleborg AS, Ubiquitous AS, Ahoy Games listed as core contributor teams; Etteplan contributed docs; README says docs "under way, but not yet complete" — [protoactor-dotnet README](https://github.com/asynkron/protoactor-dotnet)
- No commercial support for Proto.Actor stated in a (2022) comparison — [Etteplan comparison](https://etteplan.com/stories/comparing-net-virtual-actor-frameworks)

### Inferences
- Akka.NET is the only one of the two with a funded maintainer, paid SLA ($9,995/yr) and monthly releases; the 1.5 line (netstandard2.0/net6.0 + DotNetty) is the production-safe choice in Dec 2026, 1.6 is beta (net10-only, Artery experimental).
- A team starting now should target 1.5.76 and plan a later move to 1.6 (Hosting in core, Artery) — the DotNetty-to-Artery move changes addresses (`akka.tcp://` vs `akka://`) and is not wire compatible, so it is a cluster-wide cutover, not a rolling upgrade (inferred from beta1 notes).
- Proto.Actor's slowdown (annual stable releases, last push March 2026, one dominant committer) is a real continuity risk for a project meant to run for years.
- "Hosting archived" is a repo reorganization (merged into core), not abandonment.

### Gaps
- Exact Akka.NET LICENSE text not read (404 on guessed path); GitHub shows NOASSERTION. Apache-2.0 claim rests on Petabridge post and earlier notes.
- Phobos price only from search-result snippets (2020-era blog + NuGet); verify live. Support-page prices are as fetched 2026-12-16.
- Whether 1.6 stable GA date is announced: not found.
- Proto.Actor: whether there are releases after 1.8.0 beyond the 1.8.1 alpha; whether .NET 9/10 targets exist — not found.

---

## 2. Akka.Cluster: gossip, discovery, failure detection, split-brain resolver, roles, node death

### Takeaway
All provided out of the box. Gossip-based membership with seed nodes or Akka.Management/Discovery (Kubernetes API, Azure, AWS, DNS, Redis), phi-accrual failure detector, built-in SBR (keep-majority default since 1.5.2) including lease-majority with Kubernetes/Azure leases, and node roles. Failover is slow by default: about 45 s from crash to shards/singletons moving, tunable down to ~30 s with false-positive risk.

### Cited Findings
- Membership: gossip is sent on membership changes; convergence needs a quorum/majority agreement; leader (one per cluster and one per role) adds/removes members; seed nodes are well-known contact points, at least 2-3 recommended; first seed must be up at first formation; roles are named responsibilities, node may have zero or more, each role has own leader and optional `min-nr-of-members` per role; CoordinatedShutdown (1.2+) supports graceful leave — [Akka.Cluster overview](https://getakka.net/articles/clustering/cluster-overview.html)
- Defaults (reference config): failure-detector threshold 8.0, heartbeat-interval 1 s, acceptable-heartbeat-pause 3 s, min-std-deviation 100 ms, monitored-by-nr-of-members 9; gossip-interval 1 s; leader-actions-interval 1 s; unreachable-nodes-reaper-interval 1 s; `app-version` defaults to assembly version; `min-nr-of-members` 1 — [Akka.Cluster config](https://getakka.net/articles/configuration/modules/akka.cluster.html)
- SBR strategies: keep-majority (default since 1.5.2; lowest address wins an exact tie; optional role), static-quorum, keep-oldest (`down-if-alone`), down-all, lease-majority (only the side that gets an `Akka.Coordination.Lease` survives), keep-referee (legacy, deprecated). `stable-after` default 20 s; `down-all-when-unstable` on (≈3/4 of stable-after, ≈15 s min 4 s — page text says "about 35s" in the same breath as the derivation, ambiguous); `down-removal-margin` should match stable-after — [SBR docs](https://getakka.net/articles/clustering/split-brain-resolver.html)
- Failover timing from SBR docs: defaults give about 45 s total (≈5 s detection + 20 s stable-after + 20 s removal margin); lowering to e.g. 13 s for 20 nodes gives ≈31 s; shorter values raise risk of false positives and duplicate singletons/shards — [SBR docs](https://getakka.net/articles/clustering/split-brain-resolver.html)
- Lease-majority implementations: `Akka.Coordination.KubernetesApi` (CRD) and `Akka.Coordination.Azure` (Blob). If the lease store is unreachable when a decision is needed, all nodes are downed. SBR is incompatible with `auto-down-unreachable-after` — [SBR docs](https://getakka.net/articles/clustering/split-brain-resolver.html)
- 1.5.2 made keep-majority the default SBR; `auto-down-unreachable-after` deprecated — [1.5 upgrade advisories](http://getakka.net/community/whats-new/akkadotnet-v1.5-upgrade-advisories.html)
- 1.6.0-beta1: a Down node can no longer become leader of its own view; gossip keeps tombstones of removed members (`prune-gossip-tombstones-after` default 24 h) — [1.6.0-beta1 notes](https://newreleases.io/project/github/akkadotnet/akka.net/release/1.6.0-beta1)
- Discovery: Kubernetes discovery lists pods of the same namespace matching `app` label then checks the management port; needs ServiceAccount/Role/RoleBinding with get/watch/list on pods — [Petabridge Kubernetes guide](https://petabridge.com/blog/akkadotnet-guide-to-kubernetes/)
- Petabridge states it has run Akka.NET clusters on Kubernetes for years, including customer systems with "over 1400 nodes" — [Petabridge Kubernetes guide](https://petabridge.com/blog/akkadotnet-guide-to-kubernetes/) (vendor claim)
- Proto.Actor (for comparison, see §Proto below): membership via provider (Kubernetes, Consul, etcd, etc.) plus gossip; heartbeat expiry blocks a member — [CLUSTER_MEMBERSHIP_GOSSIP.md](https://raw.githubusercontent.com/asynkron/protoactor-dotnet/dev/CLUSTER_MEMBERSHIP_GOSSIP.md)

### Inferences
- Roles map cleanly onto the planned processes: roles `gateway`, `world`, `cell`, `service`; sharding and singletons can be limited to a role (see §3) — **OOTB**.
- Discovery/bootstrap (static seeds, Kubernetes API, Azure, AWS, Redis) — **OOTB**; membership, failure detection, SBR with K8s lease — **OOTB**.
- A cell server crash costs about 30-45 s of unowned grid squares at default SBR settings; for a 10-20 Hz sim this means a visible outage unless there is a faster path. A game would likely need tuned timers (accept more false-positive risk), or its own fast "region unavailable" handling at the gateway (**CUSTOM small**). Inferred from the SBR timing docs; not measured on a game workload.
- Since a player cell node is not a "Akka cluster big data" workload, gossip scale (tens to low hundreds of nodes) is a non-issue; Petabridge cites 1,400-node systems.

### Gaps
- Heartbeat tunables for large clusters and measured detection times on K8s: no independent measurements found.
- Which discovery mode Petabridge recommends for a non-Kubernetes (VM/Docker Compose) setup: only static seeds/Lighthouse mentioned; not researched further.
- Proto.Actor SBR-equivalent: not found (see Proto section).

---

## 3. Akka.Cluster.Sharding, custom allocation, Singleton, PubSub, Distributed Data

### Takeaway
Sharding (entities in shards, region per node) is OOTB and supports a custom `IShardAllocationStrategy` (two async methods: `AllocateShard`, `Rebalance`), so "grid square = shard, cell server = region host, load-based placement via a custom strategy" is feasible with modest custom code. No external shard-allocation API (as in JVM Akka) was found for Akka.NET. A simulation loop should NOT be a plain sharded entity per player, but one entity per grid square/cell is a reasonable fit. Cluster Singleton, Distributed PubSub and Distributed Data exist OOTB but have eventual-consistency/size limits.

### Cited Findings
- Sharding model: entities addressed by id via ShardRegion; shards are the unit of rebalancing; guide suggests about ten shards per expected max node; default `LeastShardAllocationStrategy`; custom strategy passed as `allocationStrategy` to `ClusterSharding.Start`; handoff stops entities (default `PoisonPill`, replaceable by custom stop message); messages buffered during handoff; entity state not transferred (persist it); passivation via `Passivate`; remember-entities restarts entities after rebalancing (disables automatic passivation); roles restrict where entities run (`WithRole`) and proxies (`StartProxyAsync`) allow nodes without entities (e.g. gateways) to route — [Cluster Sharding docs](https://getakka.net/articles/clustering/cluster-sharding.html)
- Interface (source): `Task<IActorRef> AllocateShard(IActorRef requester, ShardId shardId, IImmutableDictionary<IActorRef, IImmutableList<ShardId>> currentShardAllocations)` and `Task<IImmutableSet<ShardId>> Rebalance(IImmutableDictionary<IActorRef, IImmutableList<ShardId>> currentShardAllocations, IImmutableSet<ShardId> rebalanceInProgress)`; optional `IStartableAllocationStrategy` / `IActorSystemDependentAllocationStrategy` give a hook to start with the actor system; built-in factory `ShardAllocationStrategy.LeastShardAllocationStrategy(absoluteLimit, relativeLimit)`; the old threshold-based class is `[Obsolete]`, slated for removal in 1.6 — [ShardAllocationStrategy.cs](https://raw.githubusercontent.com/akkadotnet/akka.net/dev/src/contrib/cluster/Akka.Cluster.Sharding/ShardAllocationStrategy.cs)
- An Akka.NET repository multi-node test has a custom `TestAllocationStrategy : IShardAllocationStrategy` — the only custom-strategy example found; no load-based Akka.NET example found — [ClusterShardingCustomShardAllocationSpec.cs](https://github.com/akkadotnet/akka.net/blob/9e64ca37fce04db23dbdad3d05a1bdcccbfd8864/src/contrib/cluster/Akka.Cluster.Sharding.Tests.MultiNode/ClusterShardingCustomShardAllocationSpec.cs)
- JVM Akka discussion suggests backing a custom strategy with an actor (ask) holding live state, since the strategy interface is async — [Akka discuss forum](https://discuss.akka.io/t/akka-cluster-sharding-base-on-traffic-of-shards/7209) (JVM, secondary)
- Docs page for Akka.NET does not describe external shard allocation; a guessed external-allocation page returned 404 — [Cluster Sharding docs](https://getakka.net/articles/clustering/cluster-sharding.html)
- Rebalancing moves whole shards; runs at `rebalance-interval`, mostly when a node joins; the coordinator is a singleton usually on the oldest node, regions cache shard locations so it is not on the message path — [Petabridge sharding technical overview (2017)](https://petabridge.com/blog/cluster-sharding-technical-overview-akkadotnet/)
- State store: `persistence` mode (default, to be deprecated) vs `ddata` (recommended); remember-entities store `eventsourced` recommended; mode change needs a full-cluster restart. 1.5.15 made `HashCodeMessageExtractor` the way to go. — [1.5 upgrade advisories](http://getakka.net/community/whats-new/akkadotnet-v1.5-upgrade-advisories.html)
- 1.6.0-beta1: sharding uses bounded rebalancing by default (`rebalance-absolute-limit = 20`) — [1.6.0-beta1 notes](https://newreleases.io/project/github/akkadotnet/akka.net/release/1.6.0-beta1)
- Cluster Singleton: runs on the oldest node (role-limited); brief window with no singleton during hand-over; failover after unreachable-oldest "takes a few seconds" plus downing; proxy buffers 1,000 messages by default (max 10,000); auto-down + partition can create two singletons; messages can be lost so use acks/retries; `ClusterSingleton.Init()` to be removed in 1.6 — [Cluster Singleton docs](https://getakka.net/articles/clustering/cluster-singleton.html); [1.5 upgrade advisories](http://getakka.net/community/whats-new/akkadotnet-v1.5-upgrade-advisories.html)
- Distributed PubSub: topics and Send/SendToAll; message crosses the wire once per node then fans out locally; registry gossip every 1 s, up to 3000 entries per round, "typically fully replicated... after a few seconds"; plain Publish has no queuing/retry — [Distributed PubSub docs](https://getakka.net/articles/clustering/distributed-publish-subscribe.html)
- Distributed Data: CRDTs (GCounter, PNCounter, ORSet, LWWRegister, LWWDictionary, ORDictionary, ORMultiDictionary…); read/write consistency Local/To/Majority/All; gossip interval 2 s; whole data object state is replicated and all data in memory; "If you want to have millions of data entries, this is NOT a way to go" — [Distributed Data docs](https://getakka.net/articles/clustering/distributed-data.html)
- Metaplay (a commercial game backend SDK) builds persistent per-player/guild "Entities" on Akka.NET actors spread over pods; says second-to-second simulation for FPS-style games "should be done with some other solution" — [Metaplay architecture docs](https://docs.metaplay.io/game-server-programming/introduction-to-the-game-server-architecture)

### Inferences
- **World server as "region of grid squares → cell servers by load"**: sharding with one shard (and likely one entity) per grid square, `WithRole("cell")`, and a custom `IShardAllocationStrategy` whose `AllocateShard`/`Rebalance` read a load table (e.g. an actor/DData replicated per-square player counts) — **CUSTOM (small-medium)**: the interface is two methods, but handling of hand-off, state migration (the cell's ECS state must be serialized/snapshotted and rebuilt on the new node) and avoiding flapping is the team's job. Entity state is not migrated by Akka. Not demonstrated anywhere I could find for Akka.NET.
- Hand-off pause (buffering messages during a move) would stall a 10-20 Hz sim for the move duration; moving loaded cells needs explicit design (e.g., two-phase state transfer) — **CUSTOM (medium)**. Assigning by static grid + coordinator/world server decision (their own "world server") with Akka only providing membership, location and remoting is the alternative; with a singleton `WorldServer` actor — **CUSTOM (medium)**.
- Default failure behavior: when a node dies, shards reallocate after downing (~30-45 s); entities restart empty unless remember-entities + persistence — **OOTB** for the mechanism, **CUSTOM** for state recovery.
- Single persistence writer / world server as Cluster Singleton — **OOTB**; plan for brief unavailability at hand-over and use app-level acks.
- Registries (which cell hosts which square, gateway routing) via DData (small data, eventually consistent, few seconds) — **OOTB**; entity registries with millions of entries — **NOT SUITABLE**. Real-time ghost/neighbor traffic via PubSub — **NOT SUITABLE** (eventually consistent registry, no delivery guarantees, ~1-2 s propagation); use direct ActorRefs or sockets.

### Gaps
- No Akka.NET external-shard-allocation feature found (JVM Akka has one; not confirmed absent in .NET beyond the docs not mentioning it).
- No documented real game using Akka.NET Sharding with custom load-based allocation; Metaplay is the closest and is not an MMO sim.
- Measured sharding hand-off durations and recommended shard counts for ~100s of shards: not found.
- DData durable storage (LMDB) and pubsub behavior at scale not covered by fetched pages.

---

## 4. Fixed-tick simulation in an actor: scheduler, dispatchers, ECS inside an actor, game cases

### Takeaway
Akka.NET can host a tick-driven simulation, but the docs and community offer no game-specific guidance: the built-in scheduler is explicitly not for precise timing, and running a 10-20 Hz loop in an actor means giving it its own thread/dispatcher and keeping the actor as the single owner of ECS state. The credible game users I found (Metaplay, NDC 2016 MonsterSweeperz) use actors for session/entity logic, not for tight simulation loops.

### Cited Findings
- Dispatchers: default thread-pool dispatcher; `ForkJoinDispatcher` with its own dedicated thread pool (`thread-count`, `deadlock-timeout`, `threadtype`); `PinnedDispatcher` (one dedicated thread, "use sparingly"); `SynchronizedDispatcher`; `ChannelExecutor` (opt-in since 1.4.19); `throughput` default 30 messages per activation; `throughput-deadline-time` default 0 (no limit, best effort); per-actor via `Props.WithDispatcher` or deployment config — [Akka.NET dispatchers](https://getakka.net/articles/actors/dispatchers.html)
- JVM Akka docs: scheduler built on hashed wheel timer, "not to be used for highly precise firing of events", tunable via `tick-duration`; Actor Timers recommended for self-messages. The Akka.NET scheduler is likewise a timing-wheel design (the TimingWheelScheduler library notes Akka.NET and DotNetty use timing wheels internally) — [Akka scheduler docs (JVM 2.5)](https://doc.akka.io/docs/akka/2.5/scheduler.html); [TimingWheelScheduler-dotnet](https://github.com/ljungloef/TimingWheelScheduler-dotnet)
- A forum poster planning a 20-tick/s server worried a periodic Tick message queues behind other messages (no authoritative answer found) — [Akka forum thread](https://discuss.akka.io/t/distributed-tcp-system-with-akka/997/5)
- NDC 2016 talk "Online game server on Akka.NET" (MonsterSweeperz): one actor per game session processes commands sequentially; zone actors for MMORPGs, seamless worlds "challenging"; the Akka.NET manual figures cited are ~50 million msgs/s per machine and ~2.5 million actors per GB heap (manual figures, not measured by the author); 1–2 GB heap, no GC problems; pitfalls: send-and-await deadlocks between actors, mailbox bottleneck of one busy actor, cross-actor transactions need 2PC, non-deterministic message order complicates testing — [Veblush NDC 2016 Q&A](https://veblush.github.io/posts/online-game-server-on-akkanet/) (2016, old)
- Metaplay: Akka.NET virtual-actor "Entities"; ~1,000 concurrent players per AWS vCPU claim; positions the architecture for F2P workloads, not second-to-second simulation — [Metaplay](https://docs.metaplay.io/game-server-programming/introduction-to-the-game-server-architecture) (vendor claim)
- Proto.Actor: GitHub issue where a user runs an MMO with each zone as a Unity dedicated server and Proto.Cluster holding persistent world state; maintainer-side answer: game clients should not join the cluster as members; use dedicated servers/API in between — [protoactor-dotnet issue 1683](https://github.com/asynkron/protoactor-dotnet/issues/1683) (2022)

### Inferences
- Pattern that fits: each cell's sim runs in a dedicated thread/loop (own `Thread` or `PinnedDispatcher`/ForkJoin with a stopwatch-driven loop — **CUSTOM small**) and the actor around it is a thin shell receiving commands (enqueue input) and publishing snapshots; the ECS stays inside the loop. Using `Scheduler.ScheduleTellRepeatedly` as the tick source — **NOT SUITABLE** for precise 20 Hz (unverified for Akka.NET jitter; only JVM docs found).
- A blocking/long-running tick on the default dispatcher would starve cluster heartbeats, which causes false unreachable detection (inferred; documented generally that blocking starves the shared pool, not found as an explicit Akka.NET quote). Isolate on its own dispatcher.
- Akka.NET adds little value inside the tick loop, a lot around it (placement, failover, gateway→cell routing, cross-cell messaging, singleton services).
- No credible Akka.NET or Proto.Actor MMO with 150-300 player 10-20 Hz cell sims found — this is unproven territory for either framework.

### Gaps
- No Akka.NET-specific scheduler jitter measurements; no published tick-loop design from an Akka.NET game team after 2016.
- Mailbox throughput under many messages per tick not measured by anyone found.
- The Russian-language article on moving a game server from Orleans to Akka.NET (habr.com/ru/post/500232) surfaced in search but was not read.

---

## 5. Akka.Remote performance, transport, serialization, ghost replication, Proto.Actor remoting

### Takeaway
Akka.Remote (DotNetty TCP, classic) delivers on the order of 100-190k msgs/s on a single connection between two processes in official (older) benchmarks, with batching adding latency up to 40 ms flush interval by default; the replacement Artery transport is experimental in 1.6 betas. For 10-20 Hz ghost-entity replication between neighbouring cells it is workable for modest volumes but is a general-purpose, ordered, reliable-TCP path; a direct UDP/socket path would give lower latency and loss tolerance. Proto.Actor's gRPC remoting numbers were not found.

### Cited Findings
- Official doc benchmarks (v1.4.14+, batching on by default, AMD Ryzen 7 1700, Windows 10, .NET Core 3.1): 107,759 msg/s (1 client) with batching vs 73,341 without; peak ~193,600 msg/s at 10 clients with batching vs ~129,200 at 30 clients without — [Akka.Remote performance](https://getakka.net/articles/remoting/performance.html)
- Older RemotePingPong (12-core i7 laptop, .NET Core 2.1): 82,539 avg msg/s without batching, 141,091 avg with, peak ~161k — same page. Batching defaults: flush at 30 queued messages, 16 KB or 40 ms (`akka.remote.dot-netty.tcp.batching`); lowering `max-pending-writes` reduces latency for few remote actors — [Akka.Remote performance](https://getakka.net/articles/remoting/performance.html)
- DotNetty TCP is the default transport; preserves order, guarantees delivery while the network is available; the page does not describe it as deprecated (page predates 1.6) — [Akka.Remote performance](https://getakka.net/articles/remoting/performance.html)
- Roadmap: a single TCP socket per connection (head-of-line blocking) and 2013-15 era `byte[]` serialization are the stated latency issues; Remoting V2 planned over QUIC/MsQuic with multiplexed streams, large-message chunking on dedicated streams, a dedicated system-message channel — [Petabridge 1.6 roadmap](https://petabridge.com/blog/akkadotnet-v1.6-roadmap/)
- Shipped in 1.6 betas: Artery TCP (not QUIC), experimental, not production-ready, no compression yet, not wire compatible, port 25520, no AOT yet for cluster; new `SerializerV2` (IBufferWriter) and a source generator for MessagePack serializers; `Akka.IO.ByteString` removed — [1.6.0-beta1 notes](https://newreleases.io/project/github/akkadotnet/akka.net/release/1.6.0-beta1); [beta7 notes](https://newreleases.io/project/github/akkadotnet/akka.net/release/1.6.0-beta7)
- No latency percentiles or Artery benchmark numbers were published in the beta notes (beta7 states none) — [beta7 notes](https://newreleases.io/project/github/akkadotnet/akka.net/release/1.6.0-beta7)
- Serialization: Hyperion remains a published package (1.5.70) with type-filter hardening added; 1.5.2 made Akka.Persistence honor a user-configured `object` serializer (previously hard-coded Newtonsoft.Json) — [NuGet Akka.Serialization.Hyperion](https://www.nuget.org/packages/Akka.Serialization.Hyperion); [1.5 upgrade advisories](http://getakka.net/community/whats-new/akkadotnet-v1.5-upgrade-advisories.html)
- v1.5 notes: logging changes gave ~40% throughput and >50% lower memory for user actors; in-memory messaging up to 50% faster on .NET 6 (vendor claim) — [Petabridge v1.5 release](https://petabridge.com/blog/akkadotnet-v1.5-release/)
- Proto.Actor: remoting is gRPC (HTTP/2) with protobuf; README states "ultra-fast" but publishes no msg/s figures; a 2022 comparison reports highest ping-pong throughput for Proto.Actor in the author's own benchmark; a peer-reviewed 2024 paper (Sykes and DiVito) found Proto.Actor at least 2x faster than Orleans on Kubernetes (Akka.NET not included) — [protoactor-dotnet README](https://github.com/asynkron/protoactor-dotnet); [Etteplan comparison](https://etteplan.com/stories/comparing-net-virtual-actor-frameworks); [Inderscience paper listing summarized via search](https://www.inderscience.com/filter.php?aid=138217) (abstract page returned 403 on direct fetch; figure comes from search-tool summary, secondary)

### Inferences
- Throughput of ~100k msg/s per node pair is ample for per-cell-per-tick batched border messages (a handful of messages per tick per neighbour pair); **provided out of the box** and fine for control traffic. If ghost updates are sent as one batched message per neighbour per tick (inferred design), volume is small; per-entity messages at 300 entities × 20 Hz × several neighbours would still fit within the quoted rates but would add Akka serialization allocations and TCP head-of-line latency.
- Latency/jitter for a reliable ordered TCP with 40 ms batching flush defaults: for 50-100 ms ticks one should lower batching delay; tail latency numbers were not published — **CUSTOM tuning small**. Loss-tolerant, latest-wins ghost state is better matched by direct UDP between cells — **possible with custom code (medium)**, using Akka only for discovery of the peer's address.
- Choose MessagePack or protobuf explicitly for hot messages instead of Hyperion/JSON (inferred; Hyperion deprecation was not confirmed — see Gaps).

### Gaps
- Hyperion deprecation in Akka.NET: a search found no source confirming deprecation or default change; premise unverified. Neither the default `object` serializer in 1.5 nor a Hyperion sunset date was established.
- No p99 latency or recent (2026) Akka.Remote or Artery benchmark found; the doc benchmarks are 2020-era hardware.
- No Proto.Actor remoting benchmark numbers (msg/s, latency) from a primary source.
- No Akka.NET ghost-entity/neighbour replication case study found.

---

## 6. Persistence, ledger fit, snapshots, projections, Proto.Persistence

### Takeaway
Akka.Persistence event sourcing is OOTB with a journal/snapshot model, and PostgreSQL is supported via the unified `Akka.Persistence.Sql` (linq2db) plugin; the old SqlServer/Postgres/Sqlite plugins were deprecated at 1.5.40. Event sourcing fits an append-only double-entry ledger conceptually, but a team that already plans PostgreSQL as the ledger of record may prefer plain SQL transactions; Proto.Persistence exists but is minimal.

### Cited Findings
- Persistent actor model: command → events persisted → state applied; `PersistenceId` stable/unique; within `Persist` no further commands are processed (stashed); snapshots via `SaveSnapshot`/`SnapshotOffer`; `PersistAsync` for high throughput with weaker ordering of callbacks; recovery concurrency capped (`max-concurrent-recoveries`, example default 50); delete events after snapshots; Persistence Query for projections-style reads — [Akka.NET event sourcing](https://getakka.net/articles/persistence/event-sourcing.html)
- Petabridge retired Akka.Persistence.SqlServer/Postgres/Sqlite (deprecated in 1.5.40; announced 2023, post dated 2025-03-26) in favour of Akka.Persistence.Sql: maintainers spent "thousands of hours", plugins differed in serialization, query support and schemas; new plugin claims to "vastly outperform" predecessors, tagged queries use indexes (old approach did not scale past ~10M rows); backward compatible with the Sql.Common schema; "hundreds of users" migrated, some with journals of billions of rows — [Petabridge retirement post](https://petabridge.com/blog/retiring-akka-persistence-sql-common/)
- Akka.Persistence.Sql is described as a cross-DB plugin using linq2db; 1.5.67 seen on NuGet; PostgreSQL support via binary payload; 1.5.2 betas of it were deprecated and required dropping tables — [NuGet / GitHub search results](https://github.com/akkadotnet/Akka.Persistence.Sql) (summarized via search; the repo page itself was not read)
- Luware (vendor case study, 2026-05-13): event sourcing lets an actor recover on another node by replaying the journal; sharding with deterministic ids removed distributed locks — [Luware case study](https://petabridge.com/blog/luware-akkadotnet-case-study/)
- Proto.Actor: an older comparison says its persistence "focuses on event-sourced persistence, which is often not needed; custom implementations are easy" — [Etteplan](https://etteplan.com/stories/comparing-net-virtual-actor-frameworks) (2022); Proto.Persistence's current status was not verified.

### Inferences
- Akka.Persistence for game state per cell/guild — **OOTB**; for the PostgreSQL-backed economy ledger it is **possible** (events as journal rows) but the team must still own invariants such as double-entry balance checks and idempotency; a single "persistence writer" singleton + plain Npgsql transactions — **CUSTOM small**, and arguably simpler and more auditable. An event journal is not a general query store; projections require Persistence Query/own projection code (**CUSTOM medium**).
- Single-writer-per-persistenceId is guaranteed only if sharding/singleton guarantees hold (SBR matters; see §2).

### Gaps
- Whether Akka.Persistence has any maintained projection library (Akka.Projections) — not researched.
- Proto.Persistence status and PostgreSQL provider: not verified.
- Akka.Persistence.Sql PostgreSQL write throughput numbers: none found.

---

## 7. Operations: rolling upgrades, Petabridge.Cmd, local dev, Docker/K8s, observability, GC

### Takeaway
Kubernetes operations are well documented by Petabridge (Deployment with surge, probes, graceful shutdown, discovery), including app-version-aware singleton/sharding support, but rolling updates cause shard rebalancing and thus brief latency spikes. Observability: Akka.Streams tracing is free (1.5.66+); whole-actor-system OpenTelemetry metrics/tracing is Phobos, which is paid ($4,000/yr, to be verified).

### Cited Findings
- Kubernetes guide (2025-10-24): recommend Deployments with `maxSurge: 1, maxUnavailable: 0` for new projects (StatefulSet rolling updates rebalance every pod twice; failed StatefulSet update halts); Deployments need Akka.Management discovery and IP-based addressing; liveness/readiness probes (readiness covers cluster membership and persistence health); `publishNotReadyAddresses: true` on headless service to avoid startup deadlock; `terminationGracePeriodSeconds` ~35 s for CoordinatedShutdown; set CPU requests but avoid CPU limits; generous memory limits (OOMKills during rebalancing cascade); HPA causes frequent rebalancing — [Petabridge Kubernetes guide](https://petabridge.com/blog/akkadotnet-guide-to-kubernetes/)
- "Zero-Downtime Akka.NET on Kubernetes" (Stannard, 2025): Deployment with surge reduces rebalancing events by 50% vs StatefulSet; shard rebalancing can cause temporary latency spikes; TLS for Remote via `akka.ssl.tcp` — [Stannard presentation](https://aaronstannard.com/presentations/2025/akka-k8s-zero-downtime/)
- App-version: `akka.cluster.app-version` defaults to the assembly version; singleton can consider app-version (opt-in `akka.cluster.singleton.consider-app-version` per 1.5.0-alpha1 notes via search result); JVM Akka docs describe sharding allocation strategies that are aware of in-progress rolling updates, and changing the shard-id extractor or role requires a full cluster restart (JVM/Pekko docs, secondary for .NET) — [Akka.Cluster config](https://getakka.net/articles/configuration/modules/akka.cluster.html); [JVM Akka rolling updates](https://doc.akka.io/docs/akka/current/additional/rolling-updates.html)
- Management: Akka.Aspire.Hosting declares cluster topology in .NET Aspire AppHost, replicas form a cluster (1.5.70); Luware says Aspire lets developers run the entire platform locally — [Akka.Management GitHub](https://github.com/akkadotnet/Akka.Management); [Luware case study](https://petabridge.com/blog/luware-akkadotnet-case-study/)
- Observability: built-in free OpenTelemetry tracing exists for Akka.Streams (ActivitySource `Akka.Streams`, new in 1.5.66); the whole-system view (Remote, Persistence) is Phobos; a tracing-only `Akka.OpenTelemetry 0.0.2` package exists (scope unknown); no built-in Meter found — [Petabridge OTel posts via search](https://petabridge.com/blog/akkadotnet-streams-opentelemetry-tracing/); [Phobos pages](https://phobos.petabridge.com/); [NuGet Akka.OpenTelemetry](https://www.nuget.org/packages/Akka.OpenTelemetry) (search-result summaries, not read in full)
- Akka.Hosting gives liveness/readiness health checks and OpenTelemetry trace correlation — [Akka.Hosting GitHub](https://github.com/akkadotnet/Akka.Hosting)
- Proto.Actor ships Proto.OpenTelemetry, Proto.TestKit with `GossipNetworkPartition` for partition simulation; providers for Kubernetes, Consul, etcd, Azure Container Apps, ECS (per release notes) — [NuGet Proto.OpenTelemetry](https://www.nuget.org/packages/Proto.OpenTelemetry/); [CLUSTER_MEMBERSHIP_GOSSIP.md](https://raw.githubusercontent.com/asynkron/protoactor-dotnet/dev/CLUSTER_MEMBERSHIP_GOSSIP.md); [Proto.Actor releases API](https://api.github.com/repos/asynkron/protoactor-dotnet/releases?per_page=8)

### Inferences
- Rolling upgrades of cell servers will always shift shards and thus interrupt cells; for a game this means a "drain cell, hand off" step and maintenance windows — **CUSTOM (medium)** on top of OOTB mechanics.
- Whole cluster in one process for dev: possible by starting several `ActorSystem`s in one process with different ports, and Aspire/Docker Compose for multi-process; a documented single-command pattern was not found — **possible, low effort** (inferred; not sourced).
- Free-tier observability for a game: OpenTelemetry for the actor system is not free beyond Streams; a team would instrument its own `Meter` metrics for tick time, mailbox depth, etc. (**CUSTOM small**), or pay for Phobos.
- Petabridge.Cmd (CLI to inspect a running cluster): not researched in this pass.
- Memory/GC: no Akka.NET-specific GC findings beyond Petabridge's advice to avoid CPU limits and keep generous memory; MonsterSweeperz anecdote (2016) reports no GC issues at 1-2 GB heap.

### Gaps
- Petabridge.Cmd status; docker-compose example; one-process cluster guidance; Akka.NET GC/allocation per message figures — not found.
- Verification that the 1.5.0-alpha1 app-version singleton setting is current in 1.5.76/1.6 — not re-checked.
- .NET Aspire integration details beyond the repo README.

---

## 8. Learning curve, failure modes, comparison with Orleans and Proto.Actor

### Takeaway
No credible Akka.NET→Orleans (or reverse) post-mortem was found; available comparisons are old, vendor-authored or opinion pieces. The consistent themes: Akka.NET = explicit actors, supervision, powerful but steeper learning curve and operational burden around cluster tuning; Orleans = virtual actors, gentlest learning curve, Microsoft-backed, no actor hierarchies; Proto.Actor = fastest in author/paper benchmarks, virtual actors + classic actors, smallest community.

### Cited Findings
- Etteplan comparison (2022-05-24, Proto.Actor contributor company so biased): Orleans — virtual actors only, external DB for membership, mature, large community; Akka.NET — traditional actors, Cluster Sharding resembles virtual actors, seed nodes need stable addresses (Lighthouse), HOCON quirks, commercial support via Petabridge, Phobos requires license; Proto.Actor — virtual + classic actors, reuses Consul/Zookeeper/Kubernetes, "best programming API" (subjective), highest ping-pong throughput in the author's test, small community, no commercial support, pre-1.0 at the time — [Etteplan](https://etteplan.com/stories/comparing-net-virtual-actor-frameworks)
- Peer-reviewed 2024 paper (Sykes and DiVito, Int. J. Communication Networks and Distributed Systems): Proto.Actor at least 2x faster than Orleans on Kubernetes, but more complex to learn; did not include Akka.NET — [search summary of Inderscience listing](https://www.inderscience.com/filter.php?aid=138217) (secondary; abstract not read directly)
- Luware (2026-05-13, Petabridge-published, so vendor-biased) chose Akka.NET over Orleans because Orleans "felt stale", and for direct access to the authors; sharding with deterministic IDs and event sourcing; says adopting still requires studying, prototyping and learning the paradigm — [Luware case study](https://petabridge.com/blog/luware-akkadotnet-case-study/)
- Pistack blog (2026-06-20): unsourced opinion article; calls Orleans the choice for .NET-only cloud-native shops, Akka.NET for explicit supervision hierarchies, Proto.Actor for polyglot; repository figures not dated; includes promotional content — [Pistack](https://www.pistack.xyz/posts/2026-06-20-actor-model-frameworks-orleans-akkanet-protoactor-caf/) (low quality, do not rely on)
- Akka mailing-list thread (2016): Orleans makes completely different guarantees than Akka — [Akka user group](https://groups.google.com/g/akka-user/c/pxAc6UlT1Fc) (via search snippet)
- Microsoft's Orleans 7.0 changed the wire protocol incompatibly (upgrade risk) — [Orleans migration guide](https://learn.microsoft.com/dotnet/orleans/migration-guide) (via search snippet)
- Akka.NET failure modes documented by Petabridge/docs: SBR misconfiguration can down the whole cluster; keep-majority can down survivors if more than half fail at once; lease provider unavailable → all nodes downed; duplicate singletons/shards if timings too short; shard/singleton need old instance stopped before new starts; K8s StatefulSet churn; OOMKills during rebalancing cascade; CPU throttling slowing recovery — [SBR docs](https://getakka.net/articles/clustering/split-brain-resolver.html); [Petabridge Kubernetes guide](https://petabridge.com/blog/akkadotnet-guide-to-kubernetes/)
- Akka.NET testing: non-deterministic message ordering makes tests harder; send-and-await deadlocks are a common actor pitfall — [Veblush NDC 2016](https://veblush.github.io/posts/online-game-server-on-akkanet/)
- Proto.Actor: no large game users documented; one MMO inquiry (Unity zone servers + Proto.Cluster for persistent state) with reply that game clients can't be cluster members — [issue 1683](https://github.com/asynkron/protoactor-dotnet/issues/1683)

### Inferences
- Comparison table (Akka.NET vs Proto.Actor; Orleans only from the sources above):

| Dimension | Akka.NET | Proto.Actor | Orleans (sources above only) |
|---|---|---|---|
| Release activity Dec 2026 | Monthly stable patches; 1.6 beta | Last stable 2025-10; last push 2026-03 | Not researched here (Pistack/stars only) |
| Commercial support | Yes ($3,995/$9,995 yr) | None found | Microsoft; none stated (2022) |
| Model | Classic actors + sharding | Virtual actors + classic | Virtual actors only |
| Cluster membership | Gossip + SBR (lease) | Provider + gossip (K8s, Consul, etcd...) | External membership table |
| Failure detection | Phi-accrual; ~45 s default failover | Heartbeat expiry via gossip; timings not found | not researched |
| Custom shard placement | Custom `IShardAllocationStrategy` | Identity lookup options (partition, DB); custom placement not verified | not researched |
| Remoting | DotNetty TCP; Artery experimental | gRPC | not researched |
| Persistence | Akka.Persistence.Sql (Postgres) | Proto.Persistence, minimal | not researched |
| Free observability | Streams tracing; Phobos paid | Proto.OpenTelemetry | not researched |
| Game track record | Metaplay SDK; NDC 2016 | One MMO inquiry | Halo (earlier notes) |

- Bias: the Etteplan article is by a Proto.Actor contributor; Luware and the Akka docs/blog are by Petabridge; no independent third-party benchmark of Akka.NET vs Proto.Actor was found.
- For a team that wants to adopt not build, Akka.NET covers more of the list (membership, SBR with leases, sharding with custom allocation, singleton, persistence, K8s discovery, paid SLA). It does not give a tick-loop host, handoff of live sim state, or low-latency border replication — those remain custom. Proto.Actor is **NOT SUITABLE** as the sole bet because of single-maintainer dependence and no SBR/lease-equivalent found (unverified).

### Gaps
- No post-mortem "why we left Akka.NET for Orleans" or reverse found in this pass; Russian-language Orleans→Akka.NET game server article not read.
- Microsoft's Orleans-vs-Akka comparison and Orleans current version (Dec 2026) not fetched (outside this assignment's depth).
- Proto.Actor: split-brain handling, single-activation guarantee details, partition identity lookup and custom placement not documented in fetched pages (proto.actor docs URLs returned 404; only a Netlify deploy-preview mirror of docs and the repo markdown were reachable).
- Proto.Actor docs summary pages from the mirror deploy-preview-37--protoactor.netlify.app mention grains are never auto-garbage-collected except via idle timeout and placement is consistent-hash partitioning (search summary) — not independently confirmed in a fetched page.

---

## Source list (distinct pages fetched or relied on)
1. https://api.github.com/repos/akkadotnet/akka.net/releases?per_page=12
2. https://api.github.com/repos/akkadotnet/akka.net
3. https://www.nuget.org/packages/Akka.Remote/#versions-body-tab
4. https://newreleases.io/project/github/akkadotnet/akka.net/release/1.6.0-beta1
5. https://newreleases.io/project/github/akkadotnet/akka.net/release/1.6.0-beta7
6. https://petabridge.com/blog/akkadotnet-v1.6-roadmap/
7. https://petabridge.com/blog/akkadotnet-v1.5-release/
8. https://petabridge.com/blog/lightbend-akka-license-change/
9. https://petabridge.com/services/support/
10. https://getakka.net/articles/clustering/split-brain-resolver.html
11. https://getakka.net/articles/clustering/cluster-overview.html
12. https://getakka.net/articles/configuration/modules/akka.cluster.html
13. https://getakka.net/articles/clustering/cluster-sharding.html
14. https://raw.githubusercontent.com/akkadotnet/akka.net/dev/src/contrib/cluster/Akka.Cluster.Sharding/ShardAllocationStrategy.cs
15. https://petabridge.com/blog/cluster-sharding-technical-overview-akkadotnet/
16. https://getakka.net/articles/clustering/cluster-singleton.html
17. https://getakka.net/articles/clustering/distributed-publish-subscribe.html
18. https://getakka.net/articles/clustering/distributed-data.html
19. https://getakka.net/articles/actors/dispatchers.html
20. https://getakka.net/articles/remoting/performance.html
21. https://getakka.net/articles/persistence/event-sourcing.html
22. http://getakka.net/community/whats-new/akkadotnet-v1.5-upgrade-advisories.html
23. https://petabridge.com/blog/retiring-akka-persistence-sql-common/
24. https://petabridge.com/blog/akkadotnet-guide-to-kubernetes/
25. https://aaronstannard.com/presentations/2025/akka-k8s-zero-downtime/
26. https://github.com/akkadotnet/Akka.Management and https://api.github.com/repos/akkadotnet/Akka.Management/releases?per_page=5
27. https://github.com/akkadotnet/Akka.Hosting and https://api.github.com/repos/akkadotnet/Akka.Hosting
28. https://petabridge.com/blog/luware-akkadotnet-case-study/
29. https://docs.metaplay.io/game-server-programming/introduction-to-the-game-server-architecture
30. https://veblush.github.io/posts/online-game-server-on-akkanet/
31. https://etteplan.com/stories/comparing-net-virtual-actor-frameworks
32. https://www.pistack.xyz/posts/2026-06-20-actor-model-frameworks-orleans-akkanet-protoactor-caf/
33. https://api.github.com/repos/asynkron/protoactor-dotnet (+ /releases, /contributors)
34. https://github.com/asynkron/protoactor-dotnet
35. https://raw.githubusercontent.com/asynkron/protoactor-dotnet/dev/CLUSTER_MEMBERSHIP_GOSSIP.md
36. https://github.com/asynkron/protoactor-dotnet/issues/1683
37. https://petabridge.com/blog/state-opentelemetry-dotnet/ and Phobos pages (https://phobos.petabridge.com/)
38. Search-result-only (not fetched in full, flagged as secondary): Inderscience Sykes/DiVito paper listing, NuGet Proto.Actor/Hyperion/Akka.Persistence.Sql pages, JVM Akka scheduler and rolling-update docs, Akka forum threads.
