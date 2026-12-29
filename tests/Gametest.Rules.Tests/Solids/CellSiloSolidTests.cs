using Gametest.Logic;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Solids;

// The silo is solid to the server: to steps, to sight and to shots. Places are given from its centre.
public class CellSiloSolidTests
{
    private static State At(int x, int z, short heading = 0) => new(Silo.XCm + x, Silo.ZCm + z, heading);

    private static Cell World(params State[] places)
    {
        var cell = new Cell(Ground.SmallWorld) { Silo = true };
        for (var i = 0; i < places.Length; i++)
        {
            cell.Join(i + 1, places[i], "abc");
        }

        return cell;
    }

    private static UpdateResult Step(Cell cell, int id, uint turn, State to) => Step(cell, id, turn, to, out _);

    private static UpdateResult Step(Cell cell, int id, uint turn, State to, out StepRefusal? refusal)
    {
        cell.Tick(turn);
        return cell.Update(id, new PlayerState(turn, to), out refusal);
    }

    private static int[] OthersOf(Cell cell, int id, uint turn) =>
        [.. cell.Tick(turn).Single(t => t.PlayerId == id).Message.Others.Select(o => o.PlayerId)];

    private static void TickThrough(Cell cell, uint from, uint to)
    {
        for (var turn = from; turn <= to; turn++)
        {
            cell.Tick(turn);
        }
    }

    [Fact]
    public void AStepIntoTheSiloOrThroughItIsRefusedAndThePlayerIsPutBack()
    {
        var cell = World(At(-250, 0));
        Assert.Equal(UpdateResult.Updated, Step(cell, 1, 10, At(-200, 0)));
        Assert.Equal(UpdateResult.Refused, Step(cell, 1, 20, At(-100, 0), out var refusal));
        Assert.Equal((StepVerdict.Blocked, At(-200, 0)), (refusal!.Verdict, refusal.PutBack!.State));
        Assert.Equal(UpdateResult.Refused, Step(cell, 1, 40, At(200, 0)));
        Assert.Equal(UpdateResult.Updated, Step(cell, 1, 60, At(-200, 100)));
    }

    [Fact]
    public void AWorldWithoutTheSiloHasNothingThere()
    {
        var cell = new Cell(Ground.SmallWorld);
        cell.Join(1, At(-200, 0), "abc");
        Assert.Equal(UpdateResult.Updated, Step(cell, 1, 10, At(-100, 0)));
    }

    [Fact]
    public void OneWhoStandsInsideItWalksOutAndNotInAgain()
    {
        var cell = World(At(0, 0));
        Assert.Equal(UpdateResult.Updated, Step(cell, 1, 10, At(20, 0)));
        Assert.Equal(UpdateResult.Updated, Step(cell, 1, 20, At(60, 10)));
        Assert.Equal(UpdateResult.Updated, Step(cell, 1, 30, At(190, 10)));
        Assert.Equal(UpdateResult.Refused, Step(cell, 1, 40, At(100, 10)));
    }

    [Fact]
    public void OneTakenUpInsideItAfterATakeOverIsNotStuck()
    {
        var cell = World();
        cell.Expect(7);
        Assert.Equal(UpdateResult.TakenUp, Step(cell, 7, 10, At(40, 0)));
        Assert.Equal(UpdateResult.Updated, Step(cell, 7, 20, At(80, 0)));
        Assert.Equal(UpdateResult.Updated, Step(cell, 7, 30, At(180, 0)));
    }

    private static SavedPlayer Saved(State at) =>
        new(new HandOver(7, at, 100, Place: 2, Helmet: 0, Suit: 100, Body: 0, ShotTurn: 0, Carried: []), 0, 0, 0, 900);

    // The line between the save and the take-up is not the way that was walked, so it may cross the silo; its end may not.
    [Theory]
    [InlineData(-200, 0, 200, 0, UpdateResult.TakenUp)]
    [InlineData(-200, 0, 100, 0, UpdateResult.Refused)]
    [InlineData(-100, 0, 100, 0, UpdateResult.TakenUp)]
    public void OneTakenUpFromASaveMayHaveWalkedRoundIt(int fromX, int fromZ, int toX, int toZ, UpdateResult expected)
    {
        var cell = World();
        cell.Tick(1000);
        cell.Expect(7);
        cell.TakeSave([Saved(At(fromX, fromZ))]);
        Assert.Equal(expected, cell.Update(7, new PlayerState(220, At(toX, toZ))));
    }

    // The same from a bridge: its server fell while it ran round the corner, and half a second went unheard.
    [Theory]
    [InlineData(-190, -60, -60, -190, UpdateResult.TakenUp)]
    [InlineData(-190, -60, 60, -200, UpdateResult.TakenUp)]
    [InlineData(-190, -60, -100, -60, UpdateResult.Refused)]
    public void OneTakenUpFromABridgeMayHaveRunRoundIt(int fromX, int fromZ, int toX, int toZ, UpdateResult expected)
    {
        var cell = World();
        cell.Join(7, At(fromX, fromZ), "abc");
        cell.Tick(1_000);
        cell.Update(7, new PlayerState(1_500, At(fromX, fromZ)));
        cell.Release(7);
        cell.Expect(7);
        cell.Tick(1_004);
        Assert.Equal(expected, cell.Update(7, new PlayerState(1_510, At(toX, toZ))));
    }

    [Fact]
    public void OneWhoStandsStillBehindItIsNotSeenAndOneBesideItIs()
    {
        var cell = World(At(-250, 0), At(250, 0), At(-250, 300));
        TickThrough(cell, 1, 40);
        Assert.Equal([3], OthersOf(cell, 1, 41));
    }

    [Fact]
    public void WithoutTheSiloBothAreSeen()
    {
        var cell = new Cell(Ground.SmallWorld);
        cell.Join(1, At(-250, 0), "abc");
        cell.Join(2, At(250, 0), "abc");
        TickThrough(cell, 1, 40);
        Assert.Equal([2], OthersOf(cell, 1, 41));
    }

    // Player 2 runs to and fro behind the silo: what is heard round it is still perceived.
    [Fact]
    public void OneWhoRunsBehindItIsHeard()
    {
        var cell = World(At(-250, 0), At(250, 0));
        for (var turn = 1u; turn <= 40; turn++)
        {
            cell.Update(2, new PlayerState(turn, At(250, turn % 2 == 0 ? 20 : -20)));
            cell.Tick(turn);
        }

        Assert.Equal([2], OthersOf(cell, 1, 41));
    }

    [Fact]
    public void OneBehindItCannotBeMarked()
    {
        var cell = World(At(-250, 0), At(250, 0));
        TickThrough(cell, 1, 40);
        Assert.Null(cell.Mark(1, cell.Turn));
    }

    // The same two, 8 m apart, before and after the target steps behind the silo.
    [Fact]
    public void AShotAtOneBehindItHitsTheSilo()
    {
        var cell = World(At(-400, 160), At(400, 160));
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        TickThrough(cell, 1, 200);
        Assert.Equal(40, cell.Fire(1)!.Damage);

        Assert.Equal(UpdateResult.Updated, cell.Update(2, new PlayerState(210, At(400, -100))));
        Assert.Equal(UpdateResult.Updated, cell.Update(1, new PlayerState(210, At(-400, 0))));
        TickThrough(cell, 201, 240);
        var suit = cell.SaveOf(2)!.Suit;
        var shot = cell.Fire(1);

        Assert.NotNull(shot);
        Assert.Equal((0, suit), (shot.Damage, cell.SaveOf(2)!.Suit));
    }

    // The lock does not climb while the silo is between.
    [Fact]
    public void ALockOnOneBehindItStandsStill()
    {
        var cell = World(At(-400, 160), At(400, 160));
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        TickThrough(cell, 1, 20);
        cell.Update(2, new PlayerState(30, At(400, -100)));
        cell.Update(1, new PlayerState(30, At(-400, 0)));
        cell.Tick(21);
        var before = cell.Copies.Single(c => c.PlayerId == 1).LockQuality;
        TickThrough(cell, 22, 60);
        Assert.Equal(before, cell.Copies.Single(c => c.PlayerId == 1).LockQuality);
        Assert.InRange(before, 1, 999);
    }

    // Two with the ore between them, one on each side, as near as a body can stand: both lift.
    [Fact]
    public void TwoOneOnEachSideOfItLiftTogether()
    {
        State[] places = [At(-180, 0), At(180, 0)];
        var cell = new Cell(Ground.SmallWorld) { Silo = true, SideBySide = true, TwoHands = true };
        cell.Join(1, places[0], "abc");
        cell.Join(2, places[1], "abc");
        var finished = new List<int>();
        for (var turn = 1u; turn <= 1000; turn++)
        {
            for (var id = 1; id <= 2; id++)
            {
                Assert.Equal(UpdateResult.Updated, cell.Update(id, PlayerState.Of(turn, places[id - 1], false, true, (byte)WorkWay.Fast)));
            }

            cell.Work(turn);
            finished.AddRange(cell.Finished.Select(f => f.Step));
            cell.Tick(turn);
        }

        Assert.Contains(3, finished);
    }
}
