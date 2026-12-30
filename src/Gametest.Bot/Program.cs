using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using Gametest.Client.Net;
using Gametest.Rules;
using Gametest.Rules.BotCheck;
using Gametest.Rules.BotCheck.Trades;
using Gametest.Rules.Protocol;

// dotnet Gametest.Bot.dll [--address <ip>] --count <n> --seconds <s> [--report <path>] [--walk border|corner|crowd|town] [--cheat <n>] [--crates yes|no] [--breaks yes|no]
//
// A run of bots in one process: each bot is a player with its own Connection to the gateway, the client's own. Without
// an address the cluster is found on the home network by the client's own Discovery. One loop polls every bot each
// 10 ms and sends each welcomed bot's state every 100 ms; the events of every connection fire inside its Poll, on this
// one thread, so BotMeasures needs no lock. Each bot keeps the cell servers' latest ServerFigures and, at the end, its
// connection's own payload bytes down and up. At the end each bot says goodbye, measurements 4, 6 and 7 are printed and,
// if asked for, the records are written. With --crates yes each bot also sends its crate actions (BotTally.Actions,
// by CrateSchedule) reliably, right after its state; bot i gives to bot i + 1's player. With --breaks yes each bot has a key
// of its own, as a client does, and its line breaks once without a goodbye; it comes back with the same key a while later
// (BotBreaks), as a new window with an account and a record of its own. What needs no socket is in BotOptions, BotTally and BotMeasures, in the rule
// library, and tested there.
//
// dotnet Gametest.Bot.dll [--address <ip>] --trade silo --count 1|2 [--seconds <s>] [--diary <path>] [--day 1..28] [--habit safe|fast|quiet] [--keys <path>]
//
// One evening of bots with a trade: PlayATradeAsync, last in this file. What it is made of is in BotCheck/Trades.
if (BotOptions.Parse(args) is not { } options)
{
    await Console.Error.WriteLineAsync(BotOptions.Usage);
    return 2;
}

if (options.Keys is not null)
{
    await Console.Error.WriteLineAsync("bots: --keys is for a week, which needs the daily order; the game does not have it yet");
    return 2;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

var pollEvery = TimeSpan.FromMilliseconds(10);
IPAddress address;
if (options.Address is { } given)
{
    address = given;
}
else
{
    // As the client's start menu does: a broadcast each second, for at most five seconds.
    var askEvery = TimeSpan.FromSeconds(1);
    var searchFor = TimeSpan.FromSeconds(5);
    (DiscoveryReply Reply, IPAddress Address)? answer = null;
    using (var discovery = new Discovery())
    {
        var searching = Stopwatch.StartNew();
        TimeSpan? asked = null;
        try
        {
            while (searching.Elapsed < searchFor)
            {
                if (asked is null || searching.Elapsed - asked >= askEvery)
                {
                    asked = searching.Elapsed;
                    discovery.Broadcast();
                }

                discovery.Poll();
                if (discovery.Found is { } found)
                {
                    answer = found;
                    break;
                }

                await Task.Delay(pollEvery, stop.Token);
            }
        }
        catch (OperationCanceledException)
        {
            await Console.Error.WriteLineAsync("bots: stopped before the end of the run");
            return 1;
        }
    }

    if (answer is not { } reply)
    {
        Console.WriteLine("bots: no cluster answered on the home network within 5 s; start it with tools/cluster.sh, or give --address");
        return 2;
    }

    address = reply.Address;
    var clusterCommit = Short(reply.Reply.Commit);
    // The bot's own assembly: build/Commit.props stamps it, not the rule library.
    var ownCommit = Short(BuildInfo.Read(typeof(Program).Assembly).Commit);
    Console.WriteLine($"bots: found the cluster at {address}, commit {clusterCommit}");
    if (clusterCommit != ownCommit)
    {
        Console.WriteLine($"bots: the cluster runs commit {clusterCommit}, these bots commit {ownCommit}");
    }
}

if (options.Trade is not null)
{
    return await PlayATradeAsync(options, address, stop.Token);
}

var count = options.Count;
Console.WriteLine($"bots: {count} for {options.Seconds} s against {address}");
var sendEvery = TimeSpan.FromMilliseconds(100);
var length = TimeSpan.FromSeconds(options.Seconds);
var started = DateTimeOffset.UtcNow;
var measures = new BotMeasures();
var bots = new List<(BotTally Tally, Connection Connection)>();

// A key for each bot that is to come back; none is ever printed.
var keys = Enumerable.Range(0, count).Select(_ => options.Breaks ? RandomNumberGenerator.GetBytes(Admission.PersonKeyLength) : []).ToList();

// Those whose lines are broken: the accounts of the windows they had, and when each comes back.
var broken = new List<BotTally>();
var comingBack = new Dictionary<int, (DateTimeOffset At, BotDeparture After)>();
for (var i = 0; i < count; i++)
{
    bots.Add(Window(i, started, null));
}

(BotTally Tally, Connection Connection) Window(int index, DateTimeOffset at, BotDeparture? after)
{
    var tally = new BotTally(index, BotWalk.PatternOf(index, count, options.Walk), at, measures, cheats: index >= count - options.Cheaters, crates: options.Crates && after is null, after: after);
    var connection = new Connection(address, keys[index]);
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
    return (tally, connection);
}

var end = DateTimeOffset.UtcNow;
var came = new List<(BotTally Tally, Connection Connection)>();
var welcomedWithin = TimeSpan.FromSeconds(5);
try
{
    foreach (var group in BotWalk.Coming(count, options.Cheaters, options.Walk))
    {
        // Everyone who has come so far is in before the next connect: the world gives its places in that order.
        var waiting = Stopwatch.StartNew();
        while (waiting.Elapsed < welcomedWithin && came.Any(b => b.Tally.Player == 0 && !b.Tally.Left))
        {
            came.ForEach(b => b.Connection.Poll());
            await Task.Delay(pollEvery, stop.Token);
        }

        foreach (var index in group)
        {
            bots[index].Connection.Connect();
            came.Add(bots[index]);
        }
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
            for (var i = 0; i < bots.Count; i++)
            {
                if (options.Breaks)
                {
                    BreakOrComeBack(i, now);
                }

                var (tally, connection) = bots[i];
                if (tally.Next(now) is { } state)
                {
                    connection.Send(state);
                }

                var next = i + 1 < bots.Count ? bots[i + 1].Tally.Player : 0;
                foreach (var action in tally.Actions(now, next))
                {
                    connection.SendReliable(action);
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
    end = DateTimeOffset.UtcNow;
    foreach (var (tally, connection) in bots)
    {
        tally.Leave(end);
        tally.CountBytes(connection.BytesReceived, connection.BytesSent);
        connection.Dispose();
    }
}

if (options.Breaks)
{
    Console.WriteLine($"bots: {broken.Count} lines broken, {bots.Count(b => b.Tally.Player != 0 && !broken.Contains(b.Tally))} welcomed at the end");
}

// Those that never came back are among both.
var tallies = broken.Union(bots.Select(b => b.Tally)).ToList();
var records = tallies.Select(t => t.Record(DateTimeOffset.UtcNow)).ToList();
if (options.Report is { } report)
{
    await File.WriteAllLinesAsync(report, records.Select(BotTally.ToLine));
}

Console.WriteLine($"bots: {tallies.Sum(t => t.PutBacks)} put-backs, {tallies.Count(t => t.PutBacks > 0)} of {count} bots put back");
if (options.Cheaters > 0)
{
    Console.WriteLine($"bots: {options.Cheaters} cheating, {bots.Where(b => b.Tally.Cheats).Sum(b => b.Tally.PutBacks)} put-backs of them");
}

if (options.Crates)
{
    Console.WriteLine($"bots: crates: {records.Sum(r => r.Crates.PickUps)} picked up, {records.Sum(r => r.Crates.Gives)} given, "
        + $"{records.Sum(r => r.Crates.PutDowns)} put down, {records.Sum(r => r.Crates.Refusals)} refusals, {records.Sum(r => r.Carried.Count)} carried at the end");
}

Console.WriteLine($"bots: {records.Count(r => r.Player != 0 && r.After is null)}/{count} welcomed, {records.Sum(r => r.HandOvers)} hand-overs"
    + (options.Report is { } written ? $"; records in {written}" : string.Empty));
measures.Finish(end);
if (options.Walk == Walk.Crowd)
{
    var totals = BotTally.TotalOf([.. bots.Select(b => b.Tally)]);

    // Of each server, the newest window any bot heard: the highest sequence number.
    var latestFigures = new Dictionary<int, ServerFigures>();
    foreach (var (tally, _) in bots)
    {
        foreach (var (server, figures) in tally.LatestFigures)
        {
            if (!latestFigures.TryGetValue(server, out var known) || figures.Sequence > known.Sequence)
            {
                latestFigures[server] = figures;
            }
        }
    }

    foreach (var line in BotMeasures.MeasurementOne(latestFigures, measures.BotsPerServer(), totals.BytesDown, totals.BytesUp, totals.Connected))
    {
        Console.WriteLine(line);
    }

    Console.WriteLine(BotMeasures.ReceivedLine([.. bots.Select(b => (b.Tally.WorldStates, b.Tally.Connected))]));
    // Nobody crosses a border in the crowd, so measurements 4 and 7 have nothing to see.
    Console.WriteLine("bots: measurements 4, 6 and 7 are not printed for --walk crowd");
}
else
{
    foreach (var line in measures.Lines())
    {
        Console.WriteLine(line);
    }
}

if (!measures.KnowsServers && records.Any(r => r.Player != 0))
{
    Console.WriteLine("bots: the cluster's preset does not show the border, so measurements 4 and 7 have no server to go by");
}

if (BotTally.FailureOf(tallies) is { } failure)
{
    Console.WriteLine(failure);
    return 1;
}

return 0;

// The bot's line breaks when it is time, and it comes back when that is.
void BreakOrComeBack(int index, DateTimeOffset now)
{
    var (tally, connection) = bots[index];
    if (tally.IsToBreak(now))
    {
        comingBack[index] = (now + BotBreaks.AwayFor(index), tally.Break(now));
        broken.Add(tally);
        connection.Break();
    }
    else if (comingBack.TryGetValue(index, out var back) && now >= back.At)
    {
        comingBack.Remove(index);
        tally.CountBytes(connection.BytesReceived, connection.BytesSent);
        connection.Dispose();
        bots[index] = Window(index, now, back.After);
        bots[index].Connection.Connect();
    }
}

// The first seven characters of a commit, or "local" for a local build, which has none.
static string Short(string commit) => commit.Length == 0 ? "local" : commit[..Math.Min(7, commit.Length)];

// The bots with a trade: each a Connection of its own and a seat, which has all there is to decide. They stay until every one
// has its ending, as one may deliver to the other's order. Exit code 0 when every ending is written, however they ended; 1 when
// it was stopped before that (the diary then has their first lines, without an end); 3 when every ending is written, but more
// went out than the seats sent.
static async Task<int> PlayATradeAsync(BotOptions options, IPAddress address, CancellationToken stop)
{
    Console.WriteLine($"bots: {options.Count} with the trade {options.Trade}, evening {options.Day}, against {address}");
    var seats = new List<(TradeSeat Seat, TradeWire Wire, Connection Connection)>();
    var started = DateTimeOffset.UtcNow;
    var clock = Stopwatch.StartNew();
    try
    {
        for (var bot = 1; bot <= options.Count; bot++)
        {
            var connection = new Connection(address, []);
            var wire = new TradeWire(state => connection.Send(state), connection.SendReliable);
            var seat = new TradeSeat(bot, options, wire, Write, Console.WriteLine);
            seats.Add((seat, wire, connection));
            connection.Received += message => seat.Take(message, started + clock.Elapsed);
            connection.Refused += seat.Refuse;
            connection.Lost += seat.Lose;
            connection.Connect();
        }

        var stepped = TimeSpan.Zero;
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(10));
        while (!seats.TrueForAll(s => s.Seat.IsOver) && await timer.WaitForNextTickAsync(stop))
        {
            seats.ForEach(s => s.Connection.Poll());
            if (clock.Elapsed - stepped >= TimeSpan.FromMilliseconds(100))
            {
                stepped = clock.Elapsed;
                seats.ForEach(s => s.Seat.Step(started + stepped));
            }

            if (clock.Elapsed >= TimeSpan.FromSeconds(options.Seconds))
            {
                seats.ForEach(s => s.Seat.Stop(started + clock.Elapsed, $"the program was given {options.Seconds} s"));
            }
        }
    }
    catch (OperationCanceledException)
    {
        await Console.Error.WriteLineAsync("bots: stopped before the end of the evening");
        return 1;
    }
    finally
    {
        seats.ForEach(s => s.Connection.Dispose());
    }

    foreach (var (_, wire, connection) in seats)
    {
        if (connection.BytesSent != wire.BytesSent)
        {
            await Console.Error.WriteLineAsync($"bots: {connection.BytesSent} bytes went out, but the trade sent {wire.BytesSent}: something was sent past it");
            return 3;
        }
    }

    return 0;

    void Write(DiaryLine line)
    {
        Console.WriteLine(Diary.Line(line));
        if (options.Diary is { } path)
        {
            File.AppendAllText(path, Diary.Line(line) + "\n");
        }
    }
}
