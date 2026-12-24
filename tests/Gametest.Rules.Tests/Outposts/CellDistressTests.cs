using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Work;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// One who is down at the silo wakes in the outpost, on another cell server, and what it carried lies where it fell: whatever
// is late, lost, said twice or falls on the way there.
public class CellDistressTests
{
    private const int HelpTurns = DistressSignal.HelpSeconds * 10;
    private const int AloneTurns = DistressSignal.AloneSeconds * 10;

    private static readonly State AtSilo = DistressWorld.AtSilo;
    private static readonly State BesideIt = AtSilo with { ZCm = AtSilo.ZCm + 500 };
    private static readonly State WithinReach = AtSilo with { ZCm = AtSilo.ZCm + 150 };
    private static readonly int First = Backpacks.IdOf(1, 1);
    private static readonly string Inside = LedgerAccount.Thing(First);

    private static string Row(int player, int row) => LedgerAssets.Crate(Locker.StockOf(player)[row - 1].Id);

    // Player 1 lies at the silo with 500 ore, its torch and a cell pack.
    private static DistressWorld OneDown(int[]? rows = null, int ore = 500)
    {
        var world = new DistressWorld();
        world.Join(1, AtSilo, ore, rows ?? [2, 3], BodyState.Downed);
        return world;
    }

    private static void AssertWokeWithNothing(DistressWorld world, int ore = 500, int player = 1)
    {
        var at = DistressSignal.WakesAt(player);
        Assert.Equal(new State(at.XCm, at.ZCm, DistressSignal.HeadingCentiDegrees), world.Place(player));
        Assert.Equal(1, world.ServerOf(player));
        Assert.Equal(100, world.Cell(player).LastSeenOf(player)!.Suit);
        Assert.True(world.IsAwake(player));
        Assert.Equal(world.Place(player), world.ClientPlace(player));
        Assert.Equal(0, world.Ore(LedgerAccount.Player(player)));
        Assert.Empty(world.Owned(LedgerAccount.Player(player)));
        Assert.Equal((0, 0), (world.Cell(player).BackpackOf(player)!.Carried.Length, world.Cell(player).BackpackOf(player)!.Ore));
        Assert.Equal(ore, world.Ore(LedgerAccount.Thing(Backpacks.IdOf(player, 1))));
        world.Holds();
    }

    [Fact]
    public void OneWhoCallsWakesInTheOutpostTwentySecondsLater()
    {
        var world = OneDown();
        Assert.Equal(2, world.ServerOf(1));
        Assert.True(world.Cell(1).CallForHelp(1));

        world.Run(HelpTurns - 2);
        Assert.False(world.IsAwake(1));
        world.Run(6);

        AssertWokeWithNothing(world);
        Assert.Equal([Row(1, 2), Row(1, 3)], world.Owned(Inside));
        var lies = world.Book.Things().Single(t => t.Asset == LedgerAssets.Crate(First));
        Assert.Equal((LedgerAccount.Ground, AtSilo.XCm, AtSilo.ZCm), (lies.Owner, lies.XCm, lies.ZCm));
        world.Run(100);
        AssertWokeWithNothing(world);
        Assert.Single(world.Falls);
    }

    [Fact]
    public void OneWhoDoesNotCallWakesAfterThreeMinutes()
    {
        var world = OneDown();

        world.Run(AloneTurns - 60);
        Assert.False(world.IsAwake(1));
        world.Run(60);

        AssertWokeWithNothing(world);
    }

    [Fact]
    public void OnlyTheFirstCallCountsAndNobodyWhoStandsCalls()
    {
        var world = OneDown();
        world.Join(2, BesideIt);
        Assert.False(world.Cell(2).CallForHelp(2));
        Assert.False(world.Cell(1).CallForHelp(3));
        Assert.True(world.Cell(1).CallForHelp(1));
        world.Run(HelpTurns / 2);
        Assert.False(world.Cell(1).CallForHelp(1));

        world.Run((HelpTurns / 2) + 6);

        AssertWokeWithNothing(world);
        Assert.Equal(BesideIt, world.Place(2));
    }

    [Fact]
    public void ACallLateInTheThreeMinutesDoesNotMakeThemLonger()
    {
        var world = OneDown();
        world.Run(AloneTurns - 100);
        Assert.True(world.Cell(1).CallForHelp(1));

        world.Run(100);

        AssertWokeWithNothing(world);
    }

    [Fact]
    public void OneShotDownCallsAndWakesWhole()
    {
        var world = new DistressWorld();
        world.Join(1, AtSilo, 500, [2]);
        world.Join(2, BesideIt);
        world.ShootDown(1, 2);
        Assert.True(world.Cell(1).CallForHelp(1));

        world.Run(HelpTurns + 6);

        AssertWokeWithNothing(world);
        Assert.Equal(1, world.ServerOf(1));
        Assert.Equal(2, world.ServerOf(2));
    }

    // Nobody wakes before the ledger has booked the backpack; it is asked again and again, and books it once.
    [Fact]
    public void WhileTheLedgerIsSilentOneLiesThere()
    {
        var world = OneDown();
        world.Cell(1).CallForHelp(1);
        world.Run(HelpTurns - 20);
        world.Silent = true;

        world.Run(600);
        Assert.False(world.IsAwake(1));
        Assert.Equal(AtSilo, world.Place(1));
        world.Silent = false;
        world.Run(15);

        AssertWokeWithNothing(world);
        Assert.Single(world.Falls);
        Assert.Single(world.Asked.Where(a => a.Request.Key.StartsWith("fall-", StringComparison.Ordinal)).Select(a => a.Request.Key).Distinct());
    }

    [Fact]
    public void ABookedFallWhoseAnswerIsLostWakesOneWhenItIsAskedAgain()
    {
        var world = OneDown();
        world.Cell(1).CallForHelp(1);
        world.Run(HelpTurns - 5);
        world.Unanswered = true;
        world.Run(40);
        Assert.Single(world.Falls);
        Assert.False(world.IsAwake(1));

        world.Unanswered = false;
        world.Run(15);

        AssertWokeWithNothing(world);
        Assert.Single(world.Falls);
        Assert.Contains(world.Asked, a => a.Outcome == BookOutcome.Duplicate && a.Request.Key == world.Falls.Single().Key);
    }

    // The ore changed under the cell server's feet: the ledger says no, and the fall is reckoned anew on what it says then.
    [Fact]
    public void ARefusedFallIsReckonedAnew()
    {
        var world = OneDown();
        world.RunUntil(() => world.Turn % Cell.ThingsAskEveryTurns == 10);
        world.Cell(1).CallForHelp(1);
        world.Run(HelpTurns - 5);
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(Gametest.Rules.Ledger.ThingBookings.TakeOre(1, 100))));

        world.Run(60);

        AssertWokeWithNothing(world, 600);
        Assert.Single(world.Falls);
        Assert.Contains(world.Asked, a => a.Outcome != BookOutcome.Booked && a.Request.Key.StartsWith("fall-", StringComparison.Ordinal));
    }

    // Refused, it waits for the ledger to say what the player has, and does not ask the same thing every turn meanwhile.
    [Fact]
    public void ARefusedFallIsNotAskedAgainBeforeTheLedgerHasSpoken()
    {
        var world = OneDown();
        world.RunUntil(() => world.Turn % Cell.ThingsAskEveryTurns == 10);
        world.Cell(1).CallForHelp(1);
        world.Run(HelpTurns - 5);
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(Gametest.Rules.Ledger.ThingBookings.TakeOre(1, 100))));

        world.Run(60);

        Assert.Single(world.Asked, a => a.Outcome != BookOutcome.Booked && a.Request.Key.StartsWith("fall-", StringComparison.Ordinal));
    }

    // The ledger says that something booked before made that backpack: this fall, sent once, was not booked.
    [Fact]
    public void ADuplicateOfWhatWasSentOnceWakesNobody()
    {
        var ledger = new OutpostWorld();
        Assert.Equal(BookOutcome.Booked, ledger.Book.Book(OutpostWorld.ToTransfer(Gametest.Rules.Ledger.OutpostBookings.StartOre(1, 500))));
        var cell = new Cell(Ground.SmallWorld) { Outpost = true, Silo = true, TakesOre = true, Distress = true };
        cell.Tick(1_000);
        cell.Join(1, AtSilo, "abc", condition: new Condition(0, BodyState.Downed), calledAt: 700);
        cell.Tick(1_001);
        cell.TakeThings(ledger.Answer(), 1_001);
        var fall = Assert.Single(cell.Falls(OutpostWorld.By(2), 1_002));

        Assert.True(cell.SettleDistress(fall.Key, BookOutcome.Duplicate, 1_003));

        Assert.Equal((AtSilo, (byte)BodyState.Downed), (cell.LastSeenOf(1)!.Place, cell.LastSeenOf(1)!.Body));
    }

    // The border between two cell servers may be moved while one lies there: the clock goes on.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AHandOverOfOneWhoIsDownKeepsItsClockAndItsCall(bool called)
    {
        var world = OneDown();
        if (called)
        {
            world.Cell(1).CallForHelp(1);
        }

        world.Run(100);
        var over = world.CellOf(2).Release(1)!;
        Assert.Equal(over, Codec.TryDecodeInternal<HandOver>(Codec.EncodeInternal(over)));
        world.CellOf(1).Adopt(over);

        world.Run((called ? HelpTurns : AloneTurns) - 100 - 30);
        Assert.False(world.IsAwake(1));
        world.Run(60);

        AssertWokeWithNothing(world);
    }

    // The call went to a server that fell before it saved it: the next one takes a new call, and counts from that.
    [Fact]
    public void ACallLostWithItsServerCountsWhenItIsMadeAgain()
    {
        var world = OneDown();
        world.RunUntil(() => Cell.SavesAt(world.Turn));
        world.Cell(1).CallForHelp(1);
        world.Fall(2);
        world.Run(100);
        Assert.Equal((byte)DistressState.Down, world.ToldTo<DistressNow>(1).Last().State);

        Assert.True(world.Cell(1).CallForHelp(1));
        world.Run(HelpTurns - 5);
        Assert.False(world.IsAwake(1));
        world.Run(10);

        AssertWokeWithNothing(world);
    }

    // It has not run to the outpost, though it lay so near that the way there could have been a run: nobody hears one.
    [Fact]
    public void OneWhoWakesStandsStill()
    {
        var world = new DistressWorld();
        var at = DistressSignal.WakesAt(1);
        world.Join(1, new State(at.XCm + 60, at.ZCm, 0), body: BodyState.Downed);
        world.Cell(1).CallForHelp(1);
        world.RunUntil(() => world.IsAwake(1));
        var woke = world.Turn;
        world.Run(40);

        var paces = world.Told.Where(t => t.Player == 1 && t.Turn >= woke).Select(t => t.Message).OfType<WorldState>().Select(s => s.You!.Signature?.Pace ?? 0).ToList();
        Assert.NotEmpty(paces);
        Assert.All(paces, pace => Assert.Equal((byte)Pace.Still, pace));
    }

    // One in the outpost is never told that it lies there, or that help is on its way: the word comes with the waking, before
    // the place, so that nothing that is told of a downed player is told of the outpost. The way comes with it.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OneIsToldThatItIsUpAsSoonAsItIs(bool silentAfter)
    {
        for (var late = 0; late < Cell.ThingsAskEveryTurns; late++)
        {
            var world = OneDown();
            world.Run(late);
            world.Cell(1).CallForHelp(1);
            world.RunUntil(() => world.IsAwake(1));
            world.Silent = silentAfter;

            var up = new DistressNow((byte)DistressState.Up, 0, 0, First, AtSilo.XCm, AtSilo.ZCm);
            Assert.Equal(up, world.ToldTo<DistressNow>(1).Last());
            var order = world.Told.Where(t => t.Player == 1).Select(t => t.Message).ToList();
            Assert.True(order.FindIndex(m => m is DistressNow { State: (byte)DistressState.Up }) < order.FindLastIndex(m => m is PutBack));
            world.Run(60);
            Assert.All(world.ToldTo<DistressNow>(1).SkipWhile(d => d.State != (byte)DistressState.Up), d => Assert.Equal(up, d));
        }
    }

    [Theory]
    [InlineData(-60)]
    [InlineData(-3)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(20)]
    public void WhenAServerFallsOneWakesAllTheSameAndLeavesOneBackpack(int turnsFromDue)
    {
        for (var server = 1; server <= 2; server++)
        {
            var world = OneDown();
            world.Cell(1).CallForHelp(1);
            world.Run(HelpTurns + turnsFromDue);
            world.Fall(server);

            world.Run(150);

            AssertWokeWithNothing(world);
            Assert.Single(world.Falls);
        }
    }

    // How long it has lain there is in the save: the new server does not begin again.
    [Fact]
    public void AServersFallDoesNotMakeTheWaitLonger()
    {
        var world = OneDown();
        world.Run(AloneTurns - 400);
        world.Fall(2);
        world.Run(200);
        Assert.False(world.IsAwake(1));

        world.Run(200);

        AssertWokeWithNothing(world);
    }

    // Booked, but nobody heard it: the server falls, and its last save has the ore and the things still on the player.
    [Fact]
    public void AFallBookedJustBeforeTheServerFellIsNotLeftTwice()
    {
        var world = OneDown();
        world.Cell(1).CallForHelp(1);
        world.RunUntil(() => world.Falls.Any());
        world.Fall(2);

        world.Run(100);

        AssertWokeWithNothing(world);
        Assert.Single(world.Falls);
    }

    // The answer that says it still has it all may come to the outpost's server after the player has.
    [Theory]
    [InlineData(0u)]
    [InlineData(3u)]
    public void AnAnswerFromBeforeTheFallGivesNothingBackInTheOutpost(uint thingsLate)
    {
        for (var late = 0; late < 40; late++)
        {
            var world = OneDown();
            world.ThingsLate = thingsLate;
            world.Run(late);
            world.Cell(1).CallForHelp(1);
            world.RunUntil(() => world.IsAwake(1));
            for (var i = 0; i < 30; i++)
            {
                AssertWokeWithNothing(world);
                world.Run(1);
            }
        }
    }

    [Fact]
    public void WithNothingOnOneThereIsNoBackpack()
    {
        var world = OneDown([], 0);
        world.Cell(1).CallForHelp(1);

        world.Run(HelpTurns + 6);

        AssertWokeWithNothing(world, 0);
        Assert.Empty(world.Falls);
        Assert.Equal(LedgerAccount.Player(1), world.Holder(First));
        Assert.Equal(0, world.ToldTo<DistressNow>(1).Last().Backpack);
    }

    // What is in the hands lies in the backpack; what is worn comes along.
    [Fact]
    public void OneWhoCarriesAThingInTheHandsLeavesItToo()
    {
        var world = new DistressWorld();
        world.Join(1, AtSilo, 0, [2]);
        world.Join(2, BesideIt);
        Assert.Equal(ThingRefusal.None, world.Cell(1).TryPlace(1, Locker.StockOf(1)[1].Id, (byte)Gametest.Logic.Things.GearPlace.Tool, world.Turn));
        world.Run(40);
        world.ShootDown(1, 2);
        world.Cell(1).CallForHelp(1);

        world.Run(HelpTurns + 6);

        AssertWokeWithNothing(world, 0);
        Assert.Equal([Row(1, 2)], world.Owned(Inside));
    }

    [Fact]
    public void TheSuitOneWearsComesAlong()
    {
        var world = new DistressWorld();
        world.Join(1, AtSilo, 0, [2, 4]);
        world.Join(2, BesideIt);
        var suit = Locker.StockOf(1)[3].Id;
        Assert.Equal(ThingRefusal.None, world.Cell(1).TryPlace(1, suit, (byte)Gametest.Logic.Things.GearPlace.ChestPlate, world.Turn));
        world.RunUntil(() => world.ToldTo<BackpackNow>(1).Last().Places?.Contains((byte)Gametest.Logic.Things.GearPlace.ChestPlate) == true);
        world.ShootDown(1, 2);
        world.Cell(1).CallForHelp(1);

        world.Run(HelpTurns + 40);

        Assert.Equal([Row(1, 2)], world.Owned(Inside));
        Assert.Equal([Row(1, 4)], world.Owned(LedgerAccount.Player(1)));
        Assert.Equal([suit], world.Cell(1).BackpackOf(1)!.Carried.Select(t => t.Id));
    }

    // Each fall leaves one, and the way is shown to the one left last, then to the one before.
    [Fact]
    public void FallingAgainLeavesASecondAndTheWayGoesToTheLast()
    {
        var world = OneDown([2]);
        world.Cell(1).CallForHelp(1);
        world.Run(HelpTurns + 40);
        Assert.Equal(First, world.ToldTo<DistressNow>(1).Last().Backpack);

        // Out of its locker again with a tool, out of town, and down there.
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(Gametest.Rules.Ledger.OutpostBookings.TakeFromLocker(Locker.StockOf(1)[2].Id, 1, 2))));
        var last = world.Close(1);
        var second = AtSilo with { ZCm = AtSilo.ZCm - 3_000 };
        world.Open(1, last with { Place = second, Body = (byte)BodyState.Downed, Suit = 0 });
        world.Run(25);
        world.Cell(1).CallForHelp(1);
        world.Run(HelpTurns + 40);

        var two = Backpacks.IdOf(1, 2);
        Assert.Equal([Row(1, 3)], world.Owned(LedgerAccount.Thing(two)));
        Assert.Equal([Row(1, 2)], world.Owned(Inside));
        Assert.Equal(new DistressNow((byte)DistressState.Up, 0, 0, two, second.XCm, second.ZCm), world.ToldTo<DistressNow>(1).Last());
        world.Holds();

        world.Join(2, second);
        Assert.Null(world.Empty(2, two));
        world.Run(40);
        Assert.Equal(new DistressNow((byte)DistressState.Up, 0, 0, First, AtSilo.XCm, AtSilo.ZCm), world.ToldTo<DistressNow>(1).Last());
        world.Holds();
    }

    // An emptied backpack is used again: the one left last then has a lower number than another that lies there.
    [Fact]
    public void TheWayGoesToTheLastLeftAndNotToTheHighestNumber()
    {
        var world = OneDown([2], 100);
        var two = Backpacks.IdOf(1, 2);
        State[] places = [AtSilo, AtSilo with { ZCm = AtSilo.ZCm - 3_000 }, AtSilo with { ZCm = AtSilo.ZCm - 6_000 }];
        for (var fall = 0; fall < places.Length; fall++)
        {
            if (fall > 0)
            {
                Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(Gametest.Rules.Ledger.OutpostBookings.TakeFromLocker(Locker.StockOf(1)[fall + 1].Id, 1, (uint)fall + 1))));
                var last = world.Close(1);
                world.Open(1, last with { Place = places[fall], Body = (byte)BodyState.Downed, Suit = 0 });
                world.Run(25);
            }

            world.Cell(1).CallForHelp(1);
            world.Run(HelpTurns + 40);
            if (fall == 1)
            {
                world.Join(2, places[0]);
                Assert.Null(world.Empty(2, First));
                world.Run(40);
                Assert.Equal(LedgerAccount.Player(1), world.Holder(First));
            }
        }

        Assert.Equal((LedgerAccount.Ground, LedgerAccount.Ground), (world.Holder(First), world.Holder(two)));
        Assert.Equal(new DistressNow((byte)DistressState.Up, 0, 0, First, places[2].XCm, places[2].ZCm), world.ToldTo<DistressNow>(1).Last());
        world.Holds();
    }

    // Closing the window counts as the call.
    [Theory]
    [InlineData(false, HelpTurns - 10, false)]
    [InlineData(false, HelpTurns + 5, true)]
    [InlineData(true, HelpTurns - 110, false)]
    [InlineData(true, HelpTurns - 95, true)]
    public void ClosingTheWindowSavesNothing(bool calledBefore, int turnsAway, bool wakesAtOnce)
    {
        var world = OneDown();
        if (calledBefore)
        {
            world.Cell(1).CallForHelp(1);
            world.Run(100);
        }

        var last = world.Close(1);
        world.Run(turnsAway);
        Assert.Empty(world.Falls);
        world.Open(1, last);

        world.Run(3);
        Assert.False(world.IsAwake(1));
        world.RunUntil(() => world.IsAwake(1), 60);

        Assert.True(!wakesAtOnce || world.Falls.Any());
        world.Run(5);
        AssertWokeWithNothing(world);
        Assert.Single(world.Falls);
    }

    // The closing was the call, so the one who comes back is told what is left of its twenty seconds, not of the three minutes.
    [Theory]
    [InlineData(HelpTurns - 60, 60)]
    [InlineData(HelpTurns + 5, 0)]
    public void OneWhoComesBackIsToldWhatIsLeft(int turnsAway, int turnsLeft)
    {
        var world = OneDown();
        var last = world.Close(1);
        world.Run(turnsAway);
        var before = world.ToldTo<DistressNow>(1).Count();
        world.Open(1, last);
        world.Run(1);

        var told = world.ToldTo<DistressNow>(1).Skip(before).First();
        Assert.Equal(((byte)DistressState.Called, HelpTurns), (told.State, told.TurnsWhole));
        Assert.InRange(told.TurnsLeft, Math.Max(0, turnsLeft - 2), turnsLeft);
    }

    [Fact]
    public void OneWhoIsDownDoesNothingButWait()
    {
        var world = OneDown();
        world.Join(2, WithinReach, rows: [2]);
        world.Join(3, WithinReach);
        var cell = world.Cell(1);
        var mine = Locker.StockOf(1)[1].Id;
        var others = Locker.StockOf(2)[1].Id;

        Assert.Equal(ThingAction.Ignored, cell.TryPutDown(1, mine, world.Turn));
        Assert.Equal(ThingAction.Ignored, cell.TryGive(1, mine, 2, world.Turn));
        Assert.Equal(ThingAction.Refused(ThingRefusal.NoOneToGive), cell.TryGive(2, others, 1, world.Turn));
        Assert.NotNull(cell.TryGive(2, others, 3, world.Turn).Booking);
        Assert.Null(cell.TryPlace(1, mine, (byte)Gametest.Logic.Things.GearPlace.Tool, world.Turn));
        Assert.Equal(default, cell.TryEmpty(1, First, OutpostWorld.By(2), world.Turn));
        world.Run(20);
        Assert.Equal([Row(1, 2), Row(1, 3)], world.Owned(LedgerAccount.Player(1)));
    }

    // To the one who fell: that it is down, that it has called, and once it is up in the outpost the way to the backpack.
    [Fact]
    public void OneIsToldHowItIsAndNobodyElseIs()
    {
        var world = OneDown();
        world.Join(2, BesideIt);
        world.Cell(1).CallForHelp(1);
        world.Run(HelpTurns + 40);

        Assert.Equal(
            [DistressState.Down, DistressState.Called, DistressState.Up],
            world.ToldTo<DistressNow>(1).Select(d => (DistressState)d.State).Distinct());
        Assert.Equal((HelpTurns, HelpTurns), world.ToldTo<DistressNow>(1).Where(d => d.State == (byte)DistressState.Called).Select(d => (d.TurnsLeft, d.TurnsWhole)).Single());
        Assert.Equal((First, AtSilo.XCm, AtSilo.ZCm), world.ToldTo<DistressNow>(1).Select(d => (d.Backpack, d.XCm, d.ZCm)).Last());
        Assert.All(world.ToldTo<DistressNow>(2), d => Assert.Equal(new DistressNow((byte)DistressState.Up), d));
    }

    // The put-back comes before anything else that is told of the outpost, and once.
    [Fact]
    public void OneIsPutBackOnceWhereItWakes()
    {
        var world = OneDown();
        world.Cell(1).CallForHelp(1);
        var before = world.Told.Count;

        world.Run(HelpTurns + 100);

        var back = Assert.Single(world.Told.Skip(before), t => t.Player == 1 && t.Message is PutBack);
        Assert.Equal(DistressSignal.WakesAt(1), (((PutBack)back.Message).State.XCm, ((PutBack)back.Message).State.ZCm));
    }

    [Fact]
    public void TheBackpackIsSeenWhereItLiesByWhoeverStandsThere()
    {
        var world = OneDown();
        world.Join(2, BesideIt);
        world.Cell(1).CallForHelp(1);
        world.Run(HelpTurns + 40);

        var near = world.ToldTo<ThingsNear>(2).Last().Things.Single(t => t.Id == First);
        Assert.Equal((AtSilo.XCm, AtSilo.ZCm), (near.XCm, near.ZCm));
        Assert.Equal(ThingAction.Refused(ThingRefusal.OutOfReach).Refusal, world.Cell(2).TryPickUp(2, First, world.Turn).Refusal);
    }

    [Fact]
    public void AHundredFallsAndEmptyingsLeaveTheSameSum()
    {
        var world = new DistressWorld();
        world.Join(2, AtSilo);
        world.Join(1, AtSilo, 500, [2, 3], BodyState.Downed);
        var with = world.Book.Things().Count;

        for (var i = 0; i < 100; i++)
        {
            world.Cell(1).CallForHelp(1);
            world.Run(HelpTurns + 6);
            Assert.True(world.IsAwake(1));
            Assert.Null(world.Empty(2, First));
            world.Run(30);
            Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(new($"back-{i}", LedgerAccount.Player(2), LedgerAccount.Player(1), 500, "a test", LedgerAssets.Ore))));
            var last = world.Close(1);
            world.Open(1, last with { Place = AtSilo, Suit = 0, Body = (byte)BodyState.Downed });
            world.Run(25);
        }

        Assert.Equal(with, world.Book.Things().Count);
        Assert.Equal(100, world.Falls.Count());
        Assert.Equal(500, world.Ore(LedgerAccount.Player(1)));
        world.Holds();
    }
}
