using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests.Sending;

public class OutboxRangeTests
{
    private static readonly State Here = new(0, 0, 0);

    private static Other At(int id, int xCm, byte suit = 100) => new(id, new State(xCm, 0, 0), Suit: suit);

    private static WorldState World(uint turn, params Other[] others) => new(turn, others, new You(100, 0, 0));

    private static Neighbourhood Grid(params Other[] others) => new(others.Select(o => (o.PlayerId, o.State)));

    /// <summary>One turn, with the grid built from the same others, as the cell host does on a recompute turn.</summary>
    private static IReadOnlyList<(bool Reliable, IMessage Message)> Turn(Outbox outbox, uint turn, params Other[] others) =>
        outbox.Next(World(turn, others), Here, Grid(others));

    private static int[] Positioned(IReadOnlyList<(bool Reliable, IMessage Message)> sent) =>
        [.. sent.Select(s => s.Message).OfType<Positions>().SelectMany(p => p.Others).Select(m => m.PlayerId).Order()];

    private static int[] OutOf(IReadOnlyList<(bool Reliable, IMessage Message)> sent) =>
        [.. sent.Select(s => s.Message).OfType<OutOfRange>().Select(o => o.PlayerId).Order()];

    [Fact]
    public void AnOtherBeyondAKilometreIsNeverSent()
    {
        var outbox = new Outbox(1);
        for (uint turn = 10; turn < 40; turn++)
        {
            var sent = Turn(outbox, turn, At(2, 50_000), At(3, 100_001));

            Assert.Equal([2], Positioned(sent));
            Assert.DoesNotContain(sent, s => s.Message is Rarely { PlayerId: 3 } or Effect { PlayerId: 3 } or OutOfRange);
        }
    }

    [Fact]
    public void AnOtherAtExactlyAKilometreIsInRange()
    {
        var outbox = new Outbox(1);
        var sent = Turn(outbox, 10, At(2, Outbox.RangeCm), At(3, -Outbox.RangeCm));

        Assert.Equal([2, 3], Positioned(sent));
    }

    [Fact]
    public void EnteringSendsRarelyAndEffectOnce()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 200_000));
        var entering = Turn(outbox, 15, At(2, 90_000));
        var after = Turn(outbox, 16, At(2, 89_000));

        Assert.Single(entering, s => s.Reliable && s.Message is Rarely { PlayerId: 2 });
        Assert.Single(entering, s => s.Reliable && s.Message is Effect { PlayerId: 2 });
        Assert.Equal([2], Positioned(entering));
        Assert.DoesNotContain(after, s => s.Reliable);
        Assert.Equal([2], Positioned(after));
    }

    [Fact]
    public void LeavingSendsOutOfRangeAfterTwentyTurns()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 50_000));
        for (uint turn = 15; turn < 15 + Outbox.LingerTurns; turn++)
        {
            var lingering = Turn(outbox, turn, At(2, 150_000));

            Assert.Empty(OutOf(lingering));
            Assert.Equal([2], Positioned(lingering));
        }

        var gone = Turn(outbox, 15 + Outbox.LingerTurns, At(2, 150_000));
        var reliable = Assert.Single(gone, s => s.Reliable);
        Assert.Equal(new OutOfRange(2), reliable.Message);
        Assert.Empty(Positioned(gone));
        Assert.Empty(Positioned(Turn(outbox, 36, At(2, 150_000))));
    }

    [Fact]
    public void ARarelyChangeWhileLingeringIsStillSent()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 50_000));
        Turn(outbox, 15, At(2, 150_000));
        var sent = Turn(outbox, 16, At(2, 150_000, suit: 40));

        Assert.Single(sent, s => s.Message is Rarely { PlayerId: 2, Suit: 40 });
    }

    [Fact]
    public void ComingBackWithinTheLingerSendsNothingNew()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 50_000));
        Turn(outbox, 15, At(2, 150_000));
        Turn(outbox, 20, At(2, 150_000));
        for (uint turn = 25; turn < 60; turn++)
        {
            var sent = Turn(outbox, turn, At(2, 60_000));

            Assert.DoesNotContain(sent, s => s.Reliable);
            Assert.Equal([2], Positioned(sent));
        }
    }

    [Fact]
    public void LeavingAgainAfterComingBackLingersAfresh()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 50_000));
        Turn(outbox, 15, At(2, 150_000));
        Turn(outbox, 25, At(2, 50_000));
        for (uint turn = 30; turn < 50; turn++)
        {
            Assert.Empty(OutOf(Turn(outbox, turn, At(2, 150_000))));
        }

        Assert.Equal([2], OutOf(Turn(outbox, 50, At(2, 150_000))));
    }

    [Fact]
    public void RangeIsOnlyRecomputedEveryFifthTurn()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 50_000), At(3, 200_000));
        for (uint turn = 11; turn < 15; turn++)
        {
            // 2 has left and 3 has come, but neither counts before turn 15.
            var sent = Turn(outbox, turn, At(2, 200_000), At(3, 50_000));

            Assert.Equal([2], Positioned(sent));
            Assert.DoesNotContain(sent, s => s.Reliable);
        }

        var recomputed = Turn(outbox, 15, At(2, 200_000), At(3, 50_000));
        Assert.Equal([2, 3], Positioned(recomputed));
        Assert.Single(recomputed, s => s.Message is Rarely { PlayerId: 3 });
    }

    [Fact]
    public void AFreshOutboxComputesItsRangeOnItsFirstTurn()
    {
        var outbox = new Outbox(1);
        var sent = Turn(outbox, 12, At(2, 50_000), At(3, 200_000));

        Assert.Equal([2], Positioned(sent));
    }

    [Fact]
    public void AnOtherMissingFromTheFullStateIsSentOutOfRangeAtOnceEvenWhileLingering()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 50_000), At(3, 50_000));
        Turn(outbox, 15, At(2, 150_000), At(3, 50_000));
        var sent = outbox.Next(World(16), Here, Grid(At(2, 150_000), At(3, 50_000)));

        Assert.Equal([2, 3], OutOf(sent));
        Assert.Empty(OutOf(Turn(outbox, 36, At(2, 150_000))));
    }

    [Fact]
    public void ANewOtherIsNotSentBeforeItIsInTheGrid()
    {
        var outbox = new Outbox(1);
        var grid = Grid(At(2, 50_000));
        outbox.Next(World(10, At(2, 50_000)), Here, grid);
        var sent = outbox.Next(World(11, At(2, 50_000), At(3, 10_000)), Here, grid);

        Assert.Equal([2], Positioned(sent));
    }

    [Fact]
    public void WithoutAGridEveryOtherIsInRange()
    {
        var outbox = new Outbox(1);
        Turn(outbox, 10, At(2, 50_000));
        Turn(outbox, 15, At(2, 150_000));
        var sent = outbox.Next(World(16, At(2, 150_000), At(3, 900_000)), Here, null);

        Assert.Equal([2, 3], Positioned(sent));
        Assert.Empty(OutOf(outbox.Next(World(40, At(2, 150_000), At(3, 900_000)), Here, null)));
    }
}
