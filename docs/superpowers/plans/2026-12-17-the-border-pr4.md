# The border, pull request 4: the service skeleton — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The service host gets a skeleton of every other service of concept 16.2. Each skeleton is a module with a name, a NATS subject and an answer to one call. The service host calls every module over NATS at start and says that every service answered. A test holds the rule that modules speak only as strangers.

**Architecture:**
- **One project per module.** Each service is a class library of its own under `src/Gametest.Services.<Name>`.
  - A module project references only the rule library, so the compiler stops one module from reaching another's objects.
  - The test reads the project files and holds that rule.
- **The shared parts are in the rule library** (`Gametest.Rules.Services`):
  - the module contract and the one call (`hello`) with its two messages;
  - a narrow message-bus seam;
  - the `ServiceRunner`, which serves every module on its subject and holds the roll call.
  - All of it is tested with an in-memory bus that carries only bytes.
- **The service host carries it.**
  - It lists the nine modules and adapts the bus to NATS in about a dozen lines.
  - It runs the runner beside the world module under the `Supervisor` that already exists.
  - A module that does not answer stops the service host. The smoke run then sees that the service host is not running, with no CI change.

**Tech Stack:** .NET 10, NATS.Net 3.4.1, MessagePack 4.1.1. No new component.

**Spec:** `docs/superpowers/specs/2026-12-17-the-border-design.md`, approved by the owner on 17 December 2026. Read it with concept 16.1 ("The modules in the service host speak as strangers") and 16.2 (the table of services). The parts that apply:
- goal 8;
- the anti-goals "Shared memory between modules" and "Empty services that grow without a feature";
- the non-goal "The services' content";
- "Order of pull requests", item 4;
- "Left to the builder" (message layouts and NATS subject names).

**Stacking:** branch `border/pr4` from `border/pr3` (#19). The pull request's base is `border/pr3`.

## Global Constraints

- **Concept 16.1:** "The modules in the service host speak as strangers. They reach each other, and are reached by the cell servers, only through messages that can be sent over a wire: no shared objects, no shared memory, always waiting for a reply. A test holds the rule. Moving a module out to a program of its own is then a matter of changing where it is started."
- **The design's anti-goal:** "The skeleton of each service is a module with a name, a NATS subject and an answer to one call; anything more waits for the feature that needs it."
  - No ledger, contracts, structures, saving or accounts content.
  - No storage, no state and no timers in a module.
- **The nine services** (16.2, the world server excepted, as it already exists). The names and texts below are exact:

  | Project | Class | Name | Responsibility (16.2, shortened) |
  |---|---|---|---|
  | `Gametest.Services.NpcStrategy` | `NpcStrategyModule` | `npc-strategy` | `Factions, minor factions and NPC actors at large` |
  | `Gametest.Services.Economy` | `EconomyModule` | `economy` | `Every transfer of cells and goods, booked with source and sink` |
  | `Gametest.Services.Contracts` | `ContractsModule` | `contracts` | `Contracts, orders, bonds, shops' stock and regional trade` |
  | `Gametest.Services.Structures` | `StructuresModule` | `structures` | `Harvesters, farms, factories, power plants and leases` |
  | `Gametest.Services.Delta` | `DeltaModule` | `delta` | `Everything players have changed in the world` |
  | `Gametest.Services.Social` | `SocialModule` | `social` | `Guilds and their book, groups, mail and conversations` |
  | `Gametest.Services.Saving` | `SavingModule` | `saving` | `The only one that writes state and condition to storage` |
  | `Gametest.Services.Accounts` | `AccountsModule` | `accounts` | `Login, one character per account, the neural registration` |
  | `Gametest.Services.Shuttles` | `ShuttlesModule` | `shuttles` | `Moves a character and containers between two planets` |

  The namespace of each is its project name. The order above is the order of `ServiceModules.All` and of every log line.
- **Strict build.** Warnings are errors, the analyzers are latest-recommended, and nothing is silenced.
- **Same build settings as the other projects:** every new csproj copies the shape of `src/Gametest.Rules/Gametest.Rules.csproj`.
- **No `ci.yml` change in this pull request** (design, "Order of pull requests", item 4). No locked path is written, and nothing is added to the coverage exclusions.
- **Coverage.** Sonar's new-code coverage must stay at or above 80 % with no exclusion added. Only `NatsMessageBus.cs` and the lines added to `Program.cs` may go untested. Keep that file to the adapter alone.
- **The owner's cluster** (containers named `5e395c7…`) is never touched.

## Decisions this plan makes (left to the builder by the design)

| What | Value |
|---|---|
| The one call | `hello`. The request is `HelloRequest(string From)`; the reply is `HelloReply(string Service, string Responsibility)`. Both are `IInternalMessage` with MessagePack keys 0 and 1, valid when every string is non-empty. |
| Subject | `service.<name>.hello`, from `Subjects.ServiceHello(string name)`. The name must be lower-case letters and hyphens; anything else throws `ArgumentException`. |
| A bad request | Bytes that do not decode as a valid `HelloRequest` get no reply. The module keeps serving. |
| The seam | `IMessageBus` with `SubscribeAsync(subject)` (returns once the subscription is in place) and `AskAsync(subject, bytes, timeout)` (returns null on no reply). The runner owns every loop, so the NATS adapter holds no logic. |
| Roll call | It starts after all nine subscriptions are in place. Every service that has not answered is asked again once a second, each ask waiting at most 1 s, for up to **10 s**. The two figures are a `RollCallTiming(TimeSpan Every, TimeSpan Limit)` with those defaults, so that the tests run in a fraction of a second. |
| Log lines (exact) | `services listening: npc-strategy, economy, contracts, structures, delta, social, saving, accounts, shuttles`<br>`every service answered: npc-strategy, economy, contracts, structures, delta, social, saving, accounts, shuttles`<br>on failure (the `Supervisor`'s own wording around the runner's message): `the service host stops because a part of it failed: no answer within 10 s from <names, comma-space>` |
| A failed roll call | The runner part ends with an exception. The `Supervisor` then stops the whole service host with exit 1, as a failed world part already does. |
| The world module | Unchanged. It is not in the roll call, because it already answers `world.join` and `world.assignment`, which the smoke run uses. |
| Tests | They go in the existing `tests/Gametest.Rules.Tests`, which gains a project reference to `Gametest.ServiceHost` and so reaches the modules. There is one test project, as now. |

## Review Focus

1. **The roll call waits for the subscriptions.** A runner that asked before its own modules were listening would stop the service host at every start. (Task 1, `TheRollCallStartsOnlyAfterEveryModuleListens`)
2. **A bad message never stops a module.** Garbage bytes on a subject get no reply, and the next good `hello` is answered. (Task 1, `GarbageGetsNoReplyAndTheNextHelloIsAnswered`)
3. **NATS slow to come up at start.** A service that answers only on the third ask still counts. (Task 1, `AServiceThatAnswersLateStillCounts`)
4. **Stopping during the roll call is a clean stop.** Ctrl+C or SIGTERM in the first 10 s ends the service host with no "no answer" line and exit 0. (Task 1, `CancellingDuringTheRollCallIsNotAFailure`)
5. **Two modules on one subject** would answer each other's calls. They are refused before anything listens. (Task 1, `TwoModulesWithOneNameAreRefused`)

---

### Task 1: The module contract, the bus seam and the runner, in the rule library

**Files:**
- Create: `src/Gametest.Rules/Services/IServiceModule.cs`: `IServiceModule` and the abstract base `ServiceModule`.
- Create: `src/Gametest.Rules/Services/IMessageBus.cs`: `IMessageBus`, `IBusSubscription` and `BusRequest`.
- Create: `src/Gametest.Rules/Services/ServiceRunner.cs`.
- Create: `src/Gametest.Rules/Protocol/Services.cs`: `HelloRequest` and `HelloReply`.
- Modify: `src/Gametest.Rules/Protocol/Subjects.cs`: add `ServiceHello`.
- Test: `tests/Gametest.Rules.Tests/Services/MemoryMessageBus.cs`, a test helper.
- Test: `tests/Gametest.Rules.Tests/Services/ServiceRunnerTests.cs`.
- Test: `tests/Gametest.Rules.Tests/Protocol/SubjectsTests.cs`, a new case.

**Interfaces:**
- Produces, all in namespace `Gametest.Rules.Services` unless marked:

  ```csharp
  public interface IServiceModule
  {
      string Name { get; }
      string Responsibility { get; }
      string Subject { get; }                         // Subjects.ServiceHello(Name)
      byte[]? Answer(byte[] request);                 // null = no reply
  }
  public abstract class ServiceModule(string name, string responsibility) : IServiceModule;
  // Answer decodes with Codec.TryDecodeInternal<HelloRequest>; valid → EncodeInternal(new HelloReply(Name, Responsibility)); else null

  public sealed record BusRequest(byte[] Data, Func<byte[], CancellationToken, ValueTask> ReplyAsync);
  public interface IBusSubscription : IAsyncDisposable
  {
      IAsyncEnumerable<BusRequest> ReadAllAsync(CancellationToken cancellation);
  }
  public interface IMessageBus
  {
      Task<IBusSubscription> SubscribeAsync(string subject, CancellationToken cancellation);   // returns when listening
      Task<byte[]?> AskAsync(string subject, byte[] request, TimeSpan timeout, CancellationToken cancellation); // null: no reply in time, or no one listens
  }

  public sealed record RollCallTiming(TimeSpan Every, TimeSpan Limit) { public static RollCallTiming Default { get; } = new(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(10)); }
  public sealed class ServiceRunner(IMessageBus bus, IReadOnlyList<IServiceModule> modules, TextWriter log, RollCallTiming? timing = null)
  {
      public Task RunAsync(CancellationToken cancellation);
      // throws ArgumentException before subscribing when two modules share a Name;
      // subscribes all, logs "services listening: …", serves each subscription in its own loop,
      // holds the roll call (ask unanswered ones every timing.Every, each ask waiting at most timing.Every, until timing.Limit), logs "every service answered: …"
      // or throws InvalidOperationException("no answer within 10 s from a, b") (the figure is timing.Limit in whole seconds), which the Supervisor logs as "the service host stops because a part of it failed: <message>";
      // then serves until cancelled.
  }
  ```

  In namespace `Gametest.Rules.Protocol`:
  - `HelloRequest(string From)` and `HelloReply(string Service, string Responsibility)`;
  - `Subjects.ServiceHello(string name)`.

- [ ] **Step 1: Write the failing tests**
  - `MemoryMessageBus` is the test helper.
    - It copies every byte array it passes.
    - `AskAsync` returns null at once when no one listens on the subject, and null after the timeout when no reply comes.
    - It counts the asks per subject.
  - In `ServiceRunnerTests`:
    - `EveryModuleAnswersHelloThroughTheBus`: two test modules (`alpha`, `beta`, derived from `ServiceModule`). After `services listening: alpha, beta` and `every service answered: alpha, beta`, an ask on `service.alpha.hello` with an encoded `HelloRequest("test")` decodes to `HelloReply("alpha", <its responsibility>)`.
    - `TheRollCallStartsOnlyAfterEveryModuleListens`: the bus records the order of subscribes and asks. Every subscribe comes before the first ask.
    - `GarbageGetsNoReplyAndTheNextHelloIsAnswered`:
      - `[1, 2, 3]` and a `HelloRequest("")` each get null;
      - then a good hello gets a reply.
    - `AServiceThatAnswersLateStillCounts`: a module that returns null for its first two requests and answers the third, with `RollCallTiming(50 ms, 2 s)`. The roll call logs `every service answered: …`.
    - `AServiceThatNeverAnswersStopsTheRunner`: a module that always returns null, with `RollCallTiming(50 ms, 1 s)`. `RunAsync` throws `InvalidOperationException` with the message `no answer within 1 s from mute`, after 15 to 21 asks on `service.mute.hello`.
    - `TheDefaultRollCallIsOneSecondAndTenSeconds`: `RollCallTiming.Default` is (1 s, 10 s).
    - `CancellingDuringTheRollCallIsNotAFailure`: with `RollCallTiming(50 ms, 5 s)`, cancelling 300 ms into a roll call that would fail ends `RunAsync` with `OperationCanceledException`, which the `Supervisor` treats as a clean stop. No "no answer" line is logged.
    - `TwoModulesWithOneNameAreRefused`: two modules named `alpha`. `ArgumentException` is thrown, and no subscribe happens.
  - In `SubjectsTests`:
    - `ServiceHelloIsServiceNameHello`: `Subjects.ServiceHello("npc-strategy") == "service.npc-strategy.hello"`.
    - `""`, `"Economy"`, `"a.b"` and `"a*"` each throw `ArgumentException`.
- [ ] **Step 2: Run the tests and see them fail.**
  - Run: `dotnet test tests/Gametest.Rules.Tests -c Release --filter "FullyQualifiedName~ServiceRunner|FullyQualifiedName~SubjectsTests"`
  - Expected: a build failure, because the types do not exist.
- [ ] **Step 3: Implement the interfaces above.** No `async void`, and no fire-and-forget task: each subscription loop and the roll call are tasks that `RunAsync` awaits together.
- [ ] **Step 4: Run the tests, then the strict build and the full suite.**
  - Run: `dotnet build -c Release -warnaserror && dotnet test -c Release`
  - Expected: 0 warnings, and every test passes.
- [ ] **Step 5: Commit.** "The rule library gets the module contract, a bus seam and the runner that serves every module and holds the roll call."

### Task 2: The nine modules, the NATS adapter, the service host and the strangers test; the live check

**Files:**
- Create: `src/Gametest.Services.<Name>/Gametest.Services.<Name>.csproj` and `<Class>.cs`, for each of the nine services in Global Constraints.
- Modify: `Gametest.slnx`: add the nine under `/src/`.
- Create: `src/Gametest.ServiceHost/ServiceModules.cs`. It holds `public static class ServiceModules { public static IReadOnlyList<IServiceModule> All { get; } }`, in the order of the table. This is the only file of the service host that names a module.
- Create: `src/Gametest.ServiceHost/NatsMessageBus.cs`: `internal sealed class NatsMessageBus(INatsClient nats) : IMessageBus`, the adapter only.
- Modify: `src/Gametest.ServiceHost/Gametest.ServiceHost.csproj`: references to the nine.
- Modify: `src/Gametest.ServiceHost/Program.cs`. Run `host.RunAsync` and `new ServiceRunner(new NatsMessageBus(nats), ServiceModules.All, Console.Out, TimeProvider.System).RunAsync` as two parts of one `Supervisor.RunAsync("the service host", …)`.
  - The world part throws when `host.RunAsync` returns false.
  - The exit code is 0 only for a clean stop.
- Modify: `tests/Gametest.Rules.Tests/Gametest.Rules.Tests.csproj`: a project reference to `Gametest.ServiceHost`.
- Test: `tests/Gametest.Rules.Tests/Services/ServiceModulesTests.cs`.
- Test: `tests/Gametest.Rules.Tests/Services/StrangersTests.cs`.

**Interfaces:**
- Consumes: everything Task 1 produces.
- Each module is one line of substance, for example:

  ```csharp
  namespace Gametest.Services.Economy;
  public sealed class EconomyModule() : ServiceModule("economy", "Every transfer of cells and goods, booked with source and sink");
  ```

- `NatsMessageBus`:
  - `SubscribeAsync` is `nats.Connection.SubscribeCoreAsync<byte[]>` wrapped as an `IBusSubscription`. Each message becomes a `BusRequest` whose `ReplyAsync` calls `msg.ReplyAsync`.
  - `AskAsync` is `nats.RequestAsync<byte[], byte[]>` with `replyOpts: new NatsSubOpts { Timeout = timeout }`, returning null on `NatsNoReplyException` and `NatsNoRespondersException`.
  - If NATS.Net 3.4.1 names these differently, use what it has. Keep the file free of logic.

- [ ] **Step 1: Write the failing tests**
  - In `ServiceModulesTests`:
    - `TheNineServicesOf16_2AreListedInOrder`: the names in `ServiceModules.All`, in order, are the nine names of the table. Each `Responsibility` is the table's text.
    - `EveryListedModuleAnswersThroughTheBus`: a `ServiceRunner` over `MemoryMessageBus` with `ServiceModules.All`. The log holds the two exact lines of the decisions table.
  - In `StrangersTests`, which finds the repository root by walking up from `AppContext.BaseDirectory` to the folder that holds `Gametest.slnx`:
    - `EveryModuleProjectReferencesOnlyTheRuleLibrary`: there are exactly nine `src/Gametest.Services.*/*.csproj`. Each has one `ProjectReference`, ending in `Gametest.Rules.csproj`, and no `PackageReference`.
    - `OnlyTheServiceHostAndTheTestsReferenceAModule`: across every csproj under `src/`, `tests/` and `client/`, a `ProjectReference` to `Gametest.Services.` appears only in `Gametest.ServiceHost.csproj`.
    - `InTheServiceHostOnlyTheListNamesAModule`: no `*.cs` file under `src/Gametest.ServiceHost/` other than `ServiceModules.cs` contains the text `Gametest.Services`. The `obj/` and `bin/` folders are skipped. The csproj has no `<Using>` item for it.
    - `AModuleHoldsNoStateOfItsOwn`: by reflection over each module's type, the only instance fields are those declared on `ServiceModule`, and there are no static fields. This keeps a skeleton from growing state without a feature.
- [ ] **Step 2: Run the tests and see them fail.**
  - Run: `dotnet test tests/Gametest.Rules.Tests -c Release --filter "FullyQualifiedName~ServiceModules|FullyQualifiedName~Strangers"`
  - Expected: a build failure.
- [ ] **Step 3: Implement.** The nine projects, the list, the adapter, Program, the slnx and the csproj references.
- [ ] **Step 4: Run the strict build and the full suite.**
  - Run: `dotnet build -c Release -warnaserror && dotnet test -c Release`
  - Expected: 0 warnings, and every test passes.
  - Also run `tools/publish-cluster.sh <scratch>/out`. The nine `Gametest.Services.*.dll` must sit in `out/servicehost`.
- [ ] **Step 5: The live check.** Use your own compose project on its own bridge network and ports, from a scratch copy of the compose file. Never use the owner's containers.
  - Start the published cluster.
  - The service host's log holds `services listening: …` and `every service answered: …` within 10 s of its start, and the same lines the smoke run already checks (`writes its players with fencing number`).
  - A headless client with `--smoke` against your gateway still gets its Welcome.
  - Stop the service host with SIGTERM. It exits 0 and logs no "no answer" line.
  - Take everything down. Put the log lines, not whole logs, in the report.
- [ ] **Step 6: Commit.** "Every service of 16.2 is a module of its own that answers hello over NATS, and a test holds that modules speak only as strangers."

### Task 3: The pull request (the controller)

- [ ] **Step 1: Push `border/pr4`** and open the pull request with base `border/pr3`.
- [ ] **Step 2: Write the description.**
  - **What the owner can check:**
    - the first sentence plays as before;
    - `docker compose logs servicehost` (run from `tools/cluster.sh`'s folder) shows the line `every service answered: npc-strategy, economy, contracts, structures, delta, social, saving, accounts, shuttles`.
  - **What it is not:** no service has content. Each answers one call, and the rest waits for the feature that needs it.
  - **How the strangers rule is held:**
    - one project per module, referencing only the rule library;
    - the four tests.
  - **The push count.**
- [ ] **Step 3: Wait for CI.** Report each check by name, SonarCloud included. If the Sonar gate fails on coverage, do not touch `ci.yml`: report it to the owner.

## Amendment, 17 December 2026: the owner's decision after the final review

The final review found that `ServiceRunner`, `IMessageBus` and `NatsMessageBus` rebuild what `NATS.Client.Services` 3.4.1 already gives (it ships inside NATS.Net 3.4.1): named services, endpoints on subjects, the serving loops, error replies and discovery (`$SRV.PING`, `$SRV.INFO`). Under hand-over rule 3 the owner chose, on 17 December 2026, to take the finished part:

- **Each module is hosted as a `NATS.Client.Services` service** named after the module, with one endpoint `hello` on `Subjects.ServiceHello(name)`. The endpoint calls `IServiceModule.Answer` unchanged, so the modules and the strangers tests stay as they are.
- **The own runner, the bus seam and their tests are removed:** `ServiceRunner`, `RollCallTiming`, `IMessageBus`, `IBusSubscription`, `BusRequest`, `NatsMessageBus` and `MemoryMessageBus`.
- **The roll call stays** with the same log lines and the same 10 s limit, asked through NATS. A service that has not answered within 10 s stops the service host, as before.
- **The hosting lives in one file,** `src/Gametest.ServiceHost/ServiceEndpoints.cs`. The owner said yes to adding that file to the coverage exclusion in `ci.yml` if the Sonar gate needs it. No other CI change is allowed, with at most one fix push.
