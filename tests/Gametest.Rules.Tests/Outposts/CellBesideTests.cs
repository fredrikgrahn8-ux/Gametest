using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Places;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Gui;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Ledger;

namespace Gametest.Rules.Tests.Outposts;

// The open silo as a box beside the bag: whoever stands there puts one thing at a time in it, or ore, and takes it out again.
// Nothing is moved before the ledger has booked it. Players 1 and 2 lifted 475 and 500 where nothing else is said, and 25 are left.
public class CellBesideTests
{
    private static readonly State At = new(Silo.XCm - 250, Silo.ZCm, 9_000);
    private static readonly State Beside = At with { ZCm = At.ZCm + 150 };
    private static readonly State Behind = At with { ZCm = At.ZCm - 150 };
    private static readonly string InTheSilo = LedgerAccount.Thing(Silo.ThingId);
    private static readonly Emptied Waits = new((byte)EmptiedWhat.OneAtATime);
    private static readonly Emptied NotHere = new((byte)EmptiedWhat.NotHere);
    private static readonly SavedSilo OpenWith25 = new([0, 1, 2, 3], 25, 100, 100, 0, false, 0, [], [], []);

    // A tenth of a kilogram, so that it is slots that run out.
    private static readonly CrateRecipe Small = new(100, 100, 100, 6, 300, 1);

    private static DistressWorld Opened(int one = 475, int two = 500)
    {
        var world = new DistressWorld();
        world.OpenSilo(one, two);
        return world;
    }

    private static int Tool(int player) => Locker.StockOf(player)[0].Id;

    private static int Pack(int player) => Locker.StockOf(player)[2].Id;

    private static long Has(DistressWorld world, int player) => world.Ore(LedgerAccount.Player(player));

    private static BesideNow Told(DistressWorld world, int player) => world.ToldTo<BesideNow>(player).Last();

    private static int[] Inside(DistressWorld world, int player) => [.. Told(world, player).Things.Select(t => t.Id)];

    private static BesidePress Press(BesideDo what, int thing = 0, int ore = 0) => new((byte)what, (byte)BesideKind.Silo, Thing: thing, Ore: ore);

    // The ledger, and the cell of the player, have the same: the player's ore and what is left.
    private static void BothHave(DistressWorld world, int player, int ore, int left)
    {
        Assert.Equal((ore, left), (Has(world, player), world.Ore(InTheSilo)));
        Assert.Equal((ore, left), (world.Cell(player).OreOf(player), world.Cell(player).SiloOre));
        world.Holds();
    }

    [Fact]
    public void AThingGoesInAndOutAgain()
    {
        var world = Opened();
        world.Join(1, At, rows: [1, 3]);
        world.Join(2, Beside);
        world.Beside(1, BesideDo.Open);
        world.Beside(2, BesideDo.Open);
        world.Run(1);
        Assert.Empty(Inside(world, 1));
        Assert.Equal(0, world.ToldTo<JobNow>(2).Last().Inside);

        Assert.Equal(ThingRefusal.None, world.Beside(1, BesideDo.In, Tool(1)).Refusal);
        world.Run(3);
        Assert.Equal([LedgerAssets.Crate(Tool(1))], world.Owned(InTheSilo));
        Assert.Equal([Pack(1)], world.Cell(1).CarriedBy(1));
        Assert.Equal([Pack(1)], world.ToldTo<BackpackNow>(1).Last().Carried.Select(t => t.Id));
        Assert.Equal([Tool(1)], Inside(world, 1));
        Assert.Equal([Tool(1)], Inside(world, 2));
        Assert.Equal(1, world.ToldTo<JobNow>(2).Last().Inside);

        // Whoever stands there takes it, whoever put it there.
        Assert.Equal(ThingRefusal.None, world.Beside(2, BesideDo.Out, Tool(1)).Refusal);
        world.Run(3);
        Assert.Equal(LedgerAccount.Player(2), world.Holder(Tool(1)));
        Assert.Equal([Tool(1)], world.Cell(2).CarriedBy(2));
        Assert.Empty(Inside(world, 1));
        Assert.Equal(0, world.ToldTo<JobNow>(2).Last().Inside);
        world.Run(60);
        Assert.Equal([Tool(1)], world.Cell(2).CarriedBy(2));
        Assert.Empty(Inside(world, 1));
    }

    [Fact]
    public void ItIsNotCarriedBeforeTheLedgerHasSaid()
    {
        var world = Opened();
        world.Join(1, At, rows: [1]);
        world.Beside(1, BesideDo.Open);
        world.Run(1);
        world.Way = () => 5;

        world.Beside(1, BesideDo.In, Tool(1));
        world.Run(4);
        Assert.Equal([Tool(1)], world.Cell(1).CarriedBy(1));
        Assert.Empty(Inside(world, 1));
        Assert.Equal(ThingRefusal.NotFree, world.Beside(1, BesideDo.In, Tool(1)).Refusal);
        world.Run(10);
        Assert.Empty(world.Cell(1).CarriedBy(1));
        Assert.Equal([Tool(1)], Inside(world, 1));

        world.Beside(1, BesideDo.Out, Tool(1));
        world.Run(4);
        Assert.Empty(world.Cell(1).CarriedBy(1));
        Assert.Equal([Tool(1)], Inside(world, 1));
        Assert.Equal(ThingRefusal.NotFree, world.Beside(1, BesideDo.Out, Tool(1)).Refusal);
        world.Run(10);
        Assert.Equal([Tool(1)], world.Cell(1).CarriedBy(1));
        Assert.Empty(Inside(world, 1));
        Assert.Single(world.Booked("box-in-"));
        Assert.Single(world.Booked("box-out-"));
    }

    // One with a full bag puts a square of ore back and takes it up again: the count goes up, and down.
    [Fact]
    public void OrePutBackIsCounted()
    {
        var world = Opened(750, 225);
        world.Join(1, At);
        world.Beside(1, BesideDo.Open);

        Assert.Null(world.Beside(1, BesideDo.In, ore: 50).Told);
        BothHave(world, 1, 750, 25);
        world.Run(3);
        BothHave(world, 1, 700, 75);
        Assert.Equal((75, 700), (Told(world, 1).Ore, world.ToldTo<BackpackNow>(1).Last().Ore));
        Assert.Empty(world.ToldTo<Emptied>(1));
        world.Run(60);
        BothHave(world, 1, 700, 75);

        Assert.Null(world.Beside(1, BesideDo.Out).Told);
        world.Run(3);
        BothHave(world, 1, 750, 25);
        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 50, OreLeft: 25, Stays: (byte)EmptiedStays.Room), Assert.Single(world.ToldTo<Emptied>(1)));
        Assert.Equal((25, 25), (Told(world, 1).Ore, world.ToldTo<JobNow>(1).Last().Ore));
    }

    // At most a square goes in at a time, and never more than one has; and an ask for none is no ask.
    [Theory]
    [InlineData(475, 50, 50)]
    [InlineData(475, 500, 250)]
    [InlineData(475, 1, 1)]
    [InlineData(20, 50, 20)]
    [InlineData(475, 0, 0)]
    [InlineData(475, -5, 0)]
    public void ASquareOfOreGoesInAtATime(int has, int asked, int goes)
    {
        var world = Opened(has, 975 - has);
        world.Join(1, At);
        Assert.Null(world.Beside(1, BesideDo.In, ore: asked).Told);
        world.Run(3);
        BothHave(world, 1, has - goes, 25 + goes);
    }

    // Both servers have the silo open with 25 in it: one puts 50 in just as the other takes the 25. The ledger books the first,
    // and the other is told; then both have what the ledger has.
    [Theory]
    [InlineData(1, 2, 75)]
    [InlineData(2, 1, 0)]
    public void TwoAtTheOreAtOnce(int first, int second, int left)
    {
        var world = new OutpostWorld();
        world.Book.Book(OutpostWorld.ToTransfer(OldBookings.TakeOre(8, 925)));
        world.Book.Book(OutpostWorld.ToTransfer(OldBookings.TakeOre(1, 50)));
        Dictionary<int, Cell> cells = [];
        Dictionary<int, BookRequest> asked = [];
        foreach (var number in new[] { 1, 2 })
        {
            var cell = cells[number] = world.Cell();
            Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(OpenWith25));
            cell.Join(number, At, "abc");
            world.Tell(cell, 101);
            asked[number] = cell.TryBesideOre(number, Press(number == 1 ? BesideDo.In : BesideDo.Out, ore: 50), OutpostWorld.By(number), 101).Booking!;
        }

        Assert.Equal(["stow-ore-1000000-1-1-10-101-25", "fetch-ore-1000000-2-2-20-101-25"], asked.Values.Select(a => a.Key));
        foreach (var number in new[] { first, second })
        {
            var outcome = world.Book.Book(OutpostWorld.ToTransfer(asked[number]));
            Assert.Equal(number == first ? BookOutcome.Booked : BookOutcome.Changed, outcome);
            Assert.True(cells[number].SettleFetch(asked[number].Key, outcome, 102));
        }

        Assert.Equal(new Emptied((byte)EmptiedWhat.SomebodyWasFirst), cells[second].EmptiedToTell().Single().Message);
        world.Tell(cells[1], 103);
        world.Tell(cells[2], 103);
        Assert.Equal((left, left, (long)left), (cells[1].SiloOre, cells[2].SiloOre, world.Ore(InTheSilo)));
        Assert.Equal(((long)cells[1].OreOf(1), (long)cells[2].OreOf(2)), (world.Ore(LedgerAccount.Player(1)), world.Ore(LedgerAccount.Player(2))));
        world.Holds();
    }

    // The ledger answers within a turn, and turns with the same number may come one after another: two presses are two bookings, and
    // the second moves as much as the first.
    [Theory]
    [InlineData(BesideDo.In, 400, 600)]
    [InlineData(BesideDo.Out, 600, 400)]
    public void TwoPressesInOneTurnAreTwoBookings(BesideDo what, int has, int left)
    {
        var world = new OutpostWorld();
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(OldBookings.TakeOre(1, 500))));
        var cell = world.Cell();
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(OpenWith25 with { Ore = 500 }));
        cell.Join(1, At, "abc");
        world.Tell(cell, 101);

        for (var press = 0; press < 2; press++)
        {
            var booking = cell.TryBesideOre(1, Press(what, ore: 50), OutpostWorld.By(), 101).Booking!;
            var outcome = world.Book.Book(OutpostWorld.ToTransfer(booking));
            Assert.Equal(BookOutcome.Booked, outcome);
            Assert.True(cell.SettleFetch(booking.Key, outcome, 101));
        }

        Assert.Equal((has, left), (cell.OreOf(1), cell.SiloOre));
        Assert.Equal((has, left), (world.Ore(LedgerAccount.Player(1)), world.Ore(InTheSilo)));
        world.Holds();
    }

    // The ledger asks for no such limit. All ore there is came out of the silo, so a count that is full is an old one: one waits for a newer.
    [Fact]
    public void NoMoreThanAThousandOre()
    {
        var world = new OutpostWorld();
        var cell = world.Cell();
        world.Join(cell, 1, 50, At);
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(OpenWith25 with { Ore = 980 }));

        var booking = cell.TryBesideOre(1, Press(BesideDo.In, ore: 50), OutpostWorld.By(), 102).Booking!;
        Assert.Equal(20, booking.Amount);
        cell.SettleFetch(booking.Key, BookOutcome.Booked, 103);
        Assert.Equal((1_000, 30), (cell.SiloOre, cell.OreOf(1)));
        Assert.Equal((null, Waits), cell.TryBesideOre(1, Press(BesideDo.In, ore: 50), OutpostWorld.By(), 104));
        Assert.True(cell.SiloSave()!.IsValid());
    }

    // Fourteen crates and packs, five to a square, are fifteen squares, and the sixteenth is the ore's.
    [Fact]
    public void NoSixteenthSquareOfThings()
    {
        var room = new Room([.. Enumerable.Range(1, 14), 21, 22, 23, 24], one: [25, 26, 31], two: []);

        Assert.Equal(ThingRefusal.NoSlotBeside, room.Moves(1, BesideDo.In, 31));
        Assert.Equal(ThingRefusal.None, room.Moves(1, BesideDo.In, 25));
        Assert.Equal(ThingRefusal.NoSlotBeside, room.Moves(1, BesideDo.In, 26));
        Assert.Equal([26, 31], room.Cell.CarriedBy(1));

        // One that goes out leaves its square, and the ore takes none of theirs.
        Assert.Equal(ThingRefusal.None, room.Moves(1, BesideDo.Out, 3));
        Assert.Equal(ThingRefusal.None, room.Moves(1, BesideDo.In, 31));
        Assert.Equal(ThingRefusal.NoSlotBeside, room.Moves(1, BesideDo.In, 3));
        Assert.Equal(19, room.Cell.JobOf(1)!.Inside);
        Assert.Equal(16, Silo.Squares);
    }

    [Fact]
    public void TwoPutInTheFifteenthAtOnce()
    {
        var room = new Room([.. Enumerable.Range(1, 14)], one: [31], two: [32]);

        var booking = room.Asks(1, BesideDo.In, 31).Booking!;
        Assert.Equal(ThingRefusal.NoSlotBeside, room.Asks(2, BesideDo.In, 32).Refusal);
        room.Cell.Settle(booking.Key, BookOutcome.Booked, room.Cell.Turn);
        Assert.Equal(ThingRefusal.NoSlotBeside, room.Asks(2, BesideDo.In, 32).Refusal);
        Assert.Equal([32], room.Cell.CarriedBy(2));
    }

    // The answer names the one that is full, whatever is pressed before it is read: the silo though the bag is shut at once, and the
    // bag though something was put in the silo just before.
    [Fact]
    public void TheRefusalNamesTheOneThatIsFull()
    {
        static string Says(ThingRefusal refusal)
        {
            var says = new GameSays();
            says.Say(new Word(WordKind.Refused, (int)refusal), 0);
            return GuiNow.Of(new() { Word = says.Now(100) }, Learned.Nothing, false)[0].Title;
        }

        var room = new Room([.. Enumerable.Range(1, 15)], one: [31], two: []);
        var refused = room.Asks(1, BesideDo.In, 31).Refusal;
        Assert.Equal(ThingRefusal.None, room.Asks(1, BesideDo.Close, 0).Refusal);
        Assert.Equal("No free slot in the silo", Says(refused));

        // Seventeen in the bag, one of them put in the silo: there are sixteen, and what lies on the ground does not fit.
        room = new Room([], one: [.. Enumerable.Range(41, 17)], two: []);
        Assert.Equal(ThingRefusal.None, room.Moves(1, BesideDo.In, 41));
        Assert.Equal(16, room.Cell.CarriedBy(1).Count);
        room.Cell.GroundThings = [(58, At.XCm, At.ZCm, Small)];
        Assert.Equal("No free slot in the backpack", Says(room.Cell.TryPickUp(1, 58, room.Cell.Turn).Refusal));
    }

    // The square of one whose booking the ledger refused is free again.
    [Fact]
    public void ARefusedOneTakesNoSquare()
    {
        var room = new Room([.. Enumerable.Range(1, 14)], one: [31], two: [32]);

        var booking = room.Asks(1, BesideDo.In, 31).Booking!;
        room.Cell.Settle(booking.Key, BookOutcome.Invalid, room.Cell.Turn);

        Assert.Equal([31], room.Cell.CarriedBy(1));
        Assert.Equal(ThingRefusal.None, room.Moves(2, BesideDo.In, 32));
    }

    // The ledger's word of what each holds may overtake its word that the ore is booked, or come after it from before it.
    [Fact]
    public void AnOlderAnswerDoesNotBringTheOreBack()
    {
        var world = Opened();
        world.Join(1, At);
        var cell = world.Cell(1);
        var before = world.Answer();
        var booking = cell.TryBesideOre(1, Press(BesideDo.In, ore: 50), OutpostWorld.By(2), world.Turn).Booking!;
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(booking)));

        cell.TakeThings(world.Answer(), world.Turn + 1);
        Assert.Equal((475, 25), (cell.OreOf(1), cell.SiloOre));
        Assert.True(cell.SettleFetch(booking.Key, BookOutcome.Booked, world.Turn + 2));
        Assert.Equal((425, 75), (cell.OreOf(1), cell.SiloOre));
        cell.TakeThings(before, world.Turn + 1);

        BothHave(world, 1, 425, 75);
        Assert.False(cell.SettleFetch(booking.Key, BookOutcome.Booked, world.Turn + 3));
        BothHave(world, 1, 425, 75);
    }

    // The same of a thing: neither who put it in nor the silo gets it back by an answer from before.
    [Fact]
    public void AnOlderAnswerDoesNotBringTheThingBack()
    {
        var world = Opened();
        world.Join(1, At, rows: [1]);
        var cell = world.Cell(1);
        var before = world.Answer();
        var booking = cell.TryBeside(1, Press(BesideDo.In, Tool(1)), OutpostWorld.By(2), world.Turn).Booking!;
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(booking)));

        cell.TakeThings(world.Answer(), world.Turn + 1);
        Assert.Equal([Tool(1)], cell.CarriedBy(1));
        cell.Settle(booking.Key, BookOutcome.Booked, world.Turn + 2);
        cell.TakeThings(before, world.Turn + 2);
        Assert.Empty(cell.CarriedBy(1));
        Assert.Equal(1, cell.JobOf(1)!.Inside);
    }

    // What is on its way into the silo is in the bag until it is booked, and not twice there.
    [Fact]
    public void OreGoingInTakesNoRoom()
    {
        var world = Opened(600, 375);
        world.Join(1, At, rows: [1]);
        world.PutDown(1, Tool(1));
        world.Run(5);

        world.Way = () => 5;
        Assert.Null(world.Beside(1, BesideDo.In, ore: 25).Told);
        world.Run(1);
        Assert.Equal(ThingRefusal.None, world.PickUp(1, Tool(1)));
        world.Run(30);

        Assert.Equal([Tool(1)], world.Cell(1).CarriedBy(1));
        BothHave(world, 1, 575, 50);
    }

    [Fact]
    public void AFallAndABorderWaitForTheOre()
    {
        var world = Opened();
        world.Join(1, At);
        world.Join(3, Beside);
        world.Unanswered = true;
        Assert.Null(world.Beside(1, BesideDo.In, ore: 50).Told);
        Assert.True(world.Cell(1).HasPendingThings(1));
        Assert.True(world.Cell(1).WaitsForThings(1, world.Turn));
        world.ShootDown(1, 3);
        world.Cell(1).CallForHelp(1);
        world.Run(1_000);
        Assert.False(world.IsAwake(1));

        world.Unanswered = false;
        world.RunUntil(() => world.IsAwake(1));
        world.Run(30);

        Assert.Equal((0L, 425L, 75L), (Has(world, 1), world.Ore(LedgerAccount.Thing(Backpacks.IdOf(1, 1))), world.Ore(InTheSilo)));
        world.Holds();

        var other = Opened();
        other.Join(1, At);
        other.Way = () => 5;
        other.Beside(1, BesideDo.In, ore: 50);
        other.Run(15);
        Assert.False(other.Cell(1).HasPendingThings(1));
        Assert.Equal(425, other.Cell(1).Release(1)!.Ore);
    }

    [Fact]
    public void NoBackpackGoesIn()
    {
        var world = Opened();
        world.Join(1, At);

        Assert.Equal(ThingRefusal.DoesNotGoThere, world.Beside(1, BesideDo.In, Backpacks.IdOf(1, 1)).Refusal);
        Assert.Equal(ThingRefusal.NotFree, world.Beside(1, BesideDo.Out, Backpacks.IdOf(1, 1)).Refusal);
        world.Run(5);
        Assert.Empty(world.Booked("box-"));
    }

    [Fact]
    public void AShutSiloDoesNotOpen()
    {
        var world = new DistressWorld();
        world.Join(1, At, rows: [1], ore: 100);
        var (cell, by) = (world.Cell(1), OutpostWorld.By(2));

        Assert.Equal(ThingAction.Ignored, cell.TryBeside(1, Press(BesideDo.Open), by, world.Turn));
        Assert.Equal(ThingAction.Ignored, cell.TryBeside(1, Press(BesideDo.In, Tool(1)), by, world.Turn));
        Assert.Equal(default, cell.TryBesideOre(1, Press(BesideDo.In, ore: 50), by, world.Turn));
        Assert.Equal(default, cell.TryBesideOre(1, Press(BesideDo.Out), by, world.Turn));
        world.Run(20);
        Assert.Empty(world.ToldTo<BesideNow>(1));

        // Nor one that has gone to another server while it stood open.
        world.OpenSilo(400, 400);
        world.Beside(1, BesideDo.Open);
        world.Run(1);
        Assert.Equal((byte)BesideKind.Silo, Told(world, 1).Kind);
        world.Cell(1).ForgetSilo();
        world.Run(1);
        Assert.Equal((byte)BesideKind.None, Told(world, 1).Kind);
    }

    // Who has nothing to do with it is not heard: no member, another kind, another press.
    [Fact]
    public void WhatIsNoPressOfTheSilosIsNotHeard()
    {
        var world = Opened();
        world.Join(1, At, rows: [1]);
        var (cell, by) = (world.Cell(1), OutpostWorld.By(2));

        Assert.Equal(ThingAction.Ignored, cell.TryBeside(9, Press(BesideDo.Open), by, world.Turn));
        Assert.Equal(ThingAction.Ignored, cell.TryBeside(1, new((byte)BesideDo.In, 1, Thing: Tool(1)), by, world.Turn));
        Assert.Equal(ThingAction.Ignored, cell.TryBeside(1, new(9, (byte)BesideKind.Silo, Thing: Tool(1)), by, world.Turn));
        Assert.Equal(default, cell.TryBesideOre(9, Press(BesideDo.Out), by, world.Turn));
        Assert.Equal(default, cell.TryBesideOre(1, new((byte)BesideDo.Out, 1), by, world.Turn));
        Assert.Equal(default, cell.TryBesideOre(1, Press(BesideDo.Open), by, world.Turn));
        Assert.Equal(ThingRefusal.NotYours, world.Beside(1, BesideDo.In, -3).Refusal);
        Assert.Equal(ThingRefusal.NotYours, world.Beside(1, BesideDo.In, Tool(2)).Refusal);
        world.Run(20);
        Assert.Empty(world.ToldTo<BesideNow>(1));
        Assert.Empty(world.Booked("box-"));
    }

    [Fact]
    public void OutOfReachItCloses()
    {
        var world = Opened();
        world.Join(1, At with { XCm = Silo.XCm - Silo.ReachCm }, rows: [1]);
        world.Join(2, Beside);
        world.Join(3, Beside with { ZCm = Beside.ZCm + 150 });
        world.Beside(1, BesideDo.Open);
        world.Beside(2, BesideDo.Open);
        world.Run(5);
        Assert.Equal((byte)BesideKind.Silo, Told(world, 1).Kind);

        world.Walk(1, At with { XCm = Silo.XCm - Silo.ReachCm - 1 });
        world.Run(30);
        var shut = Assert.Single(world.ToldTo<BesideNow>(1), b => b.Kind == (byte)BesideKind.None);
        Assert.Same(shut, Told(world, 1));
        Assert.Equal((0, 0), (shut.Things.Length, shut.Ore));
        Assert.Equal(ThingRefusal.OutOfReach, world.Beside(1, BesideDo.Open).Refusal);
        Assert.Equal(ThingRefusal.OutOfReach, world.Beside(1, BesideDo.In, Tool(1)).Refusal);
        Assert.Equal(NotHere, world.Beside(1, BesideDo.In, ore: 50).Told);
        Assert.Equal(NotHere, world.Beside(1, BesideDo.Out).Told);

        world.ShootDown(2, 3);
        world.Run(2);
        Assert.Equal((byte)BesideKind.None, Told(world, 2).Kind);
        Assert.Equal(ThingAction.Ignored, world.Cell(2).TryBeside(2, Press(BesideDo.Open), OutpostWorld.By(2), world.Turn));
        Assert.Equal(default, world.Cell(2).TryBesideOre(2, Press(BesideDo.In, ore: 50), OutpostWorld.By(2), world.Turn));
    }

    // Whoever stands there with it open has his hands in it.
    [Fact]
    public void WhoHasTheSiloOpenFiresNothing()
    {
        var world = Opened();
        world.Join(1, At with { XCm = Silo.XCm - Silo.ReachCm }, rows: [1]);
        world.Join(2, Beside);
        var cell = world.Cell(1);
        Assert.Equal(2, cell.Mark(1, cell.Turn));
        Assert.Equal(ThingRefusal.None, world.Beside(1, BesideDo.In, Tool(1)).Refusal);
        Assert.False(cell.HandsAreBusy(1));
        world.Run(3);
        Assert.Equal([LedgerAssets.Crate(Tool(1))], world.Owned(InTheSilo));
        Assert.False(cell.HandsAreBusy(1));

        world.Beside(1, BesideDo.Open);
        Assert.True(cell.HandsAreBusy(1));
        Assert.False(cell.HandsAreBusy(2));
        Assert.Null(cell.Fire(1));
        world.Run(20);
        Assert.True(cell.HandsAreBusy(1));
        Assert.Null(cell.Fire(1));

        world.Beside(1, BesideDo.Close);
        Assert.False(cell.HandsAreBusy(1));
        Assert.NotNull(cell.Fire(1));

        // A state comes every other turn, and it shuts in the turn that the state comes in.
        world.Beside(1, BesideDo.Open);
        Assert.True(cell.HandsAreBusy(1));
        world.Walk(1, At with { XCm = Silo.XCm - Silo.ReachCm - 1 });
        world.Run(2);
        Assert.Equal(Silo.XCm - Silo.ReachCm - 1, world.Place(1).XCm);
        Assert.False(cell.HandsAreBusy(1));
    }

    // The others are told what they would see: whoever stands with his hands in the silo has let go of the carbine, and of a tool that was in the hand. A shot that he fired just before changes nothing.
    [Fact]
    public void WhoHasTheSiloOpenIsSeenWithEmptyHands()
    {
        var world = Opened();
        world.Join(1, At, rows: [2]);
        world.Join(2, Beside);
        Assert.Equal([HandsHold.Carbine, HandsHold.Nothing, HandsHold.Nothing, HandsHold.Carbine], Seen());

        Assert.Equal(ThingRefusal.None, world.Cell(1).TryPlace(1, Locker.StockOf(1)[1].Id, (byte)GearPlace.Tool, world.Turn));
        world.Run(45);
        Assert.Equal([HandsHold.Torch, HandsHold.Nothing, HandsHold.Nothing, HandsHold.Torch], Seen());

        Assert.Equal(2, world.Cell(1).Mark(1, world.Cell(1).Turn));
        Assert.NotNull(world.Cell(1).Fire(1));
        Assert.Equal([HandsHold.Carbine, HandsHold.Nothing, HandsHold.Nothing, HandsHold.Carbine], Seen());

        // Before it is opened, in the turn after, a while later, and when it is shut.
        HandsHold[] Seen()
        {
            var before = Hands();
            world.Beside(1, BesideDo.Open);
            var open = Hands();
            world.Run(20);
            var still = Hands();
            world.Beside(1, BesideDo.Close);
            return [before, open, still, Hands()];
        }

        HandsHold Hands()
        {
            world.Run(1);
            return (HandsHold)world.ToldTo<WorldState>(2).Last().Others.Single(o => o.PlayerId == 1).Hands;
        }
    }

    // One who is down closes it also in a world where nobody gets up again.
    [Fact]
    public void OneWhoIsDownForGoodClosesIt()
    {
        var cell = AloneAtIt(new() { Silo = true, TakesOre = true });
        cell.Join(2, Beside, "abc", condition: new Condition(0, BodyState.Downed));
        Assert.Equal(ThingAction.Ignored, cell.TryBeside(2, Press(BesideDo.Open), OutpostWorld.By(), 2));
        Assert.Empty(cell.BesideToTell(2));
        cell.TryBeside(1, Press(BesideDo.Open), OutpostWorld.By(), 2);
        Assert.Single(cell.BesideToTell(2));

        cell.SetShadows(2, [new Other(9, At with { XCm = At.XCm - 500 }, ShotTarget: 1, ShotDamage: 200, ShotTurn: 1)], 2);
        cell.SetShadows(2, [new Other(9, At with { XCm = At.XCm - 500 }, ShotTarget: 1, ShotDamage: 200, ShotTurn: 2)], 2);
        cell.SetShadows(2, [new Other(9, At with { XCm = At.XCm - 500 }, ShotTarget: 1, ShotDamage: 200, ShotTurn: 3)], 2);
        Assert.Equal((byte)BodyState.Downed, cell.LastSeenOf(1)!.Body);
        Assert.Equal((byte)BesideKind.None, Assert.Single(cell.BesideToTell(3)).Message.Kind);
    }

    [Fact]
    public void NothingIsToldToOneWhoHasNotOpenedIt()
    {
        var world = Opened();
        world.Join(1, At, rows: [1]);
        world.Join(2, Beside);
        world.Beside(1, BesideDo.Open);
        world.Run(3);
        world.Beside(1, BesideDo.In, Tool(1));
        world.Beside(1, BesideDo.In, ore: 50);
        world.Run(60);
        world.Fetch(2);
        world.Run(30);

        Assert.NotEmpty(world.ToldTo<BesideNow>(1));
        Assert.Empty(world.ToldTo<BesideNow>(2));
    }

    // When it opens, when something changes and once a second; and once that it is shut, also to who shut it.
    [Fact]
    public void ItIsToldAtOnceAndThenOnceASecond()
    {
        var world = Opened();
        world.Join(1, At, rows: [3]);
        int Count() => world.ToldTo<BesideNow>(1).Count();

        world.Beside(1, BesideDo.Open);
        world.Run(1);
        Assert.Equal(1, Count());
        Assert.Equal((25, 0, 0), (Told(world, 1).Ore, Told(world, 1).Holder, Told(world, 1).Things.Length));
        world.Run(9);
        Assert.Equal(1, Count());
        world.Run(1);
        Assert.Equal(2, Count());
        world.Run(20);
        Assert.Equal(4, Count());

        world.Beside(1, BesideDo.In, Pack(1));
        world.Run(2);
        Assert.Equal(5, Count());
        Assert.Equal([1_000], Told(world, 1).ChargesWh);
        Assert.Equal(CrateRecipeWire.Of(CellThings.Pack), Told(world, 1).Things.Single().Recipe);

        // Opened again it is told again: its window may be another, or have missed it.
        world.Beside(1, BesideDo.Open);
        world.Run(1);
        Assert.Equal(6, Count());

        world.Beside(1, BesideDo.Close);
        world.Run(40);
        Assert.Equal(7, Count());
        Assert.Equal((byte)BesideKind.None, Told(world, 1).Kind);
    }

    // The window is closed or another, or its player asks to go: it is shut. Shutting it is nothing one does, so the clock goes on.
    [Fact]
    public void WhoLeavesHasItShut()
    {
        var cell = AloneAtIt(new() { Silo = true, TakesOre = true, LogOut = true });
        void Open()
        {
            cell.TryBeside(1, Press(BesideDo.Open), OutpostWorld.By(), 1);
            Assert.Equal((byte)BesideKind.Silo, Assert.Single(cell.BesideToTell(1)).Message.Kind);
        }

        Open();
        cell.WindowBack(1);
        Assert.Empty(cell.BesideToTell(20));

        Open();
        cell.WindowLeft(1);
        Assert.Empty(cell.BesideToTell(20));
        cell.WindowBack(1);
        Assert.Empty(cell.BesideToTell(20));

        Open();
        cell.AskLogOut(1, true);
        Assert.Equal((byte)BesideKind.None, Assert.Single(cell.BesideToTell(1)).Message.Kind);
        cell.TryBeside(1, Press(BesideDo.Close), OutpostWorld.By(), 1);
        Assert.NotEqual(0u, cell.SaveOf(1)!.LeavesAt);

        // To open it is.
        Open();
        Assert.Equal(0u, cell.SaveOf(1)!.LeavesAt);
    }

    // The window is closed with the cross while a thing or ore is between the bag and the silo. The body does not go before the ledger has
    // answered, and what was on its way has then gone over, once; whoever comes back opens the box anew and sees it as it is.
    [Theory]
    [InlineData(BesideDo.In, true, false)]
    [InlineData(BesideDo.In, false, false)]
    [InlineData(BesideDo.Out, true, false)]
    [InlineData(BesideDo.Out, false, false)]
    [InlineData(BesideDo.In, true, true)]
    [InlineData(BesideDo.In, false, true)]
    [InlineData(BesideDo.Out, true, true)]
    [InlineData(BesideDo.Out, false, true)]
    public void AWindowClosedWhileSomethingGoesOverLosesNothing(BesideDo way, bool isThing, bool isBackBefore)
    {
        var world = new DistressWorld(logOut: true);
        world.OpenSilo(425, 500);
        world.Join(1, At, rows: [1]);
        if (way == BesideDo.Out && isThing)
        {
            world.Beside(1, BesideDo.In, Tool(1));
            world.Run(3);
        }

        world.Beside(1, BesideDo.Open);
        world.Run(1);
        world.Unanswered = true;
        Assert.Equal((null, ThingRefusal.None), world.Beside(1, way, isThing ? Tool(1) : 0, way == BesideDo.In ? 50 : 0));
        world.CloseWindow(1);
        world.Run((LogOut.Seconds * 1_000 / TurnClock.TurnMilliseconds) + 20);
        Assert.True(world.Has(1), "it went with something on its way");
        if (isBackBefore)
        {
            world.OpenWindow(1, world.Turn);
            world.Run(2);
        }

        world.Unanswered = false;
        world.Run(60);
        if (!isBackBefore)
        {
            Assert.False(world.Has(1));
            world.OpenWindow(1, world.Turn);
        }

        world.Run(60);
        Assert.Equal(!isBackBefore, world.Opened[^1].HadGone);
        var (ore, left) = isThing ? (425, 75) : way == BesideDo.In ? (375, 125) : (500, 0);
        BothHave(world, 1, ore, left);
        var isInside = isThing && way == BesideDo.In;
        Assert.Equal(isInside ? [] : [Tool(1)], world.Cell(1).CarriedBy(1));
        Assert.Equal(isInside ? InTheSilo : LedgerAccount.Player(1), world.Holder(Tool(1)));

        Assert.Equal((byte)BesideKind.Silo, Told(world, 1).Kind);
        var shown = world.ToldTo<BesideNow>(1).Count();
        world.Run(30);
        Assert.Equal(shown, world.ToldTo<BesideNow>(1).Count());
        world.Beside(1, BesideDo.Open);
        world.Run(1);
        Assert.Equal((left, isInside ? 1 : 0), (Told(world, 1).Ore, Inside(world, 1).Length));
    }

    // It fell and stands up again at its start, which is at the silo, and nobody was told anything in between.
    [Fact]
    public void WhoStandsUpAtItsStartHasItShut()
    {
        var cell = AloneAtIt(new() { Silo = true, TakesOre = true, Trial = new TrialWorld(new TrialRules(1, 2), _ => At) });
        cell.TryBeside(1, Press(BesideDo.Open), OutpostWorld.By(), 1);
        Assert.Single(cell.BesideToTell(1));
        for (var turn = 1u; cell.LastSeenOf(1)!.Body != (byte)BodyState.Downed; turn++)
        {
            Assert.InRange(turn, 1u, 9u);
            cell.SetShadows(2, [new Other(9, At with { XCm = At.XCm - 500 }, ShotTarget: 1, ShotDamage: 200, ShotTurn: turn)], cell.Turn);
        }

        for (var turn = cell.Turn + 1; cell.LastSeenOf(1)!.Body == (byte)BodyState.Downed; turn++)
        {
            Assert.InRange(turn, 1u, 100u);
            cell.Tick(turn);
        }

        Assert.Equal(At, cell.LastSeenOf(1)!.Place);
        Assert.Equal((byte)BesideKind.None, Assert.Single(cell.BesideToTell(cell.Turn)).Message.Kind);
    }

    // The one that takes over has the silo from its save, where no thing is named: the ledger says what lies there.
    [Fact]
    public void WhoTakesOverKnowsWhatLiesThere()
    {
        var world = Opened();
        world.Join(1, At, rows: [1]);
        world.Beside(1, BesideDo.In, Tool(1));
        world.Run(3);
        world.Beside(1, BesideDo.In, ore: 50);
        world.Run(3);

        world.Fall(2);
        world.RunUntil(() => world.Has(1));
        world.Run(50);
        BothHave(world, 1, 425, 75);
        world.Beside(1, BesideDo.Open);
        world.Run(1);
        Assert.Equal([Tool(1)], Inside(world, 1));
        Assert.Equal((75, 1), (Told(world, 1).Ore, world.ToldTo<JobNow>(1).Last().Inside));

        Assert.Equal(ThingRefusal.None, world.Beside(1, BesideDo.Out, Tool(1)).Refusal);
        world.Run(3);
        Assert.Equal([Tool(1)], world.Cell(1).CarriedBy(1));
    }

    // It has the silo from its save before the ledger has said what lies there: that nothing does is not told.
    [Fact]
    public void NothingIsToldBeforeTheLedgerHasSaidWhatLiesThere()
    {
        var cell = new Cell { Outpost = true, Silo = true, TakesOre = true };
        cell.Tick(1);
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(OpenWith25));
        cell.Join(1, At, "abc");
        cell.TryBeside(1, Press(BesideDo.Open), OutpostWorld.By(), 1);
        Assert.Empty(cell.BesideToTell(1));
        Assert.Empty(cell.BesideToTell(12));

        cell.TakeThings(new([new(LedgerAssets.Crate(Tool(1)), InTheSilo, 0, 0)], [new(InTheSilo, LedgerAssets.Ore, 25)]), 2);
        Assert.Equal([Tool(1)], Assert.Single(cell.BesideToTell(13)).Message.Things.Select(t => t.Id));
    }

    // It is the same for all who have it open, and is put together once.
    [Fact]
    public void AllWhoHaveItOpenAreToldTheSame()
    {
        var room = new Room([1, 21], one: [], two: []);
        room.Cell.TryBeside(1, Press(BesideDo.Open), OutpostWorld.By(), room.Cell.Turn);
        room.Cell.TryBeside(2, Press(BesideDo.Open), OutpostWorld.By(), room.Cell.Turn);

        var told = room.Cell.BesideToTell(room.Cell.Turn);
        Assert.Equal([1, 2], told.Select(t => t.PlayerId));
        Assert.Same(told[0].Message, told[1].Message);
    }

    // Brought along from another server, and this one knows nothing of what it is.
    [Fact]
    public void AThingNobodyKnowsDoesNotGoIn()
    {
        var cell = AloneAtIt(new() { Silo = true, TakesOre = true });
        cell.Adopt(new HandOver(2, Beside, 1, Carried: [99]));
        Assert.Equal([99], cell.CarriedBy(2));

        Assert.Equal(ThingRefusal.NotFree, cell.TryBeside(2, Press(BesideDo.In, 99), OutpostWorld.By(), 2).Refusal);
    }

    // The bag had less than was thought: nobody was at it first, and it is asked again.
    [Fact]
    public void OreOneDoesNotHaveIsNotSomebodyElses()
    {
        var world = Opened();
        world.Join(1, At);
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(BoxBookings.ThrowOreAway(1, 460, new(7, 7), 1))));

        Assert.Null(world.Beside(1, BesideDo.In, ore: 50).Told);
        world.Run(3);
        Assert.Equal(BookOutcome.Lacking, world.Asked.Single(a => a.Request.Key.StartsWith("stow-ore-", StringComparison.Ordinal)).Outcome);
        Assert.Equal(Waits, Assert.Single(world.ToldTo<Emptied>(1)));
    }

    // For the log: every ore that moved, or did not, and which way.
    [Fact]
    public void WhatCameOfTheOreIsKeptForTheLog()
    {
        var world = new OutpostWorld();
        var cell = world.Cell();
        world.Join(cell, 1, 60, At);
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(OpenWith25));
        void Answers(BesideDo what, BookOutcome outcome) =>
            cell.SettleFetch(cell.TryBesideOre(1, Press(what, ore: what == BesideDo.In ? 50 : 0), OutpostWorld.By(), 102).Booking!.Key, outcome, 103);

        Answers(BesideDo.In, BookOutcome.Booked);
        Answers(BesideDo.In, BookOutcome.Changed);
        Answers(BesideDo.Out, BookOutcome.Booked);

        Assert.Equal(
            [
                new(1, OreGoes.ToSilo, new((byte)EmptiedWhat.Took, 50, OreLeft: 75)),
                new(1, OreGoes.ToSilo, new((byte)EmptiedWhat.SomebodyWasFirst)),
                new(1, OreGoes.FromSilo, new((byte)EmptiedWhat.Took, 75)),
            ],
            cell.OreMoves());
        Assert.Empty(cell.OreMoves());
    }

    [Fact]
    public void WhatIsWornDoesNotGoIn()
    {
        var world = Opened();
        world.Join(1, At, rows: [1]);
        var cell = world.Cell(1);
        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Tool(1), (byte)GearPlace.Tool, world.Turn));
        Assert.Equal(ThingRefusal.Busy, world.Beside(1, BesideDo.In, Tool(1)).Refusal);
        world.Run(40);
        Assert.Equal(GearPlace.Tool, cell.PlaceOf(1, Tool(1)));
        Assert.Equal(ThingRefusal.DoesNotGoThere, world.Beside(1, BesideDo.In, Tool(1)).Refusal);

        Assert.Equal(ThingRefusal.None, cell.TryPlace(1, Tool(1), 0, world.Turn));
        Assert.Equal(ThingRefusal.Busy, world.Beside(1, BesideDo.In, Tool(1)).Refusal);
        world.Run(40);
        Assert.Empty(world.Booked("box-"));
        Assert.Equal(ThingRefusal.None, world.Beside(1, BesideDo.In, Tool(1)).Refusal);
    }

    // The ore is all out, and still something is left: what one reads is not that nothing is.
    [Fact]
    public void AToolLeftThereIsSaid()
    {
        var world = Opened();
        world.Join(1, At, rows: [1]);
        world.Beside(1, BesideDo.In, Tool(1));
        world.Run(3);

        Assert.Null(world.Beside(1, BesideDo.Out).Told);
        world.Run(3);

        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 25, ThingsLeft: 1), Assert.Single(world.ToldTo<Emptied>(1)));
        BothHave(world, 1, 500, 0);
    }

    // What comes out is asked as what one picks up is.
    [Fact]
    public void WhatDoesNotGoAlongOrDoesNotFitStaysThere()
    {
        var world = Opened();
        world.Join(1, At, rows: [1]);
        world.Beside(1, BesideDo.In, Tool(1));
        world.Run(3);
        foreach (var row in new[] { 2, 3 })
        {
            Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(OutpostBookings.TakeFromLocker(Locker.StockOf(1)[row - 1].Id, 1, 1))));
        }

        world.Run(40);
        Assert.Equal(ThingRefusal.EnoughAlong, world.Beside(1, BesideDo.Out, Tool(1)).Refusal);

        var full = Opened(100, 750);
        full.Join(1, At, rows: [1]);
        full.Join(2, Beside);
        full.Beside(1, BesideDo.In, Tool(1));
        full.Run(3);
        Assert.Equal(ThingRefusal.TooHeavy, full.Beside(2, BesideDo.Out, Tool(1)).Refusal);
    }

    // Its place and its weight are taken while it is on its way out.
    [Fact]
    public void WhatComesOutHasItsRoomWhileItIsOnItsWay()
    {
        var world = Opened(600, 200);
        world.Join(1, At, rows: [1]);
        world.Beside(1, BesideDo.In, Tool(1));
        world.Run(3);
        var room = Backpack.RoomForOre([Packed.Of(Locker.StockOf(1)[0].Recipe)], 600);
        world.Way = () => 5;
        Assert.Equal(ThingRefusal.None, world.Beside(1, BesideDo.Out, Tool(1)).Refusal);
        world.Run(1);
        Assert.Equal(Waits, world.Beside(1, BesideDo.Out).Told);
        world.Run(20);
        world.Beside(1, BesideDo.Out);
        world.Run(20);
        BothHave(world, 1, 600 + room, 200 - room);
    }

    [Fact]
    public void AsMuchOreComesOutAsThePressAsksFor()
    {
        var world = Opened(100, 300);
        world.Join(1, At);

        Assert.Null(world.Beside(1, BesideDo.Out, ore: 200).Told);
        world.Run(3);

        Assert.Equal(200, Assert.Single(world.Booked("fetch-ore-")).Amount);
        BothHave(world, 1, 300, 400);
    }

    // What Take all sends, in one turn: the ore that leaves room for the tool, and then the tool.
    [Fact]
    public void OreThatLeavesRoomAndThenTheThing()
    {
        var world = WithItsToolInTheSilo(out var room);

        Assert.Null(world.Beside(1, BesideDo.Out, ore: room).Told);
        Assert.Equal(ThingRefusal.None, world.Beside(1, BesideDo.Out, Tool(1)).Refusal);
        world.Run(10);

        Assert.Equal([Tool(1)], world.Cell(1).CarriedBy(1));
        BothHave(world, 1, 100 + room, 600 - room);
        Assert.Equal(TookToTheBrim(room), Assert.Single(world.ToldTo<Emptied>(1)));
    }

    // A second thing lies there that the bag has no room for and nobody asks for: that one is left, and the one on its way is not.
    [Fact]
    public void OnlyWhatIsOnItsWayIsNotSaidToBeLeft()
    {
        var world = Opened(100, 500);
        world.Join(1, At, rows: [1, 2]);
        world.Beside(1, BesideDo.In, Tool(1));
        world.Run(3);
        Assert.Equal(ThingRefusal.None, world.Beside(1, BesideDo.In, Locker.StockOf(1)[1].Id).Refusal);
        world.Run(3);
        world.Way = () => 5;

        Assert.Null(world.Beside(1, BesideDo.Out, ore: 50).Told);
        Assert.Equal(ThingRefusal.None, world.Beside(1, BesideDo.Out, Tool(1)).Refusal);
        world.Run(30);

        Assert.Equal([Tool(1)], world.Cell(1).CarriedBy(1));
        Assert.Equal(1, Assert.Single(world.ToldTo<Emptied>(1)).ThingsLeft);
        BothHave(world, 1, 150, 350);
    }

    // Whichever of the two the ledger answers first, the player has and hears the same.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheOreAndTheThingAreAnsweredInAnyOrder(bool theThingFirst)
    {
        var world = WithItsToolInTheSilo(out var room);
        var cell = world.Cell(1);
        var ore = cell.TryBesideOre(1, Press(BesideDo.Out, ore: room), OutpostWorld.By(2), world.Turn).Booking!;
        var tool = cell.TryBeside(1, Press(BesideDo.Out, Tool(1)), OutpostWorld.By(2), world.Turn).Booking!;
        void AnswersTheOre() => Assert.True(cell.SettleFetch(ore.Key, world.Book.Book(OutpostWorld.ToTransfer(ore)), world.Turn));
        void AnswersTheThing() => cell.Settle(tool.Key, world.Book.Book(OutpostWorld.ToTransfer(tool)), world.Turn);

        Action[] answers = theThingFirst ? [AnswersTheThing, AnswersTheOre] : [AnswersTheOre, AnswersTheThing];
        foreach (var answer in answers)
        {
            answer();
        }

        Assert.Equal(TookToTheBrim(room), Assert.Single(cell.EmptiedToTell()).Message);
        Assert.Equal([Tool(1)], cell.CarriedBy(1));
        BothHave(world, 1, 100 + room, 600 - room);
    }

    // The same two presses, and before either is answered the player is shot down, or its server falls, with the bookings sent or not;
    // or it is to go to the other cell, and does once they are answered. The tool is in one place, and no ore is lost or doubled.
    [Theory]
    [InlineData("is shot down", true)]
    [InlineData("goes to the other cell", true)]
    [InlineData("gets another server", true)]
    [InlineData("gets another server", false)]
    public void OreAndAThingOnTheirWayTogether(string thePlayer, bool reachesTheLedger)
    {
        var world = WithItsToolInTheSilo(out var room);
        world.Join(3, Beside);
        var (has, holder) = (100 + room, LedgerAccount.Player(1));
        world.Unanswered = thePlayer == "is shot down";
        world.Way = world.Unanswered ? null : () => 10;
        Assert.Null(world.Beside(1, BesideDo.Out, ore: room).Told);
        Assert.Equal(ThingRefusal.None, world.Beside(1, BesideDo.Out, Tool(1)).Refusal);
        world.Silent = !reachesTheLedger;
        world.Run(1);
        world.Silent = false;
        Assert.Equal((100, 600), (world.Cell(1).OreOf(1), world.Cell(1).SiloOre));
        Assert.Empty(world.Cell(1).CarriedBy(1));

        switch (thePlayer)
        {
            case "is shot down":
                world.ShootDown(1, 3);
                world.Cell(1).CallForHelp(1);
                world.Run(1_000);
                Assert.False(world.IsAwake(1));
                world.Unanswered = false;
                world.RunUntil(() => world.IsAwake(1));
                world.Run(30);
                holder = LedgerAccount.Thing(Backpacks.IdOf(1, 1));
                break;
            case "goes to the other cell":
                Assert.True(world.Cell(1).WaitsForThings(1, world.Turn));
                world.Run(25);
                Assert.False(world.Cell(1).HasPendingThings(1));
                world.Change(1, h => h with { State = At with { XCm = -155_000 } });
                world.Run(60);
                Assert.Equal(1, world.ServerOf(1));
                break;
            default:
                world.Fall(2);
                world.Run(150);
                (has, holder) = reachesTheLedger ? (has, holder) : (100, InTheSilo);
                break;
        }

        var isDown = thePlayer == "is shot down";
        Assert.Equal(holder, world.Holder(Tool(1)));
        Assert.Equal(holder == LedgerAccount.Player(1) ? [Tool(1)] : [], world.Cell(1).CarriedBy(1));
        Assert.Equal((has, 700 - has), (world.Ore(isDown ? holder : LedgerAccount.Player(1)), world.Ore(InTheSilo)));
        Assert.Equal((isDown ? 0 : has, 700 - has), (world.Cell(1).OreOf(1), world.CellOf(2).SiloOre));
        world.Holds();
    }

    // One who joins has nothing here before the ledger has said what it holds: until then nothing comes out, and no ore goes in.
    [Fact]
    public void WhoHasJustJoinedWaits()
    {
        var room = new Room([1], one: [], two: []);
        room.Cell.Join(3, At, "abc", unheard: true);

        Assert.Equal(ThingRefusal.NotFree, room.Asks(3, BesideDo.Out, 1).Refusal);
        Assert.Equal((null, Waits), room.Cell.TryBesideOre(3, Press(BesideDo.In, ore: 5), OutpostWorld.By(), room.Cell.Turn));
        room.Hears();
        Assert.NotNull(room.Asks(3, BesideDo.Out, 1).Booking);
    }

    // The key of an ore booking names no square: a second in the same turn would have the first one's, and be lost without a word. So
    // one is on its way for each player, and one of the silo's at all.
    [Theory]
    [InlineData(BesideDo.In)]
    [InlineData(BesideDo.Out)]
    public void TwoOrePressesInOneTurnAreOne(BesideDo then)
    {
        var world = Opened();
        world.Join(1, At);
        world.Join(2, Beside);

        Assert.Null(world.Beside(1, BesideDo.In, ore: 50).Told);
        Assert.Equal(Waits, world.Beside(1, then, ore: 50).Told);
        Assert.Equal(Waits, world.Beside(2, then, ore: 50).Told);
        Assert.Equal(Waits, world.Fetch(1));
        world.Run(3);
        Assert.Single(world.Booked("stow-ore-"));
        BothHave(world, 1, 425, 75);

        // The next is another, in a turn of its own.
        Assert.Null(world.Beside(1, BesideDo.In, ore: 50).Told);
        world.Run(3);
        Assert.Equal(2, world.Booked("stow-ore-").Count());
        BothHave(world, 1, 375, 125);
    }

    // A pile of packs is one booking each, all in one turn.
    [Fact]
    public void APileGoesInAtOnce()
    {
        var room = new Room([], one: [21, 22, 23, 24, 25], two: []);
        var asked = Enumerable.Range(21, 5).Select(id => room.Asks(1, BesideDo.In, id).Booking!).ToList();
        Assert.Equal(5, asked.Select(a => a.Key).Distinct().Count());
        foreach (var booking in asked)
        {
            room.Settles(booking);
        }

        Assert.Empty(room.Cell.CarriedBy(1));
        Assert.Equal(5, room.Cell.JobOf(1)!.Inside);
    }

    [Fact]
    public void OrePutBackIsSavedAtOnce()
    {
        var world = Opened();
        world.Join(1, At);
        var cell = world.Cell(1);
        var booking = cell.TryBesideOre(1, Press(BesideDo.In, ore: 50), OutpostWorld.By(2), world.Turn).Booking!;
        cell.Work(world.Turn + 1);
        Assert.False(cell.OreFetched);

        cell.SettleFetch(booking.Key, BookOutcome.Booked, world.Turn + 2);
        Assert.True(cell.OreFetched);
        Assert.Equal(75, cell.SiloSave()!.Ore);
    }

    [Fact]
    public void OreTheLedgerRefusedIsStillCarried()
    {
        var world = Opened();
        world.Join(1, At);
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(ThingBookings.FetchOre(9, 25, 25, new(7, 7), world.Turn))));

        Assert.Null(world.Beside(1, BesideDo.In, ore: 50).Told);
        world.Run(3);
        Assert.Equal(new Emptied((byte)EmptiedWhat.SomebodyWasFirst), Assert.Single(world.ToldTo<Emptied>(1)));
        world.Run(30);
        BothHave(world, 1, 475, 0);

        Assert.Null(world.Beside(1, BesideDo.In, ore: 50).Told);
        world.Run(3);
        BothHave(world, 1, 425, 50);
    }

    // Another server's player took it a moment before: it is not free, which it is to nobody who reads it.
    [Fact]
    public void AThingSomebodyElseTookIsNotFree()
    {
        var world = Opened();
        world.Join(1, At, rows: [1]);
        world.Beside(1, BesideDo.In, Tool(1));
        world.Run(3);
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(BoxBookings.Out(9, Tool(1), new(7, 7), world.Turn))));

        world.Beside(1, BesideDo.Out, Tool(1));
        world.Run(2);
        Assert.Equal((byte)ThingRefusal.NotFree, world.ToldTo<BackpackNow>(1).Last().Refusal);
        world.Run(30);
        Assert.Empty(world.Cell(1).CarriedBy(1));
        Assert.Equal(0, world.Cell(1).JobOf(1)!.Inside);
        Assert.Equal(ThingRefusal.NotFree, world.Beside(1, BesideDo.Out, Tool(1)).Refusal);
    }

    [Fact]
    public void ALostAnswerPutsItInOnce()
    {
        var world = Opened();
        world.Join(1, At, rows: [1]);
        world.Unanswered = true;
        world.Beside(1, BesideDo.In, ore: 50);
        world.Beside(1, BesideDo.In, Tool(1));
        world.Run(25);
        BothHaveNotHeard(world);
        world.Unanswered = false;
        world.Run(15);

        BothHave(world, 1, 425, 75);
        Assert.Empty(world.Cell(1).CarriedBy(1));
        Assert.Single(world.Booked("stow-ore-"));
        Assert.Single(world.Booked("box-in-"));
        world.Run(60);
        BothHave(world, 1, 425, 75);

        static void BothHaveNotHeard(DistressWorld world)
        {
            Assert.Equal((475, 25), (world.Cell(1).OreOf(1), world.Cell(1).SiloOre));
            Assert.Equal([Tool(1)], world.Cell(1).CarriedBy(1));
        }
    }

    // The silo went to another server after the press, or came back from one: what lies in it then only the ledger's next answer says.
    [Fact]
    public void OrePutInASiloThatWentAwayIsCountedByTheLedger()
    {
        var world = Opened();
        world.Join(1, At);
        var cell = world.Cell(1);
        var saved = cell.SiloSave()! with { Holders = [], HeldOre = [], OneAnchor = [] };
        var booking = cell.TryBesideOre(1, Press(BesideDo.In, ore: 50), OutpostWorld.By(2), world.Turn).Booking!;
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(booking)));
        cell.ForgetSilo();
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(saved with { Ore = 60 }));

        cell.SettleFetch(booking.Key, BookOutcome.Booked, world.Turn);
        Assert.Equal((425, 60), (cell.OreOf(1), cell.SiloOre));
        cell.TakeThings(world.Answer(), world.Turn + 1);
        BothHave(world, 1, 425, 75);
    }

    // Three press whatever they can while everything takes its time, in any order, windows are closed and opened and the server falls,
    // sometimes with the silo as it was at the start: nothing is lost or doubled, and all agree in the end.
    [Fact]
    public void WhateverComesLateAllAgreeInTheEnd()
    {
        string[] ways = ["stow-ore-", "fetch-ore-", "box-in-", "box-out-"];
        var booked = new int[ways.Length];
        for (var seed = 1; seed <= 40; seed++)
        {
            var random = new Random(seed);
            var world = Opened(600, 275);
            State[] places = [At, Beside, Behind];
            for (var player = 1; player <= 3; player++)
            {
                world.Join(player, places[player - 1], rows: [1, 3]);
            }

            int[] things = [.. Enumerable.Range(1, 3).SelectMany(p => new[] { Tool(p), Pack(p) })];
            var start = world.CellOf(2).SiloSave()!;
            world.Way = () => random.Next(0, 9);
            var falls = random.Next(5, 90);
            for (var turn = 0; turn < 120; turn++)
            {
                world.Unanswered = random.Next(0, 4) == 0;
                foreach (var player in Enumerable.Range(1, 3).Where(p => world.Has(p) && random.Next(0, 4) == 0))
                {
                    if (random.Next(0, 12) == 0)
                    {
                        world.Open(player, world.Close(player));
                    }

                    var what = random.Next(0, 2) == 0 ? BesideDo.In : BesideDo.Out;
                    world.Beside(player, what, random.Next(0, 2) == 0 ? 0 : things[random.Next(things.Length)], what == BesideDo.In || turn % 2 == 0 ? 50 : 0);
                }

                if (turn == falls)
                {
                    world.Fall(2, seed % 2 == 0 ? start : null);
                }

                world.Run(1);
            }

            world.Unanswered = false;
            world.Run(150);

            for (var way = 0; way < ways.Length; way++)
            {
                booked[way] += world.Booked(ways[way]).Count();
            }

            for (var player = 1; player <= 3; player++)
            {
                BothHave(world, player, (int)Has(world, player), (int)world.Ore(InTheSilo));
                Assert.Equal(world.Owned(LedgerAccount.Player(player)).Order(), world.Cell(player).CarriedBy(player).Select(LedgerAssets.Crate).Order());
                Assert.Equal(world.Owned(InTheSilo).Length, world.Cell(player).JobOf(player)!.Inside);
                Assert.False(world.Cell(player).HasPendingThings(player), $"player {player} still waits, seed {seed}");
            }

            Assert.Equal(6, Enumerable.Range(1, 3).Sum(p => world.Owned(LedgerAccount.Player(p)).Length) + world.Owned(InTheSilo).Length);
        }

        Assert.All(booked, count => Assert.InRange(count, 25, int.MaxValue));
    }

    // Player 1 has 100 ore and stands at the silo, where its tool lies with 600; there is room for the tool and this much ore.
    private static DistressWorld WithItsToolInTheSilo(out int room)
    {
        var world = Opened(100, 300);
        world.Join(1, At, rows: [1]);
        world.Beside(1, BesideDo.In, Tool(1));
        world.Run(10);
        room = Backpack.RoomForOre([Packed.Of(Locker.StockOf(1)[0].Recipe)], 100);
        Assert.InRange(room, 1, 599);
        return world;
    }

    // What one hears who took so much ore of the 600 that no more has room beside its tool.
    private static Emptied TookToTheBrim(int room) => new((byte)EmptiedWhat.Took, room, OreLeft: 600 - room, Stays: (byte)EmptiedStays.Room);

    // A cell in its first turn, with player 1 at the open silo, that has heard of the ledger.
    private static Cell AloneAtIt(Cell cell)
    {
        cell.Tick(1);
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(OpenWith25));
        cell.Join(1, At, "abc");
        cell.TakeThings(new([], [new(InTheSilo, LedgerAssets.Ore, 25)]), 1);
        return cell;
    }

    // The open silo with these things in it, and two at it who carry the others: 1 to 14 and 31 and up are crates, 21 to 26 packs.
    private sealed class Room
    {
        private readonly OutpostWorld world = new();

        public Room(int[] inside, int[] one, int[] two)
        {
            int[] all = [.. inside, .. one, .. two];
            Cell = new Cell { Silo = true, TakesOre = true, GroundThings = [.. all.Select(id => (id, At.XCm, At.ZCm, id is > 20 and < 30 ? CellThings.Pack : id > 40 ? Small : CrateRecipe.First))] };
            foreach (var id in all)
            {
                Books(ThingBookings.Place(id, At.XCm, At.ZCm));
                Books(ThingBookings.PickUp(id, one.Contains(id) ? 1 : two.Contains(id) ? 2 : 9, 1));
            }

            foreach (var id in inside)
            {
                Books(BoxBookings.In(9, id, new(7, 7), 2));
            }

            Cell.Tick(100);
            Assert.Equal(SiloTake.Taken, Cell.TryTakeSiloSave(OpenWith25));
            Cell.Join(1, At, "abc");
            Cell.Join(2, Beside, "abc");
            Hears();
            Assert.Equal(one, Cell.CarriedBy(1));
        }

        public Cell Cell { get; }

        // The ledger is asked in the next turn, and answers.
        public void Hears()
        {
            Cell.Tick(Cell.Turn + 1);
            world.Tell(Cell, Cell.Turn);
        }

        public ThingAction Asks(int player, BesideDo what, int thing) => Cell.TryBeside(player, Press(what, thing), OutpostWorld.By(), Cell.Turn);

        public void Settles(BookRequest booking) => Cell.Settle(booking.Key, world.Book.Book(OutpostWorld.ToTransfer(booking)), Cell.Turn);

        // One press, booked and answered, and then a turn; the refusal when there was nothing to book.
        public ThingRefusal Moves(int player, BesideDo what, int thing)
        {
            var action = Asks(player, what, thing);
            if (action.Booking is { } booking)
            {
                Settles(booking);
                Hears();
            }

            return action.Refusal;
        }

        private void Books(BookRequest booking) => Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(booking)));
    }
}
