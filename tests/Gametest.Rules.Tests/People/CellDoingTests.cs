using Gametest.Logic;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;
using Gametest.Rules.Sending;

namespace Gametest.Rules.Tests.People;

// What a player is told that others do: which step each is at, whether it goes on, and what they hold. Players 1 to 4 stand
// round the silo's west side, in sight of each other; places are given from its centre.
public class CellDoingTests
{
    private const int Tool = 5;
    private const int Torch = 7;

    private static readonly State[] Places = [At(-200, 0), At(-200, 100), At(-200, -100), At(-250, 200)];

    private static State At(int x, int z) => new(Silo.XCm + x, Silo.ZCm + z, 0);

    private static Cell World(int count)
    {
        var cell = new Cell(Ground.SmallWorld)
        {
            Silo = true,
            SideBySide = true,
            TwoHands = true,
            GroundThings = [(Tool, Silo.XCm - 200, Silo.ZCm, GearThings.TestTool), (Torch, Silo.XCm - 200, Silo.ZCm, GearThings.CuttingTorch)],
        };
        for (var id = 1; id <= count; id++)
        {
            cell.Join(id, Places[id - 1], "abc");
        }

        return cell;
    }

    // Turns from one to another, the players in the set holding the key; the last tick's messages.
    private static IReadOnlyList<(int PlayerId, WorldState Message)> Turns(Cell cell, uint from, uint to, params int[] holding)
    {
        IReadOnlyList<(int PlayerId, WorldState Message)> last = [];
        for (var turn = from; turn <= to; turn++)
        {
            foreach (var (id, state) in cell.Members)
            {
                cell.Update(id, PlayerState.Of(turn, state, false, holding.Contains(id), (byte)WorkWay.Fast));
            }

            cell.Work(turn);
            last = cell.Tick(turn);
            cell.FinishMoves(turn);
        }

        return last;
    }

    private static Other Seen(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int by, int whom) =>
        tick.Single(t => t.PlayerId == by).Message.Others.Single(o => o.PlayerId == whom);

    private static (int Step, bool Goes, int Job, HandsHold Hands) Doing(IReadOnlyList<(int PlayerId, WorldState Message)> tick, int by, int whom)
    {
        var other = Seen(tick, by, whom);
        return (other.WorkStep, other.WorkGoes, other.WorkJob, (HandsHold)other.Hands);
    }

    private static readonly (int, bool, int, HandsHold) StandsBy = (0, false, 0, HandsHold.Carbine);

    // Who has the hands in something and is at no step of his own.
    private static readonly (int, bool, int, HandsHold) HasLetGo = (0, false, 0, HandsHold.Nothing);

    [Fact]
    public void AWorkerIsToldAtItsStepAndAGuardBesideIsNot()
    {
        var tick = Turns(World(3), 1, 20, 2);

        Assert.Equal((1, true, 0, HandsHold.Nothing), Doing(tick, 1, 2));
        Assert.Equal(StandsBy, Doing(tick, 1, 3));
        Assert.Equal(StandsBy, Doing(tick, 2, 3));
    }

    // A second at the casing has nothing to do there: no step is told. He holds the key all the same, so he has let the carbine go.
    [Fact]
    public void OneWhoHoldsTheKeyAtAStepAnotherWorksIsAtNone()
    {
        var cell = World(3);
        var tick = Turns(cell, 1, 20, 2, 3);
        Assert.Equal((1, true), (Seen(tick, 1, 2).WorkStep, Seen(tick, 1, 2).WorkGoes));
        Assert.Equal(HasLetGo, Doing(tick, 1, 3));

        // Until he lets go of the key.
        Assert.Equal(StandsBy, Doing(Turns(cell, 21, 21, 2), 1, 3));
    }

    [Fact]
    public void TwoWorkersAreEachAtTheirOwnStep()
    {
        var cell = World(3);
        Turns(cell, 1, 400, 2);
        var tick = Turns(cell, 401, 420, 2, 3);

        var steps = new[] { Seen(tick, 1, 2).WorkStep, Seen(tick, 1, 3).WorkStep };
        Assert.Equal([2, 3], steps.Order().Select(s => (int)s));
        Assert.Equal(cell.JobOf(2)!.Step, (byte?)(Seen(tick, 1, 2).WorkStep - 1));
        Assert.Equal(cell.JobOf(3)!.Step, (byte?)(Seen(tick, 1, 3).WorkStep - 1));
    }

    [Fact]
    public void AloneAtTheLiftOneIsAtTheStepAndItDoesNotGoOnAndTwoHoldTheLoad()
    {
        var cell = World(3);
        Turns(cell, 1, 700, 2, 3);
        Assert.Equal((4, false, 0, HandsHold.Nothing), Doing(Turns(cell, 701, 710, 2), 1, 2));

        var tick = Turns(cell, 711, 720, 2, 3);
        Assert.Equal((4, true, 0, HandsHold.Load), Doing(tick, 1, 2));
        Assert.Equal((4, true, 0, HandsHold.Load), Doing(tick, 1, 3));

        // Lifted: nobody is at anything any more. Whoever still holds the key has not taken the carbine up again.
        Assert.Equal(HasLetGo, Doing(Turns(cell, 721, 1000, 2, 3), 1, 2));
        Assert.Equal(StandsBy, Doing(Turns(cell, 1001, 1001, 3), 1, 2));
    }

    [Fact]
    public void ItEndsWhenTheKeyIsLetGo()
    {
        var cell = World(2);
        Turns(cell, 1, 20, 2);
        Assert.Equal(StandsBy, Doing(Turns(cell, 21, 21), 1, 2));
    }

    [Fact]
    public void ItEndsWhenTheWorkerIsDowned()
    {
        var cell = World(2);
        var tick = Turns(cell, 1, 20, 2);
        Assert.Equal(1, Seen(tick, 1, 2).WorkStep);

        cell.Leave(2);
        cell.Adopt(new HandOver(2, Places[1], 20, Suit: 0, Body: (byte)BodyState.Downed));
        Assert.Equal((0, false, 0, HandsHold.Nothing), Doing(Turns(cell, 21, 40, 2), 1, 2));
    }

    [Fact]
    public void OneWhoLeavesIsToldNothingOf()
    {
        var cell = World(2);
        Turns(cell, 1, 20, 2);
        cell.Leave(2);
        Assert.Empty(Turns(cell, 21, 21).Single(t => t.PlayerId == 1).Message.Others);
    }

    // The worker is handed to another server: what it was at ends with the cell that counted it, what it held it still holds.
    [Fact]
    public void ItEndsWhenTheWorkerGoesToAnotherServer()
    {
        var cell = World(3);
        Turns(cell, 1, 20, 2, 3);
        cell.Release(2);
        cell.Release(3);
        var tick = cell.Tick(21);
        Assert.Equal(HasLetGo, Doing(tick, 1, 2));
        Assert.Equal(HasLetGo, Doing(tick, 1, 3));
    }

    // The other server's own players are told of one it only has a shadow of, and no longer when that server has fallen.
    [Fact]
    public void AShadowIsToldTooAndEndsWhenItsServerFalls()
    {
        var home = World(3);
        Turns(home, 1, 20, 2);
        var away = new Cell(Ground.SmallWorld) { Silo = true };
        away.Join(9, Places[3], "abc");
        away.Tick(20);
        away.SetShadows(1, [.. home.CopiesFor(2)], 20);
        var tick = away.Tick(21);
        Assert.Equal((1, true, 0, HandsHold.Nothing), Doing(tick, 9, 2));
        Assert.Equal(StandsBy, Doing(tick, 9, 3));

        away.DropShadowsOf(1);
        Assert.Equal((0, false, 0, HandsHold.Nothing), Doing(away.Tick(22), 9, 2));
    }

    // Nothing more than eyes see: behind the silo a worker is heard at most, and its step is not told.
    [Fact]
    public void BehindTheSiloItIsNotTold()
    {
        // Player 1 has a mark on it from before, so it is still told where it is.
        var cell = World(1);
        cell.Join(2, At(-200, 200), "abc");
        cell.Tick(1);
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        cell.Tick(30);
        Assert.Equal(UpdateResult.Updated, cell.Update(2, new PlayerState(30, At(200, 200))));
        cell.Tick(60);
        Assert.Equal(UpdateResult.Updated, cell.Update(2, new PlayerState(60, At(200, 0))));
        var tick = Turns(cell, 61, 90, 2);

        Assert.True(cell.JobOf(2)!.Working);
        Assert.Equal((0, false, 0, HandsHold.NotTold), Doing(tick, 1, 2));
    }

    [Fact]
    public void WhatIsInTheToolHandIsToldAndTheCarbineWhileAShotShows()
    {
        var cell = World(1);
        cell.Tick(1);
        cell.Adopt(new HandOver(2, Places[1], 1, Carried: [Torch], Places: [(byte)GearPlace.Tool]));
        cell.Adopt(new HandOver(3, Places[2], 1, Carried: [Tool], Places: [(byte)GearPlace.Tool]));
        cell.Adopt(new HandOver(4, Places[3], 1, Carried: [], Places: []));
        var tick = Turns(cell, 2, 3, 2);
        Assert.Equal((1, true, 0, HandsHold.Torch), Doing(tick, 1, 2));
        Assert.Equal((0, false, 0, HandsHold.Tool), Doing(tick, 1, 3));
        Assert.Equal(StandsBy, Doing(tick, 1, 4));

        Assert.NotNull(cell.Mark(3, cell.Turn));
        Assert.NotNull(cell.Fire(3));
        Assert.Equal(HandsHold.Carbine, (HandsHold)Seen(cell.Tick(4), 1, 3).Hands);
        Turns(cell, 5, 4 + AimedShot.ShowsForTurns);
        Assert.Equal(HandsHold.Tool, (HandsHold)Seen(cell.Tick(5 + AimedShot.ShowsForTurns), 1, 3).Hands);
    }

    // He fires and goes to work in the turn after: he has let the carbine go then, though his shot shows still. What he holds at his own step is what he works with.
    [Theory]
    [InlineData(Tool, HandsHold.Tool)]
    [InlineData(0, HandsHold.Nothing)]
    public void WhoGoesToWorkJustAfterAShotHasLetTheCarbineGo(int has, HandsHold told)
    {
        var cell = World(1);
        cell.Tick(1);
        cell.Adopt(new HandOver(2, Places[1], 1, Carried: has == 0 ? [] : [has], Places: has == 0 ? [] : [(byte)GearPlace.Tool]));
        Turns(cell, 2, 3);
        Assert.NotNull(cell.Mark(2, cell.Turn));
        Assert.NotNull(cell.Fire(2));
        Assert.Equal(StandsBy, Doing(Turns(cell, 4, 4), 1, 2));

        Assert.Equal((1, true, 0, told), Doing(Turns(cell, 5, 6, 2), 1, 2));

        // Let go again, and it shows still.
        Assert.Equal(StandsBy, Doing(Turns(cell, 7, 7), 1, 2));
    }

    // Over the wire: sent when it changes, once, and shown by the client's view.
    [Fact]
    public void TheClientsViewHasItAndItIsSentOnlyWhenItChanges()
    {
        var outbox = new Outbox(1);
        var view = new View(1);
        Other[] stands = [new(2, At(0, 300), Hands: (byte)HandsHold.Torch)];
        Other[] works = [stands[0] with { WorkStep = 3, WorkGoes = true, WorkJob = 1 }];

        Assert.Equal(1, Rares(new WorldState(1, stands)));
        Assert.Equal(0, Rares(new WorldState(2, stands)));
        Assert.Equal(1, Rares(new WorldState(3, works)));
        Assert.Equal(0, Rares(new WorldState(4, works)));
        Assert.Equal(1, Rares(new WorldState(5, stands)));
        Assert.Equal(1, Rares(new WorldState(6, [stands[0] with { Strolls = true }])));

        int Rares(WorldState full)
        {
            var sent = outbox.Next(full, At(0, 0)).ToList();
            var shown = sent.Select(s => view.Take(Codec.Decode(Codec.Encode(s.Message)))).Last(t => t is not null)!.Value.Snapshot;
            Assert.Equal(full.Others[0], Assert.Single(shown.Others));
            Assert.All(sent.Where(s => s.Message is Rarely), s => Assert.True(s.Reliable));
            return sent.Count(s => s.Message is Rarely);
        }
    }
}
