using System.Reflection;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Saving;
using Gametest.Rules.Services;
using Gametest.ServiceHost;
using NATS.Client.Core;
using NATS.Net;
using Npgsql;

var stamp = BuildInfo.Read(Assembly.GetEntryAssembly() ?? typeof(WorldHost).Assembly);
var natsUrl = Environment.GetEnvironmentVariable("NATS_URL") is { Length: > 0 } url ? url : "nats://127.0.0.1:4222";

var selection = ModuleSelection.Parse(Environment.GetEnvironmentVariable("MODULES"), ServiceModules.All, out var refusal);
if (selection is null)
{
    await Console.Error.WriteLineAsync($"the service host stops: {refusal}");
    return 1;
}

string presetJson = "";
Preset? preset = null;
(string? Json, ulong Seed) fight = default;
if (selection.World)
{
    var presetSetting = Environment.GetEnvironmentVariable("PRESET") is { Length: > 0 } p ? p : "presets/across-the-border.json";
    var presetPath = Path.IsPathRooted(presetSetting) ? presetSetting : Path.Combine(AppContext.BaseDirectory, presetSetting);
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

    try
    {
        fight = FightSource.Read(preset, Path.Combine(AppContext.BaseDirectory, FightSource.FileName));
    }
    catch (InvalidDataException e)
    {
        await Console.Error.WriteLineAsync(e.Message);
        return 1;
    }
}

Console.WriteLine($"service host {stamp.Display}" + (preset is null ? "" : $", preset {preset.Name}"));
Console.WriteLine(selection.RunLine());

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

await using var nats = new NatsClient(new NatsOpts { Url = natsUrl, RetryOnInitialConnect = true });
var loops = new List<Func<CancellationToken, Task>>();
NpgsqlDataSource? built = null;
if ((selection.World && preset is not null) || selection.Services.Any(m => m.Name is "economy" or "saving"))
{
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
}

if (selection.World && preset is not null)
{
    IRegistryStore store;
    if (built is null)
    {
        store = new MemoryRegistryStore();
    }
    else
    {
        try
        {
            store = await PostgresRegistryStore.ConnectAsync(built, Console.Out, stop.Token);
        }
        catch (NpgsqlException e)
        {
            Console.WriteLine($"the service host stops: PostgreSQL did not answer: {e.Message}");
            await built.DisposeAsync();
            return 1;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            await built.DisposeAsync();
            return 0;
        }
    }

    var registry = new Registry(preset.Partition, preset.CellManager);
    var host = new WorldHost(new World(preset, registry), registry, store, presetJson, nats, Console.Out, TimeProvider.System) { Fight = fight, KeepsWorld = Environment.GetEnvironmentVariable("WORLD") is { Length: > 0 } };
    loops.Add(async token =>
    {
        if (!await host.RunAsync(token))
        {
            throw new InvalidOperationException("the world module failed");
        }
    });
}

if (selection.Services.Count > 0)
{
    var economy = selection.Services.Any(m => m.Name == "economy");
    var saving = selection.Services.Any(m => m.Name == "saving");
    if (economy || saving)
    {
        try
        {
            var ledger = economy ? await ServiceModules.OpenLedgerAsync(built, Console.Out, stop.Token) : new MemoryLedgerStore();
            var saves = saving ? await ServiceModules.OpenSavesAsync(built, Console.Out, stop.Token) : new MemorySaveStore();
            var withStores = ServiceModules.Create(ledger, saves, Console.Out);
            selection = selection with
            {
                Services = [.. selection.Services.Select(m => m.Name is "economy" or "saving" ? withStores.First(w => w.Name == m.Name) : m)],
            };
        }
        catch (NpgsqlException e)
        {
            Console.WriteLine($"the service host stops: PostgreSQL did not answer: {e.Message}");
            await (built?.DisposeAsync() ?? ValueTask.CompletedTask);
            return 1;
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            await (built?.DisposeAsync() ?? ValueTask.CompletedTask);
            return 0;
        }
    }

    loops.Add(token => ServiceEndpoints.RunAsync(nats, selection.Services, Console.Out, token));
}

await using var dataSource = built;
var clean = await Supervisor.RunAsync("the service host", Console.Out, stop.Token, [.. loops]);
return clean ? 0 : 1;
