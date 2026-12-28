using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Saving;
using Gametest.Rules.Tests.Outposts;

namespace Gametest.Rules.Tests.People;

// What a player does not want is gone for good, and its charge with it, once the ledger has booked it and not before.
public class CellThrowingAwayTests
{
    private const int Crate = 1;
    private const int Pack = 18;
    private const int OtherPack = 19;
    private const int Cassette = 20;
    private static readonly State At = new(Silo.XCm - 250, Silo.ZCm, 9_000);
    private static readonly State Beside = At with { ZCm = At.ZCm + 150 };
    private static readonly Emptied Waits = new((byte)EmptiedWhat.OneAtATime);

    private static int Tool(int player) => Locker.StockOf(player)[0].Id;

    private static int PackOf(int player) => Locker.StockOf(player)[2].Id;

    private static long Has(DistressWorld world, int player) => world.Ore(LedgerAccount.Player(player));

    private static ThingRefusal Throws(DistressWorld world, int player, int thing)
    {
        var refusal = ThingRefusal.None;
        world.Press(player, (cell, by) =>
        {
            var action = cell.TryThrowAway(player, thing, by, world.Turn);
            refusal = action.Refusal;
            return action.Booking;
        });
        return refusal;
    }

    private static Emptied? ThrowsOre(DistressWorld world, int player, int ore)
    {
        Emptied? told = null;
        world.Press(player, (cell, by) =>
        {
            (var booking, told) = cell.TryThrowOreAway(player, ore, by, world.Turn);
            return booking;
        });
        return told;
    }

    [Fact]
    public void ItIsGoneAndLiesNowhere()
    {
        var world = new DistressWorld();
        world.Join(1, At, rows: [1, 3]);
        world.Join(2, Beside);
        world.Way = () => 5;

        Assert.Equal(ThingRefusal.None, Throws(world, 1, Tool(1)));
        world.Run(4);
        Assert.Equal([Tool(1), PackOf(1)], world.Cell(1).CarriedBy(1).Order());
        Assert.Equal(ThingRefusal.NotFree, Throws(world, 1, Tool(1)));
        world.Run(60);

        Assert.Equal(BoxBookings.ThrownAway, world.Holder(Tool(1)));
        Assert.Equal([PackOf(1)], world.Cell(1).CarriedBy(1));
        Assert.Equal([PackOf(1)], world.ToldTo<BackpackNow>(1).Last().Carried.Select(t => t.Id));
        Assert.DoesNotContain(world.ToldTo<ThingsNear>(2).SelectMany(t => t.Things), t => t.Id == Tool(1));
        Assert.DoesNotContain(Tool(1), world.Cell(1).InLockerOf(1));
        Assert.Equal(0, world.Cell(1).JobOf(1)!.Inside);
        Assert.Single(world.Booked("throw-"));
        world.Holds();

        // And nobody gets it back.
        Assert.Equal(ThingRefusal.NotYours, Throws(world, 1, Tool(1)));
        Assert.NotEqual(ThingRefusal.None, world.PickUp(2, Tool(1)));
        world.Run(60);
        Assert.Equal([PackOf(1)], world.Cell(1).CarriedBy(1));
        Assert.Empty(world.Cell(2).CarriedBy(2));
    }

    [Theory]
    [InlineData(10_000)]
    [InlineData(7_250)]
    [InlineData(0)]
    public void ACassetteTakesItsChargeWithIt(int wh)
    {
        var bag = new Bag((Cassette, CellThings.Cassette, wh), (Pack, CellThings.Pack, 900));

        var booking = bag.Throws(Cassette).Booking!;
        Assert.Equal(new BookExpect(LedgerAccount.Thing(Cassette), LedgerAssets.Cells, wh), Assert.Single(booking.Expects));
        Assert.Equal(BookOutcome.Booked, bag.Settles(booking));

        Assert.Equal([Pack], bag.Cell.CarriedBy(1));
        Assert.Equal((0, 900), (bag.Cell.ChargeOf(Cassette), bag.Cell.ChargeOf(Pack)));
        Assert.Equal((0L, (long)wh), (bag.Wh(LedgerAccount.Thing(Cassette)), bag.Wh(BoxBookings.ThrownAway)));
        Assert.True(bag.World.Book.Sum().Holds);
        bag.Hears();
        Assert.Equal([Pack], bag.Cell.CarriedBy(1));
    }

    // Its server fell just after, and the next has it from a save where the player still has it.
    [Fact]
    public void AnOlderSaveDoesNotBringItBack()
    {
        var world = new DistressWorld();
        world.Join(1, At, ore: 60, rows: [1, 3]);
        world.RunUntil(() => Cell.SavesAt(world.Turn));
        world.Run(1);

        Throws(world, 1, PackOf(1));
        world.Run(2);
        ThrowsOre(world, 1, 50);
        world.Run(2);
        Assert.Equal((10, 1), (world.Cell(1).OreOf(1), world.Cell(1).CarriedBy(1).Count));
        world.Fall(2);
        world.RunUntil(() => world.Has(1));
        world.Run(60);

        Assert.Equal([Tool(1)], world.Cell(1).CarriedBy(1));
        Assert.Equal((10, 10L), (world.Cell(1).OreOf(1), Has(world, 1)));
        Assert.Equal([Tool(1)], world.ToldTo<BackpackNow>(1).Last().Carried.Select(t => t.Id));
        Assert.Equal(BoxBookings.ThrownAway, world.Holder(PackOf(1)));
        world.Holds();
    }

    // The same with a lit lamp, which draws from it before the ledger has said that it is gone: that is burned from nothing.
    [Fact]
    public void WhatALampDrawsFromOneThatIsGoneIsNotBooked()
    {
        var bag = new Bag((Cassette, CellThings.Cassette, 10_000));
        var older = bag.Cell.Saves().ToArray();
        Assert.Equal(BookOutcome.Booked, bag.Settles(bag.Throws(Cassette).Booking!));

        var next = bag.Cell = bag.NewCell(bag.Cell.Turn);
        next.TakeSave([.. older.Select(s => new SavedPlayer(s, 0, 0, 0, next.Turn, 1))]);
        next.Expect(1);
        bag.Steps(12);
        Assert.Equal([Cassette], next.CarriedBy(1));
        Assert.Equal(ThingRefusal.NotFree, bag.Throws(Cassette).Refusal);
        BookRequest[] lumps = [];
        while (lumps.Length == 0)
        {
            bag.Steps(1);
            lumps = [.. next.Lumps(next.Turn, 1, 20, 10)];
        }

        Assert.All(lumps, l => Assert.Equal(BookOutcome.Lacking, bag.World.Book.Book(OutpostWorld.ToTransfer(l))));
        Assert.All(lumps, l => next.SettleLump(l.Key, BookOutcome.Lacking));
        bag.Hears();
        Assert.Empty(next.CarriedBy(1));
        Assert.Equal((0, 10_000L), (next.LampOf(1), bag.Wh(BoxBookings.ThrownAway)));
        Assert.True(bag.World.Book.Sum().Holds);
    }

    // Lit, and not a watt-hour drawn yet: it is the lamp's all the same. The other one is not.
    [Fact]
    public void TheLampsOwnCellIsNotThrown()
    {
        var bag = new Bag((Pack, CellThings.Pack, 900), (OtherPack, CellThings.Pack, 800));
        bag.Steps(1);
        Assert.Equal((Pack, 900), (bag.Cell.LampOf(1), bag.Cell.ChargeOf(Pack)));

        Assert.Equal(ThingAction.Refused(ThingRefusal.NotFree), bag.Throws(Pack));
        Assert.Equal(BookOutcome.Booked, bag.Settles(bag.Throws(OtherPack).Booking!));
        Assert.Equal(Pack, bag.Cell.LampOf(1));
    }

    // Its lamp is out, but what it drew is not booked yet: the ledger has more in it than is said here. It can be thrown when it is.
    [Fact]
    public void ACellTheLampDrewFromWaitsForItsLump()
    {
        var bag = new Bag((Pack, CellThings.Pack, 900));
        bag.Steps(12);
        bag.Steps(2, lamp: false);
        Assert.Equal((0, 899), (bag.Cell.LampOf(1), bag.Cell.ChargeOf(Pack)));
        Assert.Equal(ThingRefusal.NotFree, bag.Throws(Pack).Refusal);

        BookRequest[] lumps = [];
        while (lumps.Length == 0)
        {
            bag.Steps(1, lamp: false);
            lumps = [.. bag.Cell.Lumps(bag.Cell.Turn, 1, 10, 10)];
        }

        Assert.Equal(ThingRefusal.NotFree, bag.Throws(Pack).Refusal);
        Assert.Equal(BookOutcome.Booked, bag.World.Book.Book(OutpostWorld.ToTransfer(Assert.Single(lumps))));
        Assert.True(bag.Cell.SettleLump(lumps[0].Key, BookOutcome.Booked));
        Assert.Equal(BookOutcome.Booked, bag.Settles(bag.Throws(Pack).Booking!));
        Assert.Equal(899, bag.Wh(BoxBookings.ThrownAway));
    }

    // From the press on the charge stands still: the lamp takes the next cell, or goes out. Refused, it is the lamp's again.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheLampDoesNotDrawFromWhatIsOnItsWayOut(bool away)
    {
        var bag = new Bag((Pack, CellThings.Pack, 900), (OtherPack, CellThings.Pack, 800));
        var booking = away ? bag.Throws(Pack).Booking! : bag.Puts(Pack).Booking!;
        bag.Steps(20);
        Assert.Equal((OtherPack, 900, 798), (bag.Cell.LampOf(1), bag.Cell.ChargeOf(Pack), bag.Cell.ChargeOf(OtherPack)));

        bag.Cell.Settle(booking.Key, BookOutcome.Changed, bag.Cell.Turn);
        Assert.Equal(Pack, bag.Cell.LampOf(1));
        Assert.Equal([Pack, OtherPack], bag.Cell.CarriedBy(1).Order());
    }

    // Into the silo goes also the one the lamp draws from: it goes out, and what it drew is burned from it there.
    [Fact]
    public void TheLampsOwnCellMayBePutInTheSilo()
    {
        var bag = new Bag((Pack, CellThings.Pack, 900));
        bag.Steps(12);
        Assert.Equal(Pack, bag.Cell.LampOf(1));

        var booking = bag.Puts(Pack).Booking!;
        Assert.Equal(0, bag.Cell.LampOf(1));
        Assert.Equal(BookOutcome.Booked, bag.Settles(booking));
        Assert.Empty(bag.Cell.CarriedBy(1));
        Assert.Equal(899, bag.Cell.ChargeOf(Pack));
    }

    [Fact]
    public void WhatIsWornIsNotThrown()
    {
        var world = new DistressWorld();
        world.Join(1, At, rows: [1]);
        var cell = world.Cell(1);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Tool(1), (byte)GearPlace.Tool, world.Turn));
        Assert.Equal(ThingRefusal.Busy, Throws(world, 1, Tool(1)));
        world.Run(40);
        Assert.Equal(ThingRefusal.DoesNotGoThere, Throws(world, 1, Tool(1)));

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Tool(1), 0, world.Turn));
        Assert.Equal(ThingRefusal.Busy, Throws(world, 1, Tool(1)));
        world.Run(40);
        Assert.Empty(world.Booked("throw-"));
        Assert.Equal(ThingRefusal.None, Throws(world, 1, Tool(1)));

        // And one on its way out is not put on.
        Assert.Equal(ThingRefusal.NotFree, cell.TryPlace(1, Tool(1), (byte)GearPlace.Tool, world.Turn));
    }

    [Fact]
    public void WhatOneDoesNotHaveIsNotThrown()
    {
        var world = new DistressWorld();
        world.Join(1, At, rows: [1]);
        world.Join(2, Beside, ore: 100, rows: [1]);
        var (cell, by) = (world.Cell(1), OutpostWorld.By(2));

        foreach (var thing in new[] { Tool(2), Backpacks.IdOf(1, 1), 0, -3, 9_999 })
        {
            Assert.Equal(ThingRefusal.NotYours, Throws(world, 1, thing));
        }

        Assert.Equal(ThingAction.Ignored, cell.TryThrowAway(9, Tool(1), by, world.Turn));
        Assert.Equal(default, cell.TryThrowOreAway(9, 50, by, world.Turn));
        Assert.Equal(default, cell.TryThrowOreAway(2, 0, by, world.Turn));
        Assert.Equal(default, cell.TryThrowOreAway(2, -5, by, world.Turn));
        Assert.Equal((null, new((byte)EmptiedWhat.NotHere)), cell.TryThrowOreAway(1, 50, by, world.Turn));

        // Nor by one who is down.
        world.ShootDown(1, 2);
        Assert.Equal(ThingAction.Ignored, cell.TryThrowAway(1, Tool(1), by, world.Turn));
        world.ShootDown(2, Third(world));
        Assert.Equal(default, cell.TryThrowOreAway(2, 50, by, world.Turn));
        world.Run(5);
        Assert.Empty(world.Booked("throw-"));

        static int Third(DistressWorld world)
        {
            world.Join(3, Beside with { ZCm = Beside.ZCm + 150 });
            return 3;
        }
    }

    // Brought along from another server, and this one knows nothing of what it is: its bag does not show it, so it is not thrown.
    [Fact]
    public void AThingNobodyKnowsIsNotThrown()
    {
        var bag = new Bag((Pack, CellThings.Pack, 900));
        bag.Cell.Adopt(new HandOver(2, Beside, 1, Carried: [99]));
        Assert.Equal(ThingRefusal.NotFree, bag.Cell.TryThrowAway(2, 99, OutpostWorld.By(), bag.Cell.Turn).Refusal);
    }

    // At most a square at a time, and never more than one has. The silo's own ore has nothing to do with it.
    [Theory]
    [InlineData(200, 50, 50)]
    [InlineData(200, 500, 50)]
    [InlineData(200, 1, 1)]
    [InlineData(20, 50, 20)]
    public void ASquareOfOreIsGone(int has, int asked, int gone)
    {
        var world = new DistressWorld();
        world.Join(1, At, ore: has);

        Assert.Null(ThrowsOre(world, 1, asked));
        Assert.Equal(has, world.Cell(1).OreOf(1));
        world.Run(3);
        Assert.Equal((has - gone, (long)gone), (world.Cell(1).OreOf(1), world.Ore(BoxBookings.ThrownAway)));
        Assert.Equal(has - gone, world.ToldTo<BackpackNow>(1).Last().Ore);
        world.Run(60);

        Assert.Equal((has - gone, (long)(has - gone)), (world.Cell(1).OreOf(1), Has(world, 1)));
        Assert.Empty(world.ToldTo<Emptied>(1));
        world.Holds();
    }

    // The key of ore names no square: a second press in the same turn would have the first one's key, and be lost without a word.
    [Fact]
    public void TwoOrePressesInOneTurnAreOne()
    {
        var world = new DistressWorld();
        world.Join(1, At, ore: 200);
        world.Join(2, Beside, ore: 200);

        Assert.Null(ThrowsOre(world, 1, 50));
        Assert.Equal(Waits, ThrowsOre(world, 1, 30));
        Assert.Null(ThrowsOre(world, 2, 50));
        world.Run(3);
        Assert.Equal([50, 50], world.Booked("throw-ore-").Select(b => b.Amount));
        Assert.Equal((150, 150), (world.Cell(1).OreOf(1), world.Cell(2).OreOf(2)));

        // The next is another, in a turn of its own.
        Assert.Null(ThrowsOre(world, 1, 30));
        world.Run(3);
        Assert.Equal((120, 120L), (world.Cell(1).OreOf(1), Has(world, 1)));
    }

    // Things have keys of their own, so a pile goes in one turn.
    [Fact]
    public void APileOfPacksGoesAtOnce()
    {
        var bag = new Bag((Pack, CellThings.Pack, 900), (OtherPack, CellThings.Pack, 800));
        BookRequest[] asked = [bag.Throws(Pack).Booking!, bag.Throws(OtherPack).Booking!];
        Assert.All(asked, a => Assert.Equal(BookOutcome.Booked, bag.Settles(a)));
        Assert.Empty(bag.Cell.CarriedBy(1));
        Assert.Equal(1_700, bag.Wh(BoxBookings.ThrownAway));
    }

    [Fact]
    public void WhoHasJustJoinedWaits()
    {
        var world = new OutpostWorld();
        var cell = world.Cell();
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(OutpostBookings.StartOre(1, 60))));
        cell.Join(1, At, "abc", unheard: true);

        Assert.Equal((null, Waits), cell.TryThrowOreAway(1, 50, OutpostWorld.By(), cell.Turn));
        cell.Tick(101);
        world.Tell(cell, 101);
        Assert.Equal(50, cell.TryThrowOreAway(1, 50, OutpostWorld.By(), cell.Turn).Booking!.Amount);
    }

    // The ledger's word of what each holds may overtake its word that the ore is booked, or come after it from before it.
    [Fact]
    public void ThrownOreIsNotBroughtBackByAnOlderAnswer()
    {
        var world = new DistressWorld();
        world.Join(1, At, ore: 200);
        var cell = world.Cell(1);
        var before = world.Answer();
        var booking = cell.TryThrowOreAway(1, 50, OutpostWorld.By(2), world.Turn).Booking!;
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(booking)));

        cell.TakeThings(world.Answer(), world.Turn + 1);
        Assert.Equal(200, cell.OreOf(1));
        Assert.True(cell.SettleFetch(booking.Key, BookOutcome.Booked, world.Turn + 2));
        Assert.Equal(150, cell.OreOf(1));
        cell.TakeThings(before, world.Turn + 1);
        Assert.Equal(150, cell.OreOf(1));
        Assert.False(cell.SettleFetch(booking.Key, BookOutcome.Booked, world.Turn + 3));
        Assert.Equal(150, cell.OreOf(1));
    }

    // The same of a thing.
    [Fact]
    public void AThrownThingIsNotBroughtBackByAnOlderAnswer()
    {
        var world = new DistressWorld();
        world.Join(1, At, rows: [1]);
        var cell = world.Cell(1);
        var before = world.Answer();
        var booking = cell.TryThrowAway(1, Tool(1), OutpostWorld.By(2), world.Turn).Booking!;
        cell.Settle(booking.Key, world.Book.Book(OutpostWorld.ToTransfer(booking)), world.Turn + 2);
        cell.TakeThings(before, world.Turn + 1);
        Assert.Empty(cell.CarriedBy(1));
    }

    // Ore on its way out of a bag is none of the silo's: another takes from it meanwhile, and its count goes by the ledger.
    [Fact]
    public void ThrownOreIsNothingToTheSilo()
    {
        var world = new DistressWorld();
        world.OpenSilo();
        world.Join(1, At);
        world.Join(2, Beside);
        var cell = world.Cell(1);
        var booking = cell.TryThrowOreAway(1, 50, OutpostWorld.By(2), world.Turn).Booking!;
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(ThingBookings.FetchOre(9, 5, 25, new(7, 7), 1))));
        world.Run(25);
        Assert.Equal(20, cell.SiloOre);

        Assert.Null(world.Fetch(2));
        world.Run(3);
        Assert.Equal((0, 520), (cell.SiloOre, cell.OreOf(2)));

        // Nor does its answer set the count, keep an answer from being heard, or have the silo saved.
        var before = world.Turn;
        cell.SettleFetch(booking.Key, world.Book.Book(OutpostWorld.ToTransfer(booking)), world.Turn + 5);
        Assert.Equal((0, 425), (cell.SiloOre, cell.OreOf(1)));
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(BoxBookings.OreIn(9, 5, 0, new(7, 7), 2))));
        cell.TakeThings(world.Answer(), before + 1);
        Assert.Equal(5, cell.SiloOre);
        cell.Work(world.Turn + 4);
        Assert.False(cell.OreFetched);
    }

    // It was frozen and is replaced: the ledger refuses it, and the player has what it had.
    [Theory]
    [InlineData(BookOutcome.Fenced)]
    [InlineData(BookOutcome.Changed)]
    [InlineData(BookOutcome.Invalid)]
    public void AFrozenServersThrowIsRefused(BookOutcome outcome)
    {
        var world = new OutpostWorld();
        var bag = new Bag((Cassette, CellThings.Cassette, 10_000)) { Ore = 60 };
        var thing = bag.Throws(Cassette).Booking!;
        var told = Assert.Single(bag.Cell.Settle(thing.Key, outcome, bag.Cell.Turn)).Message;
        Assert.Equal(((byte)ThingRefusal.NotFree, Cassette, 10_000), (told.Refusal, told.Carried.Single().Id, told.ChargesWh!.Single()));
        Assert.Equal([Cassette], bag.Cell.CarriedBy(1));

        var ore = bag.Cell.TryThrowOreAway(1, 50, OutpostWorld.By(), bag.Cell.Turn).Booking!;
        Assert.True(bag.Cell.SettleFetch(ore.Key, outcome, bag.Cell.Turn));
        Assert.Equal(60, bag.Cell.OreOf(1));
        Assert.Equal((1, Waits), bag.Cell.EmptiedToTell().Select(e => (e.PlayerId, e.Message)).Single());
        Assert.False(bag.Cell.HasPendingThings(1));
        world.Holds();
    }

    // Another's by the ledger: it is not said to be busy but not one's own.
    [Fact]
    public void OneTheLedgerGivesToAnotherIsNotYours()
    {
        var bag = new Bag((Crate, CrateRecipe.First, 0));
        var booking = bag.Throws(Crate).Booking!;
        Assert.Equal((byte)ThingRefusal.NotYours, Assert.Single(bag.Cell.Settle(booking.Key, BookOutcome.Lacking, bag.Cell.Turn)).Message.Refusal);
    }

    // The answer was lost, the booking is sent again, and it is gone once.
    [Fact]
    public void ALostAnswerThrowsItOnce()
    {
        var world = new DistressWorld();
        world.Join(1, At, ore: 200, rows: [1]);
        world.Unanswered = true;
        ThrowsOre(world, 1, 50);
        Throws(world, 1, Tool(1));
        world.Run(25);
        Assert.Equal((200, 1), (world.Cell(1).OreOf(1), world.Cell(1).CarriedBy(1).Count));
        world.Unanswered = false;
        world.Run(60);

        Assert.Equal((150, 0), (world.Cell(1).OreOf(1), world.Cell(1).CarriedBy(1).Count));
        Assert.Equal((150L, 50L), (Has(world, 1), world.Ore(BoxBookings.ThrownAway)));
    }

    // What came of ore is logged, and none of it is told as if it lay in a backpack.
    [Fact]
    public void ThrownOreIsLogged()
    {
        var bag = new Bag() { Ore = 60 };
        void Answers(BookOutcome outcome) =>
            bag.Cell.SettleFetch(bag.Cell.TryThrowOreAway(1, 50, OutpostWorld.By(), bag.Cell.Turn).Booking!.Key, outcome, bag.Cell.Turn);
        Answers(BookOutcome.Fenced);
        Answers(BookOutcome.Booked);
        Assert.Equal(
            ["ore: player 1 threw nothing away: OneAtATime", "ore: player 1 threw 50 ore away for good"],
            bag.Cell.OreMoves().Select(JobText.OreLine));
        Assert.All(bag.Cell.EmptiedToTell(), e => Assert.Equal(0, e.From));
    }

    // Two put in, take out, and throw away whatever they can, while everything takes its time, windows are closed and opened and the
    // server falls: what is gone is gone once, nothing else is, and all agree in the end.
    [Fact]
    public void WhateverComesLateWhatIsGoneIsGoneOnce()
    {
        var gone = 0;
        for (var seed = 1; seed <= 40; seed++)
        {
            var random = new Random(seed);
            var world = new DistressWorld();
            world.OpenSilo(600, 275);
            world.Join(1, At, rows: [1, 3]);
            world.Join(2, Beside, rows: [1, 3]);
            int[] things = [Tool(1), Tool(2), PackOf(1), PackOf(2)];
            world.Way = () => random.Next(0, 9);
            var falls = random.Next(5, 90);
            for (var turn = 0; turn < 120; turn++)
            {
                world.Unanswered = random.Next(0, 4) == 0;
                foreach (var player in Enumerable.Range(1, 2).Where(p => world.Has(p) && random.Next(0, 3) == 0))
                {
                    if (random.Next(0, 12) == 0)
                    {
                        world.Open(player, world.Close(player));
                    }

                    var thing = things[random.Next(things.Length)];
                    switch (random.Next(0, 8))
                    {
                        case 0:
                            ThrowsOre(world, player, 50);
                            break;
                        case 1:
                            Throws(world, player, thing);
                            break;
                        case var way:
                            world.Beside(player, way < 5 ? BesideDo.In : BesideDo.Out, way % 3 == 0 ? 0 : thing, 50);
                            break;
                    }
                }

                if (turn == falls)
                {
                    world.Fall(2);
                }

                world.Run(1);
            }

            world.Unanswered = false;
            world.Run(150);

            gone += world.Booked("throw-").Count();
            Assert.Equal(1_000, Has(world, 1) + Has(world, 2) + world.Ore(LedgerAccount.Thing(Silo.ThingId)) + world.Ore(BoxBookings.ThrownAway));
            var held = Enumerable.Range(1, 2).Select(LedgerAccount.Player).Append(LedgerAccount.Thing(Silo.ThingId)).SelectMany(world.Owned).ToArray();
            Assert.Equal(4, held.Length + things.Count(t => world.Holder(t) == BoxBookings.ThrownAway));
            foreach (var player in new[] { 1, 2 })
            {
                var cell = world.Cell(player);
                Assert.Equal((Has(world, player), world.Ore(LedgerAccount.Thing(Silo.ThingId))), ((long)cell.OreOf(player), (long)cell.SiloOre));
                Assert.Equal(world.Owned(LedgerAccount.Player(player)).Order(), cell.CarriedBy(player).Select(LedgerAssets.Crate).Order());
                Assert.False(cell.HasPendingThings(player), $"player {player} still waits, seed {seed}");
            }

            world.Holds();
        }

        Assert.InRange(gone, 100, int.MaxValue);
    }

    // Player 1 at the open silo with these things and their charge, and a cell that has heard of it all from the ledger.
    private sealed class Bag
    {
        private readonly (int Id, CrateRecipe Recipe, int Wh)[] things;

        public Bag(params (int Id, CrateRecipe Recipe, int Wh)[] things)
        {
            this.things = things;
            foreach (var (id, recipe, wh) in things)
            {
                Books(ThingBookings.Place(id, At.XCm, At.ZCm));
                Books(ThingBookings.PickUp(id, 1, 1));
                if (wh > 0)
                {
                    Books(ThingBookings.Charge(id, wh));
                }
            }

            Cell = NewCell(100);
            Cell.Join(1, At, "abc");
            Hears();
            Assert.Equal(things.Select(t => t.Id).Order(), Cell.CarriedBy(1));
        }

        public OutpostWorld World { get; } = new();

        public Cell Cell { get; set; }

        // What it has besides, from the start.
        public int Ore
        {
            init
            {
                Books(OutpostBookings.StartOre(1, value));
                Hears();
            }
        }

        public Cell NewCell(uint turn)
        {
            var cell = new Cell
            {
                Silo = true,
                TakesOre = true,
                GroundThings = [.. things.Select(t => (t.Id, At.XCm, At.ZCm, t.Recipe))],
                Charges = [.. things.Where(t => CellThings.CapacityWh(CellThings.KindOf(t.Recipe)) > 0).Select(t => (t.Id, t.Wh))],
            };
            cell.Tick(turn);
            Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(new SavedSilo([0, 1, 2, 3], 25, 100, 100, 0, false, 0, [], [], [])));
            return cell;
        }

        public long Wh(string account) => World.Book.BalanceOf(account, LedgerAssets.Cells);

        // The ledger is asked in the next turn, and answers.
        public void Hears()
        {
            Cell.Tick(Cell.Turn + 1);
            World.Tell(Cell, Cell.Turn);
        }

        // Turns in which the lamp is wanted, or is not.
        public void Steps(int turns, bool lamp = true)
        {
            for (var i = 0; i < turns; i++)
            {
                Cell.Tick(Cell.Turn + 1);
                Cell.Update(1, new PlayerState(Cell.Turn, At, lamp));
                Cell.DrawLamps(Cell.Turn);
            }
        }

        public ThingAction Throws(int thing) => Cell.TryThrowAway(1, thing, OutpostWorld.By(), Cell.Turn);

        public ThingAction Puts(int thing) => Cell.TryBeside(1, new BesidePress((byte)BesideDo.In, (byte)BesideKind.Silo, Thing: thing), OutpostWorld.By(), Cell.Turn);

        public BookOutcome Settles(BookRequest booking)
        {
            var outcome = World.Book.Book(OutpostWorld.ToTransfer(booking));
            Cell.Settle(booking.Key, outcome, Cell.Turn);
            return outcome;
        }

        private void Books(BookRequest booking) => Assert.Equal(BookOutcome.Booked, World.Book.Book(OutpostWorld.ToTransfer(booking)));
    }
}
