using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// Anybody at the board may deliver to an order that is taken; the pay goes to the one who took it. What may go wrong by haste,
// by an old copy, by a taker who is elsewhere or gone, and by a booking that comes twice.
public class CellOrderHelpTests
{
    private static readonly State AtBoard = OutpostWorld.At(OutpostPlace.Board);

    private readonly OutpostWorld world = new();

    private static Told Told(ToldWhat what, int ore = 0, int wh = 0, int missing = 0, int player = 0) => new((byte)what, ore, wh, missing, player);

    private Told Settle(Cell cell, (BookRequest? Booking, Told? Told) press, uint turn) =>
        press.Booking is { } booking
            ? cell.SettleDeal(booking.Key, world.Book.Book(OutpostWorld.ToTransfer(booking)), turn)!.Value.Message
            : press.Told!;

    private Told Take(Cell cell, int player, uint turn) => Settle(cell, cell.TryTakeOrder(player, OutpostWorld.By(), turn), turn);

    private Told Deliver(Cell cell, int player, uint turn, int taker) => Settle(cell, cell.TryDeliver(player, OutpostWorld.By(), turn, taker), turn);

    // Player 1 has the order, and 1 and 2 stand at the board with ore.
    private Cell Taken(int ore = 450, int other = 450)
    {
        var cell = world.Cell();
        world.Join(cell, 1, ore, AtBoard);
        world.Join(cell, 2, other, AtBoard);
        Assert.Equal(Told(ToldWhat.OrderIsYours), Take(cell, 1, 101));
        return cell;
    }

    private (long Ore, long Wh) Has(int player) => (world.Ore($"player:{player}"), world.Book.BalanceOf($"player:{player}"));

    [Fact]
    public void AnotherDeliversAndTheTakerIsPaid()
    {
        var cell = Taken();

        Assert.Equal(Told(ToldWhat.DeliveredFor, 100, 8_000, 500, 1), Deliver(cell, 2, 120, 1));

        Assert.Equal([(1, Told(ToldWhat.DeliveredForYou, 100, 8_000, 500, 2))], cell.TakersToTell());
        Assert.Empty(cell.TakersToTell());
        Assert.Equal(((450L, 8_000L), (350L, 0L)), (Has(1), Has(2)));
        Assert.Equal((450, 8_000L, 350, 0L), (cell.OreOf(1), cell.BackpackOf(1)!.CellsWh, cell.OreOf(2), cell.BackpackOf(2)!.CellsWh));
        Assert.Equal(new OrderNow(1, 100, 100), cell.OutpostToTell()[0].Message.Order);
        world.Holds();
    }

    [Fact]
    public void TheTwoFillItTogetherAndTheTakersPaperIsDoneWith()
    {
        var cell = Taken();
        for (var turn = 121u; turn < 126; turn++)
        {
            Assert.Equal((byte)ToldWhat.Delivered, Deliver(cell, 1, turn, 1).What);
        }

        Assert.Equal(Told(ToldWhat.DeliveredFor, 100, 8_000, 50, 1), Deliver(cell, 2, 126, 1));
        Assert.Equal(Told(ToldWhat.DeliveredFor, 50, 4_000, 0, 1), Deliver(cell, 2, 127, 1));

        Assert.Equal(Told(ToldWhat.OrderIsFilled), Deliver(cell, 2, 128, 1));
        Assert.Equal(((0L, 48_000L), (300L, 0L)), (Has(1), Has(2)));
        Assert.Equal((0L, 1L), (world.Book.BalanceOf("player:1", "order-1"), world.Book.BalanceOf("sink:filled", "order-1")));
        world.Holds();
    }

    [Theory]
    [InlineData(0, ToldWhat.OrderIsTaken, 0)]
    [InlineData(2, ToldWhat.OrderIsNow, 1)]
    [InlineData(3, ToldWhat.OrderIsNow, 1)]
    [InlineData(-1, ToldWhat.OrderIsNow, 1)]
    public void NoOneGivesItsOreToAnOrderItHasNotReadOf(int read, ToldWhat what, int player)
    {
        var cell = Taken();

        Assert.Equal(Told(what, player: player), Deliver(cell, 2, 120, read));
        Assert.Equal((450L, 0L), Has(2));
    }

    [Fact]
    public void TheSameKeyInHasteDoesNotGiveOreToTheOneWhoWasFirst()
    {
        var cell = Taken();

        Assert.Equal(Told(ToldWhat.OrderIsTaken), Take(cell, 2, 102));
        Assert.Equal(Told(ToldWhat.OrderIsNow, player: 1), Deliver(cell, 2, 100 + Cell.ReadTurns, 1));
        Assert.Equal((byte)ToldWhat.Delivered, Deliver(cell, 1, 100 + Cell.ReadTurns, 1).What);
        Assert.Equal((byte)ToldWhat.DeliveredFor, Deliver(cell, 2, 101 + Cell.ReadTurns, 1).What);
    }

    [Fact]
    public void ACellThatLearnsOfTheTakerFromTheLedgerWaitsLikewise()
    {
        var other = world.Cell();
        world.Join(other, 2, 100, AtBoard);
        Taken(0, 0);
        other.Tick(130);
        world.Tell(other, 130);

        Assert.Equal(Told(ToldWhat.OrderIsNow, player: 1), Deliver(other, 2, 139, 1));
        world.Tell(other, 139);
        Assert.Equal((byte)ToldWhat.DeliveredFor, Deliver(other, 2, 140, 1).What);
    }

    [Fact]
    public void NoOneDeliversToAnOrderThatNoOneHasTaken()
    {
        var cell = world.Cell();
        world.Join(cell, 2, 100, AtBoard);

        Assert.Equal(Told(ToldWhat.TakeItFirst), Deliver(cell, 2, 120, 0));
        Assert.Equal(Told(ToldWhat.TakeItFirst), Deliver(cell, 2, 120, 1));
    }

    [Fact]
    public void AnotherWithEmptyHandsIsToldSo() => Assert.Equal(Told(ToldWhat.NoOre), Deliver(Taken(0, 0), 2, 120, 1));

    [Fact]
    public void ATakerOnTheOtherCellServerIsPaidAndTold()
    {
        var cell = Taken();
        var other = world.Cell();
        other.Join(1, new State(-100_000, 0, 0), "abc");
        cell.Leave(1);

        Assert.Equal(Told(ToldWhat.DeliveredFor, 100, 8_000, 500, 1), Deliver(cell, 2, 120, 1));

        Assert.Equal([(1, Told(ToldWhat.DeliveredForYou, 100, 8_000, 500, 2))], cell.TakersToTell());
        world.Tell(other, 121);
        Assert.Equal(8_000L, other.BackpackOf(1)!.CellsWh);
    }

    [Fact]
    public void ATakerWhoHasJustLeftIsPaidAndAfterTheOrderHangsAgainNoOneIs()
    {
        var cell = Taken();
        cell.Leave(1);
        Assert.Null(cell.OrderToHangUpAgain([2], OutpostWorld.By(), 200));
        Assert.Equal((byte)ToldWhat.DeliveredFor, Deliver(cell, 2, 201, 1).What);
        var booking = cell.OrderToHangUpAgain([2], OutpostWorld.By(), 200 + Cell.OrderKeptTurns)!;
        Assert.Equal(Told(ToldWhat.OneAtATime), Deliver(cell, 2, 3_201, 1));
        cell.SettleDeal(booking.Key, world.Book.Book(OutpostWorld.ToTransfer(booking)), 3_202);

        Assert.Equal(Told(ToldWhat.TakeItFirst), Deliver(cell, 2, 3_203, 1));
        Assert.Equal(((450L, 8_000L), (350L, 0L)), (Has(1), Has(2)));
    }

    [Fact]
    public void AnOldCopyDoesNotPayOneWhoNoLongerHasTheOrder()
    {
        var cell = Taken();
        world.Book.Book(OutpostWorld.ToTransfer(OutpostBookings.HangUpAgain(1, OutpostWorld.By(2), 119)));

        Assert.Equal(Told(ToldWhat.LedgerSaidNo), Deliver(cell, 2, 120, 1));
        Assert.Equal(Told(ToldWhat.LedgerSaidNo), Deliver(cell, 1, 121, 1));

        Assert.Empty(cell.TakersToTell());
        Assert.Equal(((450L, 0L), (450L, 0L)), (Has(1), Has(2)));
        Assert.Equal((450, 0L), (cell.OreOf(2), cell.BackpackOf(1)!.CellsWh));
    }

    [Fact]
    public void ADeliverySentAgainPaysTheTakerOnce()
    {
        var cell = Taken();
        var booking = cell.TryDeliver(2, OutpostWorld.By(), 120, 1).Booking!;
        Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(booking)));

        // The ledger's word of what each holds comes before the word on the booking: it is not added twice.
        Assert.Empty(world.Tell(cell, 121));
        Assert.Equal(0L, cell.BackpackOf(1)!.CellsWh);
        var again = world.Book.Book(OutpostWorld.ToTransfer(booking));
        Assert.Equal(Told(ToldWhat.DeliveredFor, 100, 8_000, 500, 1), cell.SettleDeal(booking.Key, again, 122, resent: true)!.Value.Message);

        Assert.Equal((8_000L, 350), (cell.BackpackOf(1)!.CellsWh, cell.OreOf(2)));
        world.Tell(cell, 122);
        Assert.Equal(8_000L, cell.BackpackOf(1)!.CellsWh);
        world.Tell(cell, 123);
        Assert.Equal(8_000L, cell.BackpackOf(1)!.CellsWh);
        Assert.Equal((450L, 8_000L), Has(1));
    }

    [Fact]
    public void AWordFromTheLedgerAskedBeforeThePayDoesNotTakeItBack()
    {
        var cell = Taken();
        var before = world.Answer();
        Deliver(cell, 2, 120, 1);

        cell.TakeThings(before, 120);

        Assert.Equal((8_000L, 350), (cell.BackpackOf(1)!.CellsWh, cell.OreOf(2)));
    }

    [Fact]
    public void ABookingForNoPlayerIsNotMade() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => OutpostBookings.Deliver(2, 100, FoundryOrder.PayWh, OutpostWorld.By(), 1, 0));
}
