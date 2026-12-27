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

    // Two at the silo from turn 101 until the lift is done, each step the way it says; the ledger is asked every 20th turn.
    // The takes' answers, in order.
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
        List<BookOutcome> takes = [];
        for (var turn = 101u; turn < 10_000 && takes.Count == 0; turn++)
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

            foreach (var take in cell.OreTakes(turn))
            {
                takes.Add(world.Book.Book(OutpostWorld.ToTransfer(take)));
                cell.SettleTake(take.Key, takes[^1]);
            }

            cell.Tick(turn);
            cell.FinishMoves(turn);
            if (asks && turn % 20 == 0)
            {
                world.Tell(cell, turn);
            }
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
        Assert.True(world.Book.Sum(LedgerAssets.Ore).Holds);
    }

    [Theory]
    [InlineData(WorkWay.Quiet, 500)]
    [InlineData(WorkWay.Fast, 450)]
    public void WithNothingLostBeforeItIsAsItWas(WorkWay way, long each)
    {
        Assert.Equal([BookOutcome.Booked, BookOutcome.Booked], LiftedBy(way, lostBefore: false));
        Assert.Equal((each, each), (world.Ore("player:1"), world.Ore("player:2")));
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

    // Two at the silo, the first with both tools in the backpack, until the turn the lift is done: 475 and 500 are to be
    // booked, 25 are left. The takes of that turn, which are not sent yet.
    private static (Cell Cell, IReadOnlyList<BookRequest> Takes) Opened()
    {
        var cell = TwoAtTheSilo(100);
        CellTakeOreTests.Give(cell, (1, GearThings.TestTool), (1, GearThings.CuttingTorch));
        IReadOnlyList<BookRequest> takes = [];
        for (var turn = 101u; turn < 10_000 && takes.Count == 0; turn++)
        {
            for (var i = 0; i < 2; i++)
            {
                cell.Update(i + 1, PlayerState.Of(turn, Places[i], false, true, (byte)WorkWay.Safe));
            }

            cell.Work(turn);
            cell.Tick(turn);
            cell.FinishMoves(turn);
            Assert.Empty(cell.OreLosses(turn));
            takes = cell.OreTakes(turn);
        }

        Assert.Equal([ThingBookings.TakeOre(1, 475), ThingBookings.TakeOre(2, 500)], takes);
        Assert.Equal(25, cell.SiloOre);
        return (cell, takes);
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
        cell.SettleTake(take.Key, expected);
    }

    // The next turn's question to the ledger, answered at once.
    private void Asks(Cell cell)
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
        var (fell, takes) = Opened();
        Books(fell, takes[0], BookOutcome.Booked);
        Books(fell, takes[1], BookOutcome.Booked);
        var saved = fell.SiloSave()!;
        Assert.Equal(BookOutcome.Booked, world.Book.Book(new Transfer("fetched", InTheSilo, LedgerAccount.Player(1), 25, "fetched", LedgerAssets.Ore)));

        var cell = TwoAtTheSilo(5_000);
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(saved));
        Asks(cell);
        Assert.Equal(25, cell.SiloOre);
        foreach (var take in cell.OreTakes(cell.Turn))
        {
            Books(cell, take, BookOutcome.Duplicate);
        }

        Asks(cell);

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
        var (opened, _) = Opened();
        Assert.Equal(SiloTake.Taken, cell.TryTakeSiloSave(opened.SiloSave()! with { Holders = [], HeldOre = [], OneAnchor = [] }));

        cell.TakeThings(new ThingsReply([], []), 101);

        Assert.Equal(25, cell.SiloOre);
    }

    [Fact]
    public void AnAnswerAskedBeforeTheTakeWasSettledChangesNothing()
    {
        var before = world.Answer();
        var (cell, takes) = Opened();
        var lifted = cell.Turn;
        cell.TakeThings(before, lifted + 1);
        Assert.Equal(25, cell.SiloOre);

        cell.Tick(lifted + 2);
        Books(cell, takes[0], BookOutcome.Booked);
        cell.TakeThings(before, lifted + 3);
        Assert.Equal(25, cell.SiloOre);

        Books(cell, takes[1], BookOutcome.Booked);
        cell.TakeThings(before, lifted + 2);
        Assert.Equal(25, cell.SiloOre);

        Asks(cell);
        BothHave(cell, 475, 500, 25);
    }

    // The booking is made and its answer lost: nothing is set until it is sent again, and it is the same take.
    [Fact]
    public void ATakeWhoseAnswerIsLostIsTakenOnce()
    {
        var (cell, takes) = Opened();
        Books(cell, takes[0], BookOutcome.Booked);
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(takes[1])));
        Asks(cell);
        BothHave(cell, 475, 500, 25);

        Books(cell, takes[1], BookOutcome.Duplicate);
        Assert.Null(cell.SettleTake(takes[1].Key, BookOutcome.Duplicate));
        Asks(cell);

        BothHave(cell, 475, 500, 25);
        Assert.Empty(cell.OreTakes(cell.Turn));
    }

    // Less lies there than the cell thought: the one the ledger refused has nothing, and the rest is what the ledger has.
    [Fact]
    public void WhatARefusedTakeWasToGiveStaysInTheSilo()
    {
        Assert.Equal(BookOutcome.Booked, world.Book.Book(new Transfer("gone", InTheSilo, LedgerAccount.Player(3), 100, "gone", LedgerAssets.Ore)));
        var (cell, takes) = Opened();
        Books(cell, takes[0], BookOutcome.Booked);
        Books(cell, takes[1], BookOutcome.Lacking);
        Asks(cell);

        BothHave(cell, 475, 0, 425);
    }
}
