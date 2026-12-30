using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests.Sending;

public class OutboxRateTests
{
    /// <summary>Far from the origin, as in a real match, so each position takes its full size on the wire.</summary>
    private const int Base = 1_000_000;

    /// <summary>A receiver whose range recompute turns are the multiples of five.</summary>
    private const int Me = 0;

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

    /// <summary>Every byte of the turn to the receiver: reliable messages and positions.</summary>
    private static int Down(IReadOnlyList<(bool Reliable, IMessage Message)> sent) => sent.Sum(s => Codec.Encode(s.Message).Length);

    private static int TimesSent(int xCm)
    {
        var outbox = new Outbox(Me);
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
        var outbox = new Outbox(Me);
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
        var outbox = new Outbox(Me);
        int[] before = [];
        for (uint turn = 10; turn < 20; turn++)
        {
            before = Positioned(Turn(outbox, turn, crowd));
        }

        var leftBefore = crowd.Select(o => o.PlayerId).Except(before).ToHashSet();
        var first = Turn(outbox, 20, crowd);
        var firstIds = Positioned(first);
        var leftOut = crowd.Select(o => o.PlayerId).Except(firstIds).Order().ToArray();

        Assert.NotEmpty(leftOut);
        Assert.True(Down(first) <= Outbox.MaxDownBytesPerTurn - Outbox.ServerFiguresReserveBytes);
        Assert.True(leftOut.Min(id => distance[id]) >= firstIds.Where(id => !leftBefore.Contains(id)).Max(id => distance[id]));

        var second = Turn(outbox, 21, crowd);
        var secondOrder = Chunks(second).SelectMany(c => c.Others).Select(m => m.PlayerId).ToList();

        Assert.True(Down(second) <= Outbox.MaxDownBytesPerTurn - Outbox.ServerFiguresReserveBytes);
        Assert.Equal(leftOut, secondOrder.Take(leftOut.Length).Order());
        var nearest = crowd.MinBy(o => distance[o.PlayerId])!.PlayerId;
        Assert.Equal(nearest, secondOrder[leftOut.Length]);
    }

    // What the caller sends of its own accord is taken from the same ceiling: the positions give way, and nothing that is reliable.
    [Fact]
    public void WhatIsSentBesideItCountsUnderTheCeiling()
    {
        const int beside = 250;
        var crowd = Crowd(300);
        var (outbox, without) = (new Outbox(Me), new Outbox(Me));
        for (uint turn = 10; turn < 20; turn++)
        {
            Turn(outbox, turn, crowd);
            Turn(without, turn, crowd);
        }

        for (uint turn = 20; turn < 40; turn++)
        {
            var down = Down(outbox.Next(World(turn, crowd), Here, Grid(crowd), beside));
            Assert.InRange(down + beside, 2_900, Outbox.MaxDownBytesPerTurn - Outbox.ServerFiguresReserveBytes);
            Assert.InRange(Down(Turn(without, turn, crowd)), 2_900, Outbox.MaxDownBytesPerTurn - Outbox.ServerFiguresReserveBytes);
        }

        // More than a turn has room for is a debt that the next turns' positions pay. What is reliable goes all the same.
        var changed = crowd[0] with { Suit = 40 };
        crowd[0] = changed;
        var much = outbox.Next(World(40, crowd), Here, Grid(crowd), 2 * Outbox.MaxDownBytesPerTurn);
        Assert.Equal(changed.PlayerId, Assert.Single(much.Where(s => s.Reliable).Select(s => s.Message).OfType<Rarely>()).PlayerId);
        Assert.Empty(Positioned(much));
        Assert.Single(Chunks(much));
        Assert.Empty(Positioned(Turn(outbox, 41, crowd)));
        Assert.NotEmpty(Positioned(Turn(outbox, 43, crowd)));
    }

    [Fact]
    public void ANewlyEnteredOtherIsSentInItsFirstTurn()
    {
        var outbox = new Outbox(Me);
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
        var outbox = new Outbox(Me);
        for (uint turn = 10; turn < 17; turn++)
        {
            Turn(outbox, turn, crowd);
        }

        var entering = Turn(outbox, 17, [.. crowd, At(900, 99_000)]);

        Assert.Equal(900, Chunks(entering)[0].Others[0].PlayerId);
    }

    [Theory]
    [InlineData(300)]
    [InlineData(1_000)]
    public void ManyEnteringAtOnceKeepTheWholeDownUnderTheCeilingOverTenTurns(int count)
    {
        var outbox = new Outbox(Me);
        var crowd = Crowd(count);
        var down = new List<int>();
        for (uint turn = 1; turn <= 60; turn++)
        {
            var sent = turn <= 10 ? Turn(outbox, turn, crowd[0]) : Turn(outbox, turn, crowd);
            down.Add(Down(sent));
        }

        for (var start = 0; start + 10 <= down.Count; start++)
        {
            Assert.True(down.Skip(start).Take(10).Sum() <= 10 * Outbox.MaxDownBytesPerTurn);
        }

        // The entering turn alone is far over; the next turns make up for it.
        Assert.True(down[10] > Outbox.MaxDownBytesPerTurn);
    }

    [Fact]
    public void ANewOtherCloseByIsSentAtOnce()
    {
        var outbox = new Outbox(Me);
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
        var outbox = new Outbox(Me);
        Turn(outbox, 10, At(2, 200_000));

        Assert.Empty(Positioned(Turn(outbox, 11, At(2, 5_000))));
        Assert.Equal([2], Positioned(Turn(outbox, 15, At(2, 5_000))));
    }

    [Fact]
    public void YouRidesOnTheFirstChunkEvenWithNoOtherDue()
    {
        var outbox = new Outbox(Me);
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
        var outbox = new Outbox(Me);
        var lastSent = new Dictionary<int, uint>();
        var saturated = 0;
        for (uint turn = 1; turn <= 60; turn++)
        {
            var sent = Turn(outbox, turn, crowd);
            Assert.True(Bytes(sent) <= Outbox.MaxDownBytesPerTurn);
            saturated += Down(sent) > Outbox.MaxDownBytesPerTurn - Outbox.ServerFiguresReserveBytes - 50 ? 1 : 0;
            foreach (var id in Positioned(sent))
            {
                lastSent[id] = turn;
            }

            Assert.All(lastSent.Values, last => Assert.True(turn - last < View.StaleAfterTurns));
        }

        Assert.Equal(crowd.Length, lastSent.Count);
        // All but the first few turns, which make up for the entering turn's reliable messages.
        Assert.True(saturated >= 50);
    }

    /// <summary>
    /// Five far others are sent on turn 1. From turn 2, 300 others close by enter and change their suit every turn, so
    /// the reliable messages alone fill the ceiling and no position fits. Returns, per id, the turns it was positioned.
    /// </summary>
    private static Dictionary<int, List<uint>> UnderReliableFlood(Other[] watched, uint turns)
    {
        var outbox = new Outbox(Me);
        var positioned = new Dictionary<int, List<uint>>();
        for (uint turn = 1; turn <= turns; turn++)
        {
            var suit = (byte)(turn % 2 == 0 ? 100 : 99);
            Other[] busy = turn == 1 ? [] : [.. Crowd(300).Select(o => (o with { PlayerId = o.PlayerId + 1_000 }) with { Suit = suit })];
            foreach (var id in Positioned(Turn(outbox, turn, [.. watched, .. busy])))
            {
                if (!positioned.TryGetValue(id, out var at))
                {
                    at = [];
                    positioned[id] = at;
                }

                at.Add(turn);
            }
        }

        return positioned;
    }

    [Fact]
    public void TheLongestWaitingIsSentEvenOverTheCeiling()
    {
        Other[] watched = [.. Enumerable.Range(2, 5).Select(id => At(id, 50_000 + id))];

        var positioned = UnderReliableFlood(watched, 40);

        Assert.All(watched, o => Assert.Equal([1u, 1u + Outbox.MustGoTurns], positioned[o.PlayerId]));
    }

    [Fact]
    public void AnEnteredOtherIsSentWithinTheMustGoTurnsEvenOverTheCeiling()
    {
        var positioned = UnderReliableFlood([At(2, 50_000)], 40);

        // The crowd entered on turn 2; no position of theirs fits until they are must-go.
        var crowd = positioned.Where(p => p.Key >= 1_000).ToList();
        Assert.Equal(300, crowd.Count);
        Assert.All(crowd, p => Assert.Equal(2u + Outbox.MustGoTurns, p.Value[0]));
    }

    [Fact]
    public void AfterALongBurstSendingComesBackWithinTheDebtCap()
    {
        var crowd = Crowd(3_000);
        var outbox = new Outbox(Me);
        for (uint turn = 1; turn <= 10; turn++)
        {
            Turn(outbox, turn, crowd[0]);
        }

        // 3000 others entering at once: their reliable messages are many turns' worth of the ceiling.
        Assert.True(Down(Turn(outbox, 11, crowd)) > 15 * Outbox.MaxDownBytesPerTurn);
        uint back = 0;
        for (uint turn = 12; turn <= 40 && back == 0; turn++)
        {
            if (Bytes(Turn(outbox, turn, crowd)) > Outbox.MaxDownBytesPerTurn / 2)
            {
                back = turn;
            }
        }

        Assert.InRange(back, 12u, 11u + Outbox.MaxDebtTurns + 1);
    }

    [Fact]
    public void RecomputeTurnsAreStaggeredByTheReceiversId()
    {
        var one = new Outbox(1);
        var two = new Outbox(2);
        one.Next(World(3, At(7, 200_000)), Here, Grid(At(7, 200_000)));
        two.Next(World(3, At(7, 200_000)), Here, Grid(At(7, 200_000)));

        // Receiver 1 recomputes on turns 4, 9, ...; receiver 2 on turns 3, 8, ...
        Assert.Equal([7], Positioned(one.Next(World(4, At(7, 5_000)), Here, Grid(At(7, 5_000)))));
        Assert.Empty(Positioned(two.Next(World(4, At(7, 5_000)), Here, Grid(At(7, 5_000)))));
        Assert.Equal([7], Positioned(two.Next(World(8, At(7, 5_000)), Here, Grid(At(7, 5_000)))));
    }

    [Fact]
    public void ARecomputeChecksAnOtherNotInTheGridByDistance()
    {
        var outbox = new Outbox(Me);
        var grid = Grid(At(2, 5_000));

        var sent = outbox.Next(World(12, At(2, 5_000), At(3, 10_000), At(4, 200_000)), Here, grid);

        Assert.Equal([2, 3], Positioned(sent));
        Assert.Equal([2, 3], Positioned(outbox.Next(World(15, At(2, 5_000), At(3, 10_000), At(4, 200_000)), Here, grid)));
    }

    [Fact]
    public void ALingeringOtherIsSentAtTheFarRate()
    {
        var outbox = new Outbox(Me);
        Turn(outbox, 10, At(2, 5_000));
        var times = 0;
        for (uint turn = 15; turn < 15 + Outbox.LingerTurns; turn++)
        {
            times += Positioned(Turn(outbox, turn, At(2, 150_000))).Length;
        }

        Assert.Equal(2, times);
    }
}
