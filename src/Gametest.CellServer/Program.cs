using System.Globalization;
using System.Reflection;
using Gametest.CellServer;
using Gametest.Logic;
using Gametest.Rules;
using Gametest.Rules.Fights;
using Gametest.Rules.Protocol;
using NATS.Client.Core;
using NATS.Net;

var stamp = BuildInfo.Read(Assembly.GetEntryAssembly() ?? typeof(CellHost).Assembly);
var natsUrl = Environment.GetEnvironmentVariable("NATS_URL") is { Length: > 0 } url ? url : "nats://127.0.0.1:4222";

var idSetting = Environment.GetEnvironmentVariable("CELL_SERVER_ID");
if (!int.TryParse(idSetting, NumberStyles.None, CultureInfo.InvariantCulture, out var server) || server <= 0)
{
    await Console.Error.WriteLineAsync($"CELL_SERVER_ID must be the number of this cell server, such as 1 or 2, but it is '{idSetting}'");
    return 1;
}

var shadowsSetting = Environment.GetEnvironmentVariable("SHADOWS");
if (!ShadowRoutes.TryParse(shadowsSetting, out var shadowRoute))
{
    await Console.Error.WriteLineAsync($"SHADOWS must be nats or direct, but it is '{shadowsSetting}'");
    return 1;
}

// Only the bot check turns the trial on; the owner's play cluster books nothing.
var ledgerTrial = Environment.GetEnvironmentVariable("LEDGER_TRIAL") == "1";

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

// Subscribed before the assignment is asked for: what the world module and the gateway send right after the answer,
// such as the take-up of this server's players when it comes back before it was replaced, waits for the turn loop.
CellInbox inbox;
try
{
    inbox = await CellInbox.OpenAsync(nats, server, stop.Token);
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    return 0;
}
catch (Exception e)
{
    await Console.Error.WriteLineAsync($"the cell server stops because subscribing to its subjects failed: {e.Message}");
    return 1;
}

await using var inboxOwner = inbox;

// The direct shadow route, for measurement 7 only. The NATS subscription stays either way.
DirectShadows? direct = null;
if (shadowRoute == ShadowRoute.Direct)
{
    try
    {
        direct = DirectShadows.Open(server, inbox.PostShadows, Console.Out);
    }
    catch (System.Net.Sockets.SocketException e)
    {
        await Console.Error.WriteLineAsync($"the cell server stops because opening udp 127.0.0.1:{ShadowRoutes.PortOf(server)} for its shadows failed: {e.Message}");
        return 1;
    }
}

await using var directOwner = direct;

// The world module says which preset the world runs; ask every second until it answers.
var request = Codec.EncodeInternal(new AssignmentRequest(server));
var replyOpts = new NatsSubOpts { Timeout = TimeSpan.FromSeconds(1) };
AssignmentReply? assignment = null;
var waitingSaid = false;
var badAnswerSaid = false;
while (assignment is null)
{
    try
    {
        var reply = await nats.RequestAsync<byte[], byte[]>(Subjects.WorldAssignment, request, replyOpts: replyOpts, cancellationToken: stop.Token);
        assignment = reply.Data is { } data ? Codec.TryDecodeInternal<AssignmentReply>(data) : null;
        if (assignment is null && !badAnswerSaid)
        {
            Console.WriteLine("the world module's answer is not an assignment this cell server can read; asking again");
            badAnswerSaid = true;
        }
    }
    catch (OperationCanceledException) when (stop.IsCancellationRequested)
    {
        return 0;
    }
    catch (Exception e) when (e is NatsNoReplyException or NatsNoRespondersException)
    {
        if (!waitingSaid)
        {
            Console.WriteLine("waiting for the world module to give this cell server its assignment");
            waitingSaid = true;
        }
    }
    catch (Exception e)
    {
        await Console.Error.WriteLineAsync($"the cell server stops because asking for its assignment failed: {e.Message}");
        return 1;
    }

    if (assignment is not null)
    {
        break;
    }

    try
    {
        await Task.Delay(TimeSpan.FromSeconds(1), stop.Token);
    }
    catch (OperationCanceledException)
    {
        return 0;
    }
}

Preset preset;
try
{
    preset = Preset.Parse(assignment.PresetJson);
}
catch (InvalidDataException e)
{
    await Console.Error.WriteLineAsync($"The preset the world module gave could not be used: {e.Message}");
    return 1;
}

FightWorld? fight;
try
{
    fight = FightWorld.Of(preset, assignment);
}
catch (InvalidDataException e)
{
    await Console.Error.WriteLineAsync($"The fight's file the world module gave could not be used: {e.Message}");
    return 1;
}

Console.WriteLine($"cell server {server} {stamp.Display}, preset {preset.Name}, fencing number {assignment.Fence}");
Console.WriteLine($"cell server {server} keeps the world's clock: origin {assignment.Clock.OriginUnixMs}, {(assignment.Clock.Fixed ? "pinned" : "running")}, time of day now {assignment.Clock.At(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())} ms");
if (!Partition.FromMap(assignment.Map).Servers.Contains(server))
{
    // Runs idle: it still answers its subjects, ticks and reports, so the cluster stays up with a one-server preset
    // or after this server was replaced and came back empty.
    Console.WriteLine($"cell server {server} owns no cells in the world module's map");
}

Console.WriteLine(direct is null
    ? $"cell server {server} sends its shadows through nats"
    : $"cell server {server} sends its shadows direct, on udp 127.0.0.1:{ShadowRoutes.PortOf(server)}");

// The ground bakes in a few seconds the first time: do it now, not inside a turn.
var ground = Ground.SmallWorld;
var cell = new Cell(ground) { WorkSites = preset.WorkSites, Silo = preset.Silo, Car = preset.Car, Disturbs = preset.Silo, SideBySide = preset.Silo, TwoHands = preset.Silo, TakesOre = preset.Silo, Repairs = preset.Repair, Outpost = preset.Outpost, BuoyLine = preset.BuoyLine, Distress = preset.Distress, LogOut = preset.LogOut, Trial = preset.Trial is { } trial ? new TrialWorld(trial, preset.StartOf) : null, Watch = preset.Watch, Fight = fight, GroundThings = preset.Crates, Charges = preset.Charges };
cell.BeginSiloAt(preset.SiloSteps);
var host = new CellHost(cell, preset, server, assignment.Fence, assignment.Map, stamp.Commit, nats, inbox, Console.Out) { Direct = direct, Clock = assignment.Clock, LedgerTrial = ledgerTrial, KeepsWorld = Environment.GetEnvironmentVariable("WORLD") is { Length: > 0 } };
var clean = await host.RunAsync(stop.Token);
return clean ? 0 : 1;
