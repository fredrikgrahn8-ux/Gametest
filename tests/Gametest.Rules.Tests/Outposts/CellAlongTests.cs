using Gametest.Logic.Ledger;
using Gametest.Logic.Outposts;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests.Outposts;

// Two things go with a player, whichever way they came to it: the locker's own count is in CellLockerTests.
public class CellAlongTests
{
    private const int Tool = 100_011;
    private const int Torch = 100_012;
    private const int Pack = 100_013;
    private const int Suit = 100_014;
    private const int Found = 77;

    private static readonly State AtLocker = OutpostWorld.At(OutpostPlace.Locker);
    private static readonly State Outside = new(-130_000, 30_000, 0);

    private readonly OutpostWorld world = new();
    private uint turn = 101;

    private Cell WithPlayer(State at)
    {
        var cell = world.Cell();
        cell.GroundThings = [(Found, 0, 0, CellThings.Pack)];
        foreach (var player in new[] { 1, 2 })
        {
            foreach (var booking in OutpostBookings.StockLocker(player))
            {
                world.Book.Book(OutpostWorld.ToTransfer(booking));
            }
        }

        world.Join(cell, 1, 0, at);
        world.Join(cell, 2, 0, at);
        return cell;
    }

    // A thing goes where the ledger says, and the cell hears of it.
    private void Put(Cell cell, int thing, string from, string to, State at)
    {
        turn += 100;
        cell.Tick(turn);
        Assert.Equal(BookOutcome.Booked, world.Book.Book(new Transfer($"put-{thing}-{turn}", from, to, 1, "for the test", LedgerAssets.Crate(thing)), at.XCm, at.ZCm));
        world.Tell(cell, turn);
    }

    private ThingRefusal Do(Cell cell, ThingAction asked) => asked.Booking is { } booking
        ? (ThingRefusal)cell.Settle(booking.Key, world.Book.Book(OutpostWorld.ToTransfer(booking)), turn)[0].Message.Refusal
        : asked.Refusal;

    [Fact]
    public void TwoPutDownAndTwoMoreTakenDoNotMakeThree()
    {
        var cell = WithPlayer(AtLocker);
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryMoveLocker(1, Tool, true, turn)));
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryMoveLocker(1, Torch, true, turn)));
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryPutDown(1, Tool, turn)));
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryPutDown(1, Torch, turn)));
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryMoveLocker(1, Pack, true, turn)));
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryMoveLocker(1, Suit, true, turn)));

        Assert.Equal(ThingRefusal.EnoughAlong, Do(cell, cell.TryPickUp(1, Tool, turn)));
        Assert.Equal(ThingRefusal.EnoughAlong, Do(cell, cell.TryPickUp(1, 0, turn)));
        Assert.Equal([Pack, Suit], cell.CarriedBy(1));

        // One put back makes room for one.
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryMoveLocker(1, Suit, false, turn)));
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryPickUp(1, Tool, turn)));
    }

    // One back and one out, pressed faster than the ledger answers.
    [Fact]
    public void OneOnItsWayBackMakesRoomBeforeTheLedgerHasAnswered()
    {
        var cell = WithPlayer(AtLocker);
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryMoveLocker(1, Tool, true, turn)));
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryMoveLocker(1, Torch, true, turn)));

        var back = cell.TryMoveLocker(1, Torch, false, turn);
        var next = cell.TryMoveLocker(1, Pack, true, turn);

        Assert.NotNull(back.Booking);
        Assert.NotNull(next.Booking);
        Assert.Equal(ThingRefusal.EnoughAlong, cell.TryMoveLocker(1, Suit, true, turn).Refusal);
        Assert.Equal(ThingRefusal.None, Do(cell, back));
        Assert.Equal(ThingRefusal.None, Do(cell, next));
        Assert.Equal([Tool, Pack], cell.CarriedBy(1));
    }

    [Fact]
    public void NoOneIsGivenAThirdInTown()
    {
        var cell = WithPlayer(AtLocker);
        Do(cell, cell.TryMoveLocker(1, Tool, true, turn));
        Do(cell, cell.TryMoveLocker(1, Torch, true, turn));
        Do(cell, cell.TryMoveLocker(2, 100_022, true, turn));

        Assert.Equal(ThingRefusal.EnoughAlong, Do(cell, cell.TryGive(2, 100_022, 1, turn)));
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryGive(1, Tool, 2, turn)));
        Assert.Equal(2, cell.CarriedBy(2).Count);
    }

    [Fact]
    public void WhatIsFoundOutsideIsPickedUpWhateverIsCarried()
    {
        var cell = WithPlayer(Outside);
        Put(cell, Tool, "locker:1", "player:1", Outside);
        Put(cell, Torch, "locker:1", "player:1", Outside);
        world.Book.Book(new Transfer("make-77", ThingBookings.WorldPlaced, LedgerAccount.Ground, 1, "lies there", "crate-77"), Outside.XCm, Outside.ZCm);
        Put(cell, 100_022, "locker:2", LedgerAccount.Ground, Outside);

        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryPickUp(1, Found, turn)));
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryPickUp(1, 100_022, turn)));
        Assert.Equal(4, cell.CarriedBy(1).Count);
    }

    // Carried out in two walks: the third of one's own stays outside too, for what is mine in the locker is the choice.
    [Fact]
    public void AThirdOfMyOwnLockersThingsStaysWhereverItLies()
    {
        var cell = WithPlayer(Outside);
        Put(cell, Tool, "locker:1", "player:1", Outside);
        Put(cell, Torch, "locker:1", "player:1", Outside);
        Put(cell, Pack, "locker:1", LedgerAccount.Ground, Outside);

        Assert.Equal(ThingRefusal.EnoughAlong, Do(cell, cell.TryPickUp(1, Pack, turn)));
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryPutDown(1, Tool, turn)));
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryPickUp(1, Pack, turn)));
    }

    [Fact]
    public void TheBanksCellsAreMoneyAndNotCounted()
    {
        var cell = WithPlayer(OutpostWorld.At(OutpostPlace.Bank));
        world.Book.Book(new Transfer("grant", "source:trial-grant", "player:1", 3_000, "for the test"));
        world.Tell(cell, turn);
        foreach (var _ in new[] { 1, 2, 3 })
        {
            Assert.Equal(ThingRefusal.None, Do(cell, cell.TryBank(1, (byte)BankAsk.Pack, turn)));
        }

        // Three packs along, and still room for two things.
        Put(cell, 100_022, "locker:2", LedgerAccount.Ground, OutpostWorld.At(OutpostPlace.Bank));
        Put(cell, Tool, "locker:1", LedgerAccount.Ground, OutpostWorld.At(OutpostPlace.Bank));
        Put(cell, Torch, "locker:1", LedgerAccount.Ground, OutpostWorld.At(OutpostPlace.Bank));
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryPickUp(1, 100_022, turn)));
        Assert.Equal(ThingRefusal.None, Do(cell, cell.TryPickUp(1, Tool, turn)));
        Assert.Equal(ThingRefusal.EnoughAlong, Do(cell, cell.TryPickUp(1, Torch, turn)));
    }

    [Theory]
    [InlineData(100_011, 1)]
    [InlineData(100_124, 12)]
    [InlineData(100_015, 0)]
    [InlineData(77, 0)]
    [InlineData(1_000_000, 0)]
    public void AThingsLockerIsToldFromItsId(int thing, int player) => Assert.Equal(player, Locker.PlayerOf(thing));

    [Fact]
    public void AWorldWithoutTheOutpostCountsNothing()
    {
        var cell = new Cell { GroundThings = [(1, 0, 0, CellThings.Pack), (2, 0, 0, CellThings.Pack), (3, 0, 0, CellThings.Pack)] };
        cell.Join(1, new State(0, 0, 0), "abc");
        cell.Tick(1);
        cell.TakeThings(new ThingsReply([]), 1);
        foreach (var thing in new[] { 1, 2, 3 })
        {
            Assert.NotNull(cell.TryPickUp(1, thing, 2).Booking);
        }
    }
}
