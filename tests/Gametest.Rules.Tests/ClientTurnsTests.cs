namespace Gametest.Rules.Tests;

public class ClientTurnsTests
{
    [Fact]
    public void ATurnPassesEveryFourTicksAtSixtyTicksAndFifteenTurns()
    {
        Assert.Equal(4, ClientTurns.TicksPerTurnAt(60, 15));
        var turns = new ClientTurns(100, 4);
        Assert.Null(turns.Tick(held: false));
        Assert.Null(turns.Tick(held: false));
        Assert.Null(turns.Tick(held: false));
        Assert.Equal(100u, turns.Tick(held: false));
        Assert.Equal(101u, turns.Next);
    }

    [Fact]
    public void AHitchOfManyTicksAdvancesTheTurnByTheTimeItTook()
    {
        var turns = new ClientTurns(0, 4);
        var sent = Enumerable.Range(0, 8).Select(_ => turns.Tick(held: false)).OfType<uint>().ToList();
        Assert.Equal([0u, 1u], sent);
        Assert.Equal(2u, turns.Next);
    }

    [Fact]
    public void HeldTicksDoNotCountAndSendNothing()
    {
        var turns = new ClientTurns(7, 4);
        Assert.Null(turns.Tick(held: false));
        for (var i = 0; i < 20; i++)
        {
            Assert.Null(turns.Tick(held: true));
        }

        Assert.Null(turns.Tick(held: false));
        Assert.Null(turns.Tick(held: false));
        Assert.Equal(7u, turns.Tick(held: false));
    }

    [Fact]
    public void TheTickRateMustBeAWholeMultipleOfTheTurnRate()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientTurns.TicksPerTurnAt(50, 15));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientTurns.TicksPerTurnAt(10, 15));
        Assert.Throws<ArgumentOutOfRangeException>(() => ClientTurns.TicksPerTurnAt(60, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ClientTurns(0, 0));
    }

    // Whoever stands in a new place says so before it has taken a step, and counts as before from there.
    [Fact]
    public void TheNextTickSendsWhenItIsAskedTo()
    {
        var turns = new ClientTurns(7, 4);
        Assert.Null(turns.Tick(held: false));
        turns.SendNext();
        Assert.Null(turns.Tick(held: true));
        Assert.Equal(7u, turns.Tick(held: false));
        Assert.Equal([null, null, null, 8u], Enumerable.Range(0, 4).Select(_ => turns.Tick(held: false)));
    }
}
