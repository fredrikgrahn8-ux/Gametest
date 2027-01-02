using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// The server that fell had booked the vessel's 100 lost, and no save had it: the next server's copy of the silo is whole, and
// the vessel is released again there. What two then lift is what there is, whichever way it was done over. And once the lift
// is done and left some, the ledger alone says how much still lies there.
public class CellSiloOreTests
{
    private const int VesselStep = 3;

    private readonly OutpostWorld world = new();

    // Two at the silo from turn 101 until the lift is done, each step the way it says; the ledger is asked every 20th turn. Then the
    // first takes half of what lies there and the other the rest. The ledger's answers to that, in order.
    private List<BookOutcome> LiftedBy(WorkWay way, bool lostBefore = true, bool asks = true)
    {
        if (lostBefore)
        {
            Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(ThingBookings.LoseOre(VesselStep, 100))));
        }

        var cell = new Cell { Outpost = true, Silo = true, SideBySide = true, TwoHands = true, TakesOre = true };
        cell.Tick(100);
        State[] places = [new(Silo.XCm, 0, 0), new(Silo.XCm, -500, 0)];
        cell.Join(1, places[0], "abc");
        cell.Join(2, places[1], "abc");
        for (var turn = 101u; turn < 10_000 && cell.SiloSave()!.Done.Length < Silo.Steps.Count; turn++)
        {
            for (var i = 0; i < 2; i++)
            {
                cell.Update(i + 1, PlayerState.Of(turn, places[i], false, true, (byte)way));
            }

            cell.Work(turn);
            foreach (var loss in cell.OreLosses(turn))
            {
                cell.SettleOre(loss.Key, world.Book.Book(OutpostWorld.ToTransfer(loss)));
            }

            cell.Tick(turn);
            cell.FinishMoves(turn);
            if (asks && turn % 20 == 0)
            {
                world.Tell(cell, turn);
            }
        }

        List<BookOutcome> takes = [];
        foreach (var (player, half) in new[] { (1, Silo.HalfOf(cell.SiloOre)), (2, 0) })
        {
            var booking = Asks(cell, player, half);
            takes.Add(world.Book.Book(OutpostWorld.ToTransfer(booking)));
            Assert.True(cell.SettleFetch(booking.Key, takes[^1], cell.Turn));
        }

        return takes;
    }

    [Theory]
    [InlineData(WorkWay.Quiet)]
    [InlineData(WorkWay.Fast)]
    public void BothGetHalfOfWhatIsThereWhicheverWayTheVesselIsReleasedAgain(WorkWay way)
    {
        Assert.Equal([BookOutcome.Booked, BookOutcome.Booked], LiftedBy(way));

        Assert.Equal((450L, 450L, 0L), (world.Ore("player:1"), world.Ore("player:2"), world.Ore(LedgerAccount.Thing(Silo.ThingId))));
        world.Holds(lost: 100);
    }

    [Theory]
    [InlineData(WorkWay.Quiet, 500)]
    [InlineData(WorkWay.Fast, 450)]
    public void WithNothingLostBeforeItIsAsItWas(WorkWay way, long each)
    {
        Assert.Equal([BookOutcome.Booked, BookOutcome.Booked], LiftedBy(way, lostBefore: false));
        Assert.Equal((each, each), (world.Ore("player:1"), world.Ore("player:2")));
        world.Holds(lost: way == WorkWay.Fast ? 100 : 0);
    }

    // An answer asked for before the loss was settled says what there was before it.
    [Fact]
    public void AnAnswerFromBeforeTheLossDoesNotGiveTheOreBack()
    {
        var before = world.Answer();
        var cell = new Cell { Outpost = true, Silo = true, TakesOre = true, SideBySide = true, TwoHands = true };
        cell.Tick(100);
        State place = new(Silo.XCm, 0, 0);
        cell.Join(1, place, "abc");
        uint lostAt = 0;
        for (var turn = 101u; turn < 2_000 && lostAt == 0; turn++)
        {
            cell.Update(1, PlayerState.Of(turn, place, false, true, (byte)WorkWay.Fast));
            cell.Work(turn);
            cell.Tick(turn);
            cell.FinishMoves(turn);
            foreach (var loss in cell.OreLosses(turn))
            {
                // On its way: the ledger's figure is not taken yet, whichever it is.
                cell.TakeThings(before, turn);
                Assert.Equal(900, cell.SiloOre);
                cell.SettleOre(loss.Key, BookOutcome.Duplicate);
                lostAt = turn;
            }
        }

        Assert.NotEqual(0u, lostAt);
        cell.TakeThings(before, lostAt - 5);
        Assert.Equal(900, cell.SiloOre);
    }

    private static readonly string InTheSilo = LedgerAccount.Thing(Silo.ThingId);

    // Two at the silo, the first with both tools in the backpack, until the turn the lift is done: all 1000 lie there, and nobody has any.
    private static Cell Opened()
    {
        var cell = TwoAtTheSilo(100);
        CellTakeOreTests.Give(cell, (1, GearThings.TestTool), (1, GearThings.CuttingTorch));
        for (var turn = 101u; turn < 10_000 && cell.SiloSave()!.Done.Length < Silo.Steps.Count; turn++)
        {
            for (var i = 0; i < 2; i++)
            {
                cell.Update(i + 1, PlayerState.Of(turn, Places[i], false, true, (byte)WorkWay.Safe));
            }

            cell.Work(turn);
            cell.Tick(turn);
            cell.FinishMoves(turn);
            Assert.Empty(cell.OreLosses(turn));
        }

        Assert.Equal((4, 0, 0, Silo.Ore), (cell.SiloSave()!.Done.Length, cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
        return cell;
    }

    // One asks for ore: the booking, which is not sent yet.
    private static BookRequest Asks(Cell cell, int player, int asked = 0)
    {
        var (booking, told) = cell.TryFetchOre(player, OutpostWorld.By(), cell.Turn, asked);
        Assert.Null(told);
        return booking!;
    }

    // As far as the lift was once: the first has taken all it has room for, 475, and the other 500, both booked, and 25 are left.
    private Cell OpenedAndTaken()
    {
        var cell = Opened();
        Books(cell, Asks(cell, 1), BookOutcome.Booked);
        Books(cell, Asks(cell, 2, 500), BookOutcome.Booked);
        BothHave(cell, 475, 500, 25);
        return cell;
    }

    private static readonly State[] Places = [new(Silo.XCm, 0, 0), new(Silo.XCm, -500, 0)];

    private static Cell TwoAtTheSilo(uint turn)
    {
        var cell = new Cell { Outpost = true, Silo = true, SideBySide = true, TwoHands = true, TakesOre = true };
        cell.Tick(turn);
        cell.Join(1, Places[0], "abc");
        cell.Join(2, Places[1], "abc");
        return cell;
    }

    private void Books(Cell cell, BookRequest take, BookOutcome expected)
    {
        Assert.Equal(expected, world.Book.Book(OutpostWorld.ToTransfer(take)));
        Assert.True(cell.SettleFetch(take.Key, expected, cell.Turn));
    }

    // The next turn's question to the ledger, answered at once.
    private void Hears(Cell cell)
    {
        cell.Tick(cell.Turn + 1);
        world.Tell(cell, cell.Turn);
    }

    // What the ledger and the cell both have: with each player, and in the silo.
    private void BothHave(Cell cell, int one, int two, int left)
    {
        Assert.Equal((one, two, left), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));
        Assert.Equal((one, two, left), (world.Ore(LedgerAccount.Player(1)), world.Ore(LedgerAccount.Player(2)), world.Ore(InTheSilo)));
        world.Holds();
    }

    // A server that fell after 25 were fetched, with a save from before it.
    [Fact]
    public void AnOpenSiloFollowsTheLedgerDownToNothing()
    {
        var fell = OpenedAndTaken();
        var saved = fell.SiloSave()!;
        Assert.Equal(BookOutcome.Booked, world.Book.Book(new Transfer("fetched", InTheSilo, LedgerAccount.Player(1), 25, "fetched", LedgerAssets.Ore)));

        var cell = TwoAtTheSilo(5_000);
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(saved));
        Assert.Equal((0, 0, 25), (cell.OreOf(1), cell.OreOf(2), cell.SiloOre));

        Hears(cell);

        BothHave(cell, 500, 500, 0);
    }

    [Fact]
    public void AShutSiloStillIgnoresALedgerWithNothingInIt()
    {
        var cell = TwoAtTheSilo(100);
        cell.TakeThings(new ThingsReply([], []), 101);

        Assert.Equal(Silo.Ore, cell.SiloOre);
    }

    [Fact]
    public void AnOpenSiloOfACellThatTakesNoOreKeepsItsOwnCount()
    {
        var cell = new Cell { Outpost = true, Silo = true, SideBySide = true, TwoHands = true };
        cell.Tick(100);
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(OpenedAndTaken().SiloSave()!));

        cell.TakeThings(new ThingsReply([], []), 101);

        Assert.Equal(25, cell.SiloOre);
    }

    [Fact]
    public void AnAnswerAskedBeforeTheTakeWasSettledChangesNothing()
    {
        var before = world.Answer();
        var cell = Opened();
        var lifted = cell.Turn;
        var one = Asks(cell, 1);
        cell.Tick(lifted + 2);
        Books(cell, one, BookOutcome.Booked);
        cell.TakeThings(before, lifted + 1);
        Assert.Equal((475, 525), (cell.OreOf(1), cell.SiloOre));

        // While one is on its way no answer is taken, however new.
        var two = Asks(cell, 2, 500);
        cell.TakeThings(before, lifted + 3);
        Assert.Equal(525, cell.SiloOre);
        cell.Tick(lifted + 4);
        Books(cell, two, BookOutcome.Booked);
        cell.TakeThings(before, lifted + 4);
        Assert.Equal((500, 25), (cell.OreOf(2), cell.SiloOre));

        Hears(cell);
        BothHave(cell, 475, 500, 25);
    }

    // The booking is made and its answer lost: nothing is set until it is sent again, and it is the same take.
    [Fact]
    public void ATakeWhoseAnswerIsLostIsTakenOnce()
    {
        var cell = Opened();
        Books(cell, Asks(cell, 1), BookOutcome.Booked);
        var take = Asks(cell, 2, 500);
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(take)));
        Hears(cell);
        Assert.Equal((475, 525), (cell.OreOf(1), cell.SiloOre));

        var again = world.Book.Book(OutpostWorld.ToTransfer(take));
        Assert.Equal(BookOutcome.Duplicate, again);
        Assert.True(cell.SettleFetch(take.Key, again, cell.Turn, resent: true));
        Assert.False(cell.SettleFetch(take.Key, again, cell.Turn, resent: true));
        BothHave(cell, 475, 500, 25);

        Hears(cell);
        BothHave(cell, 475, 500, 25);
    }

    // Less lies there than the cell thought: the one the ledger refused has nothing, and what lies there is what the ledger has.
    [Fact]
    public void WhatARefusedTakeWasToGiveStaysInTheSilo()
    {
        Assert.Equal(BookOutcome.Booked, world.Book.Book(new Transfer("gone", InTheSilo, LedgerAccount.Player(3), 100, "gone", LedgerAssets.Ore)));
        var cell = Opened();
        Books(cell, Asks(cell, 1), BookOutcome.Changed);
        Assert.Equal(0, cell.OreOf(1));
        Hears(cell);
        BothHave(cell, 0, 0, 900);

        Books(cell, Asks(cell, 1, 475), BookOutcome.Booked);
        Hears(cell);
        BothHave(cell, 475, 0, 425);
    }
}
