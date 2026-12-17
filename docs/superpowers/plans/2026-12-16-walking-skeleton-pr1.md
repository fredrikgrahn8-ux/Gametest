# Walking Skeleton, Pull Request 1 (the skeleton and the smoke run) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Two clients, each its own process on the target machine, log in to a gateway and one cell server built by CI and started on the development machine, and see each other move.

**Architecture:** The rule library holds everything both sides share and everything testable without a network: the protocol, the build stamp, the preset, the interpolation, and the cell's logic. The gateway holds LiteNetLib connections and answers LAN discovery; the cell server runs the turn; they talk over core NATS. The Godot client is a thin shell over the rule library. CI builds a Windows client and a Linux cluster as artifacts and runs a smoke run.

**Tech Stack:** .NET 10, Godot 4.7.1 .NET (`Godot.NET.Sdk/4.7.1`), LiteNetLib 2.1.5, MessagePack 4.1.1, NATS.Net 3.4.1, NATS server image `nats:2`, `mcr.microsoft.com/dotnet/runtime:10.0`, Docker Compose, xUnit (as in the existing test project), GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-16-walking-skeleton-design.md` (approved by the owner on 16 December 2026). Read it with this plan.

## Global Constraints

- Every C# project builds with warnings as errors and the .NET analyzers at `latest-recommended` (CI passes this on the command line; `Directory.Build.props` is locked and is not changed).
- Locked paths are not touched without the owner's yes in the conversation: `.github/`, `.claude/`, `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`, `sentences/`, `baselines/`, `measures/`, `recipes/`, `look/`, `proportions/`, `bank/`, `thresholds/`, `Directory.Build.*`, `.editorconfig`, `*.globalconfig`. Task 11 is the only task that touches one (`.github/workflows/ci.yml`), and it waits for that yes.
- The rule library references no Godot type.
- No custom transport, discovery, serialisation or messaging: LiteNetLib, MessagePack and NATS are used as they are.
- No mode in the client moves a character by itself; input comes from the keys only. No panel or command that changes a running world.
- Each window of the test match is its own client process with its own connection.
- Protocol version: `1`. State is integers: centimetres on the ground plane (X, Z), heading in hundredths of a degree.
- Rates: client sends its own state 15 times a second, unreliable; cell server turn and state to clients 10 times a second, unreliable; welcome and leave messages reliable and ordered; others shown 150 ms behind.
- Gateway UDP port `7777` for both connections and LAN discovery; NATS on `127.0.0.1:4222`.
- Commit stamp: the MSBuild properties `GametestCommit` and `GametestPullRequest`, read from environment variables of the same names that CI sets; unset means a local build, shown as `local build`.
- Documents, code and commit messages in English.

## Review Focus

1. **A third client joins a two-place preset** — it must be placed, not crash the cell server: placed one metre behind the last place. (Task 4)
2. **A client vanishes without saying goodbye** (window closed, network lost) — the others must see it disappear within LiteNetLib's disconnect timeout, and the cell server must not keep sending to it. (Tasks 4, 6)
3. **A client of another protocol version** — refused by the gateway, and the client's start menu says so in words, not silence. (Tasks 6, 8)
4. **No cluster on the network** — discovery times out after five seconds and the start menu shows the address field; the test-match button is disabled until a cluster is found. (Task 8)
5. **Client and cluster from different commits** — the start menu shows both numbers and a red line saying they differ (drill row 31). (Tasks 1, 8)

---

### Task 1: The build stamp

**Files:**
- Create: `build/Commit.props`, `src/Gametest.Rules/BuildInfo.cs`
- Test: `tests/Gametest.Rules.Tests/BuildInfoTests.cs`

**Interfaces:**
- Produces: `public sealed record BuildStamp(string Commit, int? PullRequest)` with `bool IsLocal` (true when `Commit` is empty) and `string Display` (`"commit 7992672 (pull request #14)"`, `"commit 7992672"` when no pull request, `"local build"` when local; the commit shortened to seven characters); `public static class BuildInfo { public static BuildStamp Read(System.Reflection.Assembly assembly); public static BuildStamp FromMetadata(string? commit, string? pullRequest); }`.
- `build/Commit.props` adds `<AssemblyMetadata Include="GametestCommit" Value="$(GametestCommit)" />` and the same for `GametestPullRequest`; Tasks 5, 6 and 8 import it into their entry projects.

- [ ] **Step 1: Write the failing tests**

```csharp
[Fact] public void AnEmptyCommitIsALocalBuild() =>
    Assert.Equal("local build", BuildInfo.FromMetadata("", null).Display);
[Fact] public void ACommitIsShortenedToSeven() =>
    Assert.Equal("commit 7992672", BuildInfo.FromMetadata("7992672391dd562d7d9c18cceb093da8cf6f577c", "").Display);
[Fact] public void APullRequestIsNamed() =>
    Assert.Equal("commit 7992672 (pull request #14)", BuildInfo.FromMetadata("7992672391dd562d7d9c18cceb093da8cf6f577c", "14").Display);
[Fact] public void ANonNumericPullRequestIsIgnored() =>
    Assert.Null(BuildInfo.FromMetadata("7992672391dd562d7d9c18cceb093da8cf6f577c", "x").PullRequest);
```

- [ ] **Step 2: Run them to see them fail**: `dotnet test --filter BuildInfoTests` → compile error, `BuildInfo` not defined.
- [ ] **Step 3: Implement `BuildStamp`, `BuildInfo` and `build/Commit.props`.** `Read` takes the two `AssemblyMetadataAttribute` values of the given assembly.
- [ ] **Step 4: Run them to see them pass**: `dotnet test --filter BuildInfoTests` → 4 passed.
- [ ] **Step 5: Check the stamp end to end**: import `build/Commit.props` into the test project, then `GametestCommit=abc1234def GametestPullRequest=3 dotnet test --filter BuildInfoTests` with an added test `TheTestAssemblyCarriesTheStampWhenOneIsGiven` that reads `typeof(BuildInfoTests).Assembly` and asserts `Commit` is non-empty only when the environment variable is set (skip the assertion when it is not). Expected: passed in both runs.
- [ ] **Step 6: Commit**: `git commit -m "The build stamp: commit and pull request, from CI's environment"`

### Task 2: The protocol

**Files:**
- Create: `src/Gametest.Rules/Protocol/Messages.cs`, `src/Gametest.Rules/Protocol/Codec.cs`
- Modify: `src/Gametest.Rules/Gametest.Rules.csproj` (add `MessagePack` 4.1.1)
- Test: `tests/Gametest.Rules.Tests/Protocol/CodecTests.cs`

**Interfaces:**
- Produces, in namespace `Gametest.Rules.Protocol`:
  - `public static class Protocol { public const int Version = 1; public const int Port = 7777; public const string DiscoveryMagic = "gametest-discover"; }`
  - `public readonly record struct State(int XCm, int ZCm, short HeadingCentiDegrees)`
  - `public interface IMessage` with MessagePack `[Union]` over:
    - `PlayerState(uint Turn, State State)` — client → server
    - `Welcome(int PlayerId, uint Turn, State Place, string ServerCommit)` — server → client, reliable
    - `WorldState(uint Turn, Other[] Others)` with `Other(int PlayerId, State State)` — server → client, unreliable
    - `PlayerLeft(int PlayerId)` — server → client, reliable
  - `public sealed record DiscoveryReply(int ProtocolVersion, string Commit, int? PullRequest)`
  - `public static class Codec { public static byte[] Encode(IMessage m); public static IMessage Decode(ReadOnlyMemory<byte> bytes); public static byte[] EncodeReply(DiscoveryReply r); public static DiscoveryReply DecodeReply(ReadOnlyMemory<byte> bytes); }`

- [ ] **Step 1: Write the failing tests**: `EachMessageSurvivesARoundTrip` (a theory over one instance of each of the four messages, asserting equality after `Decode(Encode(m))`); `APlayerStateIsAtMostTwentyFourBytes` (`Assert.True(Codec.Encode(new PlayerState(123456, new State(-250000, 250000, 17999))).Length <= 24)`); `GarbageIsRefused` (`Assert.ThrowsAny<MessagePackSerializationException>(() => Codec.Decode(new byte[] { 0xC1, 0x00 }))`); `ADiscoveryReplySurvivesARoundTrip`.
- [ ] **Step 2: Run them to see them fail** (compile error).
- [ ] **Step 3: Implement** with MessagePack's attribute-based contracts (`[MessagePackObject]`, integer keys) and the standard resolver; no reflection-free generator setup beyond what MessagePack 4 needs by default.
- [ ] **Step 4: Run them to see them pass**: `dotnet test --filter CodecTests` → all passed.
- [ ] **Step 5: Commit**: `git commit -m "The protocol: four messages and the discovery reply, in MessagePack"`

### Task 3: The preset and the interpolation

**Files:**
- Create: `src/Gametest.Rules/Preset.cs`, `src/Gametest.Rules/Interpolator.cs`, `cluster/presets/two-close.json`
- Test: `tests/Gametest.Rules.Tests/PresetTests.cs`, `tests/Gametest.Rules.Tests/InterpolatorTests.cs`

**Interfaces:**
- Produces: `public sealed record Preset(string Name, IReadOnlyList<State> Places)` with `public static Preset Parse(string json)` (System.Text.Json; throws `InvalidDataException` on no places) and `public State PlaceFor(int joinIndex)` (place `joinIndex` while there are places; past the last, the last place moved 100 cm further along its own back direction per extra player).
- Produces: `public sealed class Interpolator { public Interpolator(int delayMs = 150); public void Add(long receivedAtMs, State state); public State? Sample(long nowMs); }` — returns the state at `nowMs - delay`, linear between the two states around that moment, the newest state when it is past all of them, null before any. Headings interpolate the short way round.
- `two-close.json`: `{ "name": "two-close", "places": [ { "xCm": -250, "zCm": 0, "headingCentiDegrees": 9000 }, { "xCm": 250, "zCm": 0, "headingCentiDegrees": -9000 } ] }` — five metres apart, facing each other.

- [ ] **Step 1: Write the failing tests**: `TwoCloseHasTwoPlacesFiveMetresApart`; `AThirdPlayerStandsOneMetreBehindTheLast` (expects `new State(350, 0, -9000)`); `APresetWithoutPlacesIsRefused`; `NothingBeforeTheFirstState` (`Sample` → null); `HalfwayIsHalfway` (states at 0 ms (0,0,0) and 100 ms (100,0,0), `Sample(200)` with 150 ms delay → `XCm == 50`); `PastTheNewestHoldsTheNewest`; `HeadingTakesTheShortWay` (17900 and −17900 halfway → ±18000, not 0).
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement `Preset` and `Interpolator`.** The preset file is read from disk by the cell server (Task 5); the test reads it from the repository's `cluster/presets/` by walking up to `Gametest.slnx`.
- [ ] **Step 4: Run them to see them pass.**
- [ ] **Step 5: Commit**: `git commit -m "The preset two-close and the 150 ms interpolation"`

### Task 4: The cell

**Files:**
- Create: `src/Gametest.Rules/Cell.cs`
- Test: `tests/Gametest.Rules.Tests/CellTests.cs`

**Interfaces:**
- Consumes: `Preset`, `State`, `Welcome`, `WorldState`, `Other`, `PlayerLeft` (Tasks 2, 3).
- Produces: `public sealed class Cell { public Cell(Preset preset); public uint Turn { get; } public Welcome Join(int playerId, string serverCommit); public void Update(int playerId, PlayerState message); public IReadOnlyList<(int PlayerId, PlayerLeft Message)> Leave(int playerId); public IReadOnlyList<(int PlayerId, WorldState Message)> Tick(); }` — `Tick` advances the turn by one and returns, for each player, the others' latest state; `Leave` returns the message for each remaining player. An update for an unknown player is ignored. An update older than the last one taken from that player (by its `Turn`) is ignored.

- [ ] **Step 1: Write the failing tests**: `TheFirstTwoJoinAtThePresetsPlaces`; `EachSeesTheOtherAndNotItself` (after two joins, `Tick` gives player 1 a `WorldState` holding only player 2, and the reverse); `AMoveIsSeenAtTheNextTick`; `AnOlderStateDoesNotOverwriteANewer`; `ALeaverIsAnnouncedAndNoLongerSent` (after `Leave(2)`, player 1 gets `PlayerLeft(2)`, and the next `Tick` returns no entry for player 2 and none naming it); `AThirdJoinerIsPlaced`; `UpdatesFromStrangersAreIgnored`; `TheTurnCountsUp`.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement `Cell`.** Plain dictionaries; no threads — the cell server calls it from one loop.
- [ ] **Step 4: Run them to see them pass.**
- [ ] **Step 5: Commit**: `git commit -m "The cell: join, update, leave and the turn, without a network"`

### Task 5: The cell server

**Files:**
- Create: `src/Gametest.CellServer/Gametest.CellServer.csproj` (console, net10.0, references Rules, imports `../../build/Commit.props`, adds `NATS.Net` 3.4.1), `src/Gametest.CellServer/Program.cs`, `src/Gametest.CellServer/CellHost.cs`, `src/Gametest.Rules/Protocol/Subjects.cs`
- Modify: `Gametest.slnx`
- Test: `tests/Gametest.Rules.Tests/Protocol/SubjectsTests.cs`

**Interfaces:**
- Produces, in `Gametest.Rules.Protocol`: `public static class Subjects { public const string Joined = "cell.1.joined"; public const string Left = "cell.1.left"; public const string State = "cell.1.state"; public const string ToPlayer = "gateway.to-player"; }` and `public sealed record Envelope(int PlayerId, bool Reliable, byte[] Payload)` with `Codec.EncodeEnvelope`/`Codec.DecodeEnvelope` (Task 2's codec, extended; add a round-trip test).
  - Gateway → cell: `Joined` carries an `Envelope` with an empty payload; `Left` the same; `State` an envelope whose payload is an encoded `PlayerState`.
  - Cell → gateway: `ToPlayer` carries an envelope with the encoded message for that player and whether it goes reliable.
- Program: reads `NATS_URL` (default `nats://127.0.0.1:4222`) and `PRESET` (a path, default `presets/two-close.json`); prints at start `cell server <BuildStamp.Display>, preset <name>`; subscribes to the three subjects; runs `Cell.Tick` every 100 ms; logs exactly `client joined <playerId>` on each join and `client left <playerId>` on each leave.

- [ ] **Step 1: Write the failing test** for `Subjects` (the four names are distinct and start with `cell.1.` or `gateway.`) and the envelope round trip.
- [ ] **Step 2: Run it to see it fail.**
- [ ] **Step 3: Implement** `Subjects`, the envelope codec, `CellHost` (subscriptions feed a `System.Threading.Channels` queue the turn loop drains, so `Cell` stays single-threaded) and `Program`.
- [ ] **Step 4: Run the tests and build**: `dotnet test` → all passed; `dotnet build -c Release -warnaserror` → succeeded.
- [ ] **Step 5: Run it against a real NATS on the development machine**: `docker run -d --rm --name nats-try -p 4222:4222 nats:2`, then `dotnet run --project src/Gametest.CellServer` → prints `cell server local build, preset two-close`; `docker stop nats-try`. (The AI's own alarm; not evidence.)
- [ ] **Step 6: Commit**: `git commit -m "The cell server: the turn at ten a second, over NATS"`

### Task 6: The gateway

**Files:**
- Create: `src/Gametest.Gateway/Gametest.Gateway.csproj` (console, net10.0, references Rules, imports `build/Commit.props`, adds `LiteNetLib` 2.1.5 and `NATS.Net` 3.4.1), `src/Gametest.Gateway/Program.cs`, `src/Gametest.Gateway/GatewayHost.cs`, `src/Gametest.Rules/Protocol/Admission.cs`
- Modify: `Gametest.slnx`
- Test: `tests/Gametest.Rules.Tests/Protocol/AdmissionTests.cs`

**Interfaces:**
- Produces, in `Gametest.Rules.Protocol`: `public static class Admission { public static bool IsDiscovery(ReadOnlySpan<byte> unconnectedMessage); public static byte[] DiscoveryRequest(); public static byte[] ConnectKey(int protocolVersion); public static AdmissionResult Check(ReadOnlySpan<byte> connectKey); }` with `public enum AdmissionResult { Accept, WrongVersion, Malformed }`. The connect key carries the protocol version; the gateway rejects with the reason as the reject data (`"wrong protocol version: server 1, client 2"`), which the client shows.
- Gateway: LiteNetLib `NetManager` on port 7777 with unconnected messages and broadcast receive on; on a discovery request, answers with `Codec.EncodeReply(new DiscoveryReply(Protocol.Version, commit, pullRequest))`; on a connection, gives the peer its LiteNetLib peer id as player id, publishes `Joined`; forwards each received `PlayerState` to `State` without decoding it beyond the envelope; on `ToPlayer`, sends the payload to that peer, reliable-ordered or unreliable as the envelope says; on disconnect, publishes `Left`. Prints at start `gateway <BuildStamp.Display>, listening on udp 7777`.

- [ ] **Step 1: Write the failing tests**: `TheRightVersionIsAccepted`; `AnotherVersionIsRefused`; `GarbageIsMalformed`; `ADiscoveryRequestIsKnown` and `OtherBytesAreNot`.
- [ ] **Step 2: Run them to see them fail.**
- [ ] **Step 3: Implement** `Admission`, `GatewayHost` and `Program`. LiteNetLib's events are polled from one loop at 1 ms intervals; NATS callbacks hand work to that loop through a channel, so LiteNetLib is touched from one thread.
- [ ] **Step 4: Run the tests and build**: all passed; build succeeded.
- [ ] **Step 5: Commit**: `git commit -m "The gateway: LiteNetLib connections, LAN discovery, NATS to the cell"`

### Task 7: The cluster command

**Files:**
- Create: `cluster/compose.yml`, `tools/cluster.sh`, `tools/publish-cluster.sh`

**Interfaces:**
- `tools/publish-cluster.sh <out-dir>`: `dotnet publish` of the gateway and the cell server (Release, framework-dependent) into `<out-dir>/gateway` and `<out-dir>/cellserver`, and copies `cluster/compose.yml` and `cluster/presets/` beside them. CI (Task 11) runs it and uploads `<out-dir>` as the artifact `cluster-linux`.
- `cluster/compose.yml`, run from inside that directory: services `nats` (`nats:2`, host network), `gateway` and `cellserver` (`mcr.microsoft.com/dotnet/runtime:10.0`, host network, the program directory mounted read-only at `/app`, `cellserver` with `PRESET=/app/presets/${PRESET:-two-close}.json` and the presets mounted at `/app/presets`). Host network, because LAN broadcast does not reach a container on Docker's bridge.
- `tools/cluster.sh <pull-request> [preset]`: finds the pull request's head commit (`gh api repos/fredrikgrahn8-ux/Gametest/pulls/<n> --jq .head.sha`), the newest successful run of `ci.yml` for that commit (`gh run list --workflow ci.yml --commit <sha> --status success --limit 1`), downloads `cluster-linux` into `~/.cache/gametest/cluster/<sha>` (once), prints `cluster of pull request #<n>, commit <short>, on <LAN address>:7777`, and runs `docker compose up` there in the foreground with `PRESET` set. Exits with a message in words when the pull request has no successful run.

- [ ] **Step 1: Run the cluster from a local publish**: `tools/publish-cluster.sh /tmp/…/cluster-try && cd /tmp/…/cluster-try && docker compose up -d` → three containers running; `docker compose logs cellserver` shows `cell server local build, preset two-close`; `docker compose down`.
- [ ] **Step 2: Check `cluster.sh` refuses well**: `tools/cluster.sh 999999` → a message in words that no such pull request has a successful run, exit code 1.
- [ ] **Step 3: Run `shellcheck` on both scripts** if it is installed → no warnings; otherwise say so in the pull request.
- [ ] **Step 4: Commit**: `git commit -m "The cluster command: CI's build of a pull request, started with Docker Compose"`

### Task 8: The client: start menu, discovery and the match

**Files:**
- Create: `client/project.godot`, `client/Gametest.Client.csproj` (`Godot.NET.Sdk/4.7.1`, net10.0, references Rules and LiteNetLib, imports `../build/Commit.props`), `client/export_presets.cfg` (one preset, `Windows Desktop`, named `Windows`, exporting `Gametest.exe`, .NET embedded), `client/StartMenu.tscn` + `client/StartMenu.cs`, `client/Match.tscn` + `client/Match.cs`, `client/Player.tscn` + `client/Player.cs`, `client/Net/Connection.cs`, `client/Net/Discovery.cs`, `client/CommandLine.cs`
- Modify: `Gametest.slnx` (add the client project, so `build` and `sonarqube` compile it)
- Test: `tests/Gametest.Rules.Tests/CommandLineTests.cs` — only if `CommandLine` is moved into the rule library; it parses strings and needs no Godot, so put it there: `src/Gametest.Rules/CommandLine.cs`.

**Interfaces:**
- Consumes: `BuildInfo`, `Codec`, `Admission`, `Protocol`, `Interpolator`, `State` and the messages (Tasks 1–6).
- Produces: `public sealed record ClientOptions(int? TestMatchSlot, string? Address, bool Smoke)` with `public static ClientOptions Parse(IReadOnlyList<string> args)` reading `--test-match-slot=1|2`, `--address=<ip>`, `--smoke`; unknown arguments are ignored. Godot passes user arguments after `--`.
- Start menu (exact copy):
  - title `Gametest`
  - `Client  <BuildStamp.Display>`
  - `Cluster <reply's display>   found at <address>`, or `Looking for a cluster on the network…`, or after five seconds `No cluster found on the network. Address shown by cluster.sh:` and a text field with a `Connect` button
  - when the two commits differ, in red: `Client and cluster are not the same build. Do not play.`
  - when refused for the version, in red: the gateway's reason
  - button `Start test match (2 windows)`, disabled until a cluster is found; beside it `preset: two-close`
- Match: a flat plane with a 1 m grid; each player a capsule with its player id above it; the camera 4 m behind and 2 m above the own player; WASD moves at 5 m/s, the mouse turns; the own player is drawn at once, others through `Interpolator`; others appear on the first `WorldState` that names them and are removed on `PlayerLeft`. Own state sent 15 times a second.
- `--smoke`: headless, connects to `--address`, waits for `Welcome`, keeps sending its own unchanged state for 10 seconds, then quits with exit code 0; exits with 1 if no `Welcome` comes within 15 seconds. It never moves.

- [ ] **Step 1: Write the failing tests** for `ClientOptions.Parse`: slot 2 and an address; `--smoke` alone; unknown arguments ignored; `--test-match-slot=3` refused (null).
- [ ] **Step 2: Run them to see them fail; implement `ClientOptions`; run them to see them pass.**
- [ ] **Step 3: Build the client**: `dotnet build client/Gametest.Client.csproj -c Release -warnaserror` → succeeded.
- [ ] **Step 4: The smoke flag against a local cluster** (Task 7's local publish, running): `godot --headless --path client -- --smoke --address=127.0.0.1; echo $?` → `0`, and `docker compose logs cellserver` shows `client joined`. With the cluster stopped → exit code `1` after 15 seconds.
- [ ] **Step 5: Two clients on the development machine, by hand, under Xvfb or on its screen** (the AI's look, not evidence): both connect, each sees the other's capsule, a move in one shows in the other. Note anything that only the target machine can settle.
- [ ] **Step 6: Commit**: `git commit -m "The client: start menu, LAN discovery, the match and the smoke flag"`

### Task 9: The test match: two windows and one key

**Files:**
- Create: `client/TestMatch.cs`, `client/Net/ControlHandoff.cs`
- Modify: `client/StartMenu.cs`, `client/Match.cs`

**Interfaces:**
- Consumes: `ClientOptions` (Task 8).
- The button starts a second process of the same executable with `-- --test-match-slot=2 --address=<found address>` and goes into the match itself as slot 1. Slot 1 takes the left half of the primary screen, slot 2 the right half (`DisplayServer` window position and size).
- F1 in the window that has the controls releases the mouse and hands the controls to the other window, which captures the mouse and comes to the front. The handoff message between the two processes goes over a loopback UDP socket on port 7779, `127.0.0.1` only, carrying the single word `take`; it changes nothing in the game. On Windows the giving process calls `AllowSetForegroundWindow(ASFW_ANY)` before sending, so that the taking process may come to the front. If Windows still refuses, the pull request says so and the fallback is a click on the other window.

- [ ] **Step 1: Build and run on the development machine**: two windows appear side by side; F1 moves the mouse capture from one to the other. (Linux only; the Windows behaviour is the owner's to see.)
- [ ] **Step 2: Commit**: `git commit -m "The test match: two client processes side by side, F1 hands over the controls"`

### Task 10: The play command

**Files:**
- Create: `tools/play.ps1`

**Interfaces:**
- `play.ps1 <pull-request>`: the same lookup as `cluster.sh` with `gh` (logged in with the owner's read-only token); downloads `client-windows` into `$env:LOCALAPPDATA\Gametest\<sha>` (once); starts `Gametest.exe` there. A message in words when `gh` is missing, not logged in, or the pull request has no successful run.
- The owner's one-time line that installs it is written in the pull request's description: it fetches `tools/play.ps1` from the pull request's branch with `gh api … -H "Accept: application/vnd.github.raw"` into `$HOME\play.ps1`, and adds a `play` function to the PowerShell profile that calls it.

- [ ] **Step 1: Check the script parses** with `pwsh -NoProfile -Command "[System.Management.Automation.Language.Parser]::ParseFile('tools/play.ps1',[ref]$null,[ref]$null)"` if `pwsh` is installed; otherwise say so in the pull request.
- [ ] **Step 2: Commit**: `git commit -m "The play command: CI's Windows client of a pull request"`

### Task 11: CI: the client, the cluster and the smoke run (locked path; waits for the owner's yes)

**Files:**
- Modify: `.github/workflows/ci.yml`

**Interfaces:**
- Consumes: `tools/publish-cluster.sh` (Task 7), `client/export_presets.cfg` (Task 8), the `--smoke` flag (Task 8).
- Every job that builds sets `GametestCommit: ${{ github.event.pull_request.head.sha || github.sha }}` and `GametestPullRequest: ${{ github.event.pull_request.number }}` in its environment.
- New jobs, all added to `judges`' `needs`:
  - `client`: installs Godot 4.7.1 .NET and its export templates (from `godotengine/godot-builds` release `4.7.1-stable`, cached by version), exports the preset `Windows`, uploads `client-windows`.
  - `cluster`: runs `tools/publish-cluster.sh out/cluster`, uploads `cluster-linux`.
  - `smoke`: needs `cluster`; downloads `cluster-linux`, `docker compose up -d`, installs Godot, builds the client, runs `godot --headless --path client -- --smoke --address=127.0.0.1`, then fails unless that exited 0, `docker compose logs cellserver` contains `client joined`, and `docker compose ps --status running` lists all three services; prints the three services' logs; `docker compose down`.
- `build` and `sonarqube` keep their names; the solution now includes the servers and the client.

- [ ] **Step 1: Ask the owner** in the conversation for a yes to this change to `ci.yml`, showing the jobs above. Without it, stop here.
- [ ] **Step 2: Write the change** (the file tools are denied `.github/`; with the owner's yes, through the shell).
- [ ] **Step 3: Validate the file**: `python3 -c "import yaml; yaml.safe_load(open('.github/workflows/ci.yml'))"` → no error.
- [ ] **Step 4: Commit**: `git commit -m "CI: the Windows client, the Linux cluster and the smoke run"`

### Task 12: The pull request

- [ ] **Step 1: Push the branch and open the pull request into `main`** with a description that holds: what the owner plays and how (the sentence); the one-time setup on both machines (the read-only token: on GitHub, *Settings → Developer settings → Fine-grained tokens*, repository `Gametest` only, permissions *Contents: Read* and *Actions: Read*; `winget install GitHub.cli`; `gh auth login --with-token`; the `play` line; on the development machine `sudo ufw allow from 192.168.50.0/24 to any port 7777 proto udp`); that *locked paths* is red because of `ci.yml`, expected; what the AI could not try (the Windows focus handoff, the Windows firewall prompt, discovery across the two machines).
- [ ] **Step 2: Wait for CI** and report each check by name; every check but *locked paths* green before the owner is asked to play.
