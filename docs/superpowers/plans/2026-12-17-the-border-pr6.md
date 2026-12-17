# The border, pull request 6: the `bots` command and measurements 4, 6 and 7 — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The owner types `bots <n> <count>` on the target machine. It fetches pull request `<n>`'s Windows bot build and finds the cluster on the home network the way the client does. It sends `<count>` bots walking, and at the end prints measurements 4 (hand-over), 6 (from a fall to playable) and 7 (shadows). A switch sends the cell servers' shadows over a direct connection instead of NATS, so measurement 7 can compare the two.

**Architecture:**
- **What the bots measure is pure code in the rule library** (`BotMeasures`), fed only by what a client receives. It is tested without a network. All bots of one run share one process and so one clock (design, call 4).
  - Measurement 4: the longest gap in world states around each hand-over.
  - Measurement 6: every gap longer than a second.
  - Measurement 7: the time from a bot sending a state until another bot sees exactly that state, kept apart for watchers on the same cell server and across the border.
- **The bot program** gains LAN discovery (the client's `Discovery` file, linked like `Connection`), an optional address and report, and the measurement lines. Its arguments are parsed by pure `BotOptions` in the rule library.
- **`tools/bots.ps1`** is `play.ps1`'s twin: it fetches the artifact `bot-windows` and runs `Gametest.Bot.exe` in the console.
- **The direct shadow path** is a UDP socket per cell server on 127.0.0.1, port 7800 + its number. It is chosen by `SHADOWS=direct` and is there only for measurement 7 (design, "How shadows travel"). The shadows keep their message and their fencing check; only the carrier changes.

**Tech Stack:** .NET 10, LiteNetLib 2.1.5, MessagePack 4.1.1, NATS.Net 3.4.1, `System.Net.Sockets.UdpClient`, Docker Compose, PowerShell 5.1/7. No new component.

**Spec:** `docs/superpowers/specs/2026-12-17-the-border-design.md`, approved by the owner on 17 December 2026. The parts that apply:
- goal 11;
- "The `bots` command";
- "Approaches: how shadows travel";
- "Calls the AI made", items 2 and 4;
- "Order of pull requests", item 6.

**Stacking:** branch `border/pr6` from `border/pr5` (#21). The pull request's base is `border/pr5`.

## Global Constraints

- **Hand-over 7.1:** a bot is a player and nothing more. It sends only what a client can send, and it has no channel a player lacks. The measurements use only what a bot receives.
- **Design, call 4:** "The `bots` command measures only what a client can see, so no new channel into the cluster is built."
- **Design, "How shadows travel":** "A direct connection is added behind a switch only for the measurement, and the loser is removed afterwards." The default stays NATS.
- **`ci.yml` changes in this pull request** (the owner's yes is asked for when this plan is approved):
  - a new job `bot` that publishes the bot for Windows and uploads it as the artifact `bot-windows`, added to `judges`' `needs`;
  - its line in the header comment;
  - the coverage exclusion gains `src/Gametest.CellServer/DirectShadows.cs`, the socket code, which needs two live processes.

  At most three fix pushes, and the owner is told of every push. The controller makes these edits; no implementer touches `.github/`.
- **Strict build.** Warnings are errors, the analyzers are latest-recommended, nothing is silenced, and CA1707 forbids underscores in test names.
- **The bot check stays as it is.** `tools/bot-check.sh` passes `--address` and `--report` and must stay green on a local run.
- **The owner's cluster** (containers named `5e395c7…`) is never touched. Live runs use their own compose project.

## Decisions this plan makes (left to the builder by the design)

| What | Value |
|---|---|
| Command | `bots <pull-request> <count> [seconds]`. The default is 90 s; the count is 1 to 200. |
| Artifact | `bot-windows`: `dotnet publish src/Gametest.Bot/Gametest.Bot.csproj -c Release -r win-x64 --self-contained -o out/bot-windows`, with `Gametest.Bot.exe`. It is self-contained, so the target machine needs no .NET. |
| Cache | `$env:LOCALAPPDATA\Gametest\bot-<sha>` |
| Finding the cluster | When `--address` is not given: the client's `Discovery` broadcasts, again each second, for at most 5 s. On a reply the bot prints `bots: found the cluster at <ip>, commit <7>` and, when the commit differs from its own, `bots: the cluster runs commit <7>, these bots commit <7>`. Without a reply it prints `bots: no cluster answered on the home network within 5 s; start it with tools/cluster.sh, or give --address` and exits 2. |
| Polling | Every 10 ms, which is also the measurements' resolution (was 50 ms). Bots still send every 100 ms. |
| Hand-over window | 1 s each side of a counted hand-over (BotTally's rule: the server changes while the borders stay). |
| Fall gap | A gap longer than 1 s between two world states a bot receives. |
| Sighting | A watcher's world state lists another bot with exactly a state that bot sent in the last 5 s. The delay runs from the latest such send at or before the receipt. It is "across the border" when the two bots' last `TestInfo.CellServer` differ, "same server" when they are equal, and not counted when either is unknown. |
| Figures | Nearest-rank percentiles: the p-th is the element at index ⌈p·n⌉ − 1 of the sorted list. Milliseconds, rounded down. |
| Shadow switch | The environment variable `SHADOWS`: unset or `nats` gives NATS, and `direct` gives UDP on 127.0.0.1:(7800 + server). Any other value: the cell server prints `SHADOWS must be nats or direct, but it is '<value>'` and exits 1. Compose passes `SHADOWS: ${SHADOWS:-nats}` to both cell servers, and `cluster.sh` prints `shadows travel through <value>`. The owner starts the direct form with `SHADOWS=direct tools/cluster.sh <n>`. |

### The measurement lines (exact copy)

```
measurement 4, hand-over: <n> hand-overs; longest gap in world states: median <a> ms, 95th percentile <b> ms, longest <c> ms
measurement 4, hand-over: no hand-overs
measurement 6, from a fall to playable: <n> gaps over 1 s; median <a> ms, longest <c> ms
measurement 6, from a fall to playable: no bot went more than 1 s without world states
measurement 7, shadows: across the border <n> sightings, median <a> ms, 95th percentile <b> ms; on the same server <m> sightings, median <d> ms, 95th percentile <e> ms
```

When either sighting list is empty, its half reads `across the border no sightings` or `on the same server no sightings`.

## Review Focus

1. **The target machine finds no cluster** (broadcast blocked, or the cluster is not started). A clear sentence, exit 2, and `--address` still works. Test: `BotOptions` with and without `--address` (Task 1). The message is exact copy from the table.
2. **A cell server is frozen during a `bots` run** (measurement 6). The bots are not lost, and the fall gap is printed. Test: `BotMeasures` with a 9 s gap (Task 1). Live: Task 2, step 5.
3. **A run with nothing to measure**: no hand-overs, no fall, no sightings. Each line says so, with no division by zero. Test: `LinesOfAnEmptyRunSayNone` (Task 1).
4. **A direct shadow from a replaced server**: refused by the same fencing check as on NATS, because the datagram is the same `ShadowCopies` and goes through the same inbox case. Test: none new (the check is `CellHost`'s, already excluded). Task 3's live run covers it, and the reviewer checks that the inbox case is shared.
5. **`SHADOWS` set to nonsense**: the cell server refuses with a sentence and does not fall back silently. Test: `ShadowRoute.Parse` (Task 3).

---

### Task 1: What the bots measure, and their options (rule library)

**Files:**
- Create: `src/Gametest.Rules/BotCheck/BotMeasures.cs`, `src/Gametest.Rules/BotCheck/BotOptions.cs`
- Modify: `src/Gametest.Rules/BotCheck/BotTally.cs` (an optional `BotMeasures`, and `Player`)
- Test: `tests/Gametest.Rules.Tests/BotCheck/BotMeasuresTests.cs`, `BotOptionsTests.cs`, and additions to `BotTallyTests.cs`

**Interfaces:**
- Produces:
  - `public sealed record BotOptions(IPAddress? Address, int Count, int Seconds, string? Report)` with:
    - `public const string Usage = "usage: Gametest.Bot [--address <ip>] --count <n> --seconds <s> [--report <path>]"`;
    - `public static BotOptions? Parse(IReadOnlyList<string> args)`. It returns null for an odd number of arguments, an unknown flag, a repeated flag, a bad IP address, a count outside 1 to 200, seconds that are not a positive whole number, or an empty report path.
  - `public sealed class BotMeasures`, with:
    - `HandOverWindow = 1 s`, `FallGap = 1 s` and `SentMemory = 5 s`, each a `public static readonly TimeSpan`;
    - `void Sent(int player, State state, DateTimeOffset at)`;
    - `void OnServer(int player, int server)`;
    - `void HandOver(int player, DateTimeOffset at)`;
    - `void Received(int watcher, WorldState state, DateTimeOffset at)`;
    - the samples `IReadOnlyList<TimeSpan> HandOverGaps()`, `FallGaps()`, `AcrossSightings()` and `SameServerSightings()`;
    - `IReadOnlyList<string> Lines()`, which gives the three measurement lines, in order.
  - `BotTally(int index, WalkPattern pattern, DateTimeOffset startedAt, BotMeasures? measures = null)` and `public int Player` (0 before the `Welcome`). On each message, `Take` feeds `measures`:
    - a `WorldState` calls `Received`;
    - a `TestInfo` calls `OnServer`, and also `HandOver` when it counts one.

    `Next` calls `Sent` with the state it returns.

- [ ] **Step 1: Write the failing tests.** Times are built from one `DateTimeOffset t0`. `ws(...)` stands for `new WorldState(turn, [...])`.
  - `HandOverGapIsTheLongestGapWithinASecondOfIt`. Player 1 receives world states at t0 + 0, 100, 200, 450, 550 and 650 ms, with a hand-over at 300 ms. `HandOverGaps()` is `[250 ms]`.
  - `GapsOutsideTheWindowAreNotTheHandOvers`. Receipts at 0 and 3000 ms, with a hand-over at 1500 ms; the gap ends 1500 ms after it. `HandOverGaps()` is `[]` and `FallGaps()` is `[3000 ms]`.
  - `AFrozenServerGivesAFallGap`. Receipts at 0, 100 and 9100 ms. `FallGaps()` is `[9000 ms]`. A gap of exactly 1000 ms is not a fall gap.
  - `ASightingAcrossTheBorderIsTimedFromTheLatestMatchingSend`:
    - `Sent(2, s, t0)`, then `Sent(2, s2, t0 + 100 ms)`, then `Sent(2, s, t0 + 200 ms)`;
    - `OnServer(1, 1)` and `OnServer(2, 2)`;
    - `Received(1, ws(Other(2, s)), t0 + 330 ms)`.

    `AcrossSightings()` is `[130 ms]` and `SameServerSightings()` is `[]`.
  - `SightingsOnTheSameServerAreKeptApart`: as above with `OnServer(2, 1)`, giving `SameServerSightings()` `[130 ms]`.
  - `ASightingIsNotCountedWhenAServerIsUnknownOrTheSendIsTooOld`. No `OnServer` for player 2 gives no sample. A send 6 s before the receipt gives no sample. A state never sent gives no sample.
  - `LinesGiveTheFigures`: three hand-over gaps of 100, 200 and 300 ms; one fall gap of 9000 ms; across sightings 10, 20, …, 200 ms (20 of them); one same-server sighting of 50 ms. The lines equal, exactly:
    - `measurement 4, hand-over: 3 hand-overs; longest gap in world states: median 200 ms, 95th percentile 300 ms, longest 300 ms`
    - `measurement 6, from a fall to playable: 1 gaps over 1 s; median 9000 ms, longest 9000 ms`
    - `measurement 7, shadows: across the border 20 sightings, median 100 ms, 95th percentile 190 ms; on the same server 1 sightings, median 50 ms, 95th percentile 50 ms`
  - `LinesOfAnEmptyRunSayNone`: the three "no …" forms from the plan's exact copy.
  - BotTally additions:
    - `TakeFeedsTheMeasures`. A `Welcome`, a `TestInfo(1, b)`, a `WorldState`, then `TestInfo(2, b)` with the same borders give one hand-over sample and the server known.
    - `NextRecordsTheSentState`. A bot whose state was seen by another gives a sighting.
    - `PlayerIsZeroBeforeTheWelcome`.
  - BotOptions:
    - `ParsesTheCheckForm`: `--address 127.0.0.1 --count 30 --seconds 60 --report r`.
    - `ParsesTheCommandForm`: `--count 40 --seconds 90` gives a null address and a null report.
    - `RefusesBadArguments`, a theory over: odd count; `--count 0`; `--count 201`; `--seconds -1`; `--speed 3`; `--count 3 --count 4`; `--address nowhere`; `--report ""`.
- [ ] **Step 2: Run** `dotnet test tests/Gametest.Rules.Tests --filter "FullyQualifiedName~BotMeasures|FullyQualifiedName~BotOptions|FullyQualifiedName~BotTally"`. Expected: the build fails, because the types do not exist.
- [ ] **Step 3: Implement the two types and the BotTally changes.**
  - Per bot, keep the receipt times and the hand-over times. Compute the hand-over gaps in `HandOverGaps()`: for each hand-over at h, take the longest gap whose receipt lies in [h − 1 s, h + 1 s], and none if none.
  - Prune each bot's sent states older than `SentMemory` when it sends.
  - Percentiles and rounding follow the decisions table.
- [ ] **Step 4: Run** the same filter, then the whole suite with `dotnet build -c Release -warnaserror` and `dotnet test`. Expected: all pass, 0 warnings.
- [ ] **Step 5: Commit:** "The bots measure hand-over gaps, fall gaps and sightings from what they receive".

### Task 2: The bot finds the cluster and prints the measurements; the `bots` command

**Files:**
- Modify: `src/Gametest.Bot/Program.cs`, `src/Gametest.Bot/Gametest.Bot.csproj` (link `..\..\client\Net\Discovery.cs` as `Net\Discovery.cs`)
- Create: `tools/bots.ps1`

**Interfaces:**
- Consumes: `BotOptions`, `BotMeasures`, and the new `BotTally` constructor (Task 1); `Discovery` (client).
- Produces: `Gametest.Bot` with the usage of `BotOptions.Usage`. It prints `BotMeasures.Lines()` after the `bots: … welcomed …` line, on every run, so the bot check's log shows them too. The report is written only when `--report` is given. Exit codes:
  - 0 for a good run;
  - 1 when `BotTally.FailureOf` names a failure, or the run is stopped;
  - 2 for bad arguments or no cluster found.

- [ ] **Step 1: Program.cs.**
  - Parse with `BotOptions.Parse`; on null, print the usage and exit 2.
  - Find the cluster with `Discovery` when there is no address, using the exact lines from the decisions table, and compare against `BuildInfo.Read(typeof(BotTally).Assembly)`. That is the bot's stamp, which `build/Commit.props` gives every assembly of the build.
  - Make one `BotMeasures` for the run and pass it to every `BotTally`.
  - Poll every 10 ms.
  - Program.cs stays the only file in `src/Gametest.Bot`, apart from the linked files.
- [ ] **Step 2: `tools/bots.ps1 <pull-request> <count> [seconds]`.**
  - Copy `play.ps1`'s structure and its messages, adapted:
    - the artifact is `bot-windows`;
    - the cache is `bot-<sha>`;
    - it checks for `Gametest.Bot.exe` (otherwise: "…has no Gametest.Bot.exe, so it is not a bot build").
  - Validate the count (1 to 200) and the seconds (default 90, a positive whole number) with sentences.
  - Print `bots of pull request #<n>, commit <7>`, then run `& $exe --count $Count --seconds $Seconds` in the same console, and exit with its exit code.
  - The comment at the top says it works in Windows PowerShell 5.1 and PowerShell 7.
  - Check it parses with `pwsh -NoProfile -Command "[System.Management.Automation.Language.Parser]::ParseFile('tools/bots.ps1',[ref]$null,[ref]$errors); $errors"`, if `pwsh` exists; otherwise say so in the report.
- [ ] **Step 3: Windows publish.** Run `dotnet publish src/Gametest.Bot/Gametest.Bot.csproj -c Release -r win-x64 --self-contained -o <scratch>/bot-windows`. Expected: `Gametest.Bot.exe` is there, with no warning.
- [ ] **Step 4: Strict build and all tests.** Expected: 0 warnings, all pass.
- [ ] **Step 5: Live checks**, in its own compose project and on ports other than the owner's cluster.
  - Run `tools/publish-cluster.sh` and then `tools/bot-check.sh` once. Expected: green, with the three measurement lines in its output.
  - Then start the published cluster by hand and run `dotnet out/bot/Gametest.Bot.dll --count 10 --seconds 40` with no address. Discovery finds it, and the lines print.
  - During that run, freeze `cellserver-1` with `docker compose pause` for 8 s at about 15 s. Expected: measurement 6 shows gaps near 8000 ms or more.
  - If broadcast does not reach the cluster on this machine, use `--address` and say so in the report.
- [ ] **Step 6: Commit:** "The bot finds the cluster like the client and prints measurements 4, 6 and 7; tools/bots.ps1 runs it on the target machine".

### Task 3: The direct shadow path, behind `SHADOWS`

**Files:**
- Create: `src/Gametest.Rules/ShadowRoute.cs`, `src/Gametest.CellServer/DirectShadows.cs`
- Modify:
  - `src/Gametest.CellServer/Program.cs` and `src/Gametest.CellServer/CellHost.cs` (`CastShadows`, and the inbox's `internal void PostShadows(byte[] data)`);
  - `cluster/compose.yml`;
  - `tools/cluster.sh`.
- Test: `tests/Gametest.Rules.Tests/ShadowRouteTests.cs`

**Interfaces:**
- Produces:
  - `public enum ShadowRoute { Nats, Direct }` and `public static class ShadowRoutes` with:
    - `bool TryParse(string? value, out ShadowRoute route)`: null, empty and `nats` give Nats; `direct` gives Direct; anything else, matched case-sensitively, is false;
    - `int PortOf(int server)`, which is 7800 + server and throws for a server ≤ 0;
    - `const int FirstPort = 7800`.
  - `internal sealed class DirectShadows : IAsyncDisposable` in the cell server:
    - `static DirectShadows Open(int server, Action<byte[]> received)` binds 127.0.0.1:`PortOf(server)`;
    - `void Send(int neighbour, byte[] data)` sends to 127.0.0.1:`PortOf(neighbour)`; a send that fails is logged once and the turn goes on;
    - `Task ListenAsync(CancellationToken)` is the receive loop, a part for the host's supervisor like `CellInbox.ListenAsync`.

- [ ] **Step 1: Write the failing tests:**
  - `TryParseKnowsTheTwoRoutes`: null, `""` and `"nats"` give Nats; `"direct"` gives Direct; `"Direct"`, `"udp"` and `" nats"` are false.
  - `PortOfIsFirstPortPlusTheServer`: 1 gives 7801, 2 gives 7802, and 0 throws.
- [ ] **Step 2: Run** them. Expected: the build fails.
- [ ] **Step 3: Implement `ShadowRoute`/`ShadowRoutes`, then the cell server's side:**
  - `Program.cs` reads `SHADOWS` and refuses a bad value with the exact sentence from the table.
  - It logs `cell server <n> sends its shadows through nats` or `cell server <n> sends its shadows direct, on udp 127.0.0.1:<port>`.
  - With Direct, `CastShadows` sends the same `ShadowCopies` bytes through `DirectShadows.Send` instead of NATS. Received datagrams go to the inbox through `PostShadows`, so they meet the same `IncomingKind.Shadows` case and its fencing check.
  - The NATS subscription stays either way.
  - `compose.yml` passes `SHADOWS: ${SHADOWS:-nats}` to both cell servers.
  - `cluster.sh` refuses a `SHADOWS` other than unset, `nats` or `direct` with `SHADOWS must be nats or direct, but it is '<value>'`, and prints `shadows travel through <value>` after the cluster line.
- [ ] **Step 4: Strict build and all tests.** Expected: 0 warnings, all pass.
- [ ] **Step 5: Live check**, in its own compose project. Publish, then start the cluster with `SHADOWS=direct` and run 10 bots for 40 s.
  - Expected: both cell servers log the direct line, the bots print a measurement 7 with sightings across the border, and no bot is lost.
  - Run the same once more without `SHADOWS`. Expected: the nats line, and measurement 7 printed.
  - Put both measurement 7 lines in the report. They are the AI's figures, not evidence.
- [ ] **Step 6: Commit:** "A switch sends the cell servers' shadows direct over UDP, for measurement 7".

### After the tasks (the controller)

- **`ci.yml`**, owner-approved, with the Edit tool:
  - the job `bot` after `client`, with the same checkout and setup-dotnet pins;
  - the step `Publish the bot for Windows`, which runs the command from the decisions table with `out/bot-windows`;
  - `upload-artifact` with `name: bot-windows`, `path: out/bot-windows/` and `if-no-files-found: error`;
  - `judges` needs `[build, sonarqube, client, bot, cluster, smoke]`;
  - a header line under the jobs under judges: `bot  the bot for Windows, uploaded as bot-windows (tools/bots.ps1 fetches it)`;
  - `,src/Gametest.CellServer/DirectShadows.cs` appended to the coverage exclusions.
- **The pull request's description:**
  - the owner's one-time install of `bots`, the twin of `play`'s: fetch `tools/bots.ps1` into `$HOME\bots.ps1` and add `function bots { & "$HOME\bots.ps1" @args }` to the profile;
  - how to take each measurement:
    - for measurement 6, run `tools/freeze-cell-server.sh <n> 1 10` on the development machine during a `bots` run;
    - for measurement 7, run `bots` once against `tools/cluster.sh <n>` and once against `SHADOWS=direct tools/cluster.sh <n>`;
  - a note that Windows may ask, on the first run, to let `Gametest.Bot.exe` through the firewall on private networks, as it did for the client.
