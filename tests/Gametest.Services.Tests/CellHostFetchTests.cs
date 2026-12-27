using System.Collections.Concurrent;
using System.Reflection;
using System.Threading.Channels;
using Gametest.CellServer;
using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using NATS.Client.Core;

namespace Gametest.Services.Tests;

/// <summary>What the host alone does with a fetch of the ore that the lift left: the rules are proven on the cell, and here the press comes in as a client's does.</summary>
public class CellHostFetchTests
{
    private const string Json = """{ "name": "one", "places": [ { "xCm": 0, "zCm": 0, "headingCentiDegrees": 0 } ] }""";

    // The press goes to the silo and not to a backpack, the silo is saved in the turn the ledger's answer is taken, and the log
    // says it. The order is the proof of the turn: a turn sends its save before what it tells the players, so a save without
    // the ore that comes before the answer is of the same turn.
    [Fact]
    public async Task AFetchGoesToTheSiloAndIsSavedAndLoggedInItsTurn()
    {
        var book = new LedgerBook();
        Assert.Equal(BookOutcome.Booked, book.Book(ToTransfer(ThingBookings.FillSilo())));
        Assert.Equal(BookOutcome.Booked, book.Book(ToTransfer(ThingBookings.TakeOre(8, 975))));
        var preset = Preset.Parse(Json);
        var map = preset.Partition.ToMap(1, []);
        var published = new ConcurrentQueue<object>();
        var fetch = new TaskCompletionSource<(BookRequest Booking, string ReplyTo)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var nats = DispatchProxy.Create<INatsConnection, HearingConnection>();
        var wire = (HearingConnection)nats;
        void Answer(BookRequest booking, string replyTo) =>
            wire.Deliver(replyTo, Codec.EncodeInternal(new BookReply(booking.Key, (byte)book.Book(ToTransfer(booking)))));
        wire.Published = (subject, bytes, replyTo) =>
        {
            switch (subject)
            {
                case Subjects.WorldOwned:
                    // The world module answers: a host that does not hear of it saves nothing.
                    wire.Deliver(replyTo!, Codec.EncodeInternal(new OwnedReply(Verdict.Accepted, 10, map, Codec.DecodeInternal<OwnedReport>(bytes).Number)));
                    break;
                case Subjects.EconomyBook when Codec.DecodeInternal<BookRequest>(bytes) is var booking:
                    if (booking.To == LedgerAccount.Player(1))
                    {
                        fetch.TrySetResult((booking, replyTo!));
                    }
                    else
                    {
                        Answer(booking, replyTo!);
                    }

                    break;
                case Subjects.SavingSave:
                    published.Enqueue(Codec.DecodeInternal<SaveRequest>(bytes));
                    break;
                case Subjects.ToPlayer:
                    published.Enqueue(Codec.Decode(Codec.DecodeEnvelope(bytes).Payload));
                    break;
                default:
                    break;
            }
        };
        using var stopping = new CancellationTokenSource();
        await using var inbox = await CellInbox.OpenAsync(nats, 1, stopping.Token);
        using var log = new StringWriter();
        var host = new CellHost(OneAtTheOpenSilo(), preset, 1, 10, map, "abc", nats, inbox, log) { Clock = default };
        var running = host.RunAsync(stopping.Token);

        wire.Deliver(Subjects.Cell(1, "state"), Codec.EncodeEnvelope(new Envelope(1, true, Codec.Encode(new EmptyBackpack(Silo.ThingId)))));
        var (asked, to) = await fetch.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // Not near a turn that saves in any case, which would prove nothing.
        while (Enumerable.Range(-2, 12).Any(ahead => Cell.SavesAt((uint)(TurnClock.TurnAt(DateTimeOffset.UtcNow) + ahead))))
        {
            await Task.Delay(20);
        }

        Answer(asked, to);
        for (var i = 0; i < 200 && !published.OfType<Emptied>().Any(); i++)
        {
            await Task.Delay(50);
        }

        await stopping.CancelAsync();
        await running;

        Assert.StartsWith("fetch-ore-1000000-1-1-10-", asked.Key, StringComparison.Ordinal);
        Assert.Equal((0L, 25L), (book.BalanceOf(LedgerAccount.Thing(Silo.ThingId), LedgerAssets.Ore), book.BalanceOf(LedgerAccount.Player(1), LedgerAssets.Ore)));
        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 25), Assert.Single(published.OfType<Emptied>()));

        var untilTold = published.TakeWhile(m => m is not Emptied).OfType<SaveRequest>().ToList();
        var save = Assert.Single(untilTold, s => s.Silo is { Ore: 0 });
        Assert.False(Cell.SavesAt(save.Turn), $"turn {save.Turn} saves in any case");
        Assert.Contains("ore: player 1 fetched 25 ore from the silo, 0 left", log.ToString().Split(Environment.NewLine));
    }

    // The ledger answers nothing, and so many bookings wait for it that there is no room for one more. A press is answered all the
    // same, with what is true and what to do, and so is the next: neither the silo nor the backpack is held by a booking that was never sent.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task APressIsAnsweredAlsoWhenTheOutboxIsFull(bool atTheSilo)
    {
        var backpack = Backpacks.IdOf(2, 1);
        var crates = string.Join(',', Enumerable.Repeat("{ \"xCm\": 90000, \"zCm\": 0 }", BookingOutbox.MaxWaiting));
        var preset = Preset.Parse($"{Json[..^1]}, \"crates\": [{crates}] }}");
        var map = preset.Partition.ToMap(1, []);
        var told = new ConcurrentQueue<Emptied>();
        var full = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var nats = DispatchProxy.Create<INatsConnection, HearingConnection>();
        var wire = (HearingConnection)nats;
        wire.Published = (subject, bytes, replyTo) =>
        {
            if (subject == Subjects.WorldOwned)
            {
                wire.Deliver(replyTo!, Codec.EncodeInternal(new OwnedReply(Verdict.Accepted, 10, map, Codec.DecodeInternal<OwnedReport>(bytes).Number)));
            }
            else if (subject == Subjects.EconomyBook)
            {
                full.TrySetResult();
            }
            else if (subject == Subjects.ToPlayer && Codec.Decode(Codec.DecodeEnvelope(bytes).Payload) is Emptied emptied)
            {
                told.Enqueue(emptied);
            }
        };
        using var stopping = new CancellationTokenSource();
        await using var inbox = await CellInbox.OpenAsync(nats, 1, stopping.Token);
        using var log = new StringWriter();
        var host = new CellHost(atTheSilo ? OneAtTheOpenSilo() : OneAtABackpack(backpack), preset, 1, 10, map, "abc", nats, inbox, log) { Clock = default };
        var running = host.RunAsync(stopping.Token);
        await full.Task.WaitAsync(TimeSpan.FromSeconds(10));

        for (var press = 1; press <= 2; press++)
        {
            wire.Deliver(Subjects.Cell(1, "state"), Codec.EncodeEnvelope(new Envelope(1, true, Codec.Encode(new EmptyBackpack(atTheSilo ? Silo.ThingId : backpack)))));
            for (var i = 0; i < 100 && told.Count < press; i++)
            {
                await Task.Delay(50);
            }
        }

        await stopping.CancelAsync();
        await running;

        Assert.Equal(Enumerable.Repeat(new Emptied((byte)EmptiedWhat.OneAtATime), 2), told);
        Assert.Contains("the booking outbox is full", log.ToString(), StringComparison.Ordinal);
    }

    private static Transfer ToTransfer(BookRequest b) => new(b.Key, b.From, b.To, b.Amount, b.Reason, b.Asset)
    {
        Expects = [.. b.Expects.Select(x => new ExpectedBalance(x.Account, x.Asset, x.Balance))],
    };

    // The lift is done and 25 are left, and player 1 stands at the silo.
    private static Cell OneAtTheOpenSilo()
    {
        var cell = new Cell { Silo = true, TakesOre = true, SideBySide = true, TwoHands = true };
        cell.Tick(TurnClock.TurnAt(DateTimeOffset.UtcNow) - 20);
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(new SavedSilo([0, 1, 2, 3], 25, 100, 100, 0, false, 0, [], [], [])));
        cell.Join(1, new State(Silo.XCm - 250, Silo.ZCm, 9_000), "abc");
        return cell;
    }

    // Player 2 fell where player 1 stands, and left a backpack with ore in it.
    private static Cell OneAtABackpack(int backpack)
    {
        var (turn, at) = (TurnClock.TurnAt(DateTimeOffset.UtcNow) - 20, new State(Silo.XCm - 900, Silo.ZCm, 9_000));
        var cell = new Cell { Outpost = true, Distress = true, Silo = true, TakesOre = true };
        cell.Tick(turn);
        cell.Join(1, at, "abc");
        cell.TakeThings(new([new(LedgerAssets.Crate(backpack), LedgerAccount.Ground, at.XCm, at.ZCm)], [new(LedgerAccount.Thing(backpack), LedgerAssets.Ore, 100)]), turn + 1);
        return cell;
    }

    /// <summary>A connection where what is delivered comes to who subscribes to the subject, by its name or by all that begins as it does, and what is published is told with where its answer goes.</summary>
    public class HearingConnection : DispatchProxy
    {
        private readonly ConcurrentDictionary<string, Sub> subs = new();
        private int inboxes;

        /// <summary>Gets or sets what hears of everything published: the subject, the bytes and the subject of the answer.</summary>
        public Action<string, byte[], string?> Published { get; set; } = (_, _, _) => { };

        /// <summary>Gives a message to who subscribes to its subject.</summary>
        /// <param name="subject">The subject.</param>
        /// <param name="bytes">The bytes.</param>
        public void Deliver(string subject, byte[] bytes)
        {
            foreach (var sub in subs.Values.Where(s => s.Subject == subject || (s.Subject.EndsWith('>') && subject.StartsWith(s.Subject[..^1], StringComparison.Ordinal))))
            {
                sub.Give(new NatsMsg<byte[]> { Subject = subject, Data = bytes });
            }
        }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            switch (targetMethod?.Name)
            {
                case "get_Connection":
                    return this;
                case nameof(INatsConnection.NewInbox):
                    return $"_INBOX.{Interlocked.Increment(ref inboxes)}";
                case nameof(INatsConnection.PingAsync):
                    return new ValueTask<TimeSpan>(TimeSpan.Zero);
                case nameof(INatsConnection.SubscribeCoreAsync):
                    return new ValueTask<INatsSub<byte[]>>(subs.GetOrAdd((string)args![0]!, s => new Sub(s)));
                case nameof(INatsConnection.PublishAsync):
                    Published((string)args![0]!, (byte[])args[1]!, (string?)args[3]);
                    return ValueTask.CompletedTask;
                default:
                    throw new NotSupportedException(targetMethod?.Name);
            }
        }

        private sealed class Sub(string subject) : INatsSub<byte[]>
        {
            private readonly Channel<NatsMsg<byte[]>> messages = Channel.CreateUnbounded<NatsMsg<byte[]>>();

            public ChannelReader<NatsMsg<byte[]>> Msgs => messages.Reader;

            public string Subject => subject;

            public string? QueueGroup => null;

            public void Give(NatsMsg<byte[]> message) => messages.Writer.TryWrite(message);

            public ValueTask UnsubscribeAsync()
            {
                messages.Writer.TryComplete();
                return ValueTask.CompletedTask;
            }

            public ValueTask DrainAsync(CancellationToken cancellationToken = default) => UnsubscribeAsync();

            public ValueTask DisposeAsync() => UnsubscribeAsync();
        }
    }
}
