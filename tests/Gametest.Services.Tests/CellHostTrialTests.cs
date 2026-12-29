using System.Diagnostics;
using Gametest.Logic;
using Gametest.Logic.Places;
using Gametest.Rules;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Tests;

namespace Gametest.Services.Tests;

/// <summary>
/// What the cell server sends, saves and logs of a fall where one practises (<see cref="OneCellServer"/>), as in fight-car: the world
/// has no name, and a body goes with its window. One stands up after a second here, and all are whole four tenths of one later, for
/// the server goes by the real clock: a machine that stands still for less than a second skips nothing of it.
/// </summary>
public class CellHostTrialTests
{
    private static readonly State AtOne = new(-136_900, -36_900, 1_100);
    private static readonly State AtTwo = new(-136_400, -36_900, 2_200);
    private static readonly State[] Starts = [new(-141_507, -38_936, 9_000), new(-131_907, -38_936, -9_000)];

    // It goes on saying where it lies, in every turn, whatever it is told. It is put back from there; but first of all, and before
    // anything says that it is up, it is told that it stands up, and where.
    [Fact]
    public async Task NothingPutsOneBackBeforeItIsToldThatItIsUp()
    {
        await using var server = new OneCellServer(new MemorySaveStore(), new MemoryLedgerStore(), keepsWorld: false, cell: OneAboutToShootTheOther());
        using var stopping = new CancellationTokenSource();
        var says = Task.Run(async () =>
        {
            for (var turn = 1u; !stopping.IsCancellationRequested; turn++)
            {
                server.Send(new PlayerState(turn, AtTwo), 2);
                await Task.Delay(40);
            }
        });
        await server.UntilAsync(() => server.Told<TrialNow>(2).Count == 1);
        server.Send(new Fire());

        await server.UntilAsync(() => server.Told<PutBack>(2).Count >= 3);
        await stopping.CancelAsync();
        await says;

        var told = server.Told<IMessage>(2).SkipWhile(m => m is not TrialNow { State: (byte)TrialState.Down }).ToList();
        Assert.All(told.TakeWhile(m => m is not TrialNow { State: (byte)TrialState.Waits }), m => Assert.False(m is PutBack || Body(m) == BodyState.Healthy, $"told first: {m}"));
        var up = told.FindIndex(m => m is TrialNow { State: (byte)TrialState.Waits });
        Assert.Equal(Starts[1], Assert.IsType<PutBack>(told[up + 1]).State);
        Assert.Contains(told.Skip(up), m => Body(m) == BodyState.Healthy);
    }

    [Fact]
    public async Task TheHostTellsSavesAndBooksNothing()
    {
        await using var server = new OneCellServer(new MemorySaveStore(), new MemoryLedgerStore(), keepsWorld: false, cell: OneAboutToShootTheOther());
        using var stopping = new CancellationTokenSource();
        var plays = PlayAsync(server, stopping.Token);

        // From here on it is five seconds to the next save of everybody.
        await server.PastASaveTurnAsync();
        var before = server.Saves.Count;
        server.Send(new Fire());
        await server.UntilAsync(() => server.Told<TrialNow>(2).Count == 4 && server.Told<TrialNow>().Count == 3);
        await stopping.CancelAsync();
        await plays;

        var told = server.Told<IMessage>(2).Where(m => m is TrialNow or PutBack).ToList();
        Assert.Equal([typeof(TrialNow), typeof(TrialNow), typeof(TrialNow), typeof(PutBack)], told.Take(4).Select(m => m.GetType()));
        Assert.Equal((byte)TrialState.Whole, ((TrialNow)told[0]).State);
        Assert.Equal(((byte)TrialState.Down, (byte)TrialHit.AimedShot, (byte)1), (((TrialNow)told[1]).State, ((TrialNow)told[1]).What, ((TrialNow)told[1]).By));
        Assert.InRange(((TrialNow)told[1]).TurnsLeft, 1, 10);
        Assert.Equal((byte)TrialState.Waits, ((TrialNow)told[2]).State);
        Assert.Equal(Starts[1], ((PutBack)told[3]).State);
        Assert.Equal(new TrialNow((byte)TrialState.Whole, 0), told[^1]);
        Assert.Equal([(byte)TrialState.Whole, (byte)TrialState.Waits, (byte)TrialState.Whole], server.Told<TrialNow>().Select(t => t.State));

        // Saved as it fell, as it stood up, and as its window was heard from there; a turn sends its save before what it tells.
        var rows = server.Saves.Skip(before).SelectMany(s => s.Players).Select(p => p.Player).ToList();
        Assert.Equal([(2, BodyState.Downed, AtTwo.XCm), (2, BodyState.Healthy, Starts[1].XCm), (2, BodyState.Healthy, Starts[1].XCm)], rows.Select(r => (r.PlayerId, (BodyState)r.Body, r.State.XCm)));
        Assert.True(rows[2].LastTurn > rows[1].LastTurn);
        Assert.True(server.IndexOf(IsSave) < server.IndexOf(IsTold(TrialState.Down)));
        Assert.True(server.IndexOf(IsSave, skip: 1) < server.IndexOf(IsTold(TrialState.Waits)));

        Assert.Empty(server.All<BookRequest>(Subjects.EconomyBook));
        Assert.Equal(["trial: player 2 is down, an aimed shot by place 1", "trial: player 2 stands up", "trial: all are whole"], server.Log.Where(l => l.StartsWith("trial:", StringComparison.Ordinal)));

        bool IsSave(string subject, byte[] data) => subject == Subjects.SavingSave && Codec.DecodeInternal<SaveRequest>(data).Players is [{ Player: { PlayerId: 2, DownedAt: > 0 } }];
    }

    private static Func<string, byte[], bool> IsTold(TrialState state) => (subject, data) =>
        subject == Subjects.ToPlayer && Codec.DecodeEnvelope(data) is { PlayerId: 2, Gone: false } to && Codec.Decode(to.Payload) is TrialNow now && now.State == (byte)state;

    // Player 2's window: it lies where it fell, and goes where it is put.
    private static async Task PlayAsync(OneCellServer server, CancellationToken cancellation)
    {
        var clock = Stopwatch.StartNew();
        var client = new SimulatedClient(AtTwo, 0);
        var heard = 0;
        while (!cancellation.IsCancellationRequested)
        {
            var told = server.Told<IMessage>(2);
            foreach (var message in told.Skip(heard))
            {
                client.Tell(message, clock.ElapsedMilliseconds);
            }

            heard = told.Count;
            client.Look(clock.ElapsedMilliseconds);
            foreach (var state in client.Arrived(clock.ElapsedMilliseconds))
            {
                server.Send(state, 2);
            }

            await Task.Delay(1_000 / SimulatedClient.LooksPerSecond, CancellationToken.None);
        }
    }

    private static BodyState? Body(IMessage message) => message is Positions { You: { } you } ? (BodyState)you.Body : null;

    // Player 1 has had player 2, one shot from its fall and 5 m away, in its lock for half a minute.
    private static Cell OneAboutToShootTheOther()
    {
        var cell = new Cell(Ground.SmallWorld) { Car = true, Trial = new TrialWorld(new TrialRules(10, 14), place => Starts[place]) };
        var turn = OneCellServer.Ago(310);
        cell.Tick(turn);
        cell.Join(1, AtOne, "abc", 1);
        cell.Join(2, AtTwo, "abc", 2, condition: new Condition(0, BodyState.Damaged));
        cell.Tick(++turn);
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        for (var last = turn + 300; turn < last;)
        {
            cell.Tick(++turn);
        }

        return cell;
    }
}
