using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

public class CellBankTests
{
    private const int OwnCassette = 1;
    private const int UsedPack = 2;

    private static readonly State AtDesk = OutpostWorld.At(OutpostPlace.Bank);

    private readonly OutpostWorld world = new();

    // A player at the desk with a full cassette and a pack that has lit a lamp.
    private Cell WithCells(State? at = null)
    {
        foreach (var (id, wh, recipe) in new[] { (OwnCassette, 10_000, CellThings.Cassette), (UsedPack, 900, CellThings.Pack) })
        {
            Assert.Equal(BookOutcome.Booked, world.Book.Book(OutpostWorld.ToTransfer(ThingBookings.Charge(id, wh))));
            Assert.Equal(BookOutcome.Booked, world.Book.Book(new Transfer($"given-{id}", ThingBookings.WorldPlaced, "player:1", 1, "x", LedgerAssets.Crate(id))));
        }

        var cell = new Cell
        {
            Outpost = true,
            GroundThings = [(OwnCassette, 0, 0, CellThings.Cassette), (UsedPack, 0, 0, CellThings.Pack)],
            Charges = [(OwnCassette, 10_000), (UsedPack, 900)],
        };
        cell.Tick(100);
        world.Join(cell, 1, 0, at ?? AtDesk);
        return cell;
    }

    private ThingRefusal Ask(Cell cell, BankAsk ask, uint turn)
    {
        var (booking, refusal) = cell.TryBank(1, (byte)ask, turn);
        return booking is null
            ? refusal
            : (ThingRefusal)cell.Settle(booking.Key, world.Book.Book(OutpostWorld.ToTransfer(booking)), turn).Single().Message.Refusal;
    }

    private (long Account, long InThing) Money(int thing) => (world.Book.BalanceOf("player:1"), world.Book.BalanceOf(LedgerAccount.Thing(thing)));

    [Fact]
    public void ASealedCellHandedInIsACreditAndTheSameComesOut()
    {
        var cell = WithCells();
        var exists = world.Book.Sum().Exists;

        Assert.Equal(ThingRefusal.None, Ask(cell, BankAsk.Deposit, 101));
        Assert.Equal([UsedPack], cell.CarriedBy(1));
        Assert.Equal(10_000, cell.BackpackOf(1)!.CellsWh);
        Assert.Equal((10_000L, 0L), Money(OwnCassette));

        Assert.Equal(ThingRefusal.None, Ask(cell, BankAsk.Cassette, 102));
        var cassette = cell.CarriedBy(1)[^1];
        Assert.Equal(ThingKind.Cassette, CellThings.KindOf(cell.BackpackOf(1)!.Carried[^1].Recipe.ToRecipe()));
        Assert.Equal(10_000, cell.ChargeOf(cassette));
        Assert.Equal((0L, 10_000L), Money(cassette));
        Assert.Equal(0, cell.BackpackOf(1)!.CellsWh);

        Assert.Equal(exists, world.Book.Sum().Exists);
        world.Holds();
    }

    [Fact]
    public void ACellThatHasBeenUsedIsNotTaken()
    {
        var cell = WithCells();
        Ask(cell, BankAsk.Deposit, 101);

        Assert.Equal(ThingRefusal.NothingSealed, Ask(cell, BankAsk.Deposit, 102));
        Assert.Equal(900, world.Book.BalanceOf("thing:2"));
    }

    [Fact]
    public void ThePressIsRefusedWithItsReason()
    {
        var cell = WithCells();

        Assert.Equal(ThingRefusal.TooFewCells, Ask(cell, BankAsk.Pack, 101));
        Assert.Equal(ThingAction.Ignored, cell.TryBank(1, 0, 101));
        Assert.Equal(ThingAction.Ignored, cell.TryBank(1, 4, 101));
        Assert.Equal(ThingAction.Ignored, cell.TryBank(9, 1, 101));
        Assert.NotNull(cell.TryBank(1, (byte)BankAsk.Deposit, 101).Booking);
        Assert.Equal(ThingRefusal.Busy, Ask(cell, BankAsk.Deposit, 101));
        Assert.Equal(ThingRefusal.OutOfReach, new CellBankTests().FarAway());
    }

    private ThingRefusal FarAway() => Ask(WithCells(OutpostWorld.AtCounter), BankAsk.Deposit, 101);

    [Fact]
    public void EveryCellOnTheAccountComesOutAsPacksOneByOne()
    {
        var cell = WithCells();
        Ask(cell, BankAsk.Deposit, 101);

        for (var turn = 102u; turn < 112; turn++)
        {
            Assert.Equal(ThingRefusal.None, Ask(cell, BankAsk.Pack, turn));
        }

        Assert.Equal(ThingRefusal.TooFewCells, Ask(cell, BankAsk.Pack, 112));
        Assert.Equal(11, cell.CarriedBy(1).Count);
        Assert.Equal(11_000, cell.CarriedG(1));
        world.Holds();
    }

    [Fact]
    public void ADepositBookedByAServerThatFellIsFoundByTheNext()
    {
        var fallen = WithCells();
        var save = fallen.SaveOf(1)!;
        world.Book.Book(OutpostWorld.ToTransfer(fallen.TryBank(1, (byte)BankAsk.Deposit, 101).Booking!));

        var taker = new Cell { Outpost = true, GroundThings = [(OwnCassette, 0, 0, CellThings.Cassette), (UsedPack, 0, 0, CellThings.Pack)] };
        taker.Tick(200);
        taker.TakeSave([new SavedPlayer(save, 0, -1, 0, 100)]);
        taker.Expect(1);
        taker.Update(1, new PlayerState(1, save.State));
        world.Tell(taker, 201);

        Assert.Equal([UsedPack], taker.CarriedBy(1));
        Assert.Equal(10_000, taker.BackpackOf(1)!.CellsWh);
        Assert.Equal(ThingRefusal.None, Ask(taker, BankAsk.Cassette, 202));
        world.Holds();
    }

    [Fact]
    public void TheVaultHoldsMoreCasingsThanTheOutpostPaysOut()
    {
        var room = Bank.Casings.Sum(c => (long)CellThings.CapacityWh(CellThings.KindOf(c.Recipe)));

        Assert.True(room > 2 * (Buyer.TreasuryWh + FoundryOrder.PayWh));
        Assert.All(Bank.Casings, c => Assert.Equal(c.Recipe, Bank.RecipeOf(c.Id)));
        Assert.Null(Bank.RecipeOf(90_000));
        Assert.Null(Bank.RecipeOf(90_041));
        Assert.Null(Locker.RecipeOf(90_001));
        Assert.Equal(40, world.Book.Things().Count(t => t.Owner == "vault"));
    }

    [Fact]
    public void TheDeskHasItsWords()
    {
        Assert.Equal(["THE BANK: on your account 32.0 cells", "a full cell handed in: its charge is on your account, and weighs nothing; its casing lies in the vault", "it comes out again only as whole cells, sealed anew", "E: open"], OutpostText.BankCard(32_000, false));
        Assert.Equal("1: hand in a sealed cell", OutpostText.BankCard(0, true)[1]);
        Assert.Equal(new AtBank(2), OutpostText.BankPress(2));
        Assert.Null(OutpostText.BankPress(0));
        Assert.Null(OutpostText.BankPress(4));
        Assert.Equal(new AtBank(3), Codec.Decode(Codec.Encode(new AtBank(3))));
    }

    [Fact]
    public void TwoWhoTakeAPackOutAtOnceGetOneEach()
    {
        var cell = WithCells();
        world.Join(cell, 2, 0, AtDesk);
        foreach (var player in new[] { 1, 2 })
        {
            world.Book.Book(new Transfer($"grant-{player}", "source:trial-grant", $"player:{player}", 1_000, "for the test"));
        }

        world.Tell(cell, cell.Turn);
        var first = cell.TryBank(1, (byte)BankAsk.Pack, 101).Booking!;
        var second = cell.TryBank(2, (byte)BankAsk.Pack, 101).Booking!;

        Assert.NotEqual(first.Asset, second.Asset);
        Assert.Equal((BookOutcome.Booked, BookOutcome.Booked), (world.Book.Book(OutpostWorld.ToTransfer(first)), world.Book.Book(OutpostWorld.ToTransfer(second))));
    }

    [Fact]
    public void ACellThatDoesNotFitStaysOnTheAccount()
    {
        var cell = WithCells();
        world.Book.Book(new Transfer("grant", "source:trial-grant", "player:1", 30_000, "for the test"));
        world.Tell(cell, cell.Turn);

        Assert.Equal(ThingRefusal.None, Ask(cell, BankAsk.Cassette, 101));
        Assert.Equal(ThingRefusal.TooHeavy, Ask(cell, BankAsk.Cassette, 102));
        Assert.Equal((20_000L, 20_000L), (cell.BackpackOf(1)!.CellsWh, world.Book.BalanceOf("player:1")));
        Assert.Equal(23_000, cell.CarriedG(1));
    }

    [Fact]
    public void ACellInALitLampIsNotSealed()
    {
        var cell = WithFullPack(lamp: true);

        Assert.Equal(ThingRefusal.NothingSealed, Ask(cell, BankAsk.Deposit, 102));

        cell.Update(1, new PlayerState(2, AtDesk));
        Assert.Equal(ThingRefusal.None, Ask(cell, BankAsk.Deposit, 103));
    }

    [Fact]
    public void ALampLitWhileItsPackGoesOverTheDeskDrawsNothingFromIt()
    {
        var cell = WithFullPack(lamp: false);
        var booking = cell.TryBank(1, (byte)BankAsk.Deposit, 105).Booking!;
        cell.Update(1, new PlayerState(2, AtDesk, true));
        cell.Tick(110);
        cell.DrawLamps(110);

        cell.Settle(booking.Key, world.Book.Book(OutpostWorld.ToTransfer(booking)), 111);

        Assert.Equal(0, cell.ChargeOf(FullPack));
        Assert.Empty(cell.Lumps(150, 1, 10, 50));
        world.Holds();
    }

    private const int FullPack = 3;

    // A player at the desk with nothing but a full pack, its lamp lit or not.
    private Cell WithFullPack(bool lamp)
    {
        world.Book.Book(OutpostWorld.ToTransfer(ThingBookings.Charge(FullPack, 1_000)));
        world.Book.Book(new Transfer("given-3", ThingBookings.WorldPlaced, "player:1", 1, "x", LedgerAssets.Crate(FullPack)));
        var cell = new Cell { Outpost = true, GroundThings = [(FullPack, 0, 0, CellThings.Pack)], Charges = [(FullPack, 1_000)] };
        cell.Tick(100);
        world.Join(cell, 1, 0, AtDesk);
        cell.Update(1, new PlayerState(1, AtDesk, lamp));
        Assert.Equal(lamp ? FullPack : 0, cell.LampOf(1));
        return cell;
    }
}
