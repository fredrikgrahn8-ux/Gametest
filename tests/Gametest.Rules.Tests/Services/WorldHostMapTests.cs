using Gametest.Rules.Protocol;
using Gametest.ServiceHost;
using NATS.Net;

namespace Gametest.Rules.Tests.Services;

public class WorldHostMapTests
{
    private const string Json = """{ "name": "dusk", "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""";

    [Fact]
    public async Task TheMapAnswerIsTheRegistrysMap()
    {
        await using var nats = new NatsClient();
        var preset = Preset.Parse(Json);
        var registry = new Registry(preset.Partition, preset.CellManager);
        var host = new WorldHost(new World(preset, registry), registry, new MemoryRegistryStore(), Json, nats, TextWriter.Null, TimeProvider.System);
        host.Register(1, 1);
        host.Register(2, 2);

        var map = Codec.DecodeInternal<PartitionMap>(host.MapAnswer());

        Assert.Equal([new ServerFence(1, 1, 1, false), new ServerFence(2, 2, 2, false)], map.Servers);
        Assert.Equal(registry.Map.Servers, map.Servers);
        Assert.Equal(registry.Map.Version, map.Version);
    }
}
