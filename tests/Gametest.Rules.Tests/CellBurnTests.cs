using Gametest.Logic;
using Gametest.Logic.Ledger;
using Gametest.Logic.Things;
using Gametest.Rules.Ledger;
using Gametest.Rules.Protocol;

namespace Gametest.Rules.Tests;

// A lit lamp draws a carried cell down once a second; the cell server books the draw as burned in a lump every five
// seconds, and hands the draw over with the player.
public class CellBurnTests
{
    private static Cell Carrying(int chargeWh = 30)
    {
        var cell = new Cell
        {
            GroundThings = [(18, 100, 0, CellThings.Pack)],
            Charges = [(18, chargeWh)],
        };
        cell.Join(1, new State(0, 0, 0), "abc");
        PickUp(cell, 1, 18, 1);
        return cell;
    }

    private static void PickUp(Cell cell, int player, int thing, uint turn)
    {
        var action = cell.TryPickUp(player, thing, turn);
        Assert.Equal(ThingRefusal.None, action.Refusal);
        cell.Settle(action.Booking!.Key, BookOutcome.Booked, turn);
    }

    // One server turn: the tick, member 1's state with the lamp as asked, and the lamps' draw.
    private static IReadOnlyList<(int PlayerId, BackpackNow Message)> Step(Cell cell, uint turn, bool lamp = true)
    {
        cell.Tick(turn);
        cell.Update(1, new PlayerState(turn, new State(0, 0, 0), lamp));
        return cell.DrawLamps(turn);
    }

    // Steps from one turn to another, both included; returns every message sent to member 1, in order.
    private static List<BackpackNow> Steps(Cell cell, uint from, uint to, bool lamp = true)
    {
        List<BackpackNow> sent = [];
        for (var turn = from; turn <= to; turn++)
        {
            sent.AddRange(Step(cell, turn, lamp).Where(s => s.PlayerId == 1).Select(s => s.Message));
        }

        return sent;
    }

    [Fact]
    public void TheFiguresAreTheAisFirst()
    {
        Assert.Equal(10u, Cell.LampDrawEveryTurns);
        Assert.Equal(50u, Cell.LumpEveryTurns);
        Assert.Equal(10u, Cell.LampHeardTurns);
    }

    [Fact]
    public void TheLampDrawsFromTheCarriedPackWhileItIsWantedAndHeard()
    {
        var cell = Carrying();
        Steps(cell, 1, 5);

        Assert.Equal(18, cell.LampOf(1));
        Assert.Equal(0, cell.LampOf(2));

        Steps(cell, 6, 6, lamp: false);
        Assert.Equal(0, cell.LampOf(1));

        Steps(cell, 7, 7);
        cell.Tick(17);
        Assert.Equal(18, cell.LampOf(1));
        cell.Tick(18);
        Assert.Equal(0, cell.LampOf(1));
    }

    [Fact]
    public void ARefusedOrIgnoredStateChangesNeitherTheLampNorWhenItWasHeard()
    {
        var cell = Carrying();
        Steps(cell, 1, 5);

        // An older turn is ignored: the lamp stays as the last state taken had it.
        cell.Update(1, new PlayerState(3, new State(0, 0, 0), false));

        Assert.Equal(18, cell.LampOf(1));
    }

    [Fact]
    public void ADownedMemberDrawsNothing()
    {
        var cell = Carrying(1000);
        cell.Join(2, new State(2000, 0, 0), "abc");
        Assert.Equal(1, cell.Mark(2, cell.Turn));
        uint turn = 1;
        var x = 0;
        for (; turn <= 200; turn++)
        {
            x += turn == 2 ? 53 : 0;
            cell.Update(1, new PlayerState(turn, new State(x, 0, 0), true));
            cell.Tick(turn);
        }

        Assert.Equal(18, cell.LampOf(1));
        for (var shot = 0; shot < 5; shot++)
        {
            Assert.NotNull(cell.Fire(2));
            for (var end = turn + 30; turn < end; turn++)
            {
                cell.Tick(turn);
                cell.Update(1, new PlayerState(turn, new State(x, 0, 0), true));
            }
        }

        Assert.Equal(BodyState.Downed, BodyOf(cell, turn));
        Assert.Equal(0, cell.LampOf(1));
    }

    private static BodyState BodyOf(Cell cell, uint turn) =>
        (BodyState)cell.Tick(turn).Single(t => t.PlayerId == 1).Message.You!.Body;

    [Fact]
    public void TenTurnsFromADrawTurnDrawOneWhOnceAndSayItOnce()
    {
        var cell = Carrying();

        var first = Steps(cell, 1, 9);
        var drawn = Step(cell, 10);
        var quiet = Steps(cell, 11, 19);

        Assert.DoesNotContain(first, m => m.LampThingId == 0);
        Assert.Equal(30, first.Last().ChargesWh!.Single());
        Assert.Equal(29, cell.ChargeOf(18));
        var now = drawn.Single(s => s.PlayerId == 1).Message;
        Assert.Equal([29], now.ChargesWh!);
        Assert.Equal(18, now.LampThingId);
        Assert.Empty(quiet);
    }

    [Fact]
    public void ALampNeverWantedDrawsNothingAndSendsNothing()
    {
        var cell = Carrying();

        var sent = Steps(cell, 1, 100, lamp: false);

        Assert.Empty(sent);
        Assert.Equal(30, cell.ChargeOf(18));
        Assert.Empty(cell.Lumps(100, 2, 7, 10));
    }

    [Fact]
    public void ThirtySecondsRunThePackToZeroAndTheLampGoesOut()
    {
        var cell = Carrying();
        List<BackpackNow> sent = [];
        for (uint turn = 1; turn <= 300; turn++)
        {
            sent.AddRange(Step(cell, turn).Select(s => s.Message));
            Assert.True(cell.ChargeOf(18) >= 0);
        }

        Assert.Equal(0, cell.ChargeOf(18));
        Assert.Equal(0, cell.LampOf(1));
        Assert.Equal([0], sent.Last().ChargesWh!);
        Assert.Equal(0, sent.Last().LampThingId);

        Assert.Empty(Step(cell, 310));
        Assert.Equal(0, cell.ChargeOf(18));
    }

    [Fact]
    public void AfterThePacksLastWhTheLampDrawsFromTheCassette()
    {
        var cell = new Cell
        {
            GroundThings = [(18, 100, 0, CellThings.Pack), (19, 100, 0, CellThings.Cassette)],
            Charges = [(18, 1), (19, 10_000)],
        };
        cell.Join(1, new State(0, 0, 0), "abc");
        PickUp(cell, 1, 18, 1);
        PickUp(cell, 1, 19, 1);

        var atTen = Steps(cell, 1, 10);
        Assert.Equal(0, cell.ChargeOf(18));
        Assert.Equal(19, atTen.Last().LampThingId);
        Assert.Equal([0, 10_000], atTen.Last().ChargesWh!);

        Steps(cell, 11, 20);
        Assert.Equal(9999, cell.ChargeOf(19));
        Assert.Equal(19, cell.LampOf(1));
        Assert.Equal(19, cell.BackpackOf(1)!.LampThingId);
    }

    [Fact]
    public void ALumpEveryFiveSecondsBooksWhatWasDrawn()
    {
        var cell = Carrying();
        Steps(cell, 1, 50);

        var lump = Assert.Single(cell.Lumps(50, 2, 7, 10));

        Assert.Equal("burn-18-2-7-50", lump.Key);
        Assert.Equal(ThingBookings.Burn(18, 5, 2, 7, 50), lump);
        Assert.Equal(25, cell.ChargeOf(18));
        Assert.Empty(cell.Lumps(51, 2, 7, 10));
    }

    [Fact]
    public void WithoutRoomNoLumpIsTakenAndTheDrawWaits()
    {
        var cell = Carrying();
        Steps(cell, 1, 50);

        Assert.Empty(cell.Lumps(50, 2, 7, 0));
        Steps(cell, 51, 100, lamp: false);

        var lump = Assert.Single(cell.Lumps(100, 2, 7, 10));
        Assert.Equal(5, lump.Amount);
        Assert.Equal(25, cell.ChargeOf(18));
    }

    [Fact]
    public void ALumpIsSettledOnceAndCounted()
    {
        var cell = Carrying();
        Steps(cell, 1, 50);
        var lump = Assert.Single(cell.Lumps(50, 2, 7, 10));

        Assert.True(cell.SettleLump(lump.Key, BookOutcome.Booked));
        Assert.Equal(1, cell.LumpsBooked);
        Assert.Equal(5, cell.BurnedWh);
        Assert.Equal(0, cell.LumpsRefused);
        Assert.Equal(25, cell.ChargeOf(18));

        Assert.False(cell.SettleLump(lump.Key, BookOutcome.Duplicate, resent: true));
        Assert.Equal(1, cell.LumpsBooked);
        Assert.False(cell.SettleLump(ThingBookings.PickUp(18, 1, 1).Key, BookOutcome.Booked));
        Assert.Equal(25, cell.ChargeOf(18));
    }

    [Fact]
    public void AResentDuplicateCountsAsBooked()
    {
        var cell = Carrying();
        Steps(cell, 1, 50);
        var lump = Assert.Single(cell.Lumps(50, 2, 7, 10));

        Assert.True(cell.SettleLump(lump.Key, BookOutcome.Duplicate, resent: true));

        Assert.Equal(1, cell.LumpsBooked);
        Assert.Equal(5, cell.BurnedWh);
        Assert.Equal(0, cell.LumpsRefused);
    }

    [Fact]
    public void ARefusedLumpIsCountedAndNeverRaisesTheCharge()
    {
        var cell = Carrying();
        Steps(cell, 1, 50);
        var lump = Assert.Single(cell.Lumps(50, 2, 7, 10));

        Assert.True(cell.SettleLump(lump.Key, BookOutcome.Lacking));

        Assert.Equal(1, cell.LumpsRefused);
        Assert.Equal(0, cell.LumpsBooked);
        Assert.Equal(0, cell.BurnedWh);
        Assert.Equal(25, cell.ChargeOf(18));
    }

    [Fact]
    public void AMemberWaitsToLeaveWhileALumpOfItsCellIsInFlight()
    {
        var cell = Carrying();
        Steps(cell, 1, 50);
        Assert.False(cell.HasPendingThings(1));

        var lump = Assert.Single(cell.Lumps(50, 2, 7, 10));

        Assert.True(cell.HasPendingThings(1));
        Assert.True(cell.WaitsForThings(1, 50));
        cell.SettleLump(lump.Key, BookOutcome.Booked);
        Assert.False(cell.HasPendingThings(1));
        Assert.False(cell.WaitsForThings(1, 51));
    }

    [Fact]
    public void TheHandOverMovesTheUnsentDrawToTheNewServerAlone()
    {
        var from = Carrying();
        Steps(from, 1, 50);
        from.SettleLump(Assert.Single(from.Lumps(50, 2, 7, 10)).Key, BookOutcome.Booked);
        Steps(from, 51, 80);
        Steps(from, 81, 89, lamp: false);

        var handOver = from.Release(1)!;

        Assert.Equal([18], handOver.Carried);
        Assert.Equal([22], handOver.ChargesWh);
        Assert.Equal([3], handOver.DrawnWh);
        Assert.True(handOver.IsValid());

        var to = new Cell { GroundThings = [(18, 100, 0, CellThings.Pack)], Charges = [(18, 30)] };
        to.Adopt(handOver);
        Assert.Equal(22, to.ChargeOf(18));
        Assert.Equal([22], to.BackpackOf(1)!.ChargesWh!);

        var lump = Assert.Single(to.Lumps(100, 3, 9, 10));
        Assert.Equal(ThingBookings.Burn(18, 3, 3, 9, 100), lump);
        Assert.Empty(from.Lumps(100, 2, 7, 10));
        Assert.Empty(from.DrawLamps(90));
    }

    [Fact]
    public void AHeldHandOversBackpackHasNoLamp()
    {
        var cell = Carrying();
        Steps(cell, 1, 10);

        Assert.Equal(0, cell.BackpackWith([18], ThingRefusal.NotFree).LampThingId);
        Assert.Equal(18, cell.BackpackOf(1)!.LampThingId);
    }

    [Fact]
    public void AReplacementTakesTheChargeFromTheLedgersAnswer()
    {
        var cell = new Cell { GroundThings = [(18, 100, 0, CellThings.Pack)], Charges = [(18, 30)] };
        cell.Expect(1);
        Assert.Equal(UpdateResult.TakenUp, cell.Update(1, new PlayerState(5, new State(0, 0, 0), true)));

        var sent = cell.TakeThings(new ThingsReply([new ThingOwner(LedgerAssets.Crate(18), LedgerAccount.Player(1), 0, 0, 17)]), 0);

        Assert.Equal([18], cell.CarriedBy(1));
        Assert.Equal(17, cell.ChargeOf(18));
        Assert.Equal([17], sent.Single(s => s.PlayerId == 1).Message.ChargesWh!);
        Assert.Equal(18, cell.LampOf(1));
    }

    [Fact]
    public void AnAnswerWithoutAChargeLeavesTheCharge()
    {
        var cell = new Cell { GroundThings = [(18, 100, 0, CellThings.Pack)], Charges = [(18, 30)] };
        cell.Expect(1);
        cell.Update(1, new PlayerState(5, new State(0, 0, 0), true));

        cell.TakeThings(new ThingsReply([new ThingOwner(LedgerAssets.Crate(18), LedgerAccount.Player(1), 0, 0)]), 0);

        Assert.Equal([18], cell.CarriedBy(1));
        Assert.Equal(30, cell.ChargeOf(18));
    }

    [Fact]
    public void TheLedgersChargeIsTakenOnlyWhenTheCellIsIdle()
    {
        var cell = Carrying();
        Steps(cell, 1, 20);
        ThingsReply Answer() => new([new ThingOwner(LedgerAssets.Crate(18), LedgerAccount.Player(1), 0, 0, 40)]);

        Assert.Empty(cell.TakeThings(Answer(), 20));
        Assert.Equal(28, cell.ChargeOf(18));

        Steps(cell, 21, 50, lamp: false);
        var lump = Assert.Single(cell.Lumps(50, 2, 7, 10));
        cell.TakeThings(Answer(), 50);
        Assert.Equal(28, cell.ChargeOf(18));
        cell.SettleLump(lump.Key, BookOutcome.Booked);

        // Asked in the turn the lump was settled: kept.
        cell.TakeThings(Answer(), 50);
        Assert.Equal(28, cell.ChargeOf(18));

        Steps(cell, 51, 60, lamp: false);
        var sent = cell.TakeThings(Answer(), 60);

        Assert.Equal(40, cell.ChargeOf(18));
        Assert.Equal([40], sent.Single(s => s.PlayerId == 1).Message.ChargesWh!);
    }

    [Fact]
    public void AWokenServerDrawsNothingForAMemberHeardLongAgo()
    {
        var cell = Carrying();
        Steps(cell, 1, 5);

        cell.Tick(85);

        Assert.Equal(0, cell.LampOf(1));
        Assert.DoesNotContain(cell.DrawLamps(90), s => s.Message.LampThingId != 0);
        Assert.Equal(30, cell.ChargeOf(18));
    }

    [Fact]
    public void ADrawTurnDrawsOnceEvenWhenItComesTwice()
    {
        var cell = Carrying();
        Steps(cell, 1, 10);

        cell.DrawLamps(10);

        Assert.Equal(29, cell.ChargeOf(18));
    }
}
