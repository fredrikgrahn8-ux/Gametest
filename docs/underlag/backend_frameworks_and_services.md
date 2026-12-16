# Backend frameworks and services for a .NET MMO server (excluding client transport and spatial partitioning), as of December 2026

Research limits: about 14 tool calls, mostly search snippets plus a few page fetches. Items under "Gaps" are things I know from background knowledge or could not confirm; they are NOT sourced and should be verified before use.

## 1. Virtual actors: Orleans, Akka.NET, Proto.Actor, Dapr

### Takeaway
Orleans is the mature, Microsoft-maintained .NET virtual-actor framework (Halo 4 services lineage) and is the best-documented fit for per-entity state such as guilds, contracts and structures. Akka.NET and Proto.Actor are Apache-2.0 alternatives. Orleans is a service-side tool, not a real-time simulation loop.

### Cited Findings
- Orleans is used by Microsoft products including Azure, Xbox, Skype, Halo, PlayFab and Gears of War services. — [Microsoft Learn Orleans overview](https://learn.microsoft.com/dotnet/orleans/overview)
- Halo 4 services were built on Orleans; game sessions were treated as actors. — [Wikipedia: Orleans](https://en.wikipedia.org/wiki/Orleans_(software_framework)); [DEV Community intro, secondary](https://dev.to/willvelida/introduction-to-microsoft-orleans-796)
- Version: NuGet listings show Orleans 10.x through 10.4.2. Wikipedia shows 10.3.1 (2026-08-28), which conflicts, so check GitHub releases. 10.3.0 made persistent state concurrency-safe and cancellation-aware, and changed the default JSON storage serializer type allow-list. — [Orleans 10.3.0 release notes](https://newreleases.io/project/github/dotnet/orleans/release/v10.3.0); [NuGet Persistence.AdoNet](https://www.nuget.org/packages/Microsoft.Orleans.Persistence.AdoNet/)
- Grain state persists through named state objects, loaded on activation. The developer decides when to write by calling `WriteStateAsync`. Storage providers include AdoNet (so PostgreSQL) and Azure. — [Grain persistence docs](https://learn.microsoft.com/dotnet/orleans/grains/grain-persistence)
- By default there is at most one activation of a grain in the cluster. The documented answer for hot items is stateless worker grains. — [Orleans best practices](https://learn.microsoft.com/dotnet/orleans/resources/best-practices); [stateless worker grains](https://learn.microsoft.com/en-ca/%20dotnet/orleans/grains/stateless-worker-grains)
- The MSR paper's rationale is that the three-tier design is limited by storage latency and throughput, and that Orleans was validated on Azure back ends of popular games. — [MSR Orleans paper](https://www.microsoft.com/en-us/research/?p=166414)
- EA/BioWare's Project Orbit (Java) was a virtual-actor framework heavily inspired by Orleans. — [MSR Orleans project page](https://www.microsoft.com/en-us/research/project/orleans/)
- Akka.NET is Apache-2.0, maintained by Petabridge, a .NET Foundation project. Lightbend's switch of JVM Akka to BSL (change date 2029-07-02) does not affect it. — [Petabridge](https://petabridge.com/blog/lightbend-akka-license-change/); [.NET Foundation](https://dotnetfoundation.org/projects/akkadotnet); [Akka licenses page](https://doc.akka.io/docs/akka/current/project/licenses.html)
- Proto.Actor (Asynkron AB) lists Apache-2.0 on an aggregator. Verify in the repo. — [ecosyste.ms](https://awesome.ecosyste.ms/projects/github.com%2Fasynkron%2Fprotoactor-dotnet)
- Rivet (rivet-gg/rivet, Apache-2.0) is now described as a stateful actor/backend engine, not only game-server hosting. The focus appears to have shifted. — [rivet-gg/rivet](https://github.com/rivet-gg/rivet); [DEV Community, secondary](https://dev.to/0012303/rivet-has-a-free-api-the-open-source-platform-for-deploying-multiplayer-game-servers-and-real-time-205j)

### Inferences
- Per-entity slow-changing state (guild, contract, market listing, structure) maps well to grains. Structures "computed lazily from timestamps" is a natural fit: a grain activates, computes from the stored timestamp, and deactivates.
- A grain's turn-based single-threaded model suits correctness (single writer per entity) but is not meant for 20-60 Hz simulation. Keep cell simulation outside Orleans and use Orleans for the services behind it.
- Orleans can persist to PostgreSQL via AdoNet, so no new datastore is needed on one machine. Orleans needs a membership table, which can also be PostgreSQL.

### Gaps
- No first-hand MMO experience reports for Orleans limits (grain count, activation cost, hot-grain throughput) were found. The search returned only official docs.
- Akka.NET and Proto.Actor latest versions and dates were not retrieved.
- Dapr actors (license Apache-2.0, CNCF) were not researched. Not verified.
- Whether any current shipped MMO uses Orleans was not verified beyond Halo 4 and Microsoft services.

## 2. Game backend platforms

### Takeaway
SpacetimeDB is the only candidate that targets MMOs directly and has C# modules plus an official Godot C# client SDK, but it is BSL-licensed (one production instance, no database-as-a-service) and hosts game logic inside its own WASM runtime. Nakama is Apache-2.0 and has a Godot client, but its custom server logic is Go, Lua or TS/JS, not C#.

### Cited Findings
- SpacetimeDB: BSL 1.1. Additional Use Grant allows use "with no more than one SpacetimeDB instance in production" and no Database Service, meaning third parties other than employees and contractors accessing the Licensed Work's functionality. Change Date 2031-12-11 (or the fourth anniversary of the first public distribution of a version, if earlier), changing to AGPL v3.0 with a linking exception. — [LICENSE.txt](https://raw.githubusercontent.com/clockworklabs/SpacetimeDB/master/LICENSE.txt); [repo README](https://github.com/clockworklabs/SpacetimeDB)
- SpacetimeDB module languages: Rust, C#, TypeScript, C++. — [repo README](https://github.com/clockworklabs/SpacetimeDB)
- SpacetimeDB.Runtime 2.18.0, dated 2026-12-10. SpacetimeDB.ClientSDK 2.17.0 on NuGet. — [NuGet Runtime](https://www.nuget.org/packages/spacetimedb.runtime); [NuGet ClientSDK](https://www.nuget.org/packages/SpacetimeDB.ClientSDK/)
- Official Godot SDK: `SpacetimeDB.ClientSDK.Godot` 2.18.0, last updated 2026-12-10, owner ClockworkLabs, net8.0, depends on GodotSharp >= 4.6.2. Package page states no license. — [NuGet Godot SDK](https://www.nuget.org/packages/SpacetimeDB.ClientSDK.Godot/)
- Godot SDK shares code with the C# client SDK. A separate unofficial GDScript client exists (supports 2.2-2.6, may lag). — [search result summary: NuGet 2.7.1](https://www.nuget.org/packages/SpacetimeDB.ClientSDK.Godot/2.7.1); [Godot store listing](https://store.godotengine.org/asset/plaught-armor/spacetimedb-sdk/)
- BitCraft runs on SpacetimeDB: all data in tables, all logic in reducers; clients connect to the database directly. SpacetimeDB 1.0 was announced 2025-03-04. — [Clockwork Labs press release](https://clockwork-labs.medium.com/press-release-march-4-2025-cbfdae7aa65c); [BitCraft: SpacetimeDB](https://bitcraftonline.com/news/spacetimedb-and-bitcraft)
- BitCraft server module open-sourced Phase 1, January 2026 (global and region modules; client not released). Allowed: study, local modification, using as reference, making a similar game with your own IP. Disallowed: BitCraft assets and IP, running playable or competing servers. Phase 2 (about six months later) covers sidecar services: Relay server (module-to-module communication), Mob Manager (AI), Map server. A third-party index says Apache-2.0, which conflicts with the official restrictions; check the repo. — [BitCraft open-sourcing update](https://bitcraftonline.com/news/bitcraft-open-sourcing-update); [docs index](https://docsearch.algolia.com/mcp/docs/repo/clockworklabs/bitcraftpublic)
- Nakama server: Apache-2.0. Custom logic in Lua, TypeScript/JavaScript or native Go. Database: CockroachDB or other Postgres-wire-compatible. — [heroiclabs/nakama](https://github.com/heroiclabs/nakama)
- Nakama Godot client: GDScript, Godot 4 version current, Apache-2.0 on the asset library. An AccelByte comparison page (secondary) claims an "Official Godot SDK" from March 2026. Nakama Enterprise is a separate commercial product. — [nakama-godot](https://github.com/heroiclabs/nakama-godot); [Asset 1642](https://godotengine.org/asset-library/asset/1642); [AccelByte vs Heroic Labs](https://accelbyte.io/compare/accelbyte-vs-heroic-labs); [Godot article](https://godotengine.org/article/heroic-labs-supports-godot-development/)
- Rivet: Apache-2.0, open source, self-hostable, has a Godot asset. — [rivet-gg/rivet](https://github.com/rivet-gg/rivet); [Godot asset 1881](https://godotengine.org/asset-library/asset/1881)
- Agones: latest release found 1.60.0 (2026-08-11), supports Kubernetes 1.34-1.36; prior 1.59.0 (2026-06-30). — [Agones 1.60.0 blog](https://0-9-0.agones.dev/site/blog/2026/08/11/1.60.0-kubernetes-1.36-version-support-stable-portpolicynone-go-1.26.5-upgrade-enhanced-crd-patching-and-improved-minikube-development-workflow./)

### Inferences
- The BSL grant's "one SpacetimeDB instance in production" is a hard constraint on horizontal scale-out of the database itself. BitCraft's own multi-region design suggests multiple instances, which Clockwork Labs presumably operates under a different arrangement. Whether a small team could run several instances (global plus per-region) under the free grant is unclear and should be settled with Clockwork Labs or a lawyer.
- SpacetimeDB reducers run as WASM inside the database with no external calls. This suits a delta store and a simple economy, not an NPC strategy AI or the cell simulation, so you would need sidecars (as BitCraft's Mob Manager does).
- Nakama is a session and social platform (accounts, friends, groups, chat, leaderboards, storage, matches). Its authoritative logic is not C#, so it would split your all-.NET stack. It is plausible only as an accounts/social/chat service, not as the world host.
- Note that the SpacetimeDB 2.x Godot SDK is in the stated 2026 timeline and the Godot SDK package tracks the runtime version, which indicates active maintenance.

### Gaps
- Not researched in this session: Colyseus, PlayFab, Unity Gaming Services, AWS GameLift, Pragma, AccelByte (pricing, self-host), OpenMatch, Hathora (reportedly wound down; unverified), Lance, Photon. A search for Pragma and AccelByte returned nothing.
- SpacetimeDB multi-node/replication status and real production player counts for BitCraft were not found. All production claims are Clockwork Labs' own.
- Nakama latest release number and date not retrieved.

## 3. Messaging between services

### Takeaway
NATS (with JetStream) remains Apache-2.0 under CNCF after the 2025 settlement, and is a single static binary, which makes it the lightest fit. Valkey (BSD-3) is the safe Redis-compatible cache.

### Cited Findings
- NATS: Synadia and CNCF settled in May 2025. The NATS.io domain and GitHub repos stay with CNCF under Apache-2.0. If Synadia forks for a proprietary product, it does so under a new name. — [CNCF announcement](https://www.cncf.io/blog/2025/05/01/cncf-and-synadia-align-on-securing-the-future-of-the-nats-io-project/); [The New Stack](https://thenewstack.io/cncf-and-synadia-reach-an-agreement-on-nats/)
- Redis 8 (May 2025) added AGPLv3 alongside RSALv2 and SSPLv1. Valkey is BSD-3-Clause. AWS ElastiCache and GCP Memorystore reportedly default to Valkey. Valkey's current line is reported as 9.1.x in one source and 8.1.7 in another; check. — [Redis blog](https://redis.io/blog/what-is-valkey/); [The Register](https://www.theregister.com/2025/08/14/redis_redux/); [Encore comparison](https://encore.dev/articles/valkey-vs-redis); [Better Stack](https://betterstack.com/community/comparisons/redis-vs-valkey/)
- Orleans itself needs no broker (it does its own silo-to-silo messaging). — inference from [Orleans overview](https://learn.microsoft.com/dotnet/orleans/overview)

### Inferences
- For a small team one NATS server plus JetStream covers request/reply, pub/sub and durable streams (economy events, mail) with no extra moving parts. NATS has an official .NET client (NATS.Net). Not verified this session.
- If you adopt Orleans, you may need no separate broker for service-to-service calls at all.

### Gaps
- Not researched: RabbitMQ, Kafka/Redpanda, gRPC/MagicOnion, ZeroMQ/NetMQ, and what shipped MMOs use. NATS.Net client version and JetStream details not fetched. nats-server current version not found.

## 4. Persistence and economy ledger

### Takeaway
PostgreSQL is the default single store (Marten for documents and events; Orleans AdoNet for grain state). TigerBeetle is the purpose-built ledger with an official Apache-2.0 .NET client, but production support is Linux-only and it is another process. pgledger and Formance are Postgres-based alternatives.

### Cited Findings
- Marten: .NET document DB and event store on PostgreSQL, version 8.29.3, requires PostgreSQL 13+. MIT per a directory listing; verify. — [NuGet Marten](https://feed.nuget.org/packages/Marten); [JasperFx/marten](https://github.com/JasperFx/marten)
- KurrentDB (formerly EventStoreDB): 25.0 moved from Event Store License v2 to Kurrent License v1 (KLv1). Some connectors needed a license key; from 26.2 they are in the Free edition. — [KurrentDB licensing post](https://kurrentdb.kurrent.io/blog/licensing-in-kurrentdb-v26-2-and-beyond-what-s-free-and-what-s-licensed); [KurrentDB 25.0](https://next.kurrent.io/releases/kurrentdb/25-0/)
- TigerBeetle .NET client: NuGet `tigerbeetle` (listings show 0.16.x to 0.17.9; check current). Requires .NET 8+, no dependencies. License reported Apache-2.0 by an aggregator. Only Linux >= 5.6 supported in production; macOS/Windows for development. — [TigerBeetle .NET docs](https://docs.tigerbeetle.com/coding/clients/dotnet/); [NuGet](https://www.nuget.org/packages/tigerbeetle/); [DepScope](https://depscope.dev/pkg/nuget/tigerbeetle)
- pgledger (pgr0ss): double-entry ledger in PostgreSQL, MIT per aggregator. Formance Ledger: MIT core, Numscript DSL, enterprise add-ons. — [pgledger](https://github.com/pgr0ss/pgledger); [SrcLog](https://srclog.com/pgledger); [Formance ledger README](https://raw.githubusercontent.com/formancehq/ledger/main/README.md)

### Inferences
- "Every credit has a source and sink" is a plain double-entry invariant; it can be enforced in a Postgres transaction (pgledger-style) on one machine. TigerBeetle adds throughput and strict invariants but a new operational component and a Linux-only production requirement.
- Marten events suit contracts and market history; the delta store for player world changes is closer to a plain table or SpacetimeDB table.

### Gaps
- No evidence of TigerBeetle used in any game. No ScyllaDB/Cassandra, SQLite-per-region, Redis hot-cache patterns researched. Postgres JSONB patterns not researched. TigerBeetle's latest version and its Windows dev-client status were not confirmed.

## 5. Accounts and auth

### Takeaway
OpenIddict plus ASP.NET Identity is the lightest all-.NET option; Keycloak and Ory are heavier standalone identity servers.

### Cited Findings
- OpenIddict: free, self-hostable, no paid tier (directory listing). — [itechguides](https://www.itechguides.com/products/openiddict/)
- Keycloak: Apache-2.0, no official managed cloud; Red Hat build has commercial support. — [Authgear on Keycloak pricing](https://www.authgear.com/post/keycloak-pricing)
- Ory Kratos/Hydra/Keto/Oathkeeper: Apache-2.0; some features (identity federation, event streaming) are enterprise or cloud only. Pricing figures from third parties conflict. — [Ory Enterprise License](https://www.ory.com/ory-enterprise-license); [tech-insider comparison](https://tech-insider.org/keycloak-vs-ory-vs-zitadel-2026/)

### Inferences
- Keycloak is a JVM service with real resource and upgrade cost for a small team; the "free" cost is operations, per [MojoAuth](https://mojoauth.com/blog/the-real-cost-of-free-ciam-why-self-hosting-keycloak-will-eat-your-roadmap.md). Nakama also offers built-in accounts with device/Steam/email auth if adopted.

### Gaps
- Steam auth tickets (Steamworks Web API `AuthenticateUserTicket`) were not researched or sourced. OpenIddict version, license text (Apache-2.0 from memory) and ASP.NET Identity details not verified.

## 6. Orchestration and deployment

### Takeaway
Agones is active (1.60.0, August 2026) but needs Kubernetes; for one machine up to a small cluster, systemd or Docker Compose is the reasonable start.

### Cited Findings
- Agones 1.57.0 (2026-04-07), 1.58.0 (2026-05-19), 1.60.0 (2026-08-11) — roughly bimonthly cadence. — [Agones blog](https://agones.dev/site/blog/2026/04/07/1.57.0-kubernetes-v1.35-support-init-sidecar-containers-grafana-helm-chart-upgrade-and-more/)
- TigerBeetle production on Linux only (see section 4). NATS is a single binary (background knowledge; not sourced).

### Inferences
- Agones is built for ephemeral session-style game servers (allocation, fleets). A persistent world with long-lived per-planet servers gains little from it.

### Gaps
- Nomad, Docker Compose guidance, Agones license (Apache-2.0 from memory) and Orleans-on-Kubernetes hosting not researched.

## 7. Open-source MMO codebases and architecture write-ups

### Takeaway
Only SpacetimeDB/BitCraft was verified this session.

### Cited Findings
- BitCraft server module (global plus region modules) is source-available for study: [BitCraft open-sourcing update](https://bitcraftonline.com/news/bitcraft-open-sourcing-update). Phase 2 sidecars (Relay, Mob Manager, Map server) were announced for about mid-2026; I did not confirm they were released.

### Gaps
- Not researched: SWGEmu Core3, TrinityCore/AzerothCore, rAthena, Ryzom/NeL, NoahGameFrame, ET framework, GeekServer, Intersect, EVE Online (Stackless, Quasar), Albion Online, New World, Guild Wars 2. These need a follow-up round.

## 8. Observability

### Gaps
- Not researched (OpenTelemetry .NET, Prometheus, Grafana). Agones 1.57.0 release mentions a Grafana helm chart upgrade ([Agones blog](https://agones.dev/site/blog/2026/04/07/1.57.0-kubernetes-v1.35-support-init-sidecar-containers-grafana-helm-chart-upgrade-and-more/)), nothing more. Orleans has built-in OpenTelemetry-compatible metrics according to my background knowledge; unverified.
