using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;
using Gametest.Rules.Tests.Ledger;

namespace Gametest.Rules.Tests.Outposts;

// What the lift left lies in the open silo, and whoever stands at it fetches what it has room for: once, and never more than
// the ledger has there. Players 1 and 2 lifted 475 and 500 where nothing else is said, and 25 are left.
public class CellSiloRestTests
{
    private static readonly State At = new(Silo.XCm - 250, Silo.ZCm, 9_000);
    private static readonly State Beside = At with { ZCm = At.ZCm + 150 };
    private static readonly State Behind = At with { ZCm = At.ZCm - 150 };
    private static readonly string InTheSilo = LedgerAccount.Thing(Silo.ThingId);
    private static readonly Emptied Waits = new((byte)EmptiedWhat.OneAtATime);
    private static readonly Emptied NotHere = new((byte)EmptiedWhat.NotHere);
    private static readonly Emptied TookAll = new((byte)EmptiedWhat.Took, 25);

    private static DistressWorld Opened(int one = 475, int two = 500)
    {
        var world = new DistressWorld();
        world.OpenSilo(one, two);
        return world;
    }

    private static Emptied Answer(DistressWorld world, int player) => Assert.Single(world.ToldTo<Emptied>(player));

    private static long Has(DistressWorld world, int player) => world.Ore(LedgerAccount.Player(player));

    // The ledger, and the cell of the player, have the same: the player's ore and what is left.
    private static void BothHave(DistressWorld world, int player, int ore, int left)
    {
        Assert.Equal((ore, left), (Has(world, player), world.Ore(InTheSilo)));
        Assert.Equal((ore, left), (world.Cell(player).OreOf(player), world.Cell(player).SiloOre));
        world.Holds();
    }

    // Emptied by a server this one knows nothing of.
    private static void EmptiedElsewhere(DistressWorld world, int by = 9) =>
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(ThingBookings.FetchOre(by, 25, 25, new(7, 7), world.Turn))));

    [Fact]
    public void WhoHasRoomTakesTheRestAndTheLedgerHasIt()
    {
        var world = Opened();
        world.Join(1, At);

        Assert.Null(world.Fetch(1));
        BothHave(world, 1, 475, 25);
        world.Run(3);

        Assert.Equal(TookAll, Answer(world, 1));
        BothHave(world, 1, 500, 0);
        world.Run(60);
        BothHave(world, 1, 500, 0);
        Assert.Equal((0, 500), (world.ToldTo<JobNow>(1).Last().Ore, world.ToldTo<JobNow>(1).Last().Carried));
        Assert.Equal(500, world.ToldTo<BackpackNow>(1).Last().Ore);
        Assert.Equal(NotHere, world.Fetch(1));
    }

    [Fact]
    public void WhoHasRoomForTenTakesTenAndHearsOfTheRest()
    {
        var world = Opened(614, 361);
        world.Join(1, At, rows: [1]);

        Assert.Null(world.Fetch(1));
        world.Run(3);
        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 10, OreLeft: 15, Stays: (byte)EmptiedStays.Room), Answer(world, 1));
        BothHave(world, 1, 624, 15);

        world.PutDown(1, Locker.StockOf(1)[0].Id);
        world.Run(3);
        Assert.Null(world.Fetch(1));
        world.Run(3);
        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 15), world.ToldTo<Emptied>(1).Last());
        BothHave(world, 1, 639, 0);
    }

    // Player 1 has 250 with it: 500 lie there, and there is room for them all.
    [Theory]
    [InlineData(0, 500)]
    [InlineData(250, 250)]
    [InlineData(1, 1)]
    [InlineData(600, 500)]
    [InlineData(-5, 500)]
    public void WhoAsksForLessGetsLess(int asked, int gets)
    {
        var world = Opened(250, 250);
        world.Join(1, At);

        Assert.Null(world.Fetch(1, asked));
        world.Run(3);

        // It is not for want of room that the rest stays.
        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, gets, OreLeft: 500 - gets), Answer(world, 1));
        BothHave(world, 1, 250 + gets, 500 - gets);
    }

    // There is room for 50 and no more: also who asked for just that has none for the rest.
    [Theory]
    [InlineData(125)]
    [InlineData(50)]
    public void WhoFillsTheBagHearsThatThereIsNoRoomForTheRest(int asked)
    {
        var world = Opened(700, 50);
        world.Join(1, At);

        Assert.Null(world.Fetch(1, asked));
        world.Run(3);

        Assert.Equal(new Emptied((byte)EmptiedWhat.Took, 50, OreLeft: 200, Stays: (byte)EmptiedStays.Room), Answer(world, 1));
        BothHave(world, 1, 750, 200);
    }

    [Fact]
    public void ItIsAsMuchForOneWhoLiftedNothing()
    {
        var world = Opened();
        world.Join(3, At);

        Assert.Null(world.Fetch(3));
        world.Run(3);

        Assert.Equal(TookAll, Answer(world, 3));
        BothHave(world, 3, 25, 0);
    }

    [Fact]
    public void OfTwoWhoFetchAtOnceOneGetsIt()
    {
        var world = Opened();
        world.Join(1, At);
        world.Join(2, Beside);

        Assert.Null(world.Fetch(1));
        Assert.Equal(Waits, world.Fetch(2));
        Assert.Equal(Waits, world.Fetch(1));
        world.Run(3);

        Assert.Equal(TookAll, Answer(world, 1));
        BothHave(world, 1, 500, 0);
        BothHave(world, 2, 500, 0);
        Assert.Single(world.Booked("fetch-"));
    }

    [Fact]
    public void WhoComesAfterAnotherServersFetchHearsThatSomebodyWasFirst()
    {
        var world = Opened();
        world.Join(1, At);
        EmptiedElsewhere(world);

        Assert.Null(world.Fetch(1));
        world.Run(3);
        Assert.Equal(new Emptied((byte)EmptiedWhat.SomebodyWasFirst), Answer(world, 1));
        Assert.Equal(475, world.Cell(1).OreOf(1));
        world.Run(30);

        BothHave(world, 1, 475, 0);
        Assert.Equal(NotHere, world.Fetch(1));
    }

    // Both servers have the silo open with 25 in it, as when one took over from the other, which has not stopped yet.
    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public void OfTwoServersOneGetsIt(int first, int second)
    {
        var world = new OutpostWorld();
        world.Book.Book(OutpostWorld.ToTransfer(OldBookings.TakeOre(8, 975)));
        Dictionary<int, Cell> cells = [];
        Dictionary<int, BookRequest> asked = [];
        foreach (var number in new[] { 1, 2 })
        {
            var cell = cells[number] = world.Cell();
            Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(new([0, 1, 2, 3], 25, 100, 100, 0, false, 0, [], [], [])));
            cell.Join(number, At, "abc");
            asked[number] = cell.TryFetchOre(number, OutpostWorld.By(number), 101).Booking!;
        }

        Assert.True(cells[first].SettleFetch(asked[first].Key, world.Book.Book(OutpostWorld.ToTransfer(asked[first])), 102));
        Assert.True(cells[second].SettleFetch(asked[second].Key, world.Book.Book(OutpostWorld.ToTransfer(asked[second])), 102));

        Assert.Equal(TookAll, cells[first].EmptiedToTell().Single().Message);
        Assert.Equal(new Emptied((byte)EmptiedWhat.SomebodyWasFirst), cells[second].EmptiedToTell().Single().Message);
        Assert.Equal((25, 0), (cells[first].OreOf(first), cells[second].OreOf(second)));
        world.Tell(cells[second], 103);
        Assert.Equal((0, 0), (cells[first].SiloOre, cells[second].SiloOre));
        world.Holds();
    }

    [Fact]
    public void ALostAnswerTakesItOnce()
    {
        var world = Opened();
        world.Join(1, At);
        world.Unanswered = true;
        Assert.Null(world.Fetch(1));
        world.Run(25);
        Assert.Equal(Waits, world.Fetch(1));
        world.Unanswered = false;
        world.Run(15);

        Assert.Equal(TookAll, Answer(world, 1));
        Assert.Single(world.Booked("fetch-"));
        Assert.Contains(world.Asked, a => a.Outcome == BookOutcome.Duplicate && a.Request.Key.StartsWith("fetch-", StringComparison.Ordinal));
        BothHave(world, 1, 500, 0);
        world.Run(60);
        BothHave(world, 1, 500, 0);
    }

    // The same answer twice, and one for a booking that is not on its way: nothing more comes of it.
    [Fact]
    public void AnAnswerThatComesAgainChangesNothing()
    {
        var world = Opened();
        world.Join(1, At);
        world.Fetch(1);
        world.Run(3);
        var key = world.Booked("fetch-").Single().Key;

        Assert.False(world.Cell(1).SettleFetch(key, BookOutcome.Booked, world.Turn));
        Assert.False(world.Cell(1).SettleFetch(key, BookOutcome.Duplicate, world.Turn, resent: true));
        Assert.False(world.Cell(1).SettleFetch("fetch-ore-1000000-1-9-9-9", BookOutcome.Booked, world.Turn));

        BothHave(world, 1, 500, 0);
        Assert.Empty(world.Cell(1).EmptiedToTell());
    }

    // The ledger's word of what each holds may overtake its word that the fetch is booked, or come after it from before it.
    [Fact]
    public void AnAnswerFromAnotherTimeIsNotReckonedTwice()
    {
        var world = Opened();
        world.Join(1, At);
        var cell = world.Cell(1);
        var before = world.Answer();
        var (booking, _) = cell.TryFetchOre(1, OutpostWorld.By(2), world.Turn);
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(booking!)));

        cell.TakeThings(world.Answer(), world.Turn + 1);
        Assert.Equal((475, 25), (cell.OreOf(1), cell.SiloOre));
        Assert.True(cell.SettleFetch(booking!.Key, BookOutcome.Booked, world.Turn + 2));
        Assert.Equal((500, 0), (cell.OreOf(1), cell.SiloOre));
        cell.TakeThings(before, world.Turn + 1);

        BothHave(world, 1, 500, 0);
    }

    [Fact]
    public void WithoutRoomItSaysSoAndNothingIsBooked()
    {
        var world = Opened(750, 225);
        world.Join(1, At);

        Assert.Equal(new Emptied((byte)EmptiedWhat.NoRoom, OreLeft: 25, Stays: (byte)EmptiedStays.Room), world.Fetch(1));

        world.Run(30);
        Assert.Empty(world.Booked("fetch-"));
        BothHave(world, 1, 750, 25);
    }

    [Fact]
    public void NotBeforeTheLiftNorFromAfarNorByOneWhoIsDown()
    {
        var shut = new DistressWorld();
        shut.Join(1, At);
        Assert.Equal(default, shut.Cell(1).TryFetchOre(1, OutpostWorld.By(2), shut.Turn));

        var world = Opened();
        world.Join(1, At with { XCm = Silo.XCm - 360 });
        world.Join(2, Beside, body: BodyState.Downed);
        world.Join(3, At with { XCm = Silo.XCm - Silo.ReachCm });
        Assert.Equal(NotHere, world.Fetch(1));
        Assert.Equal(default, world.Cell(2).TryFetchOre(2, OutpostWorld.By(2), world.Turn));
        Assert.Equal(default, world.Cell(2).TryFetchOre(4, OutpostWorld.By(2), world.Turn));
        Assert.Null(world.Fetch(3));

        var keeps = new Cell { Outpost = true, Silo = true };
        Assert.Equal(SiloTake.Taken, keeps.TryTakeSiloSave(new([0, 1, 2, 3], 25, 100, 100, 0, false, 0, [], [], [])));
        keeps.Join(1, At, "abc");
        Assert.Equal(default, keeps.TryFetchOre(1, OutpostWorld.By(), 1));
    }

    // What the ore tank lost when it was freed fast is on its way still when the lift is done: how much lies there is not settled, and
    // nobody gets any of it before it is.
    [Fact]
    public void WhileALossOfItsOreIsOnItsWayItWaits()
    {
        var world = new OutpostWorld();
        var cell = new Cell { Outpost = true, Silo = true, SideBySide = true, TwoHands = true, TakesOre = true };
        cell.Tick(100);
        cell.Join(1, At, "abc");
        cell.Join(2, Beside, "abc");
        List<BookRequest> losses = [];
        for (var turn = 101u; turn < 10_000 && cell.SiloSave()!.Done.Length < Silo.Steps.Count; turn++)
        {
            cell.Update(1, PlayerState.Of(turn, At, false, true, (byte)WorkWay.Fast));
            cell.Update(2, PlayerState.Of(turn, Beside, false, true, (byte)WorkWay.Fast));
            cell.Work(turn);
            losses.AddRange(cell.OreLosses(turn));
            cell.Tick(turn);
            cell.FinishMoves(turn);
        }

        world.Tell(cell, cell.Turn + 1);
        Assert.Equal((900, 1_000), (cell.SiloOre, world.Ore(InTheSilo)));
        Assert.Equal((null, Waits), cell.TryFetchOre(1, OutpostWorld.By(), cell.Turn));

        var loss = Assert.Single(losses);
        Assert.Equal(100, cell.SettleOre(loss.Key, world.Book.Book(OutpostWorld.ToTransfer(loss))));
        var (booking, _) = cell.TryFetchOre(1, OutpostWorld.By(), cell.Turn);
        Assert.True(cell.SettleFetch(booking!.Key, world.Book.Book(OutpostWorld.ToTransfer(booking)), cell.Turn));

        Assert.Equal((750, 150), (cell.OreOf(1), cell.SiloOre));
        Assert.Equal((750, 150), (world.Ore(LedgerAccount.Player(1)), world.Ore(InTheSilo)));
        world.Holds(lost: 100);
    }

    // What is on its way out of the silo has its room in the bag already; and one with a thing on its way in waits.
    [Fact]
    public void WhatIsFetchedHasItsRoomWhileItIsOnItsWay()
    {
        var world = Opened(600, 375);
        world.Join(1, At, rows: [1]);
        var tool = Locker.StockOf(1)[0].Id;
        world.PutDown(1, tool);
        world.Run(5);

        world.Way = () => 5;
        Assert.Null(world.Fetch(1));
        world.Run(1);
        Assert.Equal(ThingRefusal.TooHeavy, world.Cell(1).TryPickUp(1, tool, world.Turn).Refusal);
        world.Run(30);
        BothHave(world, 1, 625, 0);
    }

    [Fact]
    public void WhilePickingSomethingUpOneWaits()
    {
        var world = Opened();
        world.Join(1, At, rows: [1]);
        var tool = Locker.StockOf(1)[0].Id;
        world.PutDown(1, tool);
        world.Run(5);
        Assert.NotNull(world.Cell(1).TryPickUp(1, tool, world.Turn).Booking);

        Assert.Equal(Waits, world.Fetch(1));
    }

    // The next server has the silo as it was before the fetch: the ledger says that nothing is left.
    [Fact]
    public void ATakeOverAfterAFetchGivesNothingTwice()
    {
        var world = Opened();
        world.Join(1, At);
        var before = world.Cell(1).SiloSave()!;
        Assert.Equal(25, before.Ore);
        world.Fetch(1);
        world.Run(3);

        world.Fall(2, before);
        world.RunUntil(() => world.Has(1));
        for (var turn = 0; turn < 10; turn++)
        {
            world.Fetch(1);
            world.Run(1);
        }

        world.Run(100);

        BothHave(world, 1, 500, 0);
        Assert.Equal(NotHere, world.Fetch(1));
        Assert.Equal(500, Has(world, 2));
        Assert.Single(world.Booked("fetch-"));
    }

    // It falls with the fetch on its way: whether the booking comes to the ledger or not, the next server has what the ledger has.
    [Theory]
    [InlineData(false, 475, 25)]
    [InlineData(true, 500, 0)]
    public void ATakeOverBetweenAskingAndBookingLosesNothing(bool reachesTheLedger, int ore, int left)
    {
        var world = Opened();
        world.Join(1, At);
        world.Way = () => 10;
        world.Fetch(1);
        world.Silent = !reachesTheLedger;
        world.Run(1);
        world.Silent = false;
        world.Fall(2);
        world.Run(150);
        BothHave(world, 1, ore, left);
        Assert.Empty(world.ToldTo<Emptied>(1));

        world.Fetch(1);
        world.Run(60);
        BothHave(world, 1, 500, 0);
    }

    // The silo is saved in the turn of the fetch, and not only at the next save of all.
    [Fact]
    public void AFetchIsSavedAtOnce()
    {
        var world = Opened();
        world.Join(1, At);
        var cell = world.Cell(1);
        Assert.False(cell.OreFetched);
        var (booking, _) = cell.TryFetchOre(1, OutpostWorld.By(2), world.Turn);
        cell.Work(world.Turn + 1);
        Assert.False(cell.OreFetched);

        cell.SettleFetch(booking!.Key, BookOutcome.Booked, world.Turn + 2);
        Assert.True(cell.OreFetched);
        cell.Work(world.Turn + 2);
        Assert.True(cell.OreFetched);
        Assert.Equal(0, cell.SiloSave()!.Ore);
        Assert.Empty(cell.SiloSave()!.HeldOre);
        cell.Work(world.Turn + 3);
        Assert.False(cell.OreFetched);
    }

    [Fact]
    public void ARefusedFetchIsNoReasonToSave()
    {
        var world = Opened();
        world.Join(1, At);
        var (booking, _) = world.Cell(1).TryFetchOre(1, OutpostWorld.By(2), world.Turn);
        world.Cell(1).SettleFetch(booking!.Key, BookOutcome.Changed, world.Turn + 1);
        Assert.False(world.Cell(1).OreFetched);
    }

    [Fact]
    public void WhoLeavesTheCellWaitsForIt()
    {
        var world = Opened();
        world.Join(1, At);
        world.Way = () => 5;
        world.Fetch(1);
        world.Run(2);
        Assert.True(world.Cell(1).HasPendingThings(1));
        Assert.True(world.Cell(1).WaitsForThings(1, world.Turn));

        world.Run(15);

        Assert.False(world.Cell(1).HasPendingThings(1));
        Assert.Equal(500, world.Cell(1).Release(1)!.Ore);
    }

    // It waited its longest and went without the answer: the silo's server counts the silo, and the player's own the player.
    [Fact]
    public void WhoLeftBeforeTheAnswerHasItWhereItIs()
    {
        var world = Opened();
        world.Join(1, At);
        var (silo, next) = (world.CellOf(2), world.CellOf(1));
        var (booking, _) = silo.TryFetchOre(1, OutpostWorld.By(2), world.Turn);
        next.Adopt(silo.Release(1)!);
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(booking!)));

        Assert.True(silo.SettleFetch(booking!.Key, BookOutcome.Booked, world.Turn));
        next.TakeThings(world.Answer(), world.Turn + 1);

        Assert.Equal((0, 500, 500L), (silo.SiloOre, next.OreOf(1), Has(world, 1)));
        world.Holds();
    }

    // The window is closed with the fetch on its way, and opened again before or after it is answered.
    [Theory]
    [InlineData(2)]
    [InlineData(40)]
    public void WhoLogsOutWithAFetchOnItsWayHasItWhenItIsBack(int away)
    {
        var world = Opened();
        world.Join(1, At);
        world.Way = () => 8;
        world.Fetch(1);
        world.Run(1);
        var last = world.Close(1);
        world.Run(away);
        world.Open(1, last);
        world.Run(80);

        BothHave(world, 1, 500, 0);
    }

    // One who is shot down with a fetch on its way does not wake before it is booked, and leaves it with the rest where it fell.
    [Fact]
    public void WhatOneWhoFallsHadOnItsWayLiesInItsBackpack()
    {
        var world = Opened();
        world.Join(1, At);
        world.Join(3, Beside);
        world.Unanswered = true;
        Assert.Null(world.Fetch(1));
        world.ShootDown(1, 3);
        world.Cell(1).CallForHelp(1);
        world.Run(1_000);
        Assert.False(world.IsAwake(1));

        world.Unanswered = false;
        world.RunUntil(() => world.IsAwake(1));
        world.Run(30);

        Assert.Equal((0L, 500L, 0L), (Has(world, 1), world.Ore(LedgerAccount.Thing(Backpacks.IdOf(1, 1))), world.Ore(InTheSilo)));
        Assert.Equal(0, world.Cell(1).OreOf(1));
        world.Holds();
    }

    // The silo's place went to another server with the fetch on its way, and may come back: the late answer takes nothing from
    // a silo that is not the one it was fetched from. What lies in that one the ledger's next answer says.
    [Theory]
    [InlineData(true, 0)]
    [InlineData(false, 0)]
    [InlineData(false, 25)]
    public void AnAnswerAfterTheSiloWentToAnotherServerTakesNothingFromANewOne(bool comesWhileItIsAway, int comesBackWith)
    {
        var world = Opened();
        world.Join(1, At);
        var cell = world.Cell(1);
        var saved = cell.SiloSave()! with { Holders = [], HeldOre = [], OneAnchor = [] };
        var booking = cell.TryFetchOre(1, OutpostWorld.By(2), world.Turn).Booking!;
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(booking)));
        cell.ForgetSilo();
        if (comesWhileItIsAway)
        {
            Assert.True(cell.SettleFetch(booking.Key, BookOutcome.Booked, world.Turn));
            Assert.Equal((Silo.Ore, false, 500), (cell.SiloOre, cell.SiloWorthSaving, cell.OreOf(1)));
        }

        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(saved with { Ore = comesBackWith }));
        Assert.Equal(!comesWhileItIsAway, cell.SettleFetch(booking.Key, BookOutcome.Booked, world.Turn));
        Assert.Equal((comesBackWith, 500), (cell.SiloOre, cell.OreOf(1)));
        cell.TakeThings(world.Answer(), world.Turn + 1);
        BothHave(world, 1, 500, 0);
    }

    [Fact]
    public void ItWorksInAWorldWithoutTheOutpost()
    {
        var world = new DistressWorld(distress: false, outpost: false);
        world.OpenSilo();
        world.Join(1, At);

        Assert.Null(world.Fetch(1));
        world.Run(3);

        Assert.Equal(TookAll, Answer(world, 1));
        BothHave(world, 1, 500, 0);
    }

    // Nor does it need a thing on the ground to hear of the ledger: the copy follows there too.
    [Fact]
    public void WithoutTheOutpostTheCopyFollowsTheLedgerToo()
    {
        var world = new DistressWorld(distress: false, outpost: false);
        world.OpenSilo();
        world.Join(1, At);
        EmptiedElsewhere(world);
        world.Fetch(1);
        world.Run(30);

        Assert.Equal(new Emptied((byte)EmptiedWhat.SomebodyWasFirst), Answer(world, 1));
        BothHave(world, 1, 475, 0);
    }

    // Three press again and again while everything takes its time, in any order, windows are closed and opened, and the server falls,
    // sometimes with the silo as it was at the start: the 25 are given once, and all agree in the end.
    [Fact]
    public void WhateverComesLateTheRestIsGivenOnce()
    {
        for (var seed = 1; seed <= 60; seed++)
        {
            var random = new Random(seed);
            var world = Opened(740, 235);
            State[] places = [At, Beside, Behind];
            for (var player = 1; player <= 3; player++)
            {
                world.Join(player, places[player - 1]);
            }

            var start = world.CellOf(2).SiloSave()!;
            world.Way = () => random.Next(0, 9);
            var falls = random.Next(5, 90);
            for (var turn = 0; turn < 120; turn++)
            {
                world.Unanswered = random.Next(0, 4) == 0;
                foreach (var player in Enumerable.Range(1, 3).Where(p => world.Has(p) && random.Next(0, 6) == 0))
                {
                    if (random.Next(0, 12) == 0)
                    {
                        world.Open(player, world.Close(player));
                    }

                    world.Fetch(player);
                }

                if (turn == falls)
                {
                    world.Fall(2, seed % 2 == 0 ? start : null);
                }

                world.Run(1);
                NothingIsCountedThatTheLedgerHasNot(world, $"seed {seed}, turn {turn}");
            }

            world.Unanswered = false;
            world.Run(150);

            Assert.True(world.Booked("fetch-").Sum(b => b.Amount) == Silo.Ore - 975 - world.Ore(InTheSilo), $"seed {seed}");
            Assert.True(world.Booked("fetch-").Any(), $"nothing fetched, seed {seed}");
            for (var player = 1; player <= 3; player++)
            {
                BothHave(world, player, (int)Has(world, player), (int)world.Ore(InTheSilo));
                Assert.False(world.Cell(player).HasPendingThings(player), $"player {player} still waits, seed {seed}");
            }
        }
    }

    // A cell may be behind the ledger, but never before it: nobody has ore here that is not booked, and an open silo is not
    // emptier than the ledger says.
    private static void NothingIsCountedThatTheLedgerHasNot(DistressWorld world, string when)
    {
        Assert.All(Enumerable.Range(1, 3).Where(world.Has), p => Assert.True(world.Cell(p).OreOf(p) <= Has(world, p), $"player {p} has {world.Cell(p).OreOf(p)} and in the ledger {Has(world, p)}, {when}"));
        Assert.True(world.CellOf(2).SiloOre >= world.Ore(InTheSilo), $"the silo has {world.CellOf(2).SiloOre} and in the ledger {world.Ore(InTheSilo)}, {when}");
    }
}
