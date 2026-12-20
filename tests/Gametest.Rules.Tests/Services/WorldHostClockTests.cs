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

    private static WorldHost Host(TimeProvider time, NatsClient nats)
    {
        var preset = Preset.Parse(Json);
        var registry = new Registry(preset.Partition, preset.CellManager);
        return new WorldHost(new World(preset, registry), registry, new MemoryRegistryStore(), Json, nats, TextWriter.Null, time);
    }

    private sealed class ManualClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
