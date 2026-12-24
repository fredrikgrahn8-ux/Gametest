using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// Whoever stands at a backpack takes what it can carry, once, and the rest stays.
public class CellEmptyingTests
{
    // Where the two servers' areas meet, in presets/expedition.
    private const int BorderXCm = -150_000;

    private static readonly State AtSilo = DistressWorld.AtSilo;
    private static readonly State Beside = AtSilo with { ZCm = AtSilo.ZCm + 150 };
    private static readonly int First = Backpacks.IdOf(1, 1);
    private static readonly string Inside = LedgerAccount.Thing(First);

    private static string Row(int player, int row) => LedgerAssets.Crate(Locker.StockOf(player)[row - 1].Id);

    // Player 1 has fallen and woken, and its backpack lies there with 500 ore and its torch.
    private static DistressWorld OneLies(State? at = null, int ore = 500, int[]? rows = null)
    {
        var world = new DistressWorld();
        world.Join(1, at ?? AtSilo, ore, rows ?? [2], BodyState.Downed);
        world.Cell(1).CallForHelp(1);
        world.RunUntil(() => world.IsAwake(1));
        world.Run(25);
        return world;
    }

    private static Emptied Answer(DistressWorld world, int player) => Assert.Single(world.ToldTo<Emptied>(player));

    [Fact]
    public void AnotherTakesAllOfIt()
    {
        var world = OneLies();
        world.Join(2, Beside);

        Assert.Null(world.Empty(2, First));
        world.Run(3);

        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 500, 1), Answer(world, 2));
        Assert.Equal((500, 0), (world.Ore(LedgerAccount.Player(2)), world.Ore(Inside)));
        Assert.Equal([Row(1, 2)], world.Owned(LedgerAccount.Player(2)));
        Assert.Equal(LedgerAccount.Player(1), world.Holder(First));
        var carries = world.Cell(2).BackpackOf(2)!;
        Assert.Equal((500, 1), (carries.Ore, carries.Carried.Length));
        world.Run(60);
        Assert.Equal(0, world.ToldTo<DistressNow>(1).Last().Backpack);
        Assert.DoesNotContain(world.ToldTo<ThingsNear>(2).Last().Things, t => t.Id == First);
        Assert.Equal(new BackpackNear(0, 0, 0, []).Backpack, world.ToldTo<BackpackNear>(2).Last().Backpack);
        world.Holds();
    }

    // What the ledger said before it was emptied may come after it: it lies there no more all the same.
    [Fact]
    public void AnAnswerFromBeforeTheEmptyingDoesNotFillItAgain()
    {
        for (var late = 0; late < Cell.ThingsAskEveryTurns; late++)
        {
            var world = OneLies();
            world.ThingsLate = 3;
            world.Join(2, Beside);
            world.Run(late);
            Assert.Null(world.Empty(2, First));
            world.Run(3);
            for (var i = 0; i < 30; i++)
            {
                Assert.Equal(0, world.ToldTo<BackpackNear>(2).Last().Backpack);
                world.Run(1);
            }

            world.Holds();
        }
    }

    // The way back: the owner itself, with what lay there.
    [Fact]
    public void TheOwnerTakesItsOwnBack()
    {
        var world = OneLies();
        var last = world.Close(1);
        world.Open(1, last with { Place = Beside });
        world.Run(25);

        Assert.Null(world.Empty(1, First));
        world.Run(3);

        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 500, 1), Answer(world, 1));
        Assert.Equal(500, world.Ore(LedgerAccount.Player(1)));
        Assert.Equal([Row(1, 2)], world.Owned(LedgerAccount.Player(1)));
        Assert.Equal(LedgerAccount.Player(1), world.Holder(First));
        world.Holds();
    }

    [Fact]
    public void OneWithLittleRoomTakesAPartAndReadsWhatIsLeft()
    {
        var world = OneLies(rows: []);
        world.Join(2, Beside, 500);

        Assert.Null(world.Empty(2, First));
        world.Run(3);

        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 250, 0, 250, 0, (byte)EmptiedStays.Room), Answer(world, 2));
        Assert.Equal((750, 250), (world.Ore(LedgerAccount.Player(2)), world.Ore(Inside)));
        Assert.Equal(250, world.ToldTo<BackpackNear>(2).Last().Ore);
        world.Run(60);
        Assert.Equal(First, world.ToldTo<DistressNow>(1).Last().Backpack);

        Assert.Equal(new Emptied((byte)EmptiedWhat.NoRoom, 0, 0, 250, 0, (byte)EmptiedStays.Room), world.Empty(2, First));
        world.Holds();
    }

    [Fact]
    public void OneWithNoRoomTakesNothing()
    {
        var world = OneLies(ore: 250);
        world.Join(2, Beside, 750);

        Assert.Equal(new Emptied((byte)EmptiedWhat.NoRoom, 0, 0, 250, 1, (byte)EmptiedStays.Room), world.Empty(2, First));

        world.Run(30);
        Assert.Empty(world.Booked("empty-"));
        world.Holds();
    }

    // Two press in the same turn, each on its own cell server, which both believe it lies full: one gets it.
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void OfTwoWhoPressAtOnceOnTwoServersOneGetsIt(int turnsBetween)
    {
        var world = OneLies(new State(BorderXCm, 40_000, 0));
        world.Join(2, new State(BorderXCm - 150, 40_000, 0));
        world.Join(3, new State(BorderXCm + 150, 40_000, 0));
        Assert.Equal((1, 2), (world.ServerOf(2), world.ServerOf(3)));

        Assert.Null(world.Empty(2, First));
        world.Run(turnsBetween);
        Assert.Null(world.Empty(3, First));
        world.Run(3);

        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 500, 1), Answer(world, 2));
        Assert.Equal(new Emptied((byte)EmptiedWhat.SomebodyWasFirst), Answer(world, 3));
        Assert.Equal((500, 0), (world.Ore(LedgerAccount.Player(2)), world.Ore(LedgerAccount.Player(3))));
        Assert.Empty(world.Cell(3).BackpackOf(3)!.Carried);
        Assert.Single(world.Booked("empty-"));
        world.Run(40);
        Assert.Equal(new Emptied((byte)EmptiedWhat.NotHere), world.Empty(3, First));
        world.Holds();
    }

    [Fact]
    public void OfTwoOnOneServerTheSecondWaitsForTheFirst()
    {
        var world = OneLies();
        world.Join(2, Beside);
        world.Join(3, Beside);

        Assert.Null(world.Empty(2, First));
        Assert.Equal(new Emptied((byte)EmptiedWhat.OneAtATime), world.Empty(3, First));
        Assert.Equal(new Emptied((byte)EmptiedWhat.OneAtATime), world.Empty(2, First));
        world.Run(3);

        Assert.Single(world.Booked("empty-"));
        Assert.Equal(new Emptied((byte)EmptiedWhat.NotHere), world.Empty(3, First));
    }

    [Fact]
    public void OneTooFarAwayTakesNothing()
    {
        var world = OneLies();
        world.Join(2, AtSilo with { ZCm = AtSilo.ZCm + Cell.PickUpReachCm + 1 });

        Assert.Equal(new Emptied((byte)EmptiedWhat.NotHere), world.Empty(2, First));
        Assert.Equal(new Emptied((byte)EmptiedWhat.NotHere), world.Empty(2, Backpacks.IdOf(2, 1)));
        Assert.DoesNotContain(world.ToldTo<BackpackNear>(2), b => b.Backpack != 0);
    }

    [Fact]
    public void OneAtItIsToldWhatLiesInIt()
    {
        var world = OneLies();
        world.Join(2, Beside);

        var near = world.ToldTo<BackpackNear>(2).Last();
        Assert.Equal((First, 1, 500), (near.Backpack, near.Owner, near.Ore));
        Assert.Equal([Locker.StockOf(1)[1].Id], near.Things.Select(t => t.Id));
        var count = world.ToldTo<BackpackNear>(2).Count();
        world.Run(60);
        Assert.Equal(count, world.ToldTo<BackpackNear>(2).Count());
    }

    // The answer is lost: it is asked again, booked once, and what was taken is told once.
    [Fact]
    public void AnEmptyingWhoseAnswerIsLostIsBookedOnce()
    {
        var world = OneLies();
        world.Join(2, Beside);
        world.Unanswered = true;
        Assert.Null(world.Empty(2, First));
        world.Run(25);
        world.Unanswered = false;
        world.Run(15);

        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 500, 1), Answer(world, 2));
        Assert.Single(world.Booked("empty-"));
        Assert.Equal(500, world.Cell(2).BackpackOf(2)!.Ore);
        world.Holds();
    }

    // The server falls between the press and the answer: what the ledger booked is on the player at the next.
    [Fact]
    public void AServersFallAfterAnEmptyingLosesNothing()
    {
        var world = OneLies();
        world.Join(2, Beside);
        Assert.Null(world.Empty(2, First));
        world.RunUntil(() => world.Booked("empty-").Any());
        world.Fall(2);
        world.Run(100);

        Assert.Equal(500, world.Cell(2).BackpackOf(2)!.Ore);
        Assert.Single(world.Cell(2).BackpackOf(2)!.Carried);
        Assert.Equal(new Emptied((byte)EmptiedWhat.NotHere), world.Empty(2, First));
        world.Holds();
    }

    // Two of its own along already, and a third of its own lies there: it stays, as one on the ground would.
    [Fact]
    public void AThirdOfOnesOwnToolsStays()
    {
        var world = OneLies(rows: [2, 3], ore: 100);
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(Gametest.Rules.Ledger.OutpostBookings.TakeFromLocker(Locker.StockOf(1)[0].Id, 1, 2))));
        var last = world.Close(1);
        world.Open(1, last with { Place = Beside });
        world.Run(25);

        Assert.Null(world.Empty(1, First));
        world.Run(3);

        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 100, 1, 0, 1, (byte)EmptiedStays.Along), Answer(world, 1));
        Assert.Equal([Row(1, 3)], world.Owned(Inside));
        Assert.Equal(LedgerAccount.Ground, world.Holder(First));
        Assert.Equal(new Emptied((byte)EmptiedWhat.EnoughAlong, 0, 0, 0, 1, (byte)EmptiedStays.Along), world.Empty(1, First));
        world.Holds();
    }

    // Both at once: the ore for want of room, and its own things for the limit.
    [Fact]
    public void OneIsToldBothReasonsWhenBothStopIt()
    {
        var world = OneLies(rows: [2], ore: 300);
        foreach (var row in new[] { 1, 3 })
        {
            Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(Gametest.Rules.Ledger.OutpostBookings.TakeFromLocker(Locker.StockOf(1)[row - 1].Id, 1, 2))));
        }

        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(Gametest.Rules.Ledger.ThingBookings.TakeOre(1, 400))));
        var last = world.Close(1);
        world.Open(1, last with { Place = Beside });
        world.Run(25);
        var stock = Locker.StockOf(1);
        var room = Backpack.RoomForOre([CrateMeasures.Of(stock[0].Recipe), CrateMeasures.Of(stock[2].Recipe)], 400);
        Assert.InRange(room, 1, 299);

        Assert.Null(world.Empty(1, First));
        world.Run(3);

        var both = (byte)(EmptiedStays.Room | EmptiedStays.Along);
        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, room, 0, 300 - room, 1, both), Answer(world, 1));
        Assert.Equal(new Emptied((byte)EmptiedWhat.NoRoom, 0, 0, 300 - room, 1, both), world.Empty(1, First));
    }

    // A tool on its way out of the hand is in the hand still, but its weight will be in the backpack.
    [Fact]
    public void AToolOnItsWayIntoTheBackpackCountsAsInIt()
    {
        var world = OneLies(rows: []);
        world.Join(2, Beside, 250, [2]);
        var torch = Locker.StockOf(2)[1].Id;
        Assert.Equal(ThingRefusal.None, world.Cell(2).TryPlace(2, torch, (byte)GearPlace.Tool, world.Turn));
        world.Run(40);
        Assert.Equal(GearPlace.Tool, world.Cell(2).PlaceOf(2, torch));
        Assert.Equal(ThingRefusal.None, world.Cell(2).TryPlace(2, torch, 0, world.Turn));

        Assert.Null(world.Empty(2, First));
        world.Run(60);

        Assert.Equal(GearPlace.None, world.Cell(2).PlaceOf(2, torch));
        Assert.InRange(world.Cell(2).CarriedG(2), Backpack.MaxWeightG - 100, Backpack.MaxWeightG);
        world.Holds();
    }

    // The other order: what is on its way out of the backpack that lies there has its room in the one's own already. So with a
    // tool out of the hand, and with a thing off the ground.
    [Fact]
    public void WhatIsOnItsWayOutOfABackpackCountsAsInOnesOwn()
    {
        var world = OneLies(rows: []);
        world.Join(2, Beside, 250, [1, 2]);
        var (tool, torch) = (Locker.StockOf(2)[0].Id, Locker.StockOf(2)[1].Id);
        Assert.Equal(ThingRefusal.None, world.Cell(2).TryPlace(2, torch, (byte)GearPlace.Tool, world.Turn));
        world.PutDown(2, tool);
        world.Run(40);
        Assert.Equal(GearPlace.Tool, world.Cell(2).PlaceOf(2, torch));
        Assert.Equal((1, LedgerAccount.Ground), (world.Cell(2).BackpackOf(2)!.Carried.Length, world.Holder(tool)));

        world.Way = () => 5;
        Assert.Null(world.Empty(2, First));
        world.Run(1);
        Assert.Equal(ThingRefusal.TooHeavy, world.Cell(2).TryPlace(2, torch, 0, world.Turn));
        Assert.Equal(ThingRefusal.TooHeavy, world.Cell(2).TryPickUp(2, tool, world.Turn).Refusal);

        world.Run(60);
        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 500, 0), Answer(world, 2));
        Assert.Equal((GearPlace.Tool, LedgerAccount.Ground), (world.Cell(2).PlaceOf(2, torch), world.Holder(tool)));
        world.Holds();
    }

    // The same with the limit of two: the second is on its way out of the backpack, and the third is not picked up meanwhile.
    [Fact]
    public void WhatIsOnItsWayOutOfABackpackCountsAmongTheTwo()
    {
        var world = OneLies(rows: [2], ore: 0);
        foreach (var row in new[] { 1, 3 })
        {
            Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(Gametest.Rules.Ledger.OutpostBookings.TakeFromLocker(Locker.StockOf(1)[row - 1].Id, 1, 2))));
        }

        var last = world.Close(1);
        world.Open(1, last with { Place = Beside });
        world.Run(25);
        var third = Locker.StockOf(1)[2].Id;
        world.PutDown(1, third);
        world.Run(25);

        world.Way = () => 5;
        Assert.Null(world.Empty(1, First));
        world.Run(1);
        Assert.Equal(ThingRefusal.EnoughAlong, world.Cell(1).TryPickUp(1, third, world.Turn).Refusal);

        world.Run(60);
        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 0, 1), Answer(world, 1));
        Assert.Equal(LedgerAccount.Ground, world.Holder(third));
        world.Holds();
    }

    // What one is picking up off the ground may be the last there is room for.
    [Fact]
    public void WhilePickingSomethingUpOneWaits()
    {
        var world = OneLies();
        world.Join(2, Beside, rows: [2]);
        var torch = Locker.StockOf(2)[1].Id;
        world.PutDown(2, torch);
        world.Run(25);
        Assert.NotNull(world.Cell(2).TryPickUp(2, torch, world.Turn).Booking);

        Assert.Equal(new Emptied((byte)EmptiedWhat.OneAtATime), world.Empty(2, First));
    }

    // The ledger's word of what lies where may overtake its word that the emptying is booked: it is not reckoned twice.
    [Fact]
    public void AnAnswerThatComesBeforeTheBookingsOwnIsNotReckonedTwice()
    {
        var world = OneLies(rows: []);
        world.Join(2, Beside, 500);
        var cell = world.Cell(2);
        var (booking, _) = cell.TryEmpty(2, First, OutpostWorld.By(2), world.Turn);
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(booking!)));

        cell.TakeThings(world.Answer(), world.Turn + 1);
        Assert.Equal(500, cell.OreOf(2));
        Assert.True(cell.SettleDistress(booking!.Key, BookOutcome.Booked, world.Turn));

        Assert.Equal(750, cell.OreOf(2));
        Assert.Equal((250, 250), cell.EmptiedToTell().Select(e => (e.Message.Ore, e.Message.OreLeft)).Single());
    }

    // The next cell server has not told one of any backpack, and says so: the line of the one it stood at goes away.
    [Fact]
    public void WhoHasWalkedAwayWhileItsServerFellIsToldThatNoneIsThere()
    {
        var world = OneLies();
        world.Join(2, Beside);
        Assert.Equal(First, world.ToldTo<BackpackNear>(2).Last().Backpack);
        world.Run(60);

        world.Fall(2);
        world.Walk(2, Beside with { ZCm = Beside.ZCm + 400 });
        world.Run(200);

        Assert.True(Cell.DistanceCm(world.Place(2), AtSilo) > Cell.PickUpReachCm);
        Assert.Equal(0, world.ToldTo<BackpackNear>(2).Last().Backpack);
    }

    private static CrateMeasures Of(int weightG, int volumeMl) => new(100, 100, 100, weightG, volumeMl, 100);

    [Fact]
    public void RoomForOreIsWhatTheWeightOrTheVolumeLeaves()
    {
        Assert.Equal(750, Backpack.RoomForOre([], 0));
        Assert.Equal(250, Backpack.RoomForOre([], 500));
        Assert.Equal(0, Backpack.RoomForOre([], 800));
        Assert.Equal(500, Backpack.RoomForOre([Of(10_000, 1_000)], 0));
        Assert.Equal(100, Backpack.RoomForOre([Of(1_000, 61_000)], 100));
    }
}
