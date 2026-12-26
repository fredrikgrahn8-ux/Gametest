using System.Collections.Concurrent;
using Gametest.CellServer;
using Gametest.Logic;
using Gametest.Logic.Outposts;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Services.Tests;

/// <summary>What the cell server itself sends to one who wakes in the outpost (review 2 of the distress signal, m3): the rules hold that it is said, and only the host sends it.</summary>
public class CellHostWakesTests
{
    private const string Json = """{ "name": "one", "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""";
    private static readonly State AtTheFall = new(-110_000, -500, 0);

    // First that it is up, then where, and then what it has on it: a client that is moved before it is up reads that help is on
    // its way while it stands in the outpost, and its comrade could see where that is.
    [Fact]
    public async Task OneWhoWakesIsToldThatItIsUpBeforeWhereItStands()
    {
        var cell = OneAboutToBeToldThatItWoke();
        var sent = new ConcurrentQueue<IMessage>();
        var nats = new FakeNats
        {
            Published = (subject, bytes) =>
            {
                if (subject == Subjects.ToPlayer)
                {
                    sent.Enqueue(Codec.Decode(Codec.DecodeEnvelope(bytes).Payload));
                }
            },
        };
        using var stopping = new CancellationTokenSource();
        await using var inbox = await CellInbox.OpenAsync(nats, 1, stopping.Token);
        var preset = Preset.Parse(Json);
        var host = new CellHost(cell, preset, 1, 10, preset.Partition.ToMap(1, []), "abc", nats, inbox, TextWriter.Null) { Clock = default };

        var running = host.RunAsync(stopping.Token);
        for (var i = 0; i < 200 && !sent.OfType<BackpackNow>().Any(); i++)
        {
            await Task.Delay(50);
        }

        await stopping.CancelAsync();
        await running;

        var told = sent.Where(m => m is DistressNow or PutBack or BackpackNow).Take(3).ToList();
        Assert.Equal([typeof(DistressNow), typeof(PutBack), typeof(BackpackNow)], told.Select(m => m.GetType()));
        Assert.Equal((byte)DistressState.Up, ((DistressNow)told[0]).State);
        var (x, z) = DistressSignal.WakesAt(1);
        Assert.Equal((x, z), (((PutBack)told[1]).State.XCm, ((PutBack)told[1]).State.ZCm));
    }

    // Down with nothing on it, long after its call: it wakes at once, and the host is left to say so.
    private static Cell OneAboutToBeToldThatItWoke()
    {
        var turn = TurnClock.TurnAt(DateTimeOffset.UtcNow) - 20;
        var cell = new Cell { Outpost = true, Distress = true };
        cell.Tick(turn);
        cell.Join(1, AtTheFall, "abc", condition: new Condition(0, BodyState.Downed), calledAt: turn - 1_000);
        cell.TakeThings(new ThingsReply([], []), turn + 1);
        Assert.Empty(cell.Falls(new BookedBy(1, 10), turn + 2));
        Assert.Equal((byte)BodyState.Healthy, cell.LastSeenOf(1)!.Body);
        return cell;
    }
}
