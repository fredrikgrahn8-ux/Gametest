using Gametest.Logic.Ledger;
using Gametest.Logic.Work;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// The server that fell had booked the vessel's 100 lost, and no save had it: the next server's copy of the silo is whole, and
// the vessel is released again there. What two then lift is what there is, whichever way it was done over.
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
}
