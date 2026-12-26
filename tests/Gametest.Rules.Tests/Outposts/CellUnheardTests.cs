using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// Who opens the game with a full backpack has nothing as far as the cell knows, until the ledger has said what it holds. In that
// time nothing goes into the backpack, by none of the five ways; and nobody waits for longer.
public class CellUnheardTests
{
    private const int MostOre = 750;

    private static readonly State AtTheOpenSilo = new(Silo.XCm - 250, Silo.ZCm, 9_000);
    private static readonly Emptied Waits = new((byte)EmptiedWhat.OneAtATime);

    // Open with 25 left, and none of the lift's own takes still to be booked again, since a fetch waits for those.
    private static readonly SavedSilo Open = new([0, 1, 2, 3], 25, 100, 100, 0, false, 0, [], [], []);

    private static DistressWorld Again(DistressWorld world, int player)
    {
        world.Open(player, world.Close(player));
        Assert.Equal(0, world.Cell(player).OreOf(player));
        return world;
    }

    private static void HoldsWhatItCan(DistressWorld world, int player)
    {
        world.Run(60);
        Assert.Equal(MostOre, world.Ore(LedgerAccount.Player(player)));
        Assert.InRange(world.Cell(player).CarriedG(player), 0, Backpack.MaxWeightG);
        world.Holds();
    }

    [Fact]
    public void ItFetchesNothingFromTheSilo()
    {
        var world = new DistressWorld();
        world.OpenSilo(MostOre, 225);
        world.Join(1, AtTheOpenSilo);
        Again(world, 1);

        Assert.Equal(Waits, world.Fetch(1));
        world.Run((int)Cell.ThingsAskEveryTurns + 1);
        Assert.Equal((byte)EmptiedWhat.NoRoom, world.Fetch(1)!.What);
        HoldsWhatItCan(world, 1);
    }

    [Fact]
    public void ItTakesNothingOutOfABackpack()
    {
        var world = new DistressWorld();
        world.Join(1, DistressWorld.AtSilo, 200, [], BodyState.Downed);
        world.Cell(1).CallForHelp(1);
        world.RunUntil(() => world.IsAwake(1));
        world.Join(2, DistressWorld.AtSilo with { ZCm = DistressWorld.AtSilo.ZCm + 150 }, MostOre);
        Again(world, 2);

        Assert.Equal(Waits, world.Empty(2, Backpacks.IdOf(1, 1)));
        world.Run((int)Cell.ThingsAskEveryTurns + 1);
        Assert.Equal((byte)EmptiedWhat.NoRoom, world.Empty(2, Backpacks.IdOf(1, 1))!.What);
        HoldsWhatItCan(world, 2);
    }

    [Fact]
    public void ItPicksNothingUp()
    {
        var world = new DistressWorld();
        world.Join(1, DistressWorld.AtSilo, 0, [2]);
        world.PutDown(1, Locker.StockOf(1)[1].Id);
        world.Join(2, DistressWorld.AtSilo with { ZCm = DistressWorld.AtSilo.ZCm + 150 }, MostOre);
        Again(world, 2);

        Assert.Equal(ThingRefusal.NotFree, world.PickUp(2, Locker.StockOf(1)[1].Id));
        world.Run((int)Cell.ThingsAskEveryTurns + 1);
        Assert.Equal(ThingRefusal.TooHeavy, world.PickUp(2, Locker.StockOf(1)[1].Id));
        HoldsWhatItCan(world, 2);
    }

    // Into the locker is no matter of room, and the backpack is not known to hold anything to put there.
    [Fact]
    public void ItTakesNothingOutOfItsLocker()
    {
        var (world, locker) = (new DistressWorld(), Gametest.Logic.Outposts.Outpost.Of(OutpostPlace.Locker));
        world.Join(1, new State(locker.XCm, locker.ZCm, 0), MostOre);
        world.Run((int)Cell.ThingsAskEveryTurns + 1);
        Again(world, 1);

        var torch = Locker.StockOf(1)[1].Id;
        Assert.Equal(ThingRefusal.NotFree, world.Cell(1).TryMoveLocker(1, torch, true, world.Turn).Refusal);
        world.Run((int)Cell.ThingsAskEveryTurns + 1);
        Assert.Equal(ThingRefusal.TooHeavy, world.Cell(1).TryMoveLocker(1, torch, true, world.Turn).Refusal);
        HoldsWhatItCan(world, 1);
    }

    [Fact]
    public void NobodyGivesItAnything()
    {
        var world = new DistressWorld();
        world.Join(1, DistressWorld.AtSilo, 0, [2]);
        world.Join(2, DistressWorld.AtSilo with { ZCm = DistressWorld.AtSilo.ZCm + 150 }, MostOre);
        world.Run((int)Cell.ThingsAskEveryTurns + 1);
        Again(world, 2);

        var torch = Locker.StockOf(1)[1].Id;
        Assert.Equal(ThingRefusal.NotFree, world.Cell(1).TryGive(1, torch, 2, world.Turn).Refusal);
        world.Run((int)Cell.ThingsAskEveryTurns + 1);
        Assert.Equal(ThingRefusal.TooHeavy, world.Cell(1).TryGive(1, torch, 2, world.Turn).Refusal);
        HoldsWhatItCan(world, 2);
    }

    // What is out of reach is told as that, as ever.
    [Fact]
    public void ItIsStillToldWhatIsOutOfReach()
    {
        var world = new DistressWorld();
        world.OpenSilo();
        world.Join(1, AtTheOpenSilo with { XCm = Silo.XCm - 700 });
        Again(world, 1);
        Assert.Equal((byte)EmptiedWhat.NotHere, world.Fetch(1)!.What);
        Assert.Equal(ThingRefusal.OutOfReach, world.PickUp(1, 0));
    }

    // Where only crates lie the ledger is asked for the things alone, and its answer says nothing of ore.
    [Fact]
    public void WhereOnlyCratesLieTheFirstAnswerIsEnough()
    {
        var cell = new Cell { GroundThings = [(1, 100, 0, CrateRecipe.First)] };
        cell.Join(1, new State(0, 0, 0), "abc", unheard: true);
        Assert.True(cell.AsksThings(Cell.ThingsAskEveryTurns));
        Assert.Equal(ThingRefusal.NotFree, cell.TryPickUp(1, 0, 1).Refusal);

        // One from before it came says nothing of it.
        cell.TakeThings(new ThingsReply([]), 0);
        Assert.Equal(ThingRefusal.NotFree, cell.TryPickUp(1, 0, 2).Refusal);
        cell.TakeThings(new ThingsReply([]), 1);
        Assert.NotNull(cell.TryPickUp(1, 0, 3).Booking);
    }

    // An answer that its holdings do not follow, since something of its is on its way, does not count: the next one does.
    [Fact]
    public void WhoComesBackWithAFetchOnItsWayWaitsForWhatTheLedgerSaysAfterIt()
    {
        var world = new DistressWorld();
        world.OpenSilo(700, 100);
        world.Join(1, AtTheOpenSilo);
        world.Unanswered = true;
        Assert.Null(world.Fetch(1));
        world.Run(1);
        Again(world, 1);
        world.Cell(1).TakeThings(world.Answer(), world.Turn + 1);
        world.Unanswered = false;
        world.RunUntil(() => world.ToldTo<Emptied>(1).Any());
        Assert.Equal(Waits, world.Fetch(1));
        HoldsWhatItCan(world, 1);
        Assert.Equal((byte)EmptiedWhat.NoRoom, world.Fetch(1)!.What);
    }

    // Whoever comes from another server, or is taken up after one fell, brought along what it has, and is not to wait.
    [Fact]
    public void WhoIsHandedOverDoesNotWait()
    {
        var world = new DistressWorld();
        world.OpenSilo();
        world.Join(1, AtTheOpenSilo);
        var next = new Cell { Outpost = true, Silo = true, TakesOre = true, SideBySide = true, TwoHands = true };
        next.Tick(world.Turn);
        Assert.Equal(SiloTake.Taken, next.TryTakeSiloSave(Open));
        next.Adopt(world.Cell(1).Release(1)!);
        Assert.NotNull(next.TryFetchOre(1, OutpostWorld.By(), world.Turn).Booking);
    }

    [Fact]
    public void WhoIsTakenUpAfterAServersFallDoesNotWait()
    {
        var world = new DistressWorld();
        world.OpenSilo();
        world.Join(1, AtTheOpenSilo);
        world.Run((int)Cell.SaveEveryTurns);
        world.Fall(2, Open);
        world.RunUntil(() => world.Has(1));
        Assert.Null(world.Fetch(1));
    }
}
