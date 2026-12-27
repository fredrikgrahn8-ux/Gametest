using System.Reflection;
using Gametest.Gateway;
using Gametest.Rules;
using NATS.Client.Core;
using NATS.Net;

var stamp = BuildInfo.Read(Assembly.GetEntryAssembly() ?? typeof(GatewayHost).Assembly);
var natsUrl = Environment.GetEnvironmentVariable("NATS_URL") is { Length: > 0 } url ? url : "nats://127.0.0.1:4222";

// A world with a name is kept from one evening to the next, and so is who has been in it.
var keepsWorld = Environment.GetEnvironmentVariable("WORLD") is { Length: > 0 };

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
var clean = await new GatewayHost(stamp, nats, Console.Out, keepsWorld: keepsWorld).RunAsync(stop.Token);
return clean ? 0 : 1;
