# Transport and netcode libraries for Godot 4 C# client + standalone .NET server (as of Dec 2026)

Caveat for the writer: search/fetch tools returned scraped GitHub pages that often lacked release dates, commit dates and years. Where a date is missing it is stated as a gap, not guessed. Several claims are UNVERIFIED and marked so.

## LiteNetLib: status, features, Godot C# use, MMO-scale use

### Takeaway
LiteNetLib (MIT, pure C#) is the most credible off-the-shelf UDP transport for this stack: actively released through 2026, lists Godot as a supported platform, runs in plain .NET, and has reliable/unreliable/sequenced channels, fragmentation and NAT punch. I found no documented MMO-scale (150-300 CCU per process) production case and no published independent benchmark of recent versions.

### Cited Findings
- License MIT; features: reliable ordered/unordered, sequenced, unreliable delivery modes; multiple channels; automatic fragmentation and small-packet merging; automatic MTU detection; optional CRC32C; UDP NAT hole punching; NTP requests; loss/latency simulation; IPv6; stats; broadcast discovery; built-in serializer. Overhead 1 byte unreliable, 4 bytes reliable. — [GitHub RevenantX/LiteNetLib](https://github.com/RevenantX/LiteNetLib)
- Platforms listed include Windows/Mac/Linux, MonoGame, Godot, Unity 2021.2+ (desktop, Android, iOS, Switch); targets .NET Standard 2.1 with .NET 8 optimized socket calls. — [GitHub README](https://github.com/RevenantX/LiteNetLib)
- Repo: ~1,456 commits, 7 open issues, 1 open PR at fetch time; "Used by" section empty. — [GitHub](https://github.com/RevenantX/LiteNetLib)
- Recent releases (day/month shown, YEAR NOT SHOWN on page): 2.1.5 (26 Oct: ReadOnlySpan Reject/Disconnect, macOS NativeSocket + AOT compat, NetDataReader bounds checks, ManualReceive fix), 2.1.4 (19 May), 2.1.3 (18 Apr), 2.1.2 and 2.1.0 (25 Mar; adds LiteNetManager/LiteConnectionRequest, improved fragment reassembly, NuGet publishing workflow). — [Releases](https://github.com/RevenantX/LiteNetLib/releases)
- NuGet search snippet showed 2.1.4 as latest at that snapshot (so 2.1.5 is newer than that cache). — [NuGet](https://packages.nuget.org/packages/LiteNetLib/)
- Godot examples: Klotho (Apache-2.0, v0.14.0, 2026-09-10) is a deterministic-netcode Godot .NET addon with LiteNetLib as a NuGet dependency and a dedicated server as a plain .NET 8 console app with no Godot dependency. — [Godot Asset Library](https://godotengine.org/asset-library/asset/5234)
- SteamNetGodot (MIT, Godot 4.3, 383 stars, 21 commits) = LiteNetLib + Facepunch.Steamworks, used in the shipped game Taverna; no client prediction; transform replication ~15-20 KB/s at 60 tick, "not well optimized". — [GitHub](https://github.com/OverfortGames/SteamNetGodot)
- nongvantinh/LiteNetLibSystemExampleProjects: small LiteNetLib-with-Godot 4.2 / .NET 8 demo. — [ecosyste.ms](https://awesome.ecosyste.ms/projects/github.com%2Fnongvantinh%2Flitenetlibsystemexampleprojects)
- A March 2026 Godot forum MMO tech-demo report (below) had LiteNetLib suggested by a commenter but untested. — [Godot forum](https://forum.godotengine.org/t/our-experience-building-an-mmo-tech-demo-with-godot-4-4-1-net-c/134348)
- Benchmarks: NetworkBenchmarkDotNet (JohannesDeml) covers ENet-CSharp 2.4.8, Kcp2k, LiteNetLib (v1.0.1 at that time) and NetCoreServer; Riptide not included; I found no published numbers. — [GitHub](https://github.com/JohannesDeml/NetCoreNetworkBenchmark)

### Inferences
- With no encryption/congestion-control claim on the README, assume neither is built in beyond basic reliable-channel windowing (UNVERIFIED); plan on DTLS-like encryption or an app-level auth/encrypt layer separately.
- At 10-20 Hz, 300 clients, packet rates are modest (~6k packets/s outbound); LiteNetLib should plausibly fit, but this is inference, not measured.

### Gaps
- No exact year on release dates; no commit activity dates; no independent 2025-2026 benchmark; no documented MMO-scale user; encryption and congestion control not confirmed.

## ENet: Godot built-in vs standalone .NET bindings; protocol compatibility

### Takeaway
ENet is the lowest-risk path for Godot-to-Godot, but a plain .NET server talking to Godot's built-in ENet is poorly documented and reportedly fragile. The best-known .NET binding (nxrighthere ENet-CSharp) explicitly uses a MODIFIED protocol, so it should not be assumed wire-compatible with Godot's ENet.

### Cited Findings
- ENet-CSharp (nxrighthere): MIT, 550 commits, 914 stars; described as "an independent ENet implementation with a modified protocol"; prebuilt x64 binaries for Windows/Linux/macOS; .NET Standard 2.1; ENet not thread-safe (use an I/O thread + queues). Its GitHub releases page showed none in the scrape; NuGet lists ENet-CSharp 2.4.8, and 2.4.7 flagged deprecated as unmaintained; a snippet mentions 2.5.1 notes. Dates not obtained. — [GitHub](https://github.com/nxrighthere/ENet-CSharp), [NuGet](https://www.nuget.org/packages/ENet-CSharp)
- Community fork by SoftwareGuy (Oiran Studio) exists because upstream was at one point archived; says upstream binaries work with it; other forks: ENet.Managed (moien007), Arrowgene.ENet (pure C# ENet implementation), enet-cs-sys (Rust bindings). — [softwareguy/enet-csharp](https://github.com/softwareguy/enet-csharp), [search results listing](https://github.com/moien007/ENet.Managed)
- Godot 4 exposes raw ENet through ENetConnection / ENetPacketPeer (below the high-level MultiplayerPeer). Docs note compression mode must match client/server. — [Godot docs ENetConnection](https://docs.godotengine.org/en/latest/classes/class_enetconnection.html)
- Forum evidence: a developer's Godot ENetMultiplayerPeer client could not connect to an ASP.NET ENet server; a responder said Godot's peer is a multiplayer implementation on top of ENet, not plain ENet; another said Godot's ENet "is constantly changing" and needed "surgery" to write a C++ client. These are old (2020-era, ask.godotengine.org) threads and snippets via search summary, not verified in full. — [ask.godotengine.org thread](https://ask.godotengine.org/t/how-to-achieve-a-connection-between-an-enetmultiplayerpeer-client-godot-and-another-enet-implementation-server-asp-net-core/52179), [forum "ENet without RPC"](https://forum.godotengine.org/t/enet-without-rpc/128132)
- Real-world scale data point: a Godot 4.4.1 .NET MMO tech demo (post dated 2026-03-02) using Godot's high-level API over ENet saw server CPU spikes and mass disconnects at roughly 80-100 concurrent clients on a 2-core/2 GB Linux VM; replacing it with Telepathy (TCP) plus a custom layer improved stability markedly, no max figure given; the post also notes a separate forum thread "ENet Server Drops All Clients at Connection Threshold". — [Godot forum](https://forum.godotengine.org/t/our-experience-building-an-mmo-tech-demo-with-godot-4-4-1-net-c/134348), [related thread](https://forum.godotengine.org/t/enet-server-drops-all-clients-at-connection-threshold/117785)

### Inferences
- Safest ENet configurations: Godot client using ENetConnection and a Godot-headless server, OR avoid ENet cross-implementation; if ENet interop with a plain .NET server is wanted it must be tested early (no source confirms it works). The 80-100 client failure was with the high-level API on a small VM, so it may reflect that API/config rather than ENet itself (not established).

### Gaps
- No source confirming or denying wire compatibility between Godot's bundled ENet and ENet-CSharp/forks, nor DTLS interop details; ENet-CSharp release dates unknown; whether Godot's ENet fork differs from upstream lsalzman/enet was not found.

## Godot high-level multiplayer API with a non-Godot server

### Takeaway
Not intended for it: Godot's docs say the protocol is an implementation detail. For a standalone .NET server, use Godot only as transport abstraction (MultiplayerPeer/ENetConnection/WebSocket) or bypass it.

### Cited Findings
- Search-summarized quote from Godot docs: "The high-level multiplayer API protocol is an implementation detail and isn't meant to be used by non-Godot servers. It may change without notice." (the fetch of the doc page did not echo this sentence, so verify). Docs also say a custom backend sometimes requires lower-level protocols and that sample code is not built for dedicated servers. — [Godot high-level multiplayer docs](https://docs.godotengine.org/en/stable/tutorials/networking/high_level_multiplayer.html)
- Docs: the MultiplayerPeer interface abstracts network layers, topologies and libraries. — same page
- Third-party opinion (non-official study page) that Godot ENet may not suit MMO-scale games. — [caioraphael1 notes](https://caioraphael1.github.io/studies/Godot%20Engine/Godot/Godot-godot-high-level-multiplayer.html)
- See ENet section for the ~80-100 client failure report (March 2026).

### Inferences
- A custom MultiplayerPeer subclass wrapping LiteNetLib is possible in principle (the interface exists), but SceneMultiplayer RPC/Spawner/Synchronizer packets would still be Godot-format; a non-Godot server would not speak them. For a .NET server, treat it as unusable and send own messages.

### Gaps
- No official numeric MMO limits; no experienced-dev postmortems beyond the one forum report.

## QUIC, WebSocket, WebTransport, WebRTC

### Takeaway
QUIC in .NET exists but is awkward for game datagrams and is not available in Godot; they matter mainly for web clients or firewall traversal, not for desktop MMO transport. Web export of Godot C# is still not supported officially.

### Cited Findings
- System.Net.Quic: Windows requires Windows 11 / Server 2022+ (msquic bundled); Linux needs libmsquic installed separately (OpenSSL 3, libnuma); macOS reported unsupported on the Traditional Chinese MS page (English page did not list it). — [MS Learn QUIC overview](https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/quic/quic-overview)
- MsQuic supports the QUIC DATAGRAM extension, but I found no evidence System.Net.Quic exposes it; Stirling Labs MsQuic.Net wraps MsQuic including datagrams. — [MsQuic docs](https://microsoft.github.io/msquic/msquicdocs/docs/api/DatagramSend.html), [MsQuic.Net](https://www.github.com/StirlingLabs/MsQuic.Net)
- Godot 4 C# exports: Android and iOS experimental since 4.2 (Android .NET 7+, arm64/x64; iOS .NET 8+, macOS only); web NOT supported; a web .NET prototype exists (godot4-web-dotnet-prototype, PR GH-106125, .NET SDK 9+). — [Godot article](https://godotengine.org/article/platform-state-in-csharp-for-godot-4-2/), [prototype](https://github.com/raulsntos/godot4-web-dotnet-prototype), [web export docs](https://docs.godotengine.org/en/4.7/tutorials/export/exporting_for_web.html)

### Inferences
- If web builds matter, UDP libraries won't work in browsers; WebSocket (TCP) is the realistic fallback, and C# web export is itself blocked, so web is out of scope for now.

### Gaps
- Godot 4.7/4.8 C# web status not confirmed; WebTransport/WebRTC specifics for Godot C# not researched; no QUIC-in-Godot source found.

## Valve GameNetworkingSockets / SDR and C# bindings

### Takeaway
Technically strong (reliable+unreliable, encryption, congestion control) but the C# binding landscape is thin and SDR relay requires the Steamworks SDK/Steam; fit is questionable unless shipping on Steam.

### Cited Findings
- Open-source GameNetworkingSockets does not support accessing Valve's relay network; SDR needs the Steamworks SDK build and Steam. Valve says SDR can serve dedicated servers and tickets allow reconnect without Steam; an older Valve wiki says hosted SDR was a limited beta (possibly dated). — [Steamworks docs](https://partner.steamgames.com/doc/features/multiplayer/steamdatagramrelay), [Valve wiki](https://developer.valvesoftware.com/wiki/Steam_Datagram_Relay)
- C# options: ValveSockets-CSharp (requires building native lib yourself), NuGet "GameNetworkingSockets 1.6.0", GnsSharp (0.1.0-alpha.14, alpha, can switch between open-source GNS and Steamworks SDK), Facepunch.Steamworks wiki documents SteamNetworkingSockets socket server/connect (plain UDP and relay APIs). — [ValveSockets-CSharp](https://github.com/AminSojoudi/ValveSockets-CSharp), [NuGet](https://www.nuget.org/packages/GameNetworkingSockets), [GnsSharp NuGet](https://www.nuget.org/packages/GnsSharp.Steamworks.Win32/), [Facepunch wiki](https://wiki.facepunch.com/steamworks/SteamNetworkingSockets)
- Godot: SteamMultiplayerPeer GDExtension (expressobits) uses Steam sockets; community gist shows a C# version. — [docs search](https://docsearch.algolia.com/mcp/docs/repo/expressobits/steam-multiplayer-peer)

### Inferences
- Native binaries per platform; unmeasured whether they load cleanly in Godot's .NET load context on all targets. Not tested.

### Gaps
- Facepunch.Steamworks and Steamworks.NET latest versions/dates not found; GNS release dates and licence (BSD-3 believed, unverified); no Godot+GNS dedicated .NET server example found.

## Other C# netcode stacks and Godot add-ons

### Takeaway
Riptide is the only lightweight general C# library with a documented Godot mention; Netick and Photon Fusion have Godot builds but Fusion is preview and Netick Godot is young. Nakama is a full backend alternative, not a transport.

### Cited Findings
- Riptide: MIT; UDP and TCP transports built-in, Steam transport separate; 479 commits, 9 open issues; docs say it runs in any C# environment incl. Godot; third-party GodotRiptideSteamTransport; an aggregator listed last push 2026-02-08 (third-party). No scale numbers. — [GitHub](https://github.com/RiptideNetworking/Riptide), [aggregator](https://awesome.ecosyste.ms/projects/github.com%2Friptidenetworking%2Friptide)
- Netick for Godot: free ("pay what you want") server-authoritative middleware, Godot build 0.7.5, area of interest "under development". Licence terms unverified; the Netick core is reportedly proprietary (not checked). — [itch.io](https://kakr.itch.io/netick-for-godot)
- Photon Fusion for Godot: Fusion 3 GDExtension add-on for Godot 4.6, development preview "not intended for production use"; shared-authority and client-server variants; Photon recommends Quantum for rollback; no Godot Quantum evidence. A Fusion "client-server" Godot variant appears to require Photon infrastructure/pricing (not verified). — [Photon docs](https://doc.photonengine.com/fusion-godot/), [Godot store](https://store.godotengine.org/asset/photon/photon-fusion/)
- Nakama: .NET client (NuGet NakamaClient 3.22.0 seen) usable from Godot C# on desktop; HTML5 needs Godot adapters; GDScript Godot 4 client Apache-2.0; realtime match can carry Godot RPCs. — [nakama-godot](https://github.com/heroiclabs/nakama-godot), [NuGet](https://packages.nuget.org/packages/NakamaClient)
- Klotho (see LiteNetLib section): deterministic lockstep/rollback with server-authoritative mode; no scale figures; likely poor fit for 300-player tab-target MMO. — [Asset Library](https://godotengine.org/asset-library/asset/5234)
- Telepathy (TCP) was used by the March 2026 MMO demo as the replacement for ENet. — [Godot forum](https://forum.godotengine.org/t/our-experience-building-an-mmo-tech-demo-with-godot-4-4-1-net-c/134348)

### Inferences
- Nakama/Netick/Fusion bring their own server stack and may conflict with "standalone .NET authoritative server" unless they are used as-is.

### Gaps
- Not researched: MagicOnion/gRPC, netfox (GDScript), GodotSteam, Monke-Net, NetCoreServer, Kcp, LiteEntitySystem; Netick licence and release date; Riptide release dates/versions.

## Serialization libraries

### Takeaway
MemoryPack and MessagePack-CSharp are source-generator based and AOT-friendly; MemoryPack now says trusted data only, so for server-facing input MessagePack is the safer pick.

### Cited Findings
- MemoryPack (Cysharp): MIT; source-generator, "Native AOT friendly", no IL.Emit; README says use for trusted data only and points to MessagePack-CSharp v4 for untrusted input; TypeScript/cross-boundary generators to be removed; 18 open issues, 16 PRs; author-reported benchmarks only (.NET 7, Ryzen 9 5950X); .NET 10 DateTimeOffset layout pitfalls between Unity/.NET. MemoryPack.Generator 1.22.0 seen on NuGet. — [GitHub](https://github.com/Cysharp/MemoryPack), [NuGet](https://packages.nuget.org/packages/MemoryPack.Generator/)
- MessagePack-CSharp: compile-time generated formatters, runs on Native AOT with DefaultAot options; Godot helper packages MessagePackGodot (tested Godot 4.4) and Nerdbank.MessagePack.Godot exist. Licence (MIT) not confirmed in my fetches. — [GitHub](https://github.com/MessagePack-CSharp/MessagePack-CSharp), [Nerdbank.MessagePack.Godot](https://www.nuget.org/packages/Nerdbank.MessagePack.Godot)
- LiteNetLib ships its own NetDataWriter/Reader serializer (fast, no dependency). — [README](https://github.com/RevenantX/LiteNetLib)

### Gaps
- Not researched: protobuf-net, FlatBuffers/FlatSharp, NetSerializer, bit-packing libs; MessagePack licence and release dates; Godot-specific AOT issues (Godot desktop exports use JIT, so AOT mostly matters for mobile/iOS).

## Documented Godot 4 C# client + standalone .NET server examples

### Takeaway
Few. Klotho and SteamNetGodot (LiteNetLib) are the nearest; the 2026 MMO forum report is the best scale evidence and is cautionary.

### Cited Findings
- Klotho (dedicated .NET 8 server, no Godot reference) — [Asset Library](https://godotengine.org/asset-library/asset/5234)
- March 2026 MMO tech demo: server was Godot headless exported from the same project (not standalone .NET). — [Godot forum](https://forum.godotengine.org/t/our-experience-building-an-mmo-tech-demo-with-godot-4-4-1-net-c/134348)
- 2021 gamedev.net thread suggests ENet/LiteNetLib for separate C# MMO server (old). — [gamedev.net](https://gamedev.net/forums/topic/709466-a-decent-ideally-simple-c-mmo-game-server-example/5437180/)

### Gaps
- No open-source Godot 4 C# + standalone .NET MMO server with real CCU numbers was found.
