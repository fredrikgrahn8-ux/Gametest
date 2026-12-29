using Gametest.Logic;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// Whoever is down in a world with the distress signal is out of the aim: it cannot be harmed there, and it lies in front of
// those who can. Far from town, all standing still, in a line to the east of player 1.
public class DownedNotLockedTests
{
    private const int Aims = 1;
    private const int Falls = 2;
    private const int Behind = 3;
    private const int AlsoAims = 4;

    private static readonly Condition Down = new(0, BodyState.Downed);

    // One shot from its fall: the next shot on a lock of any use downs it.
    private static readonly Condition AlmostDown = new(0, BodyState.Damaged);

    [Fact]
    public void AMarkPassesOverAMemberThatIsDownAndTakesTheOneThatStandsBehind()
    {
        var cell = NewCell();
        Join(cell, Aims, 0);
        Join(cell, Falls, 1000, Down);
        Join(cell, Behind, 3000);

        Assert.Equal(Behind, cell.Mark(Aims, cell.Turn));
    }

    [Fact]
    public void AMarkPassesOverAShadowThatIsDownAndTakesTheOneThatStandsBehind()
    {
        var west = NewCell();
        var east = NewCell();
        Join(west, Aims, 0);
        Join(east, Falls, 1000, Down);
        Join(east, Behind, 3000);
        Tell(west, east, 0);
        west.Tick(0);

        Assert.Equal(Behind, west.Mark(Aims, west.Turn));
    }

    [Fact]
    public void AMarkPassesOverABridgeThatIsDownAndTakesTheOneThatStandsBehind()
    {
        var cell = NewCell();
        Join(cell, Aims, 0);
        Join(cell, Falls, 1000, Down);
        Join(cell, Behind, 3000);
        Assert.NotNull(cell.Release(Falls));

        Assert.Equal(Behind, cell.Mark(Aims, cell.Turn));
    }

    [Fact]
    public void AMarkPassesOverOneThatWasDownOnAServerThatFell()
    {
        var west = NewCell();
        var east = NewCell();
        Join(west, Aims, 0);
        Join(east, Falls, 1000, Down);
        Join(east, Behind, 3000);
        Tell(west, east, 0);
        west.Tick(0);
        west.DropShadowsOf(2);

        Assert.Equal(Behind, west.Mark(Aims, west.Turn));
    }

    [Fact]
    public void WhereOnlyOneThatIsDownIsInRangeThereIsNobodyToMark()
    {
        var cell = NewCell();
        Join(cell, Aims, 0);
        Join(cell, Falls, 1000, Down);

        Assert.Null(cell.Mark(Aims, cell.Turn));
    }

    [Fact]
    public void EveryLockOnOneThatGoesDownIsLetGoInTheTurnOfTheFall()
    {
        var cell = NewCell();
        Join(cell, Aims, 0);
        Join(cell, Falls, 1000, AlmostDown);
        Join(cell, AlsoAims, 1200);
        Assert.Equal(Falls, cell.Mark(Aims, cell.Turn));
        Assert.Equal(Falls, cell.Mark(AlsoAims, cell.Turn));
        Run(200, turn => cell.Tick(turn));

        Assert.Equal(BodyState.Downed, cell.Fire(Aims)!.Condition!.Value.Body);
        var told = cell.Tick(201);

        Assert.Null(MarkedBy(told, Aims));
        Assert.Null(MarkedBy(told, AlsoAims));
        Assert.All(cell.Copies, c => Assert.Equal(0, c.LockTarget));
    }

    [Fact]
    public void ALockIsLetGoWhenTheOneItIsOnFallsOnAnotherServer()
    {
        var west = NewCell();
        var east = NewCell();
        Join(west, Aims, 0);
        Join(east, Falls, 2000, AlmostDown);
        Join(east, Behind, 4000);
        Tell(west, east, 0);
        Tell(east, west, 0, from: 1);
        west.Tick(0);
        Assert.Equal(Falls, west.Mark(Aims, west.Turn));
        Assert.Equal(Falls, east.Mark(Behind, east.Turn));
        IReadOnlyList<(int PlayerId, WorldState Message)> told = [];
        Run(200, turn => told = Both(west, east, turn));
        Assert.Equal(Falls, MarkedBy(told, Aims));

        // The one on the same server shoots it down; the other server is told of it with the next copies.
        Assert.Equal(BodyState.Downed, east.Fire(Behind)!.Condition!.Value.Body);
        told = Both(west, east, 201);

        Assert.Null(MarkedBy(told, Aims));
        Assert.Equal(0, west.Copies.Single(c => c.PlayerId == Aims).LockTarget);
        Assert.Equal(Behind, west.Mark(Aims, west.Turn));
    }

    [Fact]
    public void AShotAtOneThatIsKnownToBeDownIsNotFiredAndCostsNothing()
    {
        var west = NewCell();
        var east = NewCell();
        Join(west, Aims, 0);
        Join(east, Falls, 2000, AlmostDown);
        Join(east, Behind, 2200);
        Tell(west, east, 0);
        west.Tick(0);
        Assert.Equal(Falls, west.Mark(Aims, west.Turn));
        Assert.Equal(Falls, east.Mark(Behind, east.Turn));
        Run(200, turn => Both(west, east, turn));
        Assert.NotNull(east.Fire(Behind));

        // The copies are here and the turn has not ended.
        Tell(west, east, 201);

        Assert.Null(west.Fire(Aims));
        Assert.Equal(0u, west.Copies.Single(c => c.PlayerId == Aims).ShotTurn);
    }

    [Fact]
    public void WhoeverIsUpAgainCanBeMarked()
    {
        var west = NewCell();
        var east = NewCell();
        Join(west, Aims, 0);
        Join(east, Falls, 1000, Down);
        Tell(west, east, 1);
        Assert.Null(west.Mark(Aims, west.Turn));

        var again = NewCell();
        Join(again, Falls, 1000);
        Tell(west, again, 2);

        Assert.Equal(Falls, west.Mark(Aims, west.Turn));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void WithoutTheSignalTheDownedAreMarkedAndTheLockStaysAsBefore(bool distress, bool outpost)
    {
        var cell = new Cell { Distress = distress, Outpost = outpost };
        Join(cell, Aims, 0);
        Join(cell, Falls, 1000, AlmostDown);
        Join(cell, Behind, 3000);
        Assert.Equal(Falls, cell.Mark(Aims, cell.Turn));
        Run(200, turn => cell.Tick(turn));
        Assert.Equal(BodyState.Downed, cell.Fire(Aims)!.Condition!.Value.Body);

        Assert.Equal(Falls, MarkedBy(cell.Tick(201), Aims));
        Run(30, turn => cell.Tick(201 + turn));
        Assert.NotNull(cell.Fire(Aims));
        Assert.True(cell.ClearMark(Aims));
        Assert.Equal(Falls, cell.Mark(Aims, cell.Turn));
    }

    private static Cell NewCell() => new() { Distress = true, Outpost = true };

    private static void Join(Cell cell, int player, int eastCm, Condition? condition = null) =>
        cell.Join(player, new State(eastCm, 0, 0), "abc", condition: condition);

    private static void Run(uint turns, Action<uint> turn)
    {
        for (uint i = 1; i <= turns; i++)
        {
            turn(i);
        }
    }

    // One server's copies come to the other.
    private static void Tell(Cell to, Cell of, uint turn, int from = 2) => to.SetShadows(from, [.. of.Copies], turn);

    // A turn of both servers, each with the other's copies from the turn before; what the west one tells its players.
    private static IReadOnlyList<(int PlayerId, WorldState Message)> Both(Cell west, Cell east, uint turn)
    {
        var fromWest = west.Copies.ToArray();
        Tell(west, east, turn);
        east.SetShadows(1, fromWest, turn);
        east.Tick(turn);
        return west.Tick(turn);
    }

    private static int? MarkedBy(IReadOnlyList<(int PlayerId, WorldState Message)> told, int player) =>
        told.Single(t => t.PlayerId == player).Message.Others.FirstOrDefault(o => o.Marked)?.PlayerId;
}
