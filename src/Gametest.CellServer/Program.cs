using System.Reflection;
using Gametest.CellServer;
using Gametest.Rules;
using NATS.Client.Core;
using NATS.Net;

var stamp = BuildInfo.Read(Assembly.GetEntryAssembly() ?? typeof(CellHost).Assembly);
var natsUrl = Environment.GetEnvironmentVariable("NATS_URL") is { Length: > 0 } url ? url : "nats://127.0.0.1:4222";
var presetSetting = Environment.GetEnvironmentVariable("PRESET") is { Length: > 0 } p ? p : "presets/two-close.json";
var presetPath = Path.IsPathRooted(presetSetting) ? presetSetting : Path.Combine(AppContext.BaseDirectory, presetSetting);

Preset preset;
try
{
    preset = Preset.Parse(await File.ReadAllTextAsync(presetPath, CancellationToken.None));
}
catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
{
    await Console.Error.WriteLineAsync($"The preset at {presetPath} could not be used: {e.Message}");
    return 1;
}

Console.WriteLine($"cell server {stamp.Display}, preset {preset.Name}");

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
var clean = await new CellHost(new Cell(), preset, stamp.Commit, nats, Console.Out).RunAsync(stop.Token);
return clean ? 0 : 1;
