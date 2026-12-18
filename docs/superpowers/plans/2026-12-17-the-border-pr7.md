# The border, pull request 7: the full form Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The full form of concept 16.1 runs: three cell servers that meet at one corner, every module of the service
host as a program of its own, and bots walking round the corner, checked by the same bot check as the small cluster.

**Architecture:** The partition gains a three-server layout (`corner` in a preset); the bot gains a walk round that
corner; the service host gains `MODULES`, which picks the modules one program runs; a second compose file
(`cluster/compose.full.yml`) starts the full form; `tools/bot-check.sh` and `tools/cluster.sh` take `FORM=full`.
The weekly scheduled workflow is **not** built here: it lives in `.github/`, a locked path, and is drafted in the pull
request's description for the owner's yes.

**Tech Stack:** .NET 10 (strict build), xUnit tests in `tests/Gametest.Rules.Tests`, NATS.Net, Npgsql, Docker Compose.

**Spec:** `docs/superpowers/specs/2026-12-17-the-border-design.md` (approved 17 December 2026), goal 1 (the full
form), goal 12 and pull request 7 of "Order of pull requests"; concept `docs/game-concept.md` 16.1 ("three cell
servers give a corner where three meet").

## Global Constraints

- The build: `dotnet build -c Release -warnaserror -p:TreatWarningsAsErrors=true -p:EnableNETAnalyzers=true -p:AnalysisLevel=latest-recommended -p:EnforceCodeStyleInBuild=true`; nothing silenced, no `#pragma`, no `[SuppressMessage]`, no edits to `.editorconfig`, `*.globalconfig` or `Directory.Build.*`.
- No file under a locked path is touched: `.github/`, `.claude/`, `CLAUDE.md`, `docs/ai-handover.md`, `docs/first-day.md`, `sentences/`, `baselines/`, `measures/`, `recipes/`, `look/`, `proportions/`, `bank/`, `thresholds/`, `.editorconfig`, `*.globalconfig`, `Directory.Build.*`.
- New C# logic lives in `src/Gametest.Rules` and is tested in `tests/Gametest.Rules.Tests` (SonarQube: new-code coverage at least 80 %). The coverage-excluded files (`Program.cs` of each program, `WorldHost.cs`, `ServiceEndpoints.cs`) only wire.
- Test names use the existing style in `tests/Gametest.Rules.Tests` (no underscores: CA1707 is on).
- The default behaviour is unchanged: a preset without `corner`, a service host without `MODULES`, a bot without `--walk`, `tools/cluster.sh` and `tools/bot-check.sh` without `FORM` all do exactly what they do on `main` today.
- Live runs on the development machine only on Compose copies on their own bridge network, never the host network, and only containers this work started are stopped.
- Documents, code, comments and commit messages in English. Commits end with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. A player standing exactly on the corner point (x = 0, z = 0) or on either border line: one owner, the same one every time, and the inertia band still holds at a three-way corner (no flapping between three owners).
2. A shadow near the corner: a server sees both other servers as neighbours within `ShadowRangeCm`, not just one.
3. The fall of one of three servers: its cells go to one live server only (the one with the fewest cells), and the third server is untouched; the bot check's three counts stay zero.
4. `MODULES` with an unknown name, an empty item (`world,,economy`), a duplicate, or spaces: a clear refusal at start, exit 1, never a program that silently runs nothing.
5. The full form with `world` in one program and the services in others: the roll call and every service's one call still answer over NATS (the strangers rule holds across programs).

---

### Task 1: The corner: three cell servers in the partition and the preset

**Files:**
- Modify: `src/Gametest.Rules/Partition.cs` (add `CornerAt`)
- Modify: `src/Gametest.Rules/Preset.cs` (read `corner`)
- Create: `cluster/presets/three-corner.json`
- Test: `tests/Gametest.Rules.Tests/` (new `PartitionCornerTests.cs`, and additions to the preset, registry and cell-manager tests where those files already live)

**Interfaces:**
- Produces: `public static Partition Partition.CornerAt(int xCm, int zCm, int west, int southEast, int northEast)` — cells of 2 km, -5..4 on both axes, like `SplitAtX`: a cell with `x < xCm/CellSizeCm` is `west`; otherwise `z < zCm/CellSizeCm` is `southEast`, else `northEast`. Default owner `west`. Throws `InvalidDataException` when `xCm` or `zCm` is not a multiple of `CellSizeCm`, or when the three servers are not three different positive numbers.
- Produces: preset key `"corner": { "xCm": 0, "zCm": 0, "west": 1, "southEast": 2, "northEast": 3 }`. A preset with both `border` and `corner` is refused with `InvalidDataException`.
- Produces: `cluster/presets/three-corner.json`: name `three-corner`, places `(-500, 500, heading 9000)` and `(500, -500, heading -9000)`, the corner above, `"showBorder": true`.

- [ ] **Step 1: Write the failing tests.** `CornerAtOwnsEachQuadrant` (points (-1000,-1000)→1, (-1000,1000)→1, (1000,-1000)→2, (1000,1000)→3); `CornerPointHasOneOwner` (`OwnerOf(0,0)` is 3, the same on repeated calls); `CornerServersAreAllThree` (`Servers` is {1,2,3}); `CornerBordersMeetAtThePoint` (`Borders()` has a segment along x = 0 and one along z = 0 east of x = 0, and none along z = 0 west of x = 0); `NearTheCornerBothOthersAreNeighbours` (`NeighboursWithin(1, -100, 100, ShadowRangeCm)` holds 3 and 2... assert the set for each of the three owners standing 1 m from the corner); `InertiaHoldsAtTheCorner` (`OwnerWithInertia(current, x, z)` keeps the current owner within `InertiaCm` of either line, for each of the three); `EachCornerServerIsContiguous`; `CornerOffACellEdgeIsRefused`; `CornerWithARepeatedServerIsRefused`; `PresetReadsTheCorner` (parses `three-corner.json`'s text); `PresetWithBorderAndCornerIsRefused`; `ReplaceSilentAmongThreeGivesToOneSurvivor` (server 1 silent → its cells go to the live server with fewest cells; the other keeps its cells and fence); `CellManagerMovesBetweenThree` (server 1 over its ceiling moves an edge leaf to a neighbour, and every server stays contiguous).
- [ ] **Step 2: Run them, see them fail.** `dotnet test tests/Gametest.Rules.Tests -c Release --filter "FullyQualifiedName~Corner|FullyQualifiedName~AmongThree|FullyQualifiedName~BetweenThree"`; expected: compile errors for `CornerAt`, or failures.
- [ ] **Step 3: Implement `CornerAt` and the preset key.** If a Registry or CellManager test fails because they assume two servers, fix the assumption there with the smallest change; say so in the report.
- [ ] **Step 4: Run the whole test project and the strict build;** both pass.
- [ ] **Step 5: Commit:** "Three cell servers can meet at a corner, and a preset can say where".

### Task 2: The bots walk round the corner

**Files:**
- Modify: `src/Gametest.Rules/BotCheck/BotWalk.cs`, `src/Gametest.Rules/BotCheck/BotOptions.cs`
- Modify: `src/Gametest.Bot/Program.cs` (wiring only)
- Test: the existing `BotWalk` and `BotOptions` test files

**Interfaces:**
- Consumes: nothing from Task 1 in code; the corner is at (0, 0).
- Produces: `WalkPattern.Round` — a square loop with corners (-3000,-3000), (3000,-3000), (3000,3000), (-3000,3000) cm, walked counter-clockwise from its nearest corner, along x or z only, at `SpeedCmPerSecond`. Bots are offset along the loop by `(index * 53) % 41` metres so they do not walk in one file.
- Produces: `public static WalkPattern BotWalk.PatternOf(int index, int count, Walk walk)` with `public enum Walk { Border, Corner }`: with `Border` the existing result; with `Corner` the first four fifths `Crowd` (they crowd server 1, west), the rest `Round`. The existing two-argument `PatternOf` stays and means `Border`.
- Produces: `BotOptions.Walk` (`Walk`, default `Border`), from `--walk border|corner`; any other value makes `Parse` return null. `Usage` gains `[--walk border|corner]`.

- [ ] **Step 1: Failing tests.** `RoundCrossesAllThreeBorders` (over one lap, the walked points fall in all four quadrants); `RoundStepsAreNoLongerThanTheClients` (consecutive 50 ms states differ by at most `SpeedCmPerSecond / 20` + 1 cm, along one axis); `RoundBotsAreSpreadAlongTheLoop`; `PatternOfCornerCrowdsFourFifths`; `PatternOfWithoutWalkIsUnchanged`; `WalkFlagIsRead` (`--walk corner` → `Corner`; missing → `Border`); `UnknownWalkIsRefused` (`--walk diagonal` → null).
- [ ] **Step 2: See them fail.**
- [ ] **Step 3: Implement;** `Program.cs` passes `options.Walk` to `PatternOf`.
- [ ] **Step 4: Whole test project and strict build pass.**
- [ ] **Step 5: Commit:** "The bots can walk round the corner where three cell servers meet".

### Task 3: One program per module: `MODULES`

**Files:**
- Create: `src/Gametest.Rules/Services/ModuleSelection.cs`
- Modify: `src/Gametest.ServiceHost/Program.cs` (wiring only), and `ServiceModules.cs` only if a name list is needed
- Test: new `ModuleSelectionTests.cs`

**Interfaces:**
- Produces: `public sealed record ModuleSelection(bool World, IReadOnlyList<IServiceModule> Services)` with `public static ModuleSelection Parse(string? text, IReadOnlyList<IServiceModule> all, out string? refusal)`. Null or empty text: `World = true` and every module (today's behaviour). Otherwise a comma-separated list of names; `world` selects the world module, any other item must equal an `IServiceModule.Name` of `all` exactly (case-sensitive, trimmed of spaces). An unknown name, an empty item or a duplicate gives `refusal` = one line naming the bad item and listing the known names, and returns null... (choose the signature: a result with `Refusal` is equally fine; keep it testable without a network).
- The service host prints one line at start naming what it runs, e.g. `service host runs: world, economy`; on a refusal it prints the refusal and exits 1. It connects to PostgreSQL and reads the preset only when `World` is selected.

- [ ] **Step 1: Failing tests:** `NoModulesMeansEverything`; `WorldAlone`; `OneServiceAlone` (by the real name of one of `ServiceModules.All` — read the names from the modules, do not hard-code a guess); `SpacesAreTrimmed`; `UnknownNameIsRefusedWithTheKnownNames`; `EmptyItemIsRefused`; `DuplicateIsRefused`.
- [ ] **Step 2: See them fail.** **Step 3: Implement; wire `Program.cs`** (if `RollCall` or the strangers test assumes every module in one program, keep it true for the default, and say in the report how the roll call behaves when modules are split).
- [ ] **Step 4: Whole test project and strict build pass.** **Step 5: Commit:** "The service host runs the modules MODULES names, so each can be a program of its own".

### Task 4: The full form: the second compose file, and `FORM=full`

**Files:**
- Create: `cluster/compose.full.yml`
- Modify: `tools/publish-cluster.sh` (copy `compose.full.yml` beside `compose.yml`), `tools/cluster.sh`, `tools/bot-check.sh`

**Interfaces:**
- Consumes: Task 1's preset `three-corner`, Task 2's `--walk corner`, Task 3's `MODULES` and its start line.
- `compose.full.yml`: the same services, network mode, images and settings as `compose.yml`, except: three cell servers (`cellserver-1..3`, `CELL_SERVER_ID` 1..3); instead of one `servicehost`, one service per module, each `MODULES=<name>` (`world` gets `PRESET` and `REGISTRY`; the others neither), named `module-<name>`; the default preset `three-corner`. A comment at its top says what it is (concept 16.1, the weekly full form).
- `tools/cluster.sh`: `FORM=full tools/cluster.sh <pr> [preset]` uses `compose.full.yml` and defaults the preset to `three-corner`; `FORM` other than empty/`small`/`full` is refused like a bad `SHADOWS`; the "start it again" line repeats `FORM=full`. A cached build without `compose.full.yml` (an older pull request) is refused with a clear line.
- `tools/bot-check.sh`: `FORM=full` uses `compose.full.yml`, waits for three `registered` lines in the world module's log (service `module-world`), starts the bots with `--walk corner`, and prints `bot check: the full form` first. Everything else (freezing `cellserver-1`, the verdict, the floors file read from `thresholds/`) is the same code path. Without `FORM` the script behaves byte-for-byte as before.

- [ ] **Step 1:** Write the files. `bash -n` both scripts; `docker compose -f cluster/compose.full.yml config -q` passes.
- [ ] **Step 2: Publish and run the full form isolated.** `tools/publish-cluster.sh <scratch>/full-out`; make a copy of its compose files on a bridge network of its own (as earlier live runs did: each service `networks: [isolated]`, NATS/PostgreSQL addresses through the environment the programs already read), run `FORM=full tools/bot-check.sh` against it with `BOT_CHECK_GATEWAY`/`BOT_CHECK_REGISTRY` as before. Expected: three servers registered, the bot check green, twice 0, nowhere 0, stale 0, hand-overs over the floor. Record the printout in the report. Then the same for the small form (no `FORM`), to show it is unchanged. Take every container down afterwards.
- [ ] **Step 3: Commit:** "The full form: three cell servers and every module as a program of its own".

---

**Not in this plan (for the owner's yes, in the pull request's description):** the weekly scheduled workflow in
`.github/workflows/` that runs `FORM=full tools/bot-check.sh` and the standing faults, and prints *caught N of N*; and
the small `ci.yml` change that puts `botcheck` under `judges`.
