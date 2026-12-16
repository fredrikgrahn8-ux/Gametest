# Orchestration, coordination primitives and game-specific cluster frameworks as alternatives to actor frameworks for a persistent .NET MMO server cluster (as of 2026-12-16)

Method note: about 60 tool calls. Primary pages (docs, GitHub API/raw LICENSE files, release endpoints) were fetched where possible. Where a fact comes only from a web-search result summary, it is marked "(search summary)". GitHub API figures were fetched 2026-12-16 via WebFetch of api.github.com. Orleans, Akka.NET and Proto.Actor are not covered (other researchers). Items already settled in earlier notes (`Godot MMO befintliga resurser/backend_frameworks_and_services.md`, `backend_case_studies_and_patterns.md`: Agones release cadence 1.57-1.60, ET/GeekServer/NoahGameFrame/KBEngine/Pitaya license table, Rivet shift, OpenMU, Albion basics) are only referenced, not repeated, unless re-verified here.

## 1. "Plain processes + orchestrator": Kubernetes, k3s, Agones, Open Match, Nomad, Consul, Docker Swarm, systemd

### Takeaway
Kubernetes (single-box via k3s) provides nearly every cluster function asked for except "dynamic start/stop by game load" and "each grid square has exactly one owner", which the team must still write as a small cell-manager controller using the Lease API (or a StatefulSet with stable ordinals). Agones is Apache-2.0 and active but is built for session-style servers with 10-minute/1-hour eviction assumptions; it gives allocation, fleets and ports but no persistent-world semantics, so it is optional glue rather than a fit. Nomad and Consul are BSL 1.1 (IBM copyright), usable in production for a game but not forkable into a competing product; they are lighter than Kubernetes but carry less ecosystem for .NET. Systemd covers only the one-box case (no sourced material found).

### Cited Findings
**Kubernetes**
- Kubernetes documents three uses of the Lease API (`coordination.k8s.io`): node heartbeats, leader election for control-plane components (only one instance active, others standby), and API-server identity. For custom workloads the docs say "You define a Lease so that the controller replicas can select or elect a leader, using the Kubernetes API for coordination." Custom Lease names should be tied to the product to avoid collisions. — [Kubernetes: Leases](https://kubernetes.io/docs/concepts/architecture/leases/)
- The official C# Kubernetes client ships `k8s.LeaderElection` with `LeaderElector` and `LeaseLock` (constructor takes client, namespace, name, identity) and `LeaderElectionRecord`. Only API reference pages were found, no walkthrough (search summary). — [C# client API: LeaseLock](https://kubernetes-client.github.io/csharp/api/k8s.LeaderElection.ResourceLock.LeaseLock.html); [LeaderElector](https://kubernetes-client.github.io/csharp/api/k8s.LeaderElection.LeaderElector.html)
- StatefulSet gives each pod a stable ordinal name (`web-0`, `web-1`), a stable DNS name through a headless Service, per-pod persistent volumes, `minReadySeconds`, and ordered rolling updates. Documented limits: no termination guarantees on StatefulSet deletion (scale to 0 first), PVCs are not deleted on scale-down, and rolling updates under the default `OrderedReady` policy "can reach a broken state that requires manual intervention". The fetch truncated the partition/maxUnavailable sections, which are therefore from general knowledge, not the page. — [Kubernetes: StatefulSet](https://kubernetes.io/docs/concepts/workloads/controllers/statefulset/)
- UDP exposure patterns for game servers (search summary of community and vendor write-ups): hostPort per game server (one operator chose hostPort over hostNetwork to keep per-server network namespaces and sidecars, at the cost of needing nodes with public IPs and firewall rules); NodePort limited to 30000-32767 with node-IP tracking; cloud LoadBalancer Services with UDP (AWS NLB via controller, GKE mixed-protocol LB); kube-vip on bare metal. — [Bare-metal kube-vip write-up](https://max-pfeiffer.github.io/hosting-game-servers-on-bare-metal-kubernetes-with-kube-vip.html); [AWS: route UDP into Kubernetes](https://aws.amazon.com/blogs/containers/how-to-route-udp-traffic-into-kubernetes); [GKE mixed-protocol LB](https://docs.cloud.google.com/kubernetes-engine/docs/how-to/mixed-protocol-lb); [Kubernetes forum thread](https://discuss.kubernetes.io/t/advise-for-exposing-kubernetes-pods-with-tcp-and-udp-traffic/28233)
- k3s bundles ServiceLB (formerly Klipper), which implements LoadBalancer Services as a DaemonSet whose pods use hostPort; a port conflict is possible, for example with the bundled Traefik on 80/443 (search summary of the k3s docs). Latest k3s release fetched: v1.37.3+k3s1, published 2026-12-02. — [k3s networking services](https://docs.k3s.io/networking/networking-services); [k3s releases API](https://api.github.com/repos/k3s-io/k3s/releases/latest)
- .NET operator SDK: KubeOps is Apache-2.0 (.NET Foundation project), latest seen 14.1.0 dated 2026-11-24 (search summary of NuGet; verify on GitHub releases). — [KubeOps on NuGet](https://www.nuget.org/packages/KubeOps.Operator); [.NET Foundation: KubeOps](https://dotnetfoundation.org/projects/project-detail/kubeops)

**Agones**
- Agones: Apache-2.0, 7,113 stars, last push 2026-12-15, not archived, description "Dedicated Game Server Hosting and Scaling for Multiplayer Games on Kubernetes". — [GitHub API](https://api.github.com/repos/agones-dev/agones)
- Eviction control: `eviction.safe` has `Always` (server handles TERM and finishes within ten minutes; autoscaler and node upgrades not blocked), `OnUpgrade` (finishes within an hour; node upgrades allowed, autoscaler cannot remove the node) and `Never` (default; blocks both). "Controlling Pod disruption for longer than one hour requires cluster configuration changes outside of Agones." On GKE a PodDisruptionBudget can block node-upgrade eviction only about an hour. — [Agones: Controlling Disruption](https://agones.dev/site/docs/advanced/controlling-disruption/)
- GameServer spec: port policies Dynamic (random free hostPort), Static, Passthrough, None; health check by `Health()` calls at a period (defaults 5 s initial delay and period, threshold 3); "The GameServer resource does not support updates." — [Agones: GameServer reference](https://agones.dev/site/docs/reference/gameserver/)
- Google's launch post says a dedicated game server typically runs "a few minutes or hours" rather than months or years; an AWS Compute blog (vendor-oriented) ran a persistent Minecraft-clone distributed simulation on Agones and argued AWS+Agones suits MMOs; AWS's migration post says GameLift is built on a 1:1 mapping of game session to process, so tightly coordinated partitioned MMOs are harder there, and notes Agones is pull-based with `Allocate()` (search summary). No Agones documentation on persistent-world servers was found. — [Google Cloud: introducing Agones](https://cloud.google.com/blog/products/containers-kubernetes/introducing-agones-open-source-multiplayer-dedicated-game-server-hosting-built-on-kubernetes); [AWS: migrating from Agones to GameLift](https://aws.amazon.com/blogs/gametech/migrating-from-kubernetes-and-agones-to-amazon-gamelift-servers/); [AWS Compute blog: MMO on EC2 Spot](https://aws.amazon.com/blogs/compute/how-to-run-massively-multiplayer-games-with-ec2-spot-using-aurora-serverless)
- Open Match (matchmaking): Apache-2.0, last push 2026-07-12, not archived, "Flexible, extensible, and scalable video game matchmaking." Matchmaking only; irrelevant to cell ownership. — [GitHub API](https://api.github.com/repos/googleforgames/open-match)

**HashiCorp Nomad and Consul**
- Nomad's LICENSE is BSL 1.1: "Licensed Work is Nomad version 1.7.0 or later, copyright 2024 IBM Corp."; the Additional Use Grant allows production use unless you offer it to third parties on a hosted or embedded basis competing with IBM's paid versions; internal use is not competitive; Change License MPL 2.0, four years after each version's publication. — [Nomad LICENSE](https://raw.githubusercontent.com/hashicorp/nomad/main/LICENSE)
- Consul's LICENSE is also BSL 1.1, "(c) 2024 IBM Corp.", Change License MPL 2.0 after four years. — [Consul LICENSE](https://raw.githubusercontent.com/hashicorp/consul/main/LICENSE). HashiCorp's BSL page (license text updated 2023-10-17) defines "competitive offering" the same way. — [HashiCorp BSL](https://www.hashicorp.com/en/bsl)
- GitHub lists both as license "Other" (NOASSERTION): Nomad 17,172 stars, last push 2026-12-16; Consul 30,155 stars, last push 2026-12-16. Both active. — [Nomad API](https://api.github.com/repos/hashicorp/nomad); [Consul API](https://api.github.com/repos/hashicorp/consul)
- Nomad `update` block: `max_parallel` (default 1), `canary`, `auto_revert`, `health_check` (checks / task_states / manual), `min_healthy_time` (10 s), `healthy_deadline` (5 m); canary equal to group count gives blue/green; canary cannot be combined with `per_alloc` volumes. — [Nomad: update](https://developer.hashicorp.com/nomad/docs/job-specification/update)
- Nomad networking: static ports are "not recommended" except for system or specialized jobs; dynamic ports come from about 20000-32000 and are passed to the app as `NOMAD_PORT_<label>`; host and bridge (CNI) modes exist. The port docs mention "TCP/UDP port allocation" but show no protocol field or UDP example on that page; UDP handling is therefore unconfirmed from this page. — [Nomad: network](https://developer.hashicorp.com/nomad/docs/job-specification/network)
- Consul sessions: TTL-based invalidation, `lock-delay` 0-60 s (default 15) preventing re-acquisition after invalidation, `release` or `delete` behaviour on invalidation, KV `acquire` check-and-set, and a (Key, LockIndex, Session) "sequencer" tuple that downstream systems can use to reject stale requests. Leader election is built client-side. Locks are advisory. — [Consul: sessions](https://developer.hashicorp.com/consul/docs/automate/session)

**Docker Swarm**
- Mirantis states Swarm support through at least 2030 within Mirantis Kubernetes Engine 3; a Dash0 FAQ (updated August 2026) says Docker moved Swarm to maintenance after the 2019 Mirantis acquisition; no deprecation notice found. Mostly secondary sources; no official 2026 Mirantis page confirmed (search summary). — [Mirantis: Swarm long-term support](https://www.mirantis.com/blog/mirantis-guarantees-long-term-support-for-swarm/); [Dash0 FAQ](https://dash0.com/faq/what-is-docker-swarm)

### Inferences
- The "exactly one owner per grid square" requirement maps to a Kubernetes Lease per grid square (or per cell-server identity) held by the cell process, with the cell manager creating pods; the Lease holder identity plus a fencing value stored in PostgreSQL gives safety (see section 2 on fencing). Nothing in Kubernetes itself assigns grid squares to cell servers or scales cells by game load; that remains game logic (a custom controller or a plain .NET service calling the Kubernetes API).
- StatefulSet ordinals suit one world server per planet (stable identity, `planet-0`), but they are a poor fit for dynamically created and removed cells, which are better as individually created Pods or Jobs owned by the cell manager.
- Agones adds Fleet/allocation and port management but its eviction and lifetime assumptions (10 min / 1 h) are session-oriented; for 24/7 cell servers a plain StatefulSet or Pod with a PodDisruptionBudget and `terminationGracePeriodSeconds` is simpler. Agones becomes attractive mainly if the team wants its Dynamic hostPort allocation and SDK health model. This is an inference; no source evaluates Agones for persistent MMO cells.
- Nomad is lighter to run than Kubernetes, but its BSL licence, smaller .NET ecosystem and unconfirmed UDP handling make it a marginal choice; k3s on one box is the better "one-box dev" story.

### Gaps
- No documentation found for systemd as a cluster substitute on one box (templated unit files, `Restart=`, socket activation); not researched.
- No official Agones statement on persistent/MMO use found; the AWS and Google items are vendor sources.
- Nomad UDP port protocol configuration not confirmed. Exact Kubernetes PodDisruptionBudget semantics for long-lived pods were not fetched.
- Kubernetes `ControllerManagerReleaseLeaderElectionLockOnExit` is Alpha since v1.36 (same Leases page); the Kubernetes version current in December 2026 was not confirmed.

## 2. Coordination primitives without a framework: NATS, etcd, PostgreSQL, Redis/Valkey, DistributedLock, Aspire

### Takeaway
NATS alone gives discovery (Services API), request-reply and, through JetStream KV with `CreateAsync` (create-if-absent), revision-checked `UpdateAsync` and TTL, a workable lease primitive, but with caveats: per-key TTL is set only at create and is lost on update, so a lease must be a bucket TTL or be recreated; no ready .NET lock library was found. etcd and Consul offer stronger purpose-built leases and fencing; PostgreSQL advisory locks (already in the stack) plus a fencing column is the lowest-new-moving-parts option. Kleppmann's critique makes Redis/Redlock unsuitable for ownership of grid squares. DistributedLock (MIT) wraps Postgres/Redis/ZooKeeper locks for .NET. Aspire (MIT, 17.0 in Nov 2026) is a dev/orchestration model, not a runtime cluster manager.

### Cited Findings
**NATS**
- NATS server latest release fetched: v2.15.4 published 2026-12-15 (adds post-quantum JWT signing, JetStream fixes). — [nats-server releases API](https://api.github.com/repos/nats-io/nats-server/releases/latest)
- NATS .NET: README announces "NATS .NET v3"; latest release v3.4.1 published 2026-11-19; Apache-2.0; packages for JetStream, KeyValueStore, ObjectStore and Services; targets netstandard2.0/2.1, net8.0, net10.0; OpenTelemetry support new in v3. Services (micro) and KV have separate NuGet packages versioned per utility. — [nats.net README](https://github.com/nats-io/nats.net); [releases API](https://api.github.com/repos/nats-io/nats.net/releases/latest)
- `INatsKVStore` API: `CreateAsync` (only if key absent) with an overload taking a `TimeSpan` TTL; `UpdateAsync`/`TryUpdateAsync` with an expected `ulong` revision ("only if last update revision matches"); `PutAsync` has no revision/TTL parameter; `WatchAsync` on all keys, one key or a key list. — [INatsKVStore API](https://nats-io.github.io/nats.net/api/NATS.Client.KeyValueStore.INatsKVStore.html)
- Per-key TTL: "set at create time, and only at create time"; a put or update appends a value with no TTL and the key "simply stops expiring"; requires nats-server 2.11+ and a bucket with limit markers enabled; expired keys leave a marker delivered to watchers as `PURGE`. Bucket-wide TTL maps to stream `MaxAge`. — [NATS docs: TTL and limits](https://docs.nats.io/learn/key-value/ttl-and-limits)
- Community leader-election libraries over KV (natty, natslock, in Go) use a bucket TTL: all instances `Create()` the leader key, only one succeeds, the leader keeps refreshing, and expiry lets another win (search summary). — [natty](https://github.com/streamdal/natty); [natslock](https://beta.pkg.go.dev/github.com/metal-toolbox/addonx/natslock)
- NATS docs describe KV as a stream `KV_<bucket>` with subjects `$KV.<bucket>.>`, with compare-and-swap, watches and history; the pages fetched say nothing about locks or leader election as a supported feature. — [NATS docs: key-value store](https://docs.nats.io/nats-concepts/jetstream/key-value-store)
- NATS Services is described as "the micro request-reply framework: endpoints, groups, discovery, observability, and scaling". The fetched overview did not detail $SRV discovery subjects or health. — [NATS docs: services](https://docs.nats.io/using-nats/developer/services)

**etcd**
- etcd latest release fetched: v3.7.5 published 2026-12-16. — [etcd releases API](https://api.github.com/repos/etcd-io/etcd/releases/latest)
- `dotnet-etcd` (shubhamranjan): MIT, 298 stars, last push 2026-12-07, not archived; "A C# .NET (dotnet) GRPC client for etcd v3 +". Small community project, single-maintainer risk. — [dotnet-etcd API](https://api.github.com/repos/shubhamranjan/dotnet-etcd)
- Pitaya requires etcd for service discovery in cluster mode (see section 6), showing etcd is the common discovery choice in Go game frameworks. — [Pitaya README](https://github.com/topfreegames/pitaya)

**PostgreSQL advisory locks**
- Session-level advisory locks are "held until explicitly released or the session ends" and are cleaned up by the server at session end; transaction-level locks release at transaction end; both live in a shared memory pool bounded by `max_locks_per_transaction` and `max_connections`. Pooler caveat (transaction-mode pgbouncer) is general knowledge flagged by the fetch tool, not on the page. — [PostgreSQL 17: explicit locking](https://www.postgresql.org/docs/17/explicit-locking.html)
- DistributedLock (madelson): MIT, 2,499 stars, last push 2026-12-06; backends include SQL Server, PostgreSQL (advisory locks), MySQL/MariaDB, Oracle, Redis, Azure blob, MongoDB, ZooKeeper, file system; a `HandleLostToken` signals when a lock's underlying connection dies; latest release in notes 2.8.4; Consul not listed. — [DistributedLock GitHub](https://github.com/madelson/DistributedLock); [API](https://api.github.com/repos/madelson/DistributedLock)

**Redis/Valkey Redlock and fencing**
- Kleppmann: Redlock is unsuitable when locks protect correctness (clock jumps, process pauses such as GC, delayed packets); it has no fencing tokens; for correctness he recommends a consensus system (ZooKeeper) or at minimum a transactional database, and "enforce use of fencing tokens on all resource accesses under the lock"; a single Redis with set-if-not-exists is acceptable only for efficiency-only locks. — [Kleppmann: How to do distributed locking](https://martin.kleppmann.com/2016/02/08/how-to-do-distributed-locking.html)

**Aspire**
- Aspire is "a code-first orchestration and observability layer for distributed applications", MIT, AppHost in C# or TypeScript, workloads in any language; the overview lists Aspire 17.0.0 released 2026-11-17, and the GitHub latest release is v17.0.2 published 2026-12-16. The learn.microsoft.com page now redirects to aspire.dev. The overview says the same model can be deployed to Kubernetes, cloud platforms or your own infrastructure. — [aspire.dev: what is Aspire](https://aspire.dev/get-started/what-is-aspire/); [releases API](https://api.github.com/repos/dotnet/aspire/releases/latest)
- Aspire endpoints support TCP or UDP in `WithEndpoint` (UDP example in the API reference); `AddDockerComposeEnvironment` generates Compose files. Whether a UDP endpoint survives publish to Kubernetes manifests was not found (search summary). — [WithEndpoint API](https://learn.microsoft.com/en-us/dotnet/api/aspire.hosting.resourcebuilderextensions.withendpoint); [Aspire Docker integration](https://aspire.dev/integrations/compute/docker)

### Inferences
- A minimal ownership scheme without a framework: grid-square ownership as a row in PostgreSQL (`square_id, owner_id, epoch`) incremented by a compare-and-set update, with the epoch passed as a fencing token to the persistence writer so a paused old owner's writes are rejected. This follows Kleppmann's fencing advice and needs no new infrastructure beyond what is already planned. NATS KV `CreateAsync`/`UpdateAsync` revisions could serve the same fencing role (the revision is a monotonic token), but TTL-based expiry on NATS is awkward for refreshed leases (update drops the TTL).
- Heartbeat-based expiry on NATS KV would need either a bucket-wide TTL (the whole bucket expires at that age unless values are rewritten, per community libraries) or create-with-TTL, delete, recreate cycles; this is more fragile than a Kubernetes Lease or a Consul session. NATS KV is stronger for watch-based membership views and discovery than for correctness-critical leases.
- Aspire fits the one-box development mode and generating Compose/Kubernetes deployment artifacts, but it is not a production placement or restart manager; whether it can publish UDP game ports to Kubernetes is unverified.

### Gaps
- Steeltoe and ZooKeeper were not researched (no sources fetched).
- No .NET NATS distributed-lock library found; no source on JetStream KV consistency under cluster partitions (Jepsen-style analysis) was fetched.
- NATS Services discovery subjects and failure detection semantics (heartbeat intervals) not retrieved.
- Valkey-specific changes to locking not researched.
- Whether etcd (v3.7.x) leases from `dotnet-etcd` expose keep-alive/lease APIs was not checked.

## 3. Dapr (actors, placement, pub/sub, state, workflows)

### Takeaway
Dapr is Apache-2.0 and CNCF Graduated, active (26,250 stars, pushed 2026-12-15), with a mature .NET SDK including Dapr.Actors and Dapr.Workflow. Its actors are turn-based virtual actors routed through sidecars and a placement service, which fit slow services (contracts, structures, social) but not a 10-20 Hz simulation loop. OpenMU's experimental distributed mode does use Dapr, verified in OpenMU's docs.

### Cited Findings
- Dapr repo: Apache-2.0, 26,250 stars, last push 2026-12-15, not archived. — [Dapr GitHub API](https://api.github.com/repos/dapr/dapr)
- CNCF: accepted at Incubating on 2021-11-09, Graduated on 2024-10-30. — [CNCF: Dapr](https://www.cncf.io/projects/dapr/)
- .NET SDK is Apache-2.0 and includes `Dapr.Actors`, `Dapr.Actors.AspNetCore`, `Dapr.Actors.Generators`, `Dapr.Actors.Analyzers`, a newer `Dapr.Actors.Next`, and `Dapr.Workflow` (durable workflows in plain C#). Latest release/date not shown on the page fetched. — [dapr/dotnet-sdk](https://github.com/dapr/dotnet-sdk)
- Actor model: virtual actors with turn-based single-thread-at-a-time access ("simple turn-based access model"); sidecars use cached placement-service partitioning to route calls; actors are migrated to healthy nodes; timers are non-persistent, reminders persist via the state store; a transactional state store with `actorStateStore: true` is required (only one for all actors); poor fit when instances "block callers with unpredictable I/O delays" or when state must be queried across many actors. — [Dapr: actors overview](https://docs.dapr.io/developing-applications/building-blocks/actors/actors-overview/)
- Dapr's own benchmark (Kubernetes, Java SDK, HTTP API): actor invocation about 500 qps, tp90 about 3 ms, tp99 about 6.2 ms with the sidecar limited to 0.5 vCPU, mTLS and 0.1 tracing sampling; placement service baseline about 0.001 vCPU and 20.9 MB. Service-invocation sidecars add about 1.2-1.4 ms at p90 and 2.1-2.5 ms at p99 in a Dapr PR. Vendor-published, not independently reproduced (search summary). — [Dapr: actors activation performance](https://docs.dapr.io/operations/performance-and-scalability/perf-actors-activation); [Dapr: service invocation performance](https://docs.dapr.io/operations/performance-and-scalability/perf-service-invocation)
- OpenMU (MIT, C#, 2026-12-15 push per earlier notes) documents a distributed deployment: `centralServer` (connect servers, login, guild, friend, chat; "exist just once per deployment"), `gameServer0..n` (one game server each, Dapr app id `game-server-{GS_ID}`), `adminPanel`, a Dapr sidecar per container, pub/sub for notifications (RabbitMQ queues per sidecar), direct calls for live administration, OpenTelemetry to an `otel-lgtm` container. Limitations stated: "experimental", needs more CPU/RAM/network than all-in-one, Compose runs on one machine and multi-machine setups are pointed to Kubernetes, adding a game server is manual (duplicate service and sidecar in the Compose file), restart relies on Docker restart policies; the overview suggests all-in-one is usually better. — [OpenMU distributed deployment doc](https://github.com/MUnique/OpenMU/blob/master/docs-website/docs/deployment/distributed.md); [OpenMU deploy/distributed README](https://raw.githubusercontent.com/MUnique/OpenMU/master/deploy/distributed/README.md)
- Note: the top-level OpenMU README fetch showed no Dapr mention (the fetch summarised it as lacking the term), while a search snippet claimed the README mentions it; the distributed deployment doc above is the verified primary source.

### Inferences
- Dapr's value for this team is the slow services (pub/sub, state store, actors for guild/contract/structure entities, workflows for market settlement), not cell simulation. Each cell server would still need its own ownership mechanism (placement is by actor type/ID, not by game-load grid assignment).
- A sidecar hop of roughly 1-3 ms is irrelevant for slow services but is a per-call cost the cell loop should not pay; cells would talk to gateways by LiteNetLib/UDP outside Dapr.
- OpenMU's single central server, manual game-server addition and "experimental" label suggest Dapr is not turn-key for MMO shard management even in a project that adopted it.

### Gaps
- Dapr 1.x current version number and its Kubernetes placement-service scaling limits were not retrieved.
- No game-specific Dapr benchmark or production MMO report (other than OpenMU, an experimental hobby/emulator project) found.
- Dapr actor Dapr.Actors.Next maturity not assessed.

## 4. Microsoft Service Fabric

### Takeaway
Service Fabric is still in support with an updated overview (page updated 2026-11-20) and an open-source MIT repo, but nothing indicates new momentum; its Linux support exists but with listed feature gaps, and the Reliable Services/Actors programming model is Windows-first. Adopting it new for a small game team is hard to justify from the evidence found.

### Cited Findings
- Microsoft's overview (updated 2026-11-20) describes Service Fabric as a platform for stateless and stateful microservices and containers on Windows Server and Linux, on-premises or any cloud. — [Learn: Service Fabric overview](https://learn.microsoft.com/en-us/azure/service-fabric/service-fabric-overview)
- Linux differences: Envoy reverse proxy in preview on Linux, no standalone installer, Fault Analysis Service, DNS service for non-container services, and many PowerShell cmdlets (chaos/failover/partition tests, repair tasks, cluster management) not applicable to Linux clusters. — [Learn: Linux vs Windows differences](https://learn.microsoft.com/en-us/azure/service-fabric/service-fabric-linux-windows-differences)
- Repo `microsoft/service-fabric`: MIT, 3,068 stars, last push 2026-11-04, not archived. — [GitHub API](https://api.github.com/repos/microsoft/service-fabric)
- Lifecycle page lists Azure Service Fabric under the Modern Lifecycle Policy as "In Support" with no retirement date; separate notices end support for Windows Server 2019 images and for Windows Server 2022 clusters on 2027-03-31 (search summary). — [Microsoft lifecycle: Azure Service Fabric](https://learn.microsoft.com/en-us/lifecycle/products/azure-service-fabric); [Ending support in 2027](https://learn.microsoft.com/en-us/lifecycle/end-of-support/end-of-support-2027)

### Inferences
- Service Fabric is not retired but heavy: cluster creation and operations are a platform in themselves and its strongest model (Reliable Services/Actors) is the same actor-framework category the team wants to avoid. It adds placement, rolling upgrades and failover, but at a larger operational and skill cost than k3s plus a small cell manager. This is judgement, not sourced.

### Gaps
- Whether .NET Reliable Services/Actors fully work on Linux in 2026 was not confirmed from the pages fetched (the differences page does not list them as unsupported, but also does not state they are supported).
- No evidence of any shipped MMO on Service Fabric was searched for or found.
- No source on community size or Microsoft investment trend in 2026.

## 5. RPC layer between services: gRPC, MagicOnion, NATS request-reply

### Takeaway
MagicOnion (Cysharp, MIT, 7.12.0 on 2026-11-24) is a C#-interface gRPC framework with streaming hubs and a Unity client; NATS request-reply plus Services is already in the architecture and avoids a second RPC stack. No source confirms MagicOnion in a shipped MMO.

### Cited Findings
- MagicOnion: MIT, 4,465 stars, last push 2026-12-09; "Unified Realtime/API framework for .NET platform and Unity"; built on gRPC over HTTP/2, C# interfaces as schema instead of .proto, StreamingHub for server broadcast, server requires .NET 8+, Unity 2022.3+ client; no UDP transport mentioned; README does not name games using it. Latest release 7.12.0, 2026-11-24. — [MagicOnion README](https://github.com/Cysharp/MagicOnion); [API](https://api.github.com/repos/Cysharp/MagicOnion); [releases API](https://api.github.com/repos/Cysharp/MagicOnion/releases/latest)
- NATS .NET provides request-reply and a Services API (endpoints, groups, discovery) in the same client already needed for the event bus (see section 2).
- Pitaya uses NATS as default transport for server-to-server RPC with gRPC as an alternative (see section 6). — [Pitaya README](https://github.com/topfreegames/pitaya)

### Inferences
- With NATS already chosen, adding gRPC/MagicOnion buys typed contracts and streaming but also a second discovery/load-balancing problem (gRPC needs an address resolver). For the few cell-to-world and cell-to-cell calls, NATS request-reply keeps discovery in one place. MagicOnion is plausible for typed service-to-service calls if the team wants interface-based contracts. Judgement, not sourced.

### Gaps
- Latency/throughput comparison of NATS request-reply vs gRPC in .NET not researched.
- Studio usage of MagicOnion (e.g. Cygames/Cysharp-affiliated titles) not verified.
- Godot client compatibility with MagicOnion's Unity-oriented client not checked (irrelevant to server-to-server use).

## 6. Game-specific cluster frameworks and hosted services

### Takeaway
No actively maintained, permissively licensed, .NET-native game cluster framework with membership, placement, leases and rolling upgrades was found. The closest are Pitaya (Go, MIT; cluster via etcd/NATS), GoWorld (Go, Apache-2.0, stale since 2025-11), channeld (Go, Apache-2.0, small), and the C# ET/Fantasy/GeekServer family (actor/fiber models; ET licence restrictive). Nakama clustering is enterprise-only. Hosted fleets (GameLift, PlayFab, Edgegap) are session-oriented, with Edgegap documenting persistent deployments; Hathora exited game hosting in 2026.

### Cited Findings
**Go and other-language frameworks**
- Pitaya (topfreegames, maintained by Wildlife Studios): MIT, 2,861 stars, last push 2026-12-04; Go 1.25.4+; etcd required for service discovery in cluster mode; NATS default RPC transport (gRPC alternative); frontend servers hold player connections over TCP/WebSocket, backend servers are reachable only via RPC; "libpitaya-cluster" lets C#/C++ servers join a Pitaya cluster; v3 branch "currently in beta". The README does not name production users. — [Pitaya GitHub](https://github.com/topfreegames/pitaya); [API](https://api.github.com/repos/topfreegames/pitaya)
- GoWorld (xiaonanln): Apache-2.0, 2,721 stars, last push 2025-11-14; "one dispatcher, one or more games and one or more gates"; games hold entities and logic; game processes hot-swappable via SIGHUP and `-restore` (not on Windows); entity migration between spaces listed as a feature under development in the Unity demo. — [GoWorld GitHub](https://github.com/xiaonanln/goworld); [API](https://api.github.com/repos/xiaonanln/goworld)
- channeld: Apache-2.0, 454 commits, 66 stars; gateway with channel-based interest management for Unity/Unreal integrations; "Backend servers load-balancing with auto-scaling" marked work in progress; target 10K connections and 100K messages per second per node (target, not measured). The repo URL used was metaworking/channeld. — [channeld GitHub](https://github.com/metaworking/channeld)
- KBEngine: C++ engine with Python game logic, "multi-process distributed dynamic load balancing solution", 6,641 commits, 5.7k stars; the page did not state the license nor last commit date (earlier note: stale since 2022-12). — [KBEngine GitHub](https://github.com/kbengine/kbengine)
- Nakama: Apache-2.0, 13,887 stars, last push 2026-12-15. Cluster configuration options are marked as "available only in the Nakama Enterprise version"; Heroic Labs forum reply says open source has no clustering; Enterprise is proprietary and bundled with Heroic Cloud (search summary). — [Nakama API](https://api.github.com/repos/heroiclabs/nakama); [Nakama configuration docs](https://heroiclabs.com/docs/nakama/getting-started/configuration/); [Heroic: Nakama Enterprise](https://heroiclabs.com/enterprise/)
- Rivet (rivet-dev/rivet): Apache-2.0, 7,082 stars, last push 2026-12-15; the repo now describes itself as "The orchestrator for agentic workloads", built around "Rivet Actors" (long-lived processes with in-memory state, SQLite, WebSockets, scheduling); self-hostable with only an S3-compatible bucket required; the README fetched does not mention game server hosting. It can run a Docker image or any process connecting over WebSocket. Not a fit for UDP game cells as described. — [Rivet GitHub](https://github.com/rivet-dev/rivet)
- Photon Server (self-hosted, proprietary): a hosting page lists a monitored single-node licence at $500/month for 500 CCU and a CCU-based plan at $1,500/month for 5,000 CCU; terms differ by locale page and a 2021 forum post cites per-server seats, so pricing is unconfirmed for 2026 (search summary). — [Photon hosting page](https://www.photonengine.com/industries/hosting); [Photon forum: licensing and horizontal scaling](https://forum.photonengine.com/discussion/14337/licensing-horizontal-scaling)

**C# frameworks**
- Fantasy (qq362946): C# server framework inspired by ET, supports TCP/KCP/WebSocket/HTTP, server-to-server messaging and cross-server events, clients include Unity and Godot; NuGet `Fantasy-Net` 2025.2.1422; licence MIT per most sources but one metadata record says "other" (search summary; verify LICENSE). — [Fantasy on NuGet](https://www.nuget.org/packages/Fantasy-Net); [ecosyste.ms record](https://awesome.ecosyste.ms/projects/github.com%2Fqq362946%2Ffantasy)
- ET Framework, GeekServer, NoahGameFrame, KBEngine licence and status are in the earlier note (ET: README "learning use only", commercial purchase; GeekServer MIT but last push 2024-12). — `backend_case_studies_and_patterns.md` section 1 (local).

**Hosted services (long-lived process support)**
- Edgegap: always-on persistent deployments on Private Fleets (`max_duration: -1`), VMs or bare metal; "Deployments don't track player connections" so capacity management is the developer's job; in-memory state is lost when a deployment stops; names MMOs as a use case; no numeric limits or prices given. — [Edgegap: persistence](https://docs.edgegap.com/learn/orchestration/persistence)
- AccelByte: describes persistent sessions tied to a world ID, with periodic cloud saves and re-claim of a new server on crash/update; AMS watchdog can kill a stuck server so timeouts must be reset. Vendor blog, no rolling-update details. — [AccelByte: long-running game servers](https://accelbyte.io/blog/hosting-long-running-game-servers-challenges-and-solutions)
- Amazon GameLift Servers: AWS's migration post says it is designed around a 1:1 session-to-process mapping (see section 1). The AWS persistent-world post could not be read (navigation only). — [AWS: GameLift persistent worlds](https://aws.amazon.com/blogs/gametech/host-persistent-world-games-on-amazon-gamelift-servers)
- PlayFab Multiplayer Servers: containerized servers on Azure, standby counts adjustable, consumption billing; docs oriented to session-based matches (search summary). — [PlayFab multiplayer servers](https://devdocs.xbox.com/services/playfab/multiplayer/servers)
- Hathora: acquired by Fireworks AI, exited game infrastructure, gaming customers handed to Nitrado's GameFabric, support through 2026-05-05 (GamesBeat 2026-03-04; search summary). — [GamesBeat](https://gamesbeat.com/hathora-acquired-will-exit-game-infrastructure-biz-and-hand-over-customers-to-nitrado/)
- Pragma: conflicting claims on self-hosting (own case study says self-host possible; competitor blog says now source-access plus managed platform); vendor pages only. — [Pragma case study](https://pragma-website.vercel.app/case-studies/PCF); [Crux comparison (competitor)](https://crux.supercraft.host/blog/pragma-vs-crux-comparison/)

### Inferences
- A "cluster framework" that supplies placement, ownership leases and load-driven cell start/stop for a C# simulation does not exist in a maintained, permissive form. The Go frameworks (Pitaya, GoWorld) would mean a second language; their ideas (dispatcher routing, etcd registration, frontend/backend split) are borrowable patterns.
- Pitaya's .NET participation is via a C#/C++ library in a Go project; its cluster model is the closest documented analogue to "gateways + backend services over NATS".
- Hosted services solve fleet hosting and ports but would still leave cell ownership and load-based assignment to the team; Hathora's exit in 2026 is an example of vendor risk.

### Gaps
- Not researched or not retrieved: SmartFoxServer, Metagravity, Coherence, SpatialOS successors, "MultiServer Replication" plugin, Ethereal Engine, Lance, Mirror/FishNet (not cluster), Skynet (C/Lua), NoahGameFrame update.
- KBEngine licence text and activity date unconfirmed; ET8-10 licence unchanged from earlier note; GeekServer cluster features not re-checked.
- Photon 2026 pricing unverified; GameLift pricing and persistent-world limits not retrieved (AWS page unreadable); Pragma status unverified.

## 7. How shipped persistent MMOs run their clusters

### Takeaway
Public detail is thin and mostly old or vendor-written. The reliable sources show: Albion runs fixed ~1 km² clusters on game servers with C# servers, Photon networking and database-mediated handoff; Pax Dei runs one always-on process per zone on hybrid Kubernetes (vendor story); Dune: Awakening's public material describes worlds of 20+ servers but nothing on orchestration. No source on zero-downtime or rolling restarts for any of these was found.

### Cited Findings
- Albion Online (David Salz, Quo Vadis 2016): world split into unique clusters of about 1 km² (about 600, next world twice that); each cluster's logic is single-threaded with worker threads for I/O; a separate World Server handles guilds, parties and dynamic instance creation; player travel between clusters is handed off through the database, even on the same server; servers are C# without Unity; Photon with UDP for gameplay and TCP for chat/inter-server; Cassandra for the world and PostgreSQL for accounts and market; bare-metal hosting (8x 10-core Xeon, 32 GB) estimated at about 15k CCU; hosting across two datacenters caused inter-server disconnects and was abandoned. The deck does not describe deploy/update procedure. — [Salz slides on SlideShare (via fetch summary)](https://www.slideshare.net/davidsalz54/albion-online-software-architecture-of-an-mmo-talk-at-quo-vadis-2016-berlin) (a 2016 talk, a decade old)
- Pax Dei (Mainframe Industries): each zone maps to its own Unreal Engine process, kept running regardless of player activity; moved from public cloud to a hybrid Kubernetes architecture with dedicated bare metal, a claimed ~65% cost reduction, Talos Linux on i3D.net clusters. Vendor-published case study (i3D.net), figures are the vendor's. — [i3D.net: Mainframe case study](https://www.i3d.net/customer-stories/how-mainframe-reduced-game-server-costs/) (search summary; direct fetch of the SlideShare page and this page was not completed)
- Dune: Awakening: a World has at least 20 servers; private-server Worlds hold several hundred concurrent players; a community AMP guide uses mock-Kubernetes `ServerSetScale` resources and a `dune.world_partition` table. No Funcom statement on orchestration, rolling restarts or deploy process found. — [Awakening wiki: server architecture](https://awakening.wiki/PreLaunch:Server_Architecture); [CubeCoders guide (community)](https://discourse.cubecoders.com/t/dune-awakening-server-guide/40200/68)
- Foxhole/Anvil Empires "R2" engine: Siege Camp describes an experimental server technology supporting up to a thousand players in a dense environment; no architecture detail (databases, sharding, orchestration) found. — [Siege Camp R2 page](https://www.foxholegame.com/r2engine)
- Zero-downtime in general: Unity's Game Server Hosting documents A/B build "zero downtime releases" for session fleets; Edgegap notes the world "never shuts down" from the player's view even though servers restart (search summary; hosting vendor material, not a studio's). — [Unity: zero downtime releases](https://docs.unity.com/game-server-hosting/en/manual/concepts/zero-downtime-releases); [Edgegap: MMO architecture with a fleet manager](https://edgegap.com/blog/how-mmo-games-architecture-scales-with-a-smart-fleet-manager)

### Inferences
- The two documented patterns (Albion, Pax Dei) both pin one process to one world region and keep it always on; neither describes a generic cluster framework. Handoff through the database (Albion) is a simple, durable way to move players between owners and fits a "persistence writer + leases" design.
- A world "that never ends" appears to be achieved by restarting individual region processes with persisted state rather than a cluster-wide hot upgrade; this is inferred, since no source documents the procedure.

### Gaps
- Nothing sourced on EVE Online, Project Gorgon, Eco, Wurm Unlimited, or BitCraft's (SpacetimeDB) operational practice beyond the earlier notes.
- No documented rolling-restart or zero-downtime procedure for any shipped persistent MMO.
- Dune: Awakening and Pax Dei engineering talks (GDC/YouTube) were not found.
- The Albion talk is from 2016; current practice is unknown.

## 8. A minimal "cell manager" pattern versus an actor framework's sharding

### Takeaway
No complete open-source reference for "a small cell manager using an orchestrator plus leases" was found. The pieces are all documented (Kubernetes Lease and C# `LeaderElector`, KubeOps for controllers, Consul sessions with sequencers, PostgreSQL advisory locks with DistributedLock, Agones fleets), so the smallest credible design is a few hundred lines of custom controller logic rather than an adopted framework. The honest comparison is cost of writing and operating that glue versus an actor framework's placement/reminders, which the other researchers cover.

### Cited Findings
- Building blocks available off the shelf: Kubernetes Leases (documented use for custom workloads) and the C# client's `LeaderElector`/`LeaseLock`; KubeOps for .NET operators (Apache-2.0); Agones allocation if session-style fleets are wanted; Consul sessions with a (Key, LockIndex, Session) sequencer for fencing; Postgres advisory locks via DistributedLock (MIT) with `HandleLostToken`. — [Kubernetes: Leases](https://kubernetes.io/docs/concepts/architecture/leases/); [C# LeaderElector](https://kubernetes-client.github.io/csharp/api/k8s.LeaderElection.LeaderElector.html); [KubeOps](https://dotnetfoundation.org/projects/project-detail/kubeops); [Consul sessions](https://developer.hashicorp.com/consul/docs/automate/session); [DistributedLock](https://github.com/madelson/DistributedLock)
- OpenMU's experience: even with Dapr, adding a game server is manual (duplicate service and sidecar), world services are singletons, and restarts rely on Docker restart policy. — [OpenMU distributed doc](https://github.com/MUnique/OpenMU/blob/master/docs-website/docs/deployment/distributed.md)
- Albion: a separate World Server coordinates global features and dynamic instance creation while clusters are bound to game servers. — [Salz slides](https://www.slideshare.net/davidsalz54/albion-online-software-architecture-of-an-mmo-talk-at-quo-vadis-2016-berlin)
- Kleppmann: ownership that guards correctness needs fencing tokens at the resource. — [Kleppmann](https://martin.kleppmann.com/2016/02/08/how-to-do-distributed-locking.html)

### Inferences
(Design sketch derived from the cited pieces; no source documents this exact design.)
- Smallest credible design: the world server for a planet holds the grid-square table in PostgreSQL (`square, owner_pod, epoch`); the cell manager (a .NET BackgroundService inside the world server, or a KubeOps operator) watches load metrics from NATS, creates or deletes cell Pods through the Kubernetes API, and assigns squares by incrementing `epoch` in a transaction; each cell holds a Kubernetes Lease named for its identity, and every write to the persistence writer carries `(square, epoch)` so stale owners are rejected. Gateways reach cells via NATS Services discovery, and clients connect to gateways on UDP exposed by hostPort or a UDP LoadBalancer.
- What remains to be written whichever orchestrator is chosen: load-based placement policy, handoff of entities between cells (Albion did this via the database), graceful drain on rolling upgrade (stop accepting, flush to persistence, release lease), version skew handling, and one-box dev wiring (k3s or Aspire/Compose with a stub orchestrator interface).
- Operational burden ranking from the evidence (judgement): systemd or Compose on one box (lowest, no failover) < k3s/Kubernetes + custom manager (moderate, large ecosystem, UDP exposure is the sharp edge) < Nomad+Consul (moderate, BSL) < Service Fabric or Agones plus custom code (high or mismatched).
- An actor framework's sharding would replace the grid-square table and lease logic with placement by key, but the 10-20 Hz cell loops and 150-300-player cells would still be long-lived hosted processes that need hosting and upgrade orchestration, so the orchestrator is needed in both designs.

### Gaps
- No open-source repository found implementing a Kubernetes-Lease-based grid-ownership manager for game cells; searches returned generic leader-election libraries only.
- No sourced measurement of Kubernetes Lease renewal latency/failover time versus Consul or etcd leases for a 10-20 Hz game (failover time bounds not retrieved).
- Rolling-upgrade procedures for a never-ending world (drain protocol, protocol versioning) were not found in any studio source.
- Cost comparison between k3s/Kubernetes ops burden and an actor framework for a small team is not supported by any source.
