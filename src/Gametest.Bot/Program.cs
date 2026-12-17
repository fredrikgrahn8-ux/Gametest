using System.Diagnostics;
using System.Globalization;
using System.Net;
using Gametest.Client.Net;
using Gametest.Rules.BotCheck;

// dotnet Gametest.Bot.dll --address <ip> --count <n> --seconds <s> --report <path>
//
// A run of bots in one process: each bot is a player with its own Connection to the gateway, the client's own. One
// loop polls them all 20 times a second and sends each welcomed bot's state every 100 ms. At the end each bot says
// goodbye and its record is written. What needs no socket is in BotTally, in the rule library, and tested there.
var options = new Dictionary<string, string>(StringComparer.Ordinal);
for (var i = 0; i + 1 < args.Length; i += 2)
{
    options[args[i]] = args[i + 1];
}

if (!options.TryGetValue("--address", out var addressText) || !IPAddress.TryParse(addressText, out var address)
    || !options.TryGetValue("--count", out var countText) || !int.TryParse(countText, NumberStyles.None, CultureInfo.InvariantCulture, out var count) || count <= 0
    || !options.TryGetValue("--seconds", out var secondsText) || !int.TryParse(secondsText, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) || seconds <= 0
    || !options.TryGetValue("--report", out var report) || report.Length == 0)
{
    await Console.Error.WriteLineAsync("usage: Gametest.Bot --address <ip> --count <n> --seconds <s> --report <path>");
    return 2;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

Console.WriteLine($"bots: {count} for {seconds} s against {address}");
var pollEvery = TimeSpan.FromMilliseconds(50);
var sendEvery = TimeSpan.FromMilliseconds(100);
var length = TimeSpan.FromSeconds(seconds);
var started = DateTimeOffset.UtcNow;
var bots = new List<(BotTally Tally, Connection Connection)>();
for (var i = 0; i < count; i++)
{
    var index = i;
    var tally = new BotTally(index, BotWalk.PatternOf(index, count), started);
    var connection = new Connection(address);
    connection.Received += message => tally.Take(message, DateTimeOffset.UtcNow);
    connection.Refused += reason =>
    {
        Console.WriteLine($"bot {index} was refused: {reason}");
        tally.Refuse(DateTimeOffset.UtcNow);
    };
    connection.Lost += reason =>
    {
        Console.WriteLine($"bot {index} lost its connection: {reason}");
        tally.Lose(DateTimeOffset.UtcNow);
    };
    bots.Add((tally, connection));
}

try
{
    foreach (var (_, connection) in bots)
    {
        connection.Connect();
    }

    var clock = Stopwatch.StartNew();
    var sent = TimeSpan.Zero;
    using var timer = new PeriodicTimer(pollEvery);
    while (clock.Elapsed < length && await timer.WaitForNextTickAsync(stop.Token))
    {
        foreach (var (_, connection) in bots.Where(b => !b.Tally.Left))
        {
            connection.Poll();
        }

        if (clock.Elapsed - sent >= sendEvery)
        {
            sent = clock.Elapsed;
            var now = DateTimeOffset.UtcNow;
            foreach (var (tally, connection) in bots)
            {
                if (tally.Next(now) is { } state)
                {
                    connection.Send(state);
                }
            }
        }
    }
}
catch (OperationCanceledException)
{
    await Console.Error.WriteLineAsync("bots: stopped before the end of the run");
    return 1;
}
finally
{
    // Each bot says goodbye to the gateway.
    var end = DateTimeOffset.UtcNow;
    foreach (var (tally, connection) in bots)
    {
        tally.Leave(end);
        connection.Dispose();
    }
}

var records = bots.Select(b => b.Tally.Record(DateTimeOffset.UtcNow)).ToList();
await File.WriteAllLinesAsync(report, records.Select(BotTally.ToLine));
Console.WriteLine($"bots: {records.Count(r => r.Player != 0)}/{count} welcomed, {records.Sum(r => r.HandOvers)} hand-overs; records in {report}");
if (BotTally.FailureOf([.. bots.Select(b => b.Tally)]) is { } failure)
{
    Console.WriteLine(failure);
    return 1;
}

return 0;
