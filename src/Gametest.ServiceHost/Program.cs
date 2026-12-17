using System.Reflection;
using Gametest.Rules;
using Gametest.Rules.Services;
using Gametest.ServiceHost;
using NATS.Client.Core;
using NATS.Net;
using Npgsql;

var stamp = BuildInfo.Read(Assembly.GetEntryAssembly() ?? typeof(WorldHost).Assembly);
var natsUrl = Environment.GetEnvironmentVariable("NATS_URL") is { Length: > 0 } url ? url : "nats://127.0.0.1:4222";
var presetSetting = Environment.GetEnvironmentVariable("PRESET") is { Length: > 0 } p ? p : "presets/across-the-border.json";
var presetPath = Path.IsPathRooted(presetSetting) ? presetSetting : Path.Combine(AppContext.BaseDirectory, presetSetting);

string presetJson;
Preset preset;
try
{
    presetJson = await File.ReadAllTextAsync(presetPath, CancellationToken.None);
    preset = Preset.Parse(presetJson);
}
catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
{
    await Console.Error.WriteLineAsync($"The preset at {presetPath} could not be used: {e.Message}");
    return 1;
}

Console.WriteLine($"service host {stamp.Display}, preset {preset.Name}");

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};
using var sigterm = System.Runtime.InteropServices.PosixSignalRegistration.Create(
    System.Runtime.InteropServices.PosixSignal.SIGTERM,
    context =>
    {
        context.Cancel = true;
        stop.Cancel();
    });

NpgsqlDataSource? built = null;
if (Environment.GetEnvironmentVariable("REGISTRY") is { Length: > 0 } registryConnection)
{
    try
    {
        built = new NpgsqlDataSourceBuilder(registryConnection).Build();
    }
    catch (ArgumentException e)
    {
        Console.WriteLine($"the service host stops: REGISTRY is not a connection string PostgreSQL can use: {e.Message}");
        return 1;
    }
}

IRegistryStore store;
await using var dataSource = built;
if (dataSource is null)
{
    store = new MemoryRegistryStore();
}
else
{
    try
    {
        store = await PostgresRegistryStore.ConnectAsync(dataSource, Console.Out, stop.Token);
    }
    catch (NpgsqlException e)
    {
        Console.WriteLine($"the service host stops: PostgreSQL did not answer: {e.Message}");
        return 1;
    }
    catch (OperationCanceledException) when (stop.IsCancellationRequested)
    {
        return 0;
    }
}

await using var nats = new NatsClient(new NatsOpts { Url = natsUrl, RetryOnInitialConnect = true });
var registry = new Registry(preset.Partition, preset.CellManager);
var host = new WorldHost(new World(preset, registry), registry, store, presetJson, nats, Console.Out, TimeProvider.System);
var services = new ServiceRunner(new NatsMessageBus(nats), ServiceModules.All, Console.Out);
var clean = await Supervisor.RunAsync(
    "the service host",
    Console.Out,
    stop.Token,
    async token =>
    {
        if (!await host.RunAsync(token))
        {
            throw new InvalidOperationException("the world module failed");
        }
    },
    services.RunAsync);
return clean ? 0 : 1;
