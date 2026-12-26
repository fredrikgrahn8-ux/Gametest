using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// The ore weighs: in the signature, in the step check, in what more fits, and in what the neighbour hears.
public class CellOreWeightTests
{
    private readonly OutpostWorld world = new();

    private static OwnSignature Walking(Cell cell, int player)
    {
        var at = cell.Members.Single(m => m.PlayerId == player).State;
        cell.Update(player, new PlayerState(15, at));
        cell.Update(player, new PlayerState(30, at with { XCm = at.XCm + 500 }));
        return cell.Tick(105).Single(t => t.PlayerId == player).Message.You!.Signature!.Value;
    }

    [Fact]
    public void AShareOfTheSiloIsHeardFortyPercentFurther()
    {
        var cell = world.Cell();
        world.Join(cell, 1, 0);
        world.Join(cell, 2, 500);

        Assert.Equal(20_000, cell.CarriedG(2));
        var (empty, loaded) = (Walking(cell, 1), Walking(cell, 2));
        Assert.Equal((30, 12), (empty.Sound, empty.Vibration));
        Assert.Equal((42, 17), (loaded.Sound, loaded.Vibration));
        Assert.Equal(20, cell.Copies.Single(c => c.PlayerId == 2).LoadKg);
    }

    [Fact]
    public void AFullShareLeavesNoRoomForAHeavyCrate()
    {
        var crates = new[] { (1, OutpostWorld.AtCounter.XCm, OutpostWorld.AtCounter.ZCm, CrateRecipe.Heavy) };
        var cell = new Cell { Outpost = true, GroundThings = crates };
        world.Join(cell, 1, 500);
        world.Join(cell, 2, 0);

        Assert.Equal(ThingRefusal.TooHeavy, cell.TryPickUp(1, 1, 1).Refusal);
        Assert.NotNull(cell.TryPickUp(2, 1, 1).Booking);
    }

    [Fact]
    public void TheLiftedOreWeighsAtOnceAndTheLedgerSetsItRight()
    {
        var (cell, lifters) = Lifted();

        Assert.All(lifters, id => Assert.Equal(500, cell.OreOf(id)));
        Assert.Equal(500, cell.JobOf(1)!.Carried);
        Assert.Equal(20_000, cell.CarriedG(1));

        // An answer while the takes are on their way does not take it from the hands.
        var takes = cell.OreTakes(cell.Turn + 1);
        world.Tell(cell, cell.Turn + 5);
        Assert.Equal(500, cell.OreOf(1));

        foreach (var take in takes)
        {
            Assert.Equal(500, cell.SettleTake(take.Key, world.Book.Book(OutpostWorld.ToTransfer(take))));
        }

        cell.Tick(cell.Turn + 1);
        world.Tell(cell, cell.Turn + 1);
        Assert.Equal((500, 500), (cell.OreOf(1), cell.OreOf(2)));
        world.Holds();
    }

    [Fact]
    public void AServerThatFellAtTheLiftLosesNoOre()
    {
        var (fallen, _) = Lifted();
        var silo = fallen.SiloSave()!;
        var players = fallen.Saves();

        // It fell with one of the two takes booked and the other never sent.
        var first = fallen.OreTakes(fallen.Turn + 1)[0];
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(first)));

        var taker = world.Cell(5_000);
        taker.TakeSave([.. players.Select(p => new SavedPlayer(p, 0, -1, 0, 4_990))]);
        Assert.Equal(SiloTake.Taken, taker.TryTakeSiloSave(silo));
        foreach (var player in players)
        {
            taker.Expect(player.PlayerId);
            taker.Update(player.PlayerId, new PlayerState(1_000_000, player.State));
        }

        foreach (var take in taker.OreTakes(5_000))
        {
            taker.SettleTake(take.Key, world.Book.Book(OutpostWorld.ToTransfer(take)));
        }

        Assert.Empty(taker.OreTakes(5_001));
        Assert.Equal(0, taker.OreTakesRefused);
        world.Tell(taker, 5_010);
        Assert.Equal((500, 500), (taker.OreOf(1), taker.OreOf(2)));
        Assert.Equal((500, 500, 0), (world.Ore("player:1"), world.Ore("player:2"), world.Ore("thing:1000000")));
        world.Holds();
    }

    // Two at the silo who have done all four steps the safe way, in a cell whose takes are not yet booked.
    private static (Cell Cell, int[] Lifters) Lifted()
    {
        var cell = new Cell { Outpost = true, Silo = true, TakesOre = true, TwoHands = true };
        cell.Join(1, new State(Silo.XCm - 200, Silo.ZCm, 0), "abc");
        cell.Join(2, new State(Silo.XCm + 200, Silo.ZCm, 0), "abc");
        uint turn = 0;
        while (cell.Taken.Count == 0)
        {
            turn++;
            Assert.True(turn < 10_000, "the silo was never emptied");
            foreach (var (id, state) in cell.Members)
            {
                cell.Update(id, PlayerState.Of(turn * 2, state, false, true, (byte)WorkWay.Safe));
            }

            cell.Work(turn);
            if (cell.Taken.Count == 0)
            {
                cell.Tick(turn);
            }
        }

        return (cell, [1, 2]);
    }

    [Fact]
    public void OreASaveSaysWasLiftedStaysInTheHandsUntilItsTakeIsBookedAgain()
    {
        var (fallen, _) = Lifted();
        var silo = fallen.SiloSave()!;
        var players = fallen.Saves();
        var taker = world.Cell(5_000);
        taker.TakeSave([.. players.Select(p => new SavedPlayer(p, 0, -1, 0, 4_990))]);
        taker.TryTakeSiloSave(silo);
        foreach (var player in players)
        {
            taker.Expect(player.PlayerId);
            taker.Update(player.PlayerId, new PlayerState(1_000_000, player.State));
        }

        // The ledger, which has heard of neither take, answers before this server has sent them again.
        world.Tell(taker, 5_050);
        Assert.Equal((500, 500), (taker.OreOf(1), taker.OreOf(2)));
    }

    [Theory]
    [InlineData(0, UpdateResult.TakenUp)]
    [InlineData(1_000, UpdateResult.Refused)]
    public void TheOreSlowsTheFirstStepAfterATakeUpToo(int ore, UpdateResult result)
    {
        var fallen = new Cell(Ground.SmallWorld) { Outpost = true };
        fallen.Tick(100);
        world.Join(fallen, 1, ore);
        fallen.Update(1, new PlayerState(50, OutpostWorld.AtCounter));
        var save = fallen.SaveOf(1)!;

        // A second later, further on than anyone with forty kilograms is let, and not than one with none: a step may be a
        // quarter longer than the run.
        var loaded = CarriedLoad.SpeedCmPerSecond(FootSpeeds.RunCmPerSecond, 40_000);
        var step = 5 * (loaded + FootSpeeds.RunCmPerSecond) / 8;
        var taker = new Cell(Ground.SmallWorld) { Outpost = true };
        taker.Tick(200);
        taker.TakeSave([new SavedPlayer(save, 0, -1, 0, 190)]);
        taker.Expect(1);

        Assert.Equal(result, taker.Update(1, new PlayerState(65, OutpostWorld.AtCounter with { XCm = OutpostWorld.AtCounter.XCm + step })));
    }
}
