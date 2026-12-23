using Gametest.Rules.Protocol;
using Gametest.ServiceHost;
using NATS.Net;

namespace Gametest.Rules.Tests.Services;

public class WorldHostClockTests
{
    private const string Json = """{ "name": "dusk", "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ], "clock": { "startAt": "18:00" } }""";

    private static readonly DateTimeOffset Start = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task TheWorldModulePicksTheOriginAtItsStartFromThePresetsStartTime()
    {
        var time = new ManualClock(Start);
        await using var nats = new NatsClient();
        var host = Host(time, nats);

        time.Now = Start.AddMinutes(5);
        var (reply, _) = host.Register(1, 1);

        Assert.Equal(Start.ToUnixTimeMilliseconds() - DayClock.SunsetMs, reply.Clock.OriginUnixMs);
        Assert.Equal(new WorldClock(Start.ToUnixTimeMilliseconds() - DayClock.SunsetMs, DayClock.SunsetMs, false), host.Clock);
        Assert.Equal(host.Clock, reply.Clock);
        Assert.Equal(Json, reply.PresetJson);
        Assert.Equal(1, reply.Fence);
    }

    [Fact]
    public async Task AReRegisteringServerGetsTheSameOrigin()
    {
        var time = new ManualClock(Start);
        await using var nats = new NatsClient();
        var host = Host(time, nats);

        var (first, _) = host.Register(1, 1);
        time.Now = Start.AddHours(3);
        var (again, change) = host.Register(1, 2);

        Assert.Equal(first.Clock, again.Clock);
        Assert.Equal(2, again.Fence);
        Assert.Equal(change.Map, again.Map);
    }

    private const string Waiting = """{ "name": "e", "outpost": true, "places": [ { "xCm": -185000, "zCm": 33000, "headingCentiDegrees": 0 } ], "clock": { "startAt": "17:10", "waits": true } }""";

    private static OwnedReply Tell(WorldHost host, OwnedReport report, Verdict verdict = Verdict.Accepted) =>
        host.News(report, new OwnedReply(verdict, report.Fence, new PartitionMap(1, [], 1, []), report.Number));

    [Fact]
    public async Task AClockThatWaitsGoesWhenTheFirstLeavesTownAndEveryServerIsTold()
    {
        var time = new ManualClock(Start);
        await using var nats = new NatsClient();
        var host = Host(time, nats, Waiting);
        host.Register(1, 1);

        time.Now = Start.AddMinutes(12);
        Assert.Equal(host.Clock, Tell(host, new OwnedReport(1, 1, [1, 2])).Clock);
        Assert.True(host.Clock.Waits);
        Tell(host, new OwnedReport(1, 1, [1, 2], Out: true), Verdict.Replaced);
        Assert.True(host.Clock.Waits);

        var gone = Tell(host, new OwnedReport(1, 1, [1, 2], Out: true)).Clock!.Value;
        Assert.False(gone.Waits);
        Assert.Equal("17:10", DayClock.Face(gone.At(time.Now.ToUnixTimeMilliseconds())));

        // The other server, a later report and one that takes over: the same clock.
        time.Now = Start.AddMinutes(20);
        Assert.Equal(gone, Tell(host, new OwnedReport(2, 2, [3], Out: true)).Clock);
        Assert.Equal(gone, Tell(host, new OwnedReport(1, 1, [1])).Clock);
        Assert.Equal(gone, host.Register(2, 3).Reply.Clock);
    }

    [Fact]
    public async Task EveryServerIsToldWhoIsInTheWorldAndOnlyWhereThereIsAnOutpost()
    {
        var time = new ManualClock(Start);
        await using var nats = new NatsClient();
        var host = Host(time, nats, Waiting);

        Tell(host, new OwnedReport(1, 1, [4, 1], Transit: [new InTransit(9, 2)]));
        Assert.Equal([1, 4, 5, 9], Tell(host, new OwnedReport(2, 2, [5])).Here!);
        Assert.Equal([1, 5], Tell(host, new OwnedReport(1, 1, [1])).Here!);

        var plain = Tell(Host(time, nats), new OwnedReport(1, 1, [1], Out: true));
        Assert.Null(plain.Here);
        Assert.Null(plain.Clock);
    }

    private static WorldHost Host(TimeProvider time, NatsClient nats, string json = Json)
    {
        var preset = Preset.Parse(json);
        var registry = new Registry(preset.Partition, preset.CellManager);
        return new WorldHost(new World(preset, registry), registry, new MemoryRegistryStore(), json, nats, TextWriter.Null, time);
    }

    private sealed class ManualClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
