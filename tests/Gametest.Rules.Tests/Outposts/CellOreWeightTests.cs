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
    public void TheOreWeighsWhenTheLedgerHasBookedItAndNotBefore()
    {
        var cell = Lifted();
        Assert.Equal((0, 0, 0), (cell.CarriedG(1), cell.CarriedG(2), cell.JobOf(1)!.Carried));

        foreach (var player in new[] { 1, 2 })
        {
            var (take, _) = cell.TryFetchOre(player, OutpostWorld.By(), cell.Turn, 500);

            // An answer while it is on its way gives it nobody: the bag is as it was.
            world.Tell(cell, cell.Turn + 5);
            Assert.Equal((0, 0), (cell.OreOf(player), cell.CarriedG(player)));

            Assert.True(cell.SettleFetch(take!.Key, world.Book.Book(OutpostWorld.ToTransfer(take)), cell.Turn));
            Assert.Equal((500, 20_000), (cell.OreOf(player), cell.CarriedG(player)));
        }

        Assert.Equal(500, cell.JobOf(1)!.Carried);
        cell.Tick(cell.Turn + 1);
        world.Tell(cell, cell.Turn + 1);
        Assert.Equal((500, 500, 0), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
        world.Holds();
    }

    // It fell with the silo saved as the lift left it, one take booked of which it never heard, and the other never asked for.
    [Fact]
    public void AServerThatFellAtTheLiftLosesNoOre()
    {
        var fallen = Lifted();
        var silo = fallen.SiloSave()!;
        var players = fallen.Saves();
        var (first, _) = fallen.TryFetchOre(1, OutpostWorld.By(), fallen.Turn, 500);
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(first!)));

        var taker = TakenOver(silo, players);
        world.Tell(taker, 5_010);
        Assert.Equal((500, 0, 500), (taker.OreOf(1), taker.OreOf(2), taker.SiloOre));

        var (second, _) = taker.TryFetchOre(2, OutpostWorld.By(2), 5_011);
        Assert.Equal(500, second!.Amount);
        Assert.True(taker.SettleFetch(second.Key, world.Book.Book(OutpostWorld.ToTransfer(second)), 5_011));
        Assert.Equal((500, 500, 0), (taker.OreOf(1), taker.OreOf(2), taker.SiloOre));
        Assert.Equal((500, 500, 0), (world.Ore("player:1"), world.Ore("player:2"), world.Ore("thing:1000000")));
        world.Holds();
    }

    // Another server, at turn 5000, with the saves of one that fell.
    private Cell TakenOver(SavedSilo silo, IReadOnlyList<HandOver> players)
    {
        var taker = world.Cell(5_000);
        taker.TakeSave([.. players.Select(p => new SavedPlayer(p, 0, -1, 0, 4_990))]);
        Assert.Equal(SiloTake.Taken, taker.TryTakeSiloSave(silo));
        foreach (var player in players)
        {
            taker.Expect(player.PlayerId);
            taker.Update(player.PlayerId, new PlayerState(1_000_000, player.State));
        }

        return taker;
    }

    // Two at the silo who have done all four steps the safe way: it stands open, with all it held.
    private static Cell Lifted()
    {
        var cell = new Cell { Outpost = true, Silo = true, TakesOre = true, TwoHands = true };
        cell.Join(1, new State(Silo.XCm - 200, Silo.ZCm, 0), "abc");
        cell.Join(2, new State(Silo.XCm + 200, Silo.ZCm, 0), "abc");
        uint turn = 0;
        while (cell.SiloSave()!.Done.Length < Silo.Steps.Count)
        {
            turn++;
            Assert.True(turn < 10_000, "the silo was never opened");
            foreach (var (id, state) in cell.Members)
            {
                cell.Update(id, PlayerState.Of(turn * 2, state, false, true, (byte)WorkWay.Safe));
            }

            cell.Work(turn);
            Assert.Empty(cell.OreLosses(turn));
            cell.Tick(turn);
        }

        Assert.Equal((0, 0, Silo.Ore), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
        return cell;
    }

    // Saves from when the lift gave the ore out, by a server that fell before the ledger had heard of it: the silo's save says that the two
    // hold it, and their own say so too. The ledger has it all in the silo, and there it lies.
    [Fact]
    public void OreThatAnOlderSaveSaysWasLiftedLiesWhereTheLedgerHasIt()
    {
        var fallen = Lifted();
        var silo = fallen.SiloSave()! with { Ore = 0, Holders = [1, 2], HeldOre = [500, 500], OneAnchor = [false, false] };
        var taker = TakenOver(silo, [.. fallen.Saves().Select(p => p with { Ore = 500 })]);

        world.Tell(taker, 5_050);

        Assert.Equal((0, 0, Silo.Ore), (taker.OreOf(1), taker.OreOf(2), taker.SiloOre));
        Assert.Equal(750, taker.TryFetchOre(1, OutpostWorld.By(2), 5_051).Booking!.Amount);
        world.Holds();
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
