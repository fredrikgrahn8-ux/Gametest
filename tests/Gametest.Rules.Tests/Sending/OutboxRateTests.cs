using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests.Sending;

public class OutboxRateTests
{
    /// <summary>Far from the origin, as in a real match, so each position takes its full size on the wire.</summary>
    private const int Base = 1_000_000;

    private static readonly State Here = new(Base, Base, 0);

    /// <summary>An other <paramref name="xCm"/> east and <paramref name="zCm"/> north of the receiver.</summary>
    private static Other At(int id, int xCm, int zCm = 0) => new(id, new State(Base + xCm, Base + zCm, 0));

    /// <summary>Others 1 m apart in rows of twenty, all within 100 m.</summary>
    private static Other[] Crowd(int count) => [.. Enumerable.Range(2, count).Select(id => At(id, (id % 20) * 100, (id / 20) * 100))];

    private static WorldState World(uint turn, params Other[] others) => new(turn, others, new You(100, 0, 0));

    private static Neighbourhood Grid(params Other[] others) => new(others.Select(o => (o.PlayerId, o.State)));

    private static IReadOnlyList<(bool Reliable, IMessage Message)> Turn(Outbox outbox, uint turn, params Other[] others) =>
        outbox.Next(World(turn, others), Here, Grid(others));

    private static List<Positions> Chunks(IReadOnlyList<(bool Reliable, IMessage Message)> sent) =>
        [.. sent.Where(s => !s.Reliable).Select(s => Assert.IsType<Positions>(s.Message))];

    private static int[] Positioned(IReadOnlyList<(bool Reliable, IMessage Message)> sent) =>
        [.. Chunks(sent).SelectMany(p => p.Others).Select(m => m.PlayerId).Order()];

    private static int Bytes(IReadOnlyList<(bool Reliable, IMessage Message)> sent) =>
        Chunks(sent).Sum(c => MessagePack.MessagePackSerializer.Serialize<IMessage>(c).Length);

    private static int TimesSent(int xCm)
    {
        var outbox = new Outbox(1);
        var times = 0;
        for (uint turn = 10; turn < 30; turn++)
        {
            times += Positioned(Turn(outbox, turn, At(2, xCm))).Length;
        }

        return times;
    }

    [Fact]
    public void NearIsSentEveryTurn() => Assert.Equal(20, TimesSent(5_000));

    [Fact]
    public void MiddleEveryOtherTurn() => Assert.Equal(10, TimesSent(20_000));

    [Fact]
    public void FarEveryTenthTurn() => Assert.Equal(2, TimesSent(60_000));

    [Fact]
    public void TheBandEdgesBelongToTheFartherBand()
    {
        Assert.Equal(1, Outbox.EveryTurns(Outbox.NearCm - 1));
        Assert.Equal(Outbox.MiddleEveryTurns, Outbox.EveryTurns(10_000));
        Assert.Equal(Outbox.MiddleEveryTurns, Outbox.EveryTurns(Outbox.MiddleCm - 1));
        Assert.Equal(Outbox.FarEveryTurns, Outbox.EveryTurns(30_000));
        Assert.Equal(Outbox.FarEveryTurns, Outbox.EveryTurns(Outbox.RangeCm));
        Assert.Equal(10, TimesSent(10_000));
        Assert.Equal(2, TimesSent(30_000));
    }

    [Fact]
    public void TheBandIsFromTheDistanceAtTheLastRecompute()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 60_000));
        // Close by now, but still far until turn 15.
        for (uint turn = 11; turn < 15; turn++)
        {
            Assert.Empty(Positioned(Turn(outbox, turn, At(2, 5_000))));
        }

        for (uint turn = 15; turn < 20; turn++)
        {
            Assert.Equal([2], Positioned(Turn(outbox, turn, At(2, 5_000))));
        }
    }

    [Fact]
    public void OverTheCeilingTheFarthestWaitAndGoFirstNextTurn()
    {
        var crowd = Crowd(300);
        var distance = crowd.ToDictionary(o => o.PlayerId, o => Cell.DistanceCm(Here, o.State));
        var outbox = new Outbox(1);
        var first = Turn(outbox, 10, crowd);
        var firstIds = Positioned(first);
        var leftOut = crowd.Select(o => o.PlayerId).Except(firstIds).Order().ToArray();

        Assert.NotEmpty(leftOut);
        Assert.True(Bytes(first) <= Outbox.MaxPositionsBytesPerTurn);
        Assert.True(leftOut.Min(id => distance[id]) >= firstIds.Max(id => distance[id]));

        var second = Turn(outbox, 11, crowd);
        var secondOrder = Chunks(second).SelectMany(c => c.Others).Select(m => m.PlayerId).ToList();

        Assert.True(Bytes(second) <= Outbox.MaxPositionsBytesPerTurn);
        Assert.Equal(leftOut, secondOrder.Take(leftOut.Length).Order());
        var nearest = crowd.MinBy(o => distance[o.PlayerId])!.PlayerId;
        Assert.Equal(nearest, secondOrder[leftOut.Length]);
    }

    [Fact]
    public void ANewlyEnteredOtherIsSentInItsFirstTurn()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 5_000), At(3, 200_000));
        Turn(outbox, 11, At(2, 5_000), At(3, 200_000));

        var entering = Turn(outbox, 15, At(2, 5_000), At(3, 90_000));

        Assert.Equal([2, 3], Positioned(entering));
        Assert.Equal([2], Positioned(Turn(outbox, 16, At(2, 5_000), At(3, 90_000))));
    }

    [Fact]
    public void ANewlyEnteredOtherGoesFirstUnderTheCeiling()
    {
        var crowd = Crowd(300);
        var outbox = new Outbox(1);
        Turn(outbox, 10, crowd);
        Turn(outbox, 11, crowd);

        var entering = Turn(outbox, 12, [.. crowd, At(900, 99_000)]);

        Assert.Equal(900, Chunks(entering)[0].Others[0].PlayerId);
    }

    [Fact]
    public void ANewOtherCloseByIsSentAtOnce()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 5_000));

        var sent = Turn(outbox, 11, At(2, 5_000), At(3, 10_000), At(4, 100_001));

        Assert.Equal([2, 3], Positioned(sent));
        Assert.Single(sent, s => s.Message is Rarely { PlayerId: 3 });
        Assert.DoesNotContain(sent, s => s.Message is Rarely { PlayerId: 4 });
        // Its band is from its distance at entry, 100 m, until the next recompute.
        Assert.Equal([2], Positioned(Turn(outbox, 12, At(2, 5_000), At(3, 10_000), At(4, 100_001))));
        Assert.Equal([2, 3], Positioned(Turn(outbox, 13, At(2, 5_000), At(3, 10_000), At(4, 100_001))));
    }

    [Fact]
    public void AnOtherAlreadyThereOutOfRangeWaitsForTheRecompute()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 200_000));

        Assert.Empty(Positioned(Turn(outbox, 11, At(2, 5_000))));
        Assert.Equal([2], Positioned(Turn(outbox, 15, At(2, 5_000))));
    }

    [Fact]
    public void YouRidesOnTheFirstChunkEvenWithNoOtherDue()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 60_000));

        var sent = Turn(outbox, 11, At(2, 60_000));

        var only = Assert.Single(Chunks(sent));
        Assert.Empty(only.Others);
        Assert.Equal(new You(100, 0, 0), only.You);
    }

    [Fact]
    public void UnderASaturatedCeilingNoOtherGoesThirtyTurnsWithoutAPosition()
    {
        // 300 within 100 m, 150 in the middle band and 150 far: more than the ceiling every turn.
        Other[] crowd =
        [
            .. Crowd(300),
            .. Enumerable.Range(400, 150).Select(id => At(id, 10_000 + ((id - 400) * 100))),
            .. Enumerable.Range(600, 150).Select(id => At(id, 30_000 + ((id - 600) * 300))),
        ];
        var outbox = new Outbox(1);
        var lastSent = new Dictionary<int, uint>();
        var saturated = 0;
        for (uint turn = 1; turn <= 60; turn++)
        {
            var sent = Turn(outbox, turn, crowd);
            var bytes = Bytes(sent);
            Assert.True(bytes <= Outbox.MaxPositionsBytesPerTurn);
            saturated += bytes > Outbox.MaxPositionsBytesPerTurn - 50 ? 1 : 0;
            foreach (var id in Positioned(sent))
            {
                lastSent[id] = turn;
            }

            Assert.All(lastSent.Values, last => Assert.True(turn - last < View.StaleAfterTurns));
        }

        Assert.Equal(crowd.Length, lastSent.Count);
        Assert.Equal(60, saturated);
    }

    [Fact]
    public void TheLongestWaitingIsSentEvenOverTheCeiling()
    {
        // Far more far others than the ceiling lets through in thirty turns. Near the origin a position is short on the
        // wire; after turn 30 everyone has moved far from it, so the positions due by age no longer fit the ceiling.
        var outbox = new Outbox(1);
        var lastSent = new Dictionary<int, uint>();
        var over = false;
        for (uint turn = 1; turn <= 45; turn++)
        {
            var shift = turn > 30 ? Base : 0;
            Other[] crowd = [.. Enumerable.Range(2, 9_000).Select(id => new Other(id, new State(shift + 30_000 + (id % 2_700), shift + (id / 2_700 * 100), 0)))];
            var sent = outbox.Next(World(turn, crowd), new State(shift, shift, 0), Grid(crowd));
            over |= Bytes(sent) > Outbox.MaxPositionsBytesPerTurn;
            Assert.All(Chunks(sent), c => Assert.True(MessagePack.MessagePackSerializer.Serialize<IMessage>(c).Length <= Outbox.MaxPacketBytes));
            foreach (var id in Positioned(sent))
            {
                lastSent[id] = turn;
            }

            Assert.All(lastSent.Values, last => Assert.True(turn - last <= View.StaleAfterTurns));
        }

        Assert.True(over);
    }

    [Fact]
    public void ALingeringOtherIsSentAtTheFarRate()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 5_000));
        var times = 0;
        for (uint turn = 15; turn < 15 + Outbox.LingerTurns; turn++)
        {
            times += Positioned(Turn(outbox, turn, At(2, 150_000))).Length;
        }

        Assert.Equal(2, times);
    }
}
