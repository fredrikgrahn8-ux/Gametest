using System.Reflection;
using Gametest.Rules;
using Gametest.ServiceHost;
using NATS.Client.Core;
using NATS.Net;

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

await using var nats = new NatsClient(new NatsOpts { Url = natsUrl, RetryOnInitialConnect = true });
var clean = await new WorldHost(new World(preset, new Registry(preset.Partition)), presetJson, nats, Console.Out).RunAsync(stop.Token);
return clean ? 0 : 1;
