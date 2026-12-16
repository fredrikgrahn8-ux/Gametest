# Microsoft Orleans as the cluster runtime for a persistent .NET MMO server cluster (research as of 2026-12-16)

Scope note: this extends, and does not repeat, the earlier overview in `Godot MMO befintliga resurser/backend_frameworks_and_services.md`. Almost every technical claim below comes from Microsoft Learn pages fetched on 2026-12-16. Each page carries an `updated_at` stamp in its front matter, and I cite it where it matters. Where a source is secondary, the finding says so. The GitHub releases page omits the year; the 2026 dating of 10.x releases is inferred from the earlier note (10.3.1 = 2026-08-28) and the "30 Oct" entry for 10.4.2.

Capability verdict legend used in the Inferences sections: **[OOTB]** provided out of the box, **[CUSTOM]** possible with custom code (effort stated), **[NO]** not suitable.

---

## 1. Current version, release cadence, license, governance, .NET requirements, Aspire status

### Takeaway
The current line is Orleans 10.x. The latest release on the GitHub page is v10.4.2 (30 Oct 2026), and the project is MIT-licensed and actively maintained by Microsoft. Orleans 10.x targets .NET 8, 9 and 10, and Aspire integration is first-class (Aspire.Hosting.Orleans).

### Cited Findings
- GitHub release list (year omitted on page): v10.4.2 on 30 Oct (latest, "tolerates legacy membership writers during rolling upgrades"); v10.4.1 on 28 Oct; v10.4.0 on 3 Oct; v10.3.1 on 28 Aug; v10.3.0 on 27 Aug; v10.2.2 on 21 Jul; v10.2.1 on 24 Jun. That is roughly one release every 1-2 months across 10.2 to 10.4. — [GitHub releases](https://github.com/dotnet/orleans/releases)
- The earlier research note independently records Wikipedia as showing 10.3.1 (2026-08-28), consistent with the above. — `backend_frameworks_and_services.md` (local note)
- "Orleans 10.0 targets .NET 8.0, .NET 9.0, and .NET 10.0"; Orleans 9.x targets .NET 8 and 9; Orleans 8.x targets .NET 8. — [Orleans overview (MS Learn, updated 2026-06-29)](https://learn.microsoft.com/en-us/dotnet/orleans/overview)
- The GitHub README says "licensed under the MIT license", and the repo has about 10.9k stars, 2.2k forks and 7,266 commits on main. The README fetch did not mention the .NET Foundation. — [github.com/dotnet/orleans](https://github.com/dotnet/orleans)
- FAQ: source is MIT, packages are on nuget.org, "Microsoft continues to invest in Orleans and accepts community contributions." It has been used in production within Microsoft since 2011 and by other companies since the 2015 public release. — [Orleans FAQ](https://learn.microsoft.com/en-us/dotnet/orleans/resources/frequently-asked-questions)
- What is new in 10.0: a built-in Dashboard (preview), stable Redis providers for clustering/persistence/reminders, and CancellationToken support for system targets. — [Orleans overview](https://learn.microsoft.com/en-us/dotnet/orleans/overview)
- Orleans 9.x added the strong-consistency grain directory, memory-based activation shedding, full CancellationToken support and a faster membership protocol; the default placement changed from Random to ResourceOptimized in 9.2. — [Migration guide](https://learn.microsoft.com/en-us/dotnet/orleans/migration-guide)
- Aspire: first-class support since Orleans 8.0. The `Aspire.Hosting.Orleans` package gives `AddOrleans().WithClustering/WithGrainStorage/WithReminders/WithStreaming/WithBroadcastChannel/WithGrainDirectory`, and `WithReplicas(n)` runs several silos. The docs example pins Aspire.Hosting 13.1.3 with Orleans 10.3.1. — [Orleans and Aspire integration (updated 2026-08-17)](https://learn.microsoft.com/en-us/dotnet/orleans/host/aspire-integration)
- Orleans 10.0 migration notes list breaking changes from 7.x. Rolling upgrades from 7.x to 10.0 are "not recommended" because of protocol changes (deploy a new cluster instead). The ADO.NET providers now require Microsoft.Data.SqlClient. `RegisterTimer` is obsolete. — [Migration guide](https://learn.microsoft.com/en-us/dotnet/orleans/migration-guide)
- 10.3.0 notes flag behaviour-changing updates: the Newtonsoft JSON storage serializer now has a type allow-list, RPC telemetry keys changed, and `IConfigureGrainContext` timing changed. — [10.3.0 release notes (newreleases.io mirror, secondary)](https://newreleases.io/project/github/dotnet/orleans/release/v10.3.0)
- 10.4.0 notes: membership-provider consistency fixes across many providers, a Clustering TestKit, a request-latency metric changed to a histogram, and RPC argument `[Id]` handling that can change wire IDs relative to 10.3.1. The Journaling and Durable Jobs packages remain `10.4.0-alpha.1`. — [10.4.0 release notes (mirror, secondary)](https://newreleases.io/project/github/dotnet/orleans/release/v10.4.0)

### Inferences
- Cadence is healthy, so a team adopting now would track 10.x. Minor releases still carry behaviour-changing items (serializer allow-list, telemetry keys, wire IDs), so pin versions and read the notes on each upgrade.
- Some 10.4.x release notes are about "legacy membership writers during rolling upgrades", which suggests membership internals were still being hardened as recently as Oct 2026.
- Verdict: running a long-lived .NET 10 / Godot-client-side-C# shop on this stack is **[OOTB]** from a licensing and maintenance standpoint. Governance beyond "Microsoft-maintained, MIT" was not verified.

### Gaps
- Whether Orleans is formally under the .NET Foundation: the README fetch did not say. The earlier note labels it "Microsoft-maintained"; not verified further.
- The exact calendar year printed on the release page (inferred as 2026).
- No official published support-lifetime policy for non-LTS Orleans minor versions was found.

---

## 2. Cluster membership, failure detection, reactivation time, split-brain, "at most one activation"

### Takeaway
Orleans ships a complete membership protocol (table-based agreement plus peer-to-peer probes with Lifeguard-style health scoring). PostgreSQL is a supported membership table, with Redis, Consul, ZooKeeper, Cassandra, Cosmos and others. Default failure detection is documented as about 15 seconds, though one other page says 90 seconds. Single activation is a hard guarantee in normal operation but best-effort during instability unless you opt into the strongly-consistent directory, which is still labelled preview.

### Cited Findings
- Supported `IMembershipTable` implementations: ADO.NET (PostgreSQL, MySQL/MariaDB, SQL Server, Oracle), DynamoDB, Cassandra, ZooKeeper, Cosmos DB, Azure Table, Consul, Redis, and in-memory for development. Implementations must use durable storage; "volatile configurations may result in cluster unavailability". — [Cluster management (updated 2026-06-29)](https://learn.microsoft.com/en-us/dotnet/orleans/implementation/cluster-management)
- Defaults for Orleans 9/10: each silo is monitored by 10 others, 2 suspicions declare a silo dead, suspicions are valid for 3 minutes, probes every 10 s, 3 missed probes trigger a suspicion. The doc states "typical failure detection time is approximately 15 seconds". Tunables are `NumProbedSilos`, `NumVotesForDeathDeclaration`, `DeathVoteExpirationTimeout`, `ProbeTimeout` and `NumMissedProbesLimit`. For Orleans 7/8 the monitored count was 3. — [Cluster management](https://learn.microsoft.com/en-us/dotnet/orleans/implementation/cluster-management)
- Contradicting figure: the migration guide says 9.0 reduced "default failure detection time from 10 minutes to 90 seconds". — [Migration guide](https://learn.microsoft.com/en-us/dotnet/orleans/migration-guide); the Orleans overview repeats "90 seconds vs 10 minutes" — [Overview](https://learn.microsoft.com/en-us/dotnet/orleans/overview). The two pages are inconsistent, so treat 15 s as the documented best case with indirect probing and 90 s as the conservative figure.
- Failure detector design: Lifeguard-inspired self-monitoring (thread-pool responsiveness within 1 s, timer accuracy within 3 s, a health score of 0-8 that stretches probe timeouts) and indirect probing. With default 2 votes, one negative acknowledgment from a healthy intermediary counts as both votes. — [Cluster management](https://learn.microsoft.com/en-us/dotnet/orleans/implementation/cluster-management)
- Membership views are globally totally ordered through a version row, with atomic writes. A new silo must validate two-way connectivity to every active silo before joining. Silos broadcast table snapshots on writes and also read the table periodically. — [Cluster management](https://learn.microsoft.com/en-us/dotnet/orleans/implementation/cluster-management)
- "Perfect failure detection" is enforced: once a silo is declared dead in the table, everyone stops talking to it and it terminates its own process when it learns this. An external supervisor (Kubernetes, systemd, a Windows service) must restart it with a new epoch. — [Cluster management](https://learn.microsoft.com/en-us/dotnet/orleans/implementation/cluster-management)
- If the membership table is unreachable, silos keep working and none are wrongly declared dead. Detection and joining are blocked ("completeness suffers, but accuracy doesn't"). — [Cluster management](https://learn.microsoft.com/en-us/dotnet/orleans/implementation/cluster-management)
- It handles any number of failures (not quorum-based). It is "proven effective in production with up to 200 silos but might face challenges beyond a thousand silos" because writes serialize through the version row. — [Cluster management](https://learn.microsoft.com/en-us/dotnet/orleans/implementation/cluster-management)
- Silo-death recovery: grains from a failed silo are not eagerly recreated; each is reactivated on the next call on an available silo. During the detection window "all calls to the grain will fail", and the delay is a configurable trade-off between detection speed and false positives. — [Orleans FAQ](https://learn.microsoft.com/en-us/dotnet/orleans/resources/frequently-asked-questions)
- Directory guarantee, headline: "at most one activation of a grain exists at any point in time". The default **distributed in-cluster directory is eventually consistent and "allows occasional duplicate activations during cluster instability"**. A **strongly-consistent in-cluster directory** (`AddDistributedGrainDirectory`) "prevents duplicate activations", but the docs mark it "available starting with Orleans 10.0... currently in **preview**". Storage-backed directories exist for ADO.NET (incl. PostgreSQL), Azure Table and Redis, configurable per grain type. — [Grain directory (updated 2026-10-27)](https://learn.microsoft.com/en-us/dotnet/orleans/host/grain-directory)
- Docs inconsistency: the implementation page says the strongly consistent directory "superseded" the eventually consistent one "in Orleans v9.0" with a virtual-synchrony design (30 ranges per silo, versioned range locks, recovery by querying all silos). The host page says the strong directory is a 10.0 preview and the default stays eventually consistent. — [Grain directory implementation (updated 2026-01-27)](https://learn.microsoft.com/en-us/dotnet/orleans/implementation/grain-directory) vs [Grain directory host page](https://learn.microsoft.com/en-us/dotnet/orleans/host/grain-directory)
- 10.3.0 notes: "single-activation guarantees were strengthened (#9958)" and rolling-upgrade handoffs for the distributed directory were made durable. 10.4.0 notes: directory recovery deactivates duplicate activations. — [10.3.0 notes](https://newreleases.io/project/github/dotnet/orleans/release/v10.3.0), [10.4.0 notes](https://newreleases.io/project/github/dotnet/orleans/release/v10.4.0) (mirrors, secondary)
- Older FAQ wording (via search snippet, not fetched in full): at most one instance per grain in normal operation; the guarantee can be violated "when a silo crashes or gets killed without a proper shutdown", with duplicates deactivated later. — [Bykov-era FAQ snapshot](https://sergeybykov.github.io/orleans/Documentation/frequently_asked_questions.html) (secondary, older)
- Stateless workers explicitly can have many activations per silo and cluster, and are not registered in the directory. — [Stateless worker grains](https://learn.microsoft.com/en-us/dotnet/orleans/grains/stateless-worker-grains)
- Message delivery is "at-most-once"; retries are the caller's job. — [Best practices](https://learn.microsoft.com/en-us/dotnet/orleans/resources/best-practices)
- The Orleans recommendation on directories: start with the default; when a "stronger single-activation guarantee" is needed, try a storage-based directory (e.g. Redis) first on a few grain types. — [Grain directory host page](https://learn.microsoft.com/en-us/dotnet/orleans/host/grain-directory)

### Inferences
- "Single owner per entity" is **[OOTB] best-effort**: hard in steady state, but a crash or partition can briefly produce two activations of the same cell grain with the default directory. For a ledger or cell ownership this matters. Combine the strongly-consistent (preview) or a PostgreSQL-backed directory with fencing at the data layer (e.g. a version or lease column in PostgreSQL) for anything money-like.
- Realistic failover for a cell: about 15-90 s of detection plus reactivation on first call. That is **fine for slow services and unacceptable for a 20 Hz sim without a fast client-side reconnect/handoff plan**. Tunables can shorten detection at false-positive cost; no source quantifies a safe floor.
- Membership via the same PostgreSQL the ledger uses is **[OOTB]** (ADO.NET). The membership table is "very light traffic", so load is not the concern; sharing the DB's availability is.
- The documented scale of membership is 200 silos in production. A planet-sized MMO cluster of tens of silos is well inside it.

### Gaps
- No post-mortem or measured end-to-end "silo dies, cell reactivated and serving" time was found; only the configuration defaults.
- Partition behaviour details beyond what the docs say (e.g. a jepsen-style test of Orleans single activation) were not found.
- The 15 s vs 90 s inconsistency was not resolved by a primary source.

---

## 3. Hosting a fixed-tick simulation (10-20 Hz ECS cell) inside Orleans

### Takeaway
Orleans does not provide a fixed-step loop or a dedicated-thread scheduler. A cell sim can be a long-lived grain driven by a grain timer, or (better matched to your design) a `BackgroundService` co-hosted in the silo with the Orleans client injected. The platform's cooperative scheduling model makes long CPU-bound work an explicit anti-pattern, and no real-time-simulation example in Orleans was found.

### Cited Findings
- Grain activations are single-threaded and by default process one request to completion before the next; deadlocks from call cycles are broken only by timeouts; reentrancy options are `[Reentrant]`, `[AlwaysInterleave]`, `[ReadOnly]`, `[MayInterleave]` and call-chain reentrancy. — [Request scheduling (updated 2026-03-11)](https://learn.microsoft.com/en-us/dotnet/orleans/grains/request-scheduling)
- "Orleans uses a cooperative multitasking model, it will not preempt the execution of a grain automatically", only warns on long-running calls, and "grain calls should not execute any long-running tasks... Grains should return as soon as possible". — [FAQ](https://learn.microsoft.com/en-us/dotnet/orleans/resources/frequently-asked-questions)
- Best practices: "Never perform a thread-blocking operation within a grain." Unsuitable apps include those needing "memory shared between entities", "a small number of large entities [that] may be multithreaded", "global coordination", and "operations that run for a long time. Batch jobs, SIMD tasks. This depends on the need of the application and may be a fit for Orleans." — [Best practices (updated 2026-03-30)](https://learn.microsoft.com/en-us/dotnet/orleans/resources/best-practices)
- Grain timers (`RegisterGrainTimer`): the period is measured from completion of the previous callback's Task to the next invocation, so callback time stretches the interval ("an important deviation from System.Threading.Timer"). Callbacks never run concurrently with themselves or other turns unless `Interleave = true`. `KeepAlive = true` stops idle collection. The timer stops if the grain deactivates or the silo crashes. — [Timers and reminders (updated 2026-06-29)](https://learn.microsoft.com/en-us/dotnet/orleans/grains/timers-and-reminders)
- Reminders: "shouldn't use reminders for high-frequency timers; their period should be measured in minutes, hours, or days." Docs say timers suit "a small resolution... reasonably expressible in seconds or minutes". — [Timers and reminders](https://learn.microsoft.com/en-us/dotnet/orleans/grains/timers-and-reminders)
- Rule of thumb from the FAQ: "a single grain can generally handle up to a few thousand trivial calls per second"; be wary of "hundreds of requests per second" to one grain; the throughput of a grain is limited by its single thread. — [FAQ](https://learn.microsoft.com/en-us/dotnet/orleans/resources/frequently-asked-questions)
- `GrainService` is a special per-silo, non-idle-collected, non-migratable service (reminders are built on it) with ring-partitioned responsibility. `GrainServiceClient` "isn't guaranteed to access the GrainService on the local silo". — [Create a GrainService](https://learn.microsoft.com/en-us/dotnet/orleans/grains/grainservices)
- The docs' recommended way to run background work next to a silo is a standard .NET `BackgroundService`/`IHostedService` (registered after `UseOrleans`), with `IGrainFactory`/`IClusterClient` injected. Startup tasks are still supported but not recommended. A silo hosting its own client avoids a network hop and "if the grain is a stateless worker or happens to be activated on the same silo... no serialization or network communication is needed at all". Drawback: "blocking I/O or lock contention causing thread starvation can affect grain code performance". — [Startup tasks & background services](https://learn.microsoft.com/en-us/dotnet/orleans/host/configuration-guide/startup-tasks), [Orleans clients](https://learn.microsoft.com/en-us/dotnet/orleans/host/client)
- The membership failure detector itself checks thread-pool responsiveness (work items within 1 s) and timer accuracy (within 3 s); a CPU-saturated host can therefore be scored unhealthy and voted dead. — [Cluster management](https://learn.microsoft.com/en-us/dotnet/orleans/implementation/cluster-management)
- Searching for Orleans-based real-time game simulation found only: the Microsoft Adventure text-game sample (player and room grains, presented as scaling toward MMO), a Tic Tac Toe lobby sample, a presence sample, a 2015 Game Developer article (HTTP/JSON front end for Unity; no tick-loop discussion), and a 2017 slide deck suggesting one grain per match. — [Adventure sample](https://learn.microsoft.com/en-us/dotnet/orleans/tutorials-and-samples/adventure), [Game Developer 2015 article (secondary)](https://gamedeveloper.com/programming/creating-scalable-backends-for-games-using-open-source-orleans-framework), [TGC 2017 slides (secondary)](https://fr.slideshare.net/AshkanSaeediMazdeh/scalable-gameserverstgc)

### Inferences
- A cell as a plain grain with `RegisterGrainTimer(Period=50 ms)`: **[CUSTOM], low effort to wire, but poor fit**. The tick runs on the shared .NET thread pool, a 150-300 player ECS step of several ms occupies a scheduler turn, and any pause (GC, a busy neighbour) skews the period. Nothing documented provides catch-up or fixed-timestep semantics. Orleans offers no per-grain dedicated thread, so ECS work competes with every other grain on the silo.
- A cell sim as a **separate hosted loop in the silo process (or its own process) with its own thread(s)**, using the Orleans client only for coordination and persistence: **[CUSTOM], moderate effort**, and this keeps the 10-20 Hz loop outside the cooperative scheduler. Orleans then supplies membership, placement, the registry of "who owns this cell" and the slow services, not the tick.
- Reminders for the tick: **[NO]**. A single-grain-turn tick at high load: **[NO] suitable for 150-300-player entity simulation** in my judgement, because the docs' own guidance (small entities, no long-running CPU work, no shared memory) argues against it. This conclusion is the author's inference rather than a quoted statement.
- Because the failure detector reads thread-pool and timer health, a cell box that saturates its cores can hurt its own cluster standing. Keep the sim on dedicated threads, reserve cores, and consider running sim processes as silos with a `silo role` metadata flag, or as non-silo Orleans clients.

### Gaps
- No documentation or community write-up found of a 10-60 Hz ECS tick loop inside an Orleans silo, so there is no field evidence for or against.
- No documented API to run a grain on a dedicated thread or custom `TaskScheduler`. Not finding it is not proof it is absent.
- No published CPU/GC pause measurements of Orleans silos under a sim load.

---

## 4. Placement control: pinning and moving a cell

### Takeaway
Orleans placement is extensible and offers silo-role-based and metadata-filter placement, custom directors and activation migration, so a world server can pin a cell grain to a chosen machine and move it. Automatic rebalancing/repartitioning exist but are still experimental, and the docs and FAQ caution against hand-pinning.

### Cited Findings
- Built-in strategies: resource-optimized (default since 9.2; CPU/memory/activation-count weighted with a Kalman-filter smoother), random, prefer-local, hash-based, activation-count-based ("power of two choices"), stateless-worker, and **silo-role-based** ("deterministic placement strategy placing grains on silos with a specific role"). — [Grain placement (updated 2026-01-28)](https://learn.microsoft.com/en-us/dotnet/orleans/grains/grain-placement)
- Custom placement: implement `IPlacementDirector.OnAddActivation(strategy, target, context)` and return any `SiloAddress` from `context.GetCompatibleSilos(target)`. The docs' sample deterministically maps the grain key to a silo number. Register with `AddPlacementDirector<TStrategy,TDirector>()` and tag the grain class with a strategy attribute. — [Grain placement](https://learn.microsoft.com/en-us/dotnet/orleans/grains/grain-placement)
- Placement filters (9+): silo-metadata-based `RequiredMatchSiloMetadata` and `PreferredMatchSiloMetadata` (compare the calling silo's metadata with candidates), plus custom `IPlacementFilterDirector`. Metadata is an immutable string-to-string dictionary per silo, supplied by config or code. — [Grain placement filtering (updated 2026-01-23)](https://learn.microsoft.com/en-us/dotnet/orleans/grains/grain-placement-filtering), [Silo metadata](https://learn.microsoft.com/en-us/dotnet/orleans/host/configuration-guide/silo-metadata)
- **Migration**: grain activations move between silos preserving in-memory state through dehydrate/rehydrate (`IGrainMigrationParticipant`, or automatic for `IPersistentState`). A grain requests it with `this.MigrateOnIdle()`, and a target silo can be hinted via `RequestContext.Set(IPlacementDirector.PlacementHintKey, targetSilo)`. `[Immovable]` blocks only *automatic* migration. Non-migratable types: client grains, system targets, grain services, stateless workers. — [Grain lifecycle: migration (updated 2026-03-30)](https://learn.microsoft.com/en-us/dotnet/orleans/grains/grain-lifecycle)
- **Activation repartitioning** (experimental, `ORLEANSEXP001`): moves grains closer to the grains they talk to most. **Activation rebalancing** (Orleans 10, experimental `ORLEANSEXP002`): singleton-grain-coordinated memory and activation-count balancing across at least 2 silos. Both are described as most useful at larger scale; docs advise avoiding them for 2-3 silo clusters. — [Grain placement](https://learn.microsoft.com/en-us/dotnet/orleans/grains/grain-placement)
- 10.2.2 notes: local-first placement directors now respect placement hints and non-Active silos are excluded. 10.4.1 notes: graceful silo retirement and explicit activation migration carry queued requests to the destination silo. — [GitHub releases](https://github.com/dotnet/orleans/releases)
- Activated grains are not rebalanced automatically when a new silo is added, by default. — [Best practices](https://learn.microsoft.com/en-us/dotnet/orleans/resources/best-practices)
- The FAQ cautions: "Can I tell Orleans where to activate a grain? ... possible using restrictive placement strategies, but we generally consider this a rather advanced pattern... specific placement may hurt your application's scalability as well as resilience to system failure." — [FAQ](https://learn.microsoft.com/en-us/dotnet/orleans/resources/frequently-asked-questions)

### Inferences
- "World server assigns grid squares to cell servers by load" maps to a custom `IPlacementDirector` that consults a placement table (or metadata filters on silo roles). **[CUSTOM], small-to-moderate code (tens to low hundreds of lines)**. Moving a cell: `MigrateOnIdle` with a placement hint is **[OOTB]** as a primitive, but the migration is dehydrate/rehydrate of the *grain's* state at idle time, which must be designed around a running sim (stop tick, serialize ECS snapshot, rehydrate).
- Whether migration is quick enough to be invisible to 150-300 connected players is unmeasured; plan on an explicit handover protocol and gateway rerouting.
- Role-based and metadata-based placement is **[OOTB]** and good for "slow services on silo type A, cells on silo type B".

### Gaps
- No documented latency or throughput for activation migration of a large-state grain.
- The 10.3.0-era "placement hints" docs were mentioned in the release notes, but the specific docs page was not fetched. The `PlacementHintKey` snippet comes from the lifecycle page.

---

## 5. Messaging performance: silo-to-silo, client-to-grain, observers, streams, ghost replication

### Takeaway
Orleans messaging is fast enough for services (millions of messages per second cluster-wide at Orleans 7) but no per-call latency figures are published, there are no official numbers for 10-20 Hz bulk ghost replication, and its client observer model is one-way best-effort. For neighbouring-cell ghost entities, direct sockets or a dedicated transport are the better fit.

### Cited Findings
- Orleans 7 blog: improvements of "40% to over 120% across a variety of scenarios"; hosted-client tests: Orleans 3.x "over 1.5 million messages per second", Orleans 7 "up to 4.5 million messages per second". Hardware not named in the text; no latency figures given; benchmark project is in the repo. — [What's new in Orleans 7 (devblogs, 2022)](https://devblogs.microsoft.com/dotnet/whats-new-in-orleans-7)
- Third-party benchmark (Etteplan, 2022-06-21, updated 2022-06-30) of Orleans 3.6.0 vs Proto.Actor, Akka.NET, Dapr: 6-node Orleans cluster on Azure D4s v4/v5 VMs (4 cores, 16 GB). Orleans used the least peak memory and was among the slowest to *activate* actors. The article gives no numeric Orleans latency in text and concludes framework differences are modest versus business logic. — [Etteplan benchmark (secondary, dated)](https://www.etteplan.com/stories/benchmark-net-virtual-actor-frameworks)
- Rule of thumb from the FAQ: a single grain handles a few thousand trivial calls per second. — [FAQ](https://learn.microsoft.com/en-us/dotnet/orleans/resources/frequently-asked-questions)
- A user discussion reports client-call latency "< 60 ms" normally and "> 300 ms" during a CPU spike while grain execution stayed single-digit ms; no maintainer response and no resolution. — [dotnet/orleans discussion #8735 (single anecdotal report)](https://github.com/dotnet/orleans/discussions/8735)
- Best practices: avoid chatty grain communication ("Direct memory use is significantly less expensive than message passing"); avoid bottleneck/registry grains and use staged aggregation. — [Best practices](https://learn.microsoft.com/en-us/dotnet/orleans/resources/best-practices)
- Clients: a co-hosted client in the silo is "the recommended approach for most applications". External clients connect via **gateway** (default port 30000; silo-to-silo 11111). The FAQ says silos are meant for a back end behind a front-end tier (Web API/socket server/SignalR), and exposing TCP endpoints to the Internet "is not a good practice from the security point of view". — [Orleans clients](https://learn.microsoft.com/en-us/dotnet/orleans/host/client), [Server configuration](https://learn.microsoft.com/en-us/dotnet/orleans/host/configuration-guide/server-configuration), [FAQ](https://learn.microsoft.com/en-us/dotnet/orleans/resources/frequently-asked-questions)
- Observers: "sent as one-way, best-effort messages", "inherently unreliable", handlers are non-reentrant, ObserverManager expires subscriptions after a set duration (docs example 5 min) so clients must resubscribe on a timer. A client observer reference must be deleted explicitly or the client leaks memory. `[OneWay]` is available for fire-and-forget. — [Observers (updated 2026-03-30)](https://learn.microsoft.com/en-us/dotnet/orleans/grains/observers), [Orleans clients](https://learn.microsoft.com/en-us/dotnet/orleans/host/client)
- Streams: providers documented are Azure Event Hubs, Azure Queue and queue adapters (plus in-memory stream provider). Delivery guarantees depend on the provider (best-effort to at-least-once; exactly-once buildable). The doc says streams are compatible with "Kafka"-style queues, but the documented providers are Azure-oriented. — [Streaming overview (updated 2026-01-23)](https://learn.microsoft.com/en-us/dotnet/orleans/streaming/)
- Broadcast channel (replaced SimpleMessageStreams in Orleans 7): non-persistent, implicit subscription, fire-and-forget fan-out, "messages are lost if no subscribers are active". — [Broadcast channels](https://learn.microsoft.com/en-us/dotnet/orleans/streaming/broadcast-channel), [Migration guide](https://learn.microsoft.com/en-us/dotnet/orleans/migration-guide)
- Streams not versioned. — [Grain versioning](https://learn.microsoft.com/en-us/dotnet/orleans/grains/grain-versioning/grain-versioning)
- Halo 4 scale (secondary, talk summaries): "hundreds of thousands of requests per second" and 1 million users on day one / 4 million in the first week, per a SREcon talk summary found by search (not fetched). The InfoQ talk page (QCon 2015) only summarises the services and does not give numbers. — [InfoQ Halo 4 talk](https://www.infoq.com/presentations/halo-4-orleans/); numbers via search snippet of [USENIX SREcon15 talk page](https://usenix.org/conference/srecon15/program/presentation/mccaffrey)

### Inferences
- Client-to-grain: using Orleans gateways as the game's client path is **[NO]** for a LiteNetLib UDP game: the Orleans client protocol is TCP and exposes silo endpoints, so your gateway processes (LiteNetLib to clients) should be Orleans clients (or co-hosted) and translate. **[OOTB]** for that internal hop.
- Ghost-entity replication between neighbouring cells at 10-20 Hz: grain calls would work technically but add serialization, a per-message scheduler turn and at-most-once semantics for a stream of full-state snapshots; this is **[NO] preferable to direct sockets/UDP or a pub/sub like NATS** in my judgement. Orleans could still carry the *control plane* (who neighbours whom, endpoint discovery).
- Broadcast channel is **[OOTB]** for low-importance fan-out inside the cluster (e.g. global announcements, market ticker). Streams with Event Hubs/Azure Queue are Azure-cloud-oriented; **no non-Azure stream provider (Kafka, NATS, Redis) was verified** as official.
- Observers over the client gateway are **[NO]** for the per-tick player state path and **[OOTB]** for rare notifications.

### Gaps
- No official silo-to-silo per-call latency (µs/ms) or throughput figures for Orleans 9/10; the 2022 benchmark charts were unreadable in the text. Orleans 8/9 performance claims were not found.
- Community stream providers (NATS, Kafka, Redis Streams) were searched in summary only and not verified.
- The 2014 MSR paper numbers (e.g. 130k heartbeats/s on 25 servers) come from a search snippet of a mirrored gitbook and were not fetched or cited as findings.

---

## 6. Persistence: PostgreSQL, Redis, Marten, transactions, event sourcing, ledger

### Takeaway
ADO.NET grain storage supports PostgreSQL out of the box, with JSON serialization by default and optimistic concurrency by ETag. Orleans transactions are "serializable" ACID across grains but their documented state stores are Azure-centred, so for a double-entry money ledger in PostgreSQL, keep the ledger as a PostgreSQL service behind a grain facade rather than rely on Orleans transactions. JournaledGrain (event sourcing) exists but is documented as likely to change.

### Cited Findings
- ADO.NET grain storage supports SQL Server, MySQL/MariaDB, PostgreSQL and Oracle; configured via `AddAdoNetGrainStorage(name, options{Invariant, ConnectionString})`; by default serialized with Newtonsoft.Json via `IGrainStorageSerializer` (customizable); queries and tables are scripts you can tune. — [ADO.NET grain persistence (updated 2026-03-30)](https://learn.microsoft.com/en-us/dotnet/orleans/grains/grain-persistence/relational-storage)
- 10.3.0: "Persistent state operations are now concurrency-safe", the JSON storage serializer gained a type allow-list. 10.1.0 notes list SQLite ADO.NET persistence. — [10.3.0 notes (mirror)](https://newreleases.io/project/github/dotnet/orleans/release/v10.3.0), [search snippet of 10.1.0 notes](https://newreleases.io/project/github/dotnet/orleans/release/v10.1.0)
- Redis providers (clustering, persistence, reminders) are listed as stable in 10.0. — [Overview](https://learn.microsoft.com/en-us/dotnet/orleans/overview)
- Storage-failure semantics: no automatic retry in built-in providers; failures propagate to the caller; write is explicit via `WriteStateAsync` (call timing is up to the app). Optimal throughput comes from multiple smaller grains. — [Best practices](https://learn.microsoft.com/en-us/dotnet/orleans/resources/best-practices)
- Transactions: "distributed ACID transactions against persistent grain state", "serializable isolation", decentralized (no central coordinator) via the `Microsoft.Orleans.Transactions` package; opt-in on both silo and client; transactional grains must be `[Reentrant]`; client can use `ITransactionClient`. The documented transactional state storage is `ITransactionalStateStorage<T>` with Azure Table as the example; other stores exist (a DynamoDB transactional conflict fix appears in 10.3.0 notes), and a fallback bridge to `IGrainStorage` exists but is "less efficient and might not be supported in the future". The docs do not name a PostgreSQL implementation. — [Transactions (updated 2026-03-30)](https://learn.microsoft.com/en-us/dotnet/orleans/grains/transactions), [10.3.0 notes (mirror)](https://newreleases.io/project/github/dotnet/orleans/release/v10.3.0)
- Transaction failures other than `OrleansTransactionAbortedException` leave an unknown state; advice: wait a call timeout before verifying or retrying. — [Transactions](https://learn.microsoft.com/en-us/dotnet/orleans/grains/transactions)
- Event sourcing: `JournaledGrain<TState,TEvent>` with three built-in log-consistency providers; the page says "we expect to extend or change the list of log consistency providers soon". The 10.4.0 notes mark "Journaling" packages as `10.4.0-alpha.1` and its contracts as changed. — [Event sourcing overview (updated 2026-03-30)](https://learn.microsoft.com/en-us/dotnet/orleans/grains/event-sourcing/), [10.4.0 notes (mirror)](https://newreleases.io/project/github/dotnet/orleans/release/v10.4.0)
- Marten (the earlier note's candidate for PostgreSQL events) is not an Orleans first-party provider; no Orleans/Marten official integration was found in this pass.

### Inferences
- Grain state in PostgreSQL via ADO.NET: **[OOTB]**, adequate for guilds, contracts, structure state and the single persistence writer pattern (one grain batches writes). Grain state tables are Orleans-shaped JSON/ETag rows, so a relational double-entry ledger (accounts, postings, constraints, audit) should stay **your own schema**, accessed from the ledger service/grain with ordinary SQL transactions; Orleans single-activation is *not* a substitute for DB-level constraints because duplicate activations are possible under the default directory.
- Orleans transactions across grains: **[OOTB] for Azure/AWS stores, [CUSTOM] high effort for PostgreSQL** (implement `ITransactionalStateStorage`). Not recommended as the money path. Treat as unproven for this stack.
- Event sourcing via JournaledGrain: **[OOTB] but unstable API**; a separate event-store library in PostgreSQL is lower risk.

### Gaps
- No Orleans transactions performance numbers were fetched (a blog titled "Solving a Transactions Performance Mystery" surfaced in search but was not read).
- No verified PostgreSQL implementation of transactional state storage; none found on the docs pages read.
- Maturity of Marten or other third-party Orleans persistence providers was not investigated.

---

## 7. Operations: upgrades, heterogeneous silos, dev, Docker/Kubernetes, observability, GC

### Takeaway
Orleans supports rolling upgrades through grain interface versioning, heterogeneous clusters, a one-process development cluster, and a Kubernetes hosting package that integrates with pod lifecycle. Observability goes through OpenTelemetry metrics and traces, plus a built-in dashboard that is still preview. Memory shedding is available, but there is no GC/latency guidance for tight loops.

### Cited Findings
- Grain interface versioning: `[Version(n)]` on interfaces; default is backward-compatible only, with random placement among compatible silos; strategies configurable through `GrainVersioningOptions`; "silos can support different versions of a grain type" and the cluster tracks which grain implementations live on which silo, enabling **heterogeneous silos**. Limits: no versioning for stateless workers, streams not versioned. — [Grain interface versioning (updated 2026-01-28)](https://learn.microsoft.com/en-us/dotnet/orleans/grains/grain-versioning/grain-versioning), [Overview](https://learn.microsoft.com/en-us/dotnet/orleans/overview)
- Major-version rolling upgrades: not supported from 3.x to 7.0 (wire protocol change) and "not recommended" from 7.x to 10.0; use a blue/green new cluster. Within 10.x, release notes handle rolling upgrade explicitly (10.3.0 durable directory handoffs; 10.4.2 legacy membership writers). ClusterId can be varied to run blue/green clusters sharing storage. — [Migration guide](https://learn.microsoft.com/en-us/dotnet/orleans/migration-guide), [Server configuration](https://learn.microsoft.com/en-us/dotnet/orleans/host/configuration-guide/server-configuration), [GitHub releases](https://github.com/dotnet/orleans/releases)
- Development: `UseLocalhostClustering()` configures a local cluster; `Microsoft.Orleans.TestingHost`'s `TestCluster` builds in-memory two-silo clusters; Orleans 9 added an in-process test cluster. — [Server configuration](https://learn.microsoft.com/en-us/dotnet/orleans/host/configuration-guide/server-configuration), [Best practices](https://learn.microsoft.com/en-us/dotnet/orleans/resources/best-practices), [Overview](https://learn.microsoft.com/en-us/dotnet/orleans/overview)
- Kubernetes: `Microsoft.Orleans.Hosting.Kubernetes` + `UseKubernetesHosting()` sets silo name to pod name, advertised IP to pod IP, reads `orleans/serviceId` and `orleans/clusterId` pod labels, marks silos without pods dead at startup, and two silos watch the Kubernetes API at runtime. It does not replace a clustering provider. The docs example uses `maxUnavailable: 0`, `maxSurge: 1`, `terminationGracePeriodSeconds: 180`, and `DOTNET_SHUTDOWNTIMEOUTSECONDS=120`. The recommended liveness probe is simple and local, because Orleans' own probes handle cluster health. Restrictive CPU limits are discouraged for interactive load. — [Kubernetes hosting (updated 2026-06-29)](https://learn.microsoft.com/en-us/dotnet/orleans/deployment/kubernetes)
- Docker Compose is not specifically documented in the pages fetched, but Aspire supports `WithReplicas` and can publish to Kubernetes (`aspire publish`, Helm). — [Orleans and Aspire](https://learn.microsoft.com/en-us/dotnet/orleans/host/aspire-integration), [Kubernetes hosting](https://learn.microsoft.com/en-us/dotnet/orleans/deployment/kubernetes)
- Observability: since Orleans 7, standard .NET Metrics (`Microsoft.Orleans` meter) and `ActivitySource` tracing integrate with OpenTelemetry; `dotnet-counters` works. — [Migration guide: OpenTelemetry section](https://learn.microsoft.com/en-us/dotnet/orleans/migration-guide)
- Dashboard: built-in `Microsoft.Orleans.Dashboard` in Orleans 10, explicitly "currently in **preview**". It has cluster overview, per-grain-type method profiling, reminders, live logs and grain state inspection. It can be co-hosted or run on a client and be protected with ASP.NET authorization. For pre-10, the community OrleansDashboard (OrleansContrib) is the option. — [Orleans Dashboard (updated 2026-02-23)](https://learn.microsoft.com/en-us/dotnet/orleans/dashboard/)
- Memory: memory-based activation shedding (opt-in, default limit 80% / target 75%, polled every 5 s), idle collection `CollectionAge` default 15 min. — [Grain lifecycle](https://learn.microsoft.com/en-us/dotnet/orleans/grains/grain-lifecycle)
- Grain lifecycle caveat: "applications shouldn't rely on the grain lifecycle always executing during grain deactivations" (silo crashes skip `OnDeactivateAsync`). — [Grain lifecycle](https://learn.microsoft.com/en-us/dotnet/orleans/grains/grain-lifecycle)
- In-memory / development stubs (in-memory reminders, in-memory membership with a "primary silo") are for development only. — [Cluster management](https://learn.microsoft.com/en-us/dotnet/orleans/implementation/cluster-management), [Timers and reminders](https://learn.microsoft.com/en-us/dotnet/orleans/grains/timers-and-reminders)

### Inferences
- Heterogeneous silos plus metadata plus role placement is **[OOTB]** and is what lets "cell silo", "slow-services silo" and "gateway client" run different binaries with one membership.
- Rolling upgrade of grain *interfaces* is **[OOTB]**; rolling upgrade of *the sim binary's* wire formats (ghost snapshot formats, saved ECS state) is **[CUSTOM]**: Orleans's versioning covers grain interfaces, not your own sockets.
- Dashboard preview status means plan on OpenTelemetry + your own Grafana for production.
- Compose/Kubernetes: Kubernetes path is documented and **[OOTB]**; for a Linux-only dev setup, localhost clustering plus a PostgreSQL membership table is straightforward.

### Gaps
- No GC-tuning or latency-jitter guidance (Server GC, concurrent GC, pause targets) for Orleans silos was found.
- Docker Compose-specific guidance for Orleans was not found in the pages read.
- No published numbers for graceful-shutdown/handoff duration of a silo with many migratable grains.

---

## 8. Documented production users in games and at scale; limits, post-mortems, criticisms

### Takeaway
Orleans was built for Halo 4's services (stats/presence-style backend, actor-per-entity, not a simulation) and is used across Azure, Xbox, Skype, PlayFab and Gears backends per Microsoft's own claims. Third-party game studio mentions exist but are older or secondary. No Orleans-based real-time simulation nor candid "why we left" post-mortem was found.

### Cited Findings
- Microsoft states: "Microsoft uses Orleans in Azure, Xbox, Skype, Halo, PlayFab, Gears of War, and many other internal services." The listed common uses include gaming, banking, chat, GPS tracking, stock trading. — [Orleans overview](https://learn.microsoft.com/en-us/dotnet/orleans/overview)
- Halo 4 services were built on Orleans: 343 Industries' talk (QCon London 2015) covers "the challenges faced when building the Halo 4 services" and "why the Actor Model and Orleans were chosen". — [InfoQ: Halo 4 and Orleans](https://www.infoq.com/presentations/halo-4-orleans/)
- Search results (secondary, not fetched in full): IO Interactive (Hitman) used Orleans for game logic and stateful user sessions; Live Tech Games' Microsoft customer story calls them pioneers of using Orleans as a gaming backend; Halo's "hundreds of thousands of requests per second". — [IO Interactive slide deck (secondary)](https://www.slideshare.net/slideshow/christian-corsano-iointeractive-hitman-the-first-episodic-aaa-game-and-azure/76575231), [Live Tech Games customer story (secondary)](https://www.microsoft.com/en/customers/story/1660597148686808572-live-tech-games-azure-gaming-fifa-world-cup-uk), [USENIX SREcon15 talk page (secondary)](https://usenix.org/conference/srecon15/program/presentation/mccaffrey)
- Samples: Adventure (text MMO-style, player and room grains), Tic Tac Toe, presence service. The Adventure sample page frames the world as needing to scale to many rooms and players. — [Adventure sample](https://learn.microsoft.com/en-us/dotnet/orleans/tutorials-and-samples/adventure)
- Production-scale membership claim: "up to 200 silos". — [Cluster management](https://learn.microsoft.com/en-us/dotnet/orleans/implementation/cluster-management)
- Orleans' own docs say it is unsuitable for apps where memory must be shared, with few large multithreaded entities, needing global coordination, or running long operations. — [Best practices](https://learn.microsoft.com/en-us/dotnet/orleans/resources/best-practices)
- Criticisms found: one of the creators (Bykov) says the "actor" term caused confusion and the team spent effort explaining it — [Temporal blog: The curse of the A-word](https://temporal.io/blog/sergey-the-curse-of-the-a-word); an Akka-user thread complains that lifetime management is fully framework-controlled — [Akka user group thread (secondary, old)](https://groups.google.com/d/msg/akka-user/C0WGdTs2gyM/-tQFEC9pPzQJ). Both are about the model, not a team leaving.
- Orleans 7 broke wire compatibility and identities/serialization, and 10.x also changes some wire IDs/telemetry between minors, which is a recurring upgrade cost. — [Migration guide](https://learn.microsoft.com/en-us/dotnet/orleans/migration-guide), [10.4.0 notes (mirror)](https://newreleases.io/project/github/dotnet/orleans/release/v10.4.0)
- EA/BioWare's Project Orbit (Java) was inspired by Orleans (from the earlier research note, MSR project page). — [MSR Orleans project](https://www.microsoft.com/en-us/research/project/orleans/)

### Inferences
- Halo-class use is "entity services behind a game", i.e. matchmaking, stats, presence, sessions, which matches your *slow services* (NPC strategy, ledger façade, contracts/market, guilds, persistence writer). It does not evidence real-time simulation in Orleans.
- The absence of a public Orleans MMO tick-loop reference means choosing Orleans for cells is a pioneering decision with unknown failure modes.

### Gaps
- No "why we left Orleans" post-mortem or game-specific Orleans-limits write-up was found despite targeted searches.
- Gears of War and Sea of Thieves / Age of Empires use of Orleans could not be verified beyond Microsoft's generic list (Gears) and not at all (Sea of Thieves, Age of Empires).
- Details of Halo's workload (services list, latencies) were not retrieved; the talk page is a stub.

---

## 9. Overall: how far Orleans can carry the whole cluster, and where it stops

### Takeaway
Orleans can credibly be your cluster runtime for everything except the hot simulation and replication paths: membership, discovery, failure detection, placement of services and cell ownership, versioned rolling upgrades and slow-service actors. It should **not** run the 10-20 Hz ECS loop or ghost-entity streaming inside its cooperative scheduler or messaging.

### Cited Findings (summary of evidence from sections above)
- Membership and failure detection with PostgreSQL table are out of the box — [Cluster management](https://learn.microsoft.com/en-us/dotnet/orleans/implementation/cluster-management).
- Single-owner guarantee is steady-state hard but best-effort under instability unless you opt into a preview strongly-consistent directory — [Grain directory](https://learn.microsoft.com/en-us/dotnet/orleans/host/grain-directory).
- Placement control, filters and migration exist; automatic rebalancing is experimental — [Grain placement](https://learn.microsoft.com/en-us/dotnet/orleans/grains/grain-placement).
- Orleans' own guidance steers long-running and CPU-bound work and shared-memory designs away from grains — [Best practices](https://learn.microsoft.com/en-us/dotnet/orleans/resources/best-practices).

### Inferences (per-capability table, author's judgement)
| Capability needed | Verdict |
|---|---|
| Membership, discovery, failure detection (PostgreSQL table) | **[OOTB]** |
| Silo auto-removal and restart under Kubernetes / systemd | **[OOTB]** (external restart supervisor needed) |
| Single owner per cell/entity, steady state | **[OOTB]** |
| Single owner under partition/crash with zero overlap | **[CUSTOM]**: strongly-consistent directory (preview) or storage directory, plus DB-level fencing |
| Placement by silo role / metadata | **[OOTB]** |
| World-server-driven "this grid square on that cell server" | **[CUSTOM]**: small custom `IPlacementDirector` |
| Moving a cell between machines without losing state | **[CUSTOM]**: `MigrateOnIdle` + hint + your own ECS snapshot handover |
| Automatic load rebalancing of cells | **[NO]** to rely on (experimental; not designed around a sim) |
| 10-20 Hz ECS loop of 150-300 players inside a grain | **[NO]** (cooperative scheduler, no dedicated thread, timer drift) |
| Same loop as a co-hosted `BackgroundService`/own threads, Orleans for coordination | **[CUSTOM]**, moderate |
| Ghost-entity replication at 10-20 Hz | **[NO]** (use direct sockets/NATS-like transport; Orleans for discovery only) |
| LiteNetLib UDP edge | **[NO]** in Orleans; gateway processes act as Orleans clients **[OOTB]** internally |
| Slow services (NPC strategy, market, guilds, social, lazy production) as grains | **[OOTB]** |
| Ledger on PostgreSQL | **[CUSTOM]**: own schema/SQL behind a grain façade; Orleans transactions not recommended on PostgreSQL |
| Rolling upgrades of grain interfaces | **[OOTB]** |
| Dashboards/observability | **[OOTB]** OpenTelemetry; dashboard is preview |
| Aspire/Kubernetes deployment | **[OOTB]** |

Fit with the stated 3-plane process model: gateways and cell servers could be Orleans silos or Orleans clients with roles in metadata; world server becomes the placement authority grain; slow services become grains; cell sim stays an ordinary hosted loop. Tool exposure: this removes the need to write membership/discovery/failure detection/placement/single-owner (except the hot path caveats) but adds a grain-oriented programming model, version-upgrade chores and a dependency on Orleans internals around the sim handover.

### Gaps
- No empirical test of this exact architecture exists in the sources. A spike is needed to measure: cell-grain tick jitter on the shared thread pool, failover time with tuned membership settings, and migration handover time.
- Interaction between sim-heavy CPU load and Orleans' health-scored failure detector (false-positive deaths) is plausible from the docs but unmeasured.
