using Gametest.Rules;
using Gametest.Rules.BotCheck;
using Gametest.Rules.Protocol;
using Gametest.ServiceHost;

namespace Gametest.Services.Tests;

/// <summary>
/// A world module with two cell servers, 1 and 2, whose messages, clock and store are in the test's hand. The border between the
/// two is at x = 0, and nothing is timed but by <see cref="Clock"/>.
/// </summary>
internal sealed class WorldInHand : IAsyncDisposable
{
    private const string Json = """{ "name": "one", "places": [ { "xCm": -5000, "zCm": 0, "headingCentiDegrees": 0 } ] }""";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(20);

    private readonly FakeNats nats = new();
    private readonly StringWriter written = new();
    private readonly TextWriter log;
    private readonly CancellationTokenSource stopping = new();
    private readonly List<(string Subject, byte[] Data)> published = [];
    private int marks;
    private int forgotten;

    private WorldInHand(ToldStore store)
    {
        Store = store;
        log = TextWriter.Synchronized(written);
        nats.Published = (subject, data) =>
        {
            lock (published)
            {
                published.Add((subject, data));
            }
        };
        var preset = Preset.Parse(Json);
        var registry = new Registry(Partition.SplitAtX(0, 1, 2), new CellManagerSettings());
        Running = new WorldHost(new World(preset, registry), registry, Store, Json, nats, log, Clock).RunAsync(stopping.Token);
    }

    public HandClock Clock { get; } = new();

    public ToldStore Store { get; }

    /// <summary>Gets the changes of the map that were told since they were last forgotten, in order.</summary>
    public IReadOnlyList<PartitionChanged> Changes => [.. Heard(Subjects.PartitionChanged).Skip(forgotten).Select(Codec.DecodeInternal<PartitionChanged>)];

    public Task<bool> Running { get; }

    // The world module writes in the log while the test looks at it. The writer holds this same lock: read without it, the text may
    // grow while it is copied, and that throws.
    private string Log
    {
        get
        {
            lock (log)
            {
                return written.ToString();
            }
        }
    }

    /// <summary>The world module when it runs: cell server 1 has the number 1 and cell server 2 the number 2.</summary>
    public static async Task<WorldInHand> WithTwoServersAsync(ToldStore? store = null)
    {
        var rig = new WorldInHand(store ?? new ToldStore(new MemoryRegistryStore()));
        await rig.UntilAsync(() => rig.Clock.HasTimer);
        for (var server = 1; server <= 2; server++)
        {
            rig.Ask(Subjects.WorldAssignment, new AssignmentRequest(server), $"assigned {server}");
            await rig.UntilAsync(() => rig.Heard($"assigned {server}").Count == 1);
        }

        await rig.UntilHandledAsync();
        rig.ForgetChanges();
        return rig;
    }

    public void ForgetChanges() => forgotten = Heard(Subjects.PartitionChanged).Count;

    public void Ask<T>(string subject, T message, string? replyTo = null)
        where T : class, IInternalMessage =>
        nats.Say("world.>", subject, Codec.EncodeInternal(message), replyTo);

    public void Ask(string subject, Envelope envelope) => nats.Say("world.>", subject, Codec.EncodeEnvelope(envelope), null);

    public void Report(int server, long fence, int[] players, long number, params InTransit[] transit) =>
        Ask(Subjects.WorldOwned, new OwnedReport(server, fence, players, [], number, transit), $"verdict {server}");

    /// <summary>A report with all the players in one 2 km cell, for the cell manager.</summary>
    public void ReportIn(CellKey cell, int server, long fence, int[] players, long number) =>
        Ask(Subjects.WorldOwned, new OwnedReport(server, fence, players, [new CellLoad(cell.Level, cell.X, cell.Z, players.Length)], number), $"verdict {server}");

    public void AskForTheMap(string replyTo) => nats.Say("world.>", Subjects.WorldMap, [], replyTo);

    public IReadOnlyList<OwnedReply> Replies(int server) => [.. Heard($"verdict {server}").Select(Codec.DecodeInternal<OwnedReply>)];

    public IReadOnlyList<byte[]> Heard(string subject)
    {
        lock (published)
        {
            return [.. published.Where(p => p.Subject == subject).Select(p => p.Data)];
        }
    }

    public int Said(string what) => Log.Split(Environment.NewLine).Count(l => l.Contains(what, StringComparison.Ordinal));

    // What was sent just now has come in; the subscription and the clock put things in the world's queue by themselves.
    public static Task QueuedAsync() => Task.Delay(50);

    // All that was sent before this is handled: a departure waits for nothing and is said in the log.
    public async Task UntilHandledAsync()
    {
        var mark = 1_000 + ++marks;
        Ask(Subjects.WorldLeft, new Envelope(mark, true, []));
        await UntilAsync(() => Said($"player left {mark}") == 1);
    }

    public async Task UntilAsync(Func<bool> so)
    {
        var until = DateTimeOffset.UtcNow + Patience;
        while (!so())
        {
            Assert.False(Running.IsCompleted, $"the world module has stopped:{Environment.NewLine}{Log}");
            Assert.True(DateTimeOffset.UtcNow < until, $"it never came to that:{Environment.NewLine}{Log}");
            await Task.Delay(5);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await stopping.CancelAsync();
        await Running;
        stopping.Dispose();
        await log.DisposeAsync();
    }
}

/// <summary>A clock that stands until the test moves it, and whose timers ring when the test says so.</summary>
internal sealed class HandClock : TimeProvider
{
    private readonly Lock gate = new();
    private readonly List<Action> timers = [];
    private DateTimeOffset now = new(2026, 12, 26, 20, 0, 0, TimeSpan.Zero);

    public bool HasTimer
    {
        get
        {
            lock (gate)
            {
                return timers.Count > 0;
            }
        }
    }

    public void Pass(double seconds)
    {
        lock (gate)
        {
            now += TimeSpan.FromSeconds(seconds);
        }
    }

    public void Tick()
    {
        lock (gate)
        {
            timers.ForEach(ring => ring());
        }
    }

    public override DateTimeOffset GetUtcNow()
    {
        lock (gate)
        {
            return now;
        }
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        lock (gate)
        {
            timers.Add(() => callback(state));
        }

        return new Timer();
    }

    private sealed class Timer : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose()
        {
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

/// <summary>
/// A store that fails or waits when the test says so: before a question has done anything, or after it has been done and before that
/// is known. The questions are "fence", "map" and "claim".
/// </summary>
internal sealed class ToldStore(IRegistryStore kept) : IRegistryStore
{
    public Func<string, Task>? Before { get; set; }

    public Func<string, Task>? After { get; set; }

    /// <summary>Lets every such question wait until the test lets them go.</summary>
    public TaskCompletionSource Hold(string question)
    {
        var wait = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Before = asked => asked == question ? wait.Task : Task.CompletedTask;
        return wait;
    }

    public Task ResetAsync(CancellationToken cancellationToken) => kept.ResetAsync(cancellationToken);

    public Task<long> NextFenceAsync(CancellationToken cancellationToken) => AskAsync("fence", () => kept.NextFenceAsync(cancellationToken), cancellationToken);

    public Task SaveMapAsync(PartitionMap map, CancellationToken cancellationToken) =>
        AskAsync("map", async () =>
        {
            await kept.SaveMapAsync(map, cancellationToken);
            return true;
        }, cancellationToken);

    public Task<bool> WriteOwnedAsync(
        int server, long fence, long version, IReadOnlyList<int> players, IReadOnlyList<ClaimRelease> releases, CancellationToken cancellationToken) =>
        AskAsync("claim", () => kept.WriteOwnedAsync(server, fence, version, players, releases, cancellationToken), cancellationToken);

    public Task<IReadOnlyList<HistoryRow>> HistoryAsync(CancellationToken cancellationToken) => kept.HistoryAsync(cancellationToken);

    private async Task<T> AskAsync<T>(string question, Func<Task<T>> ask, CancellationToken cancellationToken)
    {
        await (Before?.Invoke(question) ?? Task.CompletedTask).WaitAsync(cancellationToken);
        var answer = await ask();
        await (After?.Invoke(question) ?? Task.CompletedTask);
        return answer;
    }
}
